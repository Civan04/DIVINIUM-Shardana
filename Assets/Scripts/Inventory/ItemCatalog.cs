using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Inventory
{
    [CreateAssetMenu(menuName = "DIVINIUM/Inventory/Item Catalog", fileName = "ItemCatalog")]
    public sealed class ItemCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        public IReadOnlyList<ItemDefinition> Items => items;

        public ItemDefinition Find(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinition item = items[i];
                if (item != null && string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
            return null;
        }

        public T Find<T>(string itemId) where T : ItemDefinition
        {
            return Find(itemId) as T;
        }

        public void Configure(IReadOnlyList<ItemDefinition> configuredItems)
        {
            items = configuredItems != null
                ? new List<ItemDefinition>(configuredItems)
                : new List<ItemDefinition>();
        }

        public bool IsValid(out string error)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinition item = items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.ItemId))
                {
                    error = "Item catalog contains an empty definition.";
                    return false;
                }
                if (!ids.Add(item.ItemId))
                {
                    error = "Duplicate item ID: " + item.ItemId;
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}
