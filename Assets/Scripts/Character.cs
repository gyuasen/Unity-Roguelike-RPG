using UnityEngine;
using DG.Tweening;

public class Character : MonoBehaviour
{
    [Header("Fallback Stats (Enemy etc.)")]
    [SerializeField] private int hp = 100;
    [SerializeField] private int at = 10;

    [Header("Optional: Player Status (player only)")]
    [SerializeField] private PlayerStatus status; // ← 手動で外部参照しない

    [Header("Grid Position")]
    [SerializeField] private Vector2Int positionInt;

    [Header("Move / Faction")]
    public int moveRange = 3;
    public bool isEnemy;

    public Vector2Int position => positionInt;

    // GameManager互換
    public int AttackPower => (status != null) ? status.Attack : at;
    public bool IsDead => (status != null) ? status.IsDead : (hp <= 0);

    private void Awake()
    {
        // ★プレイヤーなら「自分に付いてる PlayerStatus」を自動取得
        // これで Canvas など別オブジェクト参照事故を防ぐ
        if (!isEnemy)
        {
            status = GetComponent<PlayerStatus>();
        }
        else
        {
            status = null;
        }
    }

    public void SetPosition(Vector2Int newPos)
    {
        positionInt = newPos;

        transform.DOKill();
        transform.DOMove(new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0f), 0.3f)
            .SetEase(Ease.OutQuad);
    }
    public void SetPositionInstant(Vector2Int newPos)
    {
        positionInt = newPos;

        transform.DOKill();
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

        // ===== プレイヤー（PlayerStatusあり） =====
        if (status != null)
        {
            status.TakeDamage(value);
            PlayHitFx();

            if (status.IsDead) Die();
            return;
        }

        // ===== 敵など（Fallback HP） =====
        hp -= value;
        PlayHitFx();

        if (hp <= 0)
        {
            hp = 0;
            Die();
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
        transform.DOKill();
        transform.DOScale(Vector3.zero, 0.3f).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }
}
