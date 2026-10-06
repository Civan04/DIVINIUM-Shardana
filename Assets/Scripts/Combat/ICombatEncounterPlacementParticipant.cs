using DiviniumShardana.SaveSystem;

namespace DiviniumShardana.Combat
{
    public interface ICombatEncounterPlacementParticipant
    {
        IGameSaveParticipant PlacementSaveOwner { get; }
    }
}
