using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class WorldDialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private StoryConditionSet conditions = new StoryConditionSet();
        [SerializeField] private GameObject sceneCompanion;
        private DialogueController controller;

        public DialogueAsset Dialogue => dialogue;
        public StoryConditionSet Conditions => conditions;
        public GameObject SceneCompanion => sceneCompanion;

        public void Configure(DialogueAsset presentation, StoryConditionSet requirements, GameObject companion = null)
        {
            dialogue = presentation;
            conditions = requirements ?? new StoryConditionSet();
            sceneCompanion = companion;
        }

        private void Update()
        {
            if (sceneCompanion == null) return;
            controller ??= FindFirstObjectByType<DialogueController>();
            sceneCompanion.SetActive(controller != null && controller.ActiveDialogue == dialogue);
        }

        private void OnDisable()
        {
            if (sceneCompanion != null) sceneCompanion.SetActive(false);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() == null || !GameSaveSession.IsGameplayReady ||
                !DialogueController.CanStartFromInteraction || dialogue == null ||
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) == true ||
                !StoryConditionEvaluator.Evaluate(conditions, StoryConditionContext.ResolveScene())) return;
            DialogueController.TryStartDialogue(dialogue, gameObject);
        }
    }
}
