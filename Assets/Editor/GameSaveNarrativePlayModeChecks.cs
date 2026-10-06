using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Runtime-only fixtures; the calling runner requires the isolated save/preferences profile.
    public static class GameSaveNarrativePlayModeChecks
    {
        public static IEnumerator Verify(GameSaveSession session)
        {
            GameSaveData baseline = session.CaptureCurrentStateSnapshot();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var quests = Object.FindFirstObjectByType<QuestLogSaveComponent>();
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var story = Object.FindFirstObjectByType<StoryFlowController>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var combat = Object.FindFirstObjectByType<CombatController>();
            var originalChapters = story.Chapters.ToArray();
            var fixtures = new List<ScriptableObject>();
            GameObject root = new GameObject("Isolated narrative grants");
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            string temporary = path + ".tmp";
            bool travelled = false;
            Action<DialogueEventData> onEvent = null;
            try
            {
                int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
                inventory.AddItem("linen_bandage", cap);
                Require(session.SaveNow(), "Could not prepare full-bag fixture.");
                var pickup = root.AddComponent<WorldPickupInteractable>();
                pickup.Configure("durable_critical", "linen_bandage", 2, 7, world, inventory, quests,
                    configuredCriticalPickup: true);
                string before = File.ReadAllText(path);
                int bronze = inventory.Bronze;
                Directory.CreateDirectory(temporary);
                pickup.Interact(null);
                Require(!pickup.IsCollected && inventory.Bronze == bronze && inventory.PendingRewards.Count == 0 &&
                    File.ReadAllText(path) == before, "Failed critical pickup left a partial grant or receipt.");
                Directory.Delete(temporary);
                pickup.Interact(null);
                Require(pickup.IsCollected && inventory.Bronze == bronze + 7 &&
                    inventory.PendingRewards.Sum(item => item.quantity) == 2, "Critical pickup retry lost overflow.");
                Require(session.LoadActiveSlot() && pickup.IsCollected && inventory.PendingRewards.Single().quantity == 2,
                    "Critical pickup/overflow did not round-trip.");
                pickup.Interact(null);
                Require(inventory.PendingRewards.Single().quantity == 2 && inventory.Bronze == bronze + 7,
                    "Collected pickup granted twice.");
                Object.DestroyImmediate(root);
                root = new GameObject("Isolated dialogue owner");

                DialogueAsset conversation = BuildDialogue();
                fixtures.Add(conversation);
                int notifications = 0;
                onEvent = effect =>
                {
                    if (!effect.eventId.StartsWith("durable_dialogue.")) return;
                    GameSaveData saved = GameSaveManager.Load(session.ActiveSlotIndex);
                    Require(saved.customData.Any(entry => entry.key == "dialogue.event." + effect.eventId),
                        "Dialogue event was published before its marker was persisted.");
                    notifications++;
                };
                DialogueEventBus.EventRaised += onEvent;
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                Require(dialogue.StartDialogue(conversation, root), "Could not open the real dialogue view.");
                Require(dialogue.LastCommitError != null && !progress.HasFlag("durable_dialogue_flag") &&
                    !dialogue.SaveState.HasExecutedEvent("durable_dialogue.flag") && notifications == 0 &&
                    File.ReadAllText(path) == before, "Failed dialogue entry advanced or granted partially.");
                Directory.Delete(temporary);
                dialogue.View.AdvanceButton.onClick.Invoke();
                Require(dialogue.IsWaitingForChoice && inventory.PendingRewards.Single().quantity == 5 && notifications == 2,
                    "Dialogue entry retry did not grant the whole batch once.");
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                dialogue.View.Choices[0].Button.onClick.Invoke();
                Require(dialogue.LastCommitError != null && dialogue.IsWaitingForChoice &&
                    !dialogue.SaveState.HasExecutedEvent("durable_dialogue.choice") &&
                    dialogue.SaveState.GetVariable("durable_answer") == "" && notifications == 2 &&
                    File.ReadAllText(path) == before, "Failed choice was recorded or advanced.");
                Directory.Delete(temporary);
                dialogue.View.AdvanceButton.onClick.Invoke();
                Require(!dialogue.IsWaitingForChoice && dialogue.SaveState.GetVariable("durable_answer") == "yes" &&
                    notifications == 3, "Choice retry did not record a coherent answer.");
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                dialogue.AdvanceDialogue();
                dialogue.AdvanceDialogue();
                Require(DialogueController.IsDialogueActive && !dialogue.SaveState.HasCompleted(conversation.ConversationId) &&
                    File.ReadAllText(path) == before, "Failed dialogue completion closed the panel or changed disk.");
                Directory.Delete(temporary);
                dialogue.View.AdvanceButton.onClick.Invoke();
                Require(!DialogueController.IsDialogueActive && session.LoadActiveSlot() &&
                    dialogue.SaveState.HasCompleted(conversation.ConversationId), "Dialogue completion retry/load failed.");
                Require(dialogue.StartDialogue(conversation, root), "Could not replay the completed dialogue.");
                dialogue.SelectChoice(0);
                dialogue.AdvanceDialogue();
                dialogue.AdvanceDialogue();
                Require(!DialogueController.IsDialogueActive && inventory.PendingRewards.Single().quantity == 5 && notifications == 3,
                    "Dialogue replay duplicated a grant or once-only signal.");
                DialogueEventBus.EventRaised -= onEvent;
                onEvent = null;

                NarrativeSlideshowDefinition presentation = ScriptableObject.CreateInstance<NarrativeSlideshowDefinition>();
                var slide = new NarrativeSlide();
                slide.Configure(null, new LocalizedGameText(), new LocalizedGameText(), 0f);
                presentation.Configure("durable_slideshow", true, new[] { slide });
                StorySequenceDefinition sequence = BuildSequence("durable_story", presentation);
                StorySequenceDefinition staged = BuildSequence("durable_combat_story", presentation);
                StorySequenceDefinition travel = BuildSequence("durable_travel_story", presentation, "Chapter01_Cells", "cells_start");
                StoryChapterDefinition chapter = ScriptableObject.CreateInstance<StoryChapterDefinition>();
                chapter.Configure("durable_chapter", 1, new LocalizedGameText(), new LocalizedGameText(), new[] { sequence, staged, travel });
                fixtures.AddRange(new ScriptableObject[] { presentation, sequence, staged, travel, chapter });
                story.Configure(originalChapters.Concat(new[] { chapter }).ToArray(), story.State, progress, quests,
                    Object.FindFirstObjectByType<WorldEnvironmentController>(), session);
                int completions = 0;
                story.SequenceCompleted += value => { if (value == sequence) completions++; };
                DialogueAsset starter = BuildSequenceDialogue(sequence.SequenceId);
                fixtures.Add(starter);
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                Require(dialogue.StartDialogue(starter, root), "Could not open the sequence-start dialogue.");
                Require(!story.HasActiveSequence && !NarrativeSlideshowController.IsPlaying &&
                    !dialogue.SaveState.HasExecutedEvent("durable_dialogue.begin_story") && File.ReadAllText(path) == before,
                    "Rejected dialogue event started a sequence or persisted its marker.");
                Directory.Delete(temporary);
                dialogue.View.AdvanceButton.onClick.Invoke();
                Require(story.HasActiveSequence && dialogue.SaveState.HasExecutedEvent("durable_dialogue.begin_story"),
                    "Dialogue retry did not persist the sequence start and event together.");
                while (!NarrativeSlideshowController.IsPlaying) yield return null;
                var slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                while (slideshow.IsTransitioning) yield return null;
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                slideshow.View.skipButton.onClick.Invoke();
                Require(NarrativeSlideshowController.IsPlaying && story.HasActiveSequence && completions == 0 &&
                    !progress.HasFlag(sequence.SequenceId) && File.ReadAllText(path) == before &&
                    slideshow.View.continueLabel.text.Length > 0, "Failed narrative completion was released or persisted partially.");
                Directory.Delete(temporary);
                yield return null;
                slideshow.View.continueButton.onClick.Invoke();
                while (NarrativeSlideshowController.IsPlaying) yield return null;
                dialogue.AdvanceDialogue();
                dialogue.AdvanceDialogue();
                Require(!story.HasActiveSequence && completions == 1 && session.LoadActiveSlot() &&
                    story.State.IsSequenceCompleted(sequence.SequenceId) && progress.HasFlag(sequence.SequenceId) &&
                    !story.TryBeginSequence(sequence.SequenceId), "Narrative retry/load duplicated or lost completion.");

                var enemy = new EncounterEnemyEntry();
                enemy.Configure(combat.ContentCatalog.Enemies.First(item => item != null), 1);
                var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
                encounter.Configure("durable_narrative_battle", "Test", "Test", "", "", "", "", new[] { enemy }, true, 1f,
                    Array.Empty<EncounterItemReward>(), 1, EncounterMusicMode.Silent);
                fixtures.Add(encounter);
                Require(combat.StartEncounter(encounter, root), "Could not start narrative-inside-combat fixture.");
                before = File.ReadAllText(path);
                Require(story.TryBeginSequence(staged.SequenceId), "Mid-combat sequence did not start.");
                while (slideshow.IsTransitioning) yield return null;
                slideshow.View.skipButton.onClick.Invoke();
                while (NarrativeSlideshowController.IsPlaying) yield return null;
                Require(!story.HasActiveSequence && story.State.IsSequenceCompleted(staged.SequenceId) &&
                    session.IsSavingSuspended && !session.SaveNow() && File.ReadAllText(path) == before,
                    "Mid-combat narrative deadlocked or saved partial battle state.");
                typeof(CombatSession).GetProperty("Outcome").SetValue(combat.Session, CombatOutcome.Escaped);
                Invoke(combat, "ShowResult");
                combat.ContinueAfterResultImmediate();
                Require(!CombatController.IsCombatActive && session.LoadActiveSlot() &&
                    story.State.IsSequenceCompleted(staged.SequenceId), "Battle outcome did not persist staged narrative.");

                Require(story.TryBeginSequence(travel.SequenceId), "Could not start narrative transition fixture.");
                while (slideshow.IsTransitioning) yield return null;
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                slideshow.View.skipButton.onClick.Invoke();
                Require(!LoadingScreen.IsLoading && story.HasActiveSequence && !progress.HasFlag(travel.SequenceId) &&
                    File.ReadAllText(path) == before, "Failed narrative travel started a scene or changed disk.");
                Directory.Delete(temporary);
                yield return null;
                slideshow.View.continueButton.onClick.Invoke();
                GameSaveData destination = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(destination.sceneName == "Chapter01_Cells" &&
                    SceneArrivalCoordinator.GetPendingArrival(destination) == "cells_start" &&
                    destination.customData.Any(entry => entry.key == "story.flow.completed." + travel.SequenceId),
                    "Transition completion and pending destination were not in the same snapshot.");
                while (SceneManager.GetActiveScene().name != "Chapter01_Cells" || LoadingScreen.IsLoading ||
                    !GameSaveSession.IsGameplayReady) yield return null;
                travelled = true;
                var restored = Object.FindFirstObjectByType<GameSaveSession>();
                destination = GameSaveManager.Load(restored.ActiveSlotIndex);
                SceneArrivalPoint arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                    .Single(point => point.ArrivalId == "cells_start");
                var player = Object.FindFirstObjectByType<PlayerSaveComponent>();
                Require(destination.saveId == baseline.saveId && SceneArrivalCoordinator.GetPendingArrival(destination) == null &&
                    Vector3.Distance(player.transform.position, arrival.ArrivalPosition) < 0.15f &&
                    destination.customData.Any(entry => entry.key == "story.flow.completed." + travel.SequenceId),
                    "Narrative transition did not restore its committed arrival/completion.");
                Debug.Log("Narrative grants Play Mode passed: pickup rollback/retry, overflow/load, dialogue entry/choice/completion/replay, narrative retry, mid-combat staging and committed transition/arrival.");
            }
            finally
            {
                if (onEvent != null) DialogueEventBus.EventRaised -= onEvent;
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (dialogue != null && DialogueController.IsDialogueActive) Invoke(dialogue, "ReleaseDialogue", false);
                if (combat != null && CombatController.IsCombatActive) Invoke(combat, "CloseCombat", false);
                if (story != null) story.Configure(originalChapters, story.State, progress, quests,
                    Object.FindFirstObjectByType<WorldEnvironmentController>(), session);
                if (!travelled && session != null)
                    Require(GameSaveManager.Save(baseline) && session.LoadActiveSlot(), "Could not restore isolated narrative fixture baseline.");
                if (root != null) Object.DestroyImmediate(root);
                foreach (ScriptableObject fixture in fixtures) Object.DestroyImmediate(fixture);
            }
        }

        private static StorySequenceDefinition BuildSequence(string id, NarrativeSlideshowDefinition slideshow,
            string scene = "", string arrival = "")
        {
            var sequence = ScriptableObject.CreateInstance<StorySequenceDefinition>();
            sequence.Configure(id, new LocalizedGameText(), new StoryConditionSet(), false, slideshow,
                new[] { id }, Array.Empty<StoryQuestStateEffect>(), "", false, TimeOfDayPhase.Morning,
                StoryWeatherEffect.NoChange, "", "", true, scene, arrival);
            return sequence;
        }

        private static DialogueAsset BuildDialogue()
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
            var text = new LocalizedDialogueText();
            text.Configure("", "A test line.", "Una battuta di prova.");
            dialogue.Configure("durable_dialogue", DialoguePresentationMode.Standard, null, null, "start",
                new List<DialogueNodeData>
                {
                    new DialogueNodeData { nodeId = "start", type = DialogueNodeType.Event, nextNodeId = "choice",
                        events = new List<DialogueEventData> {
                            new DialogueEventData { eventId = "durable_dialogue.flag", type = DialogueEventType.UnlockFlag, key = "durable_dialogue_flag" },
                            new DialogueEventData { eventId = "durable_dialogue.item", type = DialogueEventType.GiveItem, key = "linen_bandage", amount = 3 } } },
                    new DialogueNodeData { nodeId = "choice", type = DialogueNodeType.Choice, text = text,
                        choices = new List<DialogueChoiceData> { new DialogueChoiceData { text = text, nextNodeId = "line",
                            events = new List<DialogueEventData> { new DialogueEventData { eventId = "durable_dialogue.choice",
                                type = DialogueEventType.SetVariable, key = "durable_answer", value = "yes" } } } } },
                    new DialogueNodeData { nodeId = "line", type = DialogueNodeType.Line, text = text, nextNodeId = "end", autoAdvanceDelay = 999f },
                    new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End }
                });
            return dialogue;
        }

        private static DialogueAsset BuildSequenceDialogue(string sequenceId)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
            var text = new LocalizedDialogueText();
            text.Configure("", "Continue after the sequence.", "Continua dopo la sequenza.");
            dialogue.Configure("durable_sequence_dialogue", DialoguePresentationMode.Standard, null, null, "start",
                new List<DialogueNodeData>
                {
                    new DialogueNodeData { nodeId = "start", type = DialogueNodeType.Event, nextNodeId = "line",
                        events = new List<DialogueEventData> { new DialogueEventData { eventId = "durable_dialogue.begin_story",
                            type = DialogueEventType.BeginStorySequence, key = sequenceId } } },
                    new DialogueNodeData { nodeId = "line", type = DialogueNodeType.Line, text = text, nextNodeId = "end", autoAdvanceDelay = 999f },
                    new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End }
                });
            return dialogue;
        }

        private static void Invoke(Object owner, string method, params object[] values) =>
            owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, values);

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
