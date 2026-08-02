using System;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class CheckpointInteractable : MonoBehaviour, IInteractable
    {
        private const string LocalizationTable = "UI_Checkpoint";

        [SerializeField] private CheckpointService service;
        [SerializeField] private string checkpointId = "checkpoint";
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Transform arrivalPoint;

        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public string CheckpointId => checkpointId;
        public LocalizedGameText DisplayName => displayName;
        public Transform ArrivalPoint =>
            arrivalPoint != null ? arrivalPoint : transform;

        public void Configure(
            CheckpointService configuredService,
            string configuredCheckpointId,
            LocalizedGameText configuredDisplayName,
            Transform configuredInteractionPoint = null,
            Transform configuredArrivalPoint = null)
        {
            service = configuredService;
            checkpointId = configuredCheckpointId;
            displayName = configuredDisplayName ?? new LocalizedGameText();
            interactionPoint = configuredInteractionPoint;
            arrivalPoint = configuredArrivalPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(checkpointId) &&
                ResolveService() != null;
        }

        public string GetPrompt()
        {
            return Localize(
                "prompt.activate",
                "Activate checkpoint",
                "Attiva checkpoint");
        }

        public string Interact(GameObject interactor)
        {
            CheckpointService resolvedService = ResolveService();
            if (resolvedService == null ||
                !resolvedService.ActivateCheckpoint(BuildSaveData()))
            {
                return Localize(
                    "feedback.failed",
                    "The checkpoint could not be activated.",
                    "Impossibile attivare il checkpoint.");
            }

            string name = displayName?.Resolve();
            if (string.IsNullOrWhiteSpace(name))
            {
                name = checkpointId;
            }
            return resolvedService.LastActivationPersisted
                ? Localize(
                    "feedback.saved",
                    "{0} activated. Progress saved.",
                    "{0} attivato. Progressi salvati.",
                    name)
                : Localize(
                    "feedback.session",
                    "{0} activated for this session.",
                    "{0} attivato per questa sessione.",
                    name);
        }

        public CheckpointSaveData BuildSaveData()
        {
            Transform spawn = ArrivalPoint;
            return new CheckpointSaveData
            {
                valid = true,
                checkpointId = checkpointId,
                sceneName = SceneManager.GetActiveScene().name,
                position = new SerializableVector3(spawn.position),
                rotationY = spawn.eulerAngles.y,
                displayNameTable = displayName?.TableName ?? string.Empty,
                displayNameKey = displayName?.EntryKey ?? string.Empty,
                displayNameEnglish =
                    displayName?.EnglishFallback ?? checkpointId,
                displayNameItalian =
                    displayName?.ItalianFallback ?? checkpointId,
                activatedAtUtcTicks = DateTime.UtcNow.Ticks
            };
        }

        private CheckpointService ResolveService()
        {
            service ??= FindFirstObjectByType<CheckpointService>(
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
