using UnityEngine;

public class ExpManager : MonoBehaviour
{
    public static ExpManager Instance { get; private set; }

    private PlayerStatus cachedPlayerStatus;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 敵死亡時に呼ばれる
    /// </summary>
    public void OnEnemyKilled(Character enemy)
    {
        if (enemy == null) return;

        var expComp = enemy.GetComponent<EnemyExp>();
        if (expComp == null || expComp.exp <= 0) return;

        var ps = GetPlayerStatus();
        if (ps == null)
        {
            Debug.LogWarning("[EXP] PlayerStatus not found (clone?)");
            return;
        }

        ps.AddExp(expComp.exp);
        Debug.Log($"[EXP] +{expComp.exp}");
    }

    /// <summary>
    /// ★重要：実際に動いている「プレイヤークローン」から取得
    /// </summary>
    private PlayerStatus GetPlayerStatus()
    {
        // キャッシュがまだ生きていれば使う
        if (cachedPlayerStatus != null && !cachedPlayerStatus.IsDead)
            return cachedPlayerStatus;

        // Character から「敵じゃない & 生きている」ものを探す
        var characters = Object.FindObjectsOfType<Character>();
        foreach (var c in characters)
        {
            if (c == null) continue;
            if (c.isEnemy) continue;
            if (c.IsDead) continue;

            var ps = c.GetComponent<PlayerStatus>();
            if (ps != null)
            {
                cachedPlayerStatus = ps;
                return ps;
            }
        }

        return null;
    }
}
