using UnityEngine;

namespace DiviniumShardana.Inventory
{
    [CreateAssetMenu(menuName = "DIVINIUM/Inventory/Key Item Definition", fileName = "KeyItem")]
    public sealed class KeyItemDefinition : ItemDefinition
    {
        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription)
        {
            ConfigureCommon(
                configuredId,
                englishName,
                italianName,
                englishDescription,
                italianDescription,
                ItemCategory.KeyItem,
                ItemRarity.Unique,
                1,
                -1);
        }
    }
}
