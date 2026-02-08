using UnityEngine;
using UnityEngine.SceneManagement;

public class GameStartSceneController : MonoBehaviour
{
    [SerializeField] private string PlaySceneName;

    public void Retry()
    {

        SceneManager.LoadScene(PlaySceneName);
    }
}
