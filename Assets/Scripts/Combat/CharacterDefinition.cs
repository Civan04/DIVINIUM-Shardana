using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Character Definition", fileName = "Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [SerializeField] private string characterId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText roleName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private CharacterRole role;
        [SerializeField] private CombatantNature nature = CombatantNature.Biological;
        [SerializeField] private bool identityConfigured;
        [SerializeField] private CombatBodyKind bodyKind;
        [SerializeField] private CombatElement element;
        [SerializeField] private CombatElement basicAttackElement;
        [SerializeField] private string natureRevealFlag;
        [SerializeField] private DamageType affinityType = DamageType.Physical;
        [SerializeField] private DamageType basicAttackType = DamageType.Physical;
        [SerializeField, Range(0f, 1f)] private float baseCriticalChance = 0.05f;
        [SerializeField, Range(1, CombatBalanceProfile.SupportedMaximumLevel)] private int minimumJoinLevel = 1;
        [SerializeField] private CombatStatBlock levelOneStats;
        [SerializeField] private CombatStatBlock levelThirtyStats;
        [Tooltip("Optional level-100 anchor. Existing level-1/30 stats are never rescaled.")]
        [SerializeField] private bool useCustomLevelHundredStats;
        [SerializeField] private CombatStatBlock levelHundredStats;
        [SerializeField] private List<TechniqueDefinition> techniques = new List<TechniqueDefinition>();
        [SerializeField] private Sprite portrait;

        public string CharacterId => characterId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText RoleName => roleName;
        public LocalizedGameText Description => description;
        public CharacterRole Role => role;
        public CombatantNature Nature => CombatElements.ResolveNature(nature);
        public CombatBodyKind BodyKind => identityConfigured ? bodyKind : CombatElements.LegacyBody(nature);
        public CombatElement Element => element;
        public CombatElement BasicAttackElement => basicAttackElement;
        public string NatureRevealFlag => characterId == "jonah" && string.IsNullOrWhiteSpace(natureRevealFlag)
            ? SaveSystem.GameProgressFlags.JonahNatureRevealed : natureRevealFlag;
        public DamageType AffinityType => affinityType;
        public DamageType BasicAttackType => basicAttackType;
        public float BaseCriticalChance => baseCriticalChance;
        public int MinimumJoinLevel => minimumJoinLevel;
        public CombatStatBlock LevelOneStats => levelOneStats;
        public CombatStatBlock LevelThirtyStats => levelThirtyStats;
        public CombatStatBlock LevelHundredStats => CalculateStats(CombatBalanceProfile.SupportedMaximumLevel);
        public IReadOnlyList<TechniqueDefinition> Techniques => techniques;
        public Sprite Portrait => portrait;

        public void ConfigureIdentity(CombatantNature value, CombatBodyKind body, CombatElement affinity,
            CombatElement basicElement = CombatElement.None, string revealFlag = "")
        {
            nature = value; bodyKind = body; element = affinity; basicAttackElement = basicElement;
            natureRevealFlag = revealFlag?.Trim(); identityConfigured = true;
        }

        public CombatStatBlock CalculateStats(int level)
        {
            return useCustomLevelHundredStats
                ? CombatStatBlock.Interpolate(levelOneStats, levelThirtyStats, levelHundredStats, level)
                : CombatStatBlock.Interpolate(levelOneStats, levelThirtyStats, level);
        }

        public void ConfigureHighLevelStats(CombatStatBlock stats)
        {
            levelHundredStats = stats;
            useCustomLevelHundredStats = true;
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishRole,
            string italianRole,
            string englishDescription,
            string italianDescription,
            CharacterRole configuredRole,
            CombatantNature configuredNature,
            DamageType configuredBasicAttackType,
            float configuredCriticalChance,
            int configuredMinimumJoinLevel,
            CombatStatBlock configuredLevelOneStats,
            CombatStatBlock configuredLevelThirtyStats,
            IReadOnlyList<TechniqueDefinition> configuredTechniques,
            DamageType configuredAffinityType = DamageType.Physical)
        {
            characterId = configuredId;
            displayName.Configure("character." + configuredId + ".name", englishName, italianName);
            roleName.Configure("character." + configuredId + ".role", englishRole, italianRole);
            description.Configure("character." + configuredId + ".description", englishDescription, italianDescription);
            role = configuredRole;
            if (!identityConfigured) nature = configuredNature;
            affinityType = configuredAffinityType;
            basicAttackType = configuredBasicAttackType;
            baseCriticalChance = Mathf.Clamp01(configuredCriticalChance);
            minimumJoinLevel = Mathf.Clamp(configuredMinimumJoinLevel, 1, CombatBalanceProfile.SupportedMaximumLevel);
            levelOneStats = configuredLevelOneStats;
            levelThirtyStats = configuredLevelThirtyStats;
            techniques = configuredTechniques != null
                ? new List<TechniqueDefinition>(configuredTechniques)
                : new List<TechniqueDefinition>();
        }

        private void OnValidate()
        {
            characterId = characterId?.Trim();
            baseCriticalChance = Mathf.Clamp01(baseCriticalChance);
            minimumJoinLevel = Mathf.Clamp(minimumJoinLevel, 1, CombatBalanceProfile.SupportedMaximumLevel);
            if (useCustomLevelHundredStats) levelHundredStats = LevelHundredStats;
            techniques ??= new List<TechniqueDefinition>();
            techniques.RemoveAll(technique => technique == null);
        }
    }
}
