using UnityEngine;

public class PlayerRuntime : MonoBehaviour
{
    public static PlayerRuntime Instance { get; private set; }
    public static PlayerStatus CurrentStatus { get; private set; }

    private void Awake()
    {
        Instance = this;
        // 自分がPlayerStatus持ってるならプレイヤーとして登録
        var ps = GetComponent<PlayerStatus>();
        if (ps != null)
        {
            CurrentStatus = ps;

            // すべてのUIから「PlayerHUD」という名前のものを探す
            var allUIs = Object.FindObjectsByType<PlayerStatusUi>(FindObjectsSortMode.None);
            foreach (var ui in allUIs)
            {
                if (ui.gameObject.name.Contains("Player")) // オブジェクト名で判定
                {
                    ui.SetTarget(ps, "勇者");
                    break;
                }
            }
        }

        if (GameOverManager.Instance != null)
            GameOverManager.Instance.SubscribeToCurrentPlayer();
    }
}
