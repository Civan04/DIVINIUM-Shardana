using System;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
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

        private Collider[] interactionColliders = Array.Empty<Collider>();
        private Vector3 visualBasePosition;
        private float animationTime;

        public string PickupId => pickupId;
        public string ItemId => itemId;
        public int ItemQuantity => Mathf.Max(0, itemQuantity);
        public int Bronze => Mathf.Max(0, bronze);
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
            if (visualRoot == null || !visualRoot.gameObject.activeSelf)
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
            Transform configuredVisualRoot = null)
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
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(pickupId) &&
                HasReward &&
                ResolveState() != null &&
                ResolveInventory() != null &&
                !IsCollected;
        }

        public string GetPrompt()
        {
            return ExplorationLocalization.Get(
                "pickup.collect",
                "Collect {0}",
                "Raccogli {0}",
                ResolveRewardName());
        }

        public string Interact(GameObject interactor)
        {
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
                    "Questo oggetto non e piu disponibile.");
            }

            if (!string.IsNullOrEmpty(itemId) && itemQuantity > 0)
            {
                if (resolvedInventory.GetRemainingCapacity(itemId) <
                    itemQuantity)
                {
                    UIAudioService.Play(UISound.Error);
                    return ExplorationLocalization.Get(
                        "pickup.inventory_full",
                        "There is not enough inventory space.",
                        "Non c'e abbastanza spazio nell'inventario.");
                }
                if (!resolvedInventory.TryAddItem(
                        itemId,
                        itemQuantity,
                        out int accepted,
                        out _) ||
                    accepted != itemQuantity)
                {
                    UIAudioService.Play(UISound.Error);
                    return ExplorationLocalization.Get(
                        "pickup.failed",
                        "The pickup could not be collected.",
                        "Impossibile raccogliere l'oggetto.");
                }
            }

            if (bronze > 0)
            {
                resolvedInventory.AddBronze(bronze);
            }
            resolvedState.MarkPickupCollected(pickupId);
            ApplyQuestProgress();
            RefreshAvailability();
            UIAudioService.Play(UISound.Submit);
            return BuildCollectedMessage();
        }

        private bool HasReward =>
            (!string.IsNullOrWhiteSpace(itemId) && itemQuantity > 0) ||
            bronze > 0;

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

        private void ApplyQuestProgress()
        {
            if (questProgress == null || questProgress.Count == 0)
            {
                return;
            }
            if (questLog == null)
            {
                questLog = FindFirstObjectByType<
                    QuestLogSaveComponent>(
                        FindObjectsInactive.Include);
            }
            if (questLog == null)
            {
                return;
            }
            for (int i = 0; i < questProgress.Count; i++)
            {
                QuestInteractionProgressBinding binding =
                    questProgress[i];
                if (binding != null)
                {
                    questLog.AddObjectiveProgress(
                        binding.QuestId,
                        binding.ObjectiveId,
                        binding.Amount);
                }
            }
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
            bool available = state == null || !IsCollected;
            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(available);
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
