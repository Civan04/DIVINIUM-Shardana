using UnityEngine;

namespace DiviniumShardana.Inventory
{
    [CreateAssetMenu(menuName = "DIVINIUM/Inventory/Key Item Definition", fileName = "KeyItem")]
    public sealed class KeyItemDefinition : ItemDefinition
    {
        [SerializeField] private bool protectedStoryObject;
        public bool IsProtectedStoryObject => protectedStoryObject;

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            bool configuredProtectedStoryObject = false)
        {
            protectedStoryObject = configuredProtectedStoryObject;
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
