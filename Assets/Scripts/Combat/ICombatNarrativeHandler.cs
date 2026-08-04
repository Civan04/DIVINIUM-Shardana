namespace DiviniumShardana.Combat
{
    public enum CombatNarrativeFlow
    {
        ResumeCombat,
        CompleteEncounter
    }

    public readonly struct CombatNarrativeRequest
    {
        public CombatNarrativeRequest(
            string sequenceId,
            CombatNarrativeFlow flow)
        {
            SequenceId = sequenceId;
            Flow = flow;
        }

        public string SequenceId { get; }
        public CombatNarrativeFlow Flow { get; }
        public bool IsValid =>
            !string.IsNullOrWhiteSpace(SequenceId);
    }

    public interface ICombatNarrativeHandler
    {
        void OnCombatEncounterStarted(
            EncounterDefinition encounter,
            CombatSession session);

        bool TryCreateNarrativeRequest(
            EncounterDefinition encounter,
            CombatSession session,
            CombatActionSelection action,
            CombatActionResolution resolution,
            out CombatNarrativeRequest request);

        bool TryGetRequiredTechniqueId(
            EncounterDefinition encounter,
            CombatSession session,
            CombatantState actor,
            out string techniqueId);

        void OnCombatNarrativeFinished(
            CombatNarrativeRequest request,
            bool sequenceCompleted);
    }
}
