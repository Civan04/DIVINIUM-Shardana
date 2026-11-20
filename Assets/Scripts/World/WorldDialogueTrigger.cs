using System.Collections;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class WorldDialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private StoryConditionSet conditions = new StoryConditionSet();
        [SerializeField] private GameObject sceneCompanion;
        [SerializeField] private bool startOnSceneReady;
        [SerializeField] private WorldMechanismPresentation waitForMechanism;
        private DialogueController controller;
        private bool startupFinished;

        public DialogueAsset Dialogue => dialogue;
        public StoryConditionSet Conditions => conditions;
        public GameObject SceneCompanion => sceneCompanion;
        public bool IsStartupPending => isActiveAndEnabled && startOnSceneReady && !startupFinished;
        public void ConfigureSceneOpening(bool enabled) => startOnSceneReady = enabled;
        public void ConfigureMechanismWait(WorldMechanismPresentation mechanism) => waitForMechanism = mechanism;

        private IEnumerator Start()
        {
            if (!startOnSceneReady) yield break;
            try
            {
                while (!GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation) yield return null;
                if (dialogue == null ||
                    FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) == true ||
                    !StoryConditionEvaluator.Evaluate(conditions, StoryConditionContext.ResolveScene())) yield break;
                float deadline = Time.unscaledTime + 2f;
                do
                {
                    if (DialogueController.TryStartSceneDialogue(dialogue, gameObject)) yield break;
                    yield return null;
                } while (Time.unscaledTime < deadline);
                Debug.LogError("Could not start scene dialogue '" + dialogue.ConversationId + "'.", this);
            }
            finally { startupFinished = true; }
        }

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
                waitForMechanism?.IsAnimating == true ||
                IsStartupPending ||
                !DialogueController.CanStartFromInteraction || dialogue == null ||
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) == true ||
                !StoryConditionEvaluator.Evaluate(conditions, StoryConditionContext.ResolveScene())) return;
            DialogueController.TryStartDialogue(dialogue, gameObject);
        }
    }
}
