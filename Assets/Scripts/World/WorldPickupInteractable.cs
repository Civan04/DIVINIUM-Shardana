using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WorldPickupInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string pickupId;
        [SerializeField] private string itemId;
        [SerializeField, Min(0)] private int itemQuantity = 1;
        [SerializeField, Min(0)] private int bronze;
        [SerializeField] private bool criticalPickup;
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private QuestLogSaveComponent questLog;
        [SerializeField] private List<QuestInteractionProgressBinding>
            questProgress =
                new List<QuestInteractionProgressBinding>();
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0f)] private float bobAmplitude = 0.16f;
        [SerializeField, Min(0f)] private float bobSpeed = 2.2f;
        [SerializeField] private float rotationSpeed = 55f;
        [SerializeField] private DialogueAsset inspectionDialogue;
        [SerializeField] private LocalizedWorldText collectedMessage = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText depletedMessage = new LocalizedWorldText();
        [SerializeField] private StoryConditionSet accessConditions = new StoryConditionSet();
        [SerializeField] private LocalizedWorldText capacityMessage = new LocalizedWorldText();
        [SerializeField] private bool hideCollectedVisual;

        public void ConfigureAccess(StoryConditionSet conditions, LocalizedWorldText fullMessage = null, bool hideAfterCollection = false)
        {
            accessConditions = conditions ?? new StoryConditionSet();
            capacityMessage = fullMessage ?? new LocalizedWorldText();
            hideCollectedVisual = hideAfterCollection;
            RefreshAvailability();
        }

        public void ConfigurePresentation(DialogueAsset inspection, LocalizedWorldText collected, LocalizedWorldText depleted = null)
        {
            inspectionDialogue = inspection;
            collectedMessage = collected ?? new LocalizedWorldText();
            depletedMessage = depleted ?? new LocalizedWorldText();
        }

        private Collider[] interactionColliders = Array.Empty<Collider>();
        private Vector3 visualBasePosition;
        private float animationTime;

        public string PickupId => pickupId;
        public string ItemId => itemId;
        public int ItemQuantity => Mathf.Max(0, itemQuantity);
        public int Bronze => Mathf.Max(0, bronze);
        public string LastCommitError { get; private set; }
        public bool IsCritical => criticalPickup || ResolveInventory()?.FindDefinition(itemId)?.Category == ItemCategory.KeyItem;
        public bool IsCollected =>
            ResolveState()?.IsPickupCollected(pickupId) == true;
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;

        private void Awake()
        {
            ResolveReferences();
            interactionColliders =
                GetComponentsInChildren<Collider>(true);
            if (visualRoot != null)
            {
                visualBasePosition = visualRoot.localPosition;
            }
            if (state != null)
            {
                state.Changed -= RefreshAvailability;
                state.Changed += RefreshAvailability;
            }
            RefreshAvailability();
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.Changed -= RefreshAvailability;
            }
        }

        private void Update()
        {
            if (visualRoot == null || !visualRoot.gameObject.activeSelf || IsCollected)
            {
                return;
            }

            animationTime += Time.deltaTime;
            visualRoot.localPosition = visualBasePosition +
                Vector3.up *
                (Mathf.Sin(animationTime * bobSpeed) * bobAmplitude);
            visualRoot.Rotate(
                Vector3.up,
                rotationSpeed * Time.deltaTime,
                Space.Self);
        }

        public void Configure(
            string configuredPickupId,
            string configuredItemId,
            int configuredItemQuantity,
            int configuredBronze,
            ExplorationStateSaveComponent configuredState,
            InventorySaveComponent configuredInventory,
            QuestLogSaveComponent configuredQuestLog = null,
            IReadOnlyList<QuestInteractionProgressBinding>
                configuredQuestProgress = null,
            Transform configuredInteractionPoint = null,
            Transform configuredVisualRoot = null,
            bool configuredCriticalPickup = false)
        {
            pickupId = NormalizeId(configuredPickupId);
            itemId = NormalizeId(configuredItemId);
            itemQuantity = Mathf.Max(0, configuredItemQuantity);
            bronze = Mathf.Max(0, configuredBronze);
            state = configuredState;
            inventory = configuredInventory;
            questLog = configuredQuestLog;
            questProgress = configuredQuestProgress != null
                ? new List<QuestInteractionProgressBinding>(
                    configuredQuestProgress)
                : new List<QuestInteractionProgressBinding>();
            interactionPoint = configuredInteractionPoint;
            visualRoot = configuredVisualRoot;
            criticalPickup = configuredCriticalPickup;
        }

        public bool CanInteract(GameObject interactor)
        {
            return GameSaveSession.IsGameplayReady && enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(pickupId) &&
                HasReward &&
                ResolveState() != null &&
                ResolveInventory() != null &&
                StoryConditionEvaluator.Evaluate(accessConditions, StoryConditionContext.ResolveScene()) &&
                (!IsCollected || HasDepletedMessage);
        }

        public string GetPrompt()
        {
            if (IsCollected && HasDepletedMessage) return depletedMessage.Resolve();
            return ExplorationLocalization.Get(
                "pickup.collect",
                "Collect {0}",
                "Raccogli {0}",
                ResolveRewardName());
        }

        public string Interact(GameObject interactor)
        {
            LastCommitError = null;
            if (!CanInteract(interactor)) return string.Empty;
            if (GameSaveSession.IsGameplayReady && IsCollected && HasDepletedMessage)
                return depletedMessage.Resolve();
            ExplorationStateSaveComponent resolvedState =
                ResolveState();
            InventorySaveComponent resolvedInventory =
                ResolveInventory();
            if (resolvedState == null ||
                resolvedInventory == null ||
                IsCollected)
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "pickup.unavailable",
                    "This pickup is no longer available.",
                    "Questo oggetto non \u00e8 pi\u00f9 disponibile.");
            }

            if (!GameSaveSession.IsGameplayReady || !HasReward || string.IsNullOrWhiteSpace(pickupId))
                return FailedMessage();
            if (inspectionDialogue != null && FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(inspectionDialogue.ConversationId) != true)
            {
                DialogueController.TryStartDialogue(inspectionDialogue, gameObject);
                return string.Empty;
            }
            bool hasItem = !string.IsNullOrEmpty(itemId) && itemQuantity > 0;
            if (hasItem)
            {
                if (resolvedInventory.FindDefinition(itemId) == null) return FailedMessage();
                if (!IsCritical && resolvedInventory.GetRemainingCapacity(itemId) <
                    itemQuantity)
                {
                    UIAudioService.Play(UISound.Error);
                    if (!string.IsNullOrWhiteSpace(capacityMessage?.EntryKey)) return capacityMessage.Resolve();
                    return ExplorationLocalization.Get(
                        "pickup.inventory_full",
                        "There is not enough inventory space.",
                        "Non c'\u00e8 abbastanza spazio nell'inventario.");
                }
            }
            questLog ??= FindFirstObjectByType<QuestLogSaveComponent>();
            var party = FindFirstObjectByType<PartyRosterComponent>();
            var rewards = FindFirstObjectByType<QuestRewardCoordinator>();
            int pendingQuantity = 0;
            bool succeeded = GameSaveCommitCoordinator.TryExecute(FindFirstObjectByType<GameSaveSession>(),
                "pickup." + pickupId, new IGameSaveParticipant[] { resolvedState, resolvedInventory, questLog, party }, () =>
            {
                int obtained = 0;
                if (hasItem)
                {
                    if (IsCritical)
                    {
                        if (!resolvedInventory.TryGrantReward(itemId, itemQuantity, out obtained, out pendingQuantity)) return false;
                    }
                    else if (!resolvedInventory.TryAddItem(itemId, itemQuantity, out int accepted, out _) ||
                        accepted != itemQuantity) return false;
                    else obtained = accepted;
                }
                if (bronze > 0) resolvedInventory.AddBronze(bronze);
                if (!ApplyQuestProgress()) return false;
                if (obtained > 0) questLog?.ApplyObjectiveEvent(QuestObjectiveKind.ObtainItem, itemId, obtained);
                resolvedState.MarkPickupCollected(pickupId);
                return rewards == null || rewards.ApplyPendingRewardsForCommit(new List<QuestRewardGrantResult>());
            }, out string error);
            LastCommitError = error;
            if (!succeeded) return FailedMessage();
            PlayerSpritePresenter.PlayInteractionPose(interactor, PlayerSpritePose.Pickup, InteractionTransform.position);
            RefreshAvailability();
            UIAudioService.Play(UISound.Submit);
            return pendingQuantity > 0 ? BuildCollectedMessage() + " " + ExplorationLocalization.Get(
                "pickup.pending", "{0} will be delivered when inventory space is available.",
                "{0} saranno consegnati appena si libera spazio nell'inventario.", pendingQuantity) : BuildCollectedMessage();
        }

        private string FailedMessage()
        {
            UIAudioService.Play(UISound.Error);
            return ExplorationLocalization.Get("pickup.save_failed",
                "The pickup could not be saved. Nothing was lost; retry collection.",
                "Impossibile salvare la raccolta. Nulla e perso: riprova.");
        }

        private bool HasReward =>
            (!string.IsNullOrWhiteSpace(itemId) && itemQuantity > 0) ||
            bronze > 0;
        private bool HasDepletedMessage => !string.IsNullOrWhiteSpace(depletedMessage?.EntryKey);

        private string ResolveRewardName()
        {
            ItemDefinition definition =
                ResolveInventory()?.FindDefinition(itemId);
            if (definition != null)
            {
                return definition.DisplayName?.Resolve() ?? itemId;
            }
            return bronze > 0
                ? ExplorationLocalization.Get(
                    "pickup.bronze_name",
                    "Bronze cache",
                    "Scorta di Bronzo")
                : pickupId;
        }

        private string BuildCollectedMessage()
        {
            if (!string.IsNullOrWhiteSpace(collectedMessage?.EntryKey))
                return collectedMessage.Resolve();
            string itemMessage = string.Empty;
            if (!string.IsNullOrEmpty(itemId) && itemQuantity > 0)
            {
                itemMessage = ExplorationLocalization.Get(
                    "pickup.collected_item",
                    "Collected {0} x{1}.",
                    "Hai raccolto {0} x{1}.",
                    ResolveRewardName(),
                    itemQuantity);
            }
            if (bronze <= 0)
            {
                return itemMessage;
            }

            string bronzeMessage = ExplorationLocalization.Get(
                "pickup.collected_bronze",
                "Found {0} Bronze.",
                "Hai trovato {0} Bronzo.",
                bronze);
            return string.IsNullOrEmpty(itemMessage)
                ? bronzeMessage
                : itemMessage + " " + bronzeMessage;
        }

        private bool ApplyQuestProgress()
        {
            if (questProgress == null || questProgress.Count == 0)
            {
                return true;
            }
            if (questLog == null)
            {
                questLog = FindFirstObjectByType<
                    QuestLogSaveComponent>(
                        FindObjectsInactive.Include);
            }
            if (questLog == null)
            {
                return false;
            }
            for (int i = 0; i < questProgress.Count; i++)
            {
                QuestInteractionProgressBinding binding =
                    questProgress[i];
                if (binding != null)
                {
                    QuestDefinition definition = questLog.FindDefinition(binding.QuestId);
                    QuestObjectiveDefinition objective = definition?.Objectives.FirstOrDefault(
                        item => item != null && item.ObjectiveId == binding.ObjectiveId);
                    if (objective == null) return false;
                    if (objective.ObjectiveKind == QuestObjectiveKind.ObtainItem &&
                        (string.IsNullOrEmpty(objective.TargetId) ||
                        string.Equals(objective.TargetId, itemId, StringComparison.OrdinalIgnoreCase))) continue;
                    if (questLog.FindQuest(binding.QuestId)?.state != QuestSaveState.Active) continue;
                    if (!questLog.AddObjectiveProgress(
                        binding.QuestId,
                        binding.ObjectiveId,
                        binding.Amount)) return false;
                }
            }
            return true;
        }

        private void ResolveReferences()
        {
            ResolveState();
            ResolveInventory();
            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        private ExplorationStateSaveComponent ResolveState()
        {
            if (state == null)
            {
                state = FindFirstObjectByType<
                    ExplorationStateSaveComponent>(
                        FindObjectsInactive.Include);
            }
            return state;
        }

        private InventorySaveComponent ResolveInventory()
        {
            if (inventory == null)
            {
                inventory = FindFirstObjectByType<
                    InventorySaveComponent>(
                        FindObjectsInactive.Include);
            }
            return inventory;
        }

        private void RefreshAvailability()
        {
            bool available = (state == null || !IsCollected || HasDepletedMessage) &&
                StoryConditionEvaluator.Evaluate(accessConditions, StoryConditionContext.ResolveScene());
            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(available && (!hideCollectedVisual || !IsCollected));
            }
            for (int i = 0; i < interactionColliders.Length; i++)
            {
                if (interactionColliders[i] != null)
                {
                    interactionColliders[i].enabled = available;
                }
            }
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            pickupId = NormalizeId(pickupId);
            itemId = NormalizeId(itemId);
            itemQuantity = Mathf.Max(0, itemQuantity);
            bronze = Mathf.Max(0, bronze);
            questProgress ??=
                new List<QuestInteractionProgressBinding>();
        }
    }
}
