using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Investigation;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class PuzzleInvestigationPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.puzzle_investigation_smoke.running";
        private const string ErrorKey =
            "divinium.puzzle_investigation_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.puzzle_investigation_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string ScreenshotPath =
            "/tmp/divinium_investigation_board.png";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static GameProgressSaveComponent progress;
        private static QuestLogSaveComponent quests;
        private static PuzzleStateSaveComponent puzzleState;
        private static InvestigationStateSaveComponent
            investigationState;
        private static WorldPuzzleController hydraulicPuzzle;
        private static WorldPuzzleController sequencePuzzle;
        private static WorldClueInteractable geometryClue;
        private static WorldClueInteractable sequenceClue;
        private static WorldClueInteractable recordClue;
        private static WorldInvestigationBoardInteractable board;
        private static StoryRouteGateInteractable investigationGate;
        private static DialogueController dialogue;
        private static InvestigationController boardController;
        private static Locale originalLocale;
        private static int phase;
        private static int frame;
        private static float phaseStartedAt;

        static PuzzleInvestigationPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Gameplay/Run Puzzle and Investigation Smoke Test")]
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
                string error = SessionState.GetString(
                    ErrorKey,
                    string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Puzzle and investigation smoke test passed."
                        : "Puzzle and investigation smoke test failed: " +
                            error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale = LocalizationSettings.SelectedLocale;
                saveSession = Find<GameSaveSession>();
                progress = Find<GameProgressSaveComponent>();
                quests = Find<QuestLogSaveComponent>();
                puzzleState = Find<PuzzleStateSaveComponent>();
                investigationState = Find<
                    InvestigationStateSaveComponent>();
                dialogue = Find<DialogueController>();
                hydraulicPuzzle = GameObject.Find(
                    "Prototype Hydraulic Puzzle")
                    ?.GetComponent<WorldPuzzleController>();
                sequencePuzzle = GameObject.Find(
                    "Prototype Seal Sequence Puzzle")
                    ?.GetComponent<WorldPuzzleController>();
                geometryClue = FindClue("channel_geometry");
                sequenceClue = FindClue("worn_sequence");
                recordClue = FindClue("sluice_record");
                board = GameObject.Find(
                    "Prototype Investigation Board")
                    ?.GetComponent<
                        WorldInvestigationBoardInteractable>();
                investigationGate = GameObject.Find(
                    "Prototype Investigation Gate")
                    ?.GetComponent<StoryRouteGateInteractable>();

                Require(saveSession != null,
                    "GameSaveSession is missing.");
                saveGuard = new GameObject(
                    "Puzzle Investigation Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                Require(
                    progress != null && quests != null &&
                    puzzleState != null &&
                    investigationState != null &&
                    dialogue != null && hydraulicPuzzle != null &&
                    sequencePuzzle != null && geometryClue != null &&
                    sequenceClue != null && recordClue != null &&
                    board != null && investigationGate != null,
                    "Gameplay is missing a puzzle or investigation dependency.");

                puzzleState.RestoreSave(new GameSaveData());
                investigationState.RestoreSave(new GameSaveData());
                progress.RestoreSave(new GameSaveData
                {
                    location = "Prologue"
                });
                quests.RestoreSave(new GameSaveData());
                hydraulicPuzzle.RefreshState();
                sequencePuzzle.RefreshState();
                geometryClue.RefreshState(true);
                sequenceClue.RefreshState(true);
                recordClue.RefreshState(true);
                investigationGate.RefreshState(true);
                SetLocale("en");

                phase = 0;
                frame = 0;
                phaseStartedAt = Time.unscaledTime;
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
                if (Time.unscaledTime - phaseStartedAt > 12f)
                {
                    throw new TimeoutException(
                        "Puzzle smoke phase " + phase +
                        " timed out.");
                }

                switch (phase)
                {
                    case 0:
                        ValidateConfigurationAndState();
                        SolvePrototypeContent();
                        OpenInvestigationBoard();
                        MoveToPhase(1);
                        break;
                    case 1:
                        if (Time.unscaledTime - phaseStartedAt >= 0.5f)
                        {
                            ValidateBoardAndWrongHypothesis();
                            MoveToPhase(2);
                        }
                        break;
                    case 2:
                        if (Time.unscaledTime - phaseStartedAt >= 0.2f)
                        {
                            CompleteInvestigation();
                            Complete();
                        }
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void ValidateConfigurationAndState()
        {
            string error = string.Empty;
            Require(
                hydraulicPuzzle.Definition.PuzzleId ==
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicPuzzleId &&
                hydraulicPuzzle.Definition.IsValid(out error),
                "The hydraulic puzzle is invalid: " + error);
            Require(
                sequencePuzzle.Definition.PuzzleId ==
                    PuzzleInvestigationPrototypeBuilder
                        .SequencePuzzleId &&
                sequencePuzzle.Definition.IsValid(out error) &&
                sequencePuzzle.Definition.OrderedSequence.Count == 3,
                "The sequence puzzle is invalid: " + error);
            Require(
                board.CaseDefinition != null &&
                board.CaseDefinition.CaseId ==
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId &&
                board.CaseDefinition.IsValid(out error),
                "The investigation case is invalid: " + error);
            Require(
                UnityEngine.Object.FindObjectsByType<
                    WorldPuzzleController>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 2 &&
                UnityEngine.Object.FindObjectsByType<
                    WorldClueInteractable>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 3 &&
                UnityEngine.Object.FindObjectsByType<
                    WorldInvestigationBoardInteractable>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1,
                "The prototype builder created duplicate components.");
            Require(
                quests.Catalog.Find(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationQuestId) != null &&
                quests.FindQuest(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationQuestId)?.state ==
                    QuestSaveState.Active,
                "The investigation quest is not active.");

            ValidatePersistentStateRoundTrip();
            ValidateDialogueClueEvent();
            ValidateInitialConditions();
        }

        private static void ValidatePersistentStateRoundTrip()
        {
            puzzleState.SetMechanismState(
                PuzzleInvestigationPrototypeBuilder.HydraulicPuzzleId,
                "valve_a",
                2);
            puzzleState.RecordAttempt(
                PuzzleInvestigationPrototypeBuilder.SequencePuzzleId);
            puzzleState.SetSequenceProgress(
                PuzzleInvestigationPrototypeBuilder.SequencePuzzleId,
                2);
            puzzleState.MarkPuzzleSolved("roundtrip_puzzle");
            investigationState.DiscoverClue(
                "roundtrip_case",
                "trace");
            investigationState.RejectHypothesis(
                "roundtrip_case",
                "wrong");
            investigationState.CompleteCase("roundtrip_case");

            var save = new GameSaveData();
            save.customData.Add(new SaveKeyValue
            {
                key = "test.unrelated",
                value = "kept"
            });
            puzzleState.CaptureSave(save);
            investigationState.CaptureSave(save);
            GameSaveData clone = GameSaveManager.Clone(save);
            puzzleState.RestoreSave(clone);
            investigationState.RestoreSave(clone);
            Require(
                puzzleState.GetMechanismState(
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicPuzzleId,
                    "valve_a",
                    -1) == 2 &&
                puzzleState.GetAttemptCount(
                    PuzzleInvestigationPrototypeBuilder
                        .SequencePuzzleId) == 1 &&
                puzzleState.GetSequenceProgress(
                    PuzzleInvestigationPrototypeBuilder
                        .SequencePuzzleId) == 2 &&
                puzzleState.IsPuzzleSolved("roundtrip_puzzle") &&
                investigationState.IsClueDiscovered(
                    "roundtrip_case",
                    "trace") &&
                investigationState.IsHypothesisRejected(
                    "roundtrip_case",
                    "wrong") &&
                investigationState.IsCaseCompleted(
                    "roundtrip_case") &&
                HasCustomValue(
                    clone,
                    "test.unrelated",
                    "kept"),
                "Puzzle or investigation state did not survive cloning.");

            puzzleState.ResetPuzzle(
                PuzzleInvestigationPrototypeBuilder.HydraulicPuzzleId);
            puzzleState.ResetPuzzle(
                PuzzleInvestigationPrototypeBuilder.SequencePuzzleId);
            puzzleState.ResetPuzzle("roundtrip_puzzle");
            investigationState.ResetCase("roundtrip_case");
            hydraulicPuzzle.RefreshState();
            sequencePuzzle.RefreshState();
        }

        private static void ValidateDialogueClueEvent()
        {
            MethodInfo executeEvent = typeof(DialogueController)
                .GetMethod(
                    "ExecuteEvent",
                    BindingFlags.Instance | BindingFlags.NonPublic);
            Require(executeEvent != null,
                "Dialogue event executor could not be found.");
            var dialogueEvent = new DialogueEventData
            {
                type = DialogueEventType.DiscoverInvestigationClue,
                key = "dialogue_case",
                value = "dialogue_trace"
            };
            bool applied = (bool)executeEvent.Invoke(
                dialogue,
                new object[] { dialogueEvent });
            Require(
                applied && investigationState.IsClueDiscovered(
                    "dialogue_case",
                    "dialogue_trace"),
                "Dialogue did not discover its configured clue.");
            investigationState.ResetCase("dialogue_case");
        }

        private static void ValidateInitialConditions()
        {
            recordClue.RefreshState(true);
            investigationGate.RefreshState(true);
            Require(
                !recordClue.IsAvailable &&
                !investigationGate.IsOpen &&
                !StoryConditionEvaluator.Evaluate(
                    CreateCondition(
                        StoryConditionKind.PuzzleSolved,
                        PuzzleInvestigationPrototypeBuilder
                            .HydraulicPuzzleId),
                    StoryConditionContext.ResolveScene()) &&
                !StoryConditionEvaluator.Evaluate(
                    CreateCondition(
                        StoryConditionKind.InvestigationCompleted,
                        PuzzleInvestigationPrototypeBuilder
                            .InvestigationCaseId),
                    StoryConditionContext.ResolveScene()),
                "Puzzle-gated content began unlocked.");
        }

        private static void SolvePrototypeContent()
        {
            PuzzleInteractionResult wrongSequence =
                Apply(sequencePuzzle, "seal_a");
            Require(
                wrongSequence.Status ==
                    PuzzleInteractionStatus.Mistake &&
                puzzleState.GetAttemptCount(
                    PuzzleInvestigationPrototypeBuilder
                        .SequencePuzzleId) == 1 &&
                sequencePuzzle.GetSequenceProgress() == 0,
                "A wrong seal did not reset the sequence.");
            Require(
                Apply(sequencePuzzle, "seal_b").Status ==
                    PuzzleInteractionStatus.SequenceAdvanced &&
                Apply(sequencePuzzle, "seal_a").Status ==
                    PuzzleInteractionStatus.SequenceAdvanced &&
                Apply(sequencePuzzle, "seal_c").Status ==
                    PuzzleInteractionStatus.Solved &&
                sequencePuzzle.IsSolved &&
                progress.HasFlag(
                    PuzzleInvestigationPrototypeBuilder
                        .SequenceSolvedFlag),
                "The B-A-C seal sequence did not solve.");

            Apply(hydraulicPuzzle, "valve_a");
            Apply(hydraulicPuzzle, "valve_a");
            Apply(hydraulicPuzzle, "valve_b");
            Apply(hydraulicPuzzle, "valve_c");
            Require(
                !hydraulicPuzzle.IsSolved &&
                puzzleState.GetMechanismState(
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicPuzzleId,
                    "valve_a",
                    -1) == 2 &&
                puzzleState.GetMechanismState(
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicPuzzleId,
                    "valve_b",
                    -1) == 1 &&
                puzzleState.GetMechanismState(
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicPuzzleId,
                    "valve_c",
                    -1) == 1,
                "Hydraulic partial progress was not retained.");
            Require(
                Apply(hydraulicPuzzle, "valve_c").Status ==
                    PuzzleInteractionStatus.Solved &&
                hydraulicPuzzle.IsSolved &&
                progress.HasFlag(
                    PuzzleInvestigationPrototypeBuilder
                        .HydraulicSolvedFlag),
                "The 2-1-2 hydraulic configuration did not solve.");
            Collider blocker = hydraulicPuzzle.transform.Find(
                "Closed Sluice")?.GetComponent<Collider>();
            recordClue.RefreshState(true);
            Require(
                blocker != null && !blocker.enabled &&
                recordClue.IsAvailable &&
                StoryConditionEvaluator.Evaluate(
                    CreateCondition(
                        StoryConditionKind.PuzzleSolved,
                        PuzzleInvestigationPrototypeBuilder
                            .HydraulicPuzzleId),
                    StoryConditionContext.ResolveScene()),
                "Solving the hydraulic puzzle did not open its route.");

            PlayerMotor player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            PlayerSpritePresenter presenter = player.GetComponentInChildren<PlayerSpritePresenter>();
            Require(presenter != null, "Player sprite presenter is missing.");
            presenter.ClearPose();
            string geometryMessage = geometryClue.Interact(player.gameObject);
            Require(presenter.ActivePose == PlayerSpritePose.Inspect,
                "Discovering a clue did not activate the inspection pose.");
            string sequenceMessage = sequenceClue.Interact(null);
            string recordMessage = recordClue.Interact(null);
            Require(
                geometryMessage.StartsWith(
                    "Evidence added",
                    StringComparison.Ordinal) &&
                sequenceMessage.StartsWith(
                    "Evidence added",
                    StringComparison.Ordinal) &&
                recordMessage.StartsWith(
                    "Evidence added",
                    StringComparison.Ordinal) &&
                investigationState.IsClueDiscovered(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId,
                    "channel_geometry") &&
                investigationState.IsClueDiscovered(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId,
                    "worn_sequence") &&
                investigationState.IsClueDiscovered(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId,
                    "sluice_record"),
                "The world clues were not collected.");
            SetLocale("it");
            Require(
                board.GetPrompt().StartsWith(
                    "Esamina",
                    StringComparison.Ordinal),
                "The investigation prompt did not switch to Italian.");
            SetLocale("en");

            QuestSaveData quest = quests.FindQuest(
                PuzzleInvestigationPrototypeBuilder
                    .InvestigationQuestId);
            Require(
                quest != null && quest.state == QuestSaveState.Active &&
                CountCompletedObjectives(quest) == 4,
                "Puzzle and clue events did not advance the quest.");
        }

        private static void OpenInvestigationBoard()
        {
            saveSession.ResumeSaving(saveGuard);
            UnityEngine.Object.Destroy(saveGuard);
            saveGuard = null;
            if (saveSession.CurrentSave != null)
            {
                saveSession.CurrentSave.slotIndex = -1;
            }
            Require(!saveSession.IsSavingSuspended,
                "Saving was suspended before opening the board.");
            Require(
                InvestigationController.OpenCase(
                    board.CaseDefinition,
                    board.gameObject),
                "The investigation board did not open.");
            boardController = Find<InvestigationController>();
            Require(boardController != null,
                "The investigation controller was not instantiated.");
        }

        private static void ValidateBoardAndWrongHypothesis()
        {
            InvestigationView view = boardController.View;
            Require(
                InvestigationController.IsOpen &&
                boardController.ActiveCase == board.CaseDefinition &&
                view.root.activeSelf &&
                view.screenTitleText.text == "Investigation" &&
                view.caseTitleText.text == "The Keepers' Pattern" &&
                view.clueContent.childCount == 4 &&
                view.hypothesisContent.childCount == 3 &&
                GameplayTimeCoordinator.IsPaused &&
                Mathf.Approximately(Time.timeScale, 0f) &&
                CursorStateCoordinator.ShouldShowCursor &&
                saveSession.IsSavingSuspended,
                "The active investigation board state is incorrect.");

            bool accepted = boardController.SelectHypothesis(
                PuzzleInvestigationPrototypeBuilder
                    .WrongHypothesisId);
            Require(
                !accepted &&
                investigationState.IsHypothesisRejected(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId,
                    PuzzleInvestigationPrototypeBuilder
                        .WrongHypothesisId) &&
                !string.IsNullOrWhiteSpace(boardController.Feedback),
                "The wrong hypothesis was not persisted as rejected.");

            CaptureBoard(ScreenshotPath, 1280, 720);
            CaptureBoard(
                "/tmp/divinium_investigation_board_ultrawide.png",
                1720,
                720);
            CaptureBoard(
                "/tmp/divinium_investigation_board_low.png",
                800,
                600);
            SetLocale("it");
            Require(
                view.screenTitleText.text == "Indagine" &&
                view.caseTitleText.text ==
                    "Il disegno dei custodi" &&
                view.closeButtonLabel.text == "Chiudi",
                "The open board did not switch to Italian.");
            SetLocale("en");
        }

        private static void CompleteInvestigation()
        {
            Require(
                boardController.SelectHypothesis(
                    PuzzleInvestigationPrototypeBuilder
                        .CorrectHypothesisId),
                "The evidence-backed hypothesis was rejected.");
            investigationGate.RefreshState(true);
            QuestSaveData quest = quests.FindQuest(
                PuzzleInvestigationPrototypeBuilder
                    .InvestigationQuestId);
            Require(
                !InvestigationController.IsOpen &&
                investigationState.IsCaseCompleted(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationCaseId) &&
                progress.HasFlag(
                    PuzzleInvestigationPrototypeBuilder
                        .InvestigationSolvedFlag) &&
                investigationGate.IsOpen &&
                quest?.state == QuestSaveState.Completed &&
                CountCompletedObjectives(quest) == 5 &&
                !GameplayTimeCoordinator.IsPaused &&
                Mathf.Approximately(Time.timeScale, 1f) &&
                !saveSession.IsSavingSuspended &&
                !CursorStateCoordinator.ShouldShowCursor &&
                StoryConditionEvaluator.Evaluate(
                    CreateCondition(
                        StoryConditionKind.InvestigationCompleted,
                        PuzzleInvestigationPrototypeBuilder
                            .InvestigationCaseId),
                    StoryConditionContext.ResolveScene()),
                "Completing the investigation did not apply every effect.");
        }

        private static PuzzleInteractionResult Apply(
            WorldPuzzleController puzzle,
            string mechanismId)
        {
            puzzle.ActivateMechanism(mechanismId);
            return puzzle.LastResult;
        }

        private static StoryCondition CreateCondition(
            StoryConditionKind kind,
            string key,
            string secondaryKey = "")
        {
            var condition = new StoryCondition();
            condition.Configure(kind, key, secondaryKey);
            return condition;
        }

        private static int CountCompletedObjectives(QuestSaveData quest)
        {
            int count = 0;
            if (quest?.objectives == null)
            {
                return count;
            }
            for (int i = 0; i < quest.objectives.Count; i++)
            {
                if (quest.objectives[i]?.completed == true)
                {
                    count++;
                }
            }
            return count;
        }

        private static WorldClueInteractable FindClue(string clueId)
        {
            WorldClueInteractable[] clues =
                UnityEngine.Object.FindObjectsByType<
                    WorldClueInteractable>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None);
            for (int i = 0; i < clues.Length; i++)
            {
                if (string.Equals(
                        clues[i].ClueId,
                        clueId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return clues[i];
                }
            }
            return null;
        }

        private static bool HasCustomValue(
            GameSaveData save,
            string key,
            string value)
        {
            if (save?.customData == null)
            {
                return false;
            }
            for (int i = 0; i < save.customData.Count; i++)
            {
                if (save.customData[i]?.key == key &&
                    save.customData[i].value == value)
                {
                    return true;
                }
            }
            return false;
        }

        private static void CaptureBoard(
            string path,
            int width,
            int height)
        {
            Camera camera = Camera.main;
            Require(camera != null,
                "Gameplay has no main camera for board capture.");
            Canvas canvas = boardController.View.canvas;
            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32);
            var texture = new Texture2D(
                width,
                height,
                TextureFormat.RGB24,
                false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    boardController.View.clueContent);
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    boardController.View.hypothesisContent);
                Canvas.ForceUpdateCanvases();
                UiTextReadabilityAssertions.AssertVisibleTextFits(
                    boardController.View,
                    "Investigation board " + width + "x" + height);
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    boardController.View,
                    "Investigation board " + width + "x" + height);
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(
                    new Rect(0f, 0f, width, height),
                    0,
                    0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Require(
                    ContainsBoardComposition(texture),
                    "The investigation board capture is blank or incomplete.");
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousWorldCamera;
                canvas.planeDistance = previousPlaneDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsBoardComposition(Texture2D texture)
        {
            int darkSamples = 0;
            int lightSamples = 0;
            int warmAccentSamples = 0;
            int coolAccentSamples = 0;
            int step = Mathf.Max(2, texture.width / 320);
            for (int y = 0; y < texture.height; y += step)
            {
                for (int x = 0; x < texture.width; x += step)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.13f)
                    {
                        darkSamples++;
                    }
                    if (luminance > 0.35f)
                    {
                        lightSamples++;
                    }
                    if (pixel.r > 0.42f &&
                        pixel.g > 0.2f &&
                        pixel.r > pixel.b * 1.25f)
                    {
                        warmAccentSamples++;
                    }
                    if (pixel.g > 0.35f &&
                        pixel.b > 0.32f &&
                        pixel.r < 0.42f &&
                        pixel.g > pixel.r * 1.08f)
                    {
                        coolAccentSamples++;
                    }
                }
            }
            return darkSamples > 500 &&
                lightSamples > 40 &&
                warmAccentSamples > 5 &&
                coolAccentSamples > 5;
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
                "Locale '" + code + "' is unavailable.");
        }

        private static void MoveToPhase(int nextPhase)
        {
            phase = nextPhase;
            frame = 0;
            phaseStartedAt = Time.unscaledTime;
        }

        private static void Complete()
        {
            CleanupRuntime();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            string message = exception is TargetInvocationException target &&
                target.InnerException != null
                    ? target.InnerException.ToString()
                    : exception.ToString();
            SessionState.SetString(ErrorKey, message);
            Debug.LogException(exception);
            CleanupRuntime();
            EditorApplication.update -= Tick;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(
                    1,
                    "Puzzle and investigation smoke test failed: " +
                    message);
            }
        }

        private static void CleanupRuntime()
        {
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            if (saveSession != null && saveGuard != null)
            {
                saveSession.ResumeSaving(saveGuard);
            }
            if (saveGuard != null)
            {
                UnityEngine.Object.Destroy(saveGuard);
                saveGuard = null;
            }
            if (InvestigationController.IsOpen)
            {
                InvestigationController.TryHandleBackInput();
            }
            GameplayTimeCoordinator.ResetForSceneLoad();
        }

        private static void Finish(int exitCode, string message)
        {
            SessionState.SetBool(RunningKey, false);
            SessionState.EraseString(ErrorKey);
            bool shouldExit = SessionState.GetBool(
                ExitWhenFinishedKey,
                false);
            SessionState.SetBool(ExitWhenFinishedKey, false);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (shouldExit && Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static T Find<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
