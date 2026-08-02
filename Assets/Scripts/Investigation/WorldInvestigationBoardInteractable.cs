using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.Investigation
{
    [DisallowMultipleComponent]
    public sealed class WorldInvestigationBoardInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private InvestigationCaseDefinition caseDefinition;
        [SerializeField] private StoryConditionSet availabilityConditions =
            new StoryConditionSet();
        [SerializeField] private Transform interactionPoint;

        public InvestigationCaseDefinition CaseDefinition =>
            caseDefinition;
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;

        public void Configure(
            InvestigationCaseDefinition configuredCase,
            StoryConditionSet configuredAvailabilityConditions,
            Transform configuredInteractionPoint)
        {
            caseDefinition = configuredCase;
            availabilityConditions = configuredAvailabilityConditions ??
                new StoryConditionSet();
            interactionPoint = configuredInteractionPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                caseDefinition != null &&
                InvestigationController.CanOpenFromInteraction &&
                StoryConditionEvaluator.Evaluate(
                    availabilityConditions,
                    StoryConditionContext.ResolveScene());
        }

        public string GetPrompt()
        {
            return InvestigationLocalization.Get(
                "board.inspect",
                "Review {0}",
                "Esamina {0}",
                caseDefinition?.DisplayName?.Resolve() ??
                    InvestigationLocalization.Get(
                        "board.title",
                        "investigation",
                        "indagine"));
        }

        public string Interact(GameObject interactor)
        {
            if (!CanInteract(interactor) ||
                !InvestigationController.OpenCase(
                    caseDefinition,
                    gameObject))
            {
                UIAudioService.Play(UISound.Error);
                return InvestigationLocalization.Get(
                    "board.unavailable",
                    "The investigation cannot be reviewed now.",
                    "Non puoi consultare l'indagine in questo momento.");
            }
            return string.Empty;
        }

        private void OnValidate()
        {
            availabilityConditions ??= new StoryConditionSet();
        }
    }
}
