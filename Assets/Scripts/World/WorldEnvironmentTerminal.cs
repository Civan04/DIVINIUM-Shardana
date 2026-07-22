using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WorldEnvironmentTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private WorldEnvironmentController controller;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private LocalizedWorldText prompt = new LocalizedWorldText();

        public Transform InteractionTransform => interactionPoint != null ? interactionPoint : transform;

        public bool CanInteract(GameObject interactor)
        {
            return enabled && gameObject.activeInHierarchy && ResolveController() != null;
        }

        public string GetPrompt()
        {
            string localized = prompt.Resolve();
            return string.IsNullOrEmpty(localized) ? "Test world phase" : localized;
        }

        public string Interact(GameObject interactor)
        {
            WorldEnvironmentController environment = ResolveController();
            if (environment == null)
            {
                return string.Empty;
            }
            if (!environment.AdvancePhase())
            {
                environment.SetPhase(TimeOfDayPhase.Dawn);
            }
            return environment.GetStateSummary();
        }

        public void Configure(WorldEnvironmentController configuredController, LocalizedWorldText configuredPrompt = null, Transform configuredInteractionPoint = null)
        {
            controller = configuredController;
            interactionPoint = configuredInteractionPoint;
            if (configuredPrompt != null)
            {
                prompt = configuredPrompt;
            }
        }

        private WorldEnvironmentController ResolveController()
        {
            if (controller == null)
            {
                controller = WorldEnvironmentController.Instance != null
                    ? WorldEnvironmentController.Instance
                    : FindFirstObjectByType<WorldEnvironmentController>(FindObjectsInactive.Include);
            }
            return controller;
        }
    }
}
