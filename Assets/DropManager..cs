using UnityEngine;

public class DropManager : MonoBehaviour
{
    public static DropManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private StorageFunction storage;
    [SerializeField] private PlayerEquipmentInventory equipmentInventory;
    [SerializeField] private ItemDataSO itemDataSO;
    [SerializeField] private EquipmentDataSO equipmentDataSO;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 敵死亡時に Character から呼ぶ
    /// </summary>
    public void OnEnemyKilled(Character enemy)
    {
        if (enemy == null) return;

        var dropper = enemy.GetComponent<EnemyDropper>();
        if (dropper == null || dropper.dropTable == null) return;

        ResolveTargetsIfNeeded();

        var table = dropper.dropTable;
        if (!table.ShouldDrop()) return;

        if (table.RollItem())
        {
            int itemID = table.RollItemID(itemDataSO);
            if (itemID == 0) return;

            if (storage == null)
            {
                Debug.LogWarning("[DropManager] StorageFunction が見つからないため、アイテム付与できません。");
                return;
            }

            bool ok = storage.AddItemRandom(itemID);
            if (ok)
            {
                var data = itemDataSO != null ? itemDataSO.GetItemByID(itemID) : null;
                Debug.Log($"[Drop] アイテム獲得: {(data != null ? data.ItemName : $"ID={itemID}")}");
            }
            else
            {
                Debug.Log("[Drop] インベントリ満杯でアイテムを取得できませんでした");
            }
        }
        else
        {
            int equipID = table.RollEquipmentID(equipmentDataSO);
            if (equipID == 0) return;

            if (equipmentInventory == null)
            {
                Debug.LogWarning("[DropManager] PlayerEquipmentInventory が見つからないため、装備付与できません。");
                return;
            }

            var inst = new EquipmentInstance(equipID);
            equipmentInventory.AddEquipment(inst);

            var master = equipmentDataSO != null ? equipmentDataSO.GetEquipmentByID(equipID) : null;
            Debug.Log($"[Drop] 装備獲得: {(master != null ? master.EquipmentName : $"ID={equipID}")} +ATK{inst.addAttack} +DEF{inst.addDefense}");
        }
    }

    private void ResolveTargetsIfNeeded()
    {
        // 参照未設定なら探す（シーン構成変わっても壊れにくくする）
        if (storage == null)
            storage = Object.FindFirstObjectByType<StorageFunction>();

        if (equipmentInventory == null)
            equipmentInventory = Object.FindFirstObjectByType<PlayerEquipmentInventory>();

        // SOは必ず刺す運用推奨だが、未設定なら探す
        if (itemDataSO == null)
            itemDataSO = Resources.FindObjectsOfTypeAll<ItemDataSO>().Length > 0
                ? Resources.FindObjectsOfTypeAll<ItemDataSO>()[0]
                : null;

        if (equipmentDataSO == null)
            equipmentDataSO = Resources.FindObjectsOfTypeAll<EquipmentDataSO>().Length > 0
                ? Resources.FindObjectsOfTypeAll<EquipmentDataSO>()[0]
                : null;
    }
}
