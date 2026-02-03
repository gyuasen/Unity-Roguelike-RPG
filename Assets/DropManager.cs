using System;
using UnityEngine;

public class DropManager : MonoBehaviour
{
    public static DropManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private StorageFunction storage;
    [SerializeField] private PlayerEquipmentInventory equipmentInventory;
    [SerializeField] private ItemDataSO itemDataSO;
    [SerializeField] private EquipmentDataSO equipmentDataSO;

    public event Action<string> OnDropMessage;

    public void NotifyDrop(string message)
    {
        Debug.Log($"[Drop] {message}");
        OnDropMessage?.Invoke(message);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 必要ならシーン跨ぎaaa
        // DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 敵死亡時に Character から呼ぶ
    /// </summary>
    public void OnEnemyKilled(Character enemy)
    {
        if (enemy == null) return;

        var dropper = enemy.GetComponent<EnemyDropper>();
        if (dropper == null || dropper.dropTable == null)
        {
            Debug.Log($"[Drop] {enemy.name}: EnemyDropper/dropTable なし → ドロップなし");
            return;
        }

        ResolveTargetsIfNeeded();

        var table = dropper.dropTable;

        Debug.Log($"[Drop] {enemy.name}: 判定開始 dropChance={table.dropChance} itemChance={table.itemChance}");

        if (!table.ShouldDrop())
        {
            Debug.Log($"[Drop] {enemy.name}: dropChance判定で失敗 → ドロップなし");
            // ドロップ無しも通知したいなら↓を有効化
            // NotifyDrop("ドロップなし");
            return;
        }

        // ===== アイテム =====
        if (table.RollItem())
        {
            int itemID = table.RollItemID(itemDataSO);
            Debug.Log($"[Drop] {enemy.name}: アイテム抽選 itemID={itemID}");

            if (itemID == 0)
            {
                Debug.Log($"[Drop] {enemy.name}: itemID=0 → ドロップ無効");
                return;
            }

            if (storage == null)
            {
                Debug.LogWarning("[Drop] StorageFunction が見つからない");
                return;
            }

            bool ok = storage.AddItemRandom(itemID);
            Debug.Log($"[Drop] {enemy.name}: AddItemRandom result={ok}");

            if (!ok)
            {
                Debug.Log("[Drop] インベントリ満杯で取得できない");
                NotifyDrop("インベントリが満杯です");
                return;
            }

            var data = itemDataSO != null ? itemDataSO.GetItemByID(itemID) : null;
            string name = (data != null) ? data.ItemName : $"ID={itemID}";

            Debug.Log($"[Drop] アイテム獲得: {name}");
            NotifyDrop($"アイテム獲得: {name}");
            return;
        }

        // ===== 装備 =====
        int equipID = table.RollEquipmentID(equipmentDataSO);
        Debug.Log($"[Drop] {enemy.name}: 装備抽選 equipID={equipID}");

        if (equipID == 0) return;

        if (equipmentInventory == null)
        {
            Debug.LogWarning("[Drop] PlayerEquipmentInventory が見つからない");
            return;
        }

        var inst = new EquipmentInstance(equipID);
        equipmentInventory.AddEquipment(inst);

        var master = equipmentDataSO != null ? equipmentDataSO.GetEquipmentByID(equipID) : null;
        string eqName = (master != null) ? master.EquipmentName : $"ID={equipID}";

        Debug.Log($"[Drop] 装備獲得: {eqName}");
        NotifyDrop($"装備獲得: {eqName}");
    }

    private void ResolveTargetsIfNeeded()
    {
        if (storage == null)
            storage = UnityEngine.Object.FindFirstObjectByType<StorageFunction>();

        if (equipmentInventory == null)
            equipmentInventory = UnityEngine.Object.FindFirstObjectByType<PlayerEquipmentInventory>();

        if (itemDataSO == null)
        {
            var arr = Resources.FindObjectsOfTypeAll<ItemDataSO>();
            itemDataSO = (arr != null && arr.Length > 0) ? arr[0] : null;
        }

        if (equipmentDataSO == null)
        {
            var arr = Resources.FindObjectsOfTypeAll<EquipmentDataSO>();
            equipmentDataSO = (arr != null && arr.Length > 0) ? arr[0] : null;
        }
    }
}
