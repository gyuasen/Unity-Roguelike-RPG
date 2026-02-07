using UnityEngine;

public class RunStats : MonoBehaviour
{
    public static RunStats Instance { get; private set; }

    public int kills;
    public int totalDamageDealt;
    public int reachedFloor;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ResetRun()
    {
        kills = 0;
        totalDamageDealt = 0;
        reachedFloor = 1;
    }

    public void SyncFloorFromDungeon()
    {
        if (DungeonManager.Instance != null)
            reachedFloor = DungeonManager.Instance.currentFloor;
    }
}
