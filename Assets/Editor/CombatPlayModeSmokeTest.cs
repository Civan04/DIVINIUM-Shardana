using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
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
    public static class CombatPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.combat_playmode_smoke.running";
        private const string ErrorKey =
            "divinium.combat_playmode_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.combat_playmode_smoke.exit";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static CombatController controller;
        private static CombatView view;
        private static CombatEncounterInteractable interactable;
        private static PartyRosterComponent party;
        private static InventorySaveComponent inventory;
        private static QuestLogSaveComponent questLog;
        private static PauseMenuController pauseMenu;
        private static GameMenuController gameMenu;
        private static Locale originalLocale;
        private static EditorWindow gameViewWindow;
        private static int originalGameViewSizeIndex = -1;
        private static int originalScreenWidth;
        private static int originalScreenHeight;
        private static bool hadRememberCommandsPreference;
        private static int originalRememberCommandsPreference;
        private static bool hadCombatSpeedPreference;
        private static int originalCombatSpeedPreference;
        private static bool hadRememberTargetPreference;
        private static int originalRememberTargetPreference;
        private static bool hadCombatHintsPreference;
        private static int originalCombatHintsPreference;
        private static bool hadAutoOpenLogPreference;
        private static int originalAutoOpenLogPreference;
        private static string rememberedTargetTitle;
        private static int frame;
        private static int lastTickFrame = -1;
        private static float transitionDeadline;
        private static TestPhase phase;
        private static IEnumerator inputRoutine;
        private static readonly Dictionary<string, int>
            initialCombatantCardIds =
                new Dictionary<string, int>(StringComparer.Ordinal);

        static CombatPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Combat/Run Combat Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            var session = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (session != null)
            {
                var data = new SerializedObject(session);
                data.FindProperty("loadActiveSlotOnStart").boolValue = false;
                data.FindProperty("autoSaveOnQuit").boolValue = false;
                data.FindProperty("autoSaveOnPause").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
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
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Combat Play Mode smoke test passed."
                        : "Combat Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                Debug.Log("Combat smoke: entering Play Mode setup.");
                LocalizationSettings.InitializationOperation.WaitForCompletion();
                Debug.Log("Combat smoke: Localization initialized.");
                originalLocale = LocalizationSettings.SelectedLocale;
                originalScreenWidth = Screen.width;
                originalScreenHeight = Screen.height;
                CaptureGameViewSettings();
                PrepareCombatSettings();

                controller =
                    UnityEngine.Object.FindFirstObjectByType<CombatController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                interactable =
                    UnityEngine.Object.FindFirstObjectByType<
                        CombatEncounterInteractable>(
                        FindObjectsInactive.Include);
                party =
                    UnityEngine.Object.FindFirstObjectByType<
                        PartyRosterComponent>(
                        FindObjectsInactive.Include);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                        FindObjectsInactive.Include);
                questLog =
                    UnityEngine.Object.FindFirstObjectByType<
                        QuestLogSaveComponent>(
                        FindObjectsInactive.Include);
                pauseMenu =
                    UnityEngine.Object.FindFirstObjectByType<
                        PauseMenuController>(
                        FindObjectsInactive.Include);
                gameMenu =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameMenuController>(
                        FindObjectsInactive.Include);

                Require(controller != null, "CombatController is missing.");
                Require(
                    view != null && view.HasCoreReferences,
                    "CombatView references are incomplete.");
                Require(
                    interactable != null &&
                    interactable.Encounter != null,
                    "Combat Trial Console is missing.");
                Require(
                    interactable.Encounter.IsValid(
                        out string encounterError),
                    encounterError);
                Require(party != null, "PartyRosterComponent is missing.");
                Require(inventory != null, "InventorySaveComponent is missing.");
                Require(questLog != null, "QuestLogSaveComponent is missing.");

                controller.ActionPresentationDelay = 0.36f;
                SetLocale("en");
                PreparePersistentState();
                frame = 0;
                phase = TestPhase.SceneSettle;
                Debug.Log("Combat smoke: scene references validated.");
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void PreparePersistentState()
        {
            inventory.RestoreSave(new GameSaveData());
            questLog.RestoreSave(new GameSaveData());
            party.RestoreSave(new GameSaveData
            {
                party = new PartySaveData()
            });
            Require(
                party.ActiveCharacterIds.Count == 2,
                "The combat smoke test requires the Kaelo/Jonah starting party.");
            Require(
                party.SetCurrentHealth("kaelo", 70),
                "Could not prepare Kaelo's test Health.");
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            if (lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;
            try
            {
                if (view != null && view.panels.IsTransitioning) return;
                if (inputRoutine != null)
                {
                    if (!inputRoutine.MoveNext()) inputRoutine = null;
                    return;
                }
                switch (phase)
                {
                    case TestPhase.SceneSettle:
                        if (++frame >= 5)
                        {
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.Capture16By9;
                        }
                        break;

                    case TestPhase.Capture16By9:
                        if (++frame >= 5)
                        {
                            Require(GameSaveSession.IsGameplayReady, "Combat fixture save owners did not initialize.");
                            Debug.Log("Combat smoke: starting English encounter.");
                            StartEnglishCombat();
                            ValidateOpenCombat();
                            frame = 0;
                            transitionDeadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitOpening16By9;
                        }
                        break;

                    case TestPhase.WaitOpening16By9:
                        if (!view.presentationPlayer.IsOpening)
                        {
                            if (Application.isBatchMode)
                            {
                                controller.ActionPresentationDelay = 0.01f;
                            }
                            ValidateResponsiveLayout();
                            RequestScreenshot("Combat_16x9.png");
                            frame = 0;
                            phase = TestPhase.Validate16By9;
                            break;
                        }
                        Require(
                            Time.unscaledTime < transitionDeadline,
                            "Combat opening transition did not finish.");
                        break;

                    case TestPhase.Validate16By9:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot("Combat_16x9.png", 1280, 720);
                            SetResolution(1720, 720);
                            frame = 0;
                            phase = TestPhase.CaptureUltrawide;
                        }
                        break;

                    case TestPhase.CaptureUltrawide:
                        if (++frame >= 5)
                        {
                            ValidateResponsiveLayout();
                            RequestScreenshot("Combat_Ultrawide.png");
                            frame = 0;
                            phase = TestPhase.ValidateUltrawide;
                        }
                        break;

                    case TestPhase.ValidateUltrawide:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Combat_Ultrawide.png",
                                1720,
                                720);
                            SetResolution(800, 600);
                            frame = 0;
                            phase = TestPhase.CaptureLowResolution;
                        }
                        break;

                    case TestPhase.CaptureLowResolution:
                        if (++frame >= 5)
                        {
                            ValidateResponsiveLayout();
                            RequestScreenshot("Combat_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.ValidateLowResolution;
                        }
                        break;

                    case TestPhase.ValidateLowResolution:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Combat_LowResolution.png",
                                800,
                                600);
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.PrepareActionFeedback;
                        }
                        break;

                    case TestPhase.PrepareActionFeedback:
                        if (++frame >= 5)
                        {
                            ValidateResponsiveLayout();
                            inputRoutine = PlanFirstRound();
                            frame = 0;
                            phase = TestPhase.CaptureActionFeedback;
                        }
                        break;

                    case TestPhase.CaptureActionFeedback:
                        if (Application.isBatchMode)
                        {
                            phase = TestPhase.WaitFirstRound;
                            break;
                        }
                        if (view.presentationPlayer.IsPresenting &&
                            view.presentationPlayer.ActiveFloatingTextCount > 0 &&
                            view.presentationPlayer.LastPresentedKind ==
                            CombatEventKind.Damage)
                        {
                            Canvas.ForceUpdateCanvases();
                            RequestScreenshot(
                                "Combat_ActionFeedback.png");
                            frame = 0;
                            phase = TestPhase.ValidateActionFeedback;
                            break;
                        }
                        Require(
                            ++frame < 90,
                            "Combat presentation did not expose an active visual cue.");
                        break;

                    case TestPhase.ValidateActionFeedback:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Combat_ActionFeedback.png",
                                1280,
                                720);
                            phase = TestPhase.WaitFirstRound;
                        }
                        break;

                    case TestPhase.WaitFirstRound:
                        if (IsPlanningRound(2))
                        {
                            Debug.Log("Combat smoke: first round resolved.");
                            ValidatePresentationAfterFirstRound();
                            ValidateRememberedRoundPlan();
                            Require(
                                controller.Session.PlayerActions.Count == 0 &&
                                controller.CurrentSelectionMode == "Commands",
                                "Remembered commands could not be cleared for replanning.");
                            inputRoutine = Flatten(PlanItemRound());
                            phase = TestPhase.WaitItemRound;
                        }
                        break;

                    case TestPhase.WaitItemRound:
                        if (IsPlanningRound(3))
                        {
                            Debug.Log("Combat smoke: Bag round resolved.");
                            Require(
                                controller.Session.PlayerActions.Count == 0,
                                "Remembered combat commands must never queue actions.");
                            Require(
                                inventory.GetQuantity("linen_bandage") == 2,
                                "The combat Bag action did not consume one Linen Bandage.");
                            phase = TestPhase.FinishBattle;
                        }
                        break;

                    case TestPhase.FinishBattle:
                        TickAttackRounds();
                        break;

                    case TestPhase.WaitVictoryClose:
                        if (!CombatController.IsCombatActive &&
                            !view.root.activeSelf &&
                            Time.timeScale > 0f)
                        {
                            SetLocale("it");
                            frame = 0;
                            phase = TestPhase.StartItalianCombat;
                            break;
                        }
                        Require(
                            Time.unscaledTime < transitionDeadline,
                            "Combat closing transition did not return to exploration.");
                        break;

                    case TestPhase.StartItalianCombat:
                        if (++frame >= 4)
                        {
                            inputRoutine = StartItalianEscape();
                            phase = TestPhase.WaitItalianEscape;
                        }
                        break;

                    case TestPhase.WaitItalianEscape:
                        if (controller.Session != null &&
                            controller.Session.Outcome ==
                            CombatOutcome.Escaped &&
                            controller.CurrentSelectionMode == "Result")
                        {
                            ValidateItalianEscape();
                            view.resultContinueButton.onClick.Invoke();
                            frame = 0;
                            transitionDeadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitItalianClose;
                        }
                        break;

                    case TestPhase.WaitItalianClose:
                        if (!CombatController.IsCombatActive &&
                            Time.timeScale > 0f &&
                            controller.MusicPlayer != null &&
                            !controller.MusicPlayer.IsPlaying &&
                            !controller.MusicPlayer.IsStopping)
                        {
                            Complete();
                            break;
                        }
                        Require(
                            Time.unscaledTime < transitionDeadline,
                            "Italian Escape closing transition did not finish.");
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void StartEnglishCombat()
        {
            Require(
                interactable.CanInteract(null),
                "Combat Trial Console is not interactable.");
            interactable.Interact(null);
        }

        private static void ValidateOpenCombat()
        {
            Require(
                CombatController.IsCombatActive &&
                controller.Session != null &&
                controller.Session.Phase == CombatPhase.PlayerSelection,
                "Combat did not enter player planning.");
            Require(
                view.root.activeSelf &&
                Time.timeScale == 0f &&
                CursorStateCoordinator.ShouldShowCursor,
                "Combat did not pause the world and request the cursor.");
            Require(
                controller.Session.Party.Count == 2 &&
                controller.Session.Enemies.Count == 2,
                "The prototype formation should be two party members versus two Sentinels.");
            Require(
                CountActive<CombatantCardView>() == 4,
                "Combatant cards do not match the two formations.");
            Require(
                view.presentationPlayer != null &&
                view.presentationPlayer.HasCoreReferences,
                "Combat presentation references are incomplete.");
            ValidateBattleMusicPlaying();
            Require(
                Mathf.Approximately(
                    view.presentationPlayer.PresentationSpeedMultiplier,
                    1.5f) &&
                Mathf.Approximately(
                    view.presentationPlayer.GetEffectiveDuration(0.36f),
                    0.24f),
                "Combat presentation speed is not applied to visual timing.");
            Require(
                Mathf.Approximately(
                    view.presentationPlayer.CombatCanvasAlpha,
                    view.presentationPlayer.IsOpening ? 0f : 1f),
                "Combat opening transition exposed the world canvas.");
            Require(
                ActiveOptions().Length == 4 &&
                FindOption("Action") != null,
                "The four English command categories are not visible.");
            Require(
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Combat has no keyboard/controller focus.");
            Require(
                !view.logRoot.activeSelf &&
                !controller.IsCombatLogOpen &&
                view.helpText.gameObject.activeSelf &&
                !string.IsNullOrWhiteSpace(view.helpText.text),
                "The removed combat log resurfaced or hints are missing.");
            Require(
                inventory.GetQuantity("linen_bandage") == 3 &&
                inventory.GetQuantity("waking_salts") == 1,
                "The Combat Trial Console did not provide prototype supplies.");

            pauseMenu?.OpenPauseMenu();
            gameMenu?.OpenGameMenu();
            CheatConsole.ToggleConsole();
            Require(
                pauseMenu == null || !pauseMenu.IsPaused,
                "Pause menu opened over combat.");
            Require(
                gameMenu == null || !gameMenu.IsOpen,
                "Game menu opened over combat.");
            Require(!CheatConsole.IsOpen, "Cheat Console opened over combat.");
            CaptureInitialCombatantCards();
        }

        private static IEnumerator PlanFirstRound()
        {
            ClickOption("Action"); yield return null;
            ClickOption("Defend"); yield return null;
            Require(controller.Session.PlayerActions.Count == 1, "Could not prepare Back test.");
            CombatController.TryHandleBackInput(); CombatController.TryHandleBackInput();
            Require(controller.Session.PlayerActions.Count == 0, "Back consumed twice or did not undo.");
            yield return null;
            ClickOption("Action"); yield return null;
            ClickOption("Attack"); yield return null;
            CombatOptionButtonView[] targets = ActiveOptions();
            Require(
                targets.Length == 2,
                "The target-memory test requires two living enemies.");
            rememberedTargetTitle = targets[1].Title;
            targets[1].Button.onClick.Invoke(); yield return null;
            ClickOption("Action"); yield return null;
            ClickOption("Defend");
            Require(
                controller.Session.Phase == CombatPhase.Resolving &&
                controller.Session.Timeline.Count == 4,
                "The last choice did not start the four-action round.");
            Require(
                controller.Session.Timeline[0].Command ==
                CombatCommandType.Defend,
                "Defend priority was not retained in the internal action order.");
            Require(
                !view.confirmButton.gameObject.activeInHierarchy && !view.timelineRoot.activeInHierarchy,
                "Removed confirmation/order preview is visible.");
            Require(
                controller.Session.Phase == CombatPhase.Resolving,
                "The last choice did not begin deterministic resolution.");
        }

        private static void CaptureInitialCombatantCards()
        {
            initialCombatantCardIds.Clear();
            CombatantCardView[] cards =
                view.root.GetComponentsInChildren<CombatantCardView>(false);
            for (int i = 0; i < cards.Length; i++)
            {
                Require(
                    !string.IsNullOrWhiteSpace(cards[i].RuntimeId),
                    "A combatant card has no runtime binding.");
                initialCombatantCardIds[cards[i].RuntimeId] =
                    cards[i].GetInstanceID();
            }
            Require(
                initialCombatantCardIds.Count == 4,
                "Combatant card bindings are incomplete.");
        }

        private static void ValidatePresentationAfterFirstRound()
        {
            CombatantCardView[] cards =
                view.root.GetComponentsInChildren<CombatantCardView>(false);
            Require(
                cards.Length == initialCombatantCardIds.Count,
                "Combatant cards were rebuilt during resolution.");
            for (int i = 0; i < cards.Length; i++)
            {
                Require(
                    initialCombatantCardIds.TryGetValue(
                        cards[i].RuntimeId,
                        out int instanceId) &&
                    instanceId == cards[i].GetInstanceID(),
                    "Combatant card identity changed during resolution.");
            }
            Require(
                view.presentationPlayer.PresentedCueCount > 0 &&
                view.presentationPlayer.SpawnedFloatingTextCount > 0,
                "Combat events did not produce presentation feedback.");
        }

        private static void ValidateRememberedRoundPlan()
        {
            Require(
                controller.Session.PlayerActions.Count == 0 &&
                controller.CurrentSelectionMode == "Commands" &&
                EventSystem.current.currentSelectedGameObject == FindOption("Action").Button.gameObject,
                "Previous commands should only preselect options, not restore a plan.");
        }

        private static IEnumerator PlanItemRound()
        {
            for (int i = 0; i < 6; i++) yield return null;
            Require(controller.Session.PlayerActions.Count == 0, "Remembered actions auto-started the next turn.");
            ClickOption("Action"); yield return null;
            Require(EventSystem.current.currentSelectedGameObject == FindOption("Attack").Button.gameObject,
                "Previous Attack was not preselected.");
            ClickOption("Attack"); yield return null;
            CombatOptionButtonView rememberedTarget =
                FindOption(rememberedTargetTitle);
            Require(
                rememberedTarget != null &&
                EventSystem.current.currentSelectedGameObject ==
                    rememberedTarget.Button.gameObject,
                "The last valid target was not preselected.");
            rememberedTarget.Button.onClick.Invoke(); yield return null;
            ClickOption("Bag"); yield return null;
            Require(view.actorText.text == "Bag" && !view.instructionText.gameObject.activeSelf &&
                view.root.GetComponentsInChildren<CombatOptionButtonView>().All(option => option.GetComponentsInChildren<Text>().Length == 1) &&
                view.helpText.text.Contains("Quantity:"), "Bag quantity must appear only in the selected item's details.");
            foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatCompact_Bag_" + size.x + ".png", size.x, size.y,
                    () => UiTextReadabilityAssertions.AssertVisibleTextFits(view.panels.information, "Bag list"));
            ClickOption("Linen Bandage"); yield return null;
            ClickOption("Kaelo");
            Require(
                controller.Session.Phase == CombatPhase.Resolving,
                "The Bag round did not start immediately.");
            Require(
                controller.Session.BagCommittedThisRound,
                "The once-per-round Bag commitment was not recorded.");
        }

        private static IEnumerator Flatten(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    var current = stack.Peek();
                    if (!current.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current.Current is IEnumerator child) stack.Push(child);
                    else yield return current.Current;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
        }

        private static void TickAttackRounds()
        {
            if (controller.Session == null)
            {
                throw new InvalidOperationException(
                    "Combat closed before a victory result.");
            }

            if (controller.Session.Outcome == CombatOutcome.Victory &&
                controller.CurrentSelectionMode == "Result")
            {
                Debug.Log("Combat smoke: victory reached.");
                ValidateVictory();
                inputRoutine = Flatten(CaptureVictoryThenContinue());
                phase = TestPhase.WaitVictoryClose;
                return;
            }

            if (view.presentationPlayer.IsPresenting)
            {
                return;
            }

            if (controller.Session.Phase != CombatPhase.PlayerSelection)
            {
                return;
            }
            Require(
                controller.Session.RoundNumber <= 12,
                "The balanced prototype encounter did not finish within twelve rounds.");
            if (controller.CurrentSelectionMode == "Commands") ClickOption(controller.IsActionMenuOpen ? "Attack" : "Action");
            else if (controller.CurrentSelectionMode == "Targets") ClickFirstOption();
        }

        private static void ValidateVictory()
        {
            Require(view.resultRoot.activeSelf, "Victory result is hidden.");
            ValidateResultPresentation();
            ValidateBattleMusicStopping();
            Require(
                view.resultTitleText.text == "Victory",
                "English Victory title is incorrect.");
            Require(
                inventory.Bronze == 40,
                "Combat and mission Bronze rewards were not both granted.");
            Require(
                inventory.GetQuantity("linen_bandage") == 3,
                "The consumed Bandage and encounter item reward are inconsistent.");
            Require(
                inventory.GetQuantity("waking_salts") == 2,
                "The combat mission item reward was not granted.");
            Require(
                party.FindMember("kaelo").experience > 0 &&
                party.FindMember("jonah").experience > 0,
                "Active party members did not receive Experience.");
            PartyMemberSaveData kaelo = party.FindMember("kaelo");
            int expectedKaeloHealth = Mathf.Clamp(
                controller.Session.Party[0].CurrentHealth, 1, party.GetMaximumHealth(kaelo));
            Require(
                kaelo.currentHealth == expectedKaeloHealth,
                "Combat Health was not carried over without an unintended full heal.");
            QuestSaveData combatQuest =
                questLog.FindQuest("prototype_combat_trials");
            Require(
                combatQuest != null &&
                combatQuest.state == QuestSaveState.Completed &&
                combatQuest.rewardsClaimed,
                "Victory did not complete and claim the combat mission.");
            Require(
                controller.LastOutcomeResult != null &&
                controller.LastOutcomeResult.QuestProgress.Count == 2 &&
                controller.LastOutcomeResult.QuestRewards.Count == 1,
                "The committed outcome did not record mission progress and rewards.");
            Require(
                view.rewardsView.questsText.text.Contains("Mission completed"),
                "Victory summary does not report the completed mission.");
            var result = controller.LastOutcomeResult;
            Require(view.rewardsView.bronzeValue.text == "+" + result.BronzeGained &&
                view.rewardsView.Rows.Count == result.Members.Count + result.Items.Count,
                "Structured rewards differ from the committed result.");
            foreach (var member in result.Members)
                Require(view.rewardsView.Rows.Any(row => row.nameText.text == member.DisplayName &&
                    row.amountText.text.Contains(member.Experience.ToString()) && row.detailText.text.Contains(member.CurrentLevel.ToString())),
                    "Experience or final level is absent from the committed member row: " + member.CharacterId);
        }

        private static IEnumerator CaptureVictoryThenContinue()
        {
            foreach (int width in new[] { 640, 1920, 2560 })
                yield return ChapterOnePanoramaPlayModeChecks.Capture(
                    "CombatRewards_LiveVictory_" + width + ".png", width, width == 640 ? 480 : 1080,
                    beforeRead: ValidateResultPresentation);
            var result = controller.LastOutcomeResult;
            int bronze = inventory.Bronze;
            SetLocale("it");
            yield return null;
            yield return ChapterOnePanoramaPlayModeChecks.Capture(
                "CombatRewards_LiveVictory_IT_1920.png", 1920, 1080, beforeRead: ValidateResultPresentation);
            Require(ReferenceEquals(controller.LastOutcomeResult, result) && inventory.Bronze == bronze &&
                view.rewardsView.Rows.Count == result.Members.Count + result.Items.Count,
                "Changing result language duplicated rewards or rebuilt the committed outcome.");
            SetLocale("en");
            view.resultContinueButton.onClick.Invoke();
            frame = 0;
            transitionDeadline = Time.unscaledTime + 2f;
        }

        private static void ValidateResultPresentation()
        {
            Require(!view.partyContent.gameObject.activeSelf && !view.enemyContent.gameObject.activeSelf,
                "Live combatant names/HP/Energy overlap the result.");
            Require(!view.commandPanel.gameObject.activeSelf && !view.logRoot.activeSelf &&
                !view.timelineRoot.activeSelf && view.panels.Page == CombatPanelPage.Hidden && !view.panels.inputShield.activeSelf,
                "Live commands or an input shield remain active over the result.");
            Require(view.resultRoot.transform.GetSiblingIndex() == view.resultRoot.transform.parent.childCount - 1,
                "The result is not the frontmost combat panel.");
            Require(view.resultContinueButton.IsActive() && view.resultContinueButton.interactable &&
                EventSystem.current.currentSelectedGameObject == view.resultContinueButton.gameObject,
                "Result confirmation lost its keyboard/controller focus.");
        }

        private static IEnumerator StartItalianEscape()
        {
            PlayerPrefs.SetInt(GameSettingsKeys.CombatHints, 0);
            PlayerPrefs.SetInt(GameSettingsKeys.AutoOpenCombatLog, 0);
            Require(
                interactable.CanInteract(null),
                "Combat Trial Console did not reactivate after victory.");
            interactable.Interact(null);
            ValidateBattleMusicPlaying();
            Require(view.partyContent.gameObject.activeSelf && view.enemyContent.gameObject.activeSelf && !view.resultRoot.activeSelf,
                "The next encounter did not restore the live HUD after the result.");
            Require(
                !view.helpText.gameObject.activeSelf &&
                !view.logRoot.activeSelf &&
                !controller.IsCombatLogOpen,
                "Disabled combat hints or auto-open log preference was ignored.");
            view.logToggleButton.onClick.Invoke();
            Require(
                !view.logRoot.activeSelf && !controller.IsCombatLogOpen,
                "An obsolete log control reopened the removed panel.");
            Require(
                view.encounterTitleText.text == "Prova delle Sentinelle" &&
                FindOption("Azione") != null,
                "Combat did not use the saved Italian locale.");
            while (view.presentationPlayer.IsOpening) yield return null;
            yield return null;
            Debug.Log("Escape fixture ready: frame=" + Time.frameCount + ", transition=" + view.panels.IsTransitioning +
                ", release=" + typeof(CombatController).GetField("submitReleaseRequired", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(controller) +
                ", lastSubmit=" + typeof(CombatController).GetField("lastOptionSubmitFrame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(controller));
            ClickOption("Fuggi"); yield return null;
            ClickOption("Azione"); yield return null;
            ClickOption("Difendi");
            double resolutionDeadline = EditorApplication.timeSinceStartup + 5;
            while (controller.Session.Phase != CombatPhase.Resolving && controller.Session.Outcome != CombatOutcome.Escaped &&
                EditorApplication.timeSinceStartup < resolutionDeadline) yield return null;
            Require(
                controller.Session.Phase == CombatPhase.Resolving || controller.Session.Outcome == CombatOutcome.Escaped,
                "Italian Escape plan did not start directly: " + controller.CurrentSelectionMode + ", actions=" +
                string.Join(",", controller.Session.PlayerActions.Select(action => action.ActorRuntimeId + ":" + action.Command)));
        }

        private static void ValidateItalianEscape()
        {
            ValidateResultPresentation();
            ValidateBattleMusicStopping();
            Require(
                view.resultTitleText.text == "Fuga riuscita",
                "Italian Escape result is incorrect.");
            Require(
                inventory.Bronze == 36 &&
                controller.LastOutcomeResult.BronzeLost == 4,
                "Escape did not apply the canonical ten-percent Bronze penalty.");
        }

        private static void ValidateBattleMusicPlaying()
        {
            CombatMusicPlayer music = controller.MusicPlayer;
            Require(
                music != null &&
                music.AudioSource != null &&
                music.GenericBattleClip != null,
                "Generic battle music references are incomplete.");
            Require(
                music.CurrentClip == music.GenericBattleClip &&
                music.IsPlaying &&
                !music.IsStopping,
                "Generic battle music did not start with the encounter.");
            Require(
                music.MusicMixerGroup != null &&
                music.MusicMixerGroup.name == "Music" &&
                music.AudioSource.outputAudioMixerGroup ==
                    music.MusicMixerGroup &&
                music.AudioSource.loop &&
                !music.AudioSource.ignoreListenerPause,
                "Battle music is not routed or configured correctly.");
        }

        private static void ValidateBattleMusicStopping()
        {
            CombatMusicPlayer music = controller.MusicPlayer;
            Require(
                music != null &&
                (music.IsStopping || !music.IsPlaying),
                "Battle music did not begin stopping at combat outcome.");
        }

        private static bool IsPlanningRound(int round)
        {
            return controller.Session != null &&
                controller.Session.Outcome == CombatOutcome.None &&
                controller.Session.Phase == CombatPhase.PlayerSelection &&
                controller.Session.RoundNumber == round &&
                controller.CurrentSelectionMode == "Commands" &&
                !view.presentationPlayer.IsPresenting;
        }

        private static void PrepareCombatSettings()
        {
            hadRememberCommandsPreference = PlayerPrefs.HasKey(
                GameSettingsKeys.RememberPreviousCombatCommands);
            originalRememberCommandsPreference = PlayerPrefs.GetInt(
                GameSettingsKeys.RememberPreviousCombatCommands,
                0);
            hadCombatSpeedPreference = PlayerPrefs.HasKey(
                GameSettingsKeys.CombatPresentationSpeed);
            originalCombatSpeedPreference = PlayerPrefs.GetInt(
                GameSettingsKeys.CombatPresentationSpeed,
                1);
            hadRememberTargetPreference = PlayerPrefs.HasKey(
                GameSettingsKeys.RememberLastCombatTarget);
            originalRememberTargetPreference = PlayerPrefs.GetInt(
                GameSettingsKeys.RememberLastCombatTarget,
                1);
            hadCombatHintsPreference = PlayerPrefs.HasKey(
                GameSettingsKeys.CombatHints);
            originalCombatHintsPreference = PlayerPrefs.GetInt(
                GameSettingsKeys.CombatHints,
                1);
            hadAutoOpenLogPreference = PlayerPrefs.HasKey(
                GameSettingsKeys.AutoOpenCombatLog);
            originalAutoOpenLogPreference = PlayerPrefs.GetInt(
                GameSettingsKeys.AutoOpenCombatLog,
                1);
            PlayerPrefs.SetInt(
                GameSettingsKeys.RememberPreviousCombatCommands,
                1);
            PlayerPrefs.SetInt(
                GameSettingsKeys.CombatPresentationSpeed,
                2);
            PlayerPrefs.SetInt(
                GameSettingsKeys.RememberLastCombatTarget,
                1);
            PlayerPrefs.SetInt(GameSettingsKeys.CombatHints, 1);
            PlayerPrefs.SetInt(GameSettingsKeys.AutoOpenCombatLog, 1);
            PlayerPrefs.Save();
        }

        private static CombatOptionButtonView FindOption(string title)
        {
            if (title == "Escape") title = "Flee";
            if (title == "Fuggi") title = "Fuga";
            CombatOptionButtonView[] options = ActiveOptions();
            for (int i = 0; i < options.Length; i++)
            {
                if (string.Equals(
                    options[i].Title,
                    title,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return options[i];
                }
            }
            return null;
        }

        private static void ClickOption(string title)
        {
            CombatOptionButtonView option = FindOption(title);
            Require(option != null, "Missing combat option: " + title);
            Require(
                option.Button.interactable,
                "Combat option is disabled: " + title);
            option.Button.onClick.Invoke();
        }

        private static void ClickFirstOption()
        {
            CombatOptionButtonView[] options = ActiveOptions();
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Button.interactable)
                {
                    options[i].Button.onClick.Invoke();
                    return;
                }
            }
            throw new InvalidOperationException(
                "No interactable combat option is available.");
        }

        private static CombatOptionButtonView[] ActiveOptions()
        {
            return view.root.GetComponentsInChildren<
                CombatOptionButtonView>(false);
        }

        private static int CountActive<T>() where T : Component
        {
            return view.root.GetComponentsInChildren<T>(false).Length;
        }

        private static void ValidateResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.root.transform,
                "Combat interface");
            RectTransform overlay = view.root.GetComponent<RectTransform>();
            RectTransform selection =
                view.selectionRoot.GetComponent<RectTransform>();
            RectTransform formation =
                view.enemyContent.parent as RectTransform;
            RectTransform timeline =
                view.timelineRoot.GetComponent<RectTransform>();
            Require(
                overlay.rect.width > 0f &&
                overlay.rect.height > 0f &&
                selection.rect.width >= 650f &&
                selection.rect.height > 0f,
                "Combat command layout collapsed at " +
                Screen.width + "x" + Screen.height + ".");
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.commandPanel, "Compact command hub");
            Require(
                formation != null &&
                formation.rect.width >= 600f &&
                timeline.rect.width >= 240f &&
                !view.logRoot.activeSelf,
                "Combat battlefield columns collapsed at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                IsInside(view.enemyContent, formation) &&
                IsInside(view.partyContent, formation),
                "Combat formations exceed their panel at " +
                Screen.width + "x" + Screen.height + ".");

            CombatantCardView[] cards =
                view.root.GetComponentsInChildren<CombatantCardView>(false);
            Require(
                cards.Length == 4,
                "Combatant cards are missing at " +
                Screen.width + "x" + Screen.height + ".");
            for (int i = 0; i < cards.Length; i++)
            {
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    cards[i],
                    "Combatant card " + (i + 1));
                RectTransform card =
                    cards[i].transform as RectTransform;
                RectTransform cardParent =
                    card != null ? card.parent as RectTransform : null;
                Require(
                    card != null &&
                    cardParent != null &&
                    card.rect.width >= 150f &&
                    card.rect.height + 1 >= LayoutUtility.GetPreferredHeight(card) &&
                    IsInside(card, cardParent),
                    "Combatant card " + i +
                    " collapsed or escaped its row at " +
                    Screen.width + "x" + Screen.height + ".");
            }
        }

        private static bool IsInside(
            RectTransform child,
            RectTransform parent)
        {
            var childCorners = new Vector3[4];
            var parentCorners = new Vector3[4];
            child.GetWorldCorners(childCorners);
            parent.GetWorldCorners(parentCorners);
            const float tolerance = 1f;
            return childCorners[0].x >= parentCorners[0].x - tolerance &&
                childCorners[0].y >= parentCorners[0].y - tolerance &&
                childCorners[2].x <= parentCorners[2].x + tolerance &&
                childCorners[2].y <= parentCorners[2].y + tolerance;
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
                    PlayerPrefs.SetString("divinium.language", code);
                    return;
                }
            }
            throw new InvalidOperationException("Missing locale: " + code);
        }

        private static void SetResolution(int width, int height)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            if (!Application.isBatchMode)
            {
                Type gameViewType =
                    typeof(EditorWindow).Assembly.GetType(
                        "UnityEditor.GameView");
                gameViewWindow ??= EditorWindow.GetWindow(gameViewType);
                MethodInfo setCustomResolution =
                    gameViewType.GetMethod(
                        "SetCustomResolution",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                Require(
                    setCustomResolution != null,
                    "Unity GameView.SetCustomResolution is unavailable.");
                setCustomResolution.Invoke(
                    gameViewWindow,
                    new object[]
                    {
                        new Vector2(width, height),
                        "DIVINIUM Combat Test"
                    });
                gameViewWindow.Repaint();
                return;
            }
        }

        private static void CaptureGameViewSettings()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            Type gameViewType =
                typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            gameViewWindow = EditorWindow.GetWindow(gameViewType);
            PropertyInfo selectedSize = gameViewType.GetProperty(
                "selectedSizeIndex",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
            if (selectedSize != null)
            {
                originalGameViewSizeIndex =
                    (int)selectedSize.GetValue(gameViewWindow);
            }
        }

        private static void RestoreResolution()
        {
            if (!Application.isBatchMode &&
                gameViewWindow != null &&
                originalGameViewSizeIndex >= 0)
            {
                Type gameViewType =
                    typeof(EditorWindow).Assembly.GetType(
                        "UnityEditor.GameView");
                PropertyInfo selectedSize = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
                selectedSize?.SetValue(
                    gameViewWindow,
                    originalGameViewSizeIndex);
                gameViewWindow.Repaint();
                return;
            }
            Screen.SetResolution(
                Mathf.Max(640, originalScreenWidth),
                Mathf.Max(480, originalScreenHeight),
                FullScreenMode.Windowed);
        }

        private static void RequestScreenshot(string fileName)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            ScreenCapture.CaptureScreenshot(path);
        }

        private static void ValidateScreenshot(
            string fileName,
            int expectedWidth,
            int expectedHeight)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            Require(
                File.Exists(path),
                "Screenshot was not created: " + fileName);
            var texture =
                new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(
                    texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Combat screenshot has the wrong resolution: " +
                    texture.width + "x" + texture.height + ".");
                Require(
                    ContainsCombatPalette(texture),
                    "Combat UI palette or content is missing at " +
                    expectedWidth + "x" + expectedHeight + ".");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsCombatPalette(Texture2D texture)
        {
            int dark = 0;
            int teal = 0;
            int gold = 0;
            for (int y = 0; y < texture.height; y += 4)
            {
                for (int x = 0; x < texture.width; x += 4)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.1f)
                    {
                        dark++;
                    }
                    if (pixel.g > 0.28f &&
                        pixel.b > 0.25f &&
                        pixel.g > pixel.r * 1.25f)
                    {
                        teal++;
                    }
                    if (pixel.r > 0.42f &&
                        pixel.g > 0.25f &&
                        pixel.r > pixel.b * 1.35f)
                    {
                        gold++;
                    }
                }
            }
            return dark > 900 && teal > 8 && gold > 8;
        }

        private static void Complete()
        {
            Debug.Log("Combat smoke: Italian escape reached.");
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
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            RestoreIntPreference(
                GameSettingsKeys.RememberPreviousCombatCommands,
                hadRememberCommandsPreference,
                originalRememberCommandsPreference);
            RestoreIntPreference(
                GameSettingsKeys.CombatPresentationSpeed,
                hadCombatSpeedPreference,
                originalCombatSpeedPreference);
            RestoreIntPreference(
                GameSettingsKeys.RememberLastCombatTarget,
                hadRememberTargetPreference,
                originalRememberTargetPreference);
            RestoreIntPreference(
                GameSettingsKeys.CombatHints,
                hadCombatHintsPreference,
                originalCombatHintsPreference);
            RestoreIntPreference(
                GameSettingsKeys.AutoOpenCombatLog,
                hadAutoOpenLogPreference,
                originalAutoOpenLogPreference);
            PlayerPrefs.Save();
            RestoreResolution();
        }

        private static void RestoreIntPreference(
            string key,
            bool existed,
            int value)
        {
            if (existed)
            {
                PlayerPrefs.SetInt(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static void Require(bool condition, string message)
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
            bool exitWhenFinished =
                SessionState.GetBool(ExitWhenFinishedKey, false);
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

        private enum TestPhase
        {
            SceneSettle,
            Capture16By9,
            WaitOpening16By9,
            Validate16By9,
            CaptureUltrawide,
            ValidateUltrawide,
            CaptureLowResolution,
            ValidateLowResolution,
            PrepareActionFeedback,
            CaptureActionFeedback,
            ValidateActionFeedback,
            WaitFirstRound,
            WaitItemRound,
            FinishBattle,
            WaitVictoryClose,
            StartItalianCombat,
            WaitItalianEscape,
            WaitItalianClose
        }
    }
}
