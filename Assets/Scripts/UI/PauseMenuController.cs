using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Investigation;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        private const string LanguagePreferenceKey = "divinium.language";
        private const string EnglishCode = "en";
        private const string ItalianCode = "it";
        private const string MainMenuLocalizationTable = "UI_MainMenu";
        private const string CommonLocalizationTable = "UI_Common";
        private const string SettingsLocalizationTable = "UI_Settings";
        private const int SaveSlotCount = GameSaveManager.SaveSlotCount;


        [Header("Scene Flow")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private bool saveBeforeLeavingScene = true;
        [SerializeField] private string defaultLocationName = "Prologue";

        [Header("Scene Driven UI")]
        [SerializeField] private PauseMenuView sceneView;

        [Header("Panel Transitions")]
        [SerializeField] private bool usePanelTransitions = true;
        [SerializeField, Min(0f)] private float panelTransitionDuration = 0.2f;

        [Header("Audio")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private string masterVolumeParameter = "MasterVolume";
        [SerializeField] private string musicVolumeParameter = "MusicVolume";
        [SerializeField] private string sfxVolumeParameter = "SfxVolume";
        [SerializeField] private string uiVolumeParameter = "UIVolume";
        [SerializeField] private UIAudioProfile uiAudioProfile;

        private readonly List<TextStyleBinding> textStyleBindings = new List<TextStyleBinding>();
        private readonly SaveSlotInfo[] saveSlots = new SaveSlotInfo[SaveSlotCount];

        private PauseMenuView activeView;
        private PanelTransitionCoordinator panelTransitions;
        private GameSaveSession saveSession;
        private SettingsMenuController sharedSettingsController;
        private Action pendingConfirmationAction;
        private CanvasGroup confirmationReturnGroup;
        private Selectable confirmationReturnSelection;
        private PausePanel activePanel;
        private PauseMenuLanguage language;
        private bool isPaused;
        private string statusEnglish = "";
        private string statusItalian = "";
        private bool isSyncingUnityLocale;
        private bool localizationWarningLogged;
        private int selectionRequestVersion;
        private PlayerInputReader inputReader;

        private bool IsItalian => language == PauseMenuLanguage.Italian;
        public bool IsPaused => isPaused;

        private void Awake()
        {
            panelTransitions = new PanelTransitionCoordinator(
                this,
                () => usePanelTransitions,
                () => panelTransitionDuration,
                () => GameSettingsStore.ReduceMotion);
            language = LoadLanguage();
            SyncUnityLocale(language);
            LocalizationSettings.SelectedLocaleChanged += HandleUnityLocaleChanged;
            saveSession = FindFirstObjectByType<GameSaveSession>();
            inputReader = FindFirstObjectByType<PlayerInputReader>();
            EnsureEventSystem();
            ConfigureUiAudioService();
            RefreshSaveSlots();
            BuildInterface();
            if (activeView == null)
            {
                enabled = false;
                return;
            }

            NormalizeActiveViewRootTransform();
            RefreshText();
            HideAllPanels();
        }

        private void OnDestroy()
        {
            CursorStateCoordinator.Release(this);
            LocalizationSettings.SelectedLocaleChanged -= HandleUnityLocaleChanged;
            sharedSettingsController?.Dispose();
            panelTransitions?.Dispose();
            panelTransitions = null;
        }

        private void Update()
        {
            if (DiviniumShardana.Story.ChapterOneEndingDirector.IsOpen) return;
            if (DiviniumShardana.World.WorldAbilityWheel.IsOpen) return;
            if (CheatConsole.IsOpen ||
                GameOverController.IsOpen)
            {
                return;
            }

            sharedSettingsController?.Tick();

            if (UIInputHints.BackHandledThisFrame) return;

            bool pausePressed = inputReader != null &&
                inputReader.isActiveAndEnabled
                ? inputReader.PausePressedThisFrame
                : (Keyboard.current != null &&
                    Keyboard.current.escapeKey.wasPressedThisFrame) ||
                  (Gamepad.current != null &&
                    Gamepad.current.startButton.wasPressedThisFrame);
            bool backPressed = UIInputHints.CancelPressedThisFrame &&
                (isPaused || GameMenuController.IsAnyOpen || ShopController.IsOpen || CombatController.IsCombatActive ||
                 DialogueController.IsDialogueActive || NarrativeSlideshowController.IsPlaying);
            if (pausePressed || backPressed)
            {
                UIInputHints.ConsumeBackInput();
                if (NarrativeSlideshowController.TryHandleBackInput()) return;
                if (InvestigationController.TryHandleBackInput())
                {
                    return;
                }
                if (ShopController.TryHandleBackInput())
                {
                    return;
                }
                if (CombatController.TryHandleBackInput())
                {
                    return;
                }
                if (DialogueController.TryHandleBackInput())
                {
                    return;
                }
                if (GameMenuController.TryHandleBackInput())
                {
                    return;
                }
                if (pausePressed || isPaused) HandleEscapePressed();
            }

        }

        private void OnDisable()
        {
            if (isPaused)
            {
                RestoreGameTimeAndCursor();
            }
            CursorStateCoordinator.Release(this);
        }

        public void TogglePause()
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                OpenPauseMenu();
            }
        }

        public void OpenPauseMenu()
        {
            if (CombatController.IsCombatActive ||
                ShopController.IsOpen ||
                GameOverController.IsOpen)
            {
                return;
            }

            if (!isPaused)
            {
                isPaused = true;
                GameplayTimeCoordinator.Pause(this);
                CursorStateCoordinator.RequestVisible(this);
            }

            sharedSettingsController?.Hide();
            ClearStatus();
            RefreshSaveSlots();
            RefreshMainButtonState();
            RefreshText();
            ShowMainPanel();
        }

        public void ResumeGame()
        {
            if (!isPaused)
            {
                return;
            }

            PlayUiBack();
            pendingConfirmationAction = null;
            sharedSettingsController?.Hide();
            HideAllPanels();
            RestoreGameTimeAndCursor();
        }

        public void SaveGame()
        {
            if (SaveCurrentGame())
            {
                SetStatus("Game saved.", "Partita salvata.");
                RefreshSaveSlots();
                RefreshLoadGameSlots();
                RefreshMainButtonState();
            }
            else
            {
                PlayUiError();
                SetStatus("Could not save the game.", "Impossibile salvare la partita.");
            }
        }

        public void ShowLoadGameMenu()
        {
            sharedSettingsController?.Hide();
            RefreshSaveSlots();
            RefreshLoadGameSlots();
            ShowGroup(activeView.mainGroup, false);
            sharedSettingsController?.Hide();
            ShowGroup(activeView.loadGameGroup, true);
            activePanel = PausePanel.LoadGame;
            SelectSelectable(GetFirstInteractableSaveSlotButton() != null ? GetFirstInteractableSaveSlotButton() : activeView.loadGameBackButton);
        }

        public void ShowSettingsMenu()
        {
            ShowGroup(activeView.mainGroup, false);
            ShowGroup(activeView.loadGameGroup, false);
            if (sharedSettingsController != null)
            {
                activePanel = PausePanel.SettingsHub;
                sharedSettingsController.Open();
                return;
            }

            Debug.LogError("The shared settings controller is not available.");
            ShowMainPanel();
        }

        public void RequestReturnToMainMenu()
        {
            ShowConfirmation(
                "Return to Main Menu",
                "Torna al menu principale",
                "Save current progress and return to the main menu?",
                "Salvare i progressi attuali e tornare al menu principale?",
                "Return",
                "Torna",
                ReturnToMainMenu,
                activeView.mainGroup,
                activeView.returnToMainMenuButton);
        }

        public void RequestExitGame()
        {
            ShowConfirmation(
                "Exit Game",
                "Esci dal gioco",
                "Save current progress and quit the game?",
                "Salvare i progressi attuali e uscire dal gioco?",
                "Exit",
                "Esci",
                ExitGame,
                activeView.mainGroup,
                activeView.exitGameButton);
        }

        private void HandleEscapePressed()
        {
            if (!isPaused)
            {
                OpenPauseMenu();
                return;
            }

            if (pendingConfirmationAction != null)
            {
                CancelConfirmation();
                return;
            }

            if (sharedSettingsController != null && sharedSettingsController.IsOpen)
            {
                sharedSettingsController.HandleBack();
                return;
            }

            if (activePanel == PausePanel.LoadGame)
            {
                ReturnFromLoadGame();
                return;
            }

            ResumeGame();
        }

        private void ShowMainPanel()
        {
            activePanel = PausePanel.Main;
            sharedSettingsController?.Hide();
            ShowGroup(activeView.rootGroup, true);
            ShowGroup(activeView.mainGroup, true);
            ShowGroup(activeView.loadGameGroup, false);
            sharedSettingsController?.Hide();
            ShowGroup(activeView.confirmationGroup, false);
            SelectSelectable(activeView.resumeButton);
        }

        private void ReturnFromLoadGame()
        {
            PlayUiBack();
            ShowGroup(activeView.loadGameGroup, false);
            ShowMainPanel();
            SelectSelectable(activeView.loadGameButton);
        }

        private void ReturnFromSettings()
        {
            if (sharedSettingsController != null && sharedSettingsController.IsOpen)
            {
                sharedSettingsController.Hide();
            }
            else
            {
                PlayUiBack();
            }

            sharedSettingsController?.Hide();
            ShowMainPanel();
            SelectSelectable(activeView.settingsButton);
        }


        private void HandleSaveSlotSelected(int slotIndex)
        {
            RefreshSaveSlots();
            if (slotIndex < 0 || slotIndex >= saveSlots.Length || saveSlots[slotIndex] == null || !saveSlots[slotIndex].canLoad)
            {
                PlayUiError();
                SetStatus("Save unavailable.", "Salvataggio non disponibile.");
                return;
            }

            int capturedSlotIndex = slotIndex;
            ShowConfirmation(
                "Load Game",
                "Carica partita",
                "Save current progress and load the selected save slot?",
                "Salvare i progressi attuali e caricare lo slot selezionato?",
                "Load",
                "Carica",
                () => LoadGameFromSlot(capturedSlotIndex),
                activeView.loadGameGroup);
        }

        private void LoadGameFromSlot(int slotIndex)
        {
            GameSaveData data = GameSaveManager.Load(slotIndex);
            if (data == null)
            {
                PlayUiError();
                SetStatus("Save unavailable.", "Salvataggio non disponibile.");
                ShowLoadGameMenu();
                return;
            }

            if (saveBeforeLeavingScene)
            {
                SaveCurrentGame();
            }

            GameSaveManager.SetActiveSlot(slotIndex);
            RestoreGameTimeAndCursor();
            string sceneName = string.IsNullOrEmpty(data.sceneName) ? SceneManager.GetActiveScene().name : data.sceneName;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                LoadingScreen.LoadScene(sceneName, LoadingTransitionStyle.SavedGame);
                return;
            }

            PlayUiError();
            OpenPauseMenu();
            SetStatus("Saved scene is not in Build Settings.", "La scena salvata non \u00e8 nei Build Settings.");
        }

        private void ReturnToMainMenu()
        {
            if (saveBeforeLeavingScene)
            {
                SaveCurrentGame();
            }

            RestoreGameTimeAndCursor();
            if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                LoadingScreen.LoadScene(mainMenuSceneName);
                return;
            }

            PlayUiError();
            OpenPauseMenu();
            SetStatus("Main menu scene is not in Build Settings.", "La scena del menu principale non \u00e8 nei Build Settings.");
        }

        private void ExitGame()
        {
            if (saveBeforeLeavingScene)
            {
                SaveCurrentGame();
            }

            RestoreGameTimeAndCursor();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private bool SaveCurrentGame()
        {
            if (saveSession == null)
            {
                saveSession = FindFirstObjectByType<GameSaveSession>();
            }

            return saveSession != null && saveSession.SaveNow();
        }

        private void RestoreGameTimeAndCursor()
        {
            isPaused = false;
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
        }

        private void ShowConfirmation(string titleEnglish, string titleItalian, string bodyEnglish, string bodyItalian, string confirmEnglish, string confirmItalian, Action onConfirm, CanvasGroup panelToReplace = null, Selectable selectionToRestore = null)
        {
            pendingConfirmationAction = onConfirm;
            confirmationReturnSelection = selectionToRestore != null
                ? selectionToRestore
                : EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null
                    ? EventSystem.current.currentSelectedGameObject.GetComponent<Selectable>()
                    : null;
            SetText(activeView.confirmationTitleText, Localize(titleEnglish, titleItalian));
            SetText(activeView.confirmationBodyText, Localize(bodyEnglish, bodyItalian));
            SetText(activeView.confirmationConfirmLabel, Localize(confirmEnglish, confirmItalian));
            SetText(activeView.confirmationCancelLabel, Localize("Cancel", "Annulla"));
            ShowDialogReplacingPanel(activeView.confirmationGroup, panelToReplace);
            SelectSelectable(activeView.confirmationCancelButton);
        }

        private void ShowDialogReplacingPanel(CanvasGroup dialogGroup, CanvasGroup panelToRestoreOnCancel)
        {
            confirmationReturnGroup = panelToRestoreOnCancel;
            if (confirmationReturnGroup != null)
            {
                ShowGroup(confirmationReturnGroup, false);
            }

            ShowGroup(dialogGroup, true);
        }

        private void ConfirmAction()
        {
            Action action = pendingConfirmationAction;
            pendingConfirmationAction = null;
            confirmationReturnGroup = null;
            confirmationReturnSelection = null;
            ShowGroup(activeView.confirmationGroup, false);
            action?.Invoke();
        }

        private void CancelConfirmation()
        {
            PlayUiBack();
            pendingConfirmationAction = null;
            CanvasGroup returnGroup = confirmationReturnGroup;
            Selectable returnSelection = confirmationReturnSelection;
            confirmationReturnGroup = null;
            confirmationReturnSelection = null;
            ShowGroup(activeView.confirmationGroup, false);
            RestoreAfterConfirmationCancel(returnGroup, returnSelection);
        }

        private void RestoreAfterConfirmationCancel(
            CanvasGroup returnGroup,
            Selectable returnSelection)
        {
            if (returnGroup == null)
            {
                SelectSelectable(returnSelection != null
                    ? returnSelection
                    : activePanel == PausePanel.Main
                        ? activeView.resumeButton
                        : activeView.settingsButton);
                return;
            }

            ShowGroup(returnGroup, true);
            if (returnSelection != null)
            {
                SelectSelectable(returnSelection);
                return;
            }

            if (returnGroup == activeView.loadGameGroup)
            {
                SelectSelectable(GetFirstInteractableSaveSlotButton() != null ? GetFirstInteractableSaveSlotButton() : activeView.loadGameBackButton);
                return;
            }

            if (returnGroup == activeView.mainGroup)
            {
                SelectSelectable(activeView.resumeButton);
            }
        }

        private void SetLanguage(PauseMenuLanguage nextLanguage)
        {
            language = nextLanguage;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == PauseMenuLanguage.Italian ? ItalianCode : EnglishCode);
            PlayerPrefs.Save();
            SyncUnityLocale(language);
            RefreshText();
            SelectSelectable(language == PauseMenuLanguage.English ? activeView.englishButton : activeView.italianButton);
        }

        private PauseMenuLanguage LoadLanguage()
        {
            string savedLanguage = PlayerPrefs.GetString(LanguagePreferenceKey, EnglishCode);
            return savedLanguage == ItalianCode ? PauseMenuLanguage.Italian : PauseMenuLanguage.English;
        }

        private void HandleUnityLocaleChanged(Locale locale)
        {
            if (isSyncingUnityLocale)
            {
                return;
            }

            PauseMenuLanguage nextLanguage = LocaleToLanguage(locale);
            if (language == nextLanguage)
            {
                return;
            }

            language = nextLanguage;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == PauseMenuLanguage.Italian ? ItalianCode : EnglishCode);
            PlayerPrefs.Save();
            RefreshText();
        }

        private void SyncUnityLocale(PauseMenuLanguage targetLanguage)
        {
            Locale locale = FindUnityLocale(targetLanguage == PauseMenuLanguage.Italian ? ItalianCode : EnglishCode);
            if (locale == null || LocalizationSettings.SelectedLocale == locale)
            {
                return;
            }

            try
            {
                isSyncingUnityLocale = true;
                LocalizationSettings.SelectedLocale = locale;
            }
            finally
            {
                isSyncingUnityLocale = false;
            }
        }

        private Locale FindUnityLocale(string code)
        {
            try
            {
                return LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier(code));
            }
            catch (Exception exception)
            {
                LogLocalizationWarning(exception);
                return null;
            }
        }

        private PauseMenuLanguage LocaleToLanguage(Locale locale)
        {
            string code = locale != null ? locale.Identifier.Code : EnglishCode;
            return code != null && code.StartsWith(ItalianCode, StringComparison.OrdinalIgnoreCase)
                ? PauseMenuLanguage.Italian
                : PauseMenuLanguage.English;
        }

        private void BuildInterface()
        {
            textStyleBindings.Clear();

            PauseMenuView view = sceneView != null ? sceneView : GetComponentInChildren<PauseMenuView>(true);
            if (view != null && view.HasCoreReferences())
            {
                activeView = view;
                sceneView = view;
                RegisterSceneTextStyles(view);
                InitializeSharedSettingsController(view);
                WireView();
                return;
            }

            Debug.LogError("PauseMenuController requires a configured scene-driven PauseMenuView.");
            enabled = false;
        }


        private void InitializeSharedSettingsController(PauseMenuView view)
        {
            sharedSettingsController?.Dispose();
            SettingsMenuReferences references = view.sharedSettingsView != null
                ? SettingsMenuReferences.From(view.sharedSettingsView)
                : SettingsMenuReferences.From(view);
            if (references == null || !references.IsValid)
            {
                sharedSettingsController = null;
                return;
            }

            sharedSettingsController = new SettingsMenuController(references, new SettingsMenuHost
            {
                audioMixer = audioMixer,
                masterVolumeParameter = masterVolumeParameter,
                musicVolumeParameter = musicVolumeParameter,
                sfxVolumeParameter = sfxVolumeParameter,
                uiVolumeParameter = uiVolumeParameter,
                isItalian = () => language == PauseMenuLanguage.Italian,
                setItalian = italian => SetLanguage(italian ? PauseMenuLanguage.Italian : PauseMenuLanguage.English),
                localize = Localize,
                bindButton = BindButton,
                bindSlider = BindSlider,
                showGroup = ShowGroup,
                select = SelectSelectable,
                close = ReturnFromSettings,
                playError = PlayUiError,
                setStatus = SetStatus,
                applyAccessibility = ApplySharedAccessibility
            });
        }

        private void ApplySharedAccessibility(float scale, bool highContrast)
        {
            for (int i = 0; i < textStyleBindings.Count; i++)
            {
                TextStyleBinding binding = textStyleBindings[i];
                if (binding.text == null)
                {
                    continue;
                }

                int scaledSize = Mathf.Max(12, Mathf.RoundToInt(binding.baseFontSize * scale));
                binding.text.fontSize = scaledSize;
                binding.text.resizeTextMinSize = Mathf.Max(10, scaledSize - 10);
                binding.text.resizeTextMaxSize = scaledSize;
                binding.text.color = highContrast ? (IsAccentColor(binding.baseColor) ? Color.yellow : Color.white) : binding.baseColor;
            }
        }

        private void WireView()
        {
            FillMissingLabels(activeView);

            BindButton(activeView.resumeButton, ResumeGame);
            BindButton(activeView.saveButton, SaveGame);
            BindButton(activeView.loadGameButton, ShowLoadGameMenu);
            BindButton(activeView.settingsButton, ShowSettingsMenu);
            BindButton(activeView.returnToMainMenuButton, RequestReturnToMainMenu);
            BindButton(activeView.exitGameButton, RequestExitGame);
            BindButton(activeView.loadGameBackButton, ReturnFromLoadGame);
            WireSaveSlots();

            BindButton(activeView.confirmationConfirmButton, ConfirmAction);
            BindButton(activeView.confirmationCancelButton, CancelConfirmation);
        }

        private void WireSaveSlots()
        {
            if (activeView.saveSlots == null)
            {
                return;
            }

            for (int i = 0; i < activeView.saveSlots.Length; i++)
            {
                int slotIndex = i;
                if (activeView.saveSlots[i] != null)
                {
                    BindButton(activeView.saveSlots[i].button, () => HandleSaveSlotSelected(slotIndex));
                }
            }
        }


        private void NormalizeActiveViewRootTransform()
        {
            RectTransform rectTransform = activeView.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.localScale = Vector3.one;
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.anchoredPosition = Vector2.zero;
            rectTransform.sizeDelta = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        private void FillMissingLabels(PauseMenuView view)
        {
            view.resumeLabel = view.resumeLabel != null ? view.resumeLabel : GetButtonLabel(view.resumeButton);
            view.saveLabel = view.saveLabel != null ? view.saveLabel : GetButtonLabel(view.saveButton);
            view.loadGameLabel = view.loadGameLabel != null ? view.loadGameLabel : GetButtonLabel(view.loadGameButton);
            view.settingsLabel = view.settingsLabel != null ? view.settingsLabel : GetButtonLabel(view.settingsButton);
            view.returnToMainMenuLabel = view.returnToMainMenuLabel != null ? view.returnToMainMenuLabel : GetButtonLabel(view.returnToMainMenuButton);
            view.exitGameLabel = view.exitGameLabel != null ? view.exitGameLabel : GetButtonLabel(view.exitGameButton);
            view.englishLabel = view.englishLabel != null ? view.englishLabel : GetButtonLabel(view.englishButton);
            view.italianLabel = view.italianLabel != null ? view.italianLabel : GetButtonLabel(view.italianButton);
            view.loadGameBackLabel = view.loadGameBackLabel != null ? view.loadGameBackLabel : GetButtonLabel(view.loadGameBackButton);
            view.settingsHubBackLabel = view.settingsHubBackLabel != null ? view.settingsHubBackLabel : GetButtonLabel(view.settingsHubBackButton);
            view.confirmationConfirmLabel = view.confirmationConfirmLabel != null ? view.confirmationConfirmLabel : GetButtonLabel(view.confirmationConfirmButton);
            view.confirmationCancelLabel = view.confirmationCancelLabel != null ? view.confirmationCancelLabel : GetButtonLabel(view.confirmationCancelButton);
            view.unsavedApplyLabel = view.unsavedApplyLabel != null ? view.unsavedApplyLabel : GetButtonLabel(view.unsavedApplyButton);
            view.unsavedDiscardLabel = view.unsavedDiscardLabel != null ? view.unsavedDiscardLabel : GetButtonLabel(view.unsavedDiscardButton);
            view.unsavedCancelLabel = view.unsavedCancelLabel != null ? view.unsavedCancelLabel : GetButtonLabel(view.unsavedCancelButton);
            view.displayConfirmKeepLabel = view.displayConfirmKeepLabel != null ? view.displayConfirmKeepLabel : GetButtonLabel(view.displayConfirmKeepButton);
            view.displayConfirmRevertLabel = view.displayConfirmRevertLabel != null ? view.displayConfirmRevertLabel : GetButtonLabel(view.displayConfirmRevertButton);
        }


        private void RefreshText()
        {
            if (activeView == null)
            {
                return;
            }

            RefreshRegisteredLocalizedLabels();
            SetText(activeView.titleText, Localize("Paused", "Pausa"));
            SetText(activeView.resumeLabel, Localize("Resume", "Riprendi"));
            SetText(activeView.saveLabel, Localize("Save Game", "Salva partita"));
            SetText(activeView.loadGameLabel, Localize("Load Game", "Carica partita"));
            SetText(activeView.settingsLabel, Localize("Settings", "Impostazioni"));
            SetText(activeView.returnToMainMenuLabel, Localize("Main Menu", "Menu principale"));
            SetText(activeView.exitGameLabel, Localize("Exit Game", "Esci dal gioco"));
            SetText(activeView.statusText, Localize(statusEnglish, statusItalian));
            SetText(activeView.loadGameTitleText, Localize("Load Game", "Carica partita"));
            SetText(activeView.loadGameBackLabel, Localize("Back", "Indietro"));
            SetText(activeView.settingsTitleText, Localize("Settings", "Impostazioni"));
            SetText(activeView.languageTitleText, Localize("Language", "Lingua"));
            SetText(activeView.englishLabel, Localize("English", "English"));
            SetText(activeView.italianLabel, Localize("Italiano", "Italiano"));
            SetCategoryLabels();
            SetText(activeView.settingsHubBackLabel, Localize("Back", "Indietro"));
            SetText(activeView.confirmationCancelLabel, Localize("Cancel", "Annulla"));
            SetText(activeView.unsavedTitleText, Localize("Unsaved Changes", "Modifiche non salvate"));
            SetText(activeView.unsavedBodyText, Localize("You changed settings without applying them. What do you want to do?", "Hai modificato le impostazioni senza applicarle. Cosa vuoi fare?"));
            SetText(activeView.unsavedApplyLabel, Localize("Apply", "Conferma"));
            SetText(activeView.unsavedDiscardLabel, Localize("Discard", "Scarta"));
            SetText(activeView.unsavedCancelLabel, Localize("Cancel", "Annulla"));
            SetText(activeView.displayConfirmTitleText, Localize("Confirm Display Settings", "Conferma impostazioni display"));
            SetText(activeView.displayConfirmKeepLabel, Localize("Keep", "Mantieni"));
            SetText(activeView.displayConfirmRevertLabel, Localize("Revert", "Ripristina"));
            RefreshLoadGameSlots();
            sharedSettingsController?.RefreshLanguage();
        }

        private void RefreshRegisteredLocalizedLabels()
        {
            if (activeView != null)
            {
                MainMenuLocalizedText[] labels = activeView.GetComponentsInChildren<MainMenuLocalizedText>(true);
                for (int i = 0; i < labels.Length; i++)
                {
                    MainMenuLocalizedText label = labels[i];
                    if (label != null && label.TargetText != null)
                    {
                        label.TargetText.text = Localize(label.TableName, label.EntryKey, label.English, label.Italian);
                    }
                }
            }
        }

        private void SetCategoryLabels()
        {
            SetText(GetButtonLabel(activeView.audioCategoryButton), Localize("Audio", "Audio"));
            SetText(GetButtonLabel(activeView.gameplayCategoryButton), Localize("Game", "Gioco"));
            SetText(GetButtonLabel(activeView.graphicsCategoryButton), Localize("Graphics", "Grafica"));
            SetText(GetButtonLabel(activeView.displayCategoryButton), Localize("Display", "Display"));
            SetText(GetButtonLabel(activeView.keyboardCategoryButton), Localize("Keyboard Bindings", "Binding tastiera"));
            SetText(GetButtonLabel(activeView.controllerCategoryButton), Localize("Controller Bindings", "Binding controller"));
            SetText(GetButtonLabel(activeView.accessibilityCategoryButton), Localize("Accessibility", "Accessibilita"));
        }

        private void SetStatus(string english, string italian)
        {
            statusEnglish = english;
            statusItalian = italian;
            RefreshText();
        }

        private void ClearStatus()
        {
            SetStatus(string.Empty, string.Empty);
        }

        private string Localize(string english, string italian)
        {
            LocalizationBinding binding = GetLocalizationBinding(english);
            return Localize(binding.tableName, binding.entryKey, english, italian);
        }

        private string Localize(string tableName, string entryKey, string english, string italian)
        {
            string localized = GetUnityLocalizedString(tableName, entryKey);
            if (!string.IsNullOrEmpty(localized))
            {
                return localized;
            }

            return IsItalian ? italian : english;
        }

        private string GetUnityLocalizedString(string tableName, string entryKey)
        {
            if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(entryKey))
            {
                return null;
            }

            try
            {
                Locale locale = LocalizationSettings.SelectedLocale;
                string localized = LocalizationSettings.StringDatabase.GetLocalizedString(tableName, entryKey, locale);
                if (string.IsNullOrEmpty(localized) || localized.StartsWith("No translation found for", StringComparison.Ordinal))
                {
                    return null;
                }

                return localized;
            }
            catch (Exception exception)
            {
                LogLocalizationWarning(exception);
                return null;
            }
        }

        private void LogLocalizationWarning(Exception exception)
        {
            if (localizationWarningLogged)
            {
                return;
            }

            localizationWarningLogged = true;
            Debug.LogWarning("Unity Localization could not provide a pause menu string. Falling back to built-in text. " + exception.Message);
        }

        private static LocalizationBinding GetLocalizationBinding(string english)
        {
            switch (english)
            {
                case "Resume":
                    return new LocalizationBinding(CommonLocalizationTable, "common.resume");
                case "Save Game":
                    return new LocalizationBinding(CommonLocalizationTable, "common.save_game");
                case "Load Game":
                    return new LocalizationBinding(MainMenuLocalizationTable, "main.load_game");
                case "Settings":
                    return new LocalizationBinding(MainMenuLocalizationTable, "main.settings");
                case "Main Menu":
                    return new LocalizationBinding(CommonLocalizationTable, "common.main_menu");
                case "Exit Game":
                    return new LocalizationBinding(MainMenuLocalizationTable, "main.quit_game");
                case "Back":
                    return new LocalizationBinding(CommonLocalizationTable, "common.back");
                case "Cancel":
                    return new LocalizationBinding(CommonLocalizationTable, "common.cancel");
                case "Apply":
                    return new LocalizationBinding(CommonLocalizationTable, "common.apply");
                case "Discard":
                    return new LocalizationBinding(CommonLocalizationTable, "common.discard");
                case "Keep":
                    return new LocalizationBinding(CommonLocalizationTable, "common.keep");
                case "Revert":
                    return new LocalizationBinding(CommonLocalizationTable, "common.revert");
                case "English":
                    return new LocalizationBinding(CommonLocalizationTable, "common.english");
                case "Italiano":
                    return new LocalizationBinding(CommonLocalizationTable, "common.italian");
                case "Language":
                    return new LocalizationBinding(CommonLocalizationTable, "common.language");
                case "Audio":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.audio.title");
                case "Game":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.title");
                case "Graphics":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.title");
                case "Display":
                    return new LocalizationBinding(CommonLocalizationTable, "common.display");
                case "Keyboard Bindings":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.keyboard.title");
                case "Controller Bindings":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.controller.title");
                case "Accessibility":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.accessibility.title");
                case "Master Volume":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.audio.master_volume.label");
                case "Music Volume":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.audio.music_volume.label");
                case "Sound Effects Volume":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.audio.sfx_volume.label");
                case "Output Device":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.audio.output_device.label");
                case "Auto Advance Dialogues":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.auto_advance.label");
                case "Auto Advance Narrative Sequences":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.narrative_auto_advance.label");
                case "Automatically advances narrative slideshow panels after their reading delay.":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.narrative_auto_advance.help");
                case "Dialogue Text Speed":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.dialogue_text_speed.label");
                case "Changes how quickly dialogue text is revealed.":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.dialogue_text_speed.help");
                case "Auto Advance Delay":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.auto_advance_delay.label");
                case "Changes the wait before automatic dialogue and narrative advancement.":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.auto_advance_delay.help");
                case "Fast Forward Mode":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.fast_forward_mode.label");
                case "Chooses whether fast forward affects every dialogue line or only lines already read in this save.":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.game.fast_forward_mode.help");
                case "Graphics Quality":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.quality.label");
                case "Rendering Scale":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.render_scale.label");
                case "Shadow Quality":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.shadow_quality.label");
                case "Shadows":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.shadows.label");
                case "Anisotropic Filter":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.anisotropic.label");
                case "Anti-Aliasing":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.graphics.antialiasing.label");
                case "Resolution":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.display.resolution.label");
                case "Monitor":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.display.monitor.label");
                case "Screen Mode":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.display.screen_mode.label");
                case "VSync":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.display.vsync.label");
                case "Maximum FPS":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.display.maximum_fps.label");
                case "Reset Keyboard Defaults":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.keyboard.reset_defaults.label");
                case "Cancel Current Rebind":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.bindings.cancel_current.label");
                case "Movement Control":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.controller.movement_control.label");
                case "Reset Controller Defaults":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.controller.reset_defaults.label");
                case "Text Size":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.accessibility.text_size.label");
                case "High Contrast":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.accessibility.high_contrast.label");
                case "Reduce Motion":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.accessibility.reduce_motion.label");
                case "Subtitles":
                    return new LocalizationBinding(SettingsLocalizationTable, "settings.accessibility.subtitles.label");
            }

            return default;
        }

        private void RefreshMainButtonState()
        {
            if (activeView.loadGameButton != null)
            {
                activeView.loadGameButton.interactable = HasAnySaveSlot();
            }
        }

        private void RefreshSaveSlots()
        {
            for (int i = 0; i < saveSlots.Length; i++)
            {
                GameSaveMetadata metadata = GameSaveManager.GetMetadata(i);
                if (metadata == null || !metadata.exists)
                {
                    saveSlots[i] = new SaveSlotInfo { exists = false, slotIndex = i };
                    continue;
                }

                saveSlots[i] = new SaveSlotInfo
                {
                    exists = true,
                    canLoad = metadata.CanLoad,
                    loadStatus = metadata.loadStatus,
                    slotIndex = i,
                    location = metadata.location,
                    sceneName = metadata.sceneName,
                    savedAtUtcTicks = metadata.savedAtUtcTicks,
                    progressPercent = metadata.progressPercent,
                    playtimeSeconds = metadata.playtimeSeconds
                };
            }
        }

        private bool HasAnySaveSlot()
        {
            for (int i = 0; i < saveSlots.Length; i++)
            {
                if (saveSlots[i] != null && saveSlots[i].exists)
                {
                    return true;
                }
            }

            return false;
        }

        private void RefreshLoadGameSlots()
        {
            if (activeView == null || activeView.saveSlots == null)
            {
                return;
            }

            for (int i = 0; i < SaveSlotCount && i < activeView.saveSlots.Length; i++)
            {
                MainMenuSaveSlotView slotView = activeView.saveSlots[i];
                if (slotView == null)
                {
                    continue;
                }

                SaveSlotInfo slot = saveSlots[i];
                bool hasSave = slot != null && slot.exists;
                if (slotView.button != null)
                {
                    slotView.button.interactable = slot != null && slot.canLoad;
                }

                if (slotView.labelText != null)
                {
                    slotView.labelText.text = hasSave
                        ? FormatSaveSlot(slot)
                        : Localize("Slot " + (i + 1) + " - Empty", "Slot " + (i + 1) + " - Vuoto");
                }
            }
        }

        private Button GetFirstInteractableSaveSlotButton()
        {
            if (activeView.saveSlots == null)
            {
                return null;
            }

            for (int i = 0; i < activeView.saveSlots.Length; i++)
            {
                Button button = activeView.saveSlots[i] != null ? activeView.saveSlots[i].button : null;
                if (button != null && button.interactable)
                {
                    return button;
                }
            }

            return null;
        }

        private string FormatSaveSlot(SaveSlotInfo slot)
        {
            if (!slot.canLoad)
            {
                string reason = slot.loadStatus == GameSaveLoadStatus.UnsupportedVersion
                    ? Localize("Incompatible version", "Versione incompatibile")
                    : slot.loadStatus == GameSaveLoadStatus.ReadError
                        ? Localize("Read error", "Errore di lettura")
                        : Localize("Corrupt save", "Salvataggio danneggiato");
                return "Slot " + (slot.slotIndex + 1) + " - " + reason;
            }
            DateTime savedAt = slot.savedAtUtcTicks > 0 ? new DateTime(slot.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime() : DateTime.Now;
            string timestamp = savedAt.ToString("yyyy-MM-dd HH:mm");
            string location = string.IsNullOrEmpty(slot.location) ? defaultLocationName : slot.location;
            int progress = Mathf.Clamp(slot.progressPercent, 0, 100);
            string label = "Slot " + (slot.slotIndex + 1) + " - " + location + Environment.NewLine +
                   Localize("Progress", "Progresso") + " " + progress + "% - " +
                   FormatPlaytime(slot.playtimeSeconds) + " - " + timestamp;
            return slot.loadStatus == GameSaveLoadStatus.RecoveredBackup
                ? label + Environment.NewLine + Localize("Recovered from backup", "Recuperato dal backup")
                : label;
        }

        private string FormatPlaytime(double playtimeSeconds)
        {
            int totalMinutes = Mathf.Max(0, Mathf.FloorToInt((float)playtimeSeconds / 60f));
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;
            return Localize("Playtime", "Tempo giocato") + " " + hours + "h " + minutes + "m";
        }

        private static bool IsAccentColor(Color color)
        {
            return color.r > 0.75f && color.g > 0.55f && color.b < 0.5f;
        }

        private void HideAllPanels()
        {
            ShowGroup(activeView.mainGroup, false);
            ShowGroup(activeView.loadGameGroup, false);
            sharedSettingsController?.Hide();
            ShowGroup(activeView.confirmationGroup, false);
            ShowGroup(activeView.rootGroup, false);
        }

        private void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.AddListener(PlayUiSubmit);
            if (action != null)
            {
                button.onClick.AddListener(action);
            }

            EnsureButtonHoverFeedback(button);
        }

        private void BindSlider(Slider slider, UnityEngine.Events.UnityAction<float> action)
        {
            if (slider != null && action != null)
            {
                slider.onValueChanged.AddListener(action);
                EnsureSelectableHoverFeedback(slider);
            }
        }


        private void EnsureButtonHoverFeedback(Button button)
        {
            EnsureSelectableHoverFeedback(button);
        }

        private void EnsureSelectableHoverFeedback(Selectable selectable)
        {
            if (selectable == null)
            {
                return;
            }

            EventTrigger trigger = selectable.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = selectable.gameObject.AddComponent<EventTrigger>();
            }

            AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => PlayUiHover());
            AddEventTrigger(trigger, EventTriggerType.Select, _ => PlayUiHover());
        }

        private void AddEventTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> action)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }


        private void RegisterSceneTextStyles(PauseMenuView view)
        {
            Text[] texts = view.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    textStyleBindings.Add(new TextStyleBinding(texts[i], texts[i].fontSize, texts[i].color));
                }
            }
        }

        private void ShowGroup(CanvasGroup group, bool visible)
        {
            if (panelTransitions != null)
            {
                panelTransitions.SetVisible(group, visible);
                return;
            }

            PanelTransitionCoordinator.SetVisibleImmediate(group, visible);
        }

        private void SelectSelectable(Selectable selectable)
        {
            selectionRequestVersion++;
            if (selectable == null)
            {
                return;
            }

            if (CanSelect(selectable))
            {
                EventSystem.current.SetSelectedGameObject(
                    selectable.gameObject);
                return;
            }

            StartCoroutine(SelectWhenReady(
                selectable,
                selectionRequestVersion));
        }

        private IEnumerator SelectWhenReady(
            Selectable selectable,
            int requestVersion)
        {
            while (requestVersion == selectionRequestVersion &&
                selectable != null)
            {
                if (CanSelect(selectable))
                {
                    EventSystem.current.SetSelectedGameObject(
                        selectable.gameObject);
                    yield break;
                }

                yield return null;
            }
        }

        private static bool CanSelect(Selectable selectable)
        {
            return selectable != null &&
                EventSystem.current != null &&
                selectable.gameObject.activeInHierarchy &&
                selectable.IsInteractable();
        }

        private Text GetButtonLabel(Button button)
        {
            return button != null ? button.GetComponentInChildren<Text>(true) : null;
        }

        private void SetText(Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }


        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                InputSystemUIInputModule currentInputModule = EventSystem.current.GetComponent<InputSystemUIInputModule>();
                if (currentInputModule != null)
                {
                    currentInputModule.AssignDefaultActions();
                }

                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void ConfigureUiAudioService()
        {
            UIAudioService.Configure(uiAudioProfile, audioMixer);
        }

        private void PlayUiSubmit()
        {
            UIAudioService.Play(UISound.Submit);
        }

        private void PlayUiBack()
        {
            UIAudioService.Play(UISound.Back);
        }

        private void PlayUiHover()
        {
            UIAudioService.Play(UISound.Hover);
        }

        private void PlayUiError()
        {
            UIAudioService.Play(UISound.Error);
        }


        private enum PausePanel
        {
            Main,
            LoadGame,
            SettingsHub,
            SettingsPage
        }

        private enum PauseMenuLanguage
        {
            English,
            Italian
        }


        private sealed class SaveSlotInfo
        {
            public bool exists;
            public bool canLoad;
            public GameSaveLoadStatus loadStatus;
            public int slotIndex;
            public string location;
            public string sceneName;
            public long savedAtUtcTicks;
            public int progressPercent;
            public double playtimeSeconds;
        }


        private sealed class TextStyleBinding
        {
            public readonly Text text;
            public readonly int baseFontSize;
            public readonly Color baseColor;

            public TextStyleBinding(Text text, int baseFontSize, Color baseColor)
            {
                this.text = text;
                this.baseFontSize = baseFontSize;
                this.baseColor = baseColor;
            }
        }


        private readonly struct LocalizationBinding
        {
            public readonly string tableName;
            public readonly string entryKey;

            public LocalizationBinding(string tableName, string entryKey)
            {
                this.tableName = tableName;
                this.entryKey = entryKey;
            }
        }

    }
}
