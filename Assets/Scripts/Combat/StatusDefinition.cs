using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Status Definition", fileName = "Status")]
    public sealed class StatusDefinition : ScriptableObject
    {
        [SerializeField] private string statusId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private StatusCategory category;
        [SerializeField, Min(0)] private int defaultDurationRounds;
        [Tooltip("Count the activation round for effects whose duration explicitly includes it.")]
        [SerializeField] private bool countApplicationRound;
        [SerializeField] private StatusStackPolicy stackPolicy = StatusStackPolicy.RefreshAndKeepStrongest;
        [SerializeField] private StatusDispelGroup dispelGroup;
        [SerializeField] private StatusPersistence persistence;
        [SerializeField] private string bossConversionStatusId;
        [SerializeField] private List<StatusEffectProfile> effects =
            new List<StatusEffectProfile>();
        [SerializeField] private Sprite icon;

        public string StatusId => statusId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public StatusCategory Category => category;
        public int DefaultDurationRounds => defaultDurationRounds;
        public bool CountApplicationRound => countApplicationRound;
        public StatusStackPolicy StackPolicy => stackPolicy;
        public StatusDispelGroup DispelGroup => dispelGroup;
        public StatusPersistence Persistence => persistence;
        public string BossConversionStatusId => bossConversionStatusId;
        public IReadOnlyList<StatusEffectProfile> Effects => effects;
        public Sprite Icon => icon;

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            StatusCategory configuredCategory,
            int configuredDuration,
            StatusDispelGroup configuredDispelGroup,
            string configuredBossConversion = "",
            IReadOnlyList<StatusEffectProfile> configuredEffects = null,
            StatusStackPolicy configuredStackPolicy =
                StatusStackPolicy.RefreshAndKeepStrongest,
            StatusPersistence configuredPersistence =
                StatusPersistence.CombatOnly,
            bool configuredCountApplicationRound = false)
        {
            statusId = configuredId;
            displayName.Configure("status." + configuredId + ".name", englishName, italianName);
            description.Configure("status." + configuredId + ".description", englishDescription, italianDescription);
            category = configuredCategory;
            defaultDurationRounds = Mathf.Max(0, configuredDuration);
            countApplicationRound = configuredCountApplicationRound;
            stackPolicy = configuredStackPolicy;
            dispelGroup = configuredDispelGroup;
            persistence = configuredPersistence;
            bossConversionStatusId = configuredBossConversion;
            effects = configuredEffects != null
                ? new List<StatusEffectProfile>(configuredEffects)
                : new List<StatusEffectProfile>();
        }

        private void OnValidate()
        {
            statusId = statusId?.Trim();
            defaultDurationRounds = Mathf.Max(0, defaultDurationRounds);
            effects ??= new List<StatusEffectProfile>();
            effects.RemoveAll(effect => effect == null);
        }
    }
}
