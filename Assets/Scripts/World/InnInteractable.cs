using System;
using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class InnInteractable : MonoBehaviour, IInteractable
    {
        private const string LocalizationTable = "UI_Inn";

        [SerializeField] private InnService service;
        [SerializeField] private CityDefinition city;
        [SerializeField] private Transform interactionPoint;

        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public InnService Service => service;
        public CityDefinition City => city;

        public void Configure(
            InnService configuredService,
            CityDefinition configuredCity,
            Transform configuredInteractionPoint = null)
        {
            service = configuredService;
            city = configuredCity;
            interactionPoint = configuredInteractionPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                city != null &&
                ResolveService() != null;
        }

        public string GetPrompt()
        {
            return Localize(
                "prompt.rest",
                "Rest at the inn",
                "Riposa alla locanda");
        }

        public string Interact(GameObject interactor)
        {
            InnService resolvedService = ResolveService();
            InnRestResult result = resolvedService != null
                ? resolvedService.TryRest(city)
                : new InnRestResult
                {
                    Status = InnRestStatus.InvalidRequest
                };
            string cityName =
                city?.DisplayName?.Resolve() ?? string.Empty;

            switch (result.Status)
            {
                case InnRestStatus.Rested:
                    return Localize(
                        "feedback.rested",
                        "The party rested at {0}. All HP were restored.",
                        "Il party ha riposato a {0}. Tutti gli HP sono stati ripristinati.",
                        cityName);
                case InnRestStatus.AlreadyRested:
                    return Localize(
                        "feedback.already_full",
                        "The party is already at full health.",
                        "Il party ha gia tutti gli HP.");
                case InnRestStatus.CityNotAllied:
                    return Localize(
                        "feedback.not_allied",
                        "Free care will be available once {0} becomes your ally.",
                        "Le cure gratuite saranno disponibili quando {0} diventera tua alleata.",
                        cityName);
                case InnRestStatus.PartyUnavailable:
                    return Localize(
                        "feedback.no_party",
                        "There is no active party to heal.",
                        "Non c'e un party attivo da curare.");
                default:
                    return Localize(
                        "feedback.unavailable",
                        "The inn is unavailable.",
                        "La locanda non e disponibile.");
            }
        }

        private InnService ResolveService()
        {
            service ??= FindFirstObjectByType<InnService>(
                FindObjectsInactive.Include);
            return service;
        }

        private static string Localize(
            string entryKey,
            string englishFallback,
            string italianFallback,
            params object[] arguments)
        {
            string value = string.Empty;
            try
            {
                value =
                    LocalizationSettings.StringDatabase.GetLocalizedString(
                        LocalizationTable,
                        entryKey,
                        LocalizationSettings.SelectedLocale);
            }
            catch (Exception)
            {
                // Saved-language fallbacks cover Localization startup.
            }

            if (string.IsNullOrWhiteSpace(value) ||
                value.StartsWith(
                    "No translation found for",
                    StringComparison.Ordinal))
            {
                string localeCode =
                    LocalizationSettings.SelectedLocale != null
                        ? LocalizationSettings.SelectedLocale.Identifier.Code
                        : PlayerPrefs.GetString(
                            "divinium.language",
                            "en");
                value = localeCode.StartsWith(
                    "it",
                    StringComparison.OrdinalIgnoreCase)
                    ? italianFallback
                    : englishFallback;
            }
            return arguments != null && arguments.Length > 0
                ? string.Format(value, arguments)
                : value;
        }
    }
}
