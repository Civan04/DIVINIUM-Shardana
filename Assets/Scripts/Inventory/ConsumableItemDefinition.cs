using UnityEngine;

namespace DiviniumShardana.Inventory
{
    public enum ConsumableEffectKind
    {
        HealHealthPercent,
        RemoveOneCommonStatus,
        RemoveAllCommonStatuses,
        ReviveHealthPercent,
        RestoreEnergy,
        ApplyStatus,
        GainLevel
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Inventory/Consumable Definition", fileName = "Consumable")]
    public sealed class ConsumableItemDefinition : ItemDefinition
    {
        [SerializeField] private ItemUsageContext usageContext;
        [SerializeField] private ItemTarget target = ItemTarget.SinglePartyMember;
        [SerializeField] private ConsumableEffectKind effectKind;
        [SerializeField, Min(0f)] private float effectValue;
        [SerializeField] private string statusId;

        public ItemUsageContext UsageContext => usageContext;
        public ItemTarget Target => target;
        public ConsumableEffectKind EffectKind => effectKind;
        public float EffectValue => effectValue;
        public string StatusId => statusId;

        public bool CanUseIn(ItemUsageContext context)
        {
            return (usageContext & context) != 0;
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            ItemRarity configuredRarity,
            int configuredMaximumQuantity,
            int configuredPurchasePrice,
            ItemUsageContext configuredUsageContext,
            ItemTarget configuredTarget,
            ConsumableEffectKind configuredEffectKind,
            float configuredEffectValue,
            string configuredStatusId = "")
        {
            ConfigureCommon(
                configuredId,
                englishName,
                italianName,
                englishDescription,
                italianDescription,
                ItemCategory.Consumable,
                configuredRarity,
                configuredMaximumQuantity,
                configuredPurchasePrice);
            usageContext = configuredUsageContext;
            target = configuredTarget;
            effectKind = configuredEffectKind;
            effectValue = Mathf.Max(0f, configuredEffectValue);
            statusId = configuredStatusId;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            effectValue = Mathf.Max(0f, effectValue);
            statusId = statusId?.Trim();
        }
    }
}
