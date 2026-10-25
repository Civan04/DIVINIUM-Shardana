using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatFormationLayoutPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.combat_formation_layout_smoke.running";
        private const string ErrorKey =
            "divinium.combat_formation_layout_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.combat_formation_layout_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static readonly string[] TestPartyIds =
        {
            "kaelo",
            "jonah",
            "arua",
            "silar"
        };

        private static CombatController controller;
        private static CombatView view;
        private static PartyRosterComponent party;
        private static EnemyDefinition enemy;
        private static EncounterDefinition runtimeEncounter;
        private static MethodInfo closeCombatMethod;
        private static int partyCount;
        private static int enemyCount;
        private static int frame;
        private static float deadline;
        private static TestPhase phase;
        private static readonly Stack<IEnumerator> diagnostics = new Stack<IEnumerator>();
        private static readonly Dictionary<Canvas, bool> explorationCanvases = new Dictionary<Canvas, bool>();

        static CombatFormationLayoutPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Combat/Run Formation Layout Smoke Test")]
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
                        ? "Combat formation layout smoke test passed."
                        : "Combat formation layout smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                LocalizationSettings.InitializationOperation.WaitForCompletion();
                controller =
                    UnityEngine.Object.FindFirstObjectByType<CombatController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                party =
                    UnityEngine.Object.FindFirstObjectByType<
                        PartyRosterComponent>(FindObjectsInactive.Include);

                Require(controller != null, "CombatController is missing.");
                Require(
                    view != null && view.HasCoreReferences,
                    "CombatView references are incomplete.");
                Require(party != null, "PartyRosterComponent is missing.");
                explorationCanvases.Clear();
                foreach (var map in UnityEngine.Object.FindObjectsByType<DiviniumShardana.Mapping.MapView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (map.PresentationMode != DiviniumShardana.Mapping.MapPresentationMode.Minimap) continue;
                    var canvas = map.GetComponentInParent<Canvas>(true);
                    if (canvas != null) explorationCanvases[canvas] = canvas.enabled;
                }
                enemy = controller.ContentCatalog?.FindEnemy(
                    "training_sentinel");
                Require(enemy != null, "Training Sentinel is missing.");

                closeCombatMethod = typeof(CombatController).GetMethod(
                    "CloseCombat",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Require(
                    closeCombatMethod != null,
                    "CombatController.CloseCombat is unavailable.");

                PrepareParty();
                controller.ActionPresentationDelay = 0.01f;
                partyCount = 1;
                enemyCount = 1;
                frame = 0;
                phase = TestPhase.SceneSettle;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void PrepareParty()
        {
            party.RestoreSave(new GameSaveData
            {
                party = new PartySaveData()
            });
            for (int i = 0; i < TestPartyIds.Length; i++)
            {
                Require(
                    party.Recruit(TestPartyIds[i], 3, true),
                    "Could not recruit " + TestPartyIds[i] + ".");
            }
            Require(
                party.SetActiveParty(TestPartyIds),
                "Could not prepare the four-member test party.");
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
                switch (phase)
                {
                    case TestPhase.SceneSettle:
                        if (++frame >= 4)
                        {
                            Require(GameSaveSession.IsGameplayReady, "Formation fixture save owners did not initialize.");
                            phase = TestPhase.StartEncounter;
                        }
                        break;

                    case TestPhase.StartEncounter:
                        StartCurrentEncounter();
                        deadline = Time.unscaledTime + 2f;
                        phase = TestPhase.WaitForOpening;
                        break;

                    case TestPhase.WaitForOpening:
                        if (!view.presentationPlayer.IsOpening)
                        {
                            ValidateCurrentFormation();
                            if ((partyCount == 1 || partyCount == 4) && enemyCount == partyCount)
                            {
                                diagnostics.Push(VerifyCommandHub());
                                phase = TestPhase.Diagnostics;
                                break;
                            }
                            CloseCurrentEncounter();
                            frame = 0;
                            deadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitForClose;
                            break;
                        }
                        Require(
                            Time.unscaledTime < deadline,
                            CurrentLabel() + " opening transition timed out.");
                        break;

                    case TestPhase.Diagnostics:
                        while (diagnostics.Count > 0)
                        {
                            var current = diagnostics.Peek();
                            if (!current.MoveNext()) { (diagnostics.Pop() as IDisposable)?.Dispose(); continue; }
                            if (current.Current is IEnumerator child) { diagnostics.Push(child); continue; }
                            return;
                        }
                        CloseCurrentEncounter(); frame = 0; deadline = Time.unscaledTime + 2;
                        phase = TestPhase.WaitForClose;
                        break;

                    case TestPhase.WaitForClose:
                        if (!CombatController.IsCombatActive &&
                            !view.root.activeSelf &&
                            Time.timeScale > 0f)
                        {
                            bool restored = true;
                            foreach (var entry in explorationCanvases) restored &= entry.Key.enabled == entry.Value;
                            if (!restored) { Require(Time.unscaledTime < deadline, "Exploration HUD was not restored after combat."); break; }
                            DestroyRuntimeEncounter();
                            if (!MoveNextFormation())
                            {
                                Complete();
                                return;
                            }
                            phase = TestPhase.StartEncounter;
                            break;
                        }
                        Require(
                            Time.unscaledTime < deadline,
                            CurrentLabel() + " did not close cleanly.");
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void StartCurrentEncounter()
        {
            var activeParty = new string[partyCount];
            Array.Copy(TestPartyIds, activeParty, partyCount);
            Require(
                party.SetActiveParty(activeParty),
                "Could not prepare " + CurrentLabel() + " party formation.");

            var entry = new EncounterEnemyEntry();
            entry.Configure(enemy, enemyCount);
            runtimeEncounter =
                ScriptableObject.CreateInstance<EncounterDefinition>();
            runtimeEncounter.name = "Layout Test " + CurrentLabel();
            runtimeEncounter.Configure(
                "layout_test_" + partyCount + "v" + enemyCount,
                "Formation Test " + CurrentLabel(),
                "Test Formazione " + CurrentLabel(),
                "Runtime encounter used to validate every formation size.",
                "Incontro runtime usato per verificare ogni formazione.",
                "Controlled Resonance",
                "Risonanza Controllata",
                new List<EncounterEnemyEntry> { entry },
                true,
                1f,
                Array.Empty<EncounterItemReward>(),
                1700 + partyCount * 10 + enemyCount,
                EncounterMusicMode.Silent);

            Require(
                controller.StartEncounter(runtimeEncounter),
                "Could not start " + CurrentLabel() + ". enabled=" + controller.enabled +
                ", paused=" + DiviniumShardana.Gameplay.GameplayTimeCoordinator.IsPaused +
                ", dialogue=" + DiviniumShardana.Dialogue.DialogueController.IsDialogueActive +
                ", menu=" + DiviniumShardana.UI.GameMenuController.IsAnyOpen +
                ", console=" + DiviniumShardana.UI.CheatConsole.IsOpen +
                ", loading=" + DiviniumShardana.UI.LoadingScreen.IsLoading);
        }

        private static void ValidateCurrentFormation()
        {
            Canvas.ForceUpdateCanvases();
            foreach (var entry in explorationCanvases) Require(!entry.Key.enabled, "Exploration HUD overlaps the battle interface.");
            Require(
                controller.Session != null &&
                controller.Session.Party.Count == partyCount &&
                controller.Session.Enemies.Count == enemyCount,
                CurrentLabel() + " session has the wrong combatant counts.");

            CombatantCardView[] partyCards =
                view.partyContent.GetComponentsInChildren<
                    CombatantCardView>(false);
            CombatantCardView[] enemyCards =
                view.enemyContent.GetComponentsInChildren<
                    CombatantCardView>(false);
            Require(
                partyCards.Length == partyCount &&
                enemyCards.Length == enemyCount,
                CurrentLabel() + " rendered the wrong number of cards.");

            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.root.transform,
                "Combat " + CurrentLabel());
            ValidateRow(partyCards, view.partyContent, "Party");
            ValidateRow(enemyCards, view.enemyContent, "Enemy");
            Debug.Log("Combat layout validated: " + CurrentLabel() + ".");
        }

        private static IEnumerator VerifyCommandHub()
        {
            foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatHub_" + CurrentLabel() + "_Home_" + size.x + ".png", size.x, size.y);
            Require(Options().Length == 4, "Home must contain exactly four categories.");
            var inspection = view.partyContent.GetComponentInChildren<CombatantCardView>();
            EventSystem.current.SetSelectedGameObject(inspection.gameObject); yield return null;
            Canvas.ForceUpdateCanvases();
            var helpScroll = view.helpText.GetComponentInParent<ScrollRect>(true);
            Require(helpScroll.content.rect.height > helpScroll.viewport.rect.height, "Detailed inspection is not available in scrollable help.");
            double scrollDeadline = EditorApplication.timeSinceStartup + 3;
            while (!helpScroll.verticalScrollbar.IsActive() || Mathf.Abs(helpScroll.verticalScrollbar.value - 1) > .01f)
            {
                Require(EditorApplication.timeSinceStartup < scrollDeadline, "Description scrollbar did not finish its layout.");
                yield return null;
            }
            EventSystem.current.SetSelectedGameObject(helpScroll.verticalScrollbar.gameObject);
            float beforeScroll = helpScroll.verticalNormalizedPosition;
            Require(helpScroll.verticalScrollbar.IsActive() && helpScroll.verticalScrollbar.IsInteractable(), "Description scrollbar is unavailable: active=" + helpScroll.verticalScrollbar.IsActive() + ", interactable=" + helpScroll.verticalScrollbar.IsInteractable() + ", content=" + helpScroll.content.rect.height + ", viewport=" + helpScroll.viewport.rect.height);
            ExecuteEvents.Execute(helpScroll.verticalScrollbar.gameObject, new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down, moveVector = Vector2.down }, ExecuteEvents.moveHandler);
            Debug.Log("COMBAT DETAIL MOVE: bar=" + helpScroll.verticalScrollbar.value + ", scroll=" + helpScroll.verticalNormalizedPosition + ", size=" + helpScroll.verticalScrollbar.size);
            yield return null;
            Require(helpScroll.verticalNormalizedPosition < beforeScroll, "Directional navigation cannot scroll combat details: " + beforeScroll + " -> " + helpScroll.verticalNormalizedPosition + ".");
            PressOption("Action", "Azione"); yield return null;
            Require(controller.IsActionMenuOpen && Options().Length == 4, "Action must contain four basic commands.");
            PressOption("Attack", "Attacca"); yield return null;
            Require(controller.CurrentSelectionMode == "Targets" && Options().Length == enemyCount, "Attack target list is incomplete.");
            Press(view.backButton); yield return null;
            Require(controller.IsActionMenuOpen, "Target Back did not restore Action.");
            Press(view.backButton); yield return null;
            Require(!controller.IsActionMenuOpen && Options().Length == 4, "Action Back did not restore the category hub.");
            if (partyCount == 4)
            {
                PressOption("Flee", "Fuga"); yield return null;
                Require(controller.Session.PlayerActions.Count == 1, "Flee did not plan an action.");
                Require(!FindOption("Flee", "Fuga").Button.interactable, "Second party member can plan a duplicate Flee.");
                controller.UndoLastAction(); yield return null;
                foreach (string action in new[] { "Attack", "Defend", "Dodge", "Heal" })
                {
                    controller.Session.Party[0].ApplyDamage(1);
                    PressOption("Action", "Azione"); yield return null;
                    PressOption(action, action == "Attack" ? "Attacca" : action == "Defend" ? "Difendi" : action == "Dodge" ? "Schiva" : "Cura");
                    yield return null;
                    if (controller.CurrentSelectionMode == "Targets") { Press(Options()[0].Button); yield return null; }
                    Require(controller.Session.PlayerActions.Count == 1, "Basic command did not produce exactly one plan: " + action);
                    controller.UndoLastAction(); yield return null;
                }
                var inventory = UnityEngine.Object.FindFirstObjectByType<InventorySaveComponent>();
                inventory.AddItem("linen_bandage", 1);
                int quantity = inventory.GetQuantity("linen_bandage");
                PressOption("Action", "Azione"); Press(view.backButton); yield return null;
                PressOption("Bag", "Borsa"); yield return null;
                Press(Options()[0].Button); yield return null;
                if (controller.CurrentSelectionMode == "Targets") { Press(Options()[0].Button); yield return null; }
                Require(controller.Session.BagCommittedThisRound && !FindOption("Bag", "Borsa").Button.interactable, "Bag can be planned twice in one round.");
                controller.UndoLastAction(); yield return null;
                Require(!controller.Session.BagCommittedThisRound && inventory.GetQuantity("linen_bandage") == quantity, "Cancelled Bag consumed an item or kept its round commitment.");

                controller.Session.Party[2].GainEnergy(100);
                for (int member = 0; member < 2; member++) { PressOption("Action", "Azione"); PressOption("Defend", "Difendi"); yield return null; }
                PressOption("Technique", "Tecnica"); yield return null;
                Require(controller.CurrentSelectionMode == "Techniques", "Technique category did not open its list.");
                foreach (var option in Options())
                    if (option.Button.interactable) { Press(option.Button); break; }
                yield return null;
                if (controller.CurrentSelectionMode == "Targets") { Press(Options()[0].Button); yield return null; }
                Require(controller.Session.PlayerActions.Count == 3 && controller.Session.PlayerActions[2].Command == CombatCommandType.Technique, "Technique could not be planned from the category hub.");
                for (int action = 0; action < 3; action++) { controller.UndoLastAction(); yield return null; }
            }
            while (controller.CurrentSelectionMode == "Commands")
            {
                if (!controller.IsActionMenuOpen) PressOption("Action", "Azione");
                PressOption("Defend", "Difendi"); yield return null;
            }
            Require(controller.CurrentSelectionMode == "Preview" && view.confirmButton.interactable, "Complete party has no manual confirmation.");
            int round = controller.Session.RoundNumber;
            yield return null;
            Require(controller.Session.RoundNumber == round && controller.Session.Phase == CombatPhase.RoundPreview, "Turn ran without confirmation.");
            foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatHub_" + CurrentLabel() + "_Preview_" + size.x + ".png", size.x, size.y);
            Press(view.confirmButton);
            double until = EditorApplication.timeSinceStartup + 20;
            while (controller.CurrentSelectionMode == "Resolving")
            {
                Require(EditorApplication.timeSinceStartup < until, "Round did not return control."); yield return null;
            }
            Require(controller.Session.RoundNumber > round &&
                (controller.CurrentSelectionMode == "Commands" || controller.CurrentSelectionMode == "Preview"), "Next-round commands are blocked.");
            Debug.Log("COMBAT HUB FLOW PASS " + CurrentLabel() + ": four categories, submenus/targets/Back, manual confirmation and next round, pointer/Submit events.");
        }

        private static CombatOptionButtonView[] Options() => view.optionsContent.GetComponentsInChildren<CombatOptionButtonView>(false);
        private static CombatOptionButtonView FindOption(string english, string italian) => Array.Find(Options(), o => o.Title == english || o.Title == italian);
        private static void PressOption(string english, string italian)
        {
            var option = FindOption(english, italian);
            Require(option != null, "Missing option: " + english);
            Press(option.Button);
        }
        private static void Press(Button button)
        {
            Require(button != null && button.isActiveAndEnabled && button.interactable, "Inactive combat control.");
            if (frame++ % 2 == 0)
                ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            else
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
                ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            }
        }

        private static void ValidateRow(
            IReadOnlyList<CombatantCardView> cards,
            RectTransform row,
            string rowName)
        {
            float expectedWidth = -1f;
            for (int i = 0; i < cards.Count; i++)
            {
                CombatantCardView card = cards[i];
                Require(
                    card != null && card.HasCoreReferences,
                    CurrentLabel() + " contains an incomplete " +
                    rowName + " card.");
                RectTransform rect = card.RectTransform;
                UiTextReadabilityAssertions.AssertInside(
                    rect,
                    row,
                    CurrentLabel() + " " + rowName + " card " + (i + 1));
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    card,
                    CurrentLabel() + " " + rowName + " card " + (i + 1));
                Require(
                    rect.rect.width >= 150f && rect.rect.height >= 80f,
                    CurrentLabel() + " " + rowName + " card " + (i + 1) +
                    " is too small for readable combat data.");
                if (expectedWidth < 0f)
                {
                    expectedWidth = rect.rect.width;
                }
                else
                {
                    Require(
                        Mathf.Abs(rect.rect.width - expectedWidth) <= 1f,
                        CurrentLabel() + " " + rowName +
                        " cards do not share a consistent width.");
                }
            }
        }

        private static void CloseCurrentEncounter()
        {
            closeCombatMethod.Invoke(controller, new object[] { false });
        }

        private static bool MoveNextFormation()
        {
            if (enemyCount < 4)
            {
                enemyCount++;
                return true;
            }
            if (partyCount < 4)
            {
                partyCount++;
                enemyCount = 1;
                return true;
            }
            return false;
        }

        private static string CurrentLabel()
        {
            return partyCount + "v" + enemyCount;
        }

        private static void Complete()
        {
            DestroyRuntimeEncounter();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            DestroyRuntimeEncounter();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void DestroyRuntimeEncounter()
        {
            if (runtimeEncounter == null)
            {
                return;
            }
            UnityEngine.Object.Destroy(runtimeEncounter);
            runtimeEncounter = null;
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
            StartEncounter,
            WaitForOpening,
            Diagnostics,
            WaitForClose
        }
    }
}
