using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public enum CombatNarrativeTriggerKind
    {
        CombatantHealthAtOrBelow,
        OffensiveAction
    }

    [Serializable]
    public sealed class CombatNarrativeBeat
    {
        [SerializeField] private string sequenceId;
        [SerializeField] private CombatNarrativeFlow flow;
        [SerializeField] private CombatNarrativeTriggerKind triggerKind;
        [SerializeField] private CombatSide actorSide;
        [SerializeField] private string actorDefinitionId;
        [SerializeField, Range(0.01f, 1f)]
        private float healthThreshold = 0.5f;
        [SerializeField] private string requiredProgressFlag;
        [SerializeField] private string requiredObservedTechniqueId;
        [SerializeField] private string skipIfProgressFlag;
        [SerializeField] private bool fullyRecoverPartyOnCompletion;

        public string SequenceId => sequenceId;
        public CombatNarrativeFlow Flow => flow;
        public CombatNarrativeTriggerKind TriggerKind => triggerKind;
        public CombatSide ActorSide => actorSide;
        public string ActorDefinitionId => actorDefinitionId;
        public float HealthThreshold =>
            Mathf.Clamp(healthThreshold, 0.01f, 1f);
        public string RequiredProgressFlag => requiredProgressFlag;
        public string RequiredObservedTechniqueId =>
            requiredObservedTechniqueId;
        public string SkipIfProgressFlag => skipIfProgressFlag;
        public bool FullyRecoverPartyOnCompletion =>
            fullyRecoverPartyOnCompletion;

        public void Configure(
            string configuredSequenceId,
            CombatNarrativeFlow configuredFlow,
            CombatNarrativeTriggerKind configuredTriggerKind,
            CombatSide configuredActorSide,
            string configuredActorDefinitionId = "",
            float configuredHealthThreshold = 0.5f,
            string configuredRequiredProgressFlag = "",
            string configuredRequiredObservedTechniqueId = "",
            string configuredSkipIfProgressFlag = "",
            bool configuredFullyRecoverPartyOnCompletion = false)
        {
            sequenceId = NormalizeId(configuredSequenceId);
            flow = configuredFlow;
            triggerKind = configuredTriggerKind;
            actorSide = configuredActorSide;
            actorDefinitionId = NormalizeId(
                configuredActorDefinitionId);
            healthThreshold = Mathf.Clamp(
                configuredHealthThreshold,
                0.01f,
                1f);
            requiredProgressFlag =
                configuredRequiredProgressFlag?.Trim();
            requiredObservedTechniqueId = NormalizeId(
                configuredRequiredObservedTechniqueId);
            skipIfProgressFlag =
                configuredSkipIfProgressFlag?.Trim();
            fullyRecoverPartyOnCompletion =
                configuredFullyRecoverPartyOnCompletion;
        }

        internal void Normalize()
        {
            sequenceId = NormalizeId(sequenceId);
            actorDefinitionId = NormalizeId(actorDefinitionId);
            healthThreshold = Mathf.Clamp(
                healthThreshold,
                0.01f,
                1f);
            requiredProgressFlag = requiredProgressFlag?.Trim();
            requiredObservedTechniqueId = NormalizeId(
                requiredObservedTechniqueId);
            skipIfProgressFlag = skipIfProgressFlag?.Trim();
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }

    [DisallowMultipleComponent]
    public sealed class CombatNarrativeDirector :
        MonoBehaviour,
        ICombatNarrativeHandler
    {
        [SerializeField] private EncounterDefinition encounter;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private List<CombatNarrativeBeat> beats =
            new List<CombatNarrativeBeat>();
        [SerializeField] private List<LocalizedGameText> tutorialTexts =
            new List<LocalizedGameText>();

        private readonly HashSet<string> observedTechniqueIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int nextBeatIndex;
        private int pendingBeatIndex = -1;

        public EncounterDefinition Encounter => encounter;
        public IReadOnlyList<CombatNarrativeBeat> Beats => beats;
        public int NextBeatIndex => nextBeatIndex;
        public IReadOnlyList<LocalizedGameText> TutorialTexts => tutorialTexts;

        public void ConfigureTutorial(IReadOnlyList<LocalizedGameText> texts)
        {
            tutorialTexts = texts != null ? new List<LocalizedGameText>(texts) : new List<LocalizedGameText>();
        }

        public string GetExecutedTechniqueTutorial(string techniqueId)
        {
            if (tutorialTexts.Count != 10 || string.IsNullOrWhiteSpace(techniqueId)) return null;
            for (int i = 0; i < beats.Count; i++)
            {
                if (string.Equals(beats[i]?.RequiredObservedTechniqueId, techniqueId, StringComparison.OrdinalIgnoreCase))
                    return tutorialTexts[9].Resolve();
            }
            return null;
        }

        public void Configure(
            EncounterDefinition configuredEncounter,
            IReadOnlyList<CombatNarrativeBeat> configuredBeats,
            GameProgressSaveComponent configuredProgress = null)
        {
            encounter = configuredEncounter;
            progress = configuredProgress;
            beats = configuredBeats != null
                ? new List<CombatNarrativeBeat>(configuredBeats)
                : new List<CombatNarrativeBeat>();
            NormalizeBeats();
        }

        public void OnCombatEncounterStarted(
            EncounterDefinition startedEncounter,
            CombatSession session)
        {
            nextBeatIndex = 0;
            pendingBeatIndex = -1;
            observedTechniqueIds.Clear();
            ResolveProgress();
            SkipCompletedBeats();
        }

        public bool TryCreateNarrativeRequest(
            EncounterDefinition activeEncounter,
            CombatSession session,
            CombatActionSelection action,
            CombatActionResolution resolution,
            out CombatNarrativeRequest request)
        {
            request = default;
            if (session == null ||
                action == null ||
                pendingBeatIndex >= 0 ||
                encounter != null && activeEncounter != encounter)
            {
                return false;
            }

            ObserveTechnique(action, resolution);
            ResolveProgress();
            SkipCompletedBeats();
            if (nextBeatIndex < 0 ||
                nextBeatIndex >= beats.Count)
            {
                return false;
            }

            CombatNarrativeBeat beat = beats[nextBeatIndex];
            if (beat == null ||
                !HasRequiredProgress(beat) ||
                !HasObservedRequiredTechnique(beat) ||
                !MatchesTrigger(beat, session, action, resolution))
            {
                return false;
            }

            request = new CombatNarrativeRequest(
                beat.SequenceId,
                beat.Flow,
                beat.FullyRecoverPartyOnCompletion);
            if (!request.IsValid)
            {
                return false;
            }

            pendingBeatIndex = nextBeatIndex;
            return true;
        }

        public void OnCombatNarrativeFinished(
            CombatNarrativeRequest request,
            bool sequenceCompleted)
        {
            if (pendingBeatIndex < 0)
            {
                return;
            }

            if (sequenceCompleted)
            {
                nextBeatIndex = pendingBeatIndex + 1;
            }
            pendingBeatIndex = -1;
            SkipCompletedBeats();
        }

        public bool TryGetRequiredTechniqueId(
            EncounterDefinition activeEncounter,
            CombatSession session,
            CombatantState actor,
            out string techniqueId)
        {
            techniqueId = string.Empty;
            if (session == null ||
                actor?.CharacterDefinition == null ||
                pendingBeatIndex >= 0 ||
                encounter != null && activeEncounter != encounter)
            {
                return false;
            }

            ResolveProgress();
            SkipCompletedBeats();
            if (nextBeatIndex < 0 ||
                nextBeatIndex >= beats.Count)
            {
                return false;
            }

            CombatNarrativeBeat beat = beats[nextBeatIndex];
            string requiredId =
                beat?.RequiredObservedTechniqueId;
            if (string.IsNullOrWhiteSpace(requiredId) ||
                observedTechniqueIds.Contains(requiredId) ||
                !HasRequiredProgress(beat))
            {
                return false;
            }

            IReadOnlyList<TechniqueDefinition> techniques =
                actor.CharacterDefinition.Techniques;
            for (int i = 0; i < techniques.Count; i++)
            {
                if (string.Equals(
                        techniques[i]?.TechniqueId,
                        requiredId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    TechniqueDefinition technique = techniques[i];
                    if (!session.IsTechniqueAvailable(actor, technique) ||
                        actor.IsTechniqueBlocked || actor.IsDefeated ||
                        technique.OncePerBattle && actor.HasUsedTechnique(requiredId) ||
                        actor.Energy < actor.GetTechniqueCost(technique))
                    {
                        return false;
                    }
                    techniqueId = technique.TechniqueId;
                    return true;
                }
            }
            return false;
        }

        private bool MatchesTrigger(
            CombatNarrativeBeat beat,
            CombatSession session,
            CombatActionSelection action,
            CombatActionResolution resolution)
        {
            switch (beat.TriggerKind)
            {
                case CombatNarrativeTriggerKind.CombatantHealthAtOrBelow:
                    return IsHealthAtOrBelow(beat, session);
                case CombatNarrativeTriggerKind.OffensiveAction:
                    CombatantState actor = session.FindCombatant(
                        action.ActorRuntimeId);
                    return MatchesActor(beat, actor) &&
                        IsOffensiveAction(action) && resolution != null &&
                        resolution.Events.Exists(combatEvent =>
                            combatEvent.ActorRuntimeId == action.ActorRuntimeId &&
                            (combatEvent.Kind == CombatEventKind.Damage || combatEvent.Kind == CombatEventKind.Miss));
                default:
                    return false;
            }
        }

        private static bool IsHealthAtOrBelow(
            CombatNarrativeBeat beat,
            CombatSession session)
        {
            IReadOnlyList<CombatantState> combatants =
                beat.ActorSide == CombatSide.Party
                    ? session.Party
                    : session.Enemies;
            for (int i = 0; i < combatants.Count; i++)
            {
                CombatantState combatant = combatants[i];
                if (!MatchesActor(beat, combatant) ||
                    combatant.IsDefeated)
                {
                    continue;
                }

                return combatant.CurrentHealth /
                    (float)combatant.MaximumHealth <=
                    beat.HealthThreshold;
            }
            return false;
        }

        private static bool MatchesActor(
            CombatNarrativeBeat beat,
            CombatantState actor)
        {
            return actor != null &&
                !actor.IsDefeated &&
                actor.Side == beat.ActorSide &&
                (string.IsNullOrWhiteSpace(
                     beat.ActorDefinitionId) ||
                 string.Equals(
                     actor.DefinitionId,
                     beat.ActorDefinitionId,
                     StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsOffensiveAction(
            CombatActionSelection action)
        {
            return action.Command == CombatCommandType.Attack ||
                action.Command == CombatCommandType.Technique &&
                action.Technique?.HasDirectDamage == true;
        }

        private void ObserveTechnique(CombatActionSelection action, CombatActionResolution resolution)
        {
            if (action.Command == CombatCommandType.Technique &&
                !string.IsNullOrWhiteSpace(resolution?.ExecutedTechniqueId) &&
                string.Equals(action.Technique?.TechniqueId, resolution.ExecutedTechniqueId,
                    StringComparison.OrdinalIgnoreCase))
            {
                observedTechniqueIds.Add(
                    action.Technique.TechniqueId);
            }
        }

        private bool HasRequiredProgress(
            CombatNarrativeBeat beat)
        {
            return string.IsNullOrWhiteSpace(
                       beat.RequiredProgressFlag) ||
                progress?.HasFlag(
                    beat.RequiredProgressFlag) == true;
        }

        private bool HasObservedRequiredTechnique(
            CombatNarrativeBeat beat)
        {
            return string.IsNullOrWhiteSpace(
                       beat.RequiredObservedTechniqueId) ||
                observedTechniqueIds.Contains(
                    beat.RequiredObservedTechniqueId);
        }

        private void SkipCompletedBeats()
        {
            while (pendingBeatIndex < 0 &&
                   nextBeatIndex >= 0 &&
                   nextBeatIndex < beats.Count)
            {
                CombatNarrativeBeat beat = beats[nextBeatIndex];
                if (beat == null ||
                    !string.IsNullOrWhiteSpace(
                        beat.SkipIfProgressFlag) &&
                    progress?.HasFlag(
                        beat.SkipIfProgressFlag) == true)
                {
                    nextBeatIndex++;
                    continue;
                }
                break;
            }
        }

        private void ResolveProgress()
        {
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
        }

        private void NormalizeBeats()
        {
            beats ??= new List<CombatNarrativeBeat>();
            for (int i = beats.Count - 1; i >= 0; i--)
            {
                if (beats[i] == null)
                {
                    beats.RemoveAt(i);
                    continue;
                }
                beats[i].Normalize();
            }
        }

        private void OnValidate()
        {
            NormalizeBeats();
        }
    }
}
