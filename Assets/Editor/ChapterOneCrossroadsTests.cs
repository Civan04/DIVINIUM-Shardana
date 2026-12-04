using System.Linq;
using System.IO;
using DiviniumShardana.Dialogue;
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
    public sealed class ChapterOneCrossroadsTests
    {
        [TestCase(ChapterOneCrossroadsContentBuilder.FlockId, 3, "kaelo,jonah,kaelo")]
        [TestCase(ChapterOneCrossroadsContentBuilder.SightId, 8, "jonah,kaelo,jonah,kaelo,jonah,kaelo,jonah,kaelo")]
        [TestCase(ChapterOneCrossroadsContentBuilder.DiscoveryId, 7, "kaelo,jonah,kaelo,jonah,kaelo,jonah,kaelo")]
        public void ApprovedLinesKeepTheirSpeakersAndOnlyDiscoverySetsTheHouseFlag(string id, int count, string speakers)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + id + ".asset");
            Assert.That(asset.IsValid(out string error), Is.True, error);
            Assert.That(asset.ProtagonistProfile.SpeakerId, Is.EqualTo("kaelo"));
            var lines = asset.Nodes.Where(node => node.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Length, Is.EqualTo(count));
            Assert.That(string.Join(",", lines.Select(node => node.speaker.SpeakerId)), Is.EqualTo(speakers));
            var approved=JsonUtility.FromJson<ChapterOneAlphaClosureBuilder.Script>(File.ReadAllText("Docs/Design/Territorio_1a1/Riva_SaDomu_22_Storyboard_Dialoghi.json")).conversations.Single(c=>c.runtimeOwner==id);
            for (int i = 0; i < count; i++)
            {
                Assert.That(lines[i].text.ItalianFallback, Is.EqualTo(approved.lines[i].text));
                if(!string.IsNullOrEmpty(approved.lines[i].retainedKey))Assert.That(lines[i].nodeId,Is.EqualTo(approved.lines[i].retainedKey));
            }
            var events = asset.Nodes.SelectMany(node => node.events).ToArray();
            if (id == ChapterOneCrossroadsContentBuilder.DiscoveryId)
            {
                Assert.That(events.Length, Is.EqualTo(1)); Assert.That(events[0].type, Is.EqualTo(DialogueEventType.UnlockFlag));
                Assert.That(events[0].key, Is.EqualTo(GameProgressFlags.SaDomuFound));
                Assert.That(lines[0].minimumAdvanceDelay, Is.GreaterThan(0));
                Assert.That(asset.CompletionMessages,Is.Empty);
            }
            else Assert.That(events, Is.Empty);
        }

        [Test]
        public void FlockAndSightDoNotBecomeRequiredInspectionsAndCannotRunAfterHouseDiscovery()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var root = new GameObject("Crossroads condition fixture");
            try
            {
                var triggers = scene.GetRootGameObjects().SelectMany(node => node.GetComponentsInChildren<WorldDialogueTrigger>(true))
                    .Where(node => node.Dialogue.ConversationId == ChapterOneCrossroadsContentBuilder.FlockId ||
                        node.Dialogue.ConversationId == ChapterOneCrossroadsContentBuilder.SightId).ToArray();
                Assert.That(triggers.Length, Is.EqualTo(2));
                var progress = root.AddComponent<GameProgressSaveComponent>();
                var context = new StoryConditionContext(progress, null, null, null, null, null, null, null);
                foreach (var trigger in triggers)
                {
                    Assert.That(StoryConditionEvaluator.Evaluate(trigger.Conditions, context), Is.False);
                    Assert.That(trigger.Conditions.Conditions.All(value => value.Kind == StoryConditionKind.ProgressFlag), Is.True);
                    Assert.That(trigger.SceneCompanion.activeSelf, Is.False);
                }
                progress.UnlockFlag(GameProgressFlags.LogoShown);
                Assert.That(triggers.All(trigger => StoryConditionEvaluator.Evaluate(trigger.Conditions, context)), Is.True);
                progress.UnlockFlag(GameProgressFlags.SaDomuFound);
                Assert.That(triggers.Any(trigger => StoryConditionEvaluator.Evaluate(trigger.Conditions, context)), Is.False);
            }
            finally { Object.DestroyImmediate(root); EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ExistingHouseHasSafeArrivalsAndCannotRunLegacyHealingOrEvening()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(nodes.Select(node => node.GetComponent<WorldRestSiteInteractable>()).Where(value => value != null)
                    .All(value => value.Prerequisites.Conditions.Any(condition => condition.Kind == StoryConditionKind.StorySequenceCompleted &&
                        condition.Key == ChapterOneShelterContentBuilder.HabitableId)), Is.True);
                Assert.That(nodes.Select(node => node.GetComponent<NpcDialogueInteractable>()).Where(value =>
                    value?.DefaultDialogue?.ConversationId == ChapterOneContentBuilder.SaDomuEveningDialogueId).Single().enabled, Is.False);
                Assert.That(nodes.Single(node => node.name == "Jonah at Sa Domu").gameObject.activeSelf, Is.False);
                Assert.That(nodes.Select(node => node.GetComponent<SceneArrivalPoint>()).Single(value => value?.ArrivalId == "sa_domu_entry")
                    .ArrivalPosition, Is.EqualTo(new Vector3(3f, 0f, -4f)));
                var exit = nodes.Select(node => node.GetComponent<StorySceneExitInteractable>()).Single(value => value != null);
                Assert.That(exit.DestinationSceneName, Is.EqualTo(ChapterOneTerritoryBuilder.SceneName));
                Assert.That(exit.DestinationArrivalId, Is.EqualTo(ChapterOneCrossroadsContentBuilder.ReturnArrival));
                Assert.That(nodes.Count(node => node.GetComponent<WorldDialogueTrigger>()?.Dialogue?.ConversationId == ChapterOneCrossroadsContentBuilder.DiscoveryId), Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void DescriptionsAreUnspokenAndCarryNoEffects()
        {
            foreach (string id in new[] { ChapterOneCrossroadsContentBuilder.ObjectiveId, "gf01_maimoni_closed" })
            {
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + id + ".asset");
                Assert.That(asset.IsValid(out string error), Is.True, error);
                Assert.That(asset.Nodes.Single(node => node.type == DialogueNodeType.Line).speaker, Is.Null);
                Assert.That(asset.Nodes.SelectMany(node => node.events), Is.Empty);
            }
        }
    }
}
