using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using KeyboardKey = UnityEngine.InputSystem.Key;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MenuCommandGlyphPlayModeSmokeTest
    {
        const string Key = "divinium.command_glyph_smoke.";
        static readonly Stack<IEnumerator> work = new Stack<IEnumerator>();
        static Keyboard keyboard; static Gamepad pad; static InputAction probe;
        static InputActionAsset overridesAsset; static string overrides;
        static InputDevice[] disabledDevices;
        static InputSettings.EditorInputBehaviorInPlayMode previousInputRouting;
        static InputSettings.BackgroundBehavior previousBackground;
        static bool previousRunInBackground;
        static double deadline; static int lastFrame;
        static MenuCommandGlyphPlayModeSmokeTest() { EditorApplication.playModeStateChanged += State; }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" || Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key + "run", true); SessionState.SetInt(Key + "phase", 0); SessionState.EraseString(Key + "error");
            SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            OpenScene();
        }

        static void OpenScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + (SessionState.GetInt(Key + "phase", 0) == 0 ? "MainMenu" : "CheatRoom") + ".unity");
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            if (session != null)
            {
                var data = new SerializedObject(session);
                foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" }) data.FindProperty(field).boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorApplication.EnterPlaymode();
        }

        static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "run", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 90; lastFrame = -1;
                work.Clear(); work.Push(Check()); EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick;
            if (SessionState.GetInt(Key + "phase", 0) == 0 && string.IsNullOrEmpty(SessionState.GetString(Key + "error", "")))
            {
                SessionState.SetInt(Key + "phase", 1); EditorApplication.delayCall += OpenScene; return;
            }
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + "settings", "")));
            string error = SessionState.GetString(Key + "error", ""); SessionState.SetBool(Key + "run", false);
            Debug.Log(string.IsNullOrEmpty(error) ? "Menu command glyphs Play Mode passed: keyboard/mouse/virtual gamepad, overridden Cancel, unsaved dialogs, diary/shop single Back and Game Over." : "Menu command glyphs failed: " + error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Command glyph smoke timed out.");
                while (work.Count > 0)
                {
                    var item = work.Peek();
                    if (!item.MoveNext()) { work.Pop(); continue; }
                    if (item.Current is IEnumerator child) { work.Push(child); continue; }
                    return;
                }
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error); }
            Cleanup(); EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        static IEnumerator Check()
        {
            var settings = GameSettingsStore.Load(); settings.reduceMotion = true; GameSettingsStore.Save(settings);
            yield return Wait(.6f);
            previousInputRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousBackground = InputSystem.settings.backgroundBehavior; previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            disabledDevices = InputSystem.devices.Where(device => device.enabled).ToArray();
            foreach (var device in disabledDevices) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
            probe = new InputAction("Glyph device probe", InputActionType.PassThrough);
            probe.AddBinding("<Keyboard>/f12"); probe.AddBinding("<Gamepad>/leftStickPress"); probe.Enable();
            bool main = SessionState.GetInt(Key + "phase", 0) == 0;
            var pause = Object.FindFirstObjectByType<PauseMenuController>();
            if (main)
            {
                var controller = Object.FindFirstObjectByType<MainMenuController>();
                Call(controller, "ShowMainMenu"); Call(controller, "ShowSettingsMenu");
            }
            else { Require(GameSaveSession.IsGameplayReady, "Gameplay services are not ready."); pause.OpenPauseMenu(); pause.ShowSettingsMenu(); }
            yield return Wait(.2f);
            var view = Object.FindFirstObjectByType<SettingsMenuView>(FindObjectsInactive.Include);
            var refs = new SerializedObject(view).FindProperty("references");
            var audio = Field<Button>(refs, "audioCategoryButton"); var hubBack = Field<Button>(refs, "hubBackButton");
            EventSystem.current.SetSelectedGameObject(audio.gameObject);
            yield return Press(new KeyboardState(KeyboardKey.F12)); Refresh(view.gameObject);
            CheckGlyph(audio, "enter"); CheckGlyph(hubBack, "esc");
            yield return Capture((main ? "Main" : "Pause") + "_Hub_Keyboard", view.gameObject);
            if (main)
            {
                yield return Capture("Main_Hub_Low", view.gameObject, 640, 480);
                yield return Capture("Main_Hub_Ultrawide", view.gameObject, 2560, 1080);
            }
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftStick)); yield return Wait(.1f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Wait(.1f); Refresh(view.gameObject);
            CheckGlyph(audio, "xa"); CheckGlyph(hubBack, "xb");
            yield return Capture((main ? "Main" : "Pause") + "_Hub_Gamepad", view.gameObject);
            yield return Press(new KeyboardState(KeyboardKey.F12));
            Field<Button>(refs, "languageCategoryButton").onClick.Invoke(); yield return Wait(.2f);
            yield return Capture((main ? "Main" : "Pause") + "_Language", view.gameObject);
            if (main)
            {
                yield return Capture("Main_Language_Low", view.gameObject, 640, 480);
                yield return Capture("Main_Language_Ultrawide", view.gameObject, 2560, 1080);
            }
            Field<Button>(refs.FindPropertyRelative("languagePage"), "backButton").onClick.Invoke(); yield return Wait(.2f);
            audio.onClick.Invoke(); yield return Wait(.2f);
            var page = refs.FindPropertyRelative("audioPage"); var slider = Field<Slider>(refs, "masterVolumeSlider");
            slider.value = slider.value < .5f ? .8f : .2f;
            var apply = Field<Button>(page, "applyButton"); var back = Field<Button>(page, "backButton");
            EventSystem.current.SetSelectedGameObject(apply.gameObject); Refresh(view.gameObject); CheckGlyph(apply, "enter");
            var cancel = UIInputHints.CancelAction; overridesAsset = cancel.actionMap.asset; overrides = overridesAsset.SaveBindingOverridesAsJson();
            var escape = cancel.controls.First(control => control.device is Keyboard);
            int index = Enumerable.Range(0, cancel.bindings.Count).First(i => InputControlPath.Matches(cancel.bindings[i].effectivePath, escape));
            cancel.ApplyBindingOverride(index, "<Keyboard>/q"); Refresh(view.gameObject); CheckGlyph(back, "q");
            yield return Capture((main ? "Main" : "Pause") + "_Audio_Override", view.gameObject);
            yield return Press(new KeyboardState(KeyboardKey.Q));
            Require(Field<CanvasGroup>(refs, "unsavedDialog").gameObject.activeInHierarchy && !Field<CanvasGroup>(page, "group").gameObject.activeSelf,
                "Overridden Cancel did not open the unsaved-changes dialog exclusively.");
            yield return Capture((main ? "Main" : "Pause") + "_Unsaved", view.gameObject);
            EventSystem.current.SetSelectedGameObject(Field<Button>(refs, "unsavedDiscardButton").gameObject);
            yield return Press(new KeyboardState(KeyboardKey.Enter));
            Require(Field<CanvasGroup>(refs, "hub").gameObject.activeInHierarchy && !Field<CanvasGroup>(refs, "unsavedDialog").gameObject.activeSelf,
                "Actual UI Submit did not confirm the selected discard action.");
            if (main) yield break;
            pause.ResumeGame();
            var menu = Object.FindFirstObjectByType<GameMenuController>(); menu.OpenGameMenu(); yield return Wait(.2f);
            Refresh(menu.View.gameObject); CheckGlyph(menu.View.closeButton, "q");
            yield return Capture("Diary", menu.View.gameObject);
            yield return Press(new KeyboardState(KeyboardKey.Q));
            Require(!menu.IsOpen && !pause.IsPaused, "One Cancel closed the diary and accidentally opened Pause.");
            var shop = Object.FindFirstObjectByType<ShopController>();
            var definition = AssetDatabase.LoadAssetAtPath<ShopDefinition>("Assets/GameData/Economy/Shops/salinas_shop.asset");
            Require(shop.OpenShop(definition), "Could not open the shop."); yield return Wait(.2f);
            Refresh(shop.View.gameObject); CheckGlyph(shop.View.closeButton, "q");
            yield return Press(new KeyboardState(KeyboardKey.Q));
            yield return Wait(.35f);
            Require(!ShopController.IsOpen && !pause.IsPaused, "Shop Cancel propagated into Pause.");
            var over = Object.FindFirstObjectByType<GameOverController>(); over.PrepareForDefeat(); over.ShowPrepared(); yield return Wait(.2f);
            var selected = EventSystem.current.currentSelectedGameObject.GetComponent<UICommandGlyph>();
            Require(selected != null, "Game Over recovery action has no command hint."); selected.Refresh();
            yield return Capture("GameOver", over.View.gameObject);
        }

        static void CheckGlyph(Button button, string name)
        {
            var hint = button.GetComponent<UICommandGlyph>(); hint.Refresh();
            Require(hint.Glyph.IsShowingGlyph && hint.Glyph.IconImage.sprite.name == name, button.name + " expected " + name + ", got " + hint.Glyph.IconImage.sprite?.name + ", mode=" + UIInputHints.UsesGamepad + ", device=" + typeof(UIInputHints).GetField("lastDevice", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) + ", actual pad=" + pad.leftStickButton.isPressed + ", update=" + InputSystem.settings.updateMode);
        }
        static IEnumerator Press(KeyboardState state)
        {
            InputSystem.QueueStateEvent(keyboard, state); yield return Wait(.1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(.1f);
        }
        static IEnumerator Capture(string name, GameObject root, int width = 1920, int height = 1080)
        {
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CommandGlyph_" + name + ".png", width, height, beforeRead: () =>
            {
                Refresh(root);
                foreach (var hint in root.GetComponentsInChildren<UICommandGlyph>().Where(value => value.Glyph.gameObject.activeInHierarchy && value.Glyph.IsShowingGlyph))
                {
                    var control = (RectTransform)hint.transform;
                    var corners = new Vector3[4]; hint.Glyph.IconImage.rectTransform.GetWorldCorners(corners);
                    Rect bounds = control.rect; bounds.xMin -= 1; bounds.xMax += 1; bounds.yMin -= 1; bounds.yMax += 1;
                    Require(corners.All(corner => bounds.Contains(control.InverseTransformPoint(corner))), "Glyph outside its command: " + hint.name);
                }
            });
        }
        static void Refresh(GameObject root) { foreach (var hint in root.GetComponentsInChildren<UICommandGlyph>()) hint.Refresh(); }
        static T Field<T>(SerializedProperty refs, string name) where T : Object => (T)refs.FindPropertyRelative(name).objectReferenceValue;
        static void Call(object target, string method) => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        static IEnumerator Wait(float delay) { double end = EditorApplication.timeSinceStartup + delay; while (EditorApplication.timeSinceStartup < end) yield return null; }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void Cleanup()
        {
            if (overridesAsset != null) overridesAsset.LoadBindingOverridesFromJson(overrides);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputRouting;
            InputSystem.settings.backgroundBehavior = previousBackground; Application.runInBackground = previousRunInBackground;
            probe?.Dispose(); if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            if (disabledDevices != null) foreach (var device in disabledDevices.Where(device => device.added)) InputSystem.EnableDevice(device);
        }
    }
}
