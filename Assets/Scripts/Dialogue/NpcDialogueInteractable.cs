using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.Dialogue
{
    [Serializable]
    public sealed class ConditionalDialogueVariant
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private StoryConditionSet conditions =
            new StoryConditionSet();

        public DialogueAsset Dialogue => dialogue;
        public StoryConditionSet Conditions => conditions;

        public void Configure(
            DialogueAsset configuredDialogue,
            StoryConditionSet configuredConditions)
        {
            dialogue = configuredDialogue;
            conditions = configuredConditions ??
                new StoryConditionSet();
        }
    }

    [DisallowMultipleComponent]
    public sealed class NpcDialogueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private List<ConditionalDialogueVariant> variants =
            new List<ConditionalDialogueVariant>();
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private LocalizedDialogueText prompt = new LocalizedDialogueText();
        [SerializeField] private bool faceInteractor = true;

        public Transform InteractionTransform => interactionPoint != null ? interactionPoint : transform;
        public DialogueAsset Dialogue => ResolveDialogue();
        public DialogueAsset DefaultDialogue => dialogue;
        public IReadOnlyList<ConditionalDialogueVariant> Variants => variants;

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                ResolveDialogue() != null &&
                DialogueController.CanStartFromInteraction;
        }

        public string GetPrompt()
        {
            string localized = prompt.Resolve();
            return string.IsNullOrEmpty(localized)
                ? DialogueLocalization.ResolveUi("dialogue.prompt.talk", "Talk", "Parla")
                : localized;
        }

        public string Interact(GameObject interactor)
        {
            DialogueAsset resolvedDialogue = ResolveDialogue();
            if (resolvedDialogue != null)
            {
                bool started = DialogueController.TryStartDialogue(
                    resolvedDialogue,
                    gameObject);
                if (started && faceInteractor && interactor != null)
                    foreach (var presenter in GetComponentsInChildren<PlayerSpritePresenter>())
                        if (presenter.isActiveAndEnabled) presenter.FaceTowards(interactor.transform.position);
            }
            return string.Empty;
        }

        public void Configure(DialogueAsset dialogueAsset, Transform point = null, LocalizedDialogueText interactionPrompt = null)
        {
            dialogue = dialogueAsset;
            interactionPoint = point;
            if (interactionPrompt != null)
            {
                prompt = interactionPrompt;
            }
        }

        public void ConfigureVariants(
            IReadOnlyList<ConditionalDialogueVariant>
                configuredVariants)
        {
            variants = configuredVariants != null
                ? new List<ConditionalDialogueVariant>(
                    configuredVariants)
                : new List<ConditionalDialogueVariant>();
        }

        public DialogueAsset ResolveDialogue()
        {
            if (variants != null && variants.Count > 0)
            {
                StoryConditionContext context =
                    StoryConditionContext.ResolveScene();
                for (int i = 0; i < variants.Count; i++)
                {
                    ConditionalDialogueVariant variant = variants[i];
                    if (variant?.Dialogue != null &&
                        StoryConditionEvaluator.Evaluate(
                            variant.Conditions,
                            context))
                    {
                        return variant.Dialogue;
                    }
                }
            }
            return dialogue;
        }

        private void OnValidate()
        {
            variants ??= new List<ConditionalDialogueVariant>();
            prompt ??= new LocalizedDialogueText();
        }
    }
}
