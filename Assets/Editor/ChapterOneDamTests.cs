using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneDamTests
    {
        [TestCase("DamApproach", 9)]
        [TestCase("DamOpened", 2)]
        public void DialogueIsPresentationOnly(string name, int lines)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/" + name + ".asset");
            Assert.That(dialogue, Is.Not.Null);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            Assert.That(dialogue.Nodes.Count(value => value.type == DialogueNodeType.Line), Is.EqualTo(lines));
            Assert.That(dialogue.Nodes.SelectMany(value => value.events), Is.Empty);
            Assert.That(dialogue.Nodes.SelectMany(value => value.choices).Count(), Is.EqualTo(name == "DamApproach" ? 3 : 0));
            Assert.That(dialogue.Nodes.SelectMany(value => value.choices).SelectMany(value => value.events), Is.Empty);
            Assert.That(dialogue.Nodes.Where(value => value.type == DialogueNodeType.Line)
                .All(value => value.text.EntryKey.StartsWith("ven26.")), Is.True);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryDamAnswerReachesTheSameEndWithoutGameplayEffects(int answer)
        {
            var dialogue=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/DamApproach.asset");var choice=dialogue.Nodes.Single(n=>n.type==DialogueNodeType.Choice).choices[answer];var node=dialogue.FindNode(choice.nextNodeId);int steps=0;
            while(node!=null&&node.type!=DialogueNodeType.End){Assert.That(++steps,Is.LessThanOrEqualTo(dialogue.Nodes.Count),"Dialogue branch loops.");Assert.That(node.events,Is.Empty);Assert.That(node.type,Is.Not.EqualTo(DialogueNodeType.Choice));node=dialogue.FindNode(node.nextNodeId);}
            Assert.That(node,Is.Not.Null);Assert.That(node.nodeId,Is.EqualTo(dialogue.Nodes.Single(n=>n.type==DialogueNodeType.End).nodeId));
        }

        [Test]
        public void OneCommandRequiresOnlyMainPathAndDoesNotStartExit()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var commands = nodes.Select(value => value.GetComponent<ContextualWorldInteractable>())
                    .Where(value => value != null && value.InteractionId == ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant()).ToArray();
                Assert.That(commands.Length, Is.EqualTo(1));
                var command = commands.Single(); var data = new SerializedObject(command);
                Assert.That(command.IsPerception, Is.False);
                Assert.That(command.GetPrompt(), Is.EqualTo("Apri le Bocche"));
                Assert.That(data.FindProperty("completionFlag").stringValue, Is.Empty);
                Assert.That(data.FindProperty("legacyPuzzleCompletionId").stringValue, Is.Empty);
                Assert.That(data.FindProperty("retainCompletionOnSaveFailure").boolValue, Is.False, "A failed write must roll back the drain receipt and presentation.");
                var requirements = data.FindProperty("prerequisites.conditions");
                Assert.That(requirements.arraySize, Is.EqualTo(6));
                var expected = new[] { ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant(),
                    "gf01_veins_patrol", ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant(), ChapterOneVeinsContentBuilder.CheckpointId, ChapterOneVeinsContentBuilder.NodeId,
                    ChapterOneVeinsContentBuilder.OutletGuardId };
                for (int i = 0; i < expected.Length; i++)
                    Assert.That(requirements.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue, Is.EqualTo(expected[i]));
                Assert.That(data.FindProperty("missingRequirementTexts").arraySize, Is.EqualTo(0), "The current command uses the shared missing-requirement message.");
                Assert.That(command.GetComponent<StorySequenceInteractable>(), Is.Null);
                var view = nodes.Single(value => value.name == "Drenaggio della rete").GetComponent<WorldMechanismPresentation>();
                Assert.That(new SerializedObject(view).FindProperty("blockGameplayDuringAnimation").boolValue, Is.True);
                var parts = new SerializedObject(view).FindProperty("parts");
                Assert.That(parts.arraySize, Is.GreaterThan(2), "One command drains the current network and releases the stair barriers.");
                int waterParts = 0;
                for (int i = 0; i < parts.arraySize; i++)
                {
                    var part = parts.GetArrayElementAtIndex(i);
                    var transform = (Transform)part.FindPropertyRelative("transform").objectReferenceValue;
                    if (!transform.name.StartsWith("Acqua - ")) continue;
                    Assert.That(part.FindPropertyRelative("openPosition").vector3Value.y, Is.LessThan(part.FindPropertyRelative("closedPosition").vector3Value.y));
                    waterParts++;
                }
                Assert.That(waterParts, Is.GreaterThan(2));
                Assert.That(nodes.Any(value => value.name == "Limite temporaneo della soglia esterna"), Is.False);
                Assert.That(nodes.Select(t => t.GetComponent<WorldStoryThreshold>()).Count(t => t != null && t.name.StartsWith("Bocca R")), Is.EqualTo(3));
                foreach (var boundary in nodes.Select(t => t.GetComponent<Collider>()).Where(c => c != null && c.name.StartsWith("Bordo sicuro")))
                    Assert.That(boundary.gameObject.layer, Is.EqualTo(2), "Invisible water limits must not obstruct the camera.");
                var ordinaryNode = nodes.Select(value => value.GetComponent<ContextualWorldInteractable>())
                    .Single(value => value != null && value.InteractionId == ChapterOneVeinsContentBuilder.NodeId);
                Assert.That(new SerializedObject(ordinaryNode).FindProperty("retainCompletionOnSaveFailure").boolValue, Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void QuestSeparatesOpeningFromExitAndHasNoNewReward()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset");
            var opening = quest.Objectives.Single(value => value.ObjectiveId == "gf01_open_bocche");
            Assert.That(opening.ObjectiveKind, Is.EqualTo(QuestObjectiveKind.Interaction));
            Assert.That(opening.TargetId, Is.EqualTo(ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant()));
            Assert.That(quest.FindObjective("gf01_leave_veins").ObjectiveKind, Is.EqualTo(QuestObjectiveKind.CompleteStorySequence));
            Assert.That(quest.Rewards.FixedExperience + quest.Rewards.Bronze, Is.Zero);
            Assert.That(quest.Rewards.Items, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OldPreparationsAreNotTheDamResult(bool completed)
        {
            var root = new GameObject("Dam saved state fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var puzzles = root.AddComponent<PuzzleStateSaveComponent>();
                puzzles.SetMechanismState(ChapterOneVeinsContentBuilder.DamId, "support", 1);
                puzzles.SetSequenceProgress(ChapterOneVeinsContentBuilder.DamId, 4);
                puzzles.RecordAttempt(ChapterOneVeinsContentBuilder.DamId);
                if (completed) state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.DamId);
                var command = root.AddComponent<ContextualWorldInteractable>();
                command.Configure(ChapterOneVeinsContentBuilder.DamId, false, null, null, null, state);
                var save = new GameSaveData(); state.CaptureSave(save); puzzles.CaptureSave(save);
                state.RestoreSave(save); puzzles.RestoreSave(save);
                Assert.That(command.IsCompleted, Is.EqualTo(completed));
                Assert.That(puzzles.IsPuzzleSolved(ChapterOneVeinsContentBuilder.DamId), Is.False);
                Assert.That(puzzles.GetSequenceProgress(ChapterOneVeinsContentBuilder.DamId), Is.EqualTo(4));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnimationBlocksGameplayAndReleasesOnDisableOrReducedMotion(bool reducedMotion)
        {
            var settings = GameSettingsStore.Load(); var draft = settings.Clone(); draft.reduceMotion = reducedMotion;
            GameSettingsStore.Save(draft);
            var root = new GameObject("Dam animation fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var part = new GameObject("Paratia"); part.transform.SetParent(root.transform);
                var blocker = part.AddComponent<BoxCollider>();
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, ChapterOneVeinsContentBuilder.DamId);
                var conditions = new StoryConditionSet(); conditions.Configure(StoryConditionMatchMode.All, new[] { condition });
                var view = root.AddComponent<WorldMechanismPresentation>();
                view.Configure(conditions, state, new[] { new MovingMechanismPart { transform = part.transform,
                    closedPosition = Vector3.zero, openPosition = Vector3.up * 3f, blocker = blocker } }, blockDuringAnimation: true);
                state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.DamId);
                Assert.That(view.IsAnimating, Is.EqualTo(!reducedMotion));
                Assert.That(GameplayTimeCoordinator.IsPaused, Is.EqualTo(!reducedMotion));
                Assert.That(blocker.enabled, Is.EqualTo(!reducedMotion));
                view.enabled = false;
                // EditMode does not dispatch lifecycle callbacks for this non-ExecuteAlways component.
                typeof(WorldMechanismPresentation).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
                Assert.That(GameplayTimeCoordinator.IsPaused, Is.False);
                Assert.That(view.IsAnimating, Is.False);
                view.enabled = true;
                typeof(WorldMechanismPresentation).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
                Assert.That(view.IsAnimating, Is.False);
                Assert.That(blocker.enabled, Is.False);
                Assert.That(part.transform.localPosition.y, Is.EqualTo(3f));
            }
            finally { Object.DestroyImmediate(root); GameSettingsStore.Save(settings); GameplayTimeCoordinator.ResetForSceneLoad(); }
        }

        [Test]
        public void DisabledLegacyCommandDoesNotMaskTheLiveInteraction()
        {
            var root = new GameObject("Legacy and live command fixture");
            try
            {
                root.AddComponent<StorySequenceInteractable>().enabled = false;
                var command = root.AddComponent<ContextualWorldInteractable>(); var collider = root.AddComponent<SphereCollider>();
                var lookup = typeof(PlayerInteraction).GetMethod("FindInteractable", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(lookup.Invoke(null, new object[] { collider }), Is.SameAs(command));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RejectedMemoryCompletionDoesNotPublishOrAnimate()
        {
            var root = new GameObject("Dam atomic fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>(); int changes = 0; state.Changed += () => changes++;
                Assert.That(GameSaveCommitCoordinator.TryExecute(null, "dam.rejected", new[] { state }, () => {
                    state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.DamId); return false;
                }, out _, recordReceipt: false), Is.False);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId), Is.False);
                Assert.That(changes, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
