using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private ItemDataSO itemDataSO;
    [SerializeField] private StorageFunction storageFunction;

    private Button button;
    private int slotIndex;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    public void SetSlotIndex(int index)
    {
        slotIndex = index;
        Refresh();
    }

    public int GetSlotIndex() => slotIndex;

    public void Clear()
    {
        if (buttonText) buttonText.text = "";
        SetInteractable(false);
    }

    public void Refresh()
    {
        if (storageFunction == null)
        {
            Clear();
            return;
        }

        int itemID = storageFunction.GetItem(slotIndex);

        if (itemID == 0)
        {
            Clear();
            return;
        }

        var data = (itemDataSO != null) ? itemDataSO.GetItemByID(itemID) : null;
        if (buttonText) buttonText.text = data != null ? data.ItemName : "不明";

        // ★アイテムがある時は押せるようにする（今回の主原因対策）
        SetInteractable(true);
    }

    // ★ ボタンから呼ばれる
    public void OnClickUse()
    {
        if (!IsInteractable()) return;
        if (storageFunction == null) return;

        storageFunction.UseItem(slotIndex);
        Refresh(); // 使用後の表示更新（OnInventoryChangedがあるなら無くてもOK）
    }

    private void SetInteractable(bool value)
    {
        if (button) button.interactable = value;
    }

    private bool IsInteractable()
    {
        return button == null || button.interactable;
    }
}
