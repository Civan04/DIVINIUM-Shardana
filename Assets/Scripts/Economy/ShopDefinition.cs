using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using DiviniumShardana.Inventory;
using UnityEngine;

namespace DiviniumShardana.Economy
{
    [Serializable]
    public sealed class ShopStockEntry
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(0)] private int purchaseLimit;
        [SerializeField] private string requiredProgressFlag;
        [SerializeField] private bool hideWhenLocked;

        public ItemDefinition Item => item;
        public int PurchaseLimit => Mathf.Max(0, purchaseLimit);
        public string RequiredProgressFlag => requiredProgressFlag;
        public bool HideWhenLocked => hideWhenLocked;
        public bool IsLimited => PurchaseLimit > 0;

        public void Configure(
            ItemDefinition configuredItem,
            int configuredPurchaseLimit = 0,
            string configuredRequiredProgressFlag = "",
            bool configuredHideWhenLocked = false)
        {
            item = configuredItem;
            purchaseLimit = Mathf.Max(0, configuredPurchaseLimit);
            requiredProgressFlag =
                configuredRequiredProgressFlag?.Trim().ToLowerInvariant();
            hideWhenLocked = configuredHideWhenLocked;
        }
    }

    [CreateAssetMenu(
        menuName = "DIVINIUM/Economy/Shop Definition",
        fileName = "Shop")]
    public sealed class ShopDefinition : ScriptableObject
    {
        [SerializeField] private string shopId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText description =
            new LocalizedGameText();
        [SerializeField] private List<ShopStockEntry> stock =
            new List<ShopStockEntry>();

        public string ShopId => shopId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public IReadOnlyList<ShopStockEntry> Stock => stock;

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            IReadOnlyList<ShopStockEntry> configuredStock)
        {
            shopId = configuredId?.Trim().ToLowerInvariant();
            displayName.Configure(
                "shop." + shopId + ".name",
                englishName,
                italianName);
            description.Configure(
                "shop." + shopId + ".description",
                englishDescription,
                italianDescription);
            stock = configuredStock != null
                ? new List<ShopStockEntry>(configuredStock)
                : new List<ShopStockEntry>();
        }

        public ShopStockEntry FindEntry(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            for (int i = 0; i < stock.Count; i++)
            {
                ShopStockEntry entry = stock[i];
                if (entry?.Item != null &&
                    string.Equals(
                        entry.Item.ItemId,
                        itemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(shopId))
            {
                error = "Shop ID is empty.";
                return false;
            }
            if (stock == null || stock.Count == 0)
            {
                error = "Shop stock is empty.";
                return false;
            }

            var itemIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < stock.Count; i++)
            {
                ShopStockEntry entry = stock[i];
                if (entry?.Item == null)
                {
                    error = "Shop contains an empty stock entry.";
                    return false;
                }
                if (!entry.Item.IsPurchasable)
                {
                    error = "Shop contains a non-purchasable item: " +
                        entry.Item.ItemId + ".";
                    return false;
                }
                if (!itemIds.Add(entry.Item.ItemId))
                {
                    error = "Shop contains duplicate item: " +
                        entry.Item.ItemId + ".";
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            shopId = shopId?.Trim().ToLowerInvariant();
            stock ??= new List<ShopStockEntry>();
        }
    }
}
