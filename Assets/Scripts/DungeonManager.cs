using UnityEngine;
using UnityEngine.SceneManagement;

public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance;
    public int currentFloor = 1;
    public Mapcreate mapCreator;

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); }
    }

    public void NextFloor()
    {
        currentFloor++;
        Debug.Log($"<color=yellow>{currentFloor}階に到達！</color>");
        // シーンをリロードせず、同じシーン内でマップを再生成する
        mapCreator.GenerateDungeon();
    }
}