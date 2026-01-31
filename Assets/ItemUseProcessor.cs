using UnityEngine;
using System;

public class ItemUseProcessor : MonoBehaviour
{
    [SerializeField] private ItemDataSO itemDataSO;
    [SerializeField] private PlayerStatus playerStatus;

    public event Action<string> OnItemEffectMessage;

    public bool UseItem(int itemID)
    {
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
                EmitEffectMessage("HP‚Í‚·‚Å‚É–ƒ^ƒ“‚Å‚·");
                return false;
            }

            playerStatus.HealHP(data.HealAmount);
            EmitEffectMessage(data.Effect);
            return true;
        }

        // ƒoƒt‚È‚Ç‚ğŒã‚Å‘‚â‚·‚È‚ç‚±‚±‚É’Ç‰Á
        return false;
    }

    private void EmitEffectMessage(string message)
    {
        Debug.Log($"[ItemEffect] {message}");
        OnItemEffectMessage?.Invoke(message);
    }
}
