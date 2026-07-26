using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    [Serializable]
    public sealed class CombatPrototypeSupply
    {
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int minimumQuantity = 1;

        public string ItemId => itemId;
        public int MinimumQuantity => Mathf.Max(1, minimumQuantity);

        public void Configure(string configuredItemId, int configuredMinimumQuantity)
        {
            itemId = configuredItemId?.Trim();
            minimumQuantity = Mathf.Max(1, configuredMinimumQuantity);
        }
    }

    [DisallowMultipleComponent]
    public sealed class CombatEncounterInteractable : MonoBehaviour, IInteractable
    {
        private const string LanguagePreferenceKey = "divinium.language";

        [SerializeField] private EncounterDefinition encounter;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private string promptEnglish = "Start combat trial";
        [SerializeField] private string promptItalian = "Avvia prova di combattimento";
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private List<CombatPrototypeSupply> prototypeSupplies =
            new List<CombatPrototypeSupply>();

        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public EncounterDefinition Encounter => encounter;

        private bool IsItalian =>
            PlayerPrefs.GetString(LanguagePreferenceKey, "en")
                .StartsWith("it", StringComparison.OrdinalIgnoreCase);

        private void Awake()
        {
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
        }

        public void Configure(
            EncounterDefinition configuredEncounter,
            Transform configuredInteractionPoint,
            InventorySaveComponent configuredInventory,
            IReadOnlyList<CombatPrototypeSupply> configuredSupplies)
        {
            encounter = configuredEncounter;
            interactionPoint = configuredInteractionPoint;
            inventory = configuredInventory;
            prototypeSupplies = configuredSupplies != null
                ? new List<CombatPrototypeSupply>(configuredSupplies)
                : new List<CombatPrototypeSupply>();
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                encounter != null &&
                CombatController.CanStartFromInteraction;
        }

        public string GetPrompt()
        {
            return IsItalian ? promptItalian : promptEnglish;
        }

        public string Interact(GameObject interactor)
        {
            EnsurePrototypeSupplies();
            bool started = CombatController.TryStartEncounter(encounter, gameObject);
            if (started)
            {
                return string.Empty;
            }
            return IsItalian
                ? "Impossibile avviare la prova."
                : "The combat trial could not start.";
        }

        private void EnsurePrototypeSupplies()
        {
            if (inventory == null || prototypeSupplies == null)
            {
                return;
            }

            for (int i = 0; i < prototypeSupplies.Count; i++)
            {
                CombatPrototypeSupply supply = prototypeSupplies[i];
                if (supply == null || string.IsNullOrWhiteSpace(supply.ItemId))
                {
                    continue;
                }
                int missing = supply.MinimumQuantity -
                    inventory.GetQuantity(supply.ItemId);
                if (missing > 0)
                {
                    inventory.AddItem(supply.ItemId, missing);
                }
            }
        }
    }
}
