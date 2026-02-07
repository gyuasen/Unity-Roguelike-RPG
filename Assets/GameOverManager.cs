using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("Scene")]
    [SerializeField] private string gameOverSceneName = "GameOver";

    private bool triggered;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // 次のシーンでも生かす（GameOverシーンからリトライ/タイトルに戻ってもOK）
        DontDestroyOnLoad(gameObject);

        // TimeScaleが0のままでもLoadSceneは動くが、事故防止で戻す
        Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        SubscribeToCurrentPlayer();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        var ps = PlayerRuntime.CurrentStatus;
        if (ps != null) ps.OnDied -= OnPlayerDied;
    }

    // シーンロード後に「そのシーンの現在プレイヤー」に貼り直す
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        triggered = false;
        SubscribeToCurrentPlayer();
    }

    public void SubscribeToCurrentPlayer()
    {
        var ps = PlayerRuntime.CurrentStatus;
        if (ps == null) return;

        ps.OnDied -= OnPlayerDied; // 二重登録防止
        ps.OnDied += OnPlayerDied;
    }

    private void OnPlayerDied()
    {
        if (RunStats.Instance != null)
            RunStats.Instance.SyncFloorFromDungeon();

        if (triggered) return;
        triggered = true;

        DOTween.KillAll();
        DOTween.PauseAll();

        var gm = FindFirstObjectByType<GameManager>();
        if (gm != null) gm.enabled = false;

        SceneManager.LoadScene(gameOverSceneName);
    }
}
