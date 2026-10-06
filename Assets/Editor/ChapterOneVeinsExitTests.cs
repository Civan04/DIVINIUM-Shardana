using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneVeinsExitTests
    {
        private static StorySequenceDefinition Exit => AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(
            "Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset");

        [Test]
        public void ExitIsFixedIndividualGrantWithoutLogoHomeHealOrRepeat()
        {
            Assert.That(Exit.IsValid(out string error), Is.True, error);
            Assert.That(Exit.SequenceId, Is.EqualTo(ChapterOneContentBuilder.VeinsExitSequenceId));
            Assert.That(Exit.FixedExperience, Is.EqualTo(122));
            Assert.That(Exit.ExperienceRecipients, Is.EquivalentTo(new[] { "kaelo", "jonah" }));
            Assert.That(Exit.Repeatable, Is.False);
            Assert.That(Exit.Slideshow, Is.Null);
            Assert.That(Exit.UnlockFlags, Is.EquivalentTo(new[] { GameProgressFlags.VeinsCleared.ToLowerInvariant() }));
            Assert.That(Exit.QuestEffects, Is.Empty);
            Assert.That(Exit.SetTimeOfDayPhase, Is.True);
            Assert.That(Exit.TimeOfDayPhase, Is.EqualTo(DiviniumShardana.World.TimeOfDayPhase.Dawn));
            Assert.That(Exit.DestinationSceneName, Is.EqualTo("Chapter01_Veins"));
            Assert.That(Exit.DestinationArrivalId, Is.EqualTo(ChapterOneVeinsContentBuilder.ExteriorArrivalId));
            Assert.That(Exit.NextSequenceId, Is.Empty);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)]
        public void EveryCombinationOfOptionalActivitiesAllowsTheExit(int optionalMask)
        {
            var root = new GameObject("Threshold conditions fixture");
            try
            {
                var progress = root.AddComponent<GameProgressSaveComponent>(); progress.UnlockFlag(GameProgressFlags.JonahJoined);
                var world = root.AddComponent<ExplorationStateSaveComponent>(); var puzzles = root.AddComponent<PuzzleStateSaveComponent>();
                foreach (string id in new[] { ChapterOneVeinsContentBuilder.FirstBattitoId, ChapterOneVeinsContentBuilder.GalleryId, ChapterOneVeinsContentBuilder.DamId })
                    world.MarkInteractionCompleted(id);
                foreach (string id in new[] { "gf01_veins_patrol", ChapterOneVeinsContentBuilder.CheckpointId, ChapterOneVeinsContentBuilder.OutletGuardId })
                    world.MarkEncounterDefeated(id);
                puzzles.MarkPuzzleSolved(ChapterOneVeinsContentBuilder.NodeId);
                if ((optionalMask & 1) != 0) world.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId);
                if ((optionalMask & 2) != 0) world.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.ReturnShortcutId);
                if ((optionalMask & 4) != 0) world.MarkEncounterDefeated(ChapterOneVeinsContentBuilder.MaintenanceEliteId);
                var context = new StoryConditionContext(progress, null, null, null, world, null, puzzles, null);
                Assert.That(StoryConditionEvaluator.Evaluate(Exit.Prerequisites, context), Is.True);
                Assert.That(Exit.Prerequisites.Conditions.Count, Is.EqualTo(8));
                foreach (var condition in Exit.Prerequisites.Conditions)
                {
                    var remaining = new StoryConditionSet(); remaining.Configure(StoryConditionMatchMode.All, new[] { condition });
                    Assert.That(StoryConditionEvaluator.Evaluate(remaining, context), Is.True);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ThresholdIsSeparateFromDamWithUniqueSupportedExteriorArrivalAndNoReturnGap()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var threshold = nodes.Select(node => node.GetComponent<WorldStoryThreshold>()).Single(value => value != null);
                Assert.That(threshold.Sequence, Is.SameAs(Exit));
                Assert.That(threshold.GetComponent<BoxCollider>().isTrigger, Is.True);
                Assert.That(threshold.transform.position.z, Is.GreaterThan(nodes.Single(node => node.name == "Final Dam Controls").position.z + 4f));
                var arrival = nodes.Select(node => node.GetComponent<SceneArrivalPoint>())
                    .Single(value => value != null && value.ArrivalId == ChapterOneVeinsContentBuilder.ExteriorArrivalId);
                Assert.That(arrival.ArrivalPosition.z, Is.GreaterThan(threshold.transform.position.z + 1f));
                var floor = nodes.Single(node => node.name == "Suolo esterno delle Bocche").GetComponent<BoxCollider>();
                Assert.That(floor.bounds.Contains(arrival.ArrivalPosition - Vector3.up * 0.1f), Is.True);
                Assert.That(nodes.Single(node => node.name == "Confine definitivo delle Vene").GetComponent<BoxCollider>().bounds.size.x,
                    Is.GreaterThanOrEqualTo(threshold.GetComponent<BoxCollider>().size.x));
                Assert.That(nodes.Any(node => node.name == "Limite temporaneo della soglia esterna"), Is.False);
                var data = new SerializedObject(threshold);
                Assert.That(data.FindProperty("warning.entryKey").stringValue, Is.EqualTo("TXT_ND_C1_016_UI_01"));
                Assert.That(data.FindProperty("recordedReward.entryKey").stringValue, Is.EqualTo("TXT_ND_C1_016_UI_02"));
                Assert.That(data.FindProperty("storyFlow").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("prompt").objectReferenceValue, Is.Not.Null);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(-1, "kaelo")] [TestCase(0, "kaelo")] [TestCase(122, "")]
        [TestCase(122, "kaelo,kaelo")] [TestCase(122, "kaelo, KAELO")]
        public void InvalidGrantIsRejectedInsteadOfSilentlyRemovingRecipients(int amount, string ids)
        {
            var sequence = ScriptableObject.CreateInstance<StorySequenceDefinition>();
            try
            {
                sequence.Configure("grant_test", null, null, false, null, null, null, "", false,
                    TimeOfDayPhase.Night, StoryWeatherEffect.NoChange, "", "", false);
                sequence.ConfigureFixedExperience(amount, ids.Split(','));
                Assert.That(sequence.IsValid(out _), Is.False);
            }
            finally { Object.DestroyImmediate(sequence); }
        }

        [TestCase(false)] [TestCase(true)]
        public void ExistingSequencesDefaultToNoGrantAndRepeatableGrantsAreInvalid(bool repeatable)
        {
            var sequence = ScriptableObject.CreateInstance<StorySequenceDefinition>();
            try
            {
                sequence.Configure("grant_test", null, null, repeatable, null, null, null, "", false,
                    TimeOfDayPhase.Night, StoryWeatherEffect.NoChange, "", "", false);
                Assert.That(sequence.FixedExperience, Is.Zero);
                Assert.That(sequence.IsValid(out _), Is.True);
                sequence.ConfigureFixedExperience(122, new[] { "kaelo", "jonah" });
                Assert.That(sequence.IsValid(out _), Is.EqualTo(!repeatable));
            }
            finally { Object.DestroyImmediate(sequence); }
        }
    }
}
