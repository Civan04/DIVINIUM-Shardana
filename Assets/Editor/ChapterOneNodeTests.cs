using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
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
    public sealed class ChapterOneNodeTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void HistoricalCompletionIsTheOnlyNodeResult(bool solved)
        {
            var root = new GameObject("Node legacy fixture");
            try
            {
                var exploration = root.AddComponent<ExplorationStateSaveComponent>();
                var puzzles = root.AddComponent<PuzzleStateSaveComponent>();
                puzzles.SetMechanismState(ChapterOneVeinsContentBuilder.NodeId, "western_current", 1);
                puzzles.SetMechanismState(ChapterOneVeinsContentBuilder.NodeId, "central_current", 2);
                puzzles.SetMechanismState(ChapterOneVeinsContentBuilder.NodeId, "eastern_current", 1);
                puzzles.RecordAttempt(ChapterOneVeinsContentBuilder.NodeId);
                puzzles.SetSequenceProgress(ChapterOneVeinsContentBuilder.NodeId, 3);
                puzzles.MarkPuzzleSolved("unrelated_puzzle");
                if (solved) puzzles.MarkPuzzleSolved(ChapterOneVeinsContentBuilder.NodeId);
                var action = root.AddComponent<ContextualWorldInteractable>();
                action.Configure(ChapterOneVeinsContentBuilder.NodeId, false, null, null, null, exploration);
                action.ConfigureLegacyPuzzleCompletion(ChapterOneVeinsContentBuilder.NodeId, puzzles);
                var save = new GameSaveData(); puzzles.CaptureSave(save); exploration.CaptureSave(save);
                puzzles.RestoreSave(save); exploration.RestoreSave(save);
                Assert.That(action.IsCompleted, Is.EqualTo(solved));
                Assert.That(puzzles.IsPuzzleSolved("unrelated_puzzle"), Is.True);
                Assert.That(exploration.IsInteractionCompleted(ChapterOneVeinsContentBuilder.NodeId), Is.False);
                Assert.That(exploration.IsInteractionCompleted(ChapterOneVeinsContentBuilder.NodeDiscoveryId), Is.False);
                Assert.That(save.customData.Any(value => value.key == "world.exploration.interaction." + ChapterOneVeinsContentBuilder.NodeId), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NetworkUpdatesOnlyAfterSuccessfulCommit(bool succeeds)
        {
            var root = new GameObject("Atomic network fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var puzzles = root.AddComponent<PuzzleStateSaveComponent>();
                var closed = new GameObject("Closed channel"); closed.transform.SetParent(root.transform); closed.AddComponent<BoxCollider>();
                var open = new GameObject("Network response"); open.transform.SetParent(root.transform);
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.PuzzleSolved, ChapterOneVeinsContentBuilder.NodeId);
                var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition });
                var view = root.AddComponent<WorldMechanismPresentation>();
                view.Configure(set, state, Array.Empty<MovingMechanismPart>(), visibleWhenClosed: new[] { closed },
                    visibleWhenOpen: new[] { open }, legacyOwner: puzzles);
                int notifications = 0; puzzles.Changed += () => notifications++;
                Assert.That(GameSaveCommitCoordinator.TryExecute(null, "node_fixture", new[] { puzzles }, () => {
                    puzzles.MarkPuzzleSolved(ChapterOneVeinsContentBuilder.NodeId);
                    Assert.That(closed.activeSelf, Is.True);
                    Assert.That(open.activeSelf, Is.False);
                    Assert.That(notifications, Is.Zero);
                    return succeeds;
                }, out _, recordReceipt: false), Is.EqualTo(succeeds));
                Assert.That(puzzles.IsPuzzleSolved(ChapterOneVeinsContentBuilder.NodeId), Is.EqualTo(succeeds));
                Assert.That(open.activeSelf, Is.EqualTo(succeeds));
                Assert.That(closed.activeSelf, Is.EqualTo(!succeeds));
                Assert.That(notifications, Is.EqualTo(succeeds ? 1 : 0));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("ThreeCurrentsDiscovery", 2)]
        [TestCase("ThreeCurrentsRestored", 2)]
        public void PresentationsHaveApprovedTextAndNoGameplayEffects(string name, int lines)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/" + name + ".asset");
            Assert.That(dialogue, Is.Not.Null);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            Assert.That(dialogue.Nodes.Count(value => value.type == DialogueNodeType.Line), Is.EqualTo(lines));
            Assert.That(dialogue.Nodes.SelectMany(value => value.events), Is.Empty);
            Assert.That(dialogue.Nodes.SelectMany(value => value.choices), Is.Empty);
            if (name == "ThreeCurrentsRestored") Assert.That(dialogue.Nodes[0].speaker.SpeakerId, Is.EqualTo("kaelo"));
        }

        [Test]
        public void NodeHasOneOrdinaryCommandAndNoNumericMechanismsOrExitShortcut()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var root = nodes.Single(value => value.name == "Meccanismi e progressione conservata");
                Assert.That(root.GetComponent<WorldPuzzleController>(), Is.Null);
                Assert.That(root.GetComponentsInChildren<PuzzleMechanismInteractable>(true), Is.Empty);
                var actions = root.GetComponentsInChildren<ContextualWorldInteractable>(true).Where(a =>
                    a.InteractionId == ChapterOneVeinsContentBuilder.NodeId || a.InteractionId == ChapterOneVeinsContentBuilder.NodeDiscoveryId).ToArray();
                Assert.That(actions.Length, Is.EqualTo(2));
                var command = actions.Single(value => value.InteractionId == ChapterOneVeinsContentBuilder.NodeId);
                Assert.That(command.IsPerception, Is.False);
                var data = new SerializedObject(command);
                Assert.That(data.FindProperty("legacyPuzzleCompletionId").stringValue, Is.EqualTo(ChapterOneVeinsContentBuilder.NodeId));
                Assert.That(data.FindProperty("completionFlag").stringValue, Is.Empty);
                var layout = VeinsApprovedLayoutBuilder.ReadLayout();
                foreach (float x in new[] {94f,130f})
                {
                    Assert.That(layout.ground.Any(t => string.IsNullOrEmpty(t.water) && x >= t.x && x < t.x+t.width && 76 >= t.y && 76 < t.y+t.height), Is.True,
                        "Both alternative O corridors must retain dry ground.");
                    Assert.That(VeinsApprovedLayoutBuilder.Height(x,76), Is.EqualTo(-4.5f));
                }
                var position = layout.plan.commands.Single(c => c.id == "Nodo").at;
                Assert.That(Vector3.Distance(command.transform.position,VeinsApprovedLayoutBuilder.At(position[0],position[1])+Vector3.up*1.15f),Is.LessThan(.001f));
                Assert.That(data.FindProperty("prerequisites.conditions").arraySize,Is.EqualTo(1), "Neither O alternative may become mandatory for the other.");
                Assert.That(data.FindProperty("prerequisites.conditions").GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue, Is.EqualTo(ChapterOneVeinsContentBuilder.NodeDiscoveryId));
                Assert.That(root.GetComponentsInChildren<CompanionSupportInteractable>(true).Count(s=>s.name.Contains("O sinistro")||s.name.Contains("O destro")), Is.EqualTo(4));
                Assert.That(nodes.Select(value => value.GetComponent<ContextualWorldInteractable>()).Single(a => a != null && a.InteractionId == ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant())
                    .GetComponent<StorySequenceInteractable>(), Is.Null);
                var perception = actions.Single(value => value.IsPerception);
                var conditions = new SerializedObject(perception).FindProperty("prerequisites.conditions");
                Assert.That(conditions.GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue, Is.EqualTo(ChapterOneVeinsContentBuilder.CheckpointId));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void QuestKeepsItsHistoricalObjectiveAndUsesCollectorInstructions()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset");
            var objective = quest.Objectives.Single(value => value.ObjectiveId == "gf01_balance_flows");
            Assert.That(objective.ObjectiveKind, Is.EqualTo(QuestObjectiveKind.SolvePuzzle));
            Assert.That(objective.TargetId, Is.EqualTo(ChapterOneVeinsContentBuilder.NodeId));
            Assert.That(objective.Description.ItalianFallback, Does.Contain("collettore"));
            Assert.That(objective.Description.ItalianFallback, Does.Not.Contain("Allinea"));
        }

        [Test]
        public void ExitRequiresSeparateDamCompletionNotJustLegacyNode()
        {
            var exit = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset");
            Assert.That(exit.Prerequisites.MatchMode, Is.EqualTo(StoryConditionMatchMode.All));
            Assert.That(exit.Prerequisites.Conditions.Any(value => value.Kind == StoryConditionKind.EnvironmentalInteractionCompleted &&
                value.Key == ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant()), Is.True);
        }
    }
}
