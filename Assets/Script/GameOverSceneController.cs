using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverSceneController : MonoBehaviour
{
    [SerializeField] private string mainSceneName;
    [SerializeField] private string titleSceneName;

    public void Retry()
    {
        if (RunStats.Instance != null)
            RunStats.Instance.ResetRun();

        SceneManager.LoadScene(mainSceneName);
    }


    public void GoTitle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }
}
