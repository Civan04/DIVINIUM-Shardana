using System.Linq;
using System.Reflection;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class UICommandGlyphTests
    {
        private object inputFixture;
        private GameObject root;
        private EventSystem events, previousEvents;
        private InputActionAsset actions;
        private InputAction submit, cancel, click;
        private Keyboard keyboard;
        private Mouse mouse;
        private Gamepad pad;
        private Button button;
        private UICommandGlyph command;

        [SetUp]
        public void Setup()
        {
            // Predefined editor assemblies cannot directly reference the package's opt-in test assembly.
            inputFixture = System.Activator.CreateInstance(System.Type.GetType("UnityEngine.InputSystem.InputTestFixture, Unity.InputSystem.TestFramework", true));
            inputFixture.GetType().GetMethod("Setup").Invoke(inputFixture, null);
            typeof(UIInputHints).GetMethod("Reset", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); pad = InputSystem.AddDevice<Gamepad>();
            previousEvents = EventSystem.current;
            root = new GameObject("Glyph test", typeof(Canvas));
            var eventRoot = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventRoot.transform.SetParent(root.transform);
            events = eventRoot.GetComponent<EventSystem>();
            typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
            EventSystem.current = events;
            actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("UI"); actions.AddActionMap(map);
            submit = map.AddAction("Submit", InputActionType.Button); submit.AddBinding("<Keyboard>/enter"); submit.AddBinding("<Gamepad>/buttonSouth");
            cancel = map.AddAction("Cancel", InputActionType.Button); cancel.AddBinding("<Keyboard>/escape"); cancel.AddBinding("<Gamepad>/buttonEast");
            click = map.AddAction("Click", InputActionType.Button); click.AddBinding("<Mouse>/leftButton");
            var module = eventRoot.GetComponent<InputSystemUIInputModule>();
            module.submit = InputActionReference.Create(submit); module.cancel = InputActionReference.Create(cancel); module.leftClick = InputActionReference.Create(click);
            actions.Enable();
            var target = new GameObject("Confirm", typeof(RectTransform), typeof(Image), typeof(Button)); target.transform.SetParent(root.transform);
            button = target.GetComponent<Button>();
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); label.transform.SetParent(target.transform); label.text = "Conferma";
            var slot = new GameObject("Glyph", typeof(RectTransform), typeof(Text), typeof(InputGlyphDisplay)); slot.transform.SetParent(target.transform);
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); icon.transform.SetParent(slot.transform); icon.raycastTarget = false;
            var display = slot.GetComponent<InputGlyphDisplay>(); display.Configure(Resources.Load<InputGlyphCatalog>("UI/InputGlyphCatalog"), icon, slot.GetComponent<Text>());
            command = target.AddComponent<UICommandGlyph>(); command.Configure(button, display, label, "UI/Submit", false);
        }

        [TearDown]
        public void Teardown()
        {
            if (events != null) typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
            Object.DestroyImmediate(root); Object.DestroyImmediate(actions);
            if (previousEvents != null) EventSystem.current = previousEvents;
            InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(pad);
            inputFixture?.GetType().GetMethod("TearDown").Invoke(inputFixture, null);
        }

        [Test]
        public void FocusedConfirmationTracksOverridesAndDisablesWithItsControl()
        {
            command.Refresh(); Assert.That(command.Glyph.gameObject.activeSelf, Is.False);
            events.SetSelectedGameObject(button.gameObject); command.Refresh();
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("enter"));
            submit.ApplyBindingOverride(0, "<Keyboard>/q"); command.Refresh();
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("q"));
            button.interactable = false; command.Refresh(); Assert.That(command.Glyph.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void MouseHoverShowsClickNotAKeyboardShortcutForAnotherSelection()
        {
            command.OnPointerEnter(new PointerEventData(events));
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("ml"));
            command.OnPointerExit(new PointerEventData(events)); Assert.That(command.Glyph.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void DeviceSwitchWorksWithoutAPlayerReaderAndUnfocusedPadHintsRemainHidden()
        {
            events.SetSelectedGameObject(button.gameObject);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South)); InputSystem.Update(); command.Refresh();
            Assert.That(UIInputHints.UsesGamepad, Is.True);
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("xa"));
            events.SetSelectedGameObject(null); command.Refresh(); Assert.That(command.Glyph.gameObject.activeSelf, Is.False);
            InputSystem.QueueStateEvent(pad, new GamepadState()); InputSystem.Update();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter)); InputSystem.Update();
            events.SetSelectedGameObject(button.gameObject); command.Refresh();
            Assert.That(UIInputHints.UsesGamepad, Is.False);
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("enter"));
        }

        [Test]
        public void CancelHintAndInputUseTheSameOverrideAndConsumeOnlyOneBackPerFrame()
        {
            command.Configure(button, command.Glyph, null, "UI/Cancel", true);
            cancel.ApplyBindingOverride(0, "<Keyboard>/q"); command.Refresh();
            Assert.That(command.Glyph.IconImage.sprite.name, Is.EqualTo("q"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); InputSystem.Update();
            Assert.That(UIInputHints.CancelPressedThisFrame, Is.True);
            UIInputHints.ConsumeBackInput(); Assert.That(UIInputHints.CancelPressedThisFrame, Is.False);
        }

        [Test]
        public void UnboundInputNeverAdvertisesAnUnavailableShortcut()
        {
            events.SetSelectedGameObject(button.gameObject);
            submit.ApplyBindingOverride(0, string.Empty); command.Refresh();
            Assert.That(command.Glyph.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void EveryNativeCommandHasAnEditableNonRaycastingGlyph()
        {
            foreach (string path in MenuCommandGlyphBuilder.Prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var target in MenuCommandGlyphBuilder.Targets(prefab).Where(t => t.Control != null))
                {
                    var hint = target.Control.GetComponent<UICommandGlyph>();
                    Assert.That(hint, Is.Not.Null, path + "/" + target.Control.name);
                    Assert.That(hint.ActionPath, Is.EqualTo(target.Action));
                    Assert.That(hint.Glyph.Catalog, Is.Not.Null);
                    Assert.That(hint.Glyph.IconImage.raycastTarget, Is.False);
                    Assert.That(hint.Glyph.FallbackText.raycastTarget, Is.False);
                    Assert.That(hint.Glyph.GetComponent<LayoutElement>().ignoreLayout, Is.True);
                }
            }
        }
    }
}
