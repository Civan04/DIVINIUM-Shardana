using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [RequireComponent(typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private InteractionPromptView promptView;
        [SerializeField] private Transform interactionOrigin;
        [SerializeField, Min(0.1f)] private float interactionRadius = 2.2f;
        [SerializeField] private LayerMask interactionLayers = ~0;

        private Collider[] overlapResults = new Collider[24];
        private IInteractable currentTarget;

        public IInteractable CurrentTarget => currentTarget;

        private void Awake()
        {
            if (input == null)
            {
                input = GetComponent<PlayerInputReader>();
            }
        }

        private void Update()
        {
            if (!PlayerInputReader.CanReadGameplayInput)
            {
                currentTarget = null;
                promptView?.HidePrompt();
                return;
            }

            RefreshTarget();
            if (currentTarget == null)
            {
                promptView?.HidePrompt();
                return;
            }

            promptView?.SetPrompt(
                input != null
                    ? input.GetInteractBindingPath()
                    : "<Keyboard>/e",
                input != null
                    ? input.GetInteractBindingDisplayString()
                    : "E",
                currentTarget.GetPrompt());
            if (input != null && input.InteractPressedThisFrame)
            {
                TryInteract();
            }
        }

        public void Configure(PlayerInputReader inputReader, InteractionPromptView view, Transform origin = null)
        {
            input = inputReader;
            promptView = view;
            interactionOrigin = origin;
        }

        public bool TryInteract()
        {
            if (currentTarget == null || !currentTarget.CanInteract(gameObject))
            {
                return false;
            }

            string message = currentTarget.Interact(gameObject);
            NotifyInteractionCompleted(currentTarget);
            if (string.IsNullOrEmpty(message)) promptView?.HideMessage();
            else promptView?.ShowMessage(message);
            if (input != null && input.LastInputWasGamepad)
            {
                ControllerVibration.Pulse(0.12f, 0.22f, 0.08f);
            }
            return true;
        }

        public IInteractable RefreshTarget()
        {
            currentTarget = FindBestInteractable();
            return currentTarget;
        }

        public IInteractable FindBestInteractable()
        {
            Vector3 origin = interactionOrigin != null ? interactionOrigin.position : transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, interactionRadius, overlapResults, interactionLayers, QueryTriggerInteraction.Collide);
            // A full buffer may have omitted the nearest interactable behind dense modular scenery.
            while (count == overlapResults.Length)
            {
                overlapResults = new Collider[overlapResults.Length * 2];
                count = Physics.OverlapSphereNonAlloc(origin, interactionRadius, overlapResults, interactionLayers, QueryTriggerInteraction.Collide);
            }
            IInteractable best = null;
            float bestScore = float.PositiveInfinity;
            int bestPriority = int.MinValue;

            for (int i = 0; i < count; i++)
            {
                IInteractable candidate = FindInteractable(overlapResults[i]);
                if (candidate == null || !candidate.CanInteract(gameObject))
                {
                    continue;
                }

                Vector3 targetPosition = candidate.InteractionTransform != null ? candidate.InteractionTransform.position : overlapResults[i].bounds.center;
                Vector3 offset = Vector3.ProjectOnPlane(targetPosition - origin, Vector3.up);
                float distance = offset.magnitude;
                float facing = distance > 0.2f ? Vector3.Dot(transform.forward, offset / distance) : 1f;
                if (facing < -0.2f)
                {
                    continue;
                }

                float score = distance - facing * 0.65f;
                int priority = candidate is IInteractionPriority ranked ? ranked.InteractionPriority : 0;
                if (priority > bestPriority || priority == bestPriority && score < bestScore)
                {
                    bestScore = score;
                    bestPriority = priority;
                    best = candidate;
                }
            }

            return best;
        }

        private void NotifyInteractionCompleted(IInteractable interactable)
        {
            if (!(interactable is Component component))
            {
                return;
            }

            MonoBehaviour[] behaviours = component.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IInteractionCompletionHandler handler)
                {
                    handler.OnInteractionCompleted(gameObject);
                }
            }
        }

        private static IInteractable FindInteractable(Collider targetCollider)
        {
            if (targetCollider == null)
            {
                return null;
            }

            MonoBehaviour[] behaviours = targetCollider.GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IInteractable interactable && behaviours[i].isActiveAndEnabled)
                {
                    return interactable;
                }
            }
            return null;
        }
    }
}
