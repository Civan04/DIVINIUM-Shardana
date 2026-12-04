using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using DiviniumShardana.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneQuestTests
    {
        private GameObject root;
        private QuestLogSaveComponent log;
        private QuestCatalog catalog;
        private QuestDefinition temporaryDefinition;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Quest revision tests");
            log = root.AddComponent<QuestLogSaveComponent>();
            catalog = ScriptableObject.CreateInstance<QuestCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(catalog);
            if (temporaryDefinition != null) Object.DestroyImmediate(temporaryDefinition);
        }

        [Test]
        public void ChapterQuestHasNoOptionalChecklistAndClosesOnlyAtTheDurableCut()
        {
            var quest = LoadChapter();
            Assert.That(quest.Objectives.Count, Is.EqualTo(9));
            Assert.That(quest.Objectives.Select(goal => goal.ObjectiveId), Does.Not.Contain("gf01_cell_wall"));
            Assert.That(quest.Objectives.Any(goal => goal.TargetId.Contains("elite") || goal.TargetId.Contains("shortcut")), Is.False);
            var closing = quest.FindObjective(ChapterOneQuestContentBuilder.ClosingObjectiveId);
            Assert.That(closing.ObjectiveKind, Is.EqualTo(QuestObjectiveKind.CompleteStorySequence));
            Assert.That(closing.TargetId, Is.EqualTo(ChapterOneShelterContentBuilder.ClosureId));
            Assert.That(quest.Objectives.Any(goal => goal.TargetId == ChapterOneContentBuilder.SaDomuEveningDialogueId), Is.False);
            Assert.That(quest.Rewards.FixedExperience, Is.Zero);
            Assert.That(quest.Rewards.ExpectedLevelExperienceFraction, Is.Zero);
            Assert.That(quest.Rewards.Bronze, Is.Zero); Assert.That(quest.Rewards.Items, Is.Empty);
        }

        [Test]
        public void RoundedPercentageCannotCompleteAnUnfinishedGoal()
        {
            ConfigureTemporary(400);
            log.SetQuestState("test", QuestSaveState.Active);
            log.SetObjectiveProgress("test", "current", 399);
            var quest = log.FindQuest("test");
            Assert.That(quest.progressPercent, Is.EqualTo(99));
            Assert.That(quest.state, Is.EqualTo(QuestSaveState.Active));
            Assert.That(log.TrackQuest("test"), Is.True);
            log.SetObjectiveProgress("test", "current", 400);
            Assert.That(quest.state, Is.EqualTo(QuestSaveState.Completed));
            Assert.That(log.TrackedQuestId, Is.Empty);
        }

        [Test]
        public void RetiredObjectivesArePreservedButDoNotBlockCurrentGoals()
        {
            ConfigureTemporary();
            var data = new GameSaveData();
            data.quests.Add(new QuestSaveData { questId = "test", state = QuestSaveState.Active,
                objectives = new List<QuestObjectiveSaveData> { new QuestObjectiveSaveData {
                    objectiveId = "retired", requiredAmount = 3, currentAmount = 1 } } });
            log.RestoreSave(data);
            log.SetObjectiveProgress("test", "current", 1);
            Assert.That(log.FindQuest("test").state, Is.EqualTo(QuestSaveState.Completed));
            var captured = new GameSaveData(); log.CaptureSave(captured);
            var retired = captured.quests.Single().objectives.Single(goal => goal.objectiveId == "retired");
            Assert.That(retired.currentAmount, Is.EqualTo(1)); Assert.That(retired.requiredAmount, Is.EqualTo(3));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyActiveChapterUsesRealClosureReceiptNotOldDialogueGoal(bool cutCompleted)
        {
            ConfigureChapter();
            var data = LegacyChapter(cutCompleted);
            log.RestoreSave(data);
            var quest = log.FindQuest(ChapterOneContentBuilder.QuestId);
            Assert.That(quest.state, Is.EqualTo(cutCompleted ? QuestSaveState.Completed : QuestSaveState.Active));
            Assert.That(quest.objectives.Single(goal => goal.objectiveId == "gf01_first_evening").completed, Is.True);
            Assert.That(quest.objectives.Single(goal => goal.objectiveId == "gf01_leave_cells").completed, Is.True);
            Assert.That(quest.objectives.Single(goal => goal.objectiveId == ChapterOneQuestContentBuilder.ClosingObjectiveId).completed, Is.EqualTo(cutCompleted));
            Assert.That(data.bronze, Is.EqualTo(73));
            if (!cutCompleted)
            {
                Assert.That(log.ApplyObjectiveEvent(QuestObjectiveKind.CompleteDialogue,
                    ChapterOneContentBuilder.SaDomuEveningDialogueId), Is.Empty);
                Assert.That(quest.state, Is.EqualTo(QuestSaveState.Active));
                log.ApplyObjectiveEvent(QuestObjectiveKind.CompleteStorySequence, ChapterOneShelterContentBuilder.ClosureId);
                Assert.That(quest.state, Is.EqualTo(QuestSaveState.Completed));
            }
            Assert.That(log.TryMarkRewardsClaimed(quest.questId), Is.True);
            Assert.That(log.TryMarkRewardsClaimed(quest.questId), Is.False);
        }

        [Test]
        public void AlreadyCompletedLegacyChapterIsNotResetOrPaidAgain()
        {
            ConfigureChapter();
            var data = LegacyChapter(false);
            data.quests[0].state = QuestSaveState.Completed;
            data.quests[0].rewardsClaimed = true;
            log.RestoreSave(data);
            Assert.That(log.FindQuest(ChapterOneContentBuilder.QuestId).state, Is.EqualTo(QuestSaveState.Completed));
            Assert.That(log.TryMarkRewardsClaimed(ChapterOneContentBuilder.QuestId), Is.False);
            Assert.That(log.FindQuest(ChapterOneContentBuilder.QuestId).progressPercent, Is.EqualTo(100));
        }

        [TestCase(QuestSaveState.Active, 1, true)]
        [TestCase(QuestSaveState.Active, 2, false)]
        [TestCase(QuestSaveState.Failed, 1, false)]
        public void SequenceReceiptOnlyReconcilesSingleActiveCompletionGoals(QuestSaveState state, int amount, bool completed)
        {
            ConfigureTemporary(amount, QuestObjectiveKind.CompleteStorySequence);
            var data = new GameSaveData();
            data.quests.Add(new QuestSaveData { questId = "test", state = state });
            data.customData.Add(new SaveKeyValue { key = "story.flow.completed.sequence", value = "1" });
            log.RestoreSave(data);
            Assert.That(log.FindQuest("test").objectives.Single().completed, Is.EqualTo(completed));
            Assert.That(log.FindQuest("test").state, Is.EqualTo(completed ? QuestSaveState.Completed : state));
        }

        [Test]
        public void UnavailableDefinitionPreservesUnknownQuestAndItsProgress()
        {
            var data = new GameSaveData();
            data.quests.Add(new QuestSaveData { questId = "future", state = QuestSaveState.Active,
                objectives = new List<QuestObjectiveSaveData> { new QuestObjectiveSaveData {
                    objectiveId = "future.goal", requiredAmount = 400, currentAmount = 399 } } });
            log.RestoreSave(data);
            Assert.That(log.FindQuest("future").progressPercent, Is.EqualTo(99));
            Assert.That(log.FindQuest("future").state, Is.EqualTo(QuestSaveState.Active));
        }

        [TestCase(QuestSaveState.Active,1,"1",true)]
        [TestCase(QuestSaveState.Active,2,"1",false)]
        [TestCase(QuestSaveState.Failed,1,"1",false)]
        [TestCase(QuestSaveState.Active,1,"0",false)]
        public void OnlyDurableSingleInteractionReceiptsReconcileActiveGoals(QuestSaveState state,int amount,string receipt,bool completed)
        {
            ConfigureTemporary(amount);
            var data=new GameSaveData();data.quests.Add(new QuestSaveData{questId="test",state=state});
            data.customData.Add(new SaveKeyValue{key="world.exploration.interaction.sequence",value=receipt});
            log.RestoreSave(data);
            Assert.That(log.FindQuest("test").objectives.Single().completed,Is.EqualTo(completed));
            Assert.That(log.FindQuest("test").state,Is.EqualTo(completed?QuestSaveState.Completed:state));
            Assert.That(log.FindQuest("test").rewardsClaimed,Is.False);
        }

        [Test]
        public void OrdinaryContextualCommandReportsItsGoalOnlyOnFirstCompletion()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            root=new GameObject("Isolated contextual quest");log=root.AddComponent<QuestLogSaveComponent>();
            if(catalog!=null)Object.DestroyImmediate(catalog);catalog=ScriptableObject.CreateInstance<QuestCatalog>();
            ConfigureTemporary(2);log.SetQuestState("test",QuestSaveState.Active);
            var audioInstance=typeof(UIAudioService).GetField("instance",BindingFlags.Static|BindingFlags.NonPublic);
            var beforeAudio=audioInstance.GetValue(null);audioInstance.SetValue(null,root.AddComponent<UIAudioService>());
            try
            {
                var world=root.AddComponent<ExplorationStateSaveComponent>();
                var action=root.AddComponent<ContextualWorldInteractable>();action.Configure("sequence",false,null,null,null,world);
                Assert.That(action.CanInteract(root),Is.True);action.Interact(root);
                Assert.That(world.IsInteractionCompleted("sequence"),Is.True);
                Assert.That(log.FindQuest("test").objectives.Single().currentAmount,Is.EqualTo(1));
                action.Interact(root);
                Assert.That(log.FindQuest("test").objectives.Single().currentAmount,Is.EqualTo(1));
                Assert.That(log.FindQuest("test").state,Is.EqualTo(QuestSaveState.Active));
            }
            finally
            {
                audioInstance.SetValue(null,beforeAudio);
            }
        }

        private void ConfigureTemporary(int amount = 1, QuestObjectiveKind kind = QuestObjectiveKind.Interaction)
        {
            temporaryDefinition = ScriptableObject.CreateInstance<QuestDefinition>();
            var goal = new QuestObjectiveDefinition();
            goal.Configure("current", "", "", amount, configuredKind: kind, configuredTargetId: "sequence");
            temporaryDefinition.Configure("test", QuestCategory.Main, "", "", "", "", "", "", 1,
                new[] { goal }, new QuestRewardDefinition());
            catalog.Configure(new[] { temporaryDefinition }); log.Configure(catalog);
        }

        private void ConfigureChapter() { catalog.Configure(new[] { LoadChapter() }); log.Configure(catalog); }
        private static QuestDefinition LoadChapter() => AssetDatabase.LoadAssetAtPath<QuestDefinition>(ChapterOneQuestContentBuilder.QuestPath);
        private static GameSaveData LegacyChapter(bool closed)
        {
            var data = new GameSaveData { bronze = 73 };
            var goals = LoadChapter().Objectives.Where(goal => goal.ObjectiveId != "gf01_leave_cells" &&
                goal.ObjectiveId != ChapterOneQuestContentBuilder.ClosingObjectiveId)
                .Select(goal => new QuestObjectiveSaveData { objectiveId = goal.ObjectiveId, requiredAmount = 1, currentAmount = 1, completed = true }).ToList();
            goals.Add(new QuestObjectiveSaveData { objectiveId = "gf01_first_evening", requiredAmount = 1, currentAmount = 1, completed = true });
            goals.Add(new QuestObjectiveSaveData { objectiveId = "gf01_cell_wall", requiredAmount = 1 });
            data.quests.Add(new QuestSaveData { questId = ChapterOneContentBuilder.QuestId, state = QuestSaveState.Active, objectives = goals });
            data.customData.Add(new SaveKeyValue { key = "story.flow.completed." + ChapterOneContentBuilder.CellsSequenceId, value = "1" });
            if (closed) data.customData.Add(new SaveKeyValue { key = "story.flow.completed." + ChapterOneShelterContentBuilder.ClosureId, value = "1" });
            return data;
        }
    }
}
