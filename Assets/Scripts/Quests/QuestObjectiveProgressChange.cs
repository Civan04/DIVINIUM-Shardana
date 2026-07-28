namespace DiviniumShardana.Quests
{
    public sealed class QuestObjectiveProgressChange
    {
        public QuestObjectiveProgressChange(
            string questId,
            string objectiveId,
            int previousAmount,
            int currentAmount,
            int requiredAmount,
            bool objectiveCompleted)
        {
            QuestId = questId;
            ObjectiveId = objectiveId;
            PreviousAmount = previousAmount;
            CurrentAmount = currentAmount;
            RequiredAmount = requiredAmount;
            ObjectiveCompleted = objectiveCompleted;
        }

        public string QuestId { get; }
        public string ObjectiveId { get; }
        public int PreviousAmount { get; }
        public int CurrentAmount { get; }
        public int RequiredAmount { get; }
        public int AmountAdded => CurrentAmount - PreviousAmount;
        public bool ObjectiveCompleted { get; }
        public bool QuestCompleted { get; internal set; }
    }
}
