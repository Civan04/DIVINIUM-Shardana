using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using KeyboardKey = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatReservePlayModeSmokeTest
    {
        private const string Key = "divinium.reserve_smoke.";
        private static readonly Stack<IEnumerator> Work = new Stack<IEnumerator>();
        private static readonly MethodInfo CloseCombat = typeof(CombatController).GetMethod(
            "CloseCombat", BindingFlags.Instance | BindingFlags.NonPublic);
        private static int lastFrame;
        private static double deadline;

        static CombatReservePlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged += StateChanged;
        }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project, never the personal project/profile.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("The reserve smoke test must start in Edit Mode.");
            SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var save = Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            Require(save != null, "CheatRoom has no GameSaveSession.");
            var serialized = new SerializedObject(save);
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                serialized.FindProperty(field).boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SessionState.SetBool(Key + "running", true);
            EditorApplication.EnterPlaymode();
        }

        private static void StateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Work.Clear(); Work.Push(Verify()); lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 180;
                EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick;
            SessionState.SetBool(Key + "running", false);
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + "settings", "")));
            string error = SessionState.GetString(Key + "error", "");
            Debug.Log(string.IsNullOrEmpty(error)
                ? "COMBAT RESERVES PASS: real virtual-device inspection/Switch/Arua/Jonah-Defend flow at 640x480, 1920x1080, 2560x1080; no incoming extra action; fixture restored. Not a victory or balance test."
                : "COMBAT RESERVES FAILED: " + error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Reserve UI smoke test timed out.");
                while (Work.Count > 0)
                {
                    IEnumerator current = Work.Peek();
                    if (!current.MoveNext()) { (Work.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current.Current is IEnumerator child) { Work.Push(child); continue; }
                    return;
                }
            }
            catch (Exception error)
            {
                SessionState.SetString(Key + "error", error.ToString());
                Debug.LogException(error);
            }
            finally
            {
                if (Work.Count == 0 || !string.IsNullOrEmpty(SessionState.GetString(Key + "error", "")))
                {
                    while (Work.Count > 0)
                    {
                        try { (Work.Pop() as IDisposable)?.Dispose(); }
                        catch (Exception error) { Debug.LogException(error); }
                    }
                    EditorApplication.update -= Tick;
                    EditorApplication.ExitPlaymode();
                }
            }
        }

        private static IEnumerator Verify()
        {
            yield return Wait(() => GameSaveSession.IsGameplayReady, "CheatRoom did not initialize.");
            var controller = Object.FindFirstObjectByType<CombatController>(FindObjectsInactive.Include);
            var roster = Object.FindFirstObjectByType<PartyRosterComponent>(FindObjectsInactive.Include);
            Require(controller != null && roster != null && CloseCombat != null, "Reserve fixture references are missing.");
            Require(EventSystem.current?.currentInputModule is InputSystemUIInputModule, "Native Input System UI module is required.");
            var originalRoster = new GameSaveData(); roster.CaptureSave(originalRoster);
            var originalLocale = LocalizationSettings.SelectedLocale;
            var originalDevices = InputSystem.devices.Where(value => value.enabled).ToArray();
            var originalRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            var originalBackground = InputSystem.settings.backgroundBehavior;
            bool originalRunInBackground = Application.runInBackground;
            Mouse mouse = null; Keyboard keyboard = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in originalDevices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
                var settings = GameSettingsStore.Load();
                settings.reduceMotion = false; settings.rememberPreviousCombatCommands = false;
                settings.combatHints = true;
                settings.autoOpenCombatLog = false; GameSettingsStore.Save(settings);
                foreach (string language in new[] { "it", "en" })
                foreach (Vector2Int size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(value => value.Identifier.Code == language);
                    roster.RestoreSave(new GameSaveData { party = new PartySaveData() });
                    Require(roster.Recruit("arua", 6, false), "Arua could not be recruited into reserve.");
                    Require(roster.SetActiveParty(new[] { "kaelo", "jonah" }), "Kaelo/Jonah formation could not be selected.");
                    Require(CombatController.TryStartEncounter("prototype_combat_trial"), "Existing prototype encounter did not start.");
                    yield return Wait(() => controller.Session != null && !controller.View.presentationPlayer.IsOpening &&
                        controller.CurrentSelectionMode == "Commands" && !controller.View.panels.IsTransitioning, "Combat did not reach commands.");
                    yield return InViewport(controller, mouse, keyboard, size);
                    CloseCombat.Invoke(controller, new object[] { false });
                    Require(!CombatController.IsCombatActive, "Fixture combat did not close.");
                }
            }
            finally
            {
                try
                {
                    if (CombatController.IsCombatActive) CloseCombat.Invoke(controller, new object[] { false });
                }
                finally
                {
                    roster.RestoreSave(originalRoster);
                    LocalizationSettings.SelectedLocale = originalLocale;
                    if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                    if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                    foreach (var device in originalDevices) if (device.added) InputSystem.EnableDevice(device);
                    InputSystem.settings.editorInputBehaviorInPlayMode = originalRouting;
                    InputSystem.settings.backgroundBehavior = originalBackground;
                    Application.runInBackground = originalRunInBackground;
                }
            }
        }

        private static IEnumerator InViewport(CombatController controller, Mouse mouse, Keyboard keyboard, Vector2Int size)
        {
            Camera camera = Camera.main;
            Require(camera != null, "CheatRoom has no main camera.");
            RenderTexture oldTarget = camera.targetTexture;
            float oldAspect = camera.aspect;
            Canvas[] overlays = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(value => value.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            Camera[] oldCameras = overlays.Select(value => value.worldCamera).ToArray();
            float[] oldDistances = overlays.Select(value => value.planeDistance).ToArray();
            var target = new RenderTexture(size.x, size.y, 24); target.Create();
            try
            {
                // Camera-sized native canvases exercise real layout/raycast coordinates in batch mode.
                camera.targetTexture = target; camera.aspect = size.x / (float)size.y;
                foreach (Canvas canvas in overlays)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + .1f;
                }
                yield return Delay(.35f);
                Canvas.ForceUpdateCanvases();
                Canvas combatCanvas = controller.View.GetComponent<Canvas>();
                Require(Mathf.Abs(combatCanvas.pixelRect.width - size.x) < 2 && Mathf.Abs(combatCanvas.pixelRect.height - size.y) < 2,
                    "Native combat canvas did not adopt the requested viewport: " + size);
                yield return Workflow(controller, mouse, keyboard, size);
            }
            finally
            {
                camera.targetTexture = oldTarget; camera.aspect = oldAspect;
                for (int i = 0; i < overlays.Length; i++)
                {
                    overlays[i].renderMode = RenderMode.ScreenSpaceOverlay;
                    overlays[i].worldCamera = oldCameras[i]; overlays[i].planeDistance = oldDistances[i];
                }
                target.Release(); Object.DestroyImmediate(target);
            }
        }

        private static IEnumerator Workflow(CombatController controller, Mouse mouse, Keyboard keyboard, Vector2Int size)
        {
            CombatSession session = controller.Session;
            CombatView view = controller.View;
            CombatantState kaelo = session.Party.Single(value => value.DefinitionId == "kaelo");
            CombatantState arua = session.Reserves.Single(value => value.DefinitionId == "arua");
            int kaeloEnergy = kaelo.Energy, aruaEnergy = arua.Energy;
            kaelo.UniversalHealUsed = true; kaelo.MarkTechniqueUsed("kaelo.eye_of_the_abyss");
            var card = view.partyContent.GetComponentsInChildren<CombatantCardView>().Single(value => value.RuntimeId == kaelo.RuntimeId);
            yield return Click(mouse, card.RectTransform);
            yield return Wait(() => view.panels.Page == CombatPanelPage.Inspection && !view.panels.IsTransitioning, "Card click did not open inspection.");
            Button change = view.panels.inspectionView.switchButton;
            Require(change != null && change.isActiveAndEnabled && change.interactable, "Native inspection Switch button is not wired or enabled.");
            AssertLayout(view, true, size);
            yield return Click(mouse, (RectTransform)change.transform);
            yield return Wait(() => controller.CurrentSelectionMode == "Reserves" && !view.panels.IsTransitioning, "Switch did not open reserve list.");
            AssertLayout(view, false, size);
            var reserve = FindOption(view, arua.DisplayName);
            var catalog = Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            Require(reserve.IdentityIcons != null && reserve.IdentityIcons.gameObject.activeInHierarchy &&
                reserve.IdentityIcons.NatureIcon.sprite == catalog.Nature(arua.Nature, arua.BodyKind, true) &&
                reserve.IdentityIcons.ElementIcon.sprite == catalog.Element(arua.Element), "Reserve identity icons are missing or incorrect.");
            Require(reserve.GetComponentsInChildren<Text>().Where(value => value.isActiveAndEnabled).Select(value => value.text)
                .SequenceEqual(new[] { arua.DisplayName }), "Reserve row repeats a level or metadata instead of only the name.");
            Require(view.helpText.text.Contains(arua.Level.ToString()) &&
                view.helpText.text.Contains(arua.CurrentHealth + "/" + arua.MaximumHealth), "Reserve level/HP details were removed.");
            var hints = GameSettingsStore.Load(); var noHints = hints.Clone(); noHints.combatHints = false;
            try
            {
                GameSettingsStore.Save(noHints);
                EventSystem.current.SetSelectedGameObject(null); EventSystem.current.SetSelectedGameObject(reserve.Button.gameObject);
                Require(view.helpText.gameObject.activeInHierarchy && view.helpText.text.Contains(arua.CurrentHealth + "/" + arua.MaximumHealth) &&
                    !view.helpText.text.Contains("\n"), "Disabling combat hints hides essential reserve vitals or leaves the explanatory hint.");
            }
            finally
            {
                GameSettingsStore.Save(hints);
                EventSystem.current.SetSelectedGameObject(null); EventSystem.current.SetSelectedGameObject(reserve.Button.gameObject);
            }
            var header = reserve.IdentityIcons.transform;
            UiTextReadabilityAssertions.AssertInside((RectTransform)header, reserve.GetComponent<RectTransform>(), "Reserve identity header");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(header, "Reserve identity header");
            foreach (var icon in new[] { reserve.IdentityIcons.NatureIcon, reserve.IdentityIcons.ElementIcon })
                UiTextReadabilityAssertions.AssertInside(icon.rectTransform, (RectTransform)header, "Reserve identity icon");
            var labels = view.optionsContent.GetComponentsInChildren<Text>().Where(value => value.isActiveAndEnabled)
                .ToDictionary(value => value, value => (font: value.fontSize, min: value.resizeTextMinSize, max: value.resizeTextMaxSize));
            try
            {
                foreach (var pair in labels)
                {
                    pair.Key.fontSize = Mathf.RoundToInt(pair.Value.font * 1.15f);
                    pair.Key.resizeTextMinSize = Mathf.RoundToInt(pair.Value.min * 1.15f);
                    pair.Key.resizeTextMaxSize = Mathf.RoundToInt(pair.Value.max * 1.15f);
                }
                yield return Delay(.1f);
                AssertLayout(view, false, size);
                UiTextReadabilityAssertions.AssertVisibleTextFits(header, "Reserve enlarged name");
            }
            finally
            {
                foreach (var pair in labels)
                {
                    pair.Key.fontSize = pair.Value.font; pair.Key.resizeTextMinSize = pair.Value.min;
                    pair.Key.resizeTextMaxSize = pair.Value.max;
                }
            }
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatReserve_Identity_" + LocalizationSettings.SelectedLocale.Identifier.Code + "_" + size.x + ".png", size.x, size.y);
            yield return Click(mouse, (RectTransform)FindOption(view, arua.DisplayName).Button.transform);
            yield return Wait(() => controller.CurrentSelectionMode == "Commands" && !view.panels.IsTransitioning && session.PlayerActions.Count == 1,
                "Arua choice did not queue the outgoing slot's command.");
            Require(session.PlayerActions[0].Command == CombatCommandType.Switch && session.PlayerActions[0].ActorRuntimeId == kaelo.RuntimeId &&
                session.GetNextUnplannedPartyCombatant()?.DefinitionId == "jonah" && session.Party.Contains(kaelo),
                "Switch changed formation during planning or granted an incoming action.");
            yield return Click(mouse, (RectTransform)FindOption(view, "Action", "Azione").Button.transform);
            yield return Wait(() => view.panels.Page == CombatPanelPage.Actions && !view.panels.IsTransitioning, "Jonah root Action did not open.");
            Button defend = FindOption(view, "Defend", "Difendi").Button;
            EventSystem.current.SetSelectedGameObject(defend.gameObject);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one });
            yield return KeyPress(keyboard, KeyboardKey.Enter);
            yield return Wait(() => session.RoundNumber == 2 && session.Phase == CombatPhase.PlayerSelection &&
                controller.CurrentSelectionMode == "Commands" && !view.panels.IsTransitioning, "Round did not resolve to next commands.");
            Require(session.Party.Any(value => ReferenceEquals(value, arua)) && session.Reserves.Any(value => ReferenceEquals(value, kaelo)),
                "Resolved formation did not retain the same combatant instances.");
            Require(arua.Energy == aruaEnergy && !arua.IsGuarding && !arua.IsDodging && session.PlayerActions.Count == 0,
                "Incoming Arua gained an extra ordinary action or Energy.");
            Require(kaelo.Energy == kaeloEnergy && kaelo.UniversalHealUsed && kaelo.HasUsedTechnique("kaelo.eye_of_the_abyss"),
                "Benching reset Energy or per-battle limits.");
            AssertLayout(view, false, size);
            Debug.Log("COMBAT RESERVE VIEWPORT PASS " + size + ": mouse card/Switch/reserve, keyboard Defend, unchanged incoming Energy and retained limits.");
        }

        private static CombatOptionButtonView FindOption(CombatView view, params string[] titles) =>
            view.optionsContent.GetComponentsInChildren<CombatOptionButtonView>().First(value =>
                value.Button.isActiveAndEnabled && value.Button.interactable && titles.Contains(value.Title));

        private static void AssertLayout(CombatView view, bool inspection, Vector2Int size)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform panel = inspection ? view.panels.inspection : view.commandPanel;
            string context = "Reserve UI " + size;
            UiTextReadabilityAssertions.AssertVisibleTextFits(panel, context);
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(panel, context);
            UiTextReadabilityAssertions.AssertInside(panel, view.root.GetComponent<RectTransform>(), context);
            if (inspection)
            {
                Require(!view.commandPanel.gameObject.activeInHierarchy && !view.panels.targets.gameObject.activeInHierarchy,
                    "Inspection overlaps another open command/target panel.");
                UiTextReadabilityAssertions.AssertInside((RectTransform)view.panels.inspectionView.switchButton.transform, panel, context + " Switch");
            }
            else Require(!view.panels.inspection.gameObject.activeInHierarchy && !view.panels.targets.gameObject.activeInHierarchy,
                "Reserve/command list overlaps inspection or target selection.");
        }

        private static IEnumerator Click(Mouse mouse, RectTransform rect)
        {
            Canvas.ForceUpdateCanvases();
            Canvas canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.08f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return Delay(.08f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.12f);
        }

        private static IEnumerator KeyPress(Keyboard keyboard, KeyboardKey key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return Delay(.08f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Delay(.12f);
        }

        private static IEnumerator Wait(Func<bool> condition, string message)
        {
            double end = EditorApplication.timeSinceStartup + 12;
            while (!condition()) { Require(EditorApplication.timeSinceStartup < end, message); yield return null; }
        }

        private static IEnumerator Delay(float seconds)
        {
            double end = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < end) yield return null;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
