using System;
using System.Collections.Generic;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Story
{
    public enum StoryWeatherEffect
    {
        NoChange,
        SetOverride,
        ClearOverride
    }

    [Serializable]
    public sealed class StoryQuestStateEffect
    {
        [SerializeField] private string questId;
        [SerializeField] private QuestSaveState state =
            QuestSaveState.Active;
        [SerializeField] private bool trackWhenActivated;

        public string QuestId => questId;
        public QuestSaveState State => state;
        public bool TrackWhenActivated => trackWhenActivated && state == QuestSaveState.Active;

        public void Configure(
            string configuredQuestId,
            QuestSaveState configuredState, bool track = false)
        {
            questId = NormalizeId(configuredQuestId);
            state = configuredState;
            trackWhenActivated = track;
        }

        private void OnValidate()
        {
            questId = NormalizeId(questId);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }

    [CreateAssetMenu(
        menuName = "DIVINIUM/Story/Sequence",
        fileName = "StorySequence")]
    public sealed class StorySequenceDefinition : ScriptableObject
    {
        [SerializeField] private string sequenceId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private StoryConditionSet prerequisites =
            new StoryConditionSet();
        [SerializeField] private bool repeatable;
        [SerializeField] private NarrativeSlideshowDefinition slideshow;
        [SerializeField] private DialogueAsset dialogue;

        [Header("Completion Effects")]
        [SerializeField] private List<string> unlockFlags =
            new List<string>();
        [SerializeField] private List<StoryQuestStateEffect> questEffects =
            new List<StoryQuestStateEffect>();
        [SerializeField] private string beginStoryDayId;
        [SerializeField] private bool setTimeOfDayPhase;
        [SerializeField] private bool immediateTimeChange;
        [SerializeField] private TimeOfDayPhase timeOfDayPhase =
            TimeOfDayPhase.Morning;
        [SerializeField] private StoryWeatherEffect weatherEffect;
        [SerializeField] private string weatherId;
        [SerializeField] private string nextSequenceId;
        [SerializeField] private bool autoSaveOnComplete;
        [SerializeField, Min(0)] private int fixedExperience;
        [SerializeField] private List<string> experienceRecipients = new List<string>();

        [Header("Optional Scene Transition")]
        [SerializeField] private string destinationSceneName;
        [SerializeField] private string destinationArrivalId;
        [SerializeField] private bool saveBeforeSceneTransition = true;
        [SerializeField] private LoadingTransitionStyle transitionStyle;

        public string SequenceId => sequenceId;
        public LocalizedGameText DisplayName => displayName;
        public StoryConditionSet Prerequisites => prerequisites;
        public bool Repeatable => repeatable;
        public NarrativeSlideshowDefinition Slideshow => slideshow;
        public DialogueAsset Dialogue => dialogue;
        public void ConfigureDialogue(DialogueAsset conversation)
        {
            dialogue = conversation;
            if (conversation != null) slideshow = null;
        }
        public IReadOnlyList<string> UnlockFlags => unlockFlags;
        public IReadOnlyList<StoryQuestStateEffect> QuestEffects =>
            questEffects;
        public string BeginStoryDayId => beginStoryDayId;
        public bool SetTimeOfDayPhase => setTimeOfDayPhase;
        public bool ImmediateTimeChange => immediateTimeChange;
        public TimeOfDayPhase TimeOfDayPhase => timeOfDayPhase;
        public StoryWeatherEffect WeatherEffect => weatherEffect;
        public string WeatherId => weatherId;
        public string NextSequenceId => nextSequenceId;
        public bool AutoSaveOnComplete => autoSaveOnComplete;
        public int FixedExperience => fixedExperience;
        public IReadOnlyList<string> ExperienceRecipients => experienceRecipients;
        public string DestinationSceneName => destinationSceneName;
        public string DestinationArrivalId => destinationArrivalId;
        public bool SaveBeforeSceneTransition =>
            saveBeforeSceneTransition;
        public LoadingTransitionStyle TransitionStyle => transitionStyle;
        public void ConfigureTransitionStyle(LoadingTransitionStyle style) => transitionStyle = style;
        public bool HasSceneTransition =>
            !string.IsNullOrWhiteSpace(destinationSceneName);

        public void ConfigureImmediateTimeChange(bool immediate) => immediateTimeChange = immediate;

        public void Configure(
            string configuredSequenceId,
            LocalizedGameText configuredDisplayName,
            StoryConditionSet configuredPrerequisites,
            bool configuredRepeatable,
            NarrativeSlideshowDefinition configuredSlideshow,
            IReadOnlyList<string> configuredUnlockFlags,
            IReadOnlyList<StoryQuestStateEffect>
                configuredQuestEffects,
            string configuredBeginStoryDayId,
            bool configuredSetTimeOfDayPhase,
            TimeOfDayPhase configuredTimeOfDayPhase,
            StoryWeatherEffect configuredWeatherEffect,
            string configuredWeatherId,
            string configuredNextSequenceId,
            bool configuredAutoSaveOnComplete,
            string configuredDestinationSceneName = "",
            string configuredDestinationArrivalId = "",
            bool configuredSaveBeforeSceneTransition = true)
        {
            sequenceId = NormalizeId(configuredSequenceId);
            displayName = configuredDisplayName ??
                new LocalizedGameText();
            prerequisites = configuredPrerequisites ??
                new StoryConditionSet();
            repeatable = configuredRepeatable;
            slideshow = configuredSlideshow;
            unlockFlags = NormalizeIds(configuredUnlockFlags);
            questEffects = configuredQuestEffects != null
                ? new List<StoryQuestStateEffect>(
                    configuredQuestEffects)
                : new List<StoryQuestStateEffect>();
            beginStoryDayId = NormalizeId(
                configuredBeginStoryDayId);
            setTimeOfDayPhase = configuredSetTimeOfDayPhase;
            timeOfDayPhase = configuredTimeOfDayPhase;
            weatherEffect = configuredWeatherEffect;
            weatherId = NormalizeId(configuredWeatherId);
            nextSequenceId = NormalizeId(
                configuredNextSequenceId);
            autoSaveOnComplete = configuredAutoSaveOnComplete;
            destinationSceneName =
                configuredDestinationSceneName?.Trim();
            destinationArrivalId = NormalizeId(
                configuredDestinationArrivalId);
            saveBeforeSceneTransition =
                configuredSaveBeforeSceneTransition;
        }

        public void ConfigureFixedExperience(int amount, IReadOnlyList<string> recipients)
        {
            fixedExperience = amount;
            experienceRecipients = recipients != null ? new List<string>(recipients) : new List<string>();
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(sequenceId))
            {
                error = "Story sequence ID is empty.";
                return false;
            }
            if (slideshow != null && !slideshow.IsValid(out error))
            {
                return false;
            }
            if (dialogue != null && (slideshow != null || !dialogue.IsValid(out error)))
            {
                error = "A story dialogue must be valid and cannot also be a slideshow.";
                return false;
            }
            if (weatherEffect == StoryWeatherEffect.SetOverride &&
                string.IsNullOrWhiteSpace(weatherId))
            {
                error = "A weather override effect requires a weather ID.";
                return false;
            }
            if (HasSceneTransition &&
                string.IsNullOrWhiteSpace(destinationArrivalId))
            {
                error = "A scene transition requires an arrival ID.";
                return false;
            }
            var recipientIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (fixedExperience < 0 || (fixedExperience > 0 && (repeatable || experienceRecipients == null ||
                experienceRecipients.Count == 0)) || (fixedExperience == 0 && experienceRecipients?.Count > 0))
            {
                error = "Fixed experience requires a non-repeatable sequence and explicit recipients.";
                return false;
            }
            if (experienceRecipients != null)
                foreach (string recipient in experienceRecipients)
                    if (string.IsNullOrWhiteSpace(recipient) || !recipientIds.Add(recipient.Trim()))
                    {
                        error = "Fixed experience recipients must be nonempty and unique.";
                        return false;
                    }
            error = string.Empty;
            return true;
        }

        private static List<string> NormalizeIds(
            IReadOnlyList<string> values)
        {
            var result = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (values != null)
            {
                for (int i = 0; i < values.Count; i++)
                {
                    string value = NormalizeId(values[i]);
                    if (!string.IsNullOrEmpty(value) &&
                        known.Add(value))
                    {
                        result.Add(value);
                    }
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            sequenceId = NormalizeId(sequenceId);
            displayName ??= new LocalizedGameText();
            prerequisites ??= new StoryConditionSet();
            unlockFlags = NormalizeIds(unlockFlags);
            questEffects ??= new List<StoryQuestStateEffect>();
            experienceRecipients ??= new List<string>();
            beginStoryDayId = NormalizeId(beginStoryDayId);
            weatherId = NormalizeId(weatherId);
            nextSequenceId = NormalizeId(nextSequenceId);
            destinationSceneName = destinationSceneName?.Trim();
            destinationArrivalId = NormalizeId(destinationArrivalId);
        }
    }
}
