using UnityEngine;
using System;

public class ItemUseProcessor : MonoBehaviour
{
    [SerializeField] private ItemDataSO itemDataSO;

    public event Action<string> OnItemEffectMessage;
    // ★ 追加・修正
    private PlayerStatus playerStatus;

    public void SetPlayer(PlayerStatus ps)
    {
        playerStatus = ps;
    }


    public bool UseItem(int itemID)
    {
        Debug.Log($"[IUP] UseItem itemID={itemID}");
        if (itemID == 0) return false;

        var data = itemDataSO.GetItemByID(itemID);
        if (data == null) return false;

        return ApplyEffect(data);
    }

    private bool ApplyEffect(ItemDataSO.ItemData data)
    {
        if (data.HealAmount > 0)
        {
            if (playerStatus.CurrentHP >= playerStatus.MaxHP)
            {
                EmitEffectMessage("HPはすでに満タンです");
                return false;
            }

            playerStatus.HealHP(data.HealAmount);
            EmitEffectMessage(data.Effect);
            return true;
        }

        // バフなどを後で増やすならここに追加
        return false;
    }

    private void EmitEffectMessage(string message)
    {
        Debug.Log($"[ItemEffect] {message}");
        OnItemEffectMessage?.Invoke(message);
    }
}
