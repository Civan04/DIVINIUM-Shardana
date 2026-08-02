namespace DiviniumShardana.Combat
{
    public interface ICombatEncounterCompletionHandler
    {
        void OnCombatEncounterCompleted(
            EncounterDefinition encounter,
            CombatOutcomeCommitResult result);
    }
}
