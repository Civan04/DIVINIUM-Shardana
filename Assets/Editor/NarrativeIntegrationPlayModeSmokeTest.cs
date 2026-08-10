using System;
using System.Collections.Generic;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class NarrativeIntegrationPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.narrative_integration_smoke.running";
        private const string ErrorKey =
            "divinium.narrative_integration_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.narrative_integration_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string NarrativeQuestId =
            "prototype_dialogue_trial";
        private const string NarrativeObjectiveId =
            "prototype_dialogue_trial_shard_console";

        private static DialogueController controller;
        private static DialogueSaveComponent dialogueSave;
        private static QuestLogSaveComponent questLog;
        private static InventorySaveComponent inventory;
        private static QuestRewardCoordinator rewardCoordinator;
        private static DialogueAsset guideDialogue;
        private static DialogueAsset shardDialogue;
        private static DialogueAsset invalidEventDialogue;
        private static int frame;

        static NarrativeIntegrationPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Narrative/Run Integration Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Narrative integration Play Mode smoke test passed."
                        : "Narrative integration Play Mode smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameSaveSession>(FindObjectsInactive.Include);
                if (session != null)
                {
                    session.enabled = false;
                }

                controller =
                    UnityEngine.Object.FindFirstObjectByType<
                        DialogueController>(FindObjectsInactive.Include);
                dialogueSave =
                    UnityEngine.Object.FindFirstObjectByType<
                        DialogueSaveComponent>(
                        FindObjectsInactive.Include);
                questLog =
                    UnityEngine.Object.FindFirstObjectByType<
                        QuestLogSaveComponent>(
                        FindObjectsInactive.Include);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                        FindObjectsInactive.Include);
                rewardCoordinator =
                    UnityEngine.Object.FindFirstObjectByType<
                        QuestRewardCoordinator>(
                        FindObjectsInactive.Include);
                guideDialogue =
                    AssetDatabase.LoadAssetAtPath<DialogueAsset>(
                        "Assets/Dialogue/Prototype/Data/" +
                        "GuideBeaconDialogue.asset");
                shardDialogue =
                    AssetDatabase.LoadAssetAtPath<DialogueAsset>(
                        "Assets/Dialogue/Prototype/Data/" +
                        "ShardConsoleDialogue.asset");

                Require(
                    controller != null &&
                    dialogueSave != null &&
                    questLog != null &&
                    inventory != null &&
                    rewardCoordinator != null,
                    "Gameplay narrative services are incomplete.");
                Require(
                    guideDialogue != null &&
                    shardDialogue != null,
                    "Prototype narrative dialogues are missing.");
                Require(
                    questLog.Catalog?.Find(NarrativeQuestId) != null,
                    "Prototype narrative quest is missing from the catalog.");

                rewardCoordinator.enabled = false;
                dialogueSave.RestoreSave(new GameSaveData());
                questLog.RestoreSave(new GameSaveData());
                inventory.RestoreSave(new GameSaveData());
                Require(
                    questLog.FindQuest(NarrativeQuestId) == null,
                    "Narrative quest must not start before its dialogue.");

                frame = 0;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            if (++frame < 4)
            {
                return;
            }

            try
            {
                RunAssertions();
                Complete();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void RunAssertions()
        {
            Require(
                controller.StartDialogue(guideDialogue),
                "Guide dialogue could not start.");
            controller.AbortDialogue();
            Require(
                questLog.FindQuest(NarrativeQuestId) == null,
                "Aborting the Guide dialogue assigned its quest.");

            CompleteDialogue(guideDialogue, 2);
            QuestSaveData narrativeQuest =
                questLog.FindQuest(NarrativeQuestId);
            Require(
                narrativeQuest != null &&
                narrativeQuest.state == QuestSaveState.Active &&
                questLog.TrackedQuestId == NarrativeQuestId,
                "Guide dialogue did not assign and track its quest.");
            Require(
                dialogueSave.HasExecutedEvent(
                    "prototype.dialogue_trial.accept") &&
                dialogueSave.HasExecutedEvent(
                    "prototype.dialogue_trial.track"),
                "Successful narrative events were not persisted.");
            Require(
                FindObjective(narrativeQuest)?.currentAmount == 0,
                "Dialogue objective progressed before the target dialogue.");

            CompleteDialogue(guideDialogue, 0);
            Require(
                questLog.FindQuest(NarrativeQuestId) == narrativeQuest &&
                narrativeQuest.state == QuestSaveState.Active,
                "Repeating the Guide dialogue duplicated or reset its quest.");

            Require(
                controller.StartDialogue(shardDialogue),
                "Shard dialogue could not start for the abort test.");
            controller.AbortDialogue();
            Require(
                FindObjective(narrativeQuest)?.currentAmount == 0,
                "Aborting the Shard dialogue progressed its objective.");

            CompleteDialogue(shardDialogue, 1);
            Require(
                narrativeQuest.state == QuestSaveState.Completed &&
                narrativeQuest.progressPercent == 100 &&
                FindObjective(narrativeQuest)?.completed == true,
                "Completing the Shard dialogue did not complete its quest.");

            IReadOnlyList<QuestRewardGrantResult> rewards =
                rewardCoordinator.ClaimPendingRewards(false);
            Require(
                rewards.Count == 1 &&
                rewards[0].QuestId == NarrativeQuestId &&
                rewards[0].Bronze == 60 &&
                inventory.Bronze == 60 &&
                inventory.GetQuantity("linen_bandage") == 1 &&
                narrativeQuest.rewardsClaimed,
                "Narrative quest rewards were not granted exactly once.");
            Require(
                rewardCoordinator.ClaimPendingRewards(false).Count == 0,
                "Narrative quest rewards could be claimed twice.");

            TestFailedOnceEventRemainsPending();
            TestSaveCapture(narrativeQuest);
        }

        private static void TestFailedOnceEventRemainsPending()
        {
            invalidEventDialogue =
                ScriptableObject.CreateInstance<DialogueAsset>();
            var line = new DialogueNodeData
            {
                nodeId = "start",
                type = DialogueNodeType.Line,
                nextNodeId = "end"
            };
            line.text.Configure(
                "prototype.invalid_event",
                "Invalid event test.",
                "Test evento non valido.",
                "Dialogue");
            var end = new DialogueNodeData
            {
                nodeId = "end",
                type = DialogueNodeType.End,
                events = new List<DialogueEventData>
                {
                    new DialogueEventData
                    {
                        eventId = "prototype.invalid_track",
                        execution =
                            DialogueEventExecution.OncePerSave,
                        type = DialogueEventType.TrackQuest,
                        key = "missing_quest"
                    }
                }
            };
            invalidEventDialogue.Configure(
                "invalid_event_test",
                DialoguePresentationMode.Standard,
                null,
                null,
                "start",
                new List<DialogueNodeData> { line, end });

            CompleteDialogue(invalidEventDialogue, 0);
            Require(
                !dialogueSave.HasExecutedEvent(
                    "prototype.invalid_track"),
                "A failed once-per-save event was consumed.");
        }

        private static void TestSaveCapture(
            QuestSaveData narrativeQuest)
        {
            var data = new GameSaveData();
            dialogueSave.CaptureSave(data);
            questLog.CaptureSave(data);
            inventory.CaptureSave(data);

            QuestSaveData savedQuest = data.quests.Find(
                quest => quest != null &&
                    string.Equals(
                        quest.questId,
                        NarrativeQuestId,
                        StringComparison.OrdinalIgnoreCase));
            Require(
                savedQuest != null &&
                savedQuest.state == QuestSaveState.Completed &&
                savedQuest.rewardsClaimed &&
                data.bronze == 60 &&
                data.inventory.Exists(
                    item => item != null &&
                        item.itemId == "linen_bandage" &&
                        item.quantity == 1) &&
                dialogueSave.HasCompleted(
                    shardDialogue.ConversationId) &&
                narrativeQuest.rewardsClaimed,
                "Narrative integration did not capture into save data.");
        }

        private static void CompleteDialogue(
            DialogueAsset dialogue,
            int choiceIndex)
        {
            Require(
                controller.StartDialogue(dialogue),
                "Could not start dialogue '" + dialogue.name + "'.");
            for (int step = 0;
                 step < 64 && DialogueController.IsDialogueActive;
                 step++)
            {
                if (controller.IsWaitingForChoice)
                {
                    int index = Mathf.Clamp(
                        choiceIndex,
                        0,
                        controller.VisibleChoiceCount - 1);
                    controller.SelectChoice(index);
                }
                else
                {
                    controller.AdvanceDialogue();
                }
            }
            Require(
                !DialogueController.IsDialogueActive,
                "Dialogue '" + dialogue.name +
                "' did not complete synchronously.");
        }

        private static QuestObjectiveSaveData FindObjective(
            QuestSaveData quest)
        {
            return quest?.objectives?.Find(
                objective => objective != null &&
                    string.Equals(
                        objective.objectiveId,
                        NarrativeObjectiveId,
                        StringComparison.OrdinalIgnoreCase));
        }

        private static void Complete()
        {
            Cleanup();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            Cleanup();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Cleanup()
        {
            if (controller != null &&
                DialogueController.IsDialogueActive)
            {
                controller.AbortDialogue();
            }
            if (invalidEventDialogue != null)
            {
                UnityEngine.Object.DestroyImmediate(
                    invalidEventDialogue);
                invalidEventDialogue = null;
            }
            GameplayTimeCoordinator.ResetForSceneLoad();
        }

        private static void Require(
            bool condition,
            string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(
            int exitCode,
            string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(
                    ExitWhenFinishedKey,
                    false);
            SessionState.EraseBool(ExitWhenFinishedKey);

            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
