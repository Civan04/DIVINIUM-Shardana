using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Economy
{
    public enum ShopPurchaseFailure
    {
        None,
        InvalidRequest,
        Locked,
        NotPurchasable,
        OutOfStock,
        InventoryFull,
        InsufficientBronze,
        NotSellable,
        InsufficientItems,
        BronzeFull
    }

    public sealed class ShopPurchaseResult
    {
        public bool Success { get; internal set; }
        public ShopPurchaseFailure Failure { get; internal set; }
        public string ItemId { get; internal set; } = string.Empty;
        public int Quantity { get; internal set; }
        public int TotalPrice { get; internal set; }
    }

    [DefaultExecutionOrder(-30)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 40)]
    public sealed class ShopService : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private List<ShopPurchaseSaveData> purchases =
            new List<ShopPurchaseSaveData>();
        private bool tradeInProgress;

        public InventorySaveComponent Inventory => inventory;
        public event Action Changed;

        private void Awake()
        {
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<GameProgressSaveComponent>(
                FindObjectsInactive.Include);
            NormalizePurchases();
        }

        private void OnEnable()
        {
            if (progress != null)
            {
                progress.Changed += HandleProgressChanged;
            }
        }

        private void OnDisable()
        {
            if (progress != null)
            {
                progress.Changed -= HandleProgressChanged;
            }
        }

        public void Configure(
            InventorySaveComponent configuredInventory,
            GameProgressSaveComponent configuredProgress)
        {
            if (isActiveAndEnabled && progress != null)
            {
                progress.Changed -= HandleProgressChanged;
            }
            inventory = configuredInventory;
            progress = configuredProgress;
            if (isActiveAndEnabled && progress != null)
            {
                progress.Changed += HandleProgressChanged;
            }
            NormalizePurchases();
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizePurchases();
            saveData.shopPurchases = ClonePurchases(purchases);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            purchases = ClonePurchases(saveData.shopPurchases);
            NormalizePurchases();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public bool IsUnlocked(ShopStockEntry entry)
        {
            if (entry == null)
            {
                return false;
            }

            string requiredFlag = entry.RequiredProgressFlag;
            return string.IsNullOrWhiteSpace(requiredFlag) ||
                (progress != null && progress.HasFlag(requiredFlag));
        }

        public int GetPurchasedQuantity(
            ShopDefinition shop,
            ShopStockEntry entry)
        {
            if (shop == null || entry?.Item == null)
            {
                return 0;
            }

            ShopPurchaseSaveData purchase = FindPurchase(
                shop.ShopId,
                entry.Item.ItemId);
            return purchase != null
                ? Mathf.Max(0, purchase.purchasedQuantity)
                : 0;
        }

        public int GetRemainingStock(
            ShopDefinition shop,
            ShopStockEntry entry)
        {
            if (shop == null || entry == null)
            {
                return 0;
            }
            if (!entry.IsLimited)
            {
                return int.MaxValue;
            }
            return Mathf.Max(
                0,
                entry.PurchaseLimit - GetPurchasedQuantity(shop, entry));
        }

        public int GetMaximumPurchasableQuantity(
            ShopDefinition shop,
            ShopStockEntry entry,
            int displayLimit = 99)
        {
            if (inventory == null ||
                shop == null ||
                entry?.Item == null ||
                !IsUnlocked(entry) ||
                !entry.Item.IsPurchasable)
            {
                return 0;
            }

            int maximum = Mathf.Max(1, displayLimit);
            maximum = Mathf.Min(
                maximum,
                inventory.GetRemainingCapacity(entry.Item.ItemId));
            if (entry.IsLimited)
            {
                maximum = Mathf.Min(
                    maximum,
                    GetRemainingStock(shop, entry));
            }

            int price = Mathf.Max(0, entry.Item.PurchasePrice);
            if (price > 0)
            {
                maximum = Mathf.Min(maximum, inventory.Bronze / price);
            }
            return Mathf.Max(0, maximum);
        }

        public ShopPurchaseResult TryPurchase(
            ShopDefinition shop,
            string itemId,
            int quantity)
        {
            var result = new ShopPurchaseResult
            {
                ItemId = itemId ?? string.Empty,
                Quantity = Mathf.Max(0, quantity)
            };
            if (inventory == null ||
                shop == null ||
                string.IsNullOrWhiteSpace(itemId) ||
                quantity <= 0)
            {
                result.Failure = ShopPurchaseFailure.InvalidRequest;
                return result;
            }

            ShopStockEntry entry = shop.FindEntry(itemId);
            if (entry?.Item == null)
            {
                result.Failure = ShopPurchaseFailure.InvalidRequest;
                return result;
            }
            if (!IsUnlocked(entry))
            {
                result.Failure = ShopPurchaseFailure.Locked;
                return result;
            }
            if (!entry.Item.IsPurchasable)
            {
                result.Failure = ShopPurchaseFailure.NotPurchasable;
                return result;
            }
            if (entry.IsLimited &&
                GetRemainingStock(shop, entry) < quantity)
            {
                result.Failure = ShopPurchaseFailure.OutOfStock;
                return result;
            }
            if (inventory.GetRemainingCapacity(entry.Item.ItemId) < quantity)
            {
                result.Failure = ShopPurchaseFailure.InventoryFull;
                return result;
            }

            long totalPrice =
                (long)Mathf.Max(0, entry.Item.PurchasePrice) * quantity;
            if (totalPrice > int.MaxValue ||
                inventory.Bronze < totalPrice)
            {
                result.Failure = ShopPurchaseFailure.InsufficientBronze;
                return result;
            }

            int price = (int)totalPrice;
            if (tradeInProgress) { result.Failure = ShopPurchaseFailure.InvalidRequest; return result; }
            tradeInProgress = true;
            ShopPurchaseSaveData purchase = entry.IsLimited ? GetOrCreatePurchase(shop.ShopId, entry.Item.ItemId) : null;
            try
            {
                if (purchase != null) purchase.purchasedQuantity += quantity;
                if (!inventory.TryExchangeItem(entry.Item.ItemId, quantity, -price))
                {
                    if (purchase != null) purchase.purchasedQuantity -= quantity;
                    result.Failure = ShopPurchaseFailure.InvalidRequest;
                    return result;
                }
                result.Success = true;
                result.TotalPrice = price;
                Changed?.Invoke();
                return result;
            }
            finally { tradeInProgress = false; }
        }

        public int GetMaximumSellableQuantity(string itemId, int displayLimit = 99)
        {
            var item = inventory != null ? inventory.FindDefinition(itemId) : null;
            if (item == null || !item.IsSellable) return 0;
            return Mathf.Min(Mathf.Max(1, displayLimit), inventory.GetQuantity(item.ItemId),
                (int.MaxValue - inventory.Bronze) / item.SalePrice);
        }

        public ShopPurchaseResult TrySell(ShopDefinition shop, string itemId, int quantity)
        {
            var result = new ShopPurchaseResult { ItemId = itemId ?? string.Empty, Quantity = Mathf.Max(0, quantity) };
            var item = inventory != null ? inventory.FindDefinition(itemId) : null;
            if (tradeInProgress || shop == null || item == null || quantity <= 0)
            { result.Failure = ShopPurchaseFailure.InvalidRequest; return result; }
            if (!item.IsSellable) { result.Failure = ShopPurchaseFailure.NotSellable; return result; }
            if (inventory.GetQuantity(item.ItemId) < quantity)
            { result.Failure = ShopPurchaseFailure.InsufficientItems; return result; }
            long price = (long)item.SalePrice * quantity;
            if (price > int.MaxValue - inventory.Bronze)
            { result.Failure = ShopPurchaseFailure.BronzeFull; return result; }
            tradeInProgress = true;
            try
            {
                if (!inventory.TryExchangeItem(item.ItemId, -quantity, (int)price))
                { result.Failure = ShopPurchaseFailure.InvalidRequest; return result; }
                result.Success = true; result.TotalPrice = (int)price;
                Changed?.Invoke();
                return result;
            }
            finally { tradeInProgress = false; }
        }

        private ShopPurchaseSaveData GetOrCreatePurchase(
            string shopId,
            string itemId)
        {
            ShopPurchaseSaveData purchase = FindPurchase(shopId, itemId);
            if (purchase != null)
            {
                return purchase;
            }

            purchase = new ShopPurchaseSaveData
            {
                shopId = NormalizeId(shopId),
                itemId = NormalizeId(itemId)
            };
            purchases.Add(purchase);
            return purchase;
        }

        private ShopPurchaseSaveData FindPurchase(
            string shopId,
            string itemId)
        {
            for (int i = 0; i < purchases.Count; i++)
            {
                ShopPurchaseSaveData purchase = purchases[i];
                if (purchase != null &&
                    string.Equals(
                        purchase.shopId,
                        shopId,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        purchase.itemId,
                        itemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return purchase;
                }
            }
            return null;
        }

        private void NormalizePurchases()
        {
            purchases ??= new List<ShopPurchaseSaveData>();
            var merged = new Dictionary<string, ShopPurchaseSaveData>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < purchases.Count; i++)
            {
                ShopPurchaseSaveData purchase = purchases[i];
                if (purchase == null ||
                    string.IsNullOrWhiteSpace(purchase.shopId) ||
                    string.IsNullOrWhiteSpace(purchase.itemId) ||
                    purchase.purchasedQuantity <= 0)
                {
                    continue;
                }

                string shopId = NormalizeId(purchase.shopId);
                string itemId = NormalizeId(purchase.itemId);
                string key = shopId + "\n" + itemId;
                if (!merged.TryGetValue(
                        key,
                        out ShopPurchaseSaveData normalized))
                {
                    normalized = new ShopPurchaseSaveData
                    {
                        shopId = shopId,
                        itemId = itemId
                    };
                    merged.Add(key, normalized);
                }

                long combined =
                    (long)normalized.purchasedQuantity +
                    purchase.purchasedQuantity;
                normalized.purchasedQuantity =
                    combined > int.MaxValue
                        ? int.MaxValue
                        : (int)combined;
            }

            purchases = new List<ShopPurchaseSaveData>(merged.Values);
            purchases.Sort((left, right) =>
            {
                int shopComparison = string.Compare(
                    left.shopId,
                    right.shopId,
                    StringComparison.Ordinal);
                return shopComparison != 0
                    ? shopComparison
                    : string.Compare(
                        left.itemId,
                        right.itemId,
                        StringComparison.Ordinal);
            });
        }

        private static List<ShopPurchaseSaveData> ClonePurchases(
            List<ShopPurchaseSaveData> source)
        {
            var clone = new List<ShopPurchaseSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                ShopPurchaseSaveData purchase = source[i];
                if (purchase == null)
                {
                    continue;
                }
                clone.Add(new ShopPurchaseSaveData
                {
                    shopId = purchase.shopId,
                    itemId = purchase.itemId,
                    purchasedQuantity =
                        Mathf.Max(0, purchase.purchasedQuantity)
                });
            }
            return clone;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant() ?? string.Empty;
        }

        private void HandleProgressChanged()
        {
            Changed?.Invoke();
        }
    }
}
