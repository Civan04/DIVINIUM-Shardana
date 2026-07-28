using System;
using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Economy
{
    [DisallowMultipleComponent]
    public sealed class ShopInteractable : MonoBehaviour, IInteractable
    {
        private const string LocalizationTable = "UI_Shop";

        [SerializeField] private ShopDefinition shop;
        [SerializeField] private Transform interactionPoint;

        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public ShopDefinition Shop => shop;

        public void Configure(
            ShopDefinition configuredShop,
            Transform configuredInteractionPoint = null)
        {
            shop = configuredShop;
            interactionPoint = configuredInteractionPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                shop != null &&
                ShopController.CanOpenFromInteraction;
        }

        public string GetPrompt()
        {
            try
            {
                string localized =
                    LocalizationSettings.StringDatabase.GetLocalizedString(
                        LocalizationTable,
                        "prompt.open",
                        LocalizationSettings.SelectedLocale);
                if (!string.IsNullOrWhiteSpace(localized) &&
                    !localized.StartsWith(
                        "No translation found for",
                        StringComparison.Ordinal))
                {
                    return localized;
                }
            }
            catch (Exception)
            {
                // The saved-language fallback is always available.
            }

            string localeCode =
                LocalizationSettings.SelectedLocale != null
                    ? LocalizationSettings.SelectedLocale.Identifier.Code
                    : PlayerPrefs.GetString("divinium.language", "en");
            return localeCode.StartsWith(
                "it",
                StringComparison.OrdinalIgnoreCase)
                ? "Apri negozio"
                : "Open shop";
        }

        public string Interact(GameObject interactor)
        {
            return ShopController.TryOpen(shop)
                ? string.Empty
                : GetFailureMessage();
        }

        private static string GetFailureMessage()
        {
            string localeCode =
                LocalizationSettings.SelectedLocale != null
                    ? LocalizationSettings.SelectedLocale.Identifier.Code
                    : PlayerPrefs.GetString("divinium.language", "en");
            return localeCode.StartsWith(
                "it",
                StringComparison.OrdinalIgnoreCase)
                ? "Impossibile aprire il negozio."
                : "The shop could not be opened.";
        }
    }
}
