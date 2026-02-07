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
        if (attackPattern != null && attackPattern.offsets.Count > 0)
            return attackPattern.IsInRange(positionInt, targetPos);

        // パターン未設定時はマンハッタン距離（ひし形）で計算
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

            // 破棄/無効化に備えて、作る前にDOKill
            transform.DOKill();

            yield return transform
                .DOMove(point, 0.1f)
                .SetEase(Ease.Linear)
                .SetLink(gameObject) // ★重要：GameObjectが消えたら自動Killされる
                .WaitForCompletion();
        }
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


}