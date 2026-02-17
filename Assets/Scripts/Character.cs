using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character : MonoBehaviour
{
    [Header("Stats")]
    public int moveRange = 5;

    [Tooltip("カスタムパターンがない場合に使用するひし形射程")]
    public int attackRange = 1;

    [Tooltip("インスペクターで作った攻撃範囲データをセット")]
    public AttackPattern attackPattern;

    public bool isEnemy;

    [Header("References")]
    [SerializeField] private PlayerStatus status;
    [SerializeField] private Vector2Int positionInt;
    [SerializeField] private AudioClip deathSe;

    [Header("Boss Settings")]
    public List<AttackPattern> attackPatterns = new List<AttackPattern>();
    private int currentPatternIndex = 0;

    [Header("Movement Patterns")]
    [Tooltip("移動範囲の形を指定する。空なら従来のひし形移動。")]
    public AttackPattern movePattern;

    [Header("Audio")]
    [SerializeField] private AudioClip hitSe;
    [SerializeField] private AudioClip footstepSe;
    private AudioSource footstepSource;

    [Header("Individual Slime Settings")]
    [SerializeField] private int remainingDivisions = 3;

    [SerializeField] private PlayerEquipment playerEquipment;
    [SerializeField] private EquipmentDataSO equipmentDataSO;

    [Header("Slime Settings")]
    public bool isSlime;
    public GameObject slimePrefab; // 自分自身のプレハブ
    public int maxDivisionCount = 3; // 最大何体まで増えるか

    [Header("Shadow Bone Settings")]
    public bool isShadowBone;
    public Sprite originalSprite; // 本来の姿
    public AttackPattern originalPattern; // 本来の攻撃範囲

    private bool _pendingDamageVisual = false;
    private int _accumulatedDamage = 0;
    public Vector2Int position => positionInt;

    public PlayerStatus Status => status;

    public int AttackPower => (status != null) ? status.Attack : 0;
    public bool IsDead => (status != null) ? status.IsDead : false;

    private bool diedOnce = false;

    private void Awake()
    {
        status = GetComponent<PlayerStatus>();
        playerEquipment = GetComponent<PlayerEquipment>();
    }

    private void Start()
    {
        footstepSource = gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.clip = footstepSe;
        footstepSource.volume = 0.8f;


    }

    public AttackPattern CurrentPattern
    {
        get
        {
            //プレイヤーの武器のAttackPatternを最優先にする
            if (!isEnemy && playerEquipment != null && equipmentDataSO != null)
            {
                var w = playerEquipment.Weapon;
                if (w != null)
                {
                    var master = equipmentDataSO.GetEquipmentByID(w.masterID);
                    if (master != null && master.AttackPattern != null && master.AttackPattern.offsets.Count > 0)
                        return master.AttackPattern;
                }
            }

            //ボスの攻撃パターンのローテーション
            if (attackPatterns != null && attackPatterns.Count > 0)
                return attackPatterns[currentPatternIndex];

            //既存の固定パターン
            return attackPattern;
        }
    }


    public void RotatePattern()
    {
        if (attackPatterns == null || attackPatterns.Count <= 1) return;

        int nextIndex = currentPatternIndex;
        while (nextIndex == currentPatternIndex)
            nextIndex = Random.Range(0, attackPatterns.Count);

        currentPatternIndex = nextIndex;
    }

    //攻撃可能判定（パターン優先）
    public bool CanAttack(Vector2Int targetPos)
    {
        var p = CurrentPattern;
        var map = Object.FindFirstObjectByType<Mapcreate>();

        if (p != null && p.offsets.Count > 0)
            return p.HasLineOfSight(positionInt, targetPos, map);

        // デフォルトの場合もチェック
        int dist = Mathf.Abs(positionInt.x - targetPos.x) + Mathf.Abs(positionInt.y - targetPos.y);
        return dist <= attackRange;
    }

    public void SetPosition(Vector2Int newPos)
    {
        positionInt = newPos;
    }

    public void SetPositionInstant(Vector2Int newPos)
    {
        positionInt = newPos;
        transform.DOKill();
        transform.position = new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0f);
    }

    public IEnumerator MoveRoutine(List<Vector3> path)
    {
        _pendingDamageVisual = false;
        _accumulatedDamage = 0;
        foreach (var point in path)
        {
            if (this == null || !gameObject.activeInHierarchy) yield break;

            transform.DOKill();
            yield return transform
                .DOMove(point, 0.1f)
                .SetEase(Ease.Linear)
                .SetLink(gameObject)
                .WaitForCompletion();

            positionInt = new Vector2Int(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));

            // 3. ★追加：進んだ先で毒判定（GameManagerのメソッドを呼ぶ）
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CheckAcidDamage(this);
            }

            if (footstepSource != null && footstepSe != null)
            {
                footstepSource.Stop();
                footstepSource.Play();
            }

            if (IsDead) yield break;
        }
        footstepSource?.Stop();
    }

    public void SetSelected(bool isSelected)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = isSelected ? Color.yellow : Color.white;
    }


    private void PlayHitFx()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Sequence seq = DOTween.Sequence();
        seq.Append(sr.DOColor(Color.red, 0.1f));
        seq.Join(transform.DOShakePosition(0.3f, 0.2f));
        seq.Append(sr.DOColor(Color.white, 0.1f));
    }

    private void Die()
    {
        if (diedOnce) return;
        diedOnce = true;

        if (isEnemy)
        {
            if (RunStats.Instance != null)
                RunStats.Instance.kills++;

            int floor = DungeonManager.Instance.currentFloor;
            if (floor % 5 == 0)
                DungeonManager.Instance.StopBgmWithFade();
        }

        if (isEnemy && DropManager.Instance != null)
            DropManager.Instance.OnEnemyKilled(this);

        if (deathSe != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(deathSe, Camera.main.transform.position, 1.0f);

        transform.DOScale(Vector3.zero, 0.3f).OnComplete(() => gameObject.SetActive(false));

        if (isEnemy && ExpManager.Instance != null)
            ExpManager.Instance.OnEnemyKilled(this);
    }

    private void OnDisable()
    {
        transform.DOKill();
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.DOKill();
    }

    public void TryDivide()
    {
        // 1. 基本チェック（スライムか、生存しているか、プレハブがあるか）
        if (!isSlime || IsDead || slimePrefab == null) return;
        if (this.name.Contains("分裂体")) return;
        // 2. 個体ごとの回数制限チェック
        if (remainingDivisions <= 0)
        {
            Debug.Log($"<color=gray>{name} はもう分裂する体力がありません。</color>");
            return;
        }

        // 3. 上下左右の空きマスを探索
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        var map = Object.FindFirstObjectByType<Mapcreate>();

        foreach (var dir in dirs)
        {
            Vector2Int spawnPos = position + dir;

            // 床がある 且つ キャラクターがいない
            if (map.GetTileAt(new Vector3Int(spawnPos.x, spawnPos.y, 0)) == 1 &&
                CharactersManager.Instance.GetCharacter(spawnPos) == null)
            {
                // 分裂実行
                remainingDivisions--; // ★自分の分裂可能回数を減らす

                GameObject newObj = Instantiate(slimePrefab);
                Character newSlime = newObj.GetComponent<Character>();

               
                // 分裂した子供も3回分裂できるようにするか、あるいは0にするか
                // newSlime.remainingDivisions = 3; 

                newSlime.name = this.name.Replace(" 分裂体", "").Trim() + " 分裂体";
                newSlime.remainingDivisions = 0;
                newSlime.SetPositionInstant(spawnPos);


                CharactersManager.Instance.AddCharacter(newSlime);

                // 演出
                newObj.transform.localScale = Vector3.zero;
                newObj.transform.DOScale(1.0f, 0.4f).SetEase(Ease.OutBack);

                Debug.Log($"<color=green>{name} が分裂！ 残り可能回数: {remainingDivisions}</color>");
                break;
            }
        }
    }

    // 他の敵から見た目や範囲をコピーする
    public void CopyFrom(Character target)
    {
        if (target == null) return;
        var mySr = GetComponent<SpriteRenderer>();
        var targetSr = target.GetComponent<SpriteRenderer>();

        if (mySr && targetSr)
        {
            mySr.sprite = targetSr.sprite;
            mySr.color = targetSr.color;
        }

        this.attackPattern = target.attackPattern;
        this.attackRange = target.attackRange;
        this.moveRange = target.moveRange;
        this.movePattern = target.movePattern;
    }

    // ダメージを受けた時に元の姿に戻る
    // ダメージを受けたら正体を現す
    public void RevealTrueForm()
    {
        if (!isShadowBone) return;

        // SpriteRendererがない、または本来の姿の指定がない場合はスキップ
        var mySr = GetComponent<SpriteRenderer>();
        if (mySr != null && originalSprite != null)
        {
            mySr.sprite = originalSprite;
            mySr.color = Color.white; // 化けていた時の色（半透明など）を戻す
        }

        // パターンを戻す（originalPatternがnullなら既存のattackPatternを使う）
        if (originalPattern != null)
        {
            this.attackPattern = originalPattern;
        }

        // 演出を入れると「動いている感」が出てフリーズに見えにくくなります
        transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
    }

    public void Damage(int value, bool silent = false)
    {
        if (value <= 0 || IsDead) return;

        if (status != null)
        {
            status.TakeDamage(value);

            // silent が false の時（通常攻撃など）だけ演出を実行
            if (!silent)
            {
                if (hitSe != null && Camera.main != null)
                    AudioSource.PlayClipAtPoint(hitSe, Camera.main.transform.position, 1.0f);

                PlayHitFx();
            }

            if (status.IsDead) Die();
            else if (isShadowBone) RevealTrueForm();
        }
    }
}