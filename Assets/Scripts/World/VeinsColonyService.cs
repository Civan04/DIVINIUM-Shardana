using System.Collections;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class VeinsColonyService : MonoBehaviour, IInteractable
    {
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private DialogueAsset afterDefense, blobFirst, confirmation;
        [SerializeField] private WorldRestSiteInteractable recovery;
        private Coroutine routine;
        public Transform InteractionTransform => transform;
        public void Configure(ExplorationStateSaveComponent owner, DialogueAsset defended, DialogueAsset peaceful,
            DialogueAsset ask, WorldRestSiteInteractable rest)
        { state = owner; afterDefense = defended; blobFirst = peaceful; confirmation = ask; recovery = rest; }
        public bool CanInteract(GameObject interactor) => routine == null && state != null &&
            state.IsEncounterDefeated("gf01_veins_blob") && PlayerInputReader.CanReadGameplayInput &&
            DialogueController.CanStartFromInteraction;
        public string GetPrompt() => ExplorationLocalization.Get("ven26.colony.approach","Approach the Limarra","Avvicinati al Limarra");
        public string Interact(GameObject interactor)
        {
            if (CanInteract(interactor)) routine = StartCoroutine(Receive(interactor));
            return string.Empty;
        }
        private IEnumerator Receive(GameObject interactor)
        {
            yield return null;
            var controller = FindFirstObjectByType<DialogueController>();
            var history = FindFirstObjectByType<DialogueSaveComponent>();
            var welcome = state.IsEncounterDefeated("gf01_veins_colony") ? afterDefense : blobFirst;
            if (history?.HasCompleted(welcome.ConversationId) != true)
            {
                if (!DialogueController.TryStartDialogue(welcome, gameObject)) { routine = null; yield break; }
                while (controller != null && controller.ActiveDialogue != null) yield return null;
                if (history?.HasCompleted(welcome.ConversationId) != true) { routine = null; yield break; }
            }
            while (!DialogueController.CanStartFromInteraction) yield return null;
            if (DialogueController.TryStartDialogue(confirmation, gameObject))
            {
                while (controller != null && controller.ActiveDialogue != null) yield return null;
                if (controller != null && controller.LastCompletedDialogue == confirmation &&
                    controller.LastCompletedEndNodeId == "accepted")
                {
                    while (!PlayerInputReader.CanReadGameplayInput) yield return null;
                    string result = recovery.Interact(interactor);
                    FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(result, 6);
                }
            }
            routine = null;
        }
        private void OnDisable() { if (routine != null) StopCoroutine(routine); routine = null; }
    }
}
