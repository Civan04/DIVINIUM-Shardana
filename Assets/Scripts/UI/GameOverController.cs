using System;
using System.Globalization;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.UI
{
    [DefaultExecutionOrder(-7)]
    [DisallowMultipleComponent]
    public sealed class GameOverController : MonoBehaviour
    {
        private const string LocalizationTable = "UI_GameOver";

        private static GameOverController instance;

        [Header("Scene-Driven UI")]
        [SerializeField] private GameOverView sceneView;

        [Header("Services")]
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private CheckpointService checkpointService;

        [Header("Scenes")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Presentation")]
        [SerializeField] private bool usePanelTransitions = true;
        [SerializeField, Min(0f)] private float panelTransitionDuration = 0.3f;

        private bool prepared;
        private bool isOpen;
        private bool loading;
        private string recoveryErrorKey;
        private PanelTransitionCoordinator transitions;

        public static bool IsOpen => instance != null && instance.isOpen;
        public GameOverView View => sceneView;
        public bool IsPrepared => prepared;
        public bool IsTransitioning => transitions?.IsTransitioning == true;
        public bool IsLoading => loading;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public void Configure(
            GameOverView configuredView,
            GameSaveSession configuredSaveSession = null,
            CheckpointService configuredCheckpointService = null)
        {
            sceneView = configuredView;
            saveSession = configuredSaveSession;
            checkpointService = configuredCheckpointService;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError(
                    "Gameplay contains more than one GameOverController.",
                    this);
                enabled = false;
                return;
            }

            instance = this;
            sceneView ??= GetComponentInChildren<GameOverView>(true);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            checkpointService ??=
                FindFirstObjectByType<CheckpointService>(
                    FindObjectsInactive.Include);
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError(
                    "GameOverController requires a configured GameOverView.",
                    this);
                enabled = false;
                return;
            }

            sceneView.retryCheckpointButton.onClick.AddListener(
                RetryFromCheckpoint);
            sceneView.loadLastSaveButton.onClick.AddListener(
                LoadLastSave);
            sceneView.mainMenuButton.onClick.AddListener(
                ReturnToMainMenu);
            transitions = new PanelTransitionCoordinator(this,
                () => usePanelTransitions, () => panelTransitionDuration,
                () => GameSettingsStore.ReduceMotion);
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged +=
                HandleLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -=
                HandleLocaleChanged;
            // Defeat still owns pause/save protection until recovery unloads the scene.
            transitions?.Dispose();
        }

        private void OnDestroy()
        {
            transitions?.Dispose();
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
            saveSession?.ResumeSaving(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        public void PrepareForDefeat()
        {
            if (prepared)
            {
                return;
            }

            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            checkpointService ??=
                FindFirstObjectByType<CheckpointService>(
                    FindObjectsInactive.Include);
            saveSession?.SuspendSaving(this);
            prepared = true;
        }

        public void ShowPrepared()
        {
            if (isOpen) return;
            if (!prepared)
            {
                PrepareForDefeat();
            }
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                return;
            }

            loading = false;
            recoveryErrorKey = null;
            isOpen = true;
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            RefreshTextAndActions();
            transitions.SetVisible(sceneView.rootGroup, true);
            SelectFirstAction();
            UIAudioService.Play(UISound.Error);
        }

        public bool TryGetCheckpointRecovery(
            out GameSaveData saveData)
        {
            saveData = null;
            checkpointService ??=
                FindFirstObjectByType<CheckpointService>(
                    FindObjectsInactive.Include);
            return checkpointService != null &&
                checkpointService.TryGetRecoverySnapshot(out saveData);
        }

        public bool TryGetLastSaveRecovery(out GameSaveData saveData)
        {
            int slotIndex = saveSession != null
                ? saveSession.ActiveSlotIndex
                : GameSaveManager.ActiveSlotIndex;
            saveData = GameSaveManager.Load(slotIndex);
            return saveData != null;
        }

        public static string ResolveRecoverySceneName(
            GameSaveData saveData,
            bool useCheckpointScene)
        {
            if (saveData == null)
            {
                return string.Empty;
            }
            return useCheckpointScene &&
                saveData.checkpoint != null &&
                saveData.checkpoint.IsValid
                    ? saveData.checkpoint.sceneName
                    : saveData.sceneName;
        }

        public void RetryFromCheckpoint()
        {
            if (!CanAcceptAction()) return;
            if (!TryGetCheckpointRecovery(out GameSaveData saveData))
            {
                ShowRecoveryError("recovery_failed");
                return;
            }
            BeginRecovery(saveData, true);
        }

        public void LoadLastSave()
        {
            if (!CanAcceptAction()) return;
            if (!TryGetLastSaveRecovery(out GameSaveData saveData))
            {
                ShowRecoveryError("recovery_failed");
                return;
            }
            BeginRecovery(saveData, false);
        }

        public void ReturnToMainMenu()
        {
            if (!CanAcceptAction()) return;
            if (!ValidateRecoveryScene(mainMenuSceneName)) return;

            loading = true;
            sceneView.SetActionsInteractable(false);
            UIAudioService.Play(UISound.Submit);
            LoadingScreen.LoadScene(mainMenuSceneName);
        }

        private void BeginRecovery(
            GameSaveData saveData,
            bool useCheckpointScene)
        {
            string sceneName = ResolveRecoverySceneName(
                saveData,
                useCheckpointScene);
            if (!ValidateRecoveryScene(sceneName)) return;
            if (!GameSaveSession.QueueRestoreForNextScene(saveData))
            {
                ShowRecoveryError("recovery_failed");
                return;
            }

            loading = true;
            sceneView.SetActionsInteractable(false);
            UIAudioService.Play(UISound.Submit);
            LoadingScreen.LoadScene(sceneName, LoadingTransitionStyle.SavedGame);
        }

        private bool CanAcceptAction() => isOpen && !loading && !IsTransitioning && !LoadingScreen.IsLoading;

        private bool ValidateRecoveryScene(string sceneName)
        {
            if (!string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName)) return true;
            ShowRecoveryError("recovery_scene_unavailable");
            return false;
        }

        private void ShowRecoveryError(string key)
        {
            recoveryErrorKey = key;
            RefreshTextAndActions();
            SelectFirstAction();
            UIAudioService.Play(UISound.Error);
        }

        private void RefreshTextAndActions()
        {
            sceneView.titleText.text = Localize(
                "title",
                "The journey ends here",
                "Il viaggio termina qui");
            sceneView.checkpointLabelText.text = Localize(
                "checkpoint_label",
                "Last checkpoint",
                "Ultimo checkpoint");
            sceneView.retryCheckpointLabel.text = Localize(
                "retry_checkpoint",
                "Retry from checkpoint",
                "Riprova dal checkpoint");
            sceneView.loadLastSaveLabel.text = Localize(
                "load_last_save",
                "Load last save",
                "Carica ultimo salvataggio");
            sceneView.mainMenuLabel.text = Localize(
                "main_menu",
                "Return to main menu",
                "Torna al menu principale");

            bool hasCheckpoint =
                TryGetCheckpointRecovery(out GameSaveData checkpoint);
            bool hasSave =
                TryGetLastSaveRecovery(out GameSaveData lastSave);
            sceneView.checkpointNameText.text = hasCheckpoint
                ? ResolveCheckpointName(checkpoint.checkpoint)
                : Localize(
                    "checkpoint_unavailable",
                    "No checkpoint available",
                    "Nessun checkpoint disponibile");
            sceneView.retryCheckpointButton.interactable =
                hasCheckpoint && !loading;
            sceneView.loadLastSaveButton.interactable = hasSave && !loading;
            sceneView.mainMenuButton.interactable = !loading;
            if (sceneView.lastSaveLabelText != null)
                sceneView.lastSaveLabelText.text = Localize("last_save_label", "Last save", "Ultimo salvataggio");
            if (sceneView.lastSaveNameText != null)
                sceneView.lastSaveNameText.text = hasSave ? FormatSaveName(lastSave) :
                    Localize("save_unavailable", "No save available", "Nessun salvataggio disponibile");
            string message = recoveryErrorKey == "recovery_scene_unavailable"
                ? Localize(recoveryErrorKey, "This scene is unavailable. Choose another recovery option.",
                    "Questa scena non \u00e8 disponibile. Scegli un'altra opzione di ripresa.")
                : recoveryErrorKey != null
                    ? Localize("recovery_failed", "Recovery failed. Your saved data has not been overwritten.",
                        "Ripresa non riuscita. I dati salvati non sono stati sovrascritti.")
                    : !hasCheckpoint && !hasSave
                        ? Localize("recovery_unavailable", "No recovery point is available.", "Nessun punto di ripresa disponibile.")
                        : string.Empty;
            sceneView.bodyText.text = message;
            sceneView.bodyText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            ConfigureActionNavigation();
        }

        private string FormatSaveName(GameSaveData save)
        {
            string location = string.IsNullOrWhiteSpace(save.location) ? save.sceneName : save.location;
            if (save.savedAtUtcTicks <= 0 || save.savedAtUtcTicks > DateTime.MaxValue.Ticks) return location;
            var culture = CultureInfo.GetCultureInfo(IsItalian() ? "it-IT" : "en-US");
            return location + "\n" + new DateTime(save.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("g", culture);
        }

        private void ConfigureActionNavigation()
        {
            var buttons = new[] { sceneView.retryCheckpointButton, sceneView.loadLastSaveButton, sceneView.mainMenuButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                UnityEngine.UI.Selectable up = null, down = null;
                for (int j = i - 1; j >= 0; j--) if (buttons[j].interactable) { up = buttons[j]; break; }
                for (int j = i + 1; j < buttons.Length; j++) if (buttons[j].interactable) { down = buttons[j]; break; }
                buttons[i].navigation = new UnityEngine.UI.Navigation {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
            }
        }

        private void SelectFirstAction()
        {
            GameObject target =
                sceneView.retryCheckpointButton.interactable
                    ? sceneView.retryCheckpointButton.gameObject
                    : sceneView.loadLastSaveButton.interactable
                        ? sceneView.loadLastSaveButton.gameObject
                        : sceneView.mainMenuButton.gameObject;
            EventSystem.current?.SetSelectedGameObject(null);
            EventSystem.current?.SetSelectedGameObject(target);
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (isOpen)
            {
                RefreshTextAndActions();
            }
        }

        private static string ResolveCheckpointName(
            CheckpointSaveData checkpoint)
        {
            if (checkpoint == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(
                    checkpoint.displayNameTable) &&
                !string.IsNullOrWhiteSpace(
                    checkpoint.displayNameKey))
            {
                try
                {
                    string localized =
                        LocalizationSettings.StringDatabase
                            .GetLocalizedString(
                                checkpoint.displayNameTable,
                                checkpoint.displayNameKey,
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
                    // Saved fallbacks remain available during startup.
                }
            }

            return IsItalian()
                ? checkpoint.displayNameItalian
                : checkpoint.displayNameEnglish;
        }

        private static string Localize(
            string entryKey,
            string englishFallback,
            string italianFallback)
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
                value = IsItalian()
                    ? italianFallback
                    : englishFallback;
            }
            return value;
        }

        private static bool IsItalian()
        {
            string localeCode =
                LocalizationSettings.SelectedLocale != null
                    ? LocalizationSettings.SelectedLocale.Identifier.Code
                    : PlayerPrefs.GetString(
                        "divinium.language",
                        "en");
            return localeCode.StartsWith(
                "it",
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
