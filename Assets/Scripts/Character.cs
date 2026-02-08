using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character : MonoBehaviour
{
    [Header("Stats")]//
    [SerializeField] private int hp = 100;
    [SerializeField] private int at = 10;
    public int moveRange = 3;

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
    // ★追加：複数の攻撃パターンをインスペクターで設定
    public List<AttackPattern> attackPatterns = new List<AttackPattern>();
    private int currentPatternIndex = 0;

    [Header("Movement Patterns")]
    [Tooltip("移動範囲の形を指定する。空なら従来のひし形移動。")]
    public AttackPattern movePattern;

    [Header("Audio")]
    // ★追加：攻撃が当たった時のSE（インスペクターでセット）
    [SerializeField] private AudioClip hitSe;
    [SerializeField] private AudioClip footstepSe;
    private AudioSource footstepSource; // 足音専用のスピーカー

    private void Start()
    {
        // 自分に AudioSource がなければ自動で追加して設定する
        footstepSource = gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.clip = footstepSe;
        footstepSource.volume = 0.8f; // 音量はお好みで
    }

    public Vector2Int position => positionInt;
    public int AttackPower => (status != null) ? status.Attack : at;
    public bool IsDead => (status != null) ? status.IsDead : (hp <= 0);
    private bool diedOnce = false;

    private void Awake()
    {
        // プレイヤーの場合は自動でPlayerStatusを紐付け
        if (!isEnemy) status = GetComponent<PlayerStatus>();
    }

    // ★重要：攻撃可能かどうかの判定（パターン優先）
    public bool CanAttack(Vector2Int targetPos)
    {
        var p = CurrentPattern;
        if (p != null && p.offsets.Count > 0)
            return p.IsInRange(positionInt, targetPos);

        int dist = Mathf.Abs(positionInt.x - targetPos.x) + Mathf.Abs(positionInt.y - targetPos.y);
        return dist <= attackRange;
    }

    public void SetPosition(Vector2Int newPos)
    {
        positionInt = newPos;
    }

    // 引数で受け取った経路リストに沿って順番に移動する演出
    public IEnumerator MoveRoutine(List<Vector3> path)
    {
        foreach (var point in path)
        {
            // 0.1f秒かけて次の1マスへ。Ease.Linearで等速移動にするとスムーズ
            if (this == null || !gameObject.activeInHierarchy) yield break;

            // ★修正：前のマスの音を止めてから、新しいマスの音を鳴らす（キレが良くなる）
            if (footstepSource != null && footstepSe != null)
            {
                footstepSource.Stop();
                footstepSource.Play();
            }
            // 破棄/無効化に備えて、作る前にDOKill
            transform.DOKill();

            yield return transform
                .DOMove(point, 0.1f)
                .SetEase(Ease.Linear)
                .SetLink(gameObject) // ★重要：GameObjectが消えたら自動Killされる
                .WaitForCompletion();
        }
        // ★追加：移動が完全に終わったら音をピタッと止める
        footstepSource?.Stop();
    }
    public void SetPositionInstant(Vector2Int newPos)
    {
        positionInt = newPos;
        transform.DOKill();
        // 必ず +0.5f して中心に合わせる
        transform.position = new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0f);
    }

    public void SetSelected(bool isSelected)
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = isSelected ? Color.yellow : Color.white;
    }

    public void Damage(int value)
    {
        if (value <= 0) return;

        // ★追加：ダメージを受けた瞬間にSEを再生
        if (hitSe != null)
        {
            // 3Dサウンドとしてその場で鳴らす（AudioSource.PlayClipAtPoint）
            AudioSource.PlayClipAtPoint(hitSe, Camera.main.transform.position, 1.0f);
        }
        PlayHitFx();
        if (status != null)
        {
            status.TakeDamage(value);
            if (status.IsDead) Die();
        }
        else
        {
            hp -= value;
            if (hp <= 0) Die();
        }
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

            // ★追加：もしボス階層ならBGMを止める
            int floor = DungeonManager.Instance.currentFloor;
            if (floor % 5 == 0)
            {
                DungeonManager.Instance.StopBgmWithFade();
            }
        }


        if (isEnemy && DropManager.Instance != null) DropManager.Instance.OnEnemyKilled(this);

        // 死亡SEの再生（PlayClipAtPointでオブジェクト消失後も鳴らす）
        if (deathSe != null) AudioSource.PlayClipAtPoint(deathSe, Camera.main.transform.position, 1.0f);

        transform.DOScale(Vector3.zero, 0.3f).OnComplete(() => gameObject.SetActive(false));
        // ★敵だけEXP付与
        if (isEnemy && ExpManager.Instance != null)
        {
            ExpManager.Instance.OnEnemyKilled(this);
        }

    }
    private void OnDisable()
    {
        transform.DOKill();
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.DOKill();
    }

    public AttackPattern CurrentPattern
    {
        get
        {
            if (attackPatterns != null && attackPatterns.Count > 0)
                return attackPatterns[currentPatternIndex];
            return attackPattern; // リストが空なら従来の単一パターンを返す
        }
    }

    // ★追加：次のターン用にパターンを切り替えるメソッド
    public void RotatePattern()
    {
        if (attackPatterns == null || attackPatterns.Count <= 1) return;

        // ★修正：順番ではなく、リストの中からランダムにインデックスを選ぶ
        int nextIndex = currentPatternIndex;

        // 同じ技が連続しすぎないようにする場合の工夫（オプション）
        while (nextIndex == currentPatternIndex)
        {
            nextIndex = Random.Range(0, attackPatterns.Count);
        }

        currentPatternIndex = nextIndex;
    }


}