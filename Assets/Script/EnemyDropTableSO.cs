using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnemyDropTable", menuName = "Drop/EnemyDropTable")]
public class EnemyDropTableSO : ScriptableObject
{
    [Header("Overall")]
    [Range(0f, 1f)] public float dropChance = 0.5f; // そもそも落ちる確率

    [Header("Type Split (when drop succeeds)")]
    [Range(0f, 1f)] public float itemChance = 0.7f; // 落ちる場合、アイテムになる確率（残りは装備）

    [Header("Item Pool (optional)")]
    public bool useCustomItemPool = false;
    public List<WeightedInt> itemIDs = new(); // 例: 薬草IDなど

    [Header("Equipment Pool (optional)")]
    public bool useCustomEquipmentPool = false;
    public List<WeightedInt> equipmentIDs = new(); // EquipmentDataSO の EquipmentID

    [Serializable]
    public class WeightedInt
    {
        public int id;
        [Min(1)] public int weight = 1;
    }

    public bool ShouldDrop() => UnityEngine.Random.value < dropChance;
    public bool RollItem() => UnityEngine.Random.value < itemChance;

    public int RollItemID(ItemDataSO itemDataSO)
    {
        if (useCustomItemPool && itemIDs != null && itemIDs.Count > 0)
            return RollWeighted(itemIDs);

        // カスタム未使用なら ItemDataSO の全IDからランダム
        if (itemDataSO == null || itemDataSO.ItemDatasList == null || itemDataSO.ItemDatasList.Count == 0)
            return 0;

        int idx = UnityEngine.Random.Range(0, itemDataSO.ItemDatasList.Count);
        return itemDataSO.ItemDatasList[idx].ItemID;
    }

    public int RollEquipmentID(EquipmentDataSO equipmentDataSO)
    {
        if (useCustomEquipmentPool && equipmentIDs != null && equipmentIDs.Count > 0)
            return RollWeighted(equipmentIDs);

        // カスタム未使用なら EquipmentDataSO の全IDからランダム
        if (equipmentDataSO == null || equipmentDataSO.EquipmentList == null || equipmentDataSO.EquipmentList.Count == 0)
            return 0;

        int idx = UnityEngine.Random.Range(0, equipmentDataSO.EquipmentList.Count);
        return equipmentDataSO.EquipmentList[idx].EquipmentID;
    }

    private int RollWeighted(List<WeightedInt> list)
    {
        int total = 0;
        for (int i = 0; i < list.Count; i++)
            total += Mathf.Max(1, list[i].weight);

        int r = UnityEngine.Random.Range(0, total);
        int acc = 0;

        for (int i = 0; i < list.Count; i++)
        {
            acc += Mathf.Max(1, list[i].weight);
            if (r < acc)
                return list[i].id;
        }
        return list[0].id;
    }
}
