using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace DiviniumShardana.UI
{
    public static class UIInputHints
    {
        private static InputDevice lastDevice;
        private static bool listening;
        private static int handledBackFrame = -1;

        public static bool UsesGamepad => lastDevice != null ? lastDevice.added && lastDevice is Gamepad : PlayerInputReader.LastInputWasGamepadGlobally;
        public static bool BackHandledThisFrame => handledBackFrame == Time.frameCount;
        public static InputAction CancelAction => FindAction("UI/Cancel");
        public static bool CancelPressedThisFrame => !BackHandledThisFrame && CancelAction?.WasPressedThisFrame() == true;
        public static void ConsumeBackInput() => handledBackFrame = Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            InputSystem.onActionChange -= ObserveAction;
            listening = false; lastDevice = null; handledBackFrame = -1;
            Listen();
        }

        public static void Listen()
        {
            if (listening) return;
            InputSystem.onActionChange += ObserveAction;
            listening = true;
        }

        private static void ObserveAction(object source, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || !(source is InputAction action) || action.activeControl == null) return;
            var control = action.activeControl;
            if (control is ButtonControl button && !button.isPressed) return;
            if (!(control is ButtonControl) && control.EvaluateMagnitude() == 0f) return;
            if (control.device is Keyboard || control.device is Mouse || control.device is Gamepad) lastDevice = control.device;
        }

        public static InputAction FindAction(string path)
        {
            var module = EventSystem.current?.currentInputModule as InputSystemUIInputModule ?? EventSystem.current?.GetComponent<InputSystemUIInputModule>();
            if (module != null)
            {
                if (path == "UI/Submit" && module.submit?.action != null) return module.submit.action;
                if (path == "UI/Cancel" && module.cancel?.action != null) return module.cancel.action;
                if (path == "UI/Click" && module.leftClick?.action != null) return module.leftClick.action;
                if (path.StartsWith("UI/") && module.actionsAsset?.FindAction(path, false) is InputAction uiAction) return uiAction;
            }
            return InputSystem.actions?.FindAction(path, false);
        }

        public static string ResolvePath(InputAction action, bool gamepad, bool mouse = false)
        {
            if (action == null) return null;
            string fallback = null;
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
                foreach (var control in action.controls)
                {
                    bool device = gamepad ? control.device is Gamepad : mouse ? control.device is Mouse : control.device is Keyboard;
                    if (device && InputControlPath.Matches(binding.effectivePath, control)) return control.path;
                }
                string path = binding.effectivePath.ToLowerInvariant();
                bool matches = gamepad ? path.Contains("gamepad") || path.Contains("controller") || path.Contains("xinput") || path.Contains("dualshock") || path.Contains("dualsense")
                    : mouse ? path.Contains("mouse") : path.Contains("keyboard");
                if (matches && fallback == null) fallback = binding.effectivePath;
            }
            return fallback;
        }

        public static string Label(string path) => string.IsNullOrEmpty(path) ? string.Empty : InputControlPath.ToHumanReadableString(path,
            InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames);
    }
}
