using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CheckpointGameOverPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.checkpoint_game_over_smoke.running";
        private const string ErrorKey =
            "divinium.checkpoint_game_over_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.checkpoint_game_over_smoke.exit";
        private const string OriginalActiveSlotKey =
            "divinium.checkpoint_game_over_smoke.original_slot";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static GameSaveSession sceneSession;
        private static GameSaveSession session;
        private static GameObject testSessionRoot;
        private static CheckpointService checkpointService;
        private static CheckpointInteractable checkpoint;
        private static GameOverController gameOver;
        private static GameOverView view;
        private static int originalActiveSlot;
        private static int temporarySlot = -1;
        private static int frame;
        private static Locale originalLocale;

        static CheckpointGameOverPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Gameplay/Run Checkpoint and Game Over Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            originalActiveSlot = GameSaveManager.ActiveSlotIndex;
            SessionState.SetInt(
                OriginalActiveSlotKey,
                originalActiveSlot);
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
                CleanupPersistentState();
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Checkpoint and Game Over smoke test passed."
                        : "Checkpoint and Game Over smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                originalActiveSlot = SessionState.GetInt(
                    OriginalActiveSlotKey,
                    GameSaveManager.ActiveSlotIndex);
                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale =
                    LocalizationSettings.SelectedLocale;
                sceneSession =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                checkpointService =
                    UnityEngine.Object
                        .FindFirstObjectByType<CheckpointService>(
                            FindObjectsInactive.Include);
                checkpoint =
                    UnityEngine.Object
                        .FindFirstObjectByType<CheckpointInteractable>(
                            FindObjectsInactive.Include);
                gameOver =
                    UnityEngine.Object
                        .FindFirstObjectByType<GameOverController>(
                            FindObjectsInactive.Include);
                view = gameOver != null ? gameOver.View : null;

                Require(sceneSession != null,
                    "GameSaveSession is missing from Gameplay.");
                Require(checkpointService != null,
                    "CheckpointService is missing from Gameplay.");
                sceneSession.SuspendSaving(checkpointService);
                sceneSession.enabled = false;

                testSessionRoot = new GameObject(
                    "Checkpoint Smoke Test Session");
                session =
                    testSessionRoot.AddComponent<GameSaveSession>();
                session.enabled = false;
                Require(session.CurrentSave == null,
                    "The isolated GameSaveSession unexpectedly loaded a save.");
                checkpointService.Configure(session);
                GameSaveManager.ActiveSlotIndex = -1;

                Require(checkpoint != null,
                    "Prototype checkpoint is missing from Gameplay.");
                Require(
                    checkpoint.CheckpointId == "cheat_room_entry",
                    "Prototype checkpoint has the wrong identifier.");
                Require(
                    checkpoint.ArrivalPoint != null,
                    "Prototype checkpoint has no arrival point.");
                Require(
                    gameOver != null &&
                    view != null &&
                    view.HasCoreReferences,
                    "Game Over UI is missing or incomplete.");
                gameOver.Configure(
                    view,
                    session,
                    checkpointService);
                ValidateResponsiveView();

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

            try
            {
                if (++frame < 5)
                {
                    return;
                }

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
            CheckpointSaveData checkpointData =
                checkpoint.BuildSaveData();
            Require(checkpointData.IsValid,
                "Checkpoint data is invalid.");
            Require(
                checkpointService.ActivateCheckpoint(checkpointData),
                "Runtime checkpoint activation failed.");
            Require(
                !checkpointService.LastActivationPersisted,
                "A session without an active save wrote a checkpoint file.");
            Require(
                checkpointService.TryGetRecoverySnapshot(
                    out GameSaveData recovery),
                "Runtime checkpoint recovery is unavailable.");
            Require(
                recovery.schemaVersion ==
                    GameSaveData.CurrentSchemaVersion,
                "Checkpoint recovery has the wrong schema.");
            Require(
                recovery.checkpoint.IsValid &&
                recovery.checkpoint.checkpointId ==
                    checkpoint.CheckpointId,
                "Checkpoint metadata was not captured.");
            recovery.sceneName = "LatestSaveScene";
            recovery.checkpoint.sceneName = "CheckpointScene";
            Require(
                GameOverController.ResolveRecoverySceneName(
                    recovery,
                    true) == "CheckpointScene" &&
                GameOverController.ResolveRecoverySceneName(
                    recovery,
                    false) == "LatestSaveScene",
                "Checkpoint retry and last-save scene selection are not independent.");
            recovery.sceneName = checkpointData.sceneName;
            recovery.checkpoint.sceneName =
                checkpointData.sceneName;
            Require(
                Vector3.Distance(
                    recovery.player.position.ToVector3(),
                    checkpoint.ArrivalPoint.position) < 0.01f,
                "Checkpoint recovery has the wrong player position.");

            GameSaveData clone = GameSaveManager.Clone(recovery);
            clone.checkpoint.checkpointId = "changed";
            Require(
                recovery.checkpoint.checkpointId ==
                    checkpoint.CheckpointId,
                "GameSaveManager.Clone returned shared checkpoint data.");

            var legacy = new GameSaveData
            {
                schemaVersion = 4,
                player = new PlayerSaveData
                {
                    checkpointId = "legacy_checkpoint"
                }
            };
            legacy.EnsureDefaults();
            Require(
                legacy.schemaVersion ==
                    GameSaveData.CurrentSchemaVersion &&
                legacy.checkpoint.checkpointId ==
                    "legacy_checkpoint",
                "Legacy checkpoint migration failed.");

            ValidatePersistentSnapshotWhenSafe(checkpointData);
            GameSaveManager.ActiveSlotIndex = -1;

            SetLocale("en");
            TriggerDefeatThroughCombat();
            Require(gameOver.IsPrepared,
                "Game Over was not prepared after defeat.");
            Require(session.IsSavingSuspended,
                "Defeat did not suspend save writes.");
            Require(
                GameOverController.IsOpen &&
                view.root.activeSelf,
                "Game Over did not open.");
            Require(
                GameplayTimeCoordinator.IsPaused &&
                Mathf.Approximately(Time.timeScale, 0f),
                "Game Over did not pause gameplay.");
            Require(
                view.retryCheckpointButton.interactable,
                "Checkpoint retry should be available.");
            Require(
                !view.loadLastSaveButton.interactable,
                "Load last save should be unavailable without a save.");
            Require(
                view.mainMenuButton.interactable,
                "Return to main menu should remain available.");
            Require(
                view.titleText.text ==
                    "The journey ends here" &&
                view.checkpointNameText.text ==
                    "Cheat Room Threshold",
                "English Game Over localization is incorrect.");
            SetLocale("it");
            Require(
                view.titleText.text ==
                    "Il viaggio termina qui" &&
                view.checkpointNameText.text ==
                    "Soglia della Cheat Room",
                "Italian Game Over localization is incorrect.");
            SetLocale("en");
            Require(
                EventSystem.current == null ||
                EventSystem.current.currentSelectedGameObject ==
                    view.retryCheckpointButton.gameObject,
                "Game Over did not focus the first available action.");

            PauseMenuController pause =
                UnityEngine.Object
                    .FindFirstObjectByType<PauseMenuController>(
                        FindObjectsInactive.Include);
            Require(pause != null,
                "PauseMenuController is missing from Gameplay.");
            pause.OpenPauseMenu();
            Require(!pause.IsPaused,
                "Pause menu opened over Game Over.");
            CheatConsole.ToggleConsole();
            Require(!CheatConsole.IsOpen,
                "Cheat console opened over Game Over.");
        }

        private static void TriggerDefeatThroughCombat()
        {
            CombatController combat =
                UnityEngine.Object
                    .FindFirstObjectByType<CombatController>(
                        FindObjectsInactive.Include);
            CombatEncounterInteractable encounter =
                UnityEngine.Object
                    .FindFirstObjectByType<CombatEncounterInteractable>(
                        FindObjectsInactive.Include);
            Require(
                combat != null &&
                encounter != null &&
                encounter.Encounter != null,
                "Combat prototype is unavailable for the defeat test.");
            Require(
                CombatController.TryStartEncounter(
                    encounter.Encounter,
                    encounter.gameObject),
                "Could not start combat for the defeat test.");

            PropertyInfo outcomeProperty =
                typeof(CombatSession).GetProperty(
                    nameof(CombatSession.Outcome),
                    BindingFlags.Instance |
                    BindingFlags.Public);
            MethodInfo outcomeSetter =
                outcomeProperty?.GetSetMethod(true);
            MethodInfo showResult =
                typeof(CombatController).GetMethod(
                    "ShowResult",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);
            Require(
                combat.Session != null &&
                outcomeSetter != null &&
                showResult != null,
                "Combat defeat test hooks are unavailable.");

            outcomeSetter.Invoke(
                combat.Session,
                new object[] { CombatOutcome.Defeat });
            showResult.Invoke(combat, null);
            Require(
                combat.CurrentSelectionMode == "Result",
                "Combat did not enter the defeat result state.");
            combat.ContinueAfterResultImmediate();
            Require(
                !CombatController.IsCombatActive,
                "Combat remained active after opening Game Over.");
        }

        private static void ValidatePersistentSnapshotWhenSafe(
            CheckpointSaveData checkpointData)
        {
            temporarySlot = FindFreeSlot();
            if (temporarySlot < 0)
            {
                Debug.LogWarning(
                    "Checkpoint disk round-trip skipped because all three save slots are occupied.");
                return;
            }

            GameSaveData save = GameSaveManager.CreateNewGame(
                temporarySlot,
                "CheatRoom",
                "Checkpoint smoke test");
            save.checkpoint = checkpointData;
            save.player.position = checkpointData.position;
            save.player.rotationY = checkpointData.rotationY;
            save.player.checkpointId = checkpointData.checkpointId;
            Require(GameSaveManager.Save(save),
                "Temporary regular save could not be written.");
            Require(GameSaveManager.SaveCheckpointSnapshot(save),
                "Checkpoint snapshot could not be written.");

            GameSaveData loaded =
                GameSaveManager.LoadCheckpointSnapshot(temporarySlot);
            Require(
                loaded != null &&
                loaded.saveId == save.saveId &&
                loaded.checkpoint.checkpointId ==
                    checkpointData.checkpointId,
                "Checkpoint snapshot disk round-trip failed.");

            GameSaveManager.CreateNewGame(
                temporarySlot,
                "CheatRoom",
                "Checkpoint replacement test");
            Require(
                !GameSaveManager.HasCheckpointSnapshot(temporarySlot),
                "Starting a new game did not remove the stale checkpoint.");
        }

        private static int FindFreeSlot()
        {
            for (int i = 0; i < GameSaveManager.SaveSlotCount; i++)
            {
                if (!GameSaveManager.HasSave(i))
                {
                    return i;
                }
            }
            return -1;
        }

        private static void ValidateResponsiveView()
        {
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view,
                "Game Over");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view,
                "Game Over");
            CanvasScaler scaler =
                view.GetComponent<CanvasScaler>();
            Require(
                scaler != null &&
                scaler.uiScaleMode ==
                    CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                scaler.referenceResolution ==
                    new Vector2(1920f, 1080f),
                "Game Over canvas is not configured responsively.");

            RectTransform title =
                view.titleText.rectTransform;
            RectTransform firstButton =
                view.retryCheckpointButton
                    .GetComponent<RectTransform>();
            Require(
                title.anchorMin.x >= 0f &&
                title.anchorMax.x <= 1f &&
                firstButton.anchorMin.y >= 0f &&
                firstButton.anchorMax.y <= 1f,
                "Game Over content is outside the screen anchors.");
        }

        private static void CleanupPersistentState()
        {
            if (originalLocale != null &&
                LocalizationSettings.SelectedLocale !=
                    originalLocale)
            {
                LocalizationSettings.SelectedLocale =
                    originalLocale;
            }
            if (temporarySlot >= 0)
            {
                TryDelete(
                    GameSaveManager.GetCheckpointSlotPath(
                        temporarySlot));
                TryDelete(
                    GameSaveManager.GetSaveSlotPath(temporarySlot));
                temporarySlot = -1;
            }
            originalActiveSlot = SessionState.GetInt(
                OriginalActiveSlotKey,
                originalActiveSlot);
            GameSaveManager.ActiveSlotIndex = originalActiveSlot;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0;
                 i < LocalizationSettings.AvailableLocales.Locales.Count;
                 i++)
            {
                Locale locale =
                    LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(
                        code,
                        StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException(
                "Missing locale: " + code);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Smoke test cleanup could not delete '" +
                    path + "': " + exception.Message);
            }
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            CleanupPersistentState();
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            CleanupPersistentState();
            SessionState.SetString(
                ErrorKey,
                exception.GetBaseException().Message);
            Debug.LogException(exception);
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(
                    1,
                    "Checkpoint and Game Over test failed: " +
                    exception.GetBaseException().Message);
            }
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

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            SessionState.EraseInt(OriginalActiveSlotKey);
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
