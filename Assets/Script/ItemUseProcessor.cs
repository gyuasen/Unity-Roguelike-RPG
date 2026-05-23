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
    private void OnEnable()
    {
        if (playerStatus == null)
            playerStatus = PlayerRuntime.CurrentStatus;
    }



    public bool UseItem(int itemID)
    {
        Debug.Log($"[IUP] UseItem itemID={itemID}");
        if (itemID == 0) return false;

        var data = itemDataSO.GetItemByID(itemID);
        if (data == null) return false;

        bool applied = ApplyEffect(data);
        if (!applied) return false;

        int cost = data.HpCost;
        if (cost > 0 && playerStatus != null)
        {
            playerStatus.TakeDamage(cost);
            EmitEffectMessage($"使用コストでHP-{cost}");
        }

        return true;
    }


    private bool ApplyEffect(ItemDataSO.ItemData data)
    {
        if (playerStatus == null)
            playerStatus = PlayerRuntime.CurrentStatus;

        if (playerStatus == null)
        {
            EmitEffectMessage("使用対象（プレイヤー）が見つかりません");
            return false;
        }

        switch (data.EffectType)
        {
            case ItemDataSO.ItemEffectType.HealHP:
                if (data.HealAmount <= 0) return false;
                if (playerStatus.CurrentHP >= playerStatus.MaxHP)
                {
                    EmitEffectMessage("HPはすでに満タンです");
                    return false;
                }
                playerStatus.HealHP(data.HealAmount);
                EmitEffectMessage(data.Effect);
                return true;

            case ItemDataSO.ItemEffectType.HealMP:
                if (data.HealAmount <= 0) return false; // MPも同じhealAmountを使う設計
                if (playerStatus.CurrentMP >= playerStatus.MaxMP)
                {
                    EmitEffectMessage("MPはすでに満タンです");
                    return false;
                }
                playerStatus.HealMP(data.HealAmount);
                EmitEffectMessage(data.Effect);
                return true;

            case ItemDataSO.ItemEffectType.BuffAttack:
                if (data.AttackBuffAmount <= 0 || data.BuffTurns <= 0) return false;
                playerStatus.AddAttackBuffTurns(data.AttackBuffAmount, data.BuffTurns);
                EmitEffectMessage(data.Effect);
                return true;

            case ItemDataSO.ItemEffectType.BuffDefense:
                if (data.DefenseBuffAmount <= 0 || data.BuffTurns <= 0) return false;
                playerStatus.AddDefenseBuffTurns(data.DefenseBuffAmount, data.BuffTurns);
                EmitEffectMessage(data.Effect);
                return true;


            default:
                EmitEffectMessage("このアイテムはまだ実装されていません");
                return false;
        }
    }


    private void EmitEffectMessage(string message)
    {
        Debug.Log($"[ItemEffect] {message}");
        OnItemEffectMessage?.Invoke(message);
    }
}
