using DiviniumShardana.Combat;
using UnityEngine;

namespace DiviniumShardana.Inventory
{
    public enum TalismanEffectKind
    {
        MaximumHealthPercent,
        DefensePercent,
        AttackPercent,
        TechniquePercent,
        EvasionFlat,
        AccuracyAndCritical,
        StartingEnergy,
        GuardAndDodgeEnergyPercent,
        FirstBasicAttackEnergy,
        HealingDonePercent,
        HealingReceivedPercent,
        SurviveFirstLethalHit,
        DamageResistance,
        NegateFirstControl,
        ConditionalDamagePercent
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Inventory/Talisman Definition", fileName = "Talisman")]
    public sealed class TalismanDefinition : ItemDefinition
    {
        [SerializeField] private TalismanEffectKind effectKind;
        [SerializeField] private float primaryValue;
        [SerializeField] private float secondaryValue;
        [SerializeField] private DamageType affectedDamageType = DamageType.Neutral;
        [SerializeField] private bool elementalResistanceConfigured;
        [SerializeField] private CombatElementMask affectedElements;
        [SerializeField] private string conditionId;

        public TalismanEffectKind EffectKind => effectKind;
        public float PrimaryValue => primaryValue;
        public float SecondaryValue => secondaryValue;
        public DamageType AffectedDamageType => affectedDamageType;
        public CombatElementMask AffectedElements => elementalResistanceConfigured
            ? affectedElements : CombatElements.LegacyResistance(affectedDamageType);
        public string ConditionId => conditionId;

        public void ConfigureElementResistance(CombatElementMask elements)
        {
            affectedElements = elements; elementalResistanceConfigured = true;
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            TalismanEffectKind configuredEffectKind,
            float configuredPrimaryValue,
            float configuredSecondaryValue = 0f,
            DamageType configuredDamageType = DamageType.Neutral,
            string configuredConditionId = "")
        {
            ConfigureCommon(
                configuredId,
                englishName,
                italianName,
                englishDescription,
                italianDescription,
                ItemCategory.Talisman,
                ItemRarity.Unique,
                1,
                -1);
            effectKind = configuredEffectKind;
            primaryValue = configuredPrimaryValue;
            secondaryValue = configuredSecondaryValue;
            affectedDamageType = configuredDamageType;
            conditionId = configuredConditionId;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            conditionId = conditionId?.Trim();
        }
    }
}
