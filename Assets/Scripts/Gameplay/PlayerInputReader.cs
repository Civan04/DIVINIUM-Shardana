using DiviniumShardana.Investigation;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.Gameplay
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction sprintAction;
        private InputAction interactAction;
        private InputAction openGameMenuAction;
        private bool lastInputWasGamepad;

        public Vector2 Move => CanReadGameplayInput ? moveAction?.ReadValue<Vector2>() ?? Vector2.zero : Vector2.zero;
        public bool SprintHeld => CanReadGameplayInput && sprintAction != null && sprintAction.IsPressed();
        public bool InteractPressedThisFrame => CanReadGameplayInput && interactAction != null && interactAction.WasPressedThisFrame();
        public bool OpenGameMenuPressedThisFrame => CanReadGameplayInput && OpenGameMenuTogglePressedThisFrame;
        public bool OpenGameMenuTogglePressedThisFrame =>
            !CheatConsole.IsOpen &&
            !InvestigationController.IsOpen &&
            !LoadingScreen.IsLoading &&
            openGameMenuAction != null &&
            openGameMenuAction.WasPressedThisFrame();
        public bool LastInputWasGamepad => lastInputWasGamepad;

        public static bool CanReadGameplayInput => Time.timeScale > 0f && !CheatConsole.IsOpen && !LoadingScreen.IsLoading;

        private void OnEnable()
        {
            ResolveActions();
            InputSystem.onActionChange += HandleInputActionChange;
            playerMap?.Enable();
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= HandleInputActionChange;
            playerMap?.Disable();
        }

        public string GetInteractBindingDisplayString()
        {
            if (Application.isBatchMode || interactAction == null)
            {
                return lastInputWasGamepad ? "Y" : "E";
            }

            string group = lastInputWasGamepad ? "Gamepad" : "Keyboard&Mouse";
            for (int i = 0; i < interactAction.bindings.Count; i++)
            {
                InputBinding binding = interactAction.bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite && !string.IsNullOrEmpty(binding.groups) && binding.groups.Contains(group))
                {
                    return interactAction.GetBindingDisplayString(i);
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
            }
            else if (device is Keyboard || device is Mouse)
            {
                lastInputWasGamepad = false;
            }
        }
    }
}
