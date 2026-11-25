using System;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Puzzles
{
    [DisallowMultipleComponent]
    public sealed class PuzzleMechanismInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private WorldPuzzleController controller;
        [SerializeField] private string mechanismId;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Transform movingPart;
        [SerializeField] private Vector3 baseLocalEuler;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private float degreesPerState = 90f;
        [SerializeField] private GameObject[] stateVisuals =
            Array.Empty<GameObject>();
        [SerializeField] private Collider[] interactionColliders =
            Array.Empty<Collider>();

        public string MechanismId => mechanismId;
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;

        public void Configure(
            WorldPuzzleController configuredController,
            string configuredMechanismId,
            Transform configuredInteractionPoint,
            Transform configuredMovingPart,
            Vector3 configuredBaseLocalEuler,
            Vector3 configuredRotationAxis,
            float configuredDegreesPerState,
            GameObject[] configuredStateVisuals,
            Collider[] configuredInteractionColliders)
        {
            controller = configuredController;
            mechanismId = NormalizeId(configuredMechanismId);
            interactionPoint = configuredInteractionPoint;
            movingPart = configuredMovingPart;
            baseLocalEuler = configuredBaseLocalEuler;
            rotationAxis = configuredRotationAxis.sqrMagnitude > 0f
                ? configuredRotationAxis.normalized
                : Vector3.up;
            degreesPerState = configuredDegreesPerState;
            stateVisuals = configuredStateVisuals ??
                Array.Empty<GameObject>();
            interactionColliders = configuredInteractionColliders ??
                Array.Empty<Collider>();
        }

        public void BindController(WorldPuzzleController target)
        {
            controller = target;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                controller != null &&
                controller.Definition != null &&
                !controller.IsSolved;
        }

        public string GetPrompt()
        {
            PuzzleMechanismDefinition definition = controller
                ?.Definition?.FindMechanism(mechanismId);
            string name = definition?.DisplayName?.Resolve();
            if (string.IsNullOrWhiteSpace(name))
            {
                name = mechanismId;
            }
            if (controller?.Definition?.SolutionMode ==
                PuzzleSolutionMode.OrderedSequence)
            {
                return PuzzleLocalization.Get(
                    "mechanism.press",
                    "Press {0}",
                    "Premi {0}",
                    name);
            }
            return PuzzleLocalization.Get(
                "mechanism.adjust",
                "Adjust {0}",
                "Regola {0}",
                name);
        }

        public string Interact(GameObject interactor)
        {
            return controller != null
                ? controller.ActivateMechanism(mechanismId)
                : PuzzleLocalization.Get(
                    "puzzle.unavailable",
                    "This mechanism is unavailable.",
                    "Questo meccanismo non \u00e8 disponibile.");
        }

        public void ApplyState(int value)
        {
            PuzzleMechanismDefinition definition = controller
                ?.Definition?.FindMechanism(mechanismId);
            int minimum = definition?.MinimumValue ?? 0;
            int maximum = definition?.MaximumValue ??
                Mathf.Max(minimum, stateVisuals.Length - 1);
            int clamped = Mathf.Clamp(value, minimum, maximum);
            if (movingPart != null)
            {
                movingPart.localRotation = Quaternion.Euler(
                    baseLocalEuler +
                    rotationAxis *
                    ((clamped - minimum) * degreesPerState));
            }
            for (int i = 0; i < stateVisuals.Length; i++)
            {
                if (stateVisuals[i] != null)
                {
                    stateVisuals[i].SetActive(
                        stateVisuals.Length == 1 ||
                        i == clamped - minimum);
                }
            }
        }

        public void SetInteractionEnabled(bool value)
        {
            for (int i = 0; i < interactionColliders.Length; i++)
            {
                if (interactionColliders[i] != null)
                {
                    interactionColliders[i].enabled = value;
                }
            }
        }

        private void OnValidate()
        {
            mechanismId = NormalizeId(mechanismId);
            if (rotationAxis.sqrMagnitude <= 0f)
            {
                rotationAxis = Vector3.up;
            }
            stateVisuals ??= Array.Empty<GameObject>();
            interactionColliders ??= Array.Empty<Collider>();
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }
}
