using UnityEngine;
using DG.Tweening;

public class Character : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private Vector2Int positionInt;

    [Header("Settings")]
    public int moveRange = 3;
    public bool isEnemy;

    [Header("Status")]
    [SerializeField] private PlayerStatus status;

    public Vector2Int position => positionInt;

    private SpriteRenderer sr;

    private void Awake()
    {
        status = GetComponent<PlayerStatus>();
    }

    private void Start()
    {
        var manager = FindFirstObjectByType<CharactersManager>();
        if (manager != null)
            manager.RegisterCharacter(this);
    }

    public void SetPositionImmediate(Vector2Int newPos)
    {
        positionInt = newPos;
        transform.position = new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0);
    }


    // ===== 移動 =====
    public void SetPosition(Vector2Int newPos)
    {
        positionInt = newPos;

        transform.DOMove(
            new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0),
            0.3f
        ).SetEase(Ease.OutQuad);
    }

    // ===== 選択表示 =====
    public void SetSelected(bool isSelected)
    {
        if (sr != null)
            sr.color = isSelected ? Color.yellow : Color.white;
    }

    // ===== 戦闘ステータス =====
    public int AttackPower => status != null ? status.Attack : 0;

    public bool IsDead => status != null && status.CurrentHP <= 0;

    // ===== ダメージ処理 =====
    public void Damage(int attackValue)
    {
        if (status == null || IsDead) return;

        // 防御力を考慮（最低1ダメージ）
        int damage = Mathf.Max(1, attackValue - status.Defense);

        status.HealHP(-damage);

        // --- ダメージ演出 ---
        Sequence seq = DOTween.Sequence();
        seq.Append(sr.DOColor(Color.red, 0.1f));
        seq.Join(transform.DOShakePosition(0.3f, 0.2f));
        seq.Append(sr.DOColor(Color.white, 0.1f));

        Debug.Log($"{name} は {damage} ダメージ！ 残りHP: {status.CurrentHP}");

        if (IsDead)
        {
            OnDead();
        }
    }

    private void OnDead()
    {
        // --- 死亡演出 ---
        transform.DOScale(Vector3.zero, 0.3f).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }
}