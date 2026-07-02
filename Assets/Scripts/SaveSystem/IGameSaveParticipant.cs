namespace DiviniumShardana.SaveSystem
{
    public interface IGameSaveParticipant
    {
        void CaptureSave(GameSaveData saveData);
        void RestoreSave(GameSaveData saveData);
    }
}
