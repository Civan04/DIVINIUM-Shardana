using System;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Inventory
{
    public enum ItemCategory
    {
        Consumable,
        Talisman,
        KeyItem
    }

    public enum ItemRarity
    {
        Common,
        Rare,
        Unique
    }

    [Flags]
    public enum ItemUsageContext
    {
        None = 0,
        Combat = 1,
        Exploration = 2
    }

    public enum ItemTarget
    {
        None,
        SinglePartyMember,
        AllPartyMembers
    }

    public abstract class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private ItemCategory category;
        [SerializeField] private ItemRarity rarity;
        [SerializeField, Min(1)] private int maximumQuantity = 20;
        [SerializeField, Min(-1)] private int purchasePrice = -1;
        [SerializeField, Min(-1)] private int salePrice = -1;
        [SerializeField] private Sprite icon;

        public string ItemId => itemId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public ItemCategory Category => category;
        public ItemRarity Rarity => rarity;
        public int MaximumQuantity => maximumQuantity;
        public int PurchasePrice => purchasePrice;
        public bool IsPurchasable => purchasePrice >= 0;
        public int SalePrice => salePrice;
        public bool IsSellable => category == ItemCategory.Consumable && salePrice > 0;
        public Sprite Icon => icon;

        public void ConfigureSalePrice(int value) => salePrice = Mathf.Max(-1, value);

        public void ConfigureCommon(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            ItemCategory configuredCategory,
            ItemRarity configuredRarity,
            int configuredMaximumQuantity,
            int configuredPurchasePrice)
        {
            itemId = configuredId;
            displayName.Configure("item." + configuredId + ".name", englishName, italianName);
            description.Configure("item." + configuredId + ".description", englishDescription, italianDescription);
            category = configuredCategory;
            rarity = configuredRarity;
            maximumQuantity = Mathf.Max(1, configuredMaximumQuantity);
            purchasePrice = Mathf.Max(-1, configuredPurchasePrice);
        }

        protected virtual void OnValidate()
        {
            itemId = itemId?.Trim();
            maximumQuantity = Mathf.Max(1, maximumQuantity);
            purchasePrice = Mathf.Max(-1, purchasePrice);
            salePrice = Mathf.Max(-1, salePrice);
        }
    }

}
