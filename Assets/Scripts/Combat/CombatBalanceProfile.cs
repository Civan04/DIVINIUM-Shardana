using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Balance Profile", fileName = "CombatBalance")]
    public sealed class CombatBalanceProfile : ScriptableObject
    {
        public const int SupportedMaximumLevel = 100;
        public const int LegacyGrowthAnchorLevel = 30;

        [Header("System Canon")]
        [SerializeField, Range(1, SupportedMaximumLevel)] private int maximumLevel = SupportedMaximumLevel;
        [SerializeField, Min(1)] private int maximumEnergy = 100;
        [SerializeField, Min(0)] private int battleStartEnergy = 30;
        [SerializeField, Min(1)] private int maximumCombatantsPerSide = 4;

        [Header("Balance v0.2")]
        [SerializeField, Min(0f)] private float defenseCoefficient = 1.35f;
        [SerializeField, Min(0f)] private float criticalMultiplier = 1.5f;
        [SerializeField] private Vector2 damageVariation = new Vector2(0.97f, 1.03f);
        [SerializeField] private Vector2Int hitChanceRange = new Vector2Int(25, 99);

        public int MaximumLevel => Mathf.Clamp(maximumLevel, 1, SupportedMaximumLevel);
        public int MaximumEnergy => maximumEnergy;
        public int BattleStartEnergy => battleStartEnergy;
        public int MaximumCombatantsPerSide => maximumCombatantsPerSide;
        public float DefenseCoefficient => defenseCoefficient;
        public float CriticalMultiplier => criticalMultiplier;
        public Vector2 DamageVariation => damageVariation;
        public Vector2Int HitChanceRange => hitChanceRange;

        public int ExperienceToNextLevel(int currentLevel)
        {
            return DefaultExperienceToNextLevel(currentLevel, MaximumLevel);
        }

        public static int DefaultExperienceToNextLevel(int currentLevel, int maximumLevel = SupportedMaximumLevel)
        {
            int maximum = Mathf.Clamp(maximumLevel, 1, SupportedMaximumLevel);
            if (currentLevel >= maximum) return 0;
            int level = Mathf.Clamp(currentLevel, 1, maximum);
            return Mathf.RoundToInt(45f + 18f * level + 2.5f * level * level);
        }

        public int CalculateDamage(
            float power,
            float techniqueCoefficient,
            float effectiveDefense,
            float typeMultiplier,
            float actionMultiplier,
            bool critical,
            float variation)
        {
            float criticalValue = critical ? criticalMultiplier : 1f;
            float clampedVariation = Mathf.Clamp(variation, damageVariation.x, damageVariation.y);
            float defenseMultiplier = 100f / (100f + defenseCoefficient * Mathf.Max(0f, effectiveDefense));
            float result = power * techniqueCoefficient * defenseMultiplier *
                typeMultiplier * criticalValue * actionMultiplier * clampedVariation;
            return Mathf.Max(1, Mathf.RoundToInt(result));
        }

        public int CalculateHitChance(int baseAccuracy, int attackerAccuracy, int targetEvasion, int dodgeBonus)
        {
            int chance = baseAccuracy + (attackerAccuracy - 100) - targetEvasion - dodgeBonus;
            return Mathf.Clamp(chance, hitChanceRange.x, hitChanceRange.y);
        }

        public void ConfigureCanonDefaults()
        {
            maximumLevel = SupportedMaximumLevel;
            maximumEnergy = 100;
            battleStartEnergy = 30;
            maximumCombatantsPerSide = 4;
            defenseCoefficient = 1.35f;
            criticalMultiplier = 1.5f;
            damageVariation = new Vector2(0.97f, 1.03f);
            hitChanceRange = new Vector2Int(25, 99);
        }

        private void OnValidate()
        {
            maximumLevel = Mathf.Clamp(maximumLevel, 1, SupportedMaximumLevel);
            maximumEnergy = Mathf.Max(1, maximumEnergy);
            battleStartEnergy = Mathf.Clamp(battleStartEnergy, 0, maximumEnergy);
            maximumCombatantsPerSide = Mathf.Max(1, maximumCombatantsPerSide);
            defenseCoefficient = Mathf.Max(0f, defenseCoefficient);
            criticalMultiplier = Mathf.Max(1f, criticalMultiplier);
            damageVariation.x = Mathf.Max(0f, damageVariation.x);
            damageVariation.y = Mathf.Max(damageVariation.x, damageVariation.y);
            hitChanceRange.x = Mathf.Clamp(hitChanceRange.x, 0, 100);
            hitChanceRange.y = Mathf.Clamp(hitChanceRange.y, hitChanceRange.x, 100);
        }
    }
}
