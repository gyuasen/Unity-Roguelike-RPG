using UnityEngine;

public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance;

    public int currentFloor = 1;

    [Header("Optional (auto-find if null)")]
    [SerializeField] private Mapcreate mapCreator;

    private void Awake()
    {
        

        if (Instance != null && Instance != this)
        {
            Debug.Log($"[CM Awake] DUPLICATE destroy this={GetInstanceID()} keep={Instance.GetInstanceID()}");
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }


    private void Start()
    {
        if (mapCreator == null)
            mapCreator = Object.FindFirstObjectByType<Mapcreate>();
    }

    public void NextFloor()
    {
        currentFloor++;
        Debug.Log($"<color=yellow>{currentFloor}äKÇ…ìûíBÅI</color>");

        if (mapCreator == null)
            mapCreator = Object.FindFirstObjectByType<Mapcreate>();

        if (mapCreator == null)
        {
            Debug.LogError("[DungeonManager] Mapcreate Ç™å©Ç¬Ç©ÇËÇ‹ÇπÇÒÅB");
            return;
        }

        mapCreator.GenerateDungeon();
    }

    public void SetMapCreator(Mapcreate creator)
    {
        mapCreator = creator;
    }
}
