using System.Linq;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameProgressTests
    {
        [Test]
        public void PlayableProgressExcludesOptionalRetiredAndPrototypeQuests()
        {
            var definition = Resources.Load<GameProgressDefinition>("GameProgress");
            Assert.That(definition, Is.Not.Null);
            Assert.That(definition.StoryQuests.Select(q => q.QuestId), Is.EqualTo(new[] { ChapterOneContentBuilder.QuestId }));
            var data = new GameSaveData { progressPercent = 0 };
            data.quests.Add(new QuestSaveData { questId = ChapterOneContentBuilder.QuestId, state = QuestSaveState.Active, progressPercent = 44 });
            foreach (string id in new[] { "gf01_quiet_waters", "gf01_examine_cell", "prototype_orientation" })
                data.quests.Add(new QuestSaveData { questId = id, state = QuestSaveState.Completed, progressPercent = 100 });
            Assert.That(data.ToMetadata().progressPercent, Is.EqualTo(44));
            Assert.That(data.progressPercent, Is.Zero, "Reading metadata must not overwrite the stored snapshot");
            data.quests.RemoveAt(0);
            data.progressPercent = 17;
            Assert.That(data.ToMetadata().progressPercent, Is.EqualTo(17), "Preserve progress outside the authored campaign");
        }

        [Test]
        public void LiveProgressCaptureAndRestoreFollowTheActualChapterObjectives()
        {
            var root = new GameObject("Live progress fixture");
            try
            {
                var log = root.AddComponent<QuestLogSaveComponent>();
                log.Configure(AssetDatabase.LoadAssetAtPath<QuestCatalog>("Assets/GameData/Quests/QuestCatalog.asset"));
                var progress = root.AddComponent<GameProgressSaveComponent>();
                log.SetQuestState(ChapterOneContentBuilder.QuestId, QuestSaveState.Active);
                var quest = log.FindQuest(ChapterOneContentBuilder.QuestId);
                Assert.That(progress.ProgressPercent, Is.Zero);
                var definition = Resources.Load<GameProgressDefinition>("GameProgress").StoryQuests.Single();
                GameSaveData partial = null;
                for (int i = 0; i < definition.Objectives.Count; i++)
                {
                    log.SetObjectiveProgress(quest.questId, definition.Objectives[i].ObjectiveId, definition.Objectives[i].RequiredAmount);
                    Assert.That(progress.ProgressPercent, Is.EqualTo(quest.progressPercent));
                    var snapshot = new GameSaveData();
                    progress.CaptureSave(snapshot); log.CaptureSave(snapshot);
                    Assert.That(snapshot.progressPercent, Is.EqualTo(quest.progressPercent));
                    Assert.That(snapshot.ToMetadata().progressPercent, Is.EqualTo(quest.progressPercent));
                    if (i == 3) partial = snapshot;
                }
                Assert.That(progress.ProgressPercent, Is.EqualTo(100));
                partial.progressPercent = 0;
                progress.RestoreSave(partial); log.RestoreSave(partial);
                Assert.That(progress.ProgressPercent, Is.EqualTo(partial.quests.Single(q => q.questId == quest.questId).progressPercent));
                Assert.That(progress.ProgressPercent, Is.InRange(1, 99));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ExtraChaptersCanBeAuthoredWithoutCountingDuplicatesOrRoundingToPrematureCompletion()
        {
            var first = Resources.Load<GameProgressDefinition>("GameProgress").StoryQuests.Single();
            var second = Object.Instantiate(first);
            var definition = ScriptableObject.CreateInstance<GameProgressDefinition>();
            try
            {
                var settings = new SerializedObject(second);
                settings.FindProperty("questId").stringValue = "fixture.second_chapter";
                settings.ApplyModifiedPropertiesWithoutUndo();
                definition.Configure(new[] { first, second, first, null });
                var states = new[] {
                    new QuestSaveData { questId = first.QuestId, state = QuestSaveState.Completed },
                    new QuestSaveData { questId = second.QuestId, state = QuestSaveState.Active, progressPercent = 50 }
                };
                Assert.That(definition.Calculate(states), Is.EqualTo(75));
                Assert.That(definition.Calculate(states.Take(1).ToArray()), Is.EqualTo(50));
                states[1].progressPercent = 100;
                Assert.That(definition.Calculate(states), Is.EqualTo(99));
                states[1].state = QuestSaveState.Completed;
                Assert.That(definition.Calculate(states), Is.EqualTo(100));
                Assert.That(definition.Calculate(null, 37), Is.EqualTo(37));
            }
            finally { Object.DestroyImmediate(second); Object.DestroyImmediate(definition); }
        }

        [TestCase("Chapter01_Cells")]
        [TestCase("Chapter01_Arena")]
        [TestCase("Chapter01_Veins")]
        [TestCase("Chapter01_SaDomu")]
        [TestCase("Chapter01_Territory")]
        public void EveryChapterSceneCanResolveItsOwnQuestProgress(string name)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/" + name + ".unity");
            try
            {
                var progress = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameProgressSaveComponent>(true)).Single();
                var log = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<QuestLogSaveComponent>(true)).Single();
                var definition = Resources.Load<GameProgressDefinition>("GameProgress").StoryQuests.Single();
                log.SetQuestState(definition.QuestId, QuestSaveState.Active);
                log.SetObjectiveProgress(definition.QuestId, definition.Objectives[0].ObjectiveId, 1);
                Assert.That(progress.ProgressPercent, Is.EqualTo(log.FindQuest(definition.QuestId).progressPercent));
                Assert.That(progress.ProgressPercent, Is.GreaterThan(0));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
