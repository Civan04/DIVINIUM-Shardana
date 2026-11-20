using DiviniumShardana.Investigation;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.SaveSystem;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.Gameplay
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private static bool lastInputWasGamepadGlobally;

        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction sprintAction;
        private InputAction interactAction;
        private InputAction openGameMenuAction;
        private InputAction pauseAction;
        private InputAction worldAbilityAction;
        public InputAction WorldAbilityAction => worldAbilityAction;
        private bool lastInputWasGamepad;
        private bool sprintActive;
        private bool previousSprintModeWasToggle;

        public Vector2 Move => ReadMove();
        public bool SprintHeld => CanReadGameplayInput && sprintActive;
        public bool InteractPressedThisFrame => CanReadGameplayInput && interactAction != null && interactAction.WasPressedThisFrame();
        public bool OpenGameMenuPressedThisFrame => CanReadGameplayInput && OpenGameMenuTogglePressedThisFrame;
        public bool OpenGameMenuTogglePressedThisFrame =>
            !DiviniumShardana.World.WorldAbilityWheel.IsOpen &&
            GameSaveSession.IsGameplayReady &&
            !CheatConsole.IsOpen &&
            !InvestigationController.IsOpen &&
            !LoadingScreen.IsLoading &&
            openGameMenuAction != null &&
            openGameMenuAction.WasPressedThisFrame();
        public bool PausePressedThisFrame =>
            !CheatConsole.IsOpen &&
            !LoadingScreen.IsLoading &&
            pauseAction != null &&
            pauseAction.WasPressedThisFrame();
        public bool LastInputWasGamepad => lastInputWasGamepad;
        public static bool LastInputWasGamepadGlobally =>
            lastInputWasGamepadGlobally;

        public static bool CanReadGameplayInput => GameSaveSession.IsGameplayReady &&
            Time.timeScale > 0f && !CheatConsole.IsOpen && !LoadingScreen.IsLoading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            lastInputWasGamepadGlobally = false;
        }

        private void OnEnable()
        {
            ResolveActions();
            InputSystem.onActionChange += HandleInputActionChange;
            playerMap?.Enable();
            sprintActive = false;
            previousSprintModeWasToggle = GameSettingsStore.ToggleSprint;
            ApplyControllerDeadzone();
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= HandleInputActionChange;
            playerMap?.Disable();
            sprintActive = false;
        }

        private void Update()
        {
            bool toggleMode = GameSettingsStore.ToggleSprint;
            if (!CanReadGameplayInput || sprintAction == null)
            {
                sprintActive = false;
                previousSprintModeWasToggle = toggleMode;
                return;
            }

            if (toggleMode != previousSprintModeWasToggle)
            {
                sprintActive = false;
            }

            if (toggleMode)
            {
                if (sprintAction.WasPressedThisFrame())
                {
                    sprintActive = !sprintActive;
                }
            }
            else
            {
                sprintActive = sprintAction.IsPressed();
            }

            previousSprintModeWasToggle = toggleMode;
        }

        public string GetInteractBindingDisplayString()
        {
            if (interactAction == null)
            {
                return lastInputWasGamepad ? "Y" : "E";
            }

            string group = lastInputWasGamepad ? "Gamepad" : "Keyboard&Mouse";
            for (int i = 0; i < interactAction.bindings.Count; i++)
            {
                InputBinding binding = interactAction.bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite && !string.IsNullOrEmpty(binding.groups) && binding.groups.Contains(group))
                {
                    return GetBindingHintLabel(interactAction, i);
                }
            }

            return lastInputWasGamepad ? "Y" : "E";
        }

        public string GetInteractBindingPath()
        {
            if (interactAction == null)
            {
                return lastInputWasGamepad
                    ? "<Gamepad>/buttonNorth"
                    : "<Keyboard>/e";
            }

            int bindingIndex = FindInteractBindingIndex();
            if (bindingIndex < 0)
            {
                return lastInputWasGamepad
                    ? "<Gamepad>/buttonNorth"
                    : "<Keyboard>/e";
            }

            InputBinding binding = interactAction.bindings[bindingIndex];
            return string.IsNullOrEmpty(binding.effectivePath)
                ? binding.path
                : binding.effectivePath;
        }

        public void GetMoveBindingHints(List<string> paths, List<string> labels)
        {
            paths.Clear(); labels.Clear();
            if (moveAction == null) return;
            string group = lastInputWasGamepad ? "Gamepad" : "Keyboard&Mouse";
            foreach (string part in new[] { "up", "left", "down", "right" })
            {
                for (int i = 0; i < moveAction.bindings.Count; i++)
                {
                    var binding = moveAction.bindings[i];
                    if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath) ||
                        string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(group) ||
                        (!lastInputWasGamepad && binding.name != part)) continue;
                    paths.Add(binding.effectivePath); labels.Add(GetBindingHintLabel(moveAction, i));
                    break;
                }
                if (lastInputWasGamepad) break;
            }
        }

        public void GetUtilityBindingHints(List<string> paths, List<string> labels)
        {
            paths.Clear(); labels.Clear();
            string group = lastInputWasGamepad ? "Gamepad" : "Keyboard&Mouse";
            foreach (var action in new[] { interactAction, sprintAction, openGameMenuAction, pauseAction })
            {
                string path = string.Empty, label = string.Empty;
                if (action != null)
                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        var binding = action.bindings[i];
                        if (binding.isComposite || binding.isPartOfComposite || string.IsNullOrEmpty(binding.effectivePath) ||
                            string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(group)) continue;
                        path = binding.effectivePath; label = GetBindingHintLabel(action, i); break;
                    }
                paths.Add(path); labels.Add(label);
            }
        }

        private static string GetBindingHintLabel(InputAction action, int index)
        {
            // Linux headless verification has no X display for the native keyboard-name query.
            return Application.isBatchMode
                ? InputControlPath.ToHumanReadableString(action.bindings[index].effectivePath,
                    InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames)
                : action.GetBindingDisplayString(index);
        }

        private void ResolveActions()
        {
            InputActionAsset source = inputActions != null ? inputActions : InputSystem.actions;
            playerMap = source != null ? source.FindActionMap(actionMapName, false) : null;
            if (playerMap == null)
            {
                Debug.LogError("PlayerInputReader could not find the Player action map.", this);
                return;
            }

            moveAction = playerMap.FindAction("Move", false);
            sprintAction = playerMap.FindAction("Sprint", false);
            interactAction = playerMap.FindAction("Interact", false);
            openGameMenuAction = playerMap.FindAction("OpenGameMenu", false);
            pauseAction = playerMap.FindAction("Pause", false);
            worldAbilityAction = playerMap.FindAction("WorldAbilityWheel", false);
        }

        private Vector2 ReadMove()
        {
            if (!CanReadGameplayInput || moveAction == null)
            {
                return Vector2.zero;
            }

            return moveAction.ReadValue<Vector2>();
        }

        private static void ApplyControllerDeadzone()
        {
            if (InputSystem.settings != null)
            {
                InputSystem.settings.defaultDeadzoneMin =
                    GameSettingsStore.ControllerDeadzone;
            }
        }

        private int FindInteractBindingIndex()
        {
            if (interactAction == null)
            {
                return -1;
            }

            string group = lastInputWasGamepad
                ? "Gamepad"
                : "Keyboard&Mouse";
            for (int i = 0; i < interactAction.bindings.Count; i++)
            {
                InputBinding binding = interactAction.bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite &&
                    !string.IsNullOrEmpty(binding.groups) &&
                    binding.groups.Contains(group))
                {
                    return i;
                }
            }

            return -1;
        }

        private void HandleInputActionChange(
            object actionOrMap,
            InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed ||
                !(actionOrMap is InputAction action) ||
                action.activeControl == null)
            {
                return;
            }

            InputDevice device = action.activeControl.device;
            if (device is Gamepad)
            {
                lastInputWasGamepad = true;
                lastInputWasGamepadGlobally = true;
            }
            else if (device is Keyboard || device is Mouse)
            {
                lastInputWasGamepad = false;
                lastInputWasGamepadGlobally = false;
            }
        }
    }
}
