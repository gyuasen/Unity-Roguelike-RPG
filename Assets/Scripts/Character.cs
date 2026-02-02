using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character : MonoBehaviour
{
    [Header("Required: Status")]
    [SerializeField] private PlayerStatus status; // 自分に付いてるものを自動取得

    [Header("Grid Position")]
    [SerializeField] private Vector2Int positionInt;

    [Header("Move / Faction")]
    public int moveRange = 3;
    public bool isEnemy;

    [Header("Stats")]
    public int attackRange = 1; // デフォルトは1（隣接）

    [Header("Audio")]
    [SerializeField] private AudioClip deathSe; // 死亡時SE

    public Vector2Int position => positionInt;

    // GameManager互換
    public int AttackPower => status != null ? status.Attack : 0;
    public bool IsDead => status != null && status.IsDead;

    // ドロップ多重発火防止
    private bool diedOnce = false;

    private void Awake()
    {
        // ★敵でもプレイヤーでも、付いていれば PlayerStatus を使う
        status = GetComponent<PlayerStatus>();

        // ★hp/atを消したので、status必須にする（付いてないと動かない）
        if (status == null)
            Debug.LogError($"[Character] PlayerStatus が付いていません: {name}", this);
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
        if (status == null) return; // status必須運用

        status.TakeDamage(value);
        PlayHitFx();

        if (status.IsDead) Die();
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
        // 多重発火防止
        if (diedOnce) return;
        diedOnce = true;

        // 敵だけドロップ
        if (isEnemy && DropManager.Instance != null)
        {
            DropManager.Instance.OnEnemyKilled(this);
        }

        transform.DOKill();

        // 死亡SE
        if (deathSe != null)
        {
            Vector3 camPos = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(deathSe, camPos, 1.0f);
        }

        transform.DOScale(Vector3.zero, 0.3f).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }

    public IEnumerator MoveAlongPath(List<Vector3> path)
    {
        foreach (var point in path)
        {
            yield return transform.DOMove(point, 0.1f)
                .SetEase(Ease.Linear)
                .WaitForCompletion();
        }
    }
}
