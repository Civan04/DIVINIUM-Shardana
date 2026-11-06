using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public enum EncounterMusicMode
    {
        Generic,
        Silent,
        Override
    }

    [Serializable]
    public sealed class EncounterTutorialHints
    {
        public string supportTechniqueId;
        public string defendingEnemyId;
        public LocalizedGameText targetSelection = new LocalizedGameText();
        public LocalizedGameText supportSuggestion = new LocalizedGameText();
        public LocalizedGameText supportDescription = new LocalizedGameText();
        public LocalizedGameText timelinePreview = new LocalizedGameText();
        public LocalizedGameText defensePlanned = new LocalizedGameText();
        public LocalizedGameText defenseActive = new LocalizedGameText();
        public LocalizedGameText chargePrepared = new LocalizedGameText();
        public LocalizedGameText chargeAdvice = new LocalizedGameText();
        public LocalizedGameText chargeCancelled = new LocalizedGameText();
        public LocalizedGameText protectedApplied = new LocalizedGameText();
        public LocalizedGameText slowedApplied = new LocalizedGameText();
        public LocalizedGameText eyeAdvice = new LocalizedGameText();
    }

    [Serializable]
    public sealed class EncounterEnemyEntry
    {
        [SerializeField] private EnemyDefinition enemy;
        [SerializeField, Range(1, 4)] private int count = 1;

        public EnemyDefinition Enemy => enemy;
        public int Count => Mathf.Clamp(count, 1, 4);

        public void Configure(EnemyDefinition configuredEnemy, int configuredCount)
        {
            enemy = configuredEnemy;
            count = Mathf.Clamp(configuredCount, 1, 4);
        }
    }

    [Serializable]
    public sealed class EncounterItemReward
    {
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int quantity = 1;

        public string ItemId => itemId;
        public int Quantity => Mathf.Max(1, quantity);

        public void Configure(string configuredItemId, int configuredQuantity)
        {
            itemId = configuredItemId?.Trim();
            quantity = Mathf.Max(1, configuredQuantity);
        }
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Encounter Definition", fileName = "Encounter")]
    public sealed class EncounterDefinition : ScriptableObject
    {
        [SerializeField] private string encounterId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private LocalizedGameText fieldConditionName =
            new LocalizedGameText();
        [SerializeField] private List<EncounterEnemyEntry> enemies =
            new List<EncounterEnemyEntry>();
        [SerializeField] private bool escapeAllowed = true;
        [SerializeField, Range(0f, 1f)] private float escapeChance = 0.75f;
        [SerializeField] private List<EncounterItemReward> itemRewards =
            new List<EncounterItemReward>();
        [SerializeField] private int deterministicSeed = 1701;

        [Header("Music")]
        [SerializeField] private EncounterMusicMode musicMode =
            EncounterMusicMode.Generic;
        [SerializeField] private AudioClip battleMusicOverride;
        [SerializeField] private AudioClip battleMusicIntroOverride;
        [SerializeField] private LocalizedGameText openingInstruction = new LocalizedGameText();
        public LocalizedGameText OpeningInstruction => openingInstruction;
        public void ConfigureOpeningInstruction(LocalizedGameText text) => openingInstruction = text ?? new LocalizedGameText();

        [Header("Formation and contextual help")]
        [SerializeField] private List<string> requiredPartyIds = new List<string>();
        [SerializeField] private LocalizedGameText requiredPartyWarning = new LocalizedGameText();
        [SerializeField] private EncounterTutorialHints tutorialHints = new EncounterTutorialHints();
        public LocalizedGameText RequiredPartyWarning => requiredPartyWarning;
        public EncounterTutorialHints TutorialHints => tutorialHints;

        public void ConfigurePresentation(IReadOnlyList<string> partyIds, LocalizedGameText warning, EncounterTutorialHints hints)
        {
            requiredPartyIds = partyIds != null ? new List<string>(partyIds) : new List<string>();
            requiredPartyWarning = warning ?? new LocalizedGameText();
            tutorialHints = hints ?? new EncounterTutorialHints();
        }

        public bool AllowsParty(IReadOnlyList<string> partyIds)
        {
            if (requiredPartyIds == null || requiredPartyIds.Count == 0) return true;
            if (partyIds == null || partyIds.Count != requiredPartyIds.Count) return false;
            var found = new HashSet<string>(partyIds, StringComparer.OrdinalIgnoreCase);
            return found.Count == requiredPartyIds.Count && requiredPartyIds.TrueForAll(found.Contains);
        }

        public string EncounterId => encounterId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public LocalizedGameText FieldConditionName => fieldConditionName;
        public IReadOnlyList<EncounterEnemyEntry> Enemies => enemies;
        public bool EscapeAllowed => escapeAllowed;
        public float EscapeChance => escapeChance;
        public IReadOnlyList<EncounterItemReward> ItemRewards => itemRewards;
        public int DeterministicSeed => deterministicSeed;
        public EncounterMusicMode MusicMode => musicMode;
        public AudioClip BattleMusicOverride => battleMusicOverride;
        public AudioClip BattleMusicIntroOverride => battleMusicIntroOverride;

        public void ConfigureMusic(EncounterMusicMode mode, AudioClip intro, AudioClip loop)
        { musicMode = mode; battleMusicIntroOverride = intro; battleMusicOverride = loop; }

        public AudioClip ResolveBattleMusicIntro(AudioClip genericIntro)
        {
            if (musicMode == EncounterMusicMode.Silent) return null;
            return musicMode == EncounterMusicMode.Override && battleMusicOverride != null
                ? battleMusicIntroOverride : genericIntro;
        }

        public int TotalEnemyCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i]?.Enemy != null)
                    {
                        count += enemies[i].Count;
                    }
                }
                return count;
            }
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            string englishFieldCondition,
            string italianFieldCondition,
            IReadOnlyList<EncounterEnemyEntry> configuredEnemies,
            bool configuredEscapeAllowed,
            float configuredEscapeChance,
            IReadOnlyList<EncounterItemReward> configuredRewards,
            int configuredSeed,
            EncounterMusicMode configuredMusicMode =
                EncounterMusicMode.Generic,
            AudioClip configuredMusicOverride = null)
        {
            encounterId = configuredId;
            displayName.Configure(
                "encounter." + configuredId + ".name",
                englishName,
                italianName);
            description.Configure(
                "encounter." + configuredId + ".description",
                englishDescription,
                italianDescription);
            fieldConditionName.Configure(
                "encounter." + configuredId + ".field",
                englishFieldCondition,
                italianFieldCondition);
            enemies = configuredEnemies != null
                ? new List<EncounterEnemyEntry>(configuredEnemies)
                : new List<EncounterEnemyEntry>();
            escapeAllowed = configuredEscapeAllowed;
            escapeChance = Mathf.Clamp01(configuredEscapeChance);
            itemRewards = configuredRewards != null
                ? new List<EncounterItemReward>(configuredRewards)
                : new List<EncounterItemReward>();
            deterministicSeed = configuredSeed;
            musicMode = configuredMusicMode;
            battleMusicOverride = configuredMusicOverride;
            battleMusicIntroOverride = null;
        }

        public AudioClip ResolveBattleMusic(AudioClip genericBattleClip)
        {
            switch (musicMode)
            {
                case EncounterMusicMode.Silent:
                    return null;
                case EncounterMusicMode.Override:
                    return battleMusicOverride != null
                        ? battleMusicOverride
                        : genericBattleClip;
                default:
                    return genericBattleClip;
            }
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(encounterId))
            {
                error = "Encounter ID is empty.";
                return false;
            }
            if (TotalEnemyCount <= 0 || TotalEnemyCount > 4)
            {
                error = "Encounter must contain between one and four enemies.";
                return false;
            }
            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            encounterId = encounterId?.Trim();
            escapeChance = Mathf.Clamp01(escapeChance);
            enemies ??= new List<EncounterEnemyEntry>();
            enemies.RemoveAll(entry => entry == null || entry.Enemy == null);
            itemRewards ??= new List<EncounterItemReward>();
            itemRewards.RemoveAll(reward =>
                reward == null || string.IsNullOrWhiteSpace(reward.ItemId));
        }
    }
}
