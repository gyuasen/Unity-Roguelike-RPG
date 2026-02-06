using UnityEngine;

public class PlayerRuntime : MonoBehaviour
{
    public static PlayerStatus CurrentStatus { get; private set; }

    private void Awake()
    {
        // 自分がPlayerStatus持ってるなら「現在のプレイヤー」として登録
        var ps = GetComponent<PlayerStatus>();
        if (ps != null)
            CurrentStatus = ps;

        if (GameOverManager.Instance != null)
            GameOverManager.Instance.SubscribeToCurrentPlayer();
    }
}
