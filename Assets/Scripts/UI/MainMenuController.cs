using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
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
    internal static class MainMenuStartup
    {
        private const string MainMenuSceneName = "MainMenu";
        private static bool bootstrapped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetBootstrapState()
        {
            bootstrapped = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateMainMenu()
        {
            if (bootstrapped)
            {
                return;
            }

            if (!string.Equals(SceneManager.GetActiveScene().name, MainMenuSceneName, StringComparison.Ordinal))
            {
                return;
            }

            if (UnityEngine.Object.FindFirstObjectByType<MainMenuController>() != null)
            {
                bootstrapped = true;
                return;
            }

            bootstrapped = true;
            new GameObject("Main Menu").AddComponent<MainMenuController>();
        }
    }

    public sealed class MainMenuController : MonoBehaviour
    {
        private const string LanguagePreferenceKey = "divinium.language";
        private const string EnglishCode = "en";
        private const string ItalianCode = "it";
        private const string MainMenuLocalizationTable = "UI_MainMenu";
        private const string CommonLocalizationTable = "UI_Common";
        private const string SettingsLocalizationTable = "UI_Settings";
        private const string CreditsLocalizationTable = "UI_Credits";
        private const int SaveSlotCount = GameSaveManager.SaveSlotCount;


        private static readonly Dictionary<string, LocalizationBinding> LocalizationBindings = BuildLocalizationBindings();

        [Header("Menu Events")]
        [SerializeField] private UnityEvent newGameRequested = new UnityEvent();
        [SerializeField] private UnityEvent loadGameRequested = new UnityEvent();
        [SerializeField] private UnityEvent exitGameRequested = new UnityEvent();

        [Header("Scene Flow")]
        [SerializeField] private string newGameSceneName = "";
        [SerializeField] private string newGameArrivalId = "";
        [SerializeField] private string loadGameSceneName = "";
        [SerializeField] private string defaultLocationName = "Prologue";

        [Header("Scene Driven UI")]
        [SerializeField] private MainMenuView sceneView;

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

        [Header("Menu Music")]
        [SerializeField] private AudioSource menuMusicSource;
        [SerializeField] private AudioClip menuMusicClip;
        [SerializeField] private AudioMixerGroup menuMusicMixerGroup;
        [SerializeField] private string menuMusicMixerGroupName = "Music";
        [SerializeField] private bool playMenuMusicOnAwake = true;
        [SerializeField] private bool stopMenuMusicWhenLeavingMenu = true;
        [SerializeField, Range(0f, 1f)] private float menuMusicVolume = 1f;
        [SerializeField, Min(0f)] private float menuMusicFadeInDuration = 1f;
        [SerializeField, Min(0f)] private float menuMusicFadeOutDuration = 0.35f;

        private readonly Color paleTextColor = new Color(0.92f, 0.9f, 0.84f, 1f);

        private readonly List<LocalizedLabel> localizedLabels = new List<LocalizedLabel>();
        private readonly List<TextStyleBinding> textStyleBindings = new List<TextStyleBinding>();
        private readonly SaveSlotInfo[] saveSlots = new SaveSlotInfo[SaveSlotCount];

        private MainMenuView activeView;
        private PanelTransitionCoordinator panelTransitions;
        private CanvasGroup splashGroup;
        private CanvasGroup menuGroup;
        private CanvasGroup loadGameGroup;
        private CanvasGroup creditsGroup;
        private CanvasGroup confirmationDialogGroup;

        private Text splashPromptText;
        private Text continueLabel;
        private Text newGameLabel;
        private Text loadGameLabel;
        private Text settingsLabel;
        private Text creditsLabel;
        private Text exitGameLabel;
        private Text versionLabel;
        private Text statusText;
        private Text loadGameTitleText;
        private Text loadGameBackLabel;
        private Text[] saveSlotLabelTexts;
        private Text creditsTitleText;
        private Text creditsBodyText;
        private Text creditsBackLabel;
        private Text confirmationTitleText;
        private Text confirmationBodyText;
        private Text confirmationConfirmLabel;
        private Text confirmationCancelLabel;

        private Button continueButton;
        private Button newGameButton;
        private Button loadGameButton;
        private Button settingsButton;
        private Button creditsButton;
        private Button exitGameButton;
        private Button loadGameBackButton;
        private Button creditsBackButton;
        private Button confirmationConfirmButton;
        private Button confirmationCancelButton;
        private Button[] saveSlotButtons;

        private MainMenuLanguage language;
        private TextToken? activeStatusToken;
        private Action pendingConfirmationAction;
        private CanvasGroup confirmationReturnGroup;
        private Selectable confirmationReturnSelection;
        private Coroutine menuMusicFadeRoutine;
        private SaveSlotMenuMode saveSlotMenuMode = SaveSlotMenuMode.LoadGame;
        private SettingsMenuController sharedSettingsController;
        private int pendingNewGameSlotIndex = -1;
        private bool hasEnteredMainMenu;
        private bool isSyncingUnityLocale;
        private bool localizationWarningLogged;
        private int selectionRequestVersion;

        public UnityEvent NewGameRequested => newGameRequested;
        public UnityEvent LoadGameRequested => loadGameRequested;
        public UnityEvent ExitGameRequested => exitGameRequested;

        private enum MainMenuLanguage
        {
            English,
            Italian
        }

        private enum SaveSlotMenuMode
        {
            LoadGame,
            NewGame
        }

        private enum TextToken
        {
            PressAnyButton,
            NewGame,
            LoadGame,
            Settings,
            ExitGame,
            StartingNewGame,
            ContinuingGame,
            LoadingGame,
            SaveUnavailable,
            SaveWriteFailed,
            NewGameCreated,
            QuittingGame,
            SettingsApplied,
            ChangesDiscarded,
            ListeningForBinding,
            BindingConflict,
            BindingCanceled,
            BindingReset
        }

        private static Dictionary<string, LocalizationBinding> BuildLocalizationBindings()
        {
            var bindings = new Dictionary<string, LocalizationBinding>(StringComparer.Ordinal);

            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.press_any_button", "Press Any Button");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.continue", "Continue");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.new_game", "New Game");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.load_game", "Load Game");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.settings", "Settings");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.credits", "Credits");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.quit_game", "Exit Game");
            AddLocalizationBinding(bindings, MainMenuLocalizationTable, "main.quit_game", "Quit Game");

            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.apply", "Apply");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.back", "Back");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.cancel", "Cancel");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.discard", "Discard");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.keep", "Keep");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.revert", "Revert");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.reset", "Reset");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.rebind", "Rebind");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.start", "Start");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.overwrite", "Overwrite");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.exit", "Exit");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.progress", "Progress");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.playtime", "Playtime");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.language", "Language");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.english", "English");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.italian", "Italiano");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.on", "On");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.off", "Off");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.default", "Default");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.system_default", "System Default");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.main_display", "Main Display");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.display", "Display");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.exclusive_fullscreen", "Exclusive Fullscreen");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.fullscreen_window", "Fullscreen Window");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.maximized_window", "Maximized Window");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.windowed", "Windowed");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.unlimited", "Unlimited");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.unassigned", "Unassigned");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.unsaved_changes", "Unsaved changes");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.unsaved_changes_title", "Unsaved Changes");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.low", "Low");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.medium", "Medium");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.high", "High");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.ultra", "Ultra");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.small", "Small");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.normal", "Normal");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.large", "Large");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.dialog.new_game.title", "Start New Game");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.dialog.new_game.body", "A save slot will be used for this new game. Continue?");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.dialog.overwrite_save.title", "Overwrite Save Slot");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.dialog.overwrite_save.body", "This save slot already contains progress. Starting a new game will overwrite it.");
            AddLocalizationBinding(bindings, CommonLocalizationTable, "common.dialog.exit.body", "Are you sure you want to quit?");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.title", "Audio");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.title", "Game");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.title", "Graphics");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.keyboard.title", "Keyboard Bindings");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.title", "Controller Bindings");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.title", "Accessibility");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.help", "Adjust overall loudness, music, effects, and the preferred audio output target.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.help", "Change player-facing gameplay preferences.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.help", "Tune visual quality, render scale, shadows, anisotropic filtering, and anti-aliasing.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.help", "Adjust resolution, monitor, screen mode, VSync, and maximum frame rate.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.keyboard.help", "Select a command and press a new keyboard or mouse input.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.help", "Select a command and press a new controller input.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.help", "Adjust readability, motion, contrast, and subtitle preferences.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.help.apply", "Saves and applies the settings on this page.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.help.back", "Returns to the settings hub. If there are unsaved changes, you will be asked what to do.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.master_volume.label", "Master Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.master_volume.help", "Controls the global game volume.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.music_volume.label", "Music Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.music_volume.help", "Controls music volume through the music mixer bus.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.sfx_volume.label", "Sound Effects Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.sfx_volume.help", "Controls gameplay sound effects through the SFX mixer bus.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_volume.label", "UI Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_volume.help", "Controls the overall volume of interface sounds.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.output_device.label", "Output Device");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.output_device.help", "Selects the preferred output device. On Linux, the PulseAudio/PipeWire backend applies the device when available.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance.label", "Auto Advance Dialogues");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance.help", "When enabled, dialogue lines can advance automatically without a confirm input.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.narrative_auto_advance.label", "Auto Advance Narrative Sequences");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.narrative_auto_advance.help", "Automatically advances narrative slideshow panels after their reading delay.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.dialogue_text_speed.label", "Dialogue Text Speed");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.dialogue_text_speed.help", "Changes how quickly dialogue text is revealed.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance_delay.label", "Auto Advance Delay");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance_delay.help", "Changes the wait before automatic dialogue and narrative advancement.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.fast_forward_mode.label", "Fast Forward Mode");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.fast_forward_mode.help", "Chooses whether fast forward affects every dialogue line or only lines already read in this save.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.quality.label", "Graphics Quality");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.quality.help", "Changes Unity's active quality preset.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.render_scale.label", "Rendering Scale");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.render_scale.help", "Scales the internal render resolution. Lower values improve performance, higher values improve sharpness.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.shadow_quality.label", "Shadow Quality");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.shadow_quality.help", "Changes shadow map quality.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.shadows.label", "Shadows");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.shadows.help", "Enables or disables shadow rendering where the active render pipeline allows it.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.anisotropic.label", "Anisotropic Filter");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.anisotropic.help", "Improves texture clarity at grazing angles.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.antialiasing.label", "Anti-Aliasing");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.graphics.antialiasing.help", "Smooths jagged edges using MSAA when supported.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.resolution.label", "Resolution");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.resolution.help", "Selects the output resolution.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.monitor.label", "Monitor");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.monitor.help", "Moves the game window to the selected monitor where supported.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.screen_mode.label", "Screen Mode");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.screen_mode.help", "Selects fullscreen, borderless fullscreen, maximized, or windowed mode.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.vsync.label", "VSync");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.vsync.help", "Synchronizes frames to the display refresh rate.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.maximum_fps.label", "Maximum FPS");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.display.maximum_fps.help", "Caps the maximum frame rate when VSync is disabled.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.keyboard.reset_defaults.label", "Reset Keyboard Defaults");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.keyboard.reset_defaults.help", "Restores all keyboard and mouse bindings to their defaults.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.bindings.cancel_current.label", "Cancel Current Rebind");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.bindings.cancel_current.help", "Cancels the current listening state without changing a binding.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.movement_control.label", "Movement Control");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.movement_control.help", "Selects the controller input used for movement.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.reset_defaults.label", "Reset Controller Defaults");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.reset_defaults.help", "Restores all controller bindings to their defaults.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.text_size.label", "Text Size");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.text_size.help", "Changes the size of menu text.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.high_contrast.label", "High Contrast");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.high_contrast.help", "Uses brighter menu text for readability.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.reduce_motion.label", "Reduce Motion");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.reduce_motion.help", "Reduces interface transitions, combat motion, loading animation, and camera shake.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.subtitles.label", "Subtitles");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.subtitles.help", "Enables optional subtitles when voiced dialogue or cinematics provide them.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_up.label", "Move Up");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_down.label", "Move Down");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_left.label", "Move Left");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_right.label", "Move Right");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.pause.label", "Pause Menu");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.game_menu.label", "Game Menu");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.attack.label", "Attack");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.interact.label", "Interact");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.sprint.label", "Sprint");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.previous.label", "Previous");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.next.label", "Next");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_up.help", "Changes the key used to move forward.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_down.help", "Changes the key used to move backward.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_left.help", "Changes the key used to move left.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_right.help", "Changes the key used to move right.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.pause.help", "Changes the key used to open or close the pause menu.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.game_menu.help", "Changes the key used to open the game menu.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.attack.help", "Changes the input used to attack.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.interact.help", "Changes the key used to interact.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.sprint.help", "Changes the key used to sprint.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.previous.help", "Changes the key used for the previous item or tab.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.next.help", "Changes the key used for the next item or tab.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.pause.help", "Changes the controller button used to open or close the pause menu.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.game_menu.help", "Changes the controller button used to open the game menu.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.attack.help", "Changes the controller button used to attack.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.interact.help", "Changes the controller button used to interact.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.sprint.help", "Changes the controller button used to sprint.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.previous.help", "Changes the controller button used for the previous item or tab.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.next.help", "Changes the controller button used for the next item or tab.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.dialog.display.title", "Confirm Display Settings");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.dialog.unsaved.body", "You changed settings without applying them. What do you want to do?");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.help.display_reverted", "Display settings reverted.");

            return bindings;
        }

        private static void AddLocalizationBinding(Dictionary<string, LocalizationBinding> bindings, string tableName, string entryKey, string english)
        {
            bindings[english] = new LocalizationBinding(tableName, entryKey);
        }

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
            ConfigureUiAudioService();
            RefreshSaveSlots();

            EnsureEventSystem();
            BuildInterface();
            UpdateLocalizedText();
            ShowGroup(splashGroup, true);
            ShowGroup(menuGroup, false);
            HideSettingsPanels();
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, false);
            ShowGroup(confirmationDialogGroup, false);
            RefreshMainMenuState();
            DiviniumShardana.Gameplay.GameplayTimeCoordinator.SetBaseTimeScale(0f);
            if (playMenuMusicOnAwake)
            {
                StartMenuMusic();
            }
        }

        private void OnEnable()
        {
            CursorStateCoordinator.RequestVisible(this);
        }

        private void OnDisable()
        {
            CursorStateCoordinator.Release(this);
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
            sharedSettingsController?.Tick();

            bool enteredMainMenuThisFrame = false;
            if (!hasEnteredMainMenu && AnyButtonWasPressed())
            {
                ShowMainMenu();
                enteredMainMenuThisFrame = true;
            }

            if (!hasEnteredMainMenu && splashPromptText != null)
            {
                if (sharedSettingsController == null || !sharedSettingsController.ReduceMotion)
                {
                    float pulse = (Mathf.Sin(Time.unscaledTime * 3f) + 1f) * 0.5f;
                    Color color = paleTextColor;
                    color.a = Mathf.Lerp(0.35f, 1f, pulse);
                    splashPromptText.color = color;
                }
                else
                {
                    splashPromptText.color = paleTextColor;
                }
            }

            if (hasEnteredMainMenu && !enteredMainMenuThisFrame &&
                BackButtonWasPressed())
            {
                UIInputHints.ConsumeBackInput();
                HandleBackPressed();
            }
        }

        private void BuildInterface()
        {
            ClearInterfaceState();

            if (TryBindSceneView())
            {
                return;
            }

            Debug.LogError("MainMenuController requires a configured scene-driven MainMenuView.");
            enabled = false;
        }

        private void ClearInterfaceState()
        {
            localizedLabels.Clear();
            textStyleBindings.Clear();
        }

        private bool TryBindSceneView()
        {
            MainMenuView view = sceneView != null ? sceneView : GetComponentInChildren<MainMenuView>(true);
            if (view == null || !view.HasCoreReferences())
            {
                return false;
            }

            sceneView = view;
            BindSceneView(view);
            InitializeSharedSettingsController(view);
            WireSceneView(view);
            return true;
        }

        private void BindSceneView(MainMenuView view)
        {
            activeView = view;
            splashGroup = view.splashGroup;
            menuGroup = view.mainMenuGroup;
            loadGameGroup = view.loadGameGroup;
            creditsGroup = view.creditsGroup;
            confirmationDialogGroup = view.confirmationDialogGroup;

            splashPromptText = view.splashPromptText;
            continueButton = view.continueButton;
            newGameButton = view.newGameButton;
            loadGameButton = view.loadGameButton;
            settingsButton = view.settingsButton;
            creditsButton = view.creditsButton;
            exitGameButton = view.exitGameButton;
            statusText = view.statusText;
            versionLabel = view.versionLabel;

            continueLabel = GetButtonLabel(continueButton);
            newGameLabel = GetButtonLabel(newGameButton);
            loadGameLabel = GetButtonLabel(loadGameButton);
            settingsLabel = GetButtonLabel(settingsButton);
            creditsLabel = GetButtonLabel(creditsButton);
            exitGameLabel = GetButtonLabel(exitGameButton);

            loadGameTitleText = view.loadGameTitleText;
            loadGameBackButton = view.loadGameBackButton;
            loadGameBackLabel = GetButtonLabel(loadGameBackButton);
            saveSlotButtons = GetSaveSlotButtons(view.saveSlots);
            saveSlotLabelTexts = GetSaveSlotLabels(view.saveSlots);

            creditsTitleText = view.creditsTitleText;
            creditsBodyText = view.creditsBodyText;
            creditsBackButton = view.creditsBackButton;
            creditsBackLabel = GetButtonLabel(creditsBackButton);

            confirmationTitleText = view.confirmationTitleText;
            confirmationBodyText = view.confirmationBodyText;
            confirmationConfirmLabel = view.confirmationConfirmLabel != null ? view.confirmationConfirmLabel : GetButtonLabel(view.confirmationConfirmButton);
            confirmationCancelLabel = view.confirmationCancelLabel != null ? view.confirmationCancelLabel : GetButtonLabel(view.confirmationCancelButton);
            confirmationConfirmButton = view.confirmationConfirmButton;
            confirmationCancelButton = view.confirmationCancelButton;

            RegisterSceneLocalizedTexts(view);
            RegisterSceneTextStyles(view);
        }


        private void WireSceneView(MainMenuView view)
        {
            BindButton(continueButton, ContinueGame);
            BindButton(newGameButton, StartNewGame);
            BindButton(loadGameButton, ShowLoadGameMenu);
            BindButton(settingsButton, ShowSettingsMenu);
            BindButton(creditsButton, ShowCreditsMenu);
            BindButton(exitGameButton, RequestExitGame);

            if (saveSlotButtons != null)
            {
                for (int i = 0; i < saveSlotButtons.Length; i++)
                {
                    int slotIndex = i;
                    BindButton(saveSlotButtons[i], () => HandleSaveSlotSelected(slotIndex));
                }
            }

            BindButton(loadGameBackButton, ReturnFromLoadGame);
            BindButton(creditsBackButton, ReturnFromCredits);
            BindButton(confirmationConfirmButton, ConfirmDialogAction);
            BindButton(confirmationCancelButton, CancelConfirmationDialog);
        }

        private void InitializeSharedSettingsController(MainMenuView view)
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
                isItalian = () => language == MainMenuLanguage.Italian,
                setItalian = italian => SetLanguage(italian ? MainMenuLanguage.Italian : MainMenuLanguage.English),
                localize = Localize,
                bindButton = BindButton,
                bindSlider = BindSlider,
                showGroup = ShowGroup,
                select = SelectSelectable,
                close = ReturnToMainMenu,
                playBack = PlayUiBack,
                playError = PlayUiError,
                setStatus = SetSharedSettingsStatus,
                applyAccessibility = ApplySharedAccessibility
            });
        }

        private void SetSharedSettingsStatus(string english, string italian)
        {
            switch (english)
            {
                case "Settings applied.":
                    SetStatus(TextToken.SettingsApplied);
                    break;
                case "Changes discarded.":
                    SetStatus(TextToken.ChangesDiscarded);
                    break;
                case "Press an input...":
                    SetStatus(TextToken.ListeningForBinding);
                    break;
                case "Binding conflict.":
                    SetStatus(TextToken.BindingConflict);
                    break;
                case "Binding canceled.":
                    SetStatus(TextToken.BindingCanceled);
                    break;
                case "Bindings reset.":
                    SetStatus(TextToken.BindingReset);
                    break;
                default:
                    activeStatusToken = null;
                    SetText(statusText, Localize(english, italian));
                    break;
            }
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


        private void BindButton(Button button, UnityAction action)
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

        private void BindSlider(Slider slider, UnityAction<float> action)
        {
            if (slider != null && action != null)
            {
                slider.onValueChanged.AddListener(action);
            }
        }

        private void EnsureButtonHoverFeedback(Button button)
        {
            EventTrigger trigger = button.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = button.gameObject.AddComponent<EventTrigger>();
            }

            AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => PlayUiHover());
            AddEventTrigger(trigger, EventTriggerType.Select, _ => PlayUiHover());
        }

        private void RegisterSceneLocalizedTexts(MainMenuView view)
        {
            MainMenuLocalizedText[] bindings = view.GetComponentsInChildren<MainMenuLocalizedText>(true);
            for (int i = 0; i < bindings.Length; i++)
            {
                MainMenuLocalizedText binding = bindings[i];
                if (binding != null && binding.TargetText != null)
                {
                    RegisterLocalizedLabel(binding.TargetText, binding.English, binding.Italian, binding.TableName, binding.EntryKey);
                }
            }
        }

        private void RegisterSceneTextStyles(MainMenuView view)
        {
            Text[] texts = view.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text != null)
                {
                    textStyleBindings.Add(new TextStyleBinding(text, text.fontSize, text.color));
                }
            }
        }



        private static Text GetButtonLabel(Button button)
        {
            return button != null ? button.GetComponentInChildren<Text>(true) : null;
        }

        private static Button[] GetSaveSlotButtons(MainMenuSaveSlotView[] slots)
        {
            if (slots == null)
            {
                return Array.Empty<Button>();
            }

            Button[] buttons = new Button[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                buttons[i] = slots[i]?.button;
            }
            return buttons;
        }

        private static Text[] GetSaveSlotLabels(MainMenuSaveSlotView[] slots)
        {
            if (slots == null)
            {
                return Array.Empty<Text>();
            }

            Text[] labels = new Text[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                labels[i] = slots[i]?.labelText;
            }
            return labels;
        }

        private void ShowMainMenu()
        {
            hasEnteredMainMenu = true;
            ShowGroup(splashGroup, false);
            HideSettingsPanels();
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, false);
            ShowGroup(confirmationDialogGroup, false);
            ShowGroup(menuGroup, true);
            RefreshMainMenuState();
            SelectSelectable(newGameButton);
        }

        private void RefreshMainMenuState()
        {
            RefreshSaveSlots();
            bool hasSave = HasAnySaveSlot();

            if (continueButton != null)
            {
                continueButton.interactable = GetLatestSaveSlotIndex() >= 0;
            }

            if (loadGameButton != null)
            {
                loadGameButton.interactable = hasSave;
            }
        }

        private void ShowSettingsMenu()
        {
            ClearStatus();
            ShowGroup(menuGroup, false);
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, false);
            if (sharedSettingsController != null)
            {
                sharedSettingsController.Open();
                return;
            }

            Debug.LogError("The shared settings controller is not available.");
            ShowGroup(menuGroup, true);
        }

        private void ShowLoadGameMenu()
        {
            saveSlotMenuMode = SaveSlotMenuMode.LoadGame;
            RefreshSaveSlots();
            RefreshLoadGameSlots();
            ShowGroup(menuGroup, false);
            HideSettingsPanels();
            ShowGroup(creditsGroup, false);
            ShowGroup(loadGameGroup, true);
            SelectSelectable(
                GetFirstInteractableSaveSlotButton() ?? loadGameBackButton);
        }

        private void ReturnFromLoadGame()
        {
            PlayUiBack();
            ShowMainMenu();
            SelectSelectable(saveSlotMenuMode == SaveSlotMenuMode.NewGame ? newGameButton : loadGameButton);
        }

        private void ShowCreditsMenu()
        {
            ShowGroup(menuGroup, false);
            HideSettingsPanels();
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, true);
            SelectSelectable(creditsBackButton);
        }

        private void ReturnFromCredits()
        {
            PlayUiBack();
            ShowMainMenu();
            SelectSelectable(creditsButton);
        }

        private void HideSettingsPanels()
        {
            sharedSettingsController?.Hide();
        }

        private void ReturnToMainMenu()
        {
            ShowMainMenu();
            SelectSelectable(settingsButton);
        }

        private void StartNewGame()
        {
            RefreshSaveSlots();
            saveSlotMenuMode = SaveSlotMenuMode.NewGame;
            RefreshLoadGameSlots();
            ShowGroup(menuGroup, false);
            HideSettingsPanels();
            ShowGroup(creditsGroup, false);
            ShowGroup(loadGameGroup, true);
            SelectSelectable(GetFirstInteractableSaveSlotButton());
        }

        private void HandleSaveSlotSelected(int slotIndex)
        {
            if (saveSlotMenuMode == SaveSlotMenuMode.NewGame)
            {
                RequestNewGameSlot(slotIndex);
                return;
            }

            LoadGameFromSlot(slotIndex);
        }

        private void RequestNewGameSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= saveSlots.Length)
            {
                SetStatus(TextToken.SaveUnavailable);
                return;
            }

            pendingNewGameSlotIndex = slotIndex;
            SaveSlotInfo slot = saveSlots[slotIndex];
            if (slot != null && slot.exists)
            {
                ShowConfirmation(
                    "Overwrite Save Slot",
                    "Sovrascrivi slot salvataggio",
                    "This save slot already contains progress. Starting a new game will overwrite it.",
                    "Questo slot contiene gi\u00e0 progressi. Avviare una nuova partita lo sovrascriver\u00e0.",
                    "Overwrite",
                    "Sovrascrivi",
                    () => StartNewGameInSlot(pendingNewGameSlotIndex),
                    loadGameGroup);
                return;
            }

            ShowConfirmation(
                "Start New Game",
                "Nuova partita",
                "A save slot will be used for this new game. Continue?",
                "Uno slot salvataggio verr\u00e0 usato per questa nuova partita. Continuare?",
                "Start",
                "Avvia",
                () => StartNewGameInSlot(pendingNewGameSlotIndex),
                loadGameGroup);
        }

        private void StartNewGameInSlot(int slotIndex)
        {
            if (!CreateOrUpdateSaveSlot(slotIndex, defaultLocationName))
            {
                SetStatus(TextToken.SaveWriteFailed);
                string message = Translate(TextToken.SaveWriteFailed);
                ShowConfirmation(
                    "Save failed", "Salvataggio non riuscito",
                    message, message, "Back", "Indietro",
                    StartNewGame, loadGameGroup);
                return;
            }
            RefreshSaveSlots();
            RefreshMainMenuState();
            SetStatus(TextToken.StartingNewGame);
            newGameRequested.Invoke();
            LaunchGameScene(
                newGameSceneName,
                slotIndex,
                LoadingTransitionStyle.NewGame);
        }

        private void ShowLoadUnavailable()
        {
            loadGameRequested.Invoke();
            SetStatus(TextToken.SaveUnavailable);
        }

        private void ContinueGame()
        {
            int slotIndex = GetLatestSaveSlotIndex();
            if (slotIndex < 0)
            {
                SetStatus(TextToken.SaveUnavailable);
                return;
            }

            SetStatus(TextToken.ContinuingGame);
            LoadGameFromSlot(slotIndex);
        }

        private void LoadGameFromSlot(int slotIndex)
        {
            RefreshSaveSlots();
            if (slotIndex < 0 || slotIndex >= saveSlots.Length || saveSlots[slotIndex] == null || !saveSlots[slotIndex].canLoad)
            {
                SetStatus(TextToken.SaveUnavailable);
                return;
            }

            GameSaveData data = GameSaveManager.Load(slotIndex);
            if (data == null)
            {
                SetStatus(TextToken.SaveUnavailable);
                return;
            }

            GameSaveManager.SetActiveSlot(slotIndex);
            SetStatus(TextToken.LoadingGame);
            loadGameRequested.Invoke();
            string sceneName = string.IsNullOrEmpty(data.sceneName) ? loadGameSceneName : data.sceneName;
            LaunchGameScene(
                sceneName,
                slotIndex,
                LoadingTransitionStyle.SavedGame);
        }

        private void RequestExitGame()
        {
            ShowConfirmation(
                "Exit Game",
                "Esci dal gioco",
                "Are you sure you want to quit?",
                "Vuoi davvero uscire dal gioco?",
                "Exit",
                "Esci",
                ExitGame,
                menuGroup,
                exitGameButton);
        }

        private void ExitGame()
        {
            SetStatus(TextToken.QuittingGame);
            exitGameRequested.Invoke();
            Time.timeScale = 1f;
            StopMenuMusic(false);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static bool IsAccentColor(Color color)
        {
            return color.r > 0.75f && color.g > 0.55f && color.b < 0.5f;
        }

        private string GetSaveDirectoryPath()
        {
            return GameSaveManager.SaveDirectoryPath;
        }

        private string GetSaveSlotPath(int slotIndex)
        {
            return GameSaveManager.GetSaveSlotPath(slotIndex);
        }

        private void RefreshSaveSlots()
        {
            for (int i = 0; i < saveSlots.Length; i++)
            {
                saveSlots[i] = LoadSaveSlot(i);
            }
        }

        private SaveSlotInfo LoadSaveSlot(int slotIndex)
        {
            GameSaveMetadata metadata = GameSaveManager.GetMetadata(slotIndex);
            if (metadata == null || !metadata.exists)
            {
                return new SaveSlotInfo { exists = false, slotIndex = slotIndex };
            }

            return new SaveSlotInfo
            {
                exists = true,
                canLoad = metadata.CanLoad,
                loadStatus = metadata.loadStatus,
                slotIndex = slotIndex,
                saveId = metadata.saveId,
                location = metadata.location,
                sceneName = metadata.sceneName,
                savedAtUtcTicks = metadata.savedAtUtcTicks,
                createdAtUtcTicks = metadata.createdAtUtcTicks,
                progressPercent = metadata.progressPercent,
                playtimeSeconds = metadata.playtimeSeconds,
                version = metadata.schemaVersion
            };
        }

        private bool CreateOrUpdateSaveSlot(int slotIndex, string location)
        {
            if (slotIndex < 0 || slotIndex >= saveSlots.Length)
            {
                return false;
            }

            string sceneName = string.IsNullOrEmpty(newGameSceneName) ? SceneManager.GetActiveScene().name : newGameSceneName;
            GameSaveData data = GameSaveManager.CreateNewGame(slotIndex, sceneName,
                string.IsNullOrEmpty(location) ? defaultLocationName : location, newGameArrivalId);
            if (data == null)
            {
                return false;
            }
            saveSlots[slotIndex] = LoadSaveSlot(slotIndex);
            SetStatus(TextToken.NewGameCreated);
            return true;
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

        private int GetLatestSaveSlotIndex()
        {
            int latestIndex = -1;
            long latestTicks = long.MinValue;
            for (int i = 0; i < saveSlots.Length; i++)
            {
                if (saveSlots[i] != null && saveSlots[i].canLoad && saveSlots[i].savedAtUtcTicks > latestTicks)
                {
                    latestTicks = saveSlots[i].savedAtUtcTicks;
                    latestIndex = i;
                }
            }

            return latestIndex;
        }

        private void RefreshLoadGameSlots()
        {
            if (saveSlotButtons == null || saveSlotLabelTexts == null)
            {
                return;
            }

            if (loadGameTitleText != null)
            {
                loadGameTitleText.text = saveSlotMenuMode == SaveSlotMenuMode.NewGame
                    ? Localize("New Game", "Nuova partita")
                    : Localize("Load Game", "Carica partita");
            }

            for (int i = 0; i < SaveSlotCount; i++)
            {
                SaveSlotInfo slot = saveSlots[i];
                bool hasSave = slot != null && slot.exists;
                bool canSelect = saveSlotMenuMode == SaveSlotMenuMode.NewGame ||
                    (slot != null && slot.canLoad);
                saveSlotButtons[i].interactable = canSelect;

                if (hasSave)
                {
                    string label = FormatSaveSlot(slot);
                    if (saveSlotMenuMode == SaveSlotMenuMode.NewGame)
                    {
                        label += Environment.NewLine + Localize("Overwrite", "Sovrascrivi");
                    }

                    saveSlotLabelTexts[i].text = label;
                }
                else
                {
                    saveSlotLabelTexts[i].text = Localize("Slot " + (i + 1) + " - Empty", "Slot " + (i + 1) + " - Vuoto");
                }
            }
        }

        private Button GetFirstInteractableSaveSlotButton()
        {
            if (saveSlotButtons == null)
            {
                return null;
            }

            for (int i = 0; i < saveSlotButtons.Length; i++)
            {
                if (saveSlotButtons[i] != null && saveSlotButtons[i].interactable)
                {
                    return saveSlotButtons[i];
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
            DateTime savedAt = new DateTime(slot.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime();
            string timestamp = savedAt.ToString("yyyy-MM-dd HH:mm");
            string location = string.IsNullOrEmpty(slot.location) ? defaultLocationName : slot.location;
            int progress = Mathf.Clamp(slot.progressPercent, 0, 100);
            string progressText = Localize("Progress", "Progresso") + " " + progress + "%";
            string playtimeText = FormatPlaytime(slot.playtimeSeconds);
            string label = Localize(
                "Slot " + (slot.slotIndex + 1) + " - " + location + Environment.NewLine + progressText + " - " + playtimeText + " - " + timestamp,
                "Slot " + (slot.slotIndex + 1) + " - " + location + Environment.NewLine + progressText + " - " + playtimeText + " - " + timestamp);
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

        private void LaunchGameScene(
            string requestedSceneName,
            int slotIndex,
            LoadingTransitionStyle transitionStyle)
        {
            GameSaveManager.SetActiveSlot(slotIndex);
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(requestedSceneName))
            {
                if (Application.CanStreamedLevelBeLoaded(requestedSceneName))
                {
                    StopMenuMusic(true);
                    LoadingScreen.LoadScene(
                        requestedSceneName,
                        transitionStyle);
                    return;
                }

                Debug.LogWarning("Scene '" + requestedSceneName + "' is not in Build Settings. Hiding menu instead.");
                StopMenuMusic(true);
                gameObject.SetActive(false);
                return;
            }

            StopMenuMusic(true);
            gameObject.SetActive(false);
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
            confirmationTitleText.text = Localize(titleEnglish, titleItalian);
            confirmationBodyText.text = Localize(bodyEnglish, bodyItalian);
            confirmationConfirmLabel.text = Localize(confirmEnglish, confirmItalian);
            confirmationCancelLabel.text = Localize("Cancel", "Annulla");
            ShowDialogReplacingPanel(confirmationDialogGroup, panelToReplace);
            SelectSelectable(confirmationCancelButton);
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

        private void ConfirmDialogAction()
        {
            Action action = pendingConfirmationAction;
            pendingConfirmationAction = null;
            confirmationReturnGroup = null;
            confirmationReturnSelection = null;
            ShowGroup(confirmationDialogGroup, false);
            action?.Invoke();
        }

        private void CancelConfirmationDialog()
        {
            PlayUiBack();
            pendingConfirmationAction = null;
            CanvasGroup returnGroup = confirmationReturnGroup;
            Selectable returnSelection = confirmationReturnSelection;
            confirmationReturnGroup = null;
            confirmationReturnSelection = null;
            ShowGroup(confirmationDialogGroup, false);
            RestoreAfterConfirmationCancel(returnGroup, returnSelection);
        }

        private void RestoreAfterConfirmationCancel(
            CanvasGroup returnGroup,
            Selectable returnSelection)
        {
            if (returnGroup == null)
            {
                SelectSelectable(returnSelection);
                return;
            }

            ShowGroup(returnGroup, true);
            if (returnSelection != null)
            {
                SelectSelectable(returnSelection);
                return;
            }

            if (returnGroup == loadGameGroup)
            {
                SelectSelectable(GetFirstInteractableSaveSlotButton() ?? loadGameBackButton);
            }
            else if (returnGroup == menuGroup)
            {
                SelectSelectable(exitGameButton);
            }
        }

        private void SetLanguage(MainMenuLanguage nextLanguage)
        {
            language = nextLanguage;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == MainMenuLanguage.Italian ? ItalianCode : EnglishCode);
            PlayerPrefs.Save();
            SyncUnityLocale(language);
            UpdateLocalizedText();
        }

        private void HandleUnityLocaleChanged(Locale locale)
        {
            if (isSyncingUnityLocale)
            {
                return;
            }

            MainMenuLanguage nextLanguage = LocaleToLanguage(locale);
            if (language == nextLanguage)
            {
                return;
            }

            language = nextLanguage;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == MainMenuLanguage.Italian ? ItalianCode : EnglishCode);
            PlayerPrefs.Save();

            if (splashPromptText != null)
            {
                UpdateLocalizedText();
            }
        }

        private void SyncUnityLocale(MainMenuLanguage targetLanguage)
        {
            Locale locale = FindUnityLocale(targetLanguage == MainMenuLanguage.Italian ? ItalianCode : EnglishCode);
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

        private MainMenuLanguage LocaleToLanguage(Locale locale)
        {
            string code = locale != null ? locale.Identifier.Code : EnglishCode;
            return code != null && code.StartsWith(ItalianCode, StringComparison.OrdinalIgnoreCase)
                ? MainMenuLanguage.Italian
                : MainMenuLanguage.English;
        }

        private void UpdateLocalizedText()
        {
            if (splashPromptText != null)
            {
                splashPromptText.text = Translate(TextToken.PressAnyButton);
            }

            foreach (LocalizedLabel label in localizedLabels)
            {
                if (label.text != null)
                {
                    label.text.text = Localize(label.tableName, label.entryKey, label.english, label.italian);
                }
            }

            if (creditsBodyText != null)
            {
                creditsBodyText.text = BuildCreditsBody();
            }

            if (activeStatusToken.HasValue)
            {
                SetText(statusText, Translate(activeStatusToken.Value));
            }

            sharedSettingsController?.RefreshLanguage();

            RefreshLoadGameSlots();
        }


        private void SetStatus(TextToken token)
        {
            activeStatusToken = token;
            SetText(statusText, Translate(token));

            if (IsErrorStatus(token))
            {
                PlayUiError();
            }
        }

        private bool IsErrorStatus(TextToken token)
        {
            return token == TextToken.SaveUnavailable || token == TextToken.SaveWriteFailed ||
                token == TextToken.BindingConflict;
        }

        private void ClearStatus()
        {
            activeStatusToken = null;
            SetText(statusText, string.Empty);
        }

        private string Translate(TextToken token)
        {
            switch (token)
            {
                case TextToken.PressAnyButton:
                    return Localize(MainMenuLocalizationTable, "main.press_any_button", "Press Any Button", "Premi un tasto");
                case TextToken.NewGame:
                    return Localize(MainMenuLocalizationTable, "main.new_game", "New Game", "Nuova partita");
                case TextToken.LoadGame:
                    return Localize(MainMenuLocalizationTable, "main.load_game", "Load Game", "Carica partita");
                case TextToken.Settings:
                    return Localize(MainMenuLocalizationTable, "main.settings", "Settings", "Impostazioni");
                case TextToken.ExitGame:
                    return Localize(MainMenuLocalizationTable, "main.quit_game", "Exit Game", "Esci dal gioco");
                case TextToken.StartingNewGame:
                    return Localize(CommonLocalizationTable, "common.status.starting_new_game", "Starting new game...", "Avvio nuova partita...");
                case TextToken.ContinuingGame:
                    return Localize(CommonLocalizationTable, "common.status.continuing_game", "Continuing game...", "Continuo la partita...");
                case TextToken.LoadingGame:
                    return Localize(CommonLocalizationTable, "common.status.loading_game", "Loading game...", "Caricamento partita...");
                case TextToken.SaveUnavailable:
                    return Localize(CommonLocalizationTable, "common.status.save_load_failed", "The save could not be loaded.", "Impossibile caricare il salvataggio.");
                case TextToken.SaveWriteFailed:
                    return Localize(CommonLocalizationTable, "common.status.save_write_failed", "The game could not be saved. The previous save has been preserved.", "Impossibile salvare la partita. Il salvataggio precedente \u00e8 stato conservato.");
                case TextToken.NewGameCreated:
                    return Localize(CommonLocalizationTable, "common.status.new_game_prepared", "New game prepared.", "Nuova partita preparata.");
                case TextToken.QuittingGame:
                    return Localize(CommonLocalizationTable, "common.status.quitting_game", "Quitting game...", "Chiusura del gioco...");
                case TextToken.SettingsApplied:
                    return Localize(CommonLocalizationTable, "common.status.settings_applied", "Settings applied.", "Impostazioni confermate.");
                case TextToken.ChangesDiscarded:
                    return Localize(CommonLocalizationTable, "common.status.changes_discarded", "Changes discarded.", "Modifiche scartate.");
                case TextToken.ListeningForBinding:
                    return Localize(CommonLocalizationTable, "common.status.listening_for_binding", "Listening for a new input...", "In ascolto del nuovo input...");
                case TextToken.BindingConflict:
                    return Localize(CommonLocalizationTable, "common.status.binding_conflict", "Input is already assigned.", "Input gi\u00e0 assegnato.");
                case TextToken.BindingCanceled:
                    return Localize(CommonLocalizationTable, "common.status.binding_canceled", "Rebind canceled.", "Riassegnazione annullata.");
                case TextToken.BindingReset:
                    return Localize(CommonLocalizationTable, "common.status.binding_reset", "Bindings reset.", "Binding ripristinati.");
            }

            if (language == MainMenuLanguage.Italian)
            {
                switch (token)
                {
                    case TextToken.PressAnyButton:
                        return "Premi un tasto";
                    case TextToken.NewGame:
                        return "Nuova partita";
                    case TextToken.LoadGame:
                        return "Carica partita";
                    case TextToken.Settings:
                        return "Impostazioni";
                    case TextToken.ExitGame:
                        return "Esci dal gioco";
                    case TextToken.StartingNewGame:
                        return "Avvio nuova partita...";
                    case TextToken.ContinuingGame:
                        return "Continuo la partita...";
                    case TextToken.LoadingGame:
                        return "Caricamento partita...";
                    case TextToken.SaveUnavailable:
                        return "Nessun sistema di salvataggio collegato.";
                    case TextToken.NewGameCreated:
                        return "Nuova partita preparata.";
                    case TextToken.QuittingGame:
                        return "Chiusura del gioco...";
                    case TextToken.SettingsApplied:
                        return "Impostazioni confermate.";
                    case TextToken.ChangesDiscarded:
                        return "Modifiche scartate.";
                    case TextToken.ListeningForBinding:
                        return "In ascolto del nuovo input...";
                    case TextToken.BindingConflict:
                        return "Input gi\u00e0 assegnato.";
                    case TextToken.BindingCanceled:
                        return "Riassegnazione annullata.";
                    case TextToken.BindingReset:
                        return "Binding ripristinati.";
                }
            }

            switch (token)
            {
                case TextToken.PressAnyButton:
                    return "Press Any Button";
                case TextToken.NewGame:
                    return "New Game";
                case TextToken.LoadGame:
                    return "Load Game";
                case TextToken.Settings:
                    return "Settings";
                case TextToken.ExitGame:
                    return "Exit Game";
                case TextToken.StartingNewGame:
                    return "Starting new game...";
                case TextToken.ContinuingGame:
                    return "Continuing game...";
                case TextToken.LoadingGame:
                    return "Loading game...";
                case TextToken.SaveUnavailable:
                    return "No save system is connected yet.";
                case TextToken.NewGameCreated:
                    return "New game prepared.";
                case TextToken.QuittingGame:
                    return "Quitting game...";
                case TextToken.SettingsApplied:
                    return "Settings applied.";
                case TextToken.ChangesDiscarded:
                    return "Changes discarded.";
                case TextToken.ListeningForBinding:
                    return "Listening for a new input...";
                case TextToken.BindingConflict:
                    return "Input is already assigned.";
                case TextToken.BindingCanceled:
                    return "Rebind canceled.";
                case TextToken.BindingReset:
                    return "Bindings reset.";
                default:
                    return string.Empty;
            }
        }

        private MainMenuLanguage LoadLanguage()
        {
            string savedLanguage = PlayerPrefs.GetString(LanguagePreferenceKey, EnglishCode);
            return savedLanguage == ItalianCode ? MainMenuLanguage.Italian : MainMenuLanguage.English;
        }


        private void AddEventTrigger(EventTrigger trigger, EventTriggerType type, UnityAction<BaseEventData> action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }

        private bool AnyButtonWasPressed()
        {
            if (Keyboard.current != null)
            {
                ReadOnlyArray<KeyControl> keys = Keyboard.current.allKeys;
                for (int i = 0; i < keys.Count; i++)
                {
                    if (keys[i].wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            if (Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame ||
                 Mouse.current.rightButton.wasPressedThisFrame ||
                 Mouse.current.middleButton.wasPressedThisFrame ||
                 Mouse.current.forwardButton.wasPressedThisFrame ||
                 Mouse.current.backButton.wasPressedThisFrame))
            {
                return true;
            }

            if (Gamepad.current != null &&
                (Gamepad.current.buttonSouth.wasPressedThisFrame ||
                 Gamepad.current.buttonNorth.wasPressedThisFrame ||
                 Gamepad.current.buttonEast.wasPressedThisFrame ||
                 Gamepad.current.buttonWest.wasPressedThisFrame ||
                 Gamepad.current.startButton.wasPressedThisFrame ||
                 Gamepad.current.selectButton.wasPressedThisFrame ||
                 Gamepad.current.leftShoulder.wasPressedThisFrame ||
                 Gamepad.current.rightShoulder.wasPressedThisFrame ||
                 Gamepad.current.leftTrigger.wasPressedThisFrame ||
                 Gamepad.current.rightTrigger.wasPressedThisFrame ||
                 Gamepad.current.leftStickButton.wasPressedThisFrame ||
                 Gamepad.current.rightStickButton.wasPressedThisFrame ||
                 Gamepad.current.dpad.up.wasPressedThisFrame ||
                 Gamepad.current.dpad.down.wasPressedThisFrame ||
                 Gamepad.current.dpad.left.wasPressedThisFrame ||
                 Gamepad.current.dpad.right.wasPressedThisFrame))
            {
                return true;
            }

            if (Joystick.current != null && Joystick.current.trigger.wasPressedThisFrame)
            {
                return true;
            }

            return Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        }

        private bool BackButtonWasPressed()
        {
            return UIInputHints.CancelPressedThisFrame;
        }

        private void HandleBackPressed()
        {
            if (pendingConfirmationAction != null)
            {
                CancelConfirmationDialog();
                return;
            }

            if (sharedSettingsController != null &&
                sharedSettingsController.IsOpen)
            {
                sharedSettingsController.HandleBack();
                return;
            }

            if (IsInteractive(loadGameGroup))
            {
                ReturnFromLoadGame();
                return;
            }

            if (IsInteractive(creditsGroup))
            {
                ReturnFromCredits();
                return;
            }

            if (IsInteractive(menuGroup))
            {
                RequestExitGame();
            }
        }

        private static bool IsInteractive(CanvasGroup group)
        {
            return group != null && group.gameObject.activeInHierarchy &&
                group.blocksRaycasts;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                var currentInputModule = EventSystem.current.GetComponent<InputSystemUIInputModule>();
                if (currentInputModule != null)
                {
                    currentInputModule.AssignDefaultActions();
                }

                return;
            }

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void ConfigureUiAudioService()
        {
            UIAudioService.Configure(uiAudioProfile, audioMixer);
        }

        private void EnsureMenuMusicSource()
        {
            AudioClip clip = menuMusicClip != null ? menuMusicClip : menuMusicSource != null ? menuMusicSource.clip : null;
            if (clip == null)
            {
                return;
            }

            if (menuMusicSource == null)
            {
                menuMusicSource = gameObject.AddComponent<AudioSource>();
            }

            menuMusicClip = clip;
            menuMusicSource.playOnAwake = false;
            menuMusicSource.loop = true;
            menuMusicSource.ignoreListenerPause = true;
            menuMusicSource.clip = clip;
            menuMusicSource.outputAudioMixerGroup = ResolveMenuMusicMixerGroup();
        }

        private AudioMixerGroup ResolveMenuMusicMixerGroup()
        {
            if (menuMusicMixerGroup != null)
            {
                return menuMusicMixerGroup;
            }

            if (audioMixer == null || string.IsNullOrEmpty(menuMusicMixerGroupName))
            {
                return null;
            }

            AudioMixerGroup[] groups = audioMixer.FindMatchingGroups(menuMusicMixerGroupName);
            if (groups != null && groups.Length > 0)
            {
                menuMusicMixerGroup = groups[0];
                return menuMusicMixerGroup;
            }

            return null;
        }

        private void StartMenuMusic()
        {
            EnsureMenuMusicSource();
            if (menuMusicSource == null || menuMusicClip == null)
            {
                return;
            }

            if (menuMusicFadeRoutine != null)
            {
                StopCoroutine(menuMusicFadeRoutine);
                menuMusicFadeRoutine = null;
            }

            if (menuMusicSource.clip != menuMusicClip)
            {
                menuMusicSource.clip = menuMusicClip;
            }

            menuMusicSource.loop = true;
            menuMusicSource.outputAudioMixerGroup = ResolveMenuMusicMixerGroup();

            if (!menuMusicSource.isPlaying)
            {
                menuMusicSource.volume = menuMusicFadeInDuration > 0f ? 0f : menuMusicVolume;
                menuMusicSource.Play();
            }

            if (Application.isPlaying && menuMusicFadeInDuration > 0f)
            {
                menuMusicFadeRoutine = StartCoroutine(FadeMenuMusicRoutine(menuMusicVolume, menuMusicFadeInDuration, false));
            }
            else
            {
                menuMusicSource.volume = menuMusicVolume;
            }
        }

        private void StopMenuMusic(bool fade)
        {
            if (!stopMenuMusicWhenLeavingMenu || menuMusicSource == null || !menuMusicSource.isPlaying)
            {
                return;
            }

            if (menuMusicFadeRoutine != null)
            {
                StopCoroutine(menuMusicFadeRoutine);
                menuMusicFadeRoutine = null;
            }

            if (Application.isPlaying && fade && menuMusicFadeOutDuration > 0f)
            {
                menuMusicFadeRoutine = StartCoroutine(FadeMenuMusicRoutine(0f, menuMusicFadeOutDuration, true));
                return;
            }

            menuMusicSource.Stop();
            menuMusicSource.volume = menuMusicVolume;
        }

        private IEnumerator FadeMenuMusicRoutine(float targetVolume, float duration, bool stopWhenComplete)
        {
            float startVolume = menuMusicSource != null ? menuMusicSource.volume : 0f;
            float elapsed = 0f;

            while (menuMusicSource != null && elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                menuMusicSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
                yield return null;
            }

            if (menuMusicSource != null)
            {
                menuMusicSource.volume = targetVolume;
                if (stopWhenComplete)
                {
                    menuMusicSource.Stop();
                    menuMusicSource.volume = menuMusicVolume;
                }
            }

            menuMusicFadeRoutine = null;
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


        private void RegisterLocalizedLabel(Text text, string english, string italian)
        {
            RegisterLocalizedLabel(text, english, italian, null, null);
        }

        private void RegisterLocalizedLabel(Text text, string english, string italian, string tableName, string entryKey)
        {
            if (text == null)
            {
                return;
            }

            localizedLabels.Add(new LocalizedLabel(text, english, italian, tableName, entryKey));
            MainMenuLocalizedText localizedText = text.GetComponent<MainMenuLocalizedText>();
            if (localizedText == null)
            {
                localizedText = text.gameObject.AddComponent<MainMenuLocalizedText>();
            }

            localizedText.Configure(text, english, italian, tableName, entryKey);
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

        private void SetText(Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }

        private void SetLayout(GameObject target, float width, float height)
        {
            var layout = target.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = target.AddComponent<LayoutElement>();
            }

            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.minHeight = height;
            layout.preferredHeight = height;
        }

        private string BuildDisplayConfirmationBody(int seconds)
        {
            string template = Localize(
                SettingsLocalizationTable,
                "settings.dialog.display_confirmation.body_countdown",
                "Keep these display settings? Reverting in {seconds} seconds.",
                "Mantenere queste impostazioni display? Ripristino tra {seconds} secondi.");

            return template.Replace("{seconds}", seconds.ToString());
        }

        private string BuildCreditsBody()
        {
            string english =
                "DIVINIUM: SHARDANA\n\n" +
                "Created by\n" +
                "Divano Studios\n\n" +
                "Game Direction\n" +
                "Ivan Carnassale\n\n" +
                "Game Design\n" +
                "Ivan Carnassale\n\n" +
                "Programming\n" +
                "Ivan Carnassale\n\n" +
                "Art Direction\n" +
                "Ivan Carnassale\n\n" +
                "Music\n" +
                "Original / AI-assisted soundtrack directed by Ivan Carnassale\n\n" +
                "Sound Effects\n" +
                "Kenney UI Audio by Kenney - CC0\n" +
                "Kenney Interface Sounds by Kenney - CC0\n\n" +
                "Writing and Worldbuilding\n" +
                "Ivan Carnassale\n\n" +
                "Localization\n" +
                "English: Ivan Carnassale\n" +
                "Italian: Ivan Carnassale\n\n" +
                "Playtesting\n" +
                "[Nome 1]\n" +
                "[Nome 2]\n" +
                "[Nome 3]\n\n" +
                "Special Thanks\n" +
                "[Nome 1]\n" +
                "[Nome 2]\n" +
                "[Nome 3]\n\n" +
                "Made with Unity\n\n" +
                "Third-party Assets and Tools\n" +
                "Unity Engine by Unity Technologies\n" +
                "Google AI Studio by Google\n" +
                "Kenney UI Audio by Kenney - Creative Commons CC0\n" +
                "Kenney Interface Sounds by Kenney - Creative Commons CC0\n\n" +
                "Geographic data\n" +
                "\u00a9 OpenStreetMap contributors - Open Database License (ODbL) 1.0\n" +
                "https://www.openstreetmap.org/copyright\n" +
                "https://opendatacommons.org/licenses/odbl/1-0/\n" +
                "Natural Earth - public domain\n" +
                "https://www.naturalearthdata.com/about/terms-of-use/\n\n" +
                "Version {version}\n" +
                "Unity {unityVersion}";

            string italian =
                "DIVINIUM: SHARDANA\n\n" +
                "Creato da\n" +
                "Divano Studios\n\n" +
                "Direzione di gioco\n" +
                "Ivan Carnassale\n\n" +
                "Design di gioco\n" +
                "Ivan Carnassale\n\n" +
                "Programmazione\n" +
                "Ivan Carnassale\n\n" +
                "Direzione artistica\n" +
                "Ivan Carnassale\n\n" +
                "Musica\n" +
                "Colonna sonora originale / assistita da AI diretta da Ivan Carnassale\n\n" +
                "Effetti sonori\n" +
                "Kenney UI Audio by Kenney - CC0\n" +
                "Kenney Interface Sounds by Kenney - CC0\n\n" +
                "Scrittura e worldbuilding\n" +
                "Ivan Carnassale\n\n" +
                "Localizzazione\n" +
                "Inglese: Ivan Carnassale\n" +
                "Italiano: Ivan Carnassale\n\n" +
                "Playtesting\n" +
                "[Nome 1]\n" +
                "[Nome 2]\n" +
                "[Nome 3]\n\n" +
                "Ringraziamenti speciali\n" +
                "[Nome 1]\n" +
                "[Nome 2]\n" +
                "[Nome 3]\n\n" +
                "Creato con Unity\n\n" +
                "Asset e strumenti di terze parti\n" +
                "Unity Engine by Unity Technologies\n" +
                "Google AI Studio by Google\n" +
                "Kenney UI Audio by Kenney - Creative Commons CC0\n" +
                "Kenney Interface Sounds by Kenney - Creative Commons CC0\n\n" +
                "Dati geografici\n" +
                "\u00a9 OpenStreetMap contributors - Open Database License (ODbL) 1.0\n" +
                "https://www.openstreetmap.org/copyright\n" +
                "https://opendatacommons.org/licenses/odbl/1-0/\n" +
                "Natural Earth - pubblico dominio\n" +
                "https://www.naturalearthdata.com/about/terms-of-use/\n\n" +
                "Versione {version}\n" +
                "Unity {unityVersion}";

            return ApplyRuntimePlaceholders(Localize(CreditsLocalizationTable, "credits.body", english, italian));
        }

        private static string ApplyRuntimePlaceholders(string text)
        {
            return text
                .Replace("{version}", Application.version)
                .Replace("{unityVersion}", Application.unityVersion);
        }

        private string Localize(string english, string italian)
        {
            return Localize(null, null, english, italian);
        }

        private string Localize(string tableName, string entryKey, string english, string italian)
        {
            if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(entryKey))
            {
                LocalizationBinding localization = GetLocalizationBinding(english);
                tableName = localization.tableName;
                entryKey = localization.entryKey;
            }

            string localized = GetUnityLocalizedString(tableName, entryKey);
            if (!string.IsNullOrEmpty(localized))
            {
                return localized;
            }

            return language == MainMenuLanguage.Italian ? italian : english;
        }

        private string GetUnityLocalizedString(string tableName, string entryKey)
        {
            if (string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(entryKey))
            {
                return null;
            }

            try
            {
                Locale locale = FindUnityLocale(language == MainMenuLanguage.Italian ? ItalianCode : EnglishCode);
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

        private static LocalizationBinding GetLocalizationBinding(string english)
        {
            return !string.IsNullOrEmpty(english) && LocalizationBindings.TryGetValue(english, out LocalizationBinding localization)
                ? localization
                : default;
        }

        private void LogLocalizationWarning(Exception exception)
        {
            if (localizationWarningLogged)
            {
                return;
            }

            localizationWarningLogged = true;
            Debug.LogWarning("Unity Localization is configured but could not provide a menu string. Falling back to built-in text. " + exception.Message);
        }



        [Serializable]
        private sealed class SaveSlotInfo
        {
            public bool exists;
            public bool canLoad;
            public GameSaveLoadStatus loadStatus;
            public int slotIndex;
            public string saveId;
            public string location;
            public string sceneName;
            public long savedAtUtcTicks;
            public long createdAtUtcTicks;
            public int progressPercent;
            public double playtimeSeconds;
            public int version;
        }


        private sealed class LocalizedLabel
        {
            public readonly Text text;
            public readonly string english;
            public readonly string italian;
            public readonly string tableName;
            public readonly string entryKey;

            public LocalizedLabel(Text text, string english, string italian, string tableName, string entryKey)
            {
                this.text = text;
                this.english = english;
                this.italian = italian;
                this.tableName = tableName;
                this.entryKey = entryKey;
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

    }
}
