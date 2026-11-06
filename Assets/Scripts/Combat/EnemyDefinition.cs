using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Enemy Definition", fileName = "Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [SerializeField] private string enemyId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText archetypeName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField, Range(1, CombatBalanceProfile.SupportedMaximumLevel)] private int level = 1;
        [SerializeField] private CombatantNature nature = CombatantNature.Biological;
        [SerializeField] private bool identityConfigured;
        [SerializeField] private CombatBodyKind bodyKind;
        [SerializeField] private CombatElement element;
        [SerializeField] private CombatElement basicAttackElement;
        [SerializeField] private string natureRevealFlag;
        [SerializeField] private DamageType affinityType = DamageType.Physical;
        [SerializeField] private DamageType basicAttackType = DamageType.Physical;
        [SerializeField, Range(0f, 1f)] private float baseCriticalChance = 0.05f;
        [SerializeField] private CombatStatBlock stats;
        [SerializeField] private EnemyAiProfile aiProfile = EnemyAiProfile.Aggressive;
        [SerializeField] private bool elite;
        [SerializeField, Range(0f, 1f)] private float statusResistance;
        [SerializeField] private List<TechniqueDefinition> techniques =
            new List<TechniqueDefinition>();
        [SerializeField, Min(0)] private int experienceReward;
        [SerializeField, Min(0)] private int bronzeReward;
        [SerializeField] private Sprite portrait;

        public string EnemyId => enemyId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText ArchetypeName => archetypeName;
        public LocalizedGameText Description => description;
        public int Level => level;
        public CombatantNature Nature => CombatElements.ResolveNature(nature);
        public CombatBodyKind BodyKind => identityConfigured ? bodyKind : CombatElements.LegacyBody(nature);
        public CombatElement Element => element;
        public CombatElement BasicAttackElement => basicAttackElement;
        public string NatureRevealFlag => natureRevealFlag;
        public DamageType AffinityType => affinityType;
        public DamageType BasicAttackType => basicAttackType;
        public float BaseCriticalChance => baseCriticalChance;
        public CombatStatBlock Stats => stats;
        public EnemyAiProfile AiProfile => aiProfile;
        public bool IsElite => elite;
        public float StatusResistance => statusResistance;
        public IReadOnlyList<TechniqueDefinition> Techniques => techniques;
        public int ExperienceReward => experienceReward;
        public int BronzeReward => bronzeReward;
        public Sprite Portrait => portrait;

        public void ConfigureIdentity(CombatantNature value, CombatBodyKind body, CombatElement affinity,
            CombatElement basicElement = CombatElement.None, string revealFlag = "")
        {
            nature = value; bodyKind = body; element = affinity; basicAttackElement = basicElement;
            natureRevealFlag = revealFlag?.Trim(); identityConfigured = true;
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishArchetype,
            string italianArchetype,
            string englishDescription,
            string italianDescription,
            int configuredLevel,
            CombatantNature configuredNature,
            DamageType configuredAffinity,
            DamageType configuredBasicAttackType,
            float configuredCriticalChance,
            CombatStatBlock configuredStats,
            EnemyAiProfile configuredAiProfile,
            IReadOnlyList<TechniqueDefinition> configuredTechniques,
            int configuredExperienceReward,
            int configuredBronzeReward,
            bool configuredElite = false,
            float configuredStatusResistance = 0f)
        {
            enemyId = configuredId;
            displayName.Configure(
                "enemy." + configuredId + ".name",
                englishName,
                italianName);
            archetypeName.Configure(
                "enemy." + configuredId + ".archetype",
                englishArchetype,
                italianArchetype);
            description.Configure(
                "enemy." + configuredId + ".description",
                englishDescription,
                italianDescription);
            level = Mathf.Clamp(configuredLevel, 1, CombatBalanceProfile.SupportedMaximumLevel);
            if (!identityConfigured) nature = configuredNature;
            affinityType = configuredAffinity;
            basicAttackType = configuredBasicAttackType;
            baseCriticalChance = Mathf.Clamp01(configuredCriticalChance);
            stats = configuredStats;
            aiProfile = configuredAiProfile;
            elite = configuredElite;
            statusResistance = Mathf.Clamp01(configuredStatusResistance);
            techniques = configuredTechniques != null
                ? new List<TechniqueDefinition>(configuredTechniques)
                : new List<TechniqueDefinition>();
            experienceReward = Mathf.Max(0, configuredExperienceReward);
            bronzeReward = Mathf.Max(0, configuredBronzeReward);
        }

        private void OnValidate()
        {
            enemyId = enemyId?.Trim();
            level = Mathf.Clamp(level, 1, CombatBalanceProfile.SupportedMaximumLevel);
            baseCriticalChance = Mathf.Clamp01(baseCriticalChance);
            statusResistance = Mathf.Clamp01(statusResistance);
            techniques ??= new List<TechniqueDefinition>();
            techniques.RemoveAll(technique => technique == null);
            experienceReward = Mathf.Max(0, experienceReward);
            bronzeReward = Mathf.Max(0, bronzeReward);
        }
    }
}
