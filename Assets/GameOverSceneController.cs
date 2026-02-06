using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverSceneController : MonoBehaviour
{
    [SerializeField] private string mainSceneName;
    [SerializeField] private string titleSceneName;

    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainSceneName);
    }

    public void GoTitle(string titleSceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }
}
