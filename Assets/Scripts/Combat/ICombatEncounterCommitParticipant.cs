using DiviniumShardana.SaveSystem;

namespace DiviniumShardana.Combat
{
    public interface ICombatEncounterCommitParticipant
    {
        string OutcomeCommitId { get; }
        IGameSaveParticipant OutcomeSaveOwner { get; }
        bool StageCombatOutcome(EncounterDefinition encounter, CombatOutcomeCommitResult result);
    }
}
