using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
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

        private bool prepared;
        private bool isOpen;
        private bool loading;

        public static bool IsOpen => instance != null && instance.isOpen;
        public GameOverView View => sceneView;
        public bool IsPrepared => prepared;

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
        }

        private void OnDestroy()
        {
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
            if (!prepared)
            {
                PrepareForDefeat();
            }
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                return;
            }

            loading = false;
            isOpen = true;
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            sceneView.SetVisibleImmediate(true);
            RefreshTextAndActions();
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
            if (loading ||
                !TryGetCheckpointRecovery(out GameSaveData saveData))
            {
                UIAudioService.Play(UISound.Error);
                return;
            }
            BeginRecovery(saveData, true);
        }

        public void LoadLastSave()
        {
            if (loading ||
                !TryGetLastSaveRecovery(out GameSaveData saveData))
            {
                UIAudioService.Play(UISound.Error);
                return;
            }
            BeginRecovery(saveData, false);
        }

        public void ReturnToMainMenu()
        {
            if (loading)
            {
                return;
            }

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
            if (string.IsNullOrWhiteSpace(sceneName) ||
                !GameSaveSession.QueueRestoreForNextScene(saveData))
            {
                UIAudioService.Play(UISound.Error);
                return;
            }

            loading = true;
            sceneView.SetActionsInteractable(false);
            UIAudioService.Play(UISound.Submit);
            LoadingScreen.LoadScene(sceneName);
        }

        private void RefreshTextAndActions()
        {
            sceneView.titleText.text = Localize(
                "title",
                "The journey ends here",
                "Il viaggio termina qui");
            sceneView.bodyText.text = Localize(
                "body",
                "The party can return to the last checkpoint or reload the most recent save.",
                "Il party puo tornare all'ultimo checkpoint o ricaricare il salvataggio piu recente.");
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
                TryGetLastSaveRecovery(out GameSaveData ignoredSave);
            sceneView.checkpointNameText.text = hasCheckpoint
                ? ResolveCheckpointName(checkpoint.checkpoint)
                : Localize(
                    "checkpoint_unavailable",
                    "No checkpoint available",
                    "Nessun checkpoint disponibile");
            sceneView.retryCheckpointButton.interactable =
                hasCheckpoint;
            sceneView.loadLastSaveButton.interactable = hasSave;
            sceneView.mainMenuButton.interactable = true;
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
