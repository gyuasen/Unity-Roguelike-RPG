using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character : MonoBehaviour
{
    [Header("Fallback Stats (Enemy etc.)")]
    [SerializeField] private int hp = 100;
    [SerializeField] private int at = 10;

    [Header("Optional: Player Status (player only)")]
    [SerializeField] private PlayerStatus status; // 任意（無くても GetComponent で拾う）

    [Header("Grid Position")]
    [SerializeField] private Vector2Int positionInt;

    [Header("Move / Faction")]
    public int moveRange = 3;
    public bool isEnemy;

    [Header("Audio")]
    [SerializeField] private AudioClip deathSe; // ★死亡時のSEクリップ

    public Vector2Int position => positionInt;

    // GameManager互換
    public int AttackPower
    {
        get
        {
            var ps = status != null ? status : GetComponent<PlayerStatus>();
            return (ps != null) ? ps.Attack : at;
        }
    }

    public bool IsDead
    {
        get
        {
            var ps = status != null ? status : GetComponent<PlayerStatus>();
            return (ps != null) ? ps.IsDead : (hp <= 0);
        }
    }

    private void Awake()
    {
        // ここは保険。Spawnerで isEnemy を Awake後に変える場合があるので、
        // Damage時に GetComponent で再取得する設計にしている。
        if (!isEnemy)
            status = GetComponent<PlayerStatus>();
        else
            status = null;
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

        // ★最重要：PlayerStatusが付いているなら必ずこちらを使う
        var ps = status != null ? status : GetComponent<PlayerStatus>();

        if (ps != null)
        {
            ps.TakeDamage(value); // ← OnStatusChanged が発火するので UI が更新される
            PlayHitFx();

            if (ps.IsDead) Die();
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

        // ★追加：死亡SEの再生
        // PlayClipAtPoint を使うと、オブジェクトが消えても指定座標で音が鳴り続けます
        if (deathSe != null)
        {
            // カメラの座標（リスナーのすぐ近く）で鳴らすことで減衰を防ぎます
            Vector3 camPos = Camera.main != null ? Camera.main.transform.position : transform.position;
            // 第3引数にボリューム（1.0fが最大）を指定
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
            // 次のマスまで0.1秒などで移動（スピードはお好みで）
            yield return transform.DOMove(point, 0.1f).SetEase(Ease.Linear).WaitForCompletion();
        }
    }
}
