using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public sealed class InventorySaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private List<InventoryItemSaveData> items = new List<InventoryItemSaveData>();

        public IReadOnlyList<InventoryItemSaveData> Items => items;

        public void CaptureSave(GameSaveData saveData)
        {
            saveData.inventory = CloneItems(items);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            items = CloneItems(saveData.inventory);
        }

        public void AddItem(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0)
            {
                return;
            }

            InventoryItemSaveData item = FindItem(itemId);
            if (item == null)
            {
                items.Add(new InventoryItemSaveData { itemId = itemId, quantity = quantity });
                return;
            }

            item.quantity += quantity;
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

            return true;
        }

        private InventoryItemSaveData FindItem(string itemId)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].itemId == itemId)
                {
                    return items[i];
                }
            }

            return null;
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
                    itemId = item.itemId,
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
