using System.Collections.Generic;
using UnityEngine;

public class EnemyHistoryManager : MonoBehaviour
{
    public static EnemyHistoryManager Instance { get; private set; }

    // ★重要：Characterそのものではなく、名前(string)だけを保存する
    private List<string> encounteredEnemyNames = new List<string>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void RegisterEncounter(Character enemy)
    {
        // nullチェックと擬態敵の除外
        if (enemy == null || enemy.isShadowBone) return;

        // 「スライム A」から「スライム」だけを取り出す
        string baseName = enemy.name.Split(' ')[0];

        // ★名前がリストになければ追加
        if (!encounteredEnemyNames.Contains(baseName))
        {
            encounteredEnemyNames.Add(baseName);
        }
    }

    // 文字列のリストを返すように変更
    public List<string> GetHistory() => encounteredEnemyNames;
}