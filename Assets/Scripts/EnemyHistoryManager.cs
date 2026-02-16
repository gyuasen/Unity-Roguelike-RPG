using System.Collections.Generic;
using UnityEngine;

public class EnemyHistoryManager : MonoBehaviour
{
    public static EnemyHistoryManager Instance { get; private set; }
    private List<Character> encounteredEnemies = new List<Character>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    public void RegisterEncounter(Character enemy)
    {
        if (enemy == null || enemy.isShadowBone) return;
        string baseName = enemy.name.Split(' ')[0];
        if (!encounteredEnemies.Exists(e => e.name.StartsWith(baseName)))
        {
            encounteredEnemies.Add(enemy);
        }
    }

    public List<Character> GetHistory() => encounteredEnemies;
}