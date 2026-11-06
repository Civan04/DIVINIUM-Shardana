using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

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
        private const string SettingsBackupKey = "divinium.combat_formation_layout_smoke.settings";
        private const string WorldStageKey = "divinium.combat_formation_layout_smoke.world";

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
        private static readonly Dictionary<Renderer, bool> originalWorldFlags = new Dictionary<Renderer, bool>();
        private static Vector3 originalCameraPosition;
        private static Quaternion originalCameraRotation;
        private static float originalCameraFov;
        private static bool originalFollowEnabled;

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
            SessionState.SetString(SettingsBackupKey, JsonUtility.ToJson(GameSettingsStore.Load()));
            bool world = SessionState.GetBool(WorldStageKey, false);
            EditorSceneManager.OpenScene(world ? ChapterOneArenaArtBuilder.ScenePath : CheatRoomScenePath);
            if (world)
            {
                Object.FindFirstObjectByType<DiviniumShardana.Story.ArenaOpeningDirector>().enabled = false;
                Object.FindFirstObjectByType<DiviniumShardana.Story.ArenaCinematicCamera>().enabled = false;
                // Keep the pre-transition camera stable; native stage tests cover restoring enabled follow.
                Object.FindFirstObjectByType<DiviniumShardana.Gameplay.ZoneCameraController>().enabled = false;
            }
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
            SessionState.SetBool(WorldStageKey, false);
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        public static void RunArenaFromCommandLine()
        {
            SessionState.SetBool(WorldStageKey, true);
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
                if (view != null) view.panels.slideDuration = 0;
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
                var settings = GameSettingsStore.Load();
                settings.reduceMotion = false;
                settings.rememberPreviousCombatCommands = true;
                settings.rememberLastCombatTarget = true;
                GameSettingsStore.Save(settings);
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
                            diagnostics.Push(VerifyCommandHub());
                            phase = TestPhase.Diagnostics;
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
                            if (SessionState.GetBool(WorldStageKey, false))
                            {
                                Require(!controller.WorldStage.IsActive && !view.UsesWorldStage, "World stage remained active after closing.");
                                foreach (var entry in originalWorldFlags) Require(entry.Key.forceRenderingOff == entry.Value, "Original world renderer flag was not restored.");
                            }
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
            if (SessionState.GetBool(WorldStageKey, false))
            {
                originalWorldFlags.Clear();
                foreach (var renderer in Object.FindFirstObjectByType<DiviniumShardana.Gameplay.PlayerMotor>().GetComponentsInChildren<Renderer>(true)
                    .Concat(Object.FindFirstObjectByType<DiviniumShardana.World.WorldEncounterActor>().GetComponentsInChildren<Renderer>(true)))
                    originalWorldFlags[renderer] = renderer.forceRenderingOff;
                originalCameraPosition = Camera.main.transform.position; originalCameraRotation = Camera.main.transform.rotation;
                originalCameraFov = Camera.main.fieldOfView;
                originalFollowEnabled = Camera.main.GetComponent<DiviniumShardana.Gameplay.ZoneCameraController>().enabled;
            }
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
            Require(!view.fieldConditionText.gameObject.activeSelf && !view.undoButton.gameObject.activeSelf,
                "Removed field/Undo controls are visible.");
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
            VerifyBars(partyCards.Concat(enemyCards));
            if (SessionState.GetBool(WorldStageKey, false))
            {
                Require(view.UsesWorldStage && controller.WorldStage.IsActive, "Arena used UI stickers instead of world fighters.");
                Require(controller.WorldStage.PartySlots.Count(s => s.gameObject.activeSelf) == partyCount &&
                    controller.WorldStage.EnemySlots.Count(s => s.gameObject.activeSelf) == enemyCount, "World stage formation differs from HUD.");
                Require(view.partyStageSlots.Concat(view.enemyStageSlots).All(s => !s.gameObject.activeSelf), "Duplicate UI fighters remained visible.");
                Require(originalWorldFlags.Keys.All(r => r.forceRenderingOff), "An exploration fighter remains visible behind its battle copy.");
                Require(!Camera.main.GetComponent<DiviniumShardana.Gameplay.ZoneCameraController>().enabled, "Exploration camera still controls battle framing.");
            }
            Debug.Log("Combat layout validated: " + CurrentLabel() + ".");
        }

        private static IEnumerator VerifyCommandHub()
        {
            if (partyCount == enemyCount && (partyCount == 1 || partyCount == 4)) yield return VerifyStatusBadges();
            if (partyCount == enemyCount && (partyCount == 1 || partyCount == 4))
                yield return CombatPanelDeckPlayModeChecks.Verify(controller, SessionState.GetBool(WorldStageKey, false));
            if ((partyCount == 1 || partyCount == 4) && partyCount == enemyCount)
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture((SessionState.GetBool(WorldStageKey, false) ? "CombatWorld_" : "CombatHud_") + CurrentLabel() + "_Home_" + size.x + ".png", size.x, size.y, VerifyWorldFraming);
            if (SessionState.GetBool(WorldStageKey, false) && partyCount == enemyCount && (partyCount == 1 || partyCount == 4))
                yield return VerifyWorldPixels();
            Require(Options().Length == 4, "Home must contain exactly four categories.");
            PressOption("Action", "Azione"); yield return null;
            Require(controller.IsActionMenuOpen && Options().Length == 4, "Action must contain four basic commands.");
            if ((partyCount == 1 || partyCount == 4) && partyCount == enemyCount)
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture((SessionState.GetBool(WorldStageKey, false) ? "CombatWorld_" : "CombatHud_") + CurrentLabel() + "_Actions_" + size.x + ".png", size.x, size.y, VerifyWorldFraming);
            PressOption("Attack", "Attacca"); yield return null;
            Require(controller.CurrentSelectionMode == "Targets" && Options().Length == enemyCount, "Attack target list is incomplete.");
            Require(view.selectionFeedback.ActorId == controller.Session.Party[0].RuntimeId &&
                view.selectionFeedback.ArrowTargetId == controller.Session.Enemies[0].RuntimeId && view.selectionFeedback.Arrow.IsVisible,
                "Attack selection did not connect the active actor to the highlighted enemy.");
            if (enemyCount > 1)
            {
                EventSystem.current.SetSelectedGameObject(Options()[enemyCount - 1].gameObject);
                yield return null;
                Require(view.selectionFeedback.ArrowTargetId == controller.Session.Enemies[enemyCount - 1].RuntimeId,
                    "Directional target selection did not move the target arrow.");
            }
            if (partyCount == enemyCount && (partyCount == 1 || partyCount == 4))
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatFeedback_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") +
                        CurrentLabel() + "_Attack_" + size.x + ".png", size.x, size.y, VerifyWorldFraming);
            Press(view.ContextBackButton); yield return null;
            Require(controller.IsActionMenuOpen, "Target Back did not restore Action.");
            Require(!view.selectionFeedback.Arrow.IsVisible, "Target Back retained an old action arrow.");
            Press(view.ContextBackButton); yield return null;
            Require(!controller.IsActionMenuOpen && Options().Length == 4, "Action Back did not restore the category hub.");
            if (partyCount == 4 && enemyCount == 4) yield return VerifyHealingFeedback();
            if (partyCount == 4)
            {
                yield return VerifyHeldSubmit();
                var staleButton = FindOption("Flee", "Fuga").Button;
                Press(staleButton);
                staleButton.onClick.Invoke();
                FindOption("Action", "Azione").Button.onClick.Invoke();
                Require(controller.Session.PlayerActions.Count == 1 && !controller.IsActionMenuOpen,
                    "Duplicate/same-frame Submit reached the next actor.");
                yield return null;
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
                PressOption("Action", "Azione"); Press(view.ContextBackButton); yield return null;
                PressOption("Bag", "Borsa"); yield return null;
                Press(Options()[0].Button); yield return null;
                if (controller.CurrentSelectionMode == "Targets") { Press(Options()[0].Button); yield return null; }
                Require(controller.Session.BagCommittedThisRound && !FindOption("Bag", "Borsa").Button.interactable, "Bag can be planned twice in one round.");
                controller.UndoLastAction(); yield return null;
                Require(!controller.Session.BagCommittedThisRound && inventory.GetQuantity("linen_bandage") == quantity, "Cancelled Bag consumed an item or kept its round commitment.");

                controller.Session.Party[2].GainEnergy(100);
                for (int member = 0; member < 2; member++) { PressOption("Action", "Azione"); yield return null; PressOption("Defend", "Difendi"); yield return null; }
                PressOption("Technique", "Tecnica"); yield return null;
                Require(controller.CurrentSelectionMode == "Techniques", "Technique category did not open its list.");
                foreach (var option in Options())
                    if (option.Button.interactable) { Press(option.Button); break; }
                yield return null;
                if (controller.CurrentSelectionMode == "Targets") { Press(Options()[0].Button); yield return null; }
                Require(controller.Session.PlayerActions.Count == 3 && controller.Session.PlayerActions[2].Command == CombatCommandType.Technique, "Technique could not be planned from the category hub.");
                for (int action = 0; action < 3; action++) { controller.UndoLastAction(); yield return null; }
            }
            int round = controller.Session.RoundNumber;
            while (controller.CurrentSelectionMode == "Commands")
            {
                if (!controller.IsActionMenuOpen) { PressOption("Action", "Azione"); yield return null; }
                PressOption("Defend", "Difendi"); yield return null;
            }
            Require(controller.CurrentSelectionMode == "Resolving" && !view.confirmButton.gameObject.activeInHierarchy &&
                !view.timelineRoot.activeInHierarchy, "Last choice did not start resolution directly, or legacy preview is visible.");
            double until = EditorApplication.timeSinceStartup + 20;
            while (controller.CurrentSelectionMode == "Resolving")
            {
                Require(EditorApplication.timeSinceStartup < until, "Round did not return control."); yield return null;
            }
            Require(controller.Session.RoundNumber > round && controller.CurrentSelectionMode == "Commands" &&
                controller.Session.PlayerActions.Count == 0, "Next-round commands are blocked or remembered actions auto-queued.");
            int nextRound = controller.Session.RoundNumber;
            for (int i = 0; i < 6; i++) yield return null;
            Require(controller.Session.RoundNumber == nextRound && controller.Session.PlayerActions.Count == 0,
                "Remembered actions started a turn without input.");
            PressOption("Action", "Azione"); yield return null;
            Require(EventSystem.current.currentSelectedGameObject == FindOption("Defend", "Difendi").Button.gameObject,
                "Previous basic command was not preselected.");
            Press(view.ContextBackButton); yield return null;
            if (partyCount == 4 && enemyCount == 4) yield return VerifyRememberedTechnique();
            Debug.Log("COMBAT DIRECT FLOW PASS " + CurrentLabel() + ": categories, submenus/targets/Back, immediate last choice and idle next-round selection, pointer/Submit events.");
        }

        private static IEnumerator VerifyStatusBadges()
        {
            var actors = controller.Session.Party.Concat(controller.Session.Enemies).ToArray();
            var firstIds = new[] { "bleeding", "haste", "clarity" };
            var definitions = firstIds.Select(id => controller.ContentCatalog.FindStatus(id))
                .Concat(controller.ContentCatalog.Statuses.Where(status => !firstIds.Contains(status.StatusId))).ToArray();
            int round = controller.Session.RoundNumber;
            var health = actors.Select(actor => actor.CurrentHealth).ToArray();
            var energy = actors.Select(actor => actor.Energy).ToArray();
            var analyzed = actors.Select(actor => actor.IsAnalyzed).ToArray();
            var refresh = typeof(CombatController).GetMethod("RefreshAllState", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                foreach (var actor in actors)
                    foreach (var status in definitions) Require(actor.AddStatus(status, 1, 3, round, "badge.fixture"), "Status fixture failed.");
                refresh.Invoke(controller, null); yield return null;
                var cards = view.partyContent.GetComponentsInChildren<CombatantCardView>().Concat(view.enemyContent.GetComponentsInChildren<CombatantCardView>()).ToArray();
                Require(cards.All(card => card.DisplayedStatusId == "bleeding" && card.AdditionalStatusCount == definitions.Length - 1 &&
                    card.StatusIcon.gameObject.activeInHierarchy && card.AdditionalStatusText.text == "+" + (definitions.Length - 1)), "First status or +N is incorrect.");
                EventSystem.current.SetSelectedGameObject(cards.Last().gameObject); yield return null;
                Require(view.panels.Page == CombatPanelPage.Commands, "Focus alone opened inspection.");
                ExecuteEvents.Execute(cards.Last().gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); yield return null;
                while (view.panels.IsTransitioning) yield return null;
                var details = view.panels.inspectionView;
                var inspected = controller.Session.FindCombatant(cards.Last().RuntimeId);
                string ExpectedDescription(StatusDefinition status)
                {
                    string text = status.Description.Resolve();
                    if (status.Effects.Any(effect => effect.EffectKind == StatusEffectKind.NegateNextMovementControl))
                    {
                        var state = inspected.Statuses.Single(value => value.Definition == status);
                        string key = state.HasEffect(StatusEffectKind.NegateNextMovementControl)
                            ? "status.details.movement_protection_ready" : "status.details.movement_protection_spent";
                        text += "\n" + LocalizationSettings.StringDatabase.GetLocalizedString("UI_Combat", key);
                    }
                    return text;
                }
                var missing = definitions.Where(status => !details.Rows.Any(row => row.gameObject.activeInHierarchy &&
                    row.detailText.text == ExpectedDescription(status) && row.icon.sprite == status.Icon)).Select(status => status.StatusId).ToArray();
                Require(view.panels.Page == CombatPanelPage.Inspection && !view.commandPanel.gameObject.activeSelf &&
                    missing.Length == 0, "Card inspection: page=" + view.panels.Page + ", commands=" +
                    view.commandPanel.gameObject.activeSelf + ", missing effect details=" + string.Join(",", missing));
                Require(!details.vitals.gameObject.activeSelf, "Inspection repeats the HUD's HP and Energy as plain text.");
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatDrawer_Details_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") +
                        CurrentLabel() + "_" + size.x + ".png", size.x, size.y, () => UiTextReadabilityAssertions.AssertVisibleTextFits(details, "Combatant inspection"));
                inspected.IsAnalyzed = true;
                typeof(CombatController).GetMethod("PopulateInspection", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, new object[] { inspected });
                yield return null;
                Require(Enumerable.Range(1, 6).All(value => details.analysis.text.Contains(CombatIdentityText.Element((CombatElement)value))),
                    "Analysis omitted one of the six elements.");
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatElementAnalysis_" + CurrentLabel() + "_" + size.x + ".png",
                        size.x, size.y, () => UiTextReadabilityAssertions.AssertVisibleTextFits(details, "Six-element inspection"));
                Canvas.ForceUpdateCanvases();
                var scroll = details.scroll;
                float beforeScroll = scroll.verticalNormalizedPosition;
                ExecuteEvents.Execute(scroll.gameObject, new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down * 4 }, ExecuteEvents.scrollHandler);
                yield return null;
                Require(scroll.verticalNormalizedPosition < beforeScroll, "Mouse wheel cannot scroll effect details.");
                EventSystem.current.SetSelectedGameObject(scroll.verticalScrollbar.gameObject);
                beforeScroll = scroll.verticalNormalizedPosition;
                ExecuteEvents.Execute(scroll.verticalScrollbar.gameObject, new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down, moveVector = Vector2.down }, ExecuteEvents.moveHandler);
                yield return null;
                Require(scroll.verticalNormalizedPosition < beforeScroll, "Directional input cannot scroll effect details.");
                Press(details.closeButton); yield return null;
                ExecuteEvents.Execute(cards[0].gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
                yield return null;
                Require(view.panels.Page == CombatPanelPage.Inspection, "Mouse click did not open inspection.");
                Press(details.closeButton); yield return null;
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatStatus_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") +
                        CurrentLabel() + "_" + size.x + ".png", size.x, size.y, () =>
                        {
                            VerifyWorldFraming();
                            var corners = new Vector3[4];
                            foreach (var card in cards)
                            {
                                card.StatusIcon.rectTransform.GetWorldCorners(corners);
                                foreach (var point in corners)
                                {
                                    var local = card.RectTransform.InverseTransformPoint(point);
                                    Require(card.RectTransform.rect.Contains(new Vector2(local.x, local.y)), "Status icon escaped the fighter card.");
                                }
                            }
                        });
                foreach (var actor in actors) actor.TryConsumeStatus("bleeding", out _);
                refresh.Invoke(controller, null); yield return null;
                Require(cards.All(card => card.DisplayedStatusId == "haste" && card.AdditionalStatusCount == definitions.Length - 2), "Removed first state did not reveal the next.");
            }
            finally
            {
                for (int index = 0; index < actors.Length; index++) actors[index].IsAnalyzed = analyzed[index];
                foreach (var actor in actors) foreach (var status in definitions) actor.TryConsumeStatus(status.StatusId, out _);
                refresh.Invoke(controller, null);
            }
            Require(actors.Select(actor => actor.CurrentHealth).SequenceEqual(health) && actors.Select(actor => actor.Energy).SequenceEqual(energy) &&
                controller.Session.RoundNumber == round && controller.Session.PlayerActions.Count == 0, "Badge inspection mutated HP/Energy/round/commands.");
        }

        private static IEnumerator VerifyHealingFeedback()
        {
            var actor = controller.Session.Party[0]; var ally = controller.Session.Party[1];
            int hp = ally.CurrentHealth, energy = actor.Energy;
            actor.GainEnergy(100); ally.ApplyDamage(10);
            try
            {
                PressOption("Action", "Azione"); yield return null;
                PressOption("Heal", "Cura"); yield return null;
                Require(view.selectionFeedback.ArrowTargetId == ally.RuntimeId &&
                    view.selectionFeedback.Recipients[ally.RuntimeId] == CombatFeedbackKind.Healing,
                    "Heal did not select the wounded ally in green.");
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatFeedback_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") +
                        "Heal_" + size.x + ".png", size.x, size.y, VerifyWorldFraming, VerifyHealingPixels);
                Press(view.ContextBackButton); yield return null; Press(view.ContextBackButton); yield return null;
                var technique = AssetDatabase.LoadAssetAtPath<TechniqueDefinition>("Assets/GameData/Combat/Techniques/jonah_sunken_kingdom.asset");
                Require(technique != null, "Area-feedback fixture technique missing.");
                view.selectionFeedback.Preview(controller.Session, actor, CombatCommandType.Technique, technique);
                Require(!view.selectionFeedback.Arrow.IsVisible && controller.Session.Enemies.All(e =>
                    view.selectionFeedback.Recipients.ContainsKey(e.RuntimeId)), "Area preview did not highlight the enemy formation.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatFeedback_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") +
                    "Area_1920.png", 1920, 1080, VerifyWorldFraming);
                view.selectionFeedback.Preview(controller.Session, actor);
            }
            finally { ally.SetHealthAfterBattle(hp); actor.SpendEnergy(actor.Energy - energy); }
        }

        private static CombatOptionButtonView[] Options() => view.root.GetComponentsInChildren<CombatOptionButtonView>(false);

        private static void VerifyHealingPixels(Texture2D texture)
        {
            var feedback = view.selectionFeedback;
            var canvas = view.GetComponent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            foreach (var slot in view.ActiveStageSlots.Where(s => s.RuntimeId == feedback.ActorId || s.RuntimeId == feedback.ArrowTargetId))
            {
                var points = new List<Vector2>();
                if (slot.IsWorldFighter)
                {
                    var bounds = slot.worldPresenter.Renderer.bounds;
                    for (int x = -1; x <= 1; x += 2)
                        for (int y = -1; y <= 1; y += 2)
                            points.Add(slot.WorldCamera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, 0))));
                }
                else
                {
                    var corners = new Vector3[4]; slot.spriteImage.rectTransform.GetWorldCorners(corners);
                    points.AddRange(corners.Select(p => RectTransformUtility.WorldToScreenPoint(uiCamera, p)));
                }
                float top = points.Max(p => p.y), bottom = points.Min(p => p.y);
                Require(CountGreenPixels(texture, points.Min(p => p.x), bottom, points.Max(p => p.x), top - (top - bottom) * .25f) >= 4,
                    "Healing outline has no GPU pixels on " + slot.name);
            }
            var arrow = feedback.Arrow;
            Vector2 start = RectTransformUtility.WorldToScreenPoint(uiCamera, arrow.rectTransform.TransformPoint(arrow.Start));
            Vector2 end = RectTransformUtility.WorldToScreenPoint(uiCamera, arrow.rectTransform.TransformPoint(arrow.End));
            Require(CountGreenPixels(texture, Mathf.Min(start.x, end.x) - 4, Mathf.Min(start.y, end.y) - 3,
                Mathf.Max(start.x, end.x) + 4, Mathf.Max(start.y, end.y) + 45 * canvas.scaleFactor) >= 4,
                "The directional healing arrow has no GPU pixels.");
        }

        private static int CountGreenPixels(Texture2D texture, float left, float bottom, float right, float top)
        {
            int count = 0;
            for (int y = Mathf.Clamp(Mathf.FloorToInt(bottom), 0, texture.height - 1); y <= Mathf.Clamp(Mathf.CeilToInt(top), 0, texture.height - 1); y++)
                for (int x = Mathf.Clamp(Mathf.FloorToInt(left), 0, texture.width - 1); x <= Mathf.Clamp(Mathf.CeilToInt(right), 0, texture.width - 1); x++)
                {
                    Color pixel = texture.GetPixel(x, y);
                    if (pixel.g > .55f && pixel.g > pixel.r * 1.25f && pixel.g > pixel.b * 1.1f) count++;
                }
            return count;
        }

        private static IEnumerator VerifyWorldPixels()
        {
            var renderers = controller.WorldStage.PartySlots.Concat(controller.WorldStage.EnemySlots)
                .Where(slot => slot.gameObject.activeSelf).Select(slot => slot.worldPresenter.Renderer).ToArray();
            var blocks = renderers.Select(renderer => { var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block); return block; }).ToArray();
            var colors = Enumerable.Range(0, renderers.Length).Select(index => Color.HSVToRGB(index / 8f, 1, 1)).ToArray();
            try
            {
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatWorld_" + CurrentLabel() + "_Visibility_640.png", 640, 480,
                    () =>
                    {
                        VerifyWorldFraming();
                        for (int i = 0; i < renderers.Length; i++)
                        {
                            var block = new MaterialPropertyBlock(); renderers[i].GetPropertyBlock(block);
                            block.SetColor("_CombatFlash", colors[i]); renderers[i].SetPropertyBlock(block);
                        }
                    }, texture =>
                    {
                        var pixels = texture.GetPixels32();
                        for (int i = 0; i < colors.Length; i++)
                        {
                            Color.RGBToHSV(QualitySettings.activeColorSpace == ColorSpace.Linear ? colors[i].gamma : colors[i], out float expectedHue, out _, out _);
                            Color.RGBToHSV(colors[i], out float directHue, out _, out _);
                            int count = pixels.Count(pixel =>
                            {
                                Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
                                return Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(hue * 360, expectedHue * 360)),
                                    Mathf.Abs(Mathf.DeltaAngle(hue * 360, directHue * 360))) < 9 && saturation > .7f && value > .55f;
                            });
                            Require(count >= 8, "World fighter has no visible GPU pixels: " + renderers[i].transform.parent.parent.name + ", count=" + count);
                        }
                    });
            }
            finally { for (int i = 0; i < renderers.Length; i++) renderers[i].SetPropertyBlock(blocks[i]); }
        }

        private static void VerifyWorldFraming()
        {
            VerifyCompactHud();
            if (!SessionState.GetBool(WorldStageKey, false)) return;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4]; view.worldFrame.GetWorldCorners(corners);
            var canvas = view.GetComponent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 low = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
            Vector2 high = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
            foreach (var slot in controller.WorldStage.PartySlots.Concat(controller.WorldStage.EnemySlots).Where(s => s.gameObject.activeSelf))
            {
                var bounds = slot.worldPresenter.Renderer.bounds;
                var direction = bounds.center - Camera.main.transform.position;
                foreach (var hit in Physics.RaycastAll(Camera.main.transform.position, direction.normalized, direction.magnitude - .1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var renderer = hit.collider.GetComponent<Renderer>();
                    Require(renderer == null || renderer.forceRenderingOff,
                        "Arena geometry occludes a battle fighter: " + hit.collider.name + " -> " + slot.name);
                }
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            var point = Camera.main.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                            Require(point.z > 0 && point.x >= low.x - 2 && point.x <= high.x + 2 &&
                                point.y >= low.y - 2 && point.y <= high.y + 2,
                                "World fighter outside the HUD-safe frame: " + slot.name + ", point=" + point + ", low=" + low + ", high=" + high);
                        }
            }
        }

        private static void VerifyCompactHud()
        {
            Canvas.ForceUpdateCanvases();
            var root = (RectTransform)view.root.transform;
            var hub = RectIn(view.commandPanel, root);
            Require(hub.xMin >= root.rect.xMin - 1 && hub.xMax <= root.rect.xMax + 1 &&
                Mathf.Abs(hub.yMin - root.rect.yMin) < 1 && hub.yMax <= root.rect.yMax + 1,
                "The command panel extends outside the visible Canvas.");
            var grid = view.optionsContent.GetComponent<GridLayoutGroup>();
            var options = Options();
            if (view.commandPanel.gameObject.activeInHierarchy && options.Length >= grid.constraintCount)
            {
                var viewport = view.optionsScrollRect.viewport;
                var first = RectIn((RectTransform)options[0].transform, viewport);
                var last = RectIn((RectTransform)options[grid.constraintCount - 1].transform, viewport);
                Require(Mathf.Abs(first.xMin - viewport.rect.xMin - grid.padding.left) < 1.5f &&
                    Mathf.Abs(last.xMax - viewport.rect.xMax + grid.padding.right) < 1.5f,
                    "Command row leaves empty horizontal space or clips: " + Camera.main.pixelWidth + "x" + Camera.main.pixelHeight);
            }
            var footer = view.ContextBackButton.transform.parent.gameObject;
            bool hasBack = view.ContextBackButton.gameObject.activeSelf;
            Require(footer.activeSelf == hasBack, "An empty footer still reserves space.");
            foreach (var slot in view.ActiveStageSlots.Where(s => s.gameObject.activeSelf))
                Require(slot.IsWorldFighter ? !slot.worldSelection.enabled : !slot.selectionMarker.gameObject.activeSelf,
                    "A legacy line remains beneath a selected fighter.");
            var panel = view.commandPanel.GetComponent<VerticalLayoutGroup>();
            if (!hasBack)
            {
                var selection = RectIn((RectTransform)view.selectionRoot.transform, view.commandPanel);
                Require(Mathf.Abs(selection.yMin - view.commandPanel.rect.yMin - panel.padding.bottom) < 1.5f,
                    "Hidden Back left an empty band below the command content.");
            }
            foreach (var card in view.partyContent.GetComponentsInChildren<CombatantCardView>()
                .Concat(view.enemyContent.GetComponentsInChildren<CombatantCardView>()))
            {
                var fields = new SerializedObject(card);
                var status = (Text)fields.FindProperty("statusText").objectReferenceValue;
                if (!status.gameObject.activeSelf)
                {
                    var bar = (Slider)fields.FindProperty("healthSlider").objectReferenceValue;
                    var barBounds = RectIn((RectTransform)bar.transform, card.RectTransform);
                    var padding = card.GetComponent<VerticalLayoutGroup>().padding;
                    Require(Mathf.Abs(barBounds.yMin - card.RectTransform.rect.yMin - padding.bottom) < 1.5f,
                        "A fighter card still has an empty band below its resource bars.");
                }
            }
        }

        private static Rect RectIn(RectTransform child, RectTransform parent)
        {
            var corners = new Vector3[4]; child.GetWorldCorners(corners);
            var low = parent.InverseTransformPoint(corners[0]); var high = parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private static void VerifyBars(IEnumerable<CombatantCardView> cards)
        {
            foreach (var card in cards)
            {
                var data = new SerializedObject(card);
                var side = (Image)data.FindProperty("sideAccent").objectReferenceValue;
                Require(side.rectTransform.rect.width >= 2.9f && side.rectTransform.rect.height < card.RectTransform.rect.height,
                    "Side accent is not evenly inset in its card.");
                foreach (string field in new[] { "healthSlider", "energySlider" })
                {
                    var slider = (Slider)data.FindProperty(field).objectReferenceValue;
                    var bounds = (RectTransform)slider.fillRect.parent;
                    float previous = slider.value;
                    foreach (float value in new[] { 0f, .5f, 1f })
                    {
                        slider.SetValueWithoutNotify(value); Canvas.ForceUpdateCanvases();
                        Require(Mathf.Abs(slider.fillRect.rect.width - bounds.rect.width * value) < .6f,
                            "Resource fill does not match 0/50/100 percent: " + field);
                        Require(((RectTransform)slider.transform).rect.height >= 5 && bounds.rect.height >= 3,
                            "Resource track/fill is too thin to be visible: " + field);
                    }
                    slider.SetValueWithoutNotify(previous);
                    Require(slider.transition == Selectable.Transition.None && slider.fillRect.GetComponent<Image>().color.a == 1,
                        "A disabled tint faded a read-only resource bar.");
                }
                var status = (Text)data.FindProperty("statusText").objectReferenceValue;
                Require(status.text != "Ready" && status.text != "Pronto", "Idle placeholder leaked into a combat card.");
            }
        }

        private static IEnumerator VerifyRememberedTechnique()
        {
            for (int i = 0; i < 2; i++)
            { PressOption("Action", "Azione"); yield return null; PressOption("Defend", "Difendi"); yield return null; }
            var arua = controller.Session.GetNextUnplannedPartyCombatant();
            arua.GainEnergy(100);
            PressOption("Technique", "Tecnica"); yield return null;
            Require(Options().Length == 4, "Techniques must keep four configured slots.");
            Require(view.actorText.text == Options()[0].Title && !view.instructionText.gameObject.activeSelf &&
                Options().Where(option => option.Button.interactable).All(option => option.GetComponentsInChildren<Text>().Length == 1),
                "Technique preview repeats the actor, a generic instruction or the cost below the button.");
            foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatCompact_Techniques_" + (SessionState.GetBool(WorldStageKey, false) ? "World_" : "UI_") + size.x + ".png",
                    size.x, size.y, () => UiTextReadabilityAssertions.AssertVisibleTextFits(view.panels.information, "Technique information"));
            string title = Options()[0].Title;
            Press(Options()[0].Button); yield return null;
            PressOption("Action", "Azione"); yield return null;
            PressOption("Defend", "Difendi"); yield return null;
            double deadline = EditorApplication.timeSinceStartup + 20;
            while (controller.CurrentSelectionMode == "Resolving")
            { Require(EditorApplication.timeSinceStartup < deadline, "Remembered-technique round timed out."); yield return null; }
            Require(controller.Session.PlayerActions.Count == 0, "A remembered Technique auto-queued.");
            for (int i = 0; i < 2; i++)
            { PressOption("Action", "Azione"); yield return null; PressOption("Defend", "Difendi"); yield return null; }
            Require(EventSystem.current.currentSelectedGameObject == FindOption("Technique", "Tecnica").Button.gameObject,
                "Previous Technique category was not preselected.");
            PressOption("Technique", "Tecnica"); yield return null;
            Require(EventSystem.current.currentSelectedGameObject == Array.Find(Options(), option => option.Title == title).Button.gameObject,
                "Previous Technique was not preselected.");
            Press(view.ContextBackButton); yield return null;
            Require(arua.SpendEnergy(arua.Energy) && arua.Energy == 0, "Could not prepare the unaffordable-technique case.");
            PressOption("Action", "Azione"); yield return null;
            Press(view.ContextBackButton); yield return null;
            Require(EventSystem.current.currentSelectedGameObject == FindOption("Action", "Azione").Button.gameObject &&
                controller.Session.PlayerActions.Count == 2, "Unaffordable remembered Technique did not fall back to a legal category.");
        }

        private static IEnumerator VerifyHeldSubmit()
        {
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>("CombatDirectFlowHoldTest");
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1, position = new Vector2(-1000, -1000) });
                InputSystem.Update();
                PressOption("Action", "Azione");
                Require(controller.IsActionMenuOpen, "Held-input test did not enter the Action menu.");
                for (int i = 0; i < 3; i++)
                {
                    yield return null;
                    FindOption("Defend", "Difendi").Button.onClick.Invoke();
                    Require(controller.Session.PlayerActions.Count == 0 && controller.IsActionMenuOpen,
                        "Held Submit crossed into a second choice: pressed=" + mouse.leftButton.isPressed +
                        ", current=" + (Mouse.current == mouse) + ", plan=" + controller.Session.PlayerActions.Count);
                }
                InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-1000, -1000) });
                InputSystem.Update(); yield return null;
                PressOption("Defend", "Difendi"); yield return null;
                Require(controller.Session.PlayerActions.Count == 1, "Released Submit did not restore command input.");
                controller.UndoLastAction(); yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            }
        }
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
                    rect.rect.width >= 150f && rect.rect.height + 1 >= LayoutUtility.GetPreferredHeight(rect),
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
            if (SessionState.GetBool(WorldStageKey, false))
                Require(Vector3.Distance(Camera.main.transform.position, originalCameraPosition) < .01f &&
                    Quaternion.Angle(Camera.main.transform.rotation, originalCameraRotation) < .01f &&
                    Mathf.Approximately(Camera.main.fieldOfView, originalCameraFov) &&
                    Camera.main.GetComponent<DiviniumShardana.Gameplay.ZoneCameraController>().enabled == originalFollowEnabled,
                    "World stage did not return the exploration camera.");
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
            string backup = SessionState.GetString(SettingsBackupKey, string.Empty);
            if (!string.IsNullOrEmpty(backup)) GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(backup));
            SessionState.EraseString(SettingsBackupKey);
            SessionState.EraseBool(WorldStageKey);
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
