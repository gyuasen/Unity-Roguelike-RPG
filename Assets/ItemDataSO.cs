using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Item/ItemData")]
public class ItemDataSO : ScriptableObject
{
    public List<ItemData> ItemDatasList = new();
    public enum ItemEffectType
    {
        HealHP,
        HealMP,
        BuffAttack,
        BuffDefense,
        // ’Ç‰Á—áF
        // Revive,
        // HealHPPercent,
    }

    [System.Serializable]
    public class ItemData
    {
        [SerializeField] private int itemID;
        [SerializeField] private string itemName;
        [TextArea]
        [SerializeField] private string effect;
        [SerializeField] private ItemRarity rarity;

        [Header("Effect Type")]
        [SerializeField] private ItemEffectType effectType;

        [Header("Heal")]
        [SerializeField] private int healAmount;

        [Header("Buff")]
        [SerializeField] private int attackBuffAmount;
        [SerializeField] private int defenseBuffAmount;
        [SerializeField] private int buffTurns = 1;

        [Header("Cost")]
        [SerializeField] private int hpCost = 0;


        public int ItemID => itemID;
        public string ItemName => itemName;
        public string Effect => effect;
        public ItemRarity Rarity => rarity;
        public ItemEffectType EffectType => effectType;
        public int HealAmount => healAmount;
        public int AttackBuffAmount => attackBuffAmount;

        public int DefenseBuffAmount => defenseBuffAmount;
        public int BuffTurns => buffTurns;

        public int HpCost => hpCost;
    }


    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }


    /// <summary>
    /// ItemID ‚©‚ç ItemData ‚ðŽæ“¾
    /// </summary>
    public ItemData GetItemByID(int id)
    {
        return ItemDatasList.Find(item => item.ItemID == id);
    }
}
