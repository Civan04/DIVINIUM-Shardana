using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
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
        [SerializeField] private bool registersFastTravelVisit = true;

        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public InnService Service => service;
        public CityDefinition City => city;
        public bool RegistersFastTravelVisit => registersFastTravelVisit;

        public void Configure(
            InnService configuredService,
            CityDefinition configuredCity,
            Transform configuredInteractionPoint = null,
            bool registerVisit = true)
        {
            service = configuredService;
            city = configuredCity;
            interactionPoint = configuredInteractionPoint;
            registersFastTravelVisit = registerVisit;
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
            InnService resolvedService = ResolveService();
            if (city != null && resolvedService != null)
            {
                if (resolvedService.IsFreeRestUnlocked(city))
                {
                    return Localize(
                        "prompt.rest_free",
                        "Rest at the inn - Free",
                        "Riposa alla locanda - Gratis");
                }
                return Localize(
                    "prompt.rest_paid",
                    "Rest at the inn - {0} Bronze",
                    "Riposa alla locanda - {0} Bronzo",
                    city.InnRestPrice);
            }
            return Localize(
                "prompt.rest",
                "Rest at the inn",
                "Riposa alla locanda");
        }

        public string Interact(GameObject interactor)
        {
            var resolved = ResolveService();
            if (CanInteract(interactor) && resolved.Party != null && PartyRecoveryUtility.EvaluateActiveParty(resolved.Party).NeedsRecovery &&
                (resolved.IsFreeRestUnlocked(city) || resolved.Inventory != null && resolved.Inventory.Bronze >= city.InnRestPrice) &&
                RestTransition.TryBegin(this, Rest)) return string.Empty;
            return Rest();
        }

        private string Rest()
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
                    if (result.PricePaid > 0)
                    {
                        return Localize(
                            "feedback.rested_paid",
                            "The party rested at {0} for {1} Bronze. HP and conditions were fully restored.",
                            "Il party ha riposato a {0} per {1} Bronzo. Gli HP e le condizioni sono stati ripristinati completamente.",
                            cityName,
                            result.PricePaid);
                    }
                    return Localize(
                        "feedback.rested_free",
                        "The party rested at {0} free of charge. HP and conditions were fully restored.",
                        "Il party ha riposato gratuitamente a {0}. Gli HP e le condizioni sono stati ripristinati completamente.",
                        cityName);
                case InnRestStatus.AlreadyRested:
                    return Localize(
                        "feedback.already_full",
                        "The party does not need to recover.",
                        "Il party non ha bisogno di cure.");
                case InnRestStatus.InsufficientBronze:
                    return Localize(
                        "feedback.insufficient_bronze",
                        "You need {0} Bronze to rest at {1}.",
                        "Servono {0} Bronzo per riposare a {1}.",
                        result.RequiredPrice,
                        cityName);
                case InnRestStatus.PartyUnavailable:
                    return Localize(
                        "feedback.no_party",
                        "There is no active party to heal.",
                        "Non c'\u00e8 un party attivo da curare.");
                default:
                    return Localize(
                        "feedback.unavailable",
                        "The inn is unavailable.",
                        "La locanda non \u00e8 disponibile.");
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
