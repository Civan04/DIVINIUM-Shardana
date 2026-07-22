using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class NpcDialogueInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private LocalizedDialogueText prompt = new LocalizedDialogueText();

        public Transform InteractionTransform => interactionPoint != null ? interactionPoint : transform;
        public DialogueAsset Dialogue => dialogue;

        public bool CanInteract(GameObject interactor)
        {
            return enabled && gameObject.activeInHierarchy && dialogue != null && DialogueController.CanStartFromInteraction;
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
            DialogueController.TryStartDialogue(dialogue, gameObject);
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
    }
}
