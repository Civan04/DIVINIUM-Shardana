using System;
using System.Collections.Generic;
using DiviniumShardana.Inventory;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [DisallowMultipleComponent]
    public sealed class InventorySaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private List<InventoryItemSaveData> items = new List<InventoryItemSaveData>();
        [SerializeField, Min(0)] private int bronze;

        public ItemCatalog Catalog => catalog;
        public IReadOnlyList<InventoryItemSaveData> Items => items;
        public int Bronze => bronze;
        public event Action Changed;

        public void Configure(ItemCatalog configuredCatalog, int startingBronze = 0)
        {
            catalog = configuredCatalog;
            bronze = Mathf.Max(0, startingBronze);
            NormalizeItems();
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeItems();
            saveData.inventory = CloneItems(items);
            saveData.bronze = Mathf.Max(0, bronze);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            items = CloneItems(saveData.inventory);
            bronze = Mathf.Max(0, saveData.bronze);
            NormalizeItems();
            Changed?.Invoke();
        }

        public void AddItem(string itemId, int quantity)
        {
            TryAddItem(itemId, quantity, out _, out _);
        }

        public bool TryAddItem(string itemId, int quantity, out int acceptedQuantity, out int overflowQuantity)
        {
            acceptedQuantity = 0;
            overflowQuantity = Mathf.Max(0, quantity);
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            {
                return false;
            }

            string normalizedId = itemId.Trim().ToLowerInvariant();
            ItemDefinition definition = catalog != null ? catalog.Find(normalizedId) : null;
            if (catalog != null && definition == null)
            {
                return false;
            }

            InventoryItemSaveData item = FindItem(normalizedId);
            int currentQuantity = item != null ? Mathf.Max(0, item.quantity) : 0;
            int maximumQuantity = definition != null ? definition.MaximumQuantity : int.MaxValue;
            int availableSpace = Mathf.Max(0, maximumQuantity - currentQuantity);
            acceptedQuantity = Mathf.Clamp(quantity, 0, availableSpace);
            overflowQuantity = quantity - acceptedQuantity;
            if (acceptedQuantity <= 0)
            {
                return false;
            }

            if (item == null)
            {
                items.Add(new InventoryItemSaveData
                {
                    itemId = normalizedId,
                    quantity = acceptedQuantity
                });
            }
            else
            {
                item.quantity += acceptedQuantity;
            }

            Changed?.Invoke();
            return true;
        }

        public bool RemoveItem(string itemId, int quantity)
        {
            InventoryItemSaveData item = FindItem(itemId);
            if (item == null || quantity <= 0 || item.quantity < quantity)
            {
                return false;
            }

            item.quantity -= quantity;
            if (item.quantity <= 0)
            {
                items.Remove(item);
            }

            Changed?.Invoke();
            return true;
        }

        public bool HasItem(string itemId, int quantity = 1)
        {
            InventoryItemSaveData item = FindItem(itemId);
            return item != null && quantity > 0 && item.quantity >= quantity;
        }

        public int GetQuantity(string itemId)
        {
            InventoryItemSaveData item = FindItem(itemId);
            return item != null ? Mathf.Max(0, item.quantity) : 0;
        }

        public int GetRemainingCapacity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            ItemDefinition definition =
                catalog != null ? catalog.Find(itemId) : null;
            if (catalog != null && definition == null)
            {
                return 0;
            }

            int maximumQuantity =
                definition != null
                    ? definition.MaximumQuantity
                    : int.MaxValue;
            return Mathf.Max(
                0,
                maximumQuantity - GetQuantity(itemId));
        }

        public ItemDefinition FindDefinition(string itemId)
        {
            return catalog != null ? catalog.Find(itemId) : null;
        }

        public void AddBronze(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            bronze = bronze > int.MaxValue - amount ? int.MaxValue : bronze + amount;
            Changed?.Invoke();
        }

        public bool TrySpendBronze(int amount)
        {
            if (amount < 0 || bronze < amount)
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            bronze -= amount;
            Changed?.Invoke();
            return true;
        }

        public void SetBronze(int amount)
        {
            int nextValue = Mathf.Max(0, amount);
            if (bronze == nextValue)
            {
                return;
            }
            bronze = nextValue;
            Changed?.Invoke();
        }

        private InventoryItemSaveData FindItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null &&
                    string.Equals(items[i].itemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return items[i];
                }
            }

            return null;
        }

        private void NormalizeItems()
        {
            items ??= new List<InventoryItemSaveData>();
            var merged = new Dictionary<string, InventoryItemSaveData>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemSaveData item = items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.itemId) || item.quantity <= 0)
                {
                    continue;
                }

                string itemId = item.itemId.Trim().ToLowerInvariant();
                ItemDefinition definition = catalog != null ? catalog.Find(itemId) : null;
                int maximumQuantity = definition != null ? definition.MaximumQuantity : int.MaxValue;
                if (!merged.TryGetValue(itemId, out InventoryItemSaveData existing))
                {
                    existing = new InventoryItemSaveData
                    {
                        itemId = itemId,
                        quantity = 0,
                        equipped = item.equipped,
                        durability = Mathf.Clamp01(item.durability),
                        customData = item.customData != null
                            ? new List<SaveKeyValue>(item.customData)
                            : new List<SaveKeyValue>()
                    };
                    merged.Add(itemId, existing);
                }
                long combined = (long)existing.quantity + item.quantity;
                existing.quantity = (int)Math.Min(maximumQuantity, combined);
            }

            items = new List<InventoryItemSaveData>(merged.Values);
            items.Sort((left, right) => string.Compare(left.itemId, right.itemId, StringComparison.Ordinal));
            bronze = Mathf.Max(0, bronze);
        }

        private static List<InventoryItemSaveData> CloneItems(List<InventoryItemSaveData> source)
        {
            var clone = new List<InventoryItemSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                InventoryItemSaveData item = source[i];
                if (item == null || string.IsNullOrEmpty(item.itemId))
                {
                    continue;
                }

                clone.Add(new InventoryItemSaveData
                {
                    itemId = item.itemId.Trim().ToLowerInvariant(),
                    quantity = Mathf.Max(1, item.quantity),
                    equipped = item.equipped,
                    durability = Mathf.Clamp01(item.durability),
                    customData = item.customData != null ? new List<SaveKeyValue>(item.customData) : new List<SaveKeyValue>()
                });
            }

            return clone;
        }
    }
}
