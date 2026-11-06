using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using KeyboardKey = UnityEngine.InputSystem.Key;

namespace DiviniumShardana.Editor
{
    internal static class CombatInspectionInputPlayModeChecks
    {
        public static IEnumerator Verify(CombatController controller)
        {
            var view = controller.View; var deck = view.panels;
            var originalDevices = InputSystem.devices.Where(device => device.enabled).ToArray();
            var originalRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            var originalBackground = InputSystem.settings.backgroundBehavior;
            bool originalRunInBackground = Application.runInBackground;
            Mouse mouse = null; Keyboard keyboard = null; Gamepad pad = null;
            int round = controller.Session.RoundNumber, actions = controller.Session.PlayerActions.Count;
            string[] values = controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).ToArray();
            var firstCommand = view.optionsContent.GetComponentsInChildren<CombatOptionButtonView>()
                .First(option => option.Title == "Action" || option.Title == "Azione").gameObject;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in originalDevices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
                yield return Delay(.15f);
                Require(EventSystem.current.currentInputModule is InputSystemUIInputModule, "The real Input System UI module is required.");
                var cards = view.root.GetComponentsInChildren<CombatantCardView>();
                var party = cards.Where(card => card.Side == CombatSide.Party).ToArray();
                var enemies = cards.Where(card => card.Side == CombatSide.Enemy).ToArray();
                var card = party[0];
                Vector2 point = Position(card.RectTransform);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                bool hitCard = hits.Any(hit => ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) == card.gameObject);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.08f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return Delay(.08f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return Wait(() => deck.Page == CombatPanelPage.Inspection && !deck.IsTransitioning,
                    "UI-module mouse click could not open inspection; card in raycast hits=" + hitCard);
                Require(EventSystem.current.currentSelectedGameObject == deck.inspectionView.closeButton.gameObject, "Inspection did not focus its Back button.");
                yield return Click(mouse, deck.inspectionView.closeButton.transform as RectTransform);
                yield return Wait(() => deck.Page == CombatPanelPage.Commands && !deck.IsTransitioning, "Mouse Back did not restore commands.");

                // Only the initial command focus is established directly; all following moves/submits use devices.
                EventSystem.current.SetSelectedGameObject(firstCommand);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one }); yield return Delay(.08f);
                yield return Key(keyboard, KeyboardKey.UpArrow);
                Require(party.Any(candidate => candidate.gameObject == EventSystem.current.currentSelectedGameObject), "Up cannot reach Party cards from commands.");
                yield return Key(keyboard, KeyboardKey.Enter);
                yield return Wait(() => deck.Page == CombatPanelPage.Inspection && !deck.IsTransitioning, "Enter did not open a focused card.");
                yield return Key(keyboard, KeyboardKey.Escape);
                yield return Wait(() => deck.Page == CombatPanelPage.Commands && !deck.IsTransitioning, "Escape did not close inspection.");
                Require(party.Any(candidate => candidate.gameObject == EventSystem.current.currentSelectedGameObject), "Back lost the previously focused card.");
                yield return Pad(pad, GamepadButton.DpadRight);
                Require(enemies.Any(candidate => candidate.gameObject == EventSystem.current.currentSelectedGameObject), "D-pad cannot move from Party to enemy cards.");
                yield return Pad(pad, GamepadButton.South);
                yield return Wait(() => deck.Page == CombatPanelPage.Inspection && !deck.IsTransitioning, "Gamepad confirm did not open the enemy card.");
                yield return Pad(pad, GamepadButton.East);
                yield return Wait(() => deck.Page == CombatPanelPage.Commands && !deck.IsTransitioning, "Gamepad Cancel did not close inspection.");

                EventSystem.current.SetSelectedGameObject(firstCommand);
                yield return Key(keyboard, KeyboardKey.Enter);
                yield return Wait(() => deck.Page == CombatPanelPage.Actions && !deck.IsTransitioning, "Action menu failed after inspection.");
                yield return Key(keyboard, KeyboardKey.Enter);
                yield return Wait(() => deck.Page == CombatPanelPage.Targets && !deck.IsTransitioning, "Target selection failed after inspection.");
                var target = enemies[0]; point = Position(target.RectTransform); hits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                var topHandler = hits.Select(hit => ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject)).FirstOrDefault(handler => handler != null);
                Require(topHandler != null && topHandler.GetComponent<CombatOptionButtonView>() != null,
                    "Inspection hit area stole the target overlay's mouse input.");
                yield return Key(keyboard, KeyboardKey.Escape);
                yield return Wait(() => deck.Page == CombatPanelPage.Actions && !deck.IsTransitioning, "Target Cancel did not restore actions.");
                yield return Key(keyboard, KeyboardKey.Escape);
                yield return Wait(() => deck.Page == CombatPanelPage.Commands && !deck.IsTransitioning, "Action Cancel did not restore commands.");
                Require(controller.Session.RoundNumber == round && controller.Session.PlayerActions.Count == actions &&
                    controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).SequenceEqual(values),
                    "Inspecting characters changed combat state.");
                Debug.Log("COMBAT INSPECTION INPUT PASS: real raycast, virtual mouse press/release, keyboard navigation/Enter/Escape, gamepad D-pad/confirm/Cancel; targets preserved.");
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                if (pad != null) InputSystem.RemoveDevice(pad);
                foreach (var device in originalDevices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = originalRouting;
                InputSystem.settings.backgroundBehavior = originalBackground;
                Application.runInBackground = originalRunInBackground;
            }
        }

        private static Vector2 Position(RectTransform rect)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                rect.TransformPoint(rect.rect.center));
        }
        private static IEnumerator Click(Mouse mouse, RectTransform rect)
        {
            var point = Position(rect);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.08f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return Delay(.08f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.1f);
        }
        private static IEnumerator Key(Keyboard keyboard, KeyboardKey key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return Delay(.08f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Delay(.1f);
        }
        private static IEnumerator Pad(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button)); yield return Delay(.08f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Delay(.1f);
        }
        private static IEnumerator Delay(float seconds)
        {
            double end = UnityEditor.EditorApplication.timeSinceStartup + seconds;
            while (UnityEditor.EditorApplication.timeSinceStartup < end) yield return null;
        }
        private static IEnumerator Wait(Func<bool> condition, string message)
        {
            double end = UnityEditor.EditorApplication.timeSinceStartup + 4;
            while (!condition()) { Require(UnityEditor.EditorApplication.timeSinceStartup < end, message); yield return null; }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
