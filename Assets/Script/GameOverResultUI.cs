using TMPro;
using UnityEngine;

public class GameOverResultUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI resultText;

    private void Start()
    {
        if (resultText == null) return;

        int floor = 1, kills = 0, dmg = 0;

        if (RunStats.Instance != null)
        {
            floor = RunStats.Instance.reachedFloor;
            kills = RunStats.Instance.kills;
            dmg = RunStats.Instance.totalDamageDealt;
        }

        resultText.text =
            $"Reached Floor : {floor}\n" +
            $"Total Kills   : {kills}\n" +
            $"Total Damage  : {dmg}";
    }
}
