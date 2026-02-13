using UnityEngine;

public class PlayerRuntime : MonoBehaviour
{
    public static PlayerStatus CurrentStatus { get; private set; }

    private void Awake()
    {
        // ©•ª‚ªPlayerStatus‚Á‚Ä‚é‚È‚çƒvƒŒƒCƒ„[‚Æ‚µ‚Ä“o˜^
        var ps = GetComponent<PlayerStatus>();
        if (ps != null)
            CurrentStatus = ps;

        if (GameOverManager.Instance != null)
            GameOverManager.Instance.SubscribeToCurrentPlayer();
    }
}
