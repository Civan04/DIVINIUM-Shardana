using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [CreateAssetMenu(menuName = "DIVINIUM/Combat/Technique Definition", fileName = "Technique")]
    public sealed class TechniqueDefinition : ScriptableObject
    {
        [SerializeField] private string techniqueId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField, Range(1, 30)] private int unlockLevel = 1;
        [SerializeField] private string requiredProgressFlag;
        [SerializeField, Range(0, 100)] private int energyCost = 25;
        [SerializeField] private int initiativePriority;
        [SerializeField] private TechniqueTarget target = TechniqueTarget.SingleEnemy;
        [SerializeField] private bool allowSelfTarget = true;
        [SerializeField] private bool oncePerBattle;
        [Tooltip("Enemy technique: prepare now and release on the next round, keeping the target.")]
        [SerializeField] private bool requiresPreparation;
        [SerializeField] private bool allowCritical = true;
        [SerializeField] private List<TechniqueHitProfile> hits = new List<TechniqueHitProfile>();
        [SerializeField] private List<TechniqueEffectProfile> effects =
            new List<TechniqueEffectProfile>();
        [SerializeField] private Sprite icon;

        public string TechniqueId => techniqueId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public int UnlockLevel => unlockLevel;
        public string RequiredProgressFlag => requiredProgressFlag;
        public int EnergyCost => energyCost;
        public int InitiativePriority => initiativePriority;
        public TechniqueTarget Target => target;
        public bool AllowSelfTarget => allowSelfTarget;
        public bool OncePerBattle => oncePerBattle;
        public bool RequiresPreparation => requiresPreparation;
        public bool AllowCritical => allowCritical;
        public IReadOnlyList<TechniqueHitProfile> Hits => hits;
        public IReadOnlyList<TechniqueEffectProfile> Effects => effects;
        public bool HasDirectDamage => hits != null && hits.Count > 0;
        public bool HasResolvableEffects => effects != null && effects.Count > 0;
        public Sprite Icon => icon;

        public void ConfigurePreparation(bool required, bool criticalAllowed = true)
        {
            requiresPreparation = required;
            allowCritical = criticalAllowed;
        }

        public void Configure(
            string configuredId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            int configuredUnlockLevel,
            int configuredEnergyCost,
            int configuredPriority,
            TechniqueTarget configuredTarget,
            IReadOnlyList<TechniqueHitProfile> configuredHits,
            IReadOnlyList<TechniqueEffectProfile> configuredEffects = null,
            bool configuredAllowSelfTarget = true,
            bool configuredOncePerBattle = false,
            string configuredRequiredProgressFlag = "")
        {
            techniqueId = configuredId;
            displayName.Configure("technique." + configuredId + ".name", englishName, italianName);
            description.Configure("technique." + configuredId + ".description", englishDescription, italianDescription);
            unlockLevel = Mathf.Clamp(configuredUnlockLevel, 1, 30);
            requiredProgressFlag = configuredRequiredProgressFlag?.Trim();
            energyCost = Mathf.Clamp(configuredEnergyCost, 0, 100);
            initiativePriority = configuredPriority;
            target = configuredTarget;
            allowSelfTarget = configuredAllowSelfTarget;
            oncePerBattle = configuredOncePerBattle;
            hits = configuredHits != null
                ? new List<TechniqueHitProfile>(configuredHits)
                : new List<TechniqueHitProfile>();
            effects = configuredEffects != null
                ? new List<TechniqueEffectProfile>(configuredEffects)
                : new List<TechniqueEffectProfile>();
        }

        private void OnValidate()
        {
            techniqueId = techniqueId?.Trim();
            requiredProgressFlag = requiredProgressFlag?.Trim();
            unlockLevel = Mathf.Clamp(unlockLevel, 1, 30);
            energyCost = Mathf.Clamp(energyCost, 0, 100);
            hits ??= new List<TechniqueHitProfile>();
            hits.RemoveAll(hit => hit == null);
            effects ??= new List<TechniqueEffectProfile>();
            effects.RemoveAll(effect => effect == null);
        }
    }
}
