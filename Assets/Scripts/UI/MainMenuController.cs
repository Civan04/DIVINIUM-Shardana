using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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

            bootstrapped = true;

            if (UnityEngine.Object.FindFirstObjectByType<MainMenuController>() != null)
            {
                return;
            }

            new GameObject("Main Menu").AddComponent<MainMenuController>();
        }
    }

    public sealed class MainMenuController : MonoBehaviour
    {
        private const string LanguagePreferenceKey = "divinium.language";
        private const string EnglishCode = "en";
        private const string ItalianCode = "it";
        private const string SettingsPrefix = "divinium.settings.";
        private const string MainMenuLocalizationTable = "UI_MainMenu";
        private const string CommonLocalizationTable = "UI_Common";
        private const string SettingsLocalizationTable = "UI_Settings";
        private const string CreditsLocalizationTable = "UI_Credits";
        private const int SaveSlotCount = GameSaveManager.SaveSlotCount;

        private static readonly string[] ShadowQualityEnglish = { "Low", "Medium", "High", "Ultra" };
        private static readonly string[] ShadowQualityItalian = { "Bassa", "Media", "Alta", "Ultra" };
        private static readonly string[] TextScaleEnglish = { "Small", "Normal", "Large" };
        private static readonly string[] TextScaleItalian = { "Piccolo", "Normale", "Grande" };
        private static readonly float[] TextScaleValues = { 0.9f, 1f, 1.15f };
        private static readonly string[] InputSensitivityEnglish = { "Low", "Normal", "High" };
        private static readonly string[] InputSensitivityItalian = { "Bassa", "Normale", "Alta" };
        private static readonly int[] ShadowMapSizes = { 512, 1024, 2048, 4096 };
        private static readonly int[] FpsValues = { -1, 30, 60, 90, 120, 144, 240 };
        private static readonly FullScreenMode[] ScreenModeValues =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.MaximizedWindow,
            FullScreenMode.Windowed
        };

        private static readonly string[] ControllerMoveOptions =
        {
            "<Gamepad>/leftStick",
            "<Gamepad>/dpad"
        };

        private static readonly string[] ControllerLookOptions =
        {
            "<Gamepad>/rightStick",
            "<Gamepad>/leftStick"
        };

        private static readonly BindingDefinition[] KeyboardBindings =
        {
            new BindingDefinition("move_up", "Move", "up", "Move Up", "Muovi su", "<Keyboard>/w", "Changes the key used to move forward.", "Cambia il tasto usato per muoversi in avanti."),
            new BindingDefinition("move_down", "Move", "down", "Move Down", "Muovi giu", "<Keyboard>/s", "Changes the key used to move backward.", "Cambia il tasto usato per muoversi indietro."),
            new BindingDefinition("move_left", "Move", "left", "Move Left", "Muovi a sinistra", "<Keyboard>/a", "Changes the key used to move left.", "Cambia il tasto usato per muoversi a sinistra."),
            new BindingDefinition("move_right", "Move", "right", "Move Right", "Muovi a destra", "<Keyboard>/d", "Changes the key used to move right.", "Cambia il tasto usato per muoversi a destra."),
            new BindingDefinition("jump", "Jump", null, "Jump", "Salta", "<Keyboard>/space", "Changes the key used to jump.", "Cambia il tasto usato per saltare."),
            new BindingDefinition("attack", "Attack", null, "Attack", "Attacca", "<Mouse>/leftButton", "Changes the input used to attack.", "Cambia il comando usato per attaccare."),
            new BindingDefinition("interact", "Interact", null, "Interact", "Interagisci", "<Keyboard>/e", "Changes the key used to interact.", "Cambia il tasto usato per interagire."),
            new BindingDefinition("sprint", "Sprint", null, "Sprint", "Scatta", "<Keyboard>/leftShift", "Changes the key used to sprint.", "Cambia il tasto usato per scattare."),
            new BindingDefinition("previous", "Previous", null, "Previous", "Precedente", "<Keyboard>/1", "Changes the key used for the previous item or tab.", "Cambia il tasto usato per elemento o scheda precedente."),
            new BindingDefinition("next", "Next", null, "Next", "Successivo", "<Keyboard>/2", "Changes the key used for the next item or tab.", "Cambia il tasto usato per elemento o scheda successiva.")
        };

        private static readonly BindingDefinition[] ControllerBindings =
        {
            new BindingDefinition("jump", "Jump", null, "Jump", "Salta", "<Gamepad>/buttonSouth", "Changes the controller button used to jump.", "Cambia il pulsante del controller usato per saltare."),
            new BindingDefinition("attack", "Attack", null, "Attack", "Attacca", "<Gamepad>/buttonWest", "Changes the controller button used to attack.", "Cambia il pulsante del controller usato per attaccare."),
            new BindingDefinition("interact", "Interact", null, "Interact", "Interagisci", "<Gamepad>/buttonNorth", "Changes the controller button used to interact.", "Cambia il pulsante del controller usato per interagire."),
            new BindingDefinition("sprint", "Sprint", null, "Sprint", "Scatta", "<Gamepad>/leftStickPress", "Changes the controller button used to sprint.", "Cambia il pulsante del controller usato per scattare."),
            new BindingDefinition("previous", "Previous", null, "Previous", "Precedente", "<Gamepad>/dpad/left", "Changes the controller button used for the previous item or tab.", "Cambia il pulsante del controller usato per elemento o scheda precedente."),
            new BindingDefinition("next", "Next", null, "Next", "Successivo", "<Gamepad>/dpad/right", "Changes the controller button used for the next item or tab.", "Cambia il pulsante del controller usato per elemento o scheda successiva.")
        };

        private static readonly Dictionary<string, LocalizationBinding> LocalizationBindings = BuildLocalizationBindings();

        [Header("Menu Events")]
        [SerializeField] private UnityEvent newGameRequested = new UnityEvent();
        [SerializeField] private UnityEvent loadGameRequested = new UnityEvent();
        [SerializeField] private UnityEvent exitGameRequested = new UnityEvent();

        [Header("Scene Flow")]
        [SerializeField] private string newGameSceneName = "";
        [SerializeField] private string loadGameSceneName = "";
        [SerializeField] private string defaultLocationName = "Prologue";

        [Header("Scene Driven UI")]
        [SerializeField] private MainMenuView sceneView;
        [SerializeField] private bool buildGeneratedInterfaceWhenViewMissing = true;

        [Header("Visual Assets")]
        [SerializeField] private Sprite logoSprite;
        [SerializeField] private Sprite backgroundSprite;

        [Header("Audio")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private string masterVolumeParameter = "MasterVolume";
        [SerializeField] private string musicVolumeParameter = "MusicVolume";
        [SerializeField] private string sfxVolumeParameter = "SfxVolume";
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip uiSubmitClip;
        [SerializeField] private AudioClip uiBackClip;
        [SerializeField] private AudioClip uiHoverClip;
        [SerializeField] private AudioClip uiErrorClip;

        private readonly Color backgroundColor = new Color(0.035f, 0.045f, 0.06f, 0.96f);
        private readonly Color panelColor = new Color(0.08f, 0.095f, 0.12f, 0.88f);
        private readonly Color rowColor = new Color(0.1f, 0.115f, 0.14f, 0.72f);
        private readonly Color goldColor = new Color(0.92f, 0.72f, 0.36f, 1f);
        private readonly Color paleTextColor = new Color(0.92f, 0.9f, 0.84f, 1f);
        private readonly Color mutedTextColor = new Color(0.62f, 0.66f, 0.68f, 1f);

        private readonly List<LocalizedLabel> localizedLabels = new List<LocalizedLabel>();
        private readonly List<TextStyleBinding> textStyleBindings = new List<TextStyleBinding>();
        private readonly Dictionary<CanvasGroup, Coroutine> groupTransitions = new Dictionary<CanvasGroup, Coroutine>();
        private readonly Dictionary<SettingsPage, CanvasGroup> pageGroups = new Dictionary<SettingsPage, CanvasGroup>();
        private readonly Dictionary<SettingsPage, Text> pageHelpTexts = new Dictionary<SettingsPage, Text>();
        private readonly Dictionary<SettingsPage, Text> pageDirtyTexts = new Dictionary<SettingsPage, Text>();
        private readonly Dictionary<SettingsPage, Selectable> pageFirstSelectables = new Dictionary<SettingsPage, Selectable>();
        private readonly Dictionary<SettingsPage, HelpCopy> pageDefaultHelp = new Dictionary<SettingsPage, HelpCopy>();
        private readonly Dictionary<SettingsPage, Button> pageApplyButtons = new Dictionary<SettingsPage, Button>();
        private readonly Dictionary<SettingsPage, Button> pageBackButtons = new Dictionary<SettingsPage, Button>();

        private readonly List<Resolution> resolutionOptions = new List<Resolution>();
        private readonly List<DisplayInfo> displayOptions = new List<DisplayInfo>();
        private readonly List<AudioOutputDeviceInfo> audioOutputDevices = new List<AudioOutputDeviceInfo>();
        private readonly SaveSlotInfo[] saveSlots = new SaveSlotInfo[SaveSlotCount];

        private MainMenuView activeView;
        private CanvasGroup splashGroup;
        private CanvasGroup menuGroup;
        private CanvasGroup settingsGroup;
        private CanvasGroup settingsHubGroup;
        private CanvasGroup loadGameGroup;
        private CanvasGroup creditsGroup;
        private CanvasGroup confirmationDialogGroup;
        private CanvasGroup unsavedDialogGroup;
        private CanvasGroup displayConfirmDialogGroup;

        private Text splashPromptText;
        private Text continueLabel;
        private Text newGameLabel;
        private Text loadGameLabel;
        private Text settingsLabel;
        private Text creditsLabel;
        private Text exitGameLabel;
        private Text versionLabel;
        private Text settingsTitleText;
        private Text englishLabel;
        private Text italianLabel;
        private Text hubBackLabel;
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
        private Text unsavedTitleText;
        private Text unsavedBodyText;
        private Text unsavedApplyLabel;
        private Text unsavedDiscardLabel;
        private Text unsavedCancelLabel;
        private Text displayConfirmTitleText;
        private Text displayConfirmBodyText;
        private Text displayConfirmKeepLabel;
        private Text displayConfirmRevertLabel;

        private Button continueButton;
        private Button newGameButton;
        private Button loadGameButton;
        private Button settingsButton;
        private Button creditsButton;
        private Button exitGameButton;
        private Button englishButton;
        private Button italianButton;
        private Button audioCategoryButton;
        private Button gameplayCategoryButton;
        private Button graphicsCategoryButton;
        private Button displayCategoryButton;
        private Button keyboardCategoryButton;
        private Button controllerCategoryButton;
        private Button accessibilityCategoryButton;
        private Button settingsHubBackButton;
        private Button loadGameBackButton;
        private Button creditsBackButton;
        private Button confirmationConfirmButton;
        private Button confirmationCancelButton;
        private Button unsavedApplyButton;
        private Button unsavedDiscardButton;
        private Button unsavedCancelButton;
        private Button displayConfirmKeepButton;
        private Button displayConfirmRevertButton;
        private Button audioOutputButton;
        private Button autoAdvanceButton;
        private Button graphicsQualityButton;
        private Button shadowQualityButton;
        private Button shadowsButton;
        private Button anisotropicButton;
        private Button antialiasingButton;
        private Button resolutionButton;
        private Button monitorButton;
        private Button screenModeButton;
        private Button vsyncButton;
        private Button fpsButton;
        private Button keyboardResetButton;
        private Button keyboardCancelButton;
        private Button controllerMoveButton;
        private Button controllerLookButton;
        private Button controllerResetButton;
        private Button controllerCancelButton;
        private Button textScaleButton;
        private Button inputSensitivityButton;
        private Button highContrastButton;
        private Button reduceMotionButton;
        private Button subtitlesButton;
        private Button[] saveSlotButtons;
        private Button[] keyboardBindingButtons;
        private Button[] controllerBindingButtons;

        private Slider masterVolumeSlider;
        private Slider musicVolumeSlider;
        private Slider sfxVolumeSlider;
        private Slider uiSubmitVolumeSlider;
        private Slider uiBackVolumeSlider;
        private Slider uiHoverVolumeSlider;
        private Slider uiErrorVolumeSlider;
        private Slider renderScaleSlider;

        private Text masterVolumeValueText;
        private Text musicVolumeValueText;
        private Text sfxVolumeValueText;
        private Text uiSubmitVolumeValueText;
        private Text uiBackVolumeValueText;
        private Text uiHoverVolumeValueText;
        private Text uiErrorVolumeValueText;
        private Text audioOutputValueText;
        private Text autoAdvanceValueText;
        private Text graphicsQualityValueText;
        private Text renderScaleValueText;
        private Text shadowQualityValueText;
        private Text shadowsValueText;
        private Text anisotropicValueText;
        private Text antialiasingValueText;
        private Text resolutionValueText;
        private Text monitorValueText;
        private Text screenModeValueText;
        private Text vsyncValueText;
        private Text fpsValueText;
        private Text controllerMoveValueText;
        private Text controllerLookValueText;
        private Text textScaleValueText;
        private Text inputSensitivityValueText;
        private Text highContrastValueText;
        private Text reduceMotionValueText;
        private Text subtitlesValueText;
        private Text keyboardResetValueText;
        private Text keyboardCancelValueText;
        private Text controllerResetValueText;
        private Text controllerCancelValueText;
        private Text[] keyboardBindingValueTexts;
        private Text[] controllerBindingValueTexts;

        private GameSettingsData savedSettings;
        private GameSettingsData draftSettings;
        private GameSettingsData displayRollbackSettings;
        private MainMenuLanguage language;
        private TextToken? activeStatusToken;
        private SettingsPage? pendingBackPage;
        private Action pendingConfirmationAction;
        private HelpCopy activeHelp;
        private IDisposable rebindSubscription;
        private BindingDevice pendingRebindDevice;
        private SaveSlotMenuMode saveSlotMenuMode = SaveSlotMenuMode.LoadGame;
        private IAudioOutputDeviceProvider audioOutputDeviceProvider;
        private int pendingRebindIndex = -1;
        private int pendingNewGameSlotIndex = -1;
        private bool displayConfirmationActive;
        private float displayConfirmationDeadline;
        private bool hasEnteredMainMenu;
        private bool isSyncingUnityLocale;
        private bool localizationWarningLogged;

        public UnityEvent NewGameRequested => newGameRequested;
        public UnityEvent LoadGameRequested => loadGameRequested;
        public UnityEvent ExitGameRequested => exitGameRequested;

        private enum MainMenuLanguage
        {
            English,
            Italian
        }

        private enum SettingsPage
        {
            Audio,
            Gameplay,
            Graphics,
            Display,
            Keyboard,
            Controller,
            Accessibility
        }

        private enum BindingDevice
        {
            Keyboard,
            Controller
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
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_submit_volume.label", "Submit UI Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_submit_volume.help", "Controls the volume of confirm and submit UI sounds.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_back_volume.label", "Back UI Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_back_volume.help", "Controls the volume of back and cancel UI sounds.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_hover_volume.label", "Hover UI Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_hover_volume.help", "Controls the volume of hover and selection UI sounds.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_error_volume.label", "Error UI Volume");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.ui_error_volume.help", "Controls the volume of error and conflict UI sounds.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.output_device.label", "Output Device");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.audio.output_device.help", "Selects the preferred output device. On Linux, the PulseAudio/PipeWire backend applies the device when available.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance.label", "Auto Advance Dialogues");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.game.auto_advance.help", "When enabled, dialogue lines can advance automatically without a confirm input.");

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
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.camera_control.label", "Camera Control");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.camera_control.help", "Selects the controller input used for camera look.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.reset_defaults.label", "Reset Controller Defaults");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.controller.reset_defaults.help", "Restores all controller bindings to their defaults.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.text_size.label", "Text Size");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.text_size.help", "Changes the size of menu text.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.input_sensitivity.label", "Input Sensitivity");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.input_sensitivity.help", "Stores the preferred input sensitivity for gameplay controls.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.high_contrast.label", "High Contrast");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.high_contrast.help", "Uses brighter menu text for readability.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.reduce_motion.label", "Reduce Motion");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.reduce_motion.help", "Reduces menu pulsing and transition motion.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.subtitles.label", "Subtitles");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.accessibility.subtitles.help", "Stores the preferred subtitle state for dialogue and cutscenes.");

            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_up.label", "Move Up");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_down.label", "Move Down");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_left.label", "Move Left");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_right.label", "Move Right");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.jump.label", "Jump");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.attack.label", "Attack");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.interact.label", "Interact");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.sprint.label", "Sprint");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.previous.label", "Previous");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.next.label", "Next");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_up.help", "Changes the key used to move forward.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_down.help", "Changes the key used to move backward.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_left.help", "Changes the key used to move left.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.move_right.help", "Changes the key used to move right.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.jump.help", "Changes the key used to jump.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.attack.help", "Changes the input used to attack.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.interact.help", "Changes the key used to interact.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.sprint.help", "Changes the key used to sprint.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.previous.help", "Changes the key used for the previous item or tab.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.keyboard.next.help", "Changes the key used for the next item or tab.");
            AddLocalizationBinding(bindings, SettingsLocalizationTable, "settings.binding.controller.jump.help", "Changes the controller button used to jump.");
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
            language = LoadLanguage();
            SyncUnityLocale(language);
            LocalizationSettings.SelectedLocaleChanged += HandleUnityLocaleChanged;
            EnsureUiAudioSource();
            audioOutputDeviceProvider = AudioOutputDeviceProviderFactory.Create();
            RefreshAudioOutputDevices();
            RefreshSaveSlots();
            RefreshDisplayOptions();
            savedSettings = LoadSettings();
            draftSettings = savedSettings.Clone();
            ApplyAllSettings(savedSettings);

            EnsureEventSystem();
            BuildInterface();
            UpdateLocalizedText();
            ShowGroup(splashGroup, true);
            ShowGroup(menuGroup, false);
            ShowGroup(settingsGroup, false);
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, false);
            ShowGroup(confirmationDialogGroup, false);
            ShowGroup(unsavedDialogGroup, false);
            ShowGroup(displayConfirmDialogGroup, false);
            HideAllSettingsPages();
            ApplyAccessibilitySettings(savedSettings);
            RefreshMainMenuState();
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleUnityLocaleChanged;
            rebindSubscription?.Dispose();
        }

        private void Update()
        {
            if (!hasEnteredMainMenu && AnyButtonWasPressed())
            {
                ShowMainMenu();
            }

            if (!hasEnteredMainMenu && splashPromptText != null)
            {
                if (savedSettings == null || !savedSettings.reduceMotion)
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

            if (displayConfirmationActive)
            {
                float remaining = displayConfirmationDeadline - Time.unscaledTime;
                if (remaining <= 0f)
                {
                    RevertDisplaySettingsAfterTimeout();
                }
                else if (displayConfirmBodyText != null)
                {
                    displayConfirmBodyText.text = BuildDisplayConfirmationBody(Mathf.CeilToInt(remaining));
                }
            }
        }

        private void BuildInterface()
        {
            ClearInterfaceState();

            if (TryBindSceneView())
            {
                return;
            }

            if (!buildGeneratedInterfaceWhenViewMissing)
            {
                Debug.LogError("MainMenuController has no scene-driven MainMenuView assigned and generated fallback is disabled.");
                return;
            }

            BuildGeneratedInterface(false);
        }

        private void ClearInterfaceState()
        {
            localizedLabels.Clear();
            textStyleBindings.Clear();
            groupTransitions.Clear();
            pageGroups.Clear();
            pageHelpTexts.Clear();
            pageDirtyTexts.Clear();
            pageFirstSelectables.Clear();
            pageDefaultHelp.Clear();
            pageApplyButtons.Clear();
            pageBackButtons.Clear();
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
            WireSceneView(view);
            return true;
        }

        private void BuildGeneratedInterface(bool assignAsSceneView)
        {
            var canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            StretchToParent(canvasObject.GetComponent<RectTransform>());

            var background = CreatePanel("Background", canvasObject.transform, backgroundColor);
            StretchToParent(background);
            if (backgroundSprite != null)
            {
                var backgroundImage = background.GetComponent<Image>();
                backgroundImage.sprite = backgroundSprite;
                backgroundImage.color = Color.white;
                backgroundImage.preserveAspect = true;
            }

            CreateAccentLine("Top Accent", canvasObject.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(780f, 3f), new Vector2(0f, -96f));
            CreateAccentLine("Bottom Accent", canvasObject.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(560f, 2f), new Vector2(0f, 88f));

            splashGroup = CreateGroup("Splash Screen", canvasObject.transform);
            BuildSplashScreen(splashGroup.transform);

            menuGroup = CreateGroup("Main Menu Options", canvasObject.transform);
            BuildMainMenu(menuGroup.transform);

            settingsGroup = CreateGroup("Settings", canvasObject.transform);
            BuildSettings(settingsGroup.transform);

            loadGameGroup = CreateGroup("Load Game", canvasObject.transform);
            BuildLoadGameMenu(loadGameGroup.transform);

            creditsGroup = CreateGroup("Credits", canvasObject.transform);
            BuildCreditsMenu(creditsGroup.transform);

            confirmationDialogGroup = CreateGroup("Confirmation Dialog", canvasObject.transform);
            BuildConfirmationDialog(confirmationDialogGroup.transform);

            CaptureGeneratedView(canvasObject, assignAsSceneView);
        }

        private void BindSceneView(MainMenuView view)
        {
            activeView = view;
            splashGroup = view.splashGroup;
            menuGroup = view.mainMenuGroup;
            settingsGroup = view.settingsGroup;
            settingsHubGroup = view.settingsHubGroup;
            loadGameGroup = view.loadGameGroup;
            creditsGroup = view.creditsGroup;
            confirmationDialogGroup = view.confirmationDialogGroup;
            unsavedDialogGroup = view.unsavedDialogGroup;
            displayConfirmDialogGroup = view.displayConfirmDialogGroup;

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

            settingsTitleText = view.settingsTitleText;
            englishButton = view.englishButton;
            italianButton = view.italianButton;
            audioCategoryButton = view.audioCategoryButton;
            gameplayCategoryButton = view.gameplayCategoryButton;
            graphicsCategoryButton = view.graphicsCategoryButton;
            displayCategoryButton = view.displayCategoryButton;
            keyboardCategoryButton = view.keyboardCategoryButton;
            controllerCategoryButton = view.controllerCategoryButton;
            accessibilityCategoryButton = view.accessibilityCategoryButton;
            settingsHubBackButton = view.settingsHubBackButton;
            englishLabel = GetButtonLabel(englishButton);
            italianLabel = GetButtonLabel(italianButton);
            hubBackLabel = GetButtonLabel(settingsHubBackButton);

            RegisterSceneSettingsPage(SettingsPage.Audio, view.audioPage,
                "Adjust overall loudness, music, effects, and the preferred audio output target.",
                "Regola volume generale, musica, effetti e dispositivo audio preferito.");
            RegisterSceneSettingsPage(SettingsPage.Gameplay, view.gameplayPage,
                "Change player-facing gameplay preferences.",
                "Modifica le preferenze di gioco visibili al giocatore.");
            RegisterSceneSettingsPage(SettingsPage.Graphics, view.graphicsPage,
                "Tune visual quality, render scale, shadows, anisotropic filtering, and anti-aliasing.",
                "Regola qualita visiva, scala di rendering, ombre, filtro anisotropico e antialiasing.");
            RegisterSceneSettingsPage(SettingsPage.Display, view.displayPage,
                "Adjust resolution, monitor, screen mode, VSync, and maximum frame rate.",
                "Regola risoluzione, monitor, modalita schermo, VSync e FPS massimi.");
            RegisterSceneSettingsPage(SettingsPage.Keyboard, view.keyboardPage,
                "Select a command and press a new keyboard or mouse input.",
                "Seleziona un comando e premi un nuovo input da tastiera o mouse.");
            RegisterSceneSettingsPage(SettingsPage.Controller, view.controllerPage,
                "Select a command and press a new controller input.",
                "Seleziona un comando e premi un nuovo input del controller.");
            RegisterSceneSettingsPage(SettingsPage.Accessibility, view.accessibilityPage,
                "Adjust readability, motion, contrast, and subtitle preferences.",
                "Regola leggibilita, movimento, contrasto e preferenze sottotitoli.");

            masterVolumeSlider = view.masterVolumeSlider;
            musicVolumeSlider = view.musicVolumeSlider;
            sfxVolumeSlider = view.sfxVolumeSlider;
            uiSubmitVolumeSlider = view.uiSubmitVolumeSlider;
            uiBackVolumeSlider = view.uiBackVolumeSlider;
            uiHoverVolumeSlider = view.uiHoverVolumeSlider;
            uiErrorVolumeSlider = view.uiErrorVolumeSlider;
            audioOutputButton = view.audioOutputButton;
            masterVolumeValueText = view.masterVolumeValueText;
            musicVolumeValueText = view.musicVolumeValueText;
            sfxVolumeValueText = view.sfxVolumeValueText;
            uiSubmitVolumeValueText = view.uiSubmitVolumeValueText;
            uiBackVolumeValueText = view.uiBackVolumeValueText;
            uiHoverVolumeValueText = view.uiHoverVolumeValueText;
            uiErrorVolumeValueText = view.uiErrorVolumeValueText;
            audioOutputValueText = view.audioOutputValueText;

            autoAdvanceButton = view.autoAdvanceButton;
            autoAdvanceValueText = view.autoAdvanceValueText;

            graphicsQualityButton = view.graphicsQualityButton;
            renderScaleSlider = view.renderScaleSlider;
            shadowQualityButton = view.shadowQualityButton;
            shadowsButton = view.shadowsButton;
            anisotropicButton = view.anisotropicButton;
            antialiasingButton = view.antialiasingButton;
            graphicsQualityValueText = view.graphicsQualityValueText;
            renderScaleValueText = view.renderScaleValueText;
            shadowQualityValueText = view.shadowQualityValueText;
            shadowsValueText = view.shadowsValueText;
            anisotropicValueText = view.anisotropicValueText;
            antialiasingValueText = view.antialiasingValueText;

            resolutionButton = view.resolutionButton;
            monitorButton = view.monitorButton;
            screenModeButton = view.screenModeButton;
            vsyncButton = view.vsyncButton;
            fpsButton = view.fpsButton;
            resolutionValueText = view.resolutionValueText;
            monitorValueText = view.monitorValueText;
            screenModeValueText = view.screenModeValueText;
            vsyncValueText = view.vsyncValueText;
            fpsValueText = view.fpsValueText;

            keyboardResetButton = view.keyboardResetButton;
            keyboardCancelButton = view.keyboardCancelButton;
            keyboardResetValueText = view.keyboardResetValueText;
            keyboardCancelValueText = view.keyboardCancelValueText;
            keyboardBindingValueTexts = GetBindingValueTexts(view.keyboardBindingRows, KeyboardBindings.Length);
            keyboardBindingButtons = GetBindingButtons(view.keyboardBindingRows, KeyboardBindings.Length);

            controllerMoveButton = view.controllerMoveButton;
            controllerLookButton = view.controllerLookButton;
            controllerResetButton = view.controllerResetButton;
            controllerCancelButton = view.controllerCancelButton;
            controllerMoveValueText = view.controllerMoveValueText;
            controllerLookValueText = view.controllerLookValueText;
            controllerResetValueText = view.controllerResetValueText;
            controllerCancelValueText = view.controllerCancelValueText;
            controllerBindingValueTexts = GetBindingValueTexts(view.controllerBindingRows, ControllerBindings.Length);
            controllerBindingButtons = GetBindingButtons(view.controllerBindingRows, ControllerBindings.Length);

            textScaleButton = view.textScaleButton;
            inputSensitivityButton = view.inputSensitivityButton;
            highContrastButton = view.highContrastButton;
            reduceMotionButton = view.reduceMotionButton;
            subtitlesButton = view.subtitlesButton;
            textScaleValueText = view.textScaleValueText;
            inputSensitivityValueText = view.inputSensitivityValueText;
            highContrastValueText = view.highContrastValueText;
            reduceMotionValueText = view.reduceMotionValueText;
            subtitlesValueText = view.subtitlesValueText;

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

            unsavedTitleText = view.unsavedTitleText;
            unsavedBodyText = view.unsavedBodyText;
            unsavedApplyLabel = view.unsavedApplyLabel != null ? view.unsavedApplyLabel : GetButtonLabel(view.unsavedApplyButton);
            unsavedDiscardLabel = view.unsavedDiscardLabel != null ? view.unsavedDiscardLabel : GetButtonLabel(view.unsavedDiscardButton);
            unsavedCancelLabel = view.unsavedCancelLabel != null ? view.unsavedCancelLabel : GetButtonLabel(view.unsavedCancelButton);
            unsavedApplyButton = view.unsavedApplyButton;
            unsavedDiscardButton = view.unsavedDiscardButton;
            unsavedCancelButton = view.unsavedCancelButton;

            displayConfirmTitleText = view.displayConfirmTitleText;
            displayConfirmBodyText = view.displayConfirmBodyText;
            displayConfirmKeepLabel = view.displayConfirmKeepLabel != null ? view.displayConfirmKeepLabel : GetButtonLabel(view.displayConfirmKeepButton);
            displayConfirmRevertLabel = view.displayConfirmRevertLabel != null ? view.displayConfirmRevertLabel : GetButtonLabel(view.displayConfirmRevertButton);
            displayConfirmKeepButton = view.displayConfirmKeepButton;
            displayConfirmRevertButton = view.displayConfirmRevertButton;

            RegisterSceneLocalizedTexts(view);
            RegisterSceneTextStyles(view);
        }

        private void RegisterSceneSettingsPage(SettingsPage page, MainMenuSettingsPageView pageView, string helpEnglish, string helpItalian)
        {
            pageGroups[page] = pageView != null ? pageView.group : null;
            pageDefaultHelp[page] = new HelpCopy(helpEnglish, helpItalian);

            if (pageView == null)
            {
                return;
            }

            if (pageView.helpText != null)
            {
                pageHelpTexts[page] = pageView.helpText;
            }

            if (pageView.dirtyText != null)
            {
                pageDirtyTexts[page] = pageView.dirtyText;
            }

            if (pageView.applyButton != null)
            {
                pageApplyButtons[page] = pageView.applyButton;
            }

            if (pageView.backButton != null)
            {
                pageBackButtons[page] = pageView.backButton;
            }

            Selectable firstSelectable = pageView.firstSelectable != null ? pageView.firstSelectable : pageView.applyButton;
            if (firstSelectable != null)
            {
                pageFirstSelectables[page] = firstSelectable;
            }
        }

        private void WireSceneView(MainMenuView view)
        {
            BindButton(continueButton, ContinueGame);
            BindButton(newGameButton, StartNewGame);
            BindButton(loadGameButton, ShowLoadGameMenu);
            BindButton(settingsButton, ShowSettingsMenu);
            BindButton(creditsButton, ShowCreditsMenu);
            BindButton(exitGameButton, RequestExitGame);

            BindButton(englishButton, () => SetLanguage(MainMenuLanguage.English));
            BindButton(italianButton, () => SetLanguage(MainMenuLanguage.Italian));
            BindButton(audioCategoryButton, () => OpenSettingsPage(SettingsPage.Audio));
            BindButton(gameplayCategoryButton, () => OpenSettingsPage(SettingsPage.Gameplay));
            BindButton(graphicsCategoryButton, () => OpenSettingsPage(SettingsPage.Graphics));
            BindButton(displayCategoryButton, () => OpenSettingsPage(SettingsPage.Display));
            BindButton(keyboardCategoryButton, () => OpenSettingsPage(SettingsPage.Keyboard));
            BindButton(controllerCategoryButton, () => OpenSettingsPage(SettingsPage.Controller));
            BindButton(accessibilityCategoryButton, () => OpenSettingsPage(SettingsPage.Accessibility));
            BindButton(settingsHubBackButton, ReturnToMainMenu);

            WireSettingsPage(SettingsPage.Audio);
            WireSettingsPage(SettingsPage.Gameplay);
            WireSettingsPage(SettingsPage.Graphics);
            WireSettingsPage(SettingsPage.Display);
            WireSettingsPage(SettingsPage.Keyboard);
            WireSettingsPage(SettingsPage.Controller);
            WireSettingsPage(SettingsPage.Accessibility);

            BindSlider(masterVolumeSlider, value =>
            {
                draftSettings.masterVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(musicVolumeSlider, value =>
            {
                draftSettings.musicVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(sfxVolumeSlider, value =>
            {
                draftSettings.sfxVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(uiSubmitVolumeSlider, value =>
            {
                draftSettings.uiSubmitVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(uiBackVolumeSlider, value =>
            {
                draftSettings.uiBackVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(uiHoverVolumeSlider, value =>
            {
                draftSettings.uiHoverVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindSlider(uiErrorVolumeSlider, value =>
            {
                draftSettings.uiErrorVolume = Mathf.Clamp01(value);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });
            BindButton(audioOutputButton, () =>
            {
                RefreshAudioOutputDevices();
                draftSettings.audioOutputIndex = NextIndex(draftSettings.audioOutputIndex, GetAudioOutputOptionCount());
                draftSettings.audioOutputDeviceId = GetAudioOutputDeviceId(draftSettings.audioOutputIndex);
                RefreshAudioControls();
                UpdateDirtyState(SettingsPage.Audio);
            });

            BindButton(autoAdvanceButton, () =>
            {
                draftSettings.autoAdvanceDialogues = !draftSettings.autoAdvanceDialogues;
                RefreshGameplayControls();
                UpdateDirtyState(SettingsPage.Gameplay);
            });

            BindButton(graphicsQualityButton, () =>
            {
                draftSettings.qualityIndex = NextIndex(draftSettings.qualityIndex, GetQualityOptionCount());
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });
            BindSlider(renderScaleSlider, value =>
            {
                draftSettings.renderScale = Mathf.Round(Mathf.Clamp(value, 0.5f, 1.5f) * 20f) / 20f;
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });
            BindButton(shadowQualityButton, () =>
            {
                draftSettings.shadowQualityIndex = NextIndex(draftSettings.shadowQualityIndex, ShadowQualityEnglish.Length);
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });
            BindButton(shadowsButton, () =>
            {
                draftSettings.shadowsEnabled = !draftSettings.shadowsEnabled;
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });
            BindButton(anisotropicButton, () =>
            {
                draftSettings.anisotropicFiltering = !draftSettings.anisotropicFiltering;
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });
            BindButton(antialiasingButton, () =>
            {
                draftSettings.antiAliasing = !draftSettings.antiAliasing;
                RefreshGraphicsControls();
                UpdateDirtyState(SettingsPage.Graphics);
            });

            BindButton(resolutionButton, () =>
            {
                draftSettings.resolutionIndex = NextIndex(draftSettings.resolutionIndex, resolutionOptions.Count);
                RefreshDisplayControls();
                UpdateDirtyState(SettingsPage.Display);
            });
            BindButton(monitorButton, () =>
            {
                draftSettings.displayIndex = NextIndex(draftSettings.displayIndex, displayOptions.Count);
                RefreshDisplayControls();
                UpdateDirtyState(SettingsPage.Display);
            });
            BindButton(screenModeButton, () =>
            {
                draftSettings.screenModeIndex = NextIndex(draftSettings.screenModeIndex, ScreenModeValues.Length);
                RefreshDisplayControls();
                UpdateDirtyState(SettingsPage.Display);
            });
            BindButton(vsyncButton, () =>
            {
                draftSettings.vsync = !draftSettings.vsync;
                RefreshDisplayControls();
                UpdateDirtyState(SettingsPage.Display);
            });
            BindButton(fpsButton, () =>
            {
                draftSettings.fpsCapIndex = NextIndex(draftSettings.fpsCapIndex, FpsValues.Length);
                RefreshDisplayControls();
                UpdateDirtyState(SettingsPage.Display);
            });

            BindButton(keyboardResetButton, ResetKeyboardBindings);
            BindButton(keyboardCancelButton, CancelCurrentRebindFromButton);
            WireBindingButtons(keyboardBindingButtons, BindingDevice.Keyboard);

            BindButton(controllerMoveButton, () =>
            {
                draftSettings.controllerMoveIndex = NextIndex(draftSettings.controllerMoveIndex, ControllerMoveOptions.Length);
                RefreshControllerBindingControls();
                UpdateDirtyState(SettingsPage.Controller);
            });
            BindButton(controllerLookButton, () =>
            {
                draftSettings.controllerLookIndex = NextIndex(draftSettings.controllerLookIndex, ControllerLookOptions.Length);
                RefreshControllerBindingControls();
                UpdateDirtyState(SettingsPage.Controller);
            });
            BindButton(controllerResetButton, ResetControllerBindings);
            BindButton(controllerCancelButton, CancelCurrentRebindFromButton);
            WireBindingButtons(controllerBindingButtons, BindingDevice.Controller);

            BindButton(textScaleButton, () =>
            {
                draftSettings.textScaleIndex = NextIndex(draftSettings.textScaleIndex, TextScaleValues.Length);
                RefreshAccessibilityControls();
                UpdateDirtyState(SettingsPage.Accessibility);
            });
            BindButton(inputSensitivityButton, () =>
            {
                draftSettings.inputSensitivityIndex = NextIndex(draftSettings.inputSensitivityIndex, InputSensitivityEnglish.Length);
                RefreshAccessibilityControls();
                UpdateDirtyState(SettingsPage.Accessibility);
            });
            BindButton(highContrastButton, () =>
            {
                draftSettings.highContrast = !draftSettings.highContrast;
                RefreshAccessibilityControls();
                UpdateDirtyState(SettingsPage.Accessibility);
            });
            BindButton(reduceMotionButton, () =>
            {
                draftSettings.reduceMotion = !draftSettings.reduceMotion;
                RefreshAccessibilityControls();
                UpdateDirtyState(SettingsPage.Accessibility);
            });
            BindButton(subtitlesButton, () =>
            {
                draftSettings.subtitles = !draftSettings.subtitles;
                RefreshAccessibilityControls();
                UpdateDirtyState(SettingsPage.Accessibility);
            });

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
            BindButton(unsavedApplyButton, ApplyPendingBackPage);
            BindButton(unsavedDiscardButton, DiscardPendingBackPage);
            BindButton(unsavedCancelButton, CancelPendingBackPage);
            BindButton(displayConfirmKeepButton, KeepDisplaySettings);
            BindButton(displayConfirmRevertButton, RevertDisplaySettingsAfterTimeout);

            WireSceneHelpTargets(view);
        }

        private void WireSettingsPage(SettingsPage page)
        {
            if (pageApplyButtons.TryGetValue(page, out Button applyButton))
            {
                BindButton(applyButton, () => ApplySettingsPage(page));
                AttachHelp(applyButton.gameObject, "Saves and applies the settings on this page.", "Salva e applica le impostazioni di questa pagina.");
            }

            if (pageBackButtons.TryGetValue(page, out Button backButton))
            {
                BindButton(backButton, () => TryBackFromSettingsPage(page));
                AttachHelp(backButton.gameObject, "Returns to the settings hub. If there are unsaved changes, you will be asked what to do.", "Torna all'hub impostazioni. Se ci sono modifiche non salvate, verra mostrato un avviso.");
            }
        }

        private void WireBindingButtons(Button[] buttons, BindingDevice device)
        {
            if (buttons == null)
            {
                return;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                int bindingIndex = i;
                BindButton(buttons[i], () => BeginRebind(device, bindingIndex));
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

        private void WireSceneHelpTargets(MainMenuView view)
        {
            MainMenuHelpTarget[] targets = view.GetComponentsInChildren<MainMenuHelpTarget>(true);
            for (int i = 0; i < targets.Length; i++)
            {
                MainMenuHelpTarget target = targets[i];
                if (target != null)
                {
                    AttachHelp(target.gameObject, target.English, target.Italian);
                }
            }
        }

        private void CaptureGeneratedView(GameObject canvasObject, bool assignAsSceneView)
        {
            MainMenuView view = canvasObject.GetComponent<MainMenuView>();
            if (view == null)
            {
                view = canvasObject.AddComponent<MainMenuView>();
            }

            view.canvas = canvasObject.GetComponent<Canvas>();
            view.splashGroup = splashGroup;
            view.mainMenuGroup = menuGroup;
            view.settingsGroup = settingsGroup;
            view.settingsHubGroup = settingsHubGroup;
            view.loadGameGroup = loadGameGroup;
            view.creditsGroup = creditsGroup;
            view.confirmationDialogGroup = confirmationDialogGroup;
            view.unsavedDialogGroup = unsavedDialogGroup;
            view.displayConfirmDialogGroup = displayConfirmDialogGroup;
            view.splashPromptText = splashPromptText;

            view.continueButton = continueButton;
            view.newGameButton = newGameButton;
            view.loadGameButton = loadGameButton;
            view.settingsButton = settingsButton;
            view.creditsButton = creditsButton;
            view.exitGameButton = exitGameButton;
            view.statusText = statusText;
            view.versionLabel = versionLabel;

            view.settingsTitleText = settingsTitleText;
            view.englishButton = englishButton;
            view.italianButton = italianButton;
            view.audioCategoryButton = audioCategoryButton;
            view.gameplayCategoryButton = gameplayCategoryButton;
            view.graphicsCategoryButton = graphicsCategoryButton;
            view.displayCategoryButton = displayCategoryButton;
            view.keyboardCategoryButton = keyboardCategoryButton;
            view.controllerCategoryButton = controllerCategoryButton;
            view.accessibilityCategoryButton = accessibilityCategoryButton;
            view.settingsHubBackButton = settingsHubBackButton;

            view.audioPage = CapturePage(SettingsPage.Audio);
            view.gameplayPage = CapturePage(SettingsPage.Gameplay);
            view.graphicsPage = CapturePage(SettingsPage.Graphics);
            view.displayPage = CapturePage(SettingsPage.Display);
            view.keyboardPage = CapturePage(SettingsPage.Keyboard);
            view.controllerPage = CapturePage(SettingsPage.Controller);
            view.accessibilityPage = CapturePage(SettingsPage.Accessibility);

            view.masterVolumeSlider = masterVolumeSlider;
            view.musicVolumeSlider = musicVolumeSlider;
            view.sfxVolumeSlider = sfxVolumeSlider;
            view.uiSubmitVolumeSlider = uiSubmitVolumeSlider;
            view.uiBackVolumeSlider = uiBackVolumeSlider;
            view.uiHoverVolumeSlider = uiHoverVolumeSlider;
            view.uiErrorVolumeSlider = uiErrorVolumeSlider;
            view.audioOutputButton = audioOutputButton;
            view.masterVolumeValueText = masterVolumeValueText;
            view.musicVolumeValueText = musicVolumeValueText;
            view.sfxVolumeValueText = sfxVolumeValueText;
            view.uiSubmitVolumeValueText = uiSubmitVolumeValueText;
            view.uiBackVolumeValueText = uiBackVolumeValueText;
            view.uiHoverVolumeValueText = uiHoverVolumeValueText;
            view.uiErrorVolumeValueText = uiErrorVolumeValueText;
            view.audioOutputValueText = audioOutputValueText;

            view.autoAdvanceButton = autoAdvanceButton;
            view.autoAdvanceValueText = autoAdvanceValueText;

            view.graphicsQualityButton = graphicsQualityButton;
            view.renderScaleSlider = renderScaleSlider;
            view.shadowQualityButton = shadowQualityButton;
            view.shadowsButton = shadowsButton;
            view.anisotropicButton = anisotropicButton;
            view.antialiasingButton = antialiasingButton;
            view.graphicsQualityValueText = graphicsQualityValueText;
            view.renderScaleValueText = renderScaleValueText;
            view.shadowQualityValueText = shadowQualityValueText;
            view.shadowsValueText = shadowsValueText;
            view.anisotropicValueText = anisotropicValueText;
            view.antialiasingValueText = antialiasingValueText;

            view.resolutionButton = resolutionButton;
            view.monitorButton = monitorButton;
            view.screenModeButton = screenModeButton;
            view.vsyncButton = vsyncButton;
            view.fpsButton = fpsButton;
            view.resolutionValueText = resolutionValueText;
            view.monitorValueText = monitorValueText;
            view.screenModeValueText = screenModeValueText;
            view.vsyncValueText = vsyncValueText;
            view.fpsValueText = fpsValueText;

            view.keyboardResetButton = keyboardResetButton;
            view.keyboardCancelButton = keyboardCancelButton;
            view.keyboardResetValueText = keyboardResetValueText;
            view.keyboardCancelValueText = keyboardCancelValueText;
            view.keyboardBindingRows = CaptureBindingRows(keyboardBindingValueTexts, keyboardBindingButtons);

            view.controllerMoveButton = controllerMoveButton;
            view.controllerLookButton = controllerLookButton;
            view.controllerResetButton = controllerResetButton;
            view.controllerCancelButton = controllerCancelButton;
            view.controllerMoveValueText = controllerMoveValueText;
            view.controllerLookValueText = controllerLookValueText;
            view.controllerResetValueText = controllerResetValueText;
            view.controllerCancelValueText = controllerCancelValueText;
            view.controllerBindingRows = CaptureBindingRows(controllerBindingValueTexts, controllerBindingButtons);

            view.textScaleButton = textScaleButton;
            view.inputSensitivityButton = inputSensitivityButton;
            view.highContrastButton = highContrastButton;
            view.reduceMotionButton = reduceMotionButton;
            view.subtitlesButton = subtitlesButton;
            view.textScaleValueText = textScaleValueText;
            view.inputSensitivityValueText = inputSensitivityValueText;
            view.highContrastValueText = highContrastValueText;
            view.reduceMotionValueText = reduceMotionValueText;
            view.subtitlesValueText = subtitlesValueText;

            view.loadGameTitleText = loadGameTitleText;
            view.loadGameBackButton = loadGameBackButton;
            view.saveSlots = CaptureSaveSlots();

            view.creditsTitleText = creditsTitleText;
            view.creditsBodyText = creditsBodyText;
            view.creditsBackButton = creditsBackButton;

            view.confirmationTitleText = confirmationTitleText;
            view.confirmationBodyText = confirmationBodyText;
            view.confirmationConfirmLabel = confirmationConfirmLabel;
            view.confirmationCancelLabel = confirmationCancelLabel;
            view.confirmationConfirmButton = confirmationConfirmButton;
            view.confirmationCancelButton = confirmationCancelButton;

            view.unsavedTitleText = unsavedTitleText;
            view.unsavedBodyText = unsavedBodyText;
            view.unsavedApplyLabel = unsavedApplyLabel;
            view.unsavedDiscardLabel = unsavedDiscardLabel;
            view.unsavedCancelLabel = unsavedCancelLabel;
            view.unsavedApplyButton = unsavedApplyButton;
            view.unsavedDiscardButton = unsavedDiscardButton;
            view.unsavedCancelButton = unsavedCancelButton;

            view.displayConfirmTitleText = displayConfirmTitleText;
            view.displayConfirmBodyText = displayConfirmBodyText;
            view.displayConfirmKeepLabel = displayConfirmKeepLabel;
            view.displayConfirmRevertLabel = displayConfirmRevertLabel;
            view.displayConfirmKeepButton = displayConfirmKeepButton;
            view.displayConfirmRevertButton = displayConfirmRevertButton;

            activeView = view;
            if (assignAsSceneView)
            {
                sceneView = view;
            }
        }

        private MainMenuSettingsPageView CapturePage(SettingsPage page)
        {
            pageGroups.TryGetValue(page, out CanvasGroup group);
            pageHelpTexts.TryGetValue(page, out Text helpText);
            pageDirtyTexts.TryGetValue(page, out Text dirtyText);
            pageApplyButtons.TryGetValue(page, out Button applyButton);
            pageBackButtons.TryGetValue(page, out Button backButton);
            pageFirstSelectables.TryGetValue(page, out Selectable firstSelectable);

            return new MainMenuSettingsPageView
            {
                group = group,
                helpText = helpText,
                dirtyText = dirtyText,
                applyButton = applyButton,
                backButton = backButton,
                firstSelectable = firstSelectable
            };
        }

        private MainMenuBindingRowView[] CaptureBindingRows(Text[] valueTexts, Button[] buttons)
        {
            int count = Mathf.Max(valueTexts != null ? valueTexts.Length : 0, buttons != null ? buttons.Length : 0);
            var rows = new MainMenuBindingRowView[count];
            for (int i = 0; i < count; i++)
            {
                rows[i] = new MainMenuBindingRowView
                {
                    valueText = valueTexts != null && i < valueTexts.Length ? valueTexts[i] : null,
                    rebindButton = buttons != null && i < buttons.Length ? buttons[i] : null
                };
            }

            return rows;
        }

        private MainMenuSaveSlotView[] CaptureSaveSlots()
        {
            int count = Mathf.Max(saveSlotButtons != null ? saveSlotButtons.Length : 0, saveSlotLabelTexts != null ? saveSlotLabelTexts.Length : 0);
            var slots = new MainMenuSaveSlotView[count];
            for (int i = 0; i < count; i++)
            {
                slots[i] = new MainMenuSaveSlotView
                {
                    button = saveSlotButtons != null && i < saveSlotButtons.Length ? saveSlotButtons[i] : null,
                    labelText = saveSlotLabelTexts != null && i < saveSlotLabelTexts.Length ? saveSlotLabelTexts[i] : null
                };
            }

            return slots;
        }

        private Text GetButtonLabel(Button button)
        {
            return button != null ? button.GetComponentInChildren<Text>(true) : null;
        }

        private Text[] GetBindingValueTexts(MainMenuBindingRowView[] rows, int count)
        {
            var texts = new Text[count];
            if (rows == null)
            {
                return texts;
            }

            for (int i = 0; i < count && i < rows.Length; i++)
            {
                texts[i] = rows[i] != null ? rows[i].valueText : null;
            }

            return texts;
        }

        private Button[] GetBindingButtons(MainMenuBindingRowView[] rows, int count)
        {
            var buttons = new Button[count];
            if (rows == null)
            {
                return buttons;
            }

            for (int i = 0; i < count && i < rows.Length; i++)
            {
                buttons[i] = rows[i] != null ? rows[i].rebindButton : null;
            }

            return buttons;
        }

        private Button[] GetSaveSlotButtons(MainMenuSaveSlotView[] slots)
        {
            var buttons = new Button[SaveSlotCount];
            if (slots == null)
            {
                return buttons;
            }

            for (int i = 0; i < SaveSlotCount && i < slots.Length; i++)
            {
                buttons[i] = slots[i] != null ? slots[i].button : null;
            }

            return buttons;
        }

        private Text[] GetSaveSlotLabels(MainMenuSaveSlotView[] slots)
        {
            var labels = new Text[SaveSlotCount];
            if (slots == null)
            {
                return labels;
            }

            for (int i = 0; i < SaveSlotCount && i < slots.Length; i++)
            {
                labels[i] = slots[i] != null ? slots[i].labelText : null;
            }

            return labels;
        }

#if UNITY_EDITOR
        private const string MainMenuViewPrefabPath = "Assets/Prefabs/UI/MainMenuView.prefab";

        public void RebuildSceneDrivenMenuViewForEditor()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("Scene-driven menu view can only be rebuilt outside Play Mode.");
                return;
            }

            DestroyGeneratedViewChildrenForEditor();
            ClearInterfaceState();

            language = LoadLanguage();
            SyncUnityLocale(language);
            EnsureUiAudioSource();
            audioOutputDeviceProvider = AudioOutputDeviceProviderFactory.Create();
            RefreshAudioOutputDevices();
            RefreshSaveSlots();
            RefreshDisplayOptions();
            savedSettings = LoadSettings();
            draftSettings = savedSettings.Clone();

            BuildGeneratedInterface(true);
            UpdateLocalizedText();
            ShowGroup(splashGroup, true);
            ShowGroup(menuGroup, false);
            ShowGroup(settingsGroup, false);
            ShowGroup(loadGameGroup, false);
            ShowGroup(creditsGroup, false);
            ShowGroup(confirmationDialogGroup, false);
            ShowGroup(unsavedDialogGroup, false);
            ShowGroup(displayConfirmDialogGroup, false);
            HideAllSettingsPages();
            ApplyAccessibilitySettings(savedSettings);
            RefreshMainMenuState();
            SaveSceneDrivenViewPrefabForEditor();

            if (sceneView != null)
            {
                UnityEditor.EditorUtility.SetDirty(sceneView);
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        private void DestroyGeneratedViewChildrenForEditor()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.GetComponent<MainMenuView>() != null || child.name == "Main Menu Canvas")
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private void SaveSceneDrivenViewPrefabForEditor()
        {
            if (sceneView == null)
            {
                return;
            }

            EnsureEditorFolder("Assets", "Prefabs");
            EnsureEditorFolder("Assets/Prefabs", "UI");

            GameObject prefabRoot = UnityEditor.PrefabUtility.SaveAsPrefabAsset(
                sceneView.gameObject,
                MainMenuViewPrefabPath);

            if (prefabRoot == null)
            {
                Debug.LogWarning("Could not save MainMenuView prefab at " + MainMenuViewPrefabPath);
            }
        }

        private static void EnsureEditorFolder(string parentFolder, string folderName)
        {
            string folderPath = parentFolder + "/" + folderName;
            if (!UnityEditor.AssetDatabase.IsValidFolder(folderPath))
            {
                UnityEditor.AssetDatabase.CreateFolder(parentFolder, folderName);
            }
        }
#endif

        private void BuildSplashScreen(Transform parent)
        {
            if (logoSprite != null)
            {
                var logoRect = CreatePanel("Game Logo", parent, Color.white);
                var logoImage = logoRect.GetComponent<Image>();
                logoImage.sprite = logoSprite;
                logoImage.preserveAspect = true;
                SetAnchoredRect(logoRect, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(900f, 220f), Vector2.zero);
            }
            else
            {
                var logo = CreateText("Game Logo", parent, "DIVINIUM\nSHARDANA", 78, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                logo.lineSpacing = 0.82f;
                SetAnchoredRect(logo.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(900f, 220f), Vector2.zero);
            }

            splashPromptText = CreateText("Press Any Button", parent, string.Empty, 30, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(splashPromptText.rectTransform, new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), new Vector2(520f, 64f), Vector2.zero);
        }

        private void BuildMainMenu(Transform parent)
        {
            var compactLogo = CreateText("Menu Logo", parent, "DIVINIUM SHARDANA", 38, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(compactLogo.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(780f, 70f), Vector2.zero);

            var stack = new GameObject("Button Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stack.transform.SetParent(parent, false);
            SetAnchoredRect(stack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), new Vector2(440f, 460f), Vector2.zero);

            var layout = stack.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            continueButton = CreateLocalizedButton("Continue Button", stack.transform, "Continue", "Continua", ContinueGame, out continueLabel);
            newGameButton = CreateLocalizedButton("New Game Button", stack.transform, "New Game", "Nuova partita", StartNewGame, out newGameLabel);
            loadGameButton = CreateLocalizedButton("Load Game Button", stack.transform, "Load Game", "Carica partita", ShowLoadGameMenu, out loadGameLabel);
            settingsButton = CreateLocalizedButton("Settings Button", stack.transform, "Settings", "Impostazioni", ShowSettingsMenu, out settingsLabel);
            creditsButton = CreateLocalizedButton("Credits Button", stack.transform, "Credits", "Crediti", ShowCreditsMenu, out creditsLabel);
            exitGameButton = CreateLocalizedButton("Exit Game Button", stack.transform, "Exit Game", "Esci dal gioco", RequestExitGame, out exitGameLabel);

            statusText = CreateText("Status", parent, string.Empty, 22, mutedTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(statusText.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(760f, 52f), Vector2.zero);

            versionLabel = CreateText("Version", parent, "v" + Application.version, 18, mutedTextColor, TextAnchor.MiddleRight, FontStyle.Normal);
            SetAnchoredRect(versionLabel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(280f, 34f), new Vector2(-32f, 28f));
        }

        private void BuildSettings(Transform parent)
        {
            settingsHubGroup = CreateGroup("Settings Hub", parent);
            BuildSettingsHub(settingsHubGroup.transform);
            BuildAudioPage(parent);
            BuildGameplayPage(parent);
            BuildGraphicsPage(parent);
            BuildDisplayPage(parent);
            BuildKeyboardBindingsPage(parent);
            BuildControllerBindingsPage(parent);
            BuildAccessibilityPage(parent);
            BuildUnsavedDialog(parent);
            BuildDisplayConfirmationDialog(parent);
        }

        private void BuildSettingsHub(Transform parent)
        {
            var panel = CreatePanel("Settings Hub Frame", parent, panelColor);
            SetAnchoredRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(840f, 790f), Vector2.zero);

            settingsTitleText = CreateLocalizedText("Settings Title", panel, "Settings", "Impostazioni", 40, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(settingsTitleText.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), new Vector2(620f, 64f), Vector2.zero);

            var languageTitle = CreateLocalizedText("Language Label", panel, "Language", "Lingua", 24, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(languageTitle.rectTransform, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), new Vector2(420f, 44f), Vector2.zero);

            var languageRow = new GameObject("Language Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            languageRow.transform.SetParent(panel, false);
            SetAnchoredRect(languageRow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(440f, 60f), Vector2.zero);

            var rowLayout = languageRow.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 18f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlHeight = true;
            rowLayout.childControlWidth = true;
            rowLayout.childForceExpandHeight = true;
            rowLayout.childForceExpandWidth = true;

            englishButton = CreateLocalizedButton("English Button", languageRow.transform, "English", "English", () => SetLanguage(MainMenuLanguage.English), out englishLabel);
            italianButton = CreateLocalizedButton("Italian Button", languageRow.transform, "Italiano", "Italiano", () => SetLanguage(MainMenuLanguage.Italian), out italianLabel);

            var categoryStack = new GameObject("Category Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            categoryStack.transform.SetParent(panel, false);
            SetAnchoredRect(categoryStack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), new Vector2(440f, 430f), Vector2.zero);

            var categoryLayout = categoryStack.GetComponent<VerticalLayoutGroup>();
            categoryLayout.spacing = 8f;
            categoryLayout.childAlignment = TextAnchor.MiddleCenter;
            categoryLayout.childControlHeight = true;
            categoryLayout.childControlWidth = true;
            categoryLayout.childForceExpandHeight = false;
            categoryLayout.childForceExpandWidth = true;

            audioCategoryButton = CreateCategoryButton(categoryStack.transform, "Audio Category Button", "Audio", "Audio", () => OpenSettingsPage(SettingsPage.Audio));
            gameplayCategoryButton = CreateCategoryButton(categoryStack.transform, "Gameplay Category Button", "Game", "Gioco", () => OpenSettingsPage(SettingsPage.Gameplay));
            graphicsCategoryButton = CreateCategoryButton(categoryStack.transform, "Graphics Category Button", "Graphics", "Grafica", () => OpenSettingsPage(SettingsPage.Graphics));
            displayCategoryButton = CreateCategoryButton(categoryStack.transform, "Display Category Button", "Display", "Display", () => OpenSettingsPage(SettingsPage.Display));
            keyboardCategoryButton = CreateCategoryButton(categoryStack.transform, "Keyboard Category Button", "Keyboard Bindings", "Binding tastiera", () => OpenSettingsPage(SettingsPage.Keyboard));
            controllerCategoryButton = CreateCategoryButton(categoryStack.transform, "Controller Category Button", "Controller Bindings", "Binding controller", () => OpenSettingsPage(SettingsPage.Controller));
            accessibilityCategoryButton = CreateCategoryButton(categoryStack.transform, "Accessibility Category Button", "Accessibility", "Accessibilita", () => OpenSettingsPage(SettingsPage.Accessibility));

            settingsHubBackButton = CreateLocalizedButton("Settings Back Button", panel, "Back", "Indietro", ReturnToMainMenu, out hubBackLabel);
            SetAnchoredRect(settingsHubBackButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(280f, 60f), Vector2.zero);
        }

        private void BuildAudioPage(Transform parent)
        {
            RefreshAudioOutputDevices();
            RectTransform content;
            CreateSettingsPage(SettingsPage.Audio, parent, "Audio", "Audio",
                "Adjust overall loudness, music, effects, and the preferred audio output target.",
                "Regola volume generale, musica, effetti e dispositivo audio preferito.",
                out content);

            masterVolumeSlider = CreateSliderRow(content, "Master Volume", "Volume generale",
                "Controls the global game volume.",
                "Controlla il volume globale del gioco.",
                0f, 1f, value =>
                {
                    draftSettings.masterVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out masterVolumeValueText);

            musicVolumeSlider = CreateSliderRow(content, "Music Volume", "Volume musica",
                "Controls music volume through the music mixer bus.",
                "Controlla il volume della musica tramite il bus musica del mixer.",
                0f, 1f, value =>
                {
                    draftSettings.musicVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out musicVolumeValueText);

            sfxVolumeSlider = CreateSliderRow(content, "Sound Effects Volume", "Volume effetti",
                "Controls gameplay sound effects through the SFX mixer bus.",
                "Controlla gli effetti sonori di gioco tramite il bus SFX del mixer.",
                0f, 1f, value =>
                {
                    draftSettings.sfxVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out sfxVolumeValueText);

            uiSubmitVolumeSlider = CreateSliderRow(content, "Submit UI Volume", "Volume UI conferma",
                "Controls the volume of confirm and submit UI sounds.",
                "Controlla il volume dei suoni UI di conferma.",
                0f, 1f, value =>
                {
                    draftSettings.uiSubmitVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out uiSubmitVolumeValueText);

            uiBackVolumeSlider = CreateSliderRow(content, "Back UI Volume", "Volume UI indietro",
                "Controls the volume of back and cancel UI sounds.",
                "Controlla il volume dei suoni UI di ritorno e annullamento.",
                0f, 1f, value =>
                {
                    draftSettings.uiBackVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out uiBackVolumeValueText);

            uiHoverVolumeSlider = CreateSliderRow(content, "Hover UI Volume", "Volume UI hover",
                "Controls the volume of hover and selection UI sounds.",
                "Controlla il volume dei suoni UI di hover e selezione.",
                0f, 1f, value =>
                {
                    draftSettings.uiHoverVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out uiHoverVolumeValueText);

            uiErrorVolumeSlider = CreateSliderRow(content, "Error UI Volume", "Volume UI errore",
                "Controls the volume of error and conflict UI sounds.",
                "Controlla il volume dei suoni UI di errore e conflitto.",
                0f, 1f, value =>
                {
                    draftSettings.uiErrorVolume = Mathf.Clamp01(value);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out uiErrorVolumeValueText);

            audioOutputButton = CreateOptionRow(content, "Output Device", "Dispositivo output",
                "Selects the preferred output device. On Linux, the PulseAudio/PipeWire backend applies the device when available.",
                "Seleziona il dispositivo preferito. Su Linux, il backend PulseAudio/PipeWire applica il dispositivo quando disponibile.",
                () =>
                {
                    RefreshAudioOutputDevices();
                    draftSettings.audioOutputIndex = NextIndex(draftSettings.audioOutputIndex, GetAudioOutputOptionCount());
                    draftSettings.audioOutputDeviceId = GetAudioOutputDeviceId(draftSettings.audioOutputIndex);
                    RefreshAudioControls();
                    UpdateDirtyState(SettingsPage.Audio);
                },
                out audioOutputValueText);

            RefreshAudioControls();
        }

        private void BuildGameplayPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Gameplay, parent, "Game", "Gioco",
                "Change player-facing gameplay preferences.",
                "Modifica le preferenze di gioco visibili al giocatore.",
                out content);

            autoAdvanceButton = CreateOptionRow(content, "Auto Advance Dialogues", "Avanzamento automatico dialoghi",
                "When enabled, dialogue lines can advance automatically without a confirm input.",
                "Quando attivo, le battute di dialogo possono avanzare automaticamente senza input di conferma.",
                () =>
                {
                    draftSettings.autoAdvanceDialogues = !draftSettings.autoAdvanceDialogues;
                    RefreshGameplayControls();
                    UpdateDirtyState(SettingsPage.Gameplay);
                },
                out autoAdvanceValueText);

            RefreshGameplayControls();
        }

        private void BuildGraphicsPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Graphics, parent, "Graphics", "Grafica",
                "Tune visual quality, render scale, shadows, anisotropic filtering, and anti-aliasing.",
                "Regola qualita visiva, scala di rendering, ombre, filtro anisotropico e antialiasing.",
                out content);

            graphicsQualityButton = CreateOptionRow(content, "Graphics Quality", "Qualita grafica",
                "Changes Unity's active quality preset.",
                "Cambia il preset di qualita attivo di Unity.",
                () =>
                {
                    draftSettings.qualityIndex = NextIndex(draftSettings.qualityIndex, GetQualityOptionCount());
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out graphicsQualityValueText);

            renderScaleSlider = CreateSliderRow(content, "Rendering Scale", "Scala di rendering",
                "Scales the internal render resolution. Lower values improve performance, higher values improve sharpness.",
                "Scala la risoluzione interna di rendering. Valori bassi migliorano prestazioni, valori alti aumentano la nitidezza.",
                0.5f, 1.5f, value =>
                {
                    draftSettings.renderScale = Mathf.Round(Mathf.Clamp(value, 0.5f, 1.5f) * 20f) / 20f;
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out renderScaleValueText);

            shadowQualityButton = CreateOptionRow(content, "Shadow Quality", "Qualita ombre",
                "Changes shadow map quality.",
                "Cambia la qualita delle mappe ombra.",
                () =>
                {
                    draftSettings.shadowQualityIndex = NextIndex(draftSettings.shadowQualityIndex, ShadowQualityEnglish.Length);
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out shadowQualityValueText);

            shadowsButton = CreateOptionRow(content, "Shadows", "Ombre",
                "Enables or disables shadow rendering where the active render pipeline allows it.",
                "Attiva o disattiva il rendering delle ombre dove la pipeline attiva lo permette.",
                () =>
                {
                    draftSettings.shadowsEnabled = !draftSettings.shadowsEnabled;
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out shadowsValueText);

            anisotropicButton = CreateOptionRow(content, "Anisotropic Filter", "Filtro anisotropico",
                "Improves texture clarity at grazing angles.",
                "Migliora la nitidezza delle texture viste di taglio.",
                () =>
                {
                    draftSettings.anisotropicFiltering = !draftSettings.anisotropicFiltering;
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out anisotropicValueText);

            antialiasingButton = CreateOptionRow(content, "Anti-Aliasing", "Antialiasing",
                "Smooths jagged edges using MSAA when supported.",
                "Smussa i bordi seghettati usando MSAA quando supportato.",
                () =>
                {
                    draftSettings.antiAliasing = !draftSettings.antiAliasing;
                    RefreshGraphicsControls();
                    UpdateDirtyState(SettingsPage.Graphics);
                },
                out antialiasingValueText);

            RefreshGraphicsControls();
        }

        private void BuildDisplayPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Display, parent, "Display", "Display",
                "Adjust resolution, monitor, screen mode, VSync, and maximum frame rate.",
                "Regola risoluzione, monitor, modalita schermo, VSync e FPS massimi.",
                out content);

            resolutionButton = CreateOptionRow(content, "Resolution", "Risoluzione",
                "Selects the output resolution.",
                "Seleziona la risoluzione di output.",
                () =>
                {
                    draftSettings.resolutionIndex = NextIndex(draftSettings.resolutionIndex, resolutionOptions.Count);
                    RefreshDisplayControls();
                    UpdateDirtyState(SettingsPage.Display);
                },
                out resolutionValueText);

            monitorButton = CreateOptionRow(content, "Monitor", "Monitor",
                "Moves the game window to the selected monitor where supported.",
                "Sposta la finestra di gioco sul monitor selezionato dove supportato.",
                () =>
                {
                    draftSettings.displayIndex = NextIndex(draftSettings.displayIndex, displayOptions.Count);
                    RefreshDisplayControls();
                    UpdateDirtyState(SettingsPage.Display);
                },
                out monitorValueText);

            screenModeButton = CreateOptionRow(content, "Screen Mode", "Modalita schermo",
                "Selects fullscreen, borderless fullscreen, maximized, or windowed mode.",
                "Seleziona schermo intero, borderless, massimizzata o finestra.",
                () =>
                {
                    draftSettings.screenModeIndex = NextIndex(draftSettings.screenModeIndex, ScreenModeValues.Length);
                    RefreshDisplayControls();
                    UpdateDirtyState(SettingsPage.Display);
                },
                out screenModeValueText);

            vsyncButton = CreateOptionRow(content, "VSync", "VSync",
                "Synchronizes frames to the display refresh rate.",
                "Sincronizza i frame con il refresh del display.",
                () =>
                {
                    draftSettings.vsync = !draftSettings.vsync;
                    RefreshDisplayControls();
                    UpdateDirtyState(SettingsPage.Display);
                },
                out vsyncValueText);

            fpsButton = CreateOptionRow(content, "Maximum FPS", "FPS massimi",
                "Caps the maximum frame rate when VSync is disabled.",
                "Limita gli FPS massimi quando VSync e disattivato.",
                () =>
                {
                    draftSettings.fpsCapIndex = NextIndex(draftSettings.fpsCapIndex, FpsValues.Length);
                    RefreshDisplayControls();
                    UpdateDirtyState(SettingsPage.Display);
                },
                out fpsValueText);

            RefreshDisplayControls();
        }

        private void BuildKeyboardBindingsPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Keyboard, parent, "Keyboard Bindings", "Binding tastiera",
                "Select a command and press a new keyboard or mouse input.",
                "Seleziona un comando e premi un nuovo input da tastiera o mouse.",
                out content);

            keyboardBindingValueTexts = new Text[KeyboardBindings.Length];
            keyboardBindingButtons = new Button[KeyboardBindings.Length];
            keyboardResetButton = CreateOptionRow(content, "Reset Keyboard Defaults", "Ripristina tastiera",
                "Restores all keyboard and mouse bindings to their defaults.",
                "Ripristina tutti i binding di tastiera e mouse ai valori predefiniti.",
                ResetKeyboardBindings,
                out keyboardResetValueText);

            keyboardCancelButton = CreateOptionRow(content, "Cancel Current Rebind", "Annulla riassegnazione",
                "Cancels the current listening state without changing a binding.",
                "Annulla l'ascolto corrente senza cambiare binding.",
                CancelCurrentRebindFromButton,
                out keyboardCancelValueText);

            for (int i = 0; i < KeyboardBindings.Length; i++)
            {
                int bindingIndex = i;
                BindingDefinition binding = KeyboardBindings[i];
                keyboardBindingButtons[i] = CreateBindingRow(content, binding, BindingDevice.Keyboard, bindingIndex, out keyboardBindingValueTexts[i]);
            }

            RefreshKeyboardBindingControls();
        }

        private void BuildControllerBindingsPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Controller, parent, "Controller Bindings", "Binding controller",
                "Select a command and press a new controller input.",
                "Seleziona un comando e premi un nuovo input del controller.",
                out content);

            controllerMoveButton = CreateOptionRow(content, "Movement Control", "Controllo movimento",
                "Selects the controller input used for movement.",
                "Seleziona l'input del controller usato per il movimento.",
                () =>
                {
                    draftSettings.controllerMoveIndex = NextIndex(draftSettings.controllerMoveIndex, ControllerMoveOptions.Length);
                    RefreshControllerBindingControls();
                    UpdateDirtyState(SettingsPage.Controller);
                },
                out controllerMoveValueText);

            controllerLookButton = CreateOptionRow(content, "Camera Control", "Controllo camera",
                "Selects the controller input used for camera look.",
                "Seleziona l'input del controller usato per muovere la camera.",
                () =>
                {
                    draftSettings.controllerLookIndex = NextIndex(draftSettings.controllerLookIndex, ControllerLookOptions.Length);
                    RefreshControllerBindingControls();
                    UpdateDirtyState(SettingsPage.Controller);
                },
                out controllerLookValueText);

            controllerResetButton = CreateOptionRow(content, "Reset Controller Defaults", "Ripristina controller",
                "Restores all controller bindings to their defaults.",
                "Ripristina tutti i binding del controller ai valori predefiniti.",
                ResetControllerBindings,
                out controllerResetValueText);

            controllerCancelButton = CreateOptionRow(content, "Cancel Current Rebind", "Annulla riassegnazione",
                "Cancels the current listening state without changing a binding.",
                "Annulla l'ascolto corrente senza cambiare binding.",
                CancelCurrentRebindFromButton,
                out controllerCancelValueText);

            controllerBindingValueTexts = new Text[ControllerBindings.Length];
            controllerBindingButtons = new Button[ControllerBindings.Length];
            for (int i = 0; i < ControllerBindings.Length; i++)
            {
                int bindingIndex = i;
                BindingDefinition binding = ControllerBindings[i];
                controllerBindingButtons[i] = CreateBindingRow(content, binding, BindingDevice.Controller, bindingIndex, out controllerBindingValueTexts[i]);
            }

            RefreshControllerBindingControls();
        }

        private void BuildAccessibilityPage(Transform parent)
        {
            RectTransform content;
            CreateSettingsPage(SettingsPage.Accessibility, parent, "Accessibility", "Accessibilita",
                "Adjust readability, motion, contrast, and subtitle preferences.",
                "Regola leggibilita, movimento, contrasto e preferenze sottotitoli.",
                out content);

            textScaleButton = CreateOptionRow(content, "Text Size", "Dimensione testo",
                "Changes the size of menu text.",
                "Cambia la dimensione del testo del menu.",
                () =>
                {
                    draftSettings.textScaleIndex = NextIndex(draftSettings.textScaleIndex, TextScaleValues.Length);
                    RefreshAccessibilityControls();
                    UpdateDirtyState(SettingsPage.Accessibility);
                },
                out textScaleValueText);

            inputSensitivityButton = CreateOptionRow(content, "Input Sensitivity", "Sensibilita input",
                "Stores the preferred input sensitivity for gameplay controls.",
                "Salva la sensibilita preferita per i controlli di gioco.",
                () =>
                {
                    draftSettings.inputSensitivityIndex = NextIndex(draftSettings.inputSensitivityIndex, InputSensitivityEnglish.Length);
                    RefreshAccessibilityControls();
                    UpdateDirtyState(SettingsPage.Accessibility);
                },
                out inputSensitivityValueText);

            highContrastButton = CreateOptionRow(content, "High Contrast", "Contrasto alto",
                "Uses brighter menu text for readability.",
                "Usa testi piu luminosi per migliorare la leggibilita.",
                () =>
                {
                    draftSettings.highContrast = !draftSettings.highContrast;
                    RefreshAccessibilityControls();
                    UpdateDirtyState(SettingsPage.Accessibility);
                },
                out highContrastValueText);

            reduceMotionButton = CreateOptionRow(content, "Reduce Motion", "Riduci movimento",
                "Reduces menu pulsing and transition motion.",
                "Riduce pulsazioni e movimento delle transizioni del menu.",
                () =>
                {
                    draftSettings.reduceMotion = !draftSettings.reduceMotion;
                    RefreshAccessibilityControls();
                    UpdateDirtyState(SettingsPage.Accessibility);
                },
                out reduceMotionValueText);

            subtitlesButton = CreateOptionRow(content, "Subtitles", "Sottotitoli",
                "Stores the preferred subtitle state for dialogue and cutscenes.",
                "Salva la preferenza dei sottotitoli per dialoghi e scene.",
                () =>
                {
                    draftSettings.subtitles = !draftSettings.subtitles;
                    RefreshAccessibilityControls();
                    UpdateDirtyState(SettingsPage.Accessibility);
                },
                out subtitlesValueText);

            RefreshAccessibilityControls();
        }

        private void BuildLoadGameMenu(Transform parent)
        {
            var panel = CreatePanel("Load Game Frame", parent, panelColor);
            SetAnchoredRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900f, 620f), Vector2.zero);

            loadGameTitleText = CreateLocalizedText("Load Game Title", panel, "Load Game", "Carica partita", 40, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(loadGameTitleText.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), new Vector2(620f, 62f), Vector2.zero);

            var stack = new GameObject("Save Slot Stack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stack.transform.SetParent(panel, false);
            SetAnchoredRect(stack.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700f, 330f), Vector2.zero);

            var layout = stack.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            saveSlotButtons = new Button[SaveSlotCount];
            saveSlotLabelTexts = new Text[SaveSlotCount];
            for (int i = 0; i < SaveSlotCount; i++)
            {
                int slotIndex = i;
                saveSlotButtons[i] = CreateButton("Save Slot " + (i + 1), stack.transform, () => HandleSaveSlotSelected(slotIndex), out saveSlotLabelTexts[i]);
                SetLayout(saveSlotButtons[i].gameObject, 680f, 90f);
            }

            loadGameBackButton = CreateLocalizedButton("Load Game Back", panel, "Back", "Indietro", ReturnFromLoadGame, out loadGameBackLabel);
            SetAnchoredRect(loadGameBackButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.11f), new Vector2(0.5f, 0.11f), new Vector2(280f, 60f), Vector2.zero);
        }

        private void BuildCreditsMenu(Transform parent)
        {
            var panel = CreatePanel("Credits Frame", parent, panelColor);
            SetAnchoredRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(880f, 620f), Vector2.zero);

            creditsTitleText = CreateLocalizedText("Credits Title", panel, "Credits", "Crediti", 42, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(creditsTitleText.rectTransform, new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.84f), new Vector2(620f, 68f), Vector2.zero);

            var scrollObject = new GameObject("Credits Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollObject.transform.SetParent(panel, false);
            SetAnchoredRect(scrollObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f), new Vector2(760f, 360f), Vector2.zero);

            var scrollImage = scrollObject.GetComponent<Image>();
            scrollImage.color = new Color(0.045f, 0.055f, 0.07f, 0.72f);

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportObject.transform.SetParent(scrollObject.transform, false);
            StretchToParent(viewportObject.GetComponent<RectTransform>());

            creditsBodyText = CreateText("Credits Body", viewportObject.transform, BuildCreditsBody(), 21, paleTextColor, TextAnchor.UpperLeft, FontStyle.Normal);
            creditsBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            creditsBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            creditsBodyText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            RectTransform creditsBodyRect = creditsBodyText.rectTransform;
            creditsBodyRect.anchorMin = new Vector2(0f, 1f);
            creditsBodyRect.anchorMax = new Vector2(1f, 1f);
            creditsBodyRect.pivot = new Vector2(0.5f, 1f);
            creditsBodyRect.offsetMin = new Vector2(28f, -900f);
            creditsBodyRect.offsetMax = new Vector2(-28f, -18f);

            var scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportObject.GetComponent<RectTransform>();
            scrollRect.content = creditsBodyRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            creditsBackButton = CreateLocalizedButton("Credits Back", panel, "Back", "Indietro", ReturnFromCredits, out creditsBackLabel);
            SetAnchoredRect(creditsBackButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.12f), new Vector2(280f, 60f), Vector2.zero);
        }

        private void BuildConfirmationDialog(Transform parent)
        {
            var dimmer = CreatePanel("Confirmation Dimmer", parent, new Color(0f, 0f, 0f, 0.62f));
            StretchToParent(dimmer);

            var dialog = CreatePanel("Confirmation Frame", parent, new Color(0.065f, 0.075f, 0.09f, 0.98f));
            SetAnchoredRect(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700f, 360f), Vector2.zero);

            confirmationTitleText = CreateText("Confirmation Title", dialog, string.Empty, 34, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(confirmationTitleText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(580f, 58f), Vector2.zero);

            confirmationBodyText = CreateText("Confirmation Body", dialog, string.Empty, 23, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(confirmationBodyText.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(580f, 90f), Vector2.zero);

            var buttons = new GameObject("Confirmation Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttons.transform.SetParent(dialog, false);
            SetAnchoredRect(buttons.GetComponent<RectTransform>(), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), new Vector2(470f, 60f), Vector2.zero);

            var layout = buttons.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = true;

            confirmationConfirmButton = CreateButton("Confirmation Confirm", buttons.transform, ConfirmDialogAction, out confirmationConfirmLabel);
            confirmationCancelButton = CreateButton("Confirmation Cancel", buttons.transform, CancelConfirmationDialog, out confirmationCancelLabel);
        }

        private void BuildDisplayConfirmationDialog(Transform parent)
        {
            displayConfirmDialogGroup = CreateGroup("Display Confirmation Dialog", parent);

            var dimmer = CreatePanel("Display Confirmation Dimmer", displayConfirmDialogGroup.transform, new Color(0f, 0f, 0f, 0.62f));
            StretchToParent(dimmer);

            var dialog = CreatePanel("Display Confirmation Frame", displayConfirmDialogGroup.transform, new Color(0.065f, 0.075f, 0.09f, 0.98f));
            SetAnchoredRect(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(720f, 360f), Vector2.zero);

            displayConfirmTitleText = CreateLocalizedText("Display Confirmation Title", dialog, "Confirm Display Settings", "Conferma impostazioni display", 32, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(displayConfirmTitleText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(620f, 58f), Vector2.zero);

            displayConfirmBodyText = CreateText("Display Confirmation Body", dialog, string.Empty, 23, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(displayConfirmBodyText.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(590f, 90f), Vector2.zero);

            var buttons = new GameObject("Display Confirmation Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttons.transform.SetParent(dialog, false);
            SetAnchoredRect(buttons.GetComponent<RectTransform>(), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), new Vector2(470f, 60f), Vector2.zero);

            var layout = buttons.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = true;

            displayConfirmKeepButton = CreateLocalizedButton("Keep Display Settings", buttons.transform, "Keep", "Mantieni", KeepDisplaySettings, out displayConfirmKeepLabel);
            displayConfirmRevertButton = CreateLocalizedButton("Revert Display Settings", buttons.transform, "Revert", "Ripristina", RevertDisplaySettingsAfterTimeout, out displayConfirmRevertLabel);
        }

        private void BuildUnsavedDialog(Transform parent)
        {
            unsavedDialogGroup = CreateGroup("Unsaved Changes Dialog", parent);

            var dimmer = CreatePanel("Unsaved Dimmer", unsavedDialogGroup.transform, new Color(0f, 0f, 0f, 0.62f));
            StretchToParent(dimmer);

            var dialog = CreatePanel("Unsaved Dialog Frame", unsavedDialogGroup.transform, new Color(0.065f, 0.075f, 0.09f, 0.98f));
            SetAnchoredRect(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(680f, 360f), Vector2.zero);

            unsavedTitleText = CreateLocalizedText("Unsaved Title", dialog, "Unsaved Changes", "Modifiche non salvate", 34, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(unsavedTitleText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(560f, 58f), Vector2.zero);

            unsavedBodyText = CreateLocalizedText("Unsaved Body", dialog,
                "You changed settings without applying them. What do you want to do?",
                "Hai modificato le impostazioni senza confermarle. Cosa vuoi fare?",
                23, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(unsavedBodyText.rectTransform, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(560f, 90f), Vector2.zero);

            var buttons = new GameObject("Unsaved Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttons.transform.SetParent(dialog, false);
            SetAnchoredRect(buttons.GetComponent<RectTransform>(), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), new Vector2(600f, 60f), Vector2.zero);

            var layout = buttons.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = true;

            unsavedApplyButton = CreateLocalizedButton("Unsaved Apply Button", buttons.transform, "Apply", "Conferma", ApplyPendingBackPage, out unsavedApplyLabel);
            unsavedDiscardButton = CreateLocalizedButton("Unsaved Discard Button", buttons.transform, "Discard", "Scarta", DiscardPendingBackPage, out unsavedDiscardLabel);
            unsavedCancelButton = CreateLocalizedButton("Unsaved Cancel Button", buttons.transform, "Cancel", "Annulla", CancelPendingBackPage, out unsavedCancelLabel);
        }

        private CanvasGroup CreateSettingsPage(SettingsPage page, Transform parent, string titleEnglish, string titleItalian, string helpEnglish, string helpItalian, out RectTransform content)
        {
            var group = CreateGroup(titleEnglish + " Page", parent);
            pageGroups[page] = group;
            pageDefaultHelp[page] = new HelpCopy(helpEnglish, helpItalian);

            var panel = CreatePanel(titleEnglish + " Frame", group.transform, panelColor);
            SetAnchoredRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1180f, 840f), Vector2.zero);

            var title = CreateLocalizedText(titleEnglish + " Title", panel, titleEnglish, titleItalian, 38, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(title.rectTransform, new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.92f), new Vector2(760f, 58f), Vector2.zero);

            var contentObject = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentObject.transform.SetParent(panel, false);
            content = contentObject.GetComponent<RectTransform>();
            SetAnchoredRect(content, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(980f, 545f), Vector2.zero);

            var contentLayout = contentObject.GetComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 6f;
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;
            contentLayout.childForceExpandWidth = true;

            var helpPanel = CreatePanel("Help Panel", panel, new Color(0.045f, 0.055f, 0.07f, 0.92f));
            SetAnchoredRect(helpPanel, new Vector2(0.5f, 0.17f), new Vector2(0.5f, 0.17f), new Vector2(980f, 96f), Vector2.zero);

            var helpText = CreateText("Help Text", helpPanel, string.Empty, 22, paleTextColor, TextAnchor.MiddleLeft, FontStyle.Normal);
            SetAnchoredRect(helpText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(920f, 72f), Vector2.zero);
            pageHelpTexts[page] = helpText;

            var dirtyText = CreateText("Dirty State", panel, string.Empty, 20, goldColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(dirtyText.rectTransform, new Vector2(0.5f, 0.09f), new Vector2(0.5f, 0.09f), new Vector2(380f, 34f), Vector2.zero);
            pageDirtyTexts[page] = dirtyText;

            var buttons = new GameObject("Page Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            buttons.transform.SetParent(panel, false);
            SetAnchoredRect(buttons.GetComponent<RectTransform>(), new Vector2(0.5f, 0.035f), new Vector2(0.5f, 0.035f), new Vector2(520f, 60f), Vector2.zero);

            var buttonLayout = buttons.GetComponent<HorizontalLayoutGroup>();
            buttonLayout.spacing = 18f;
            buttonLayout.childAlignment = TextAnchor.MiddleCenter;
            buttonLayout.childControlHeight = true;
            buttonLayout.childControlWidth = true;
            buttonLayout.childForceExpandHeight = true;
            buttonLayout.childForceExpandWidth = true;

            var applyButton = CreateLocalizedButton(titleEnglish + " Apply Button", buttons.transform, "Apply", "Conferma", () => ApplySettingsPage(page), out _);
            var backButton = CreateLocalizedButton(titleEnglish + " Back Button", buttons.transform, "Back", "Indietro", () => TryBackFromSettingsPage(page), out _);
            pageApplyButtons[page] = applyButton;
            pageBackButtons[page] = backButton;
            AttachHelp(applyButton.gameObject, "Saves and applies the settings on this page.", "Salva e applica le impostazioni di questa pagina.");
            AttachHelp(backButton.gameObject, "Returns to the settings hub. If there are unsaved changes, you will be asked what to do.", "Torna all'hub impostazioni. Se ci sono modifiche non salvate, verra mostrato un avviso.");

            pageFirstSelectables[page] = applyButton;
            ShowGroup(group, false);
            return group;
        }

        private Slider CreateSliderRow(RectTransform parent, string labelEnglish, string labelItalian, string helpEnglish, string helpItalian, float min, float max, UnityAction<float> onChanged, out Text valueText)
        {
            var row = CreateSettingRow(parent, labelEnglish + " Row", labelEnglish, labelItalian, helpEnglish, helpItalian);
            var slider = CreateSlider(labelEnglish + " Slider", row, min, max, onChanged);
            valueText = CreateText("Value", row, string.Empty, 22, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetLayout(valueText.gameObject, 110f, 36f);
            AttachHelp(slider.gameObject, helpEnglish, helpItalian);
            return slider;
        }

        private Button CreateOptionRow(RectTransform parent, string labelEnglish, string labelItalian, string helpEnglish, string helpItalian, UnityAction onClick, out Text valueText)
        {
            var row = CreateSettingRow(parent, labelEnglish + " Row", labelEnglish, labelItalian, helpEnglish, helpItalian);
            var button = CreateButton(labelEnglish + " Value Button", row, onClick, out valueText);
            SetLayout(button.gameObject, 360f, 36f);
            AttachHelp(button.gameObject, helpEnglish, helpItalian);
            return button;
        }

        private Button CreateBindingRow(RectTransform parent, BindingDefinition binding, BindingDevice device, int bindingIndex, out Text valueText)
        {
            var row = CreateSettingRow(parent, binding.id + " Binding Row", binding.labelEnglish, binding.labelItalian, binding.helpEnglish, binding.helpItalian);
            valueText = CreateText("Current Binding", row, string.Empty, 22, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetLayout(valueText.gameObject, 270f, 36f);

            var rebindButton = CreateLocalizedButton("Rebind " + binding.id, row, "Rebind", "Riassegna", () => BeginRebind(device, bindingIndex), out _);
            SetLayout(rebindButton.gameObject, 170f, 36f);
            AttachHelp(rebindButton.gameObject, binding.helpEnglish, binding.helpItalian);
            return rebindButton;
        }

        private RectTransform CreateSettingRow(Transform parent, string name, string labelEnglish, string labelItalian, string helpEnglish, string helpItalian)
        {
            var rowObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(EventTrigger));
            rowObject.transform.SetParent(parent, false);

            var image = rowObject.GetComponent<Image>();
            image.color = rowColor;
            image.raycastTarget = true;

            var layoutElement = rowObject.GetComponent<LayoutElement>();
            layoutElement.preferredHeight = 38f;
            layoutElement.minHeight = 36f;

            var layout = rowObject.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 4, 4);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;

            var label = CreateLocalizedText("Label", rowObject.transform, labelEnglish, labelItalian, 22, paleTextColor, TextAnchor.MiddleLeft, FontStyle.Normal);
            SetLayout(label.gameObject, 380f, 36f);
            AttachHelp(rowObject, helpEnglish, helpItalian);

            return rowObject.GetComponent<RectTransform>();
        }

        private Slider CreateSlider(string name, Transform parent, float min, float max, UnityAction<float> onChanged)
        {
            var sliderObject = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            sliderObject.transform.SetParent(parent, false);
            SetLayout(sliderObject, 360f, 36f);

            var background = CreatePanel("Background", sliderObject.transform, new Color(0.16f, 0.18f, 0.2f, 1f));
            background.anchorMin = new Vector2(0f, 0.5f);
            background.anchorMax = new Vector2(1f, 0.5f);
            background.offsetMin = new Vector2(0f, -5f);
            background.offsetMax = new Vector2(0f, 5f);

            var fillAreaObject = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObject.transform.SetParent(sliderObject.transform, false);
            var fillArea = fillAreaObject.GetComponent<RectTransform>();
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(0f, -5f);
            fillArea.offsetMax = new Vector2(0f, 5f);

            var fill = CreatePanel("Fill", fillAreaObject.transform, goldColor);
            StretchToParent(fill);

            var handle = CreatePanel("Handle", sliderObject.transform, paleTextColor);
            SetAnchoredRect(handle, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 30f), Vector2.zero);

            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private void ShowMainMenu()
        {
            hasEnteredMainMenu = true;
            ShowGroup(splashGroup, false);
            ShowGroup(settingsGroup, false);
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
                continueButton.interactable = hasSave;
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
            ShowGroup(settingsGroup, true);
            ShowSettingsHub();
        }

        private void ShowLoadGameMenu()
        {
            saveSlotMenuMode = SaveSlotMenuMode.LoadGame;
            RefreshSaveSlots();
            RefreshLoadGameSlots();
            ShowGroup(menuGroup, false);
            ShowGroup(loadGameGroup, true);
            SelectSelectable(GetFirstInteractableSaveSlotButton());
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
            ShowGroup(creditsGroup, true);
        }

        private void ReturnFromCredits()
        {
            PlayUiBack();
            ShowMainMenu();
            SelectSelectable(creditsButton);
        }

        private void ShowSettingsHub()
        {
            CancelRebind();
            HideAllSettingsPages();
            ShowGroup(settingsHubGroup, true);
            ShowGroup(unsavedDialogGroup, false);
            UpdateLanguageButtonState();
            SelectSelectable(audioCategoryButton);
        }

        private void OpenSettingsPage(SettingsPage page)
        {
            CancelRebind();
            ShowGroup(settingsHubGroup, false);
            HideAllSettingsPages();
            RefreshPageControls(page);
            SetPageHelp(page, pageDefaultHelp[page]);
            ShowGroup(pageGroups[page], true);
            UpdateDirtyState(page);
            SelectSelectable(pageFirstSelectables[page]);
        }

        private void HideAllSettingsPages()
        {
            foreach (CanvasGroup pageGroup in pageGroups.Values)
            {
                ShowGroup(pageGroup, false);
            }
        }

        private void TryBackFromSettingsPage(SettingsPage page)
        {
            CancelRebind();
            if (IsPageDirty(page))
            {
                pendingBackPage = page;
                ShowGroup(unsavedDialogGroup, true);
                return;
            }

            ShowSettingsHub();
        }

        private void ApplyPendingBackPage()
        {
            if (pendingBackPage.HasValue)
            {
                ApplySettingsPage(pendingBackPage.Value);
            }

            pendingBackPage = null;
            ShowGroup(unsavedDialogGroup, false);
            ShowSettingsHub();
        }

        private void DiscardPendingBackPage()
        {
            if (pendingBackPage.HasValue)
            {
                RevertPage(pendingBackPage.Value);
                SetPageHelp(pendingBackPage.Value, new HelpCopy("Changes discarded.", "Modifiche scartate."));
                SetStatus(TextToken.ChangesDiscarded);
            }

            pendingBackPage = null;
            ShowGroup(unsavedDialogGroup, false);
            ShowSettingsHub();
        }

        private void CancelPendingBackPage()
        {
            pendingBackPage = null;
            ShowGroup(unsavedDialogGroup, false);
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
                    "Questo slot contiene gia progressi. Avviare una nuova partita lo sovrascrivera.",
                    "Overwrite",
                    "Sovrascrivi",
                    () => StartNewGameInSlot(pendingNewGameSlotIndex));
                return;
            }

            ShowConfirmation(
                "Start New Game",
                "Nuova partita",
                "A save slot will be used for this new game. Continue?",
                "Uno slot salvataggio verra usato per questa nuova partita. Continuare?",
                "Start",
                "Avvia",
                () => StartNewGameInSlot(pendingNewGameSlotIndex));
        }

        private void StartNewGameInSlot(int slotIndex)
        {
            CreateOrUpdateSaveSlot(slotIndex, defaultLocationName);
            RefreshSaveSlots();
            RefreshMainMenuState();
            SetStatus(TextToken.StartingNewGame);
            newGameRequested.Invoke();
            LaunchGameScene(newGameSceneName, slotIndex);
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
            if (slotIndex < 0 || slotIndex >= saveSlots.Length || saveSlots[slotIndex] == null || !saveSlots[slotIndex].exists)
            {
                SetStatus(TextToken.SaveUnavailable);
                return;
            }

            GameSaveManager.SetActiveSlot(slotIndex);
            SetStatus(TextToken.LoadingGame);
            loadGameRequested.Invoke();
            LaunchGameScene(loadGameSceneName, slotIndex);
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
                ExitGame);
        }

        private void ExitGame()
        {
            SetStatus(TextToken.QuittingGame);
            exitGameRequested.Invoke();
            Time.timeScale = 1f;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ApplySettingsPage(SettingsPage page)
        {
            bool wasDirty = IsPageDirty(page);
            if (page == SettingsPage.Display && wasDirty)
            {
                displayRollbackSettings = savedSettings.Clone();
            }

            CopyPage(draftSettings, savedSettings, page);
            SaveSettings(savedSettings);
            ApplyPageSettings(savedSettings, page);
            RefreshPageControls(page);
            UpdateDirtyState(page);
            SetPageHelp(page, new HelpCopy("Settings applied.", "Impostazioni confermate."));
            SetStatus(TextToken.SettingsApplied);

            if (page == SettingsPage.Display && wasDirty)
            {
                ShowDisplayConfirmation();
            }
        }

        private void RevertPage(SettingsPage page)
        {
            CopyPage(savedSettings, draftSettings, page);
            RefreshPageControls(page);
            UpdateDirtyState(page);
        }

        private void ApplyAllSettings(GameSettingsData settings)
        {
            ApplyPageSettings(settings, SettingsPage.Audio);
            ApplyPageSettings(settings, SettingsPage.Gameplay);
            ApplyPageSettings(settings, SettingsPage.Graphics);
            ApplyPageSettings(settings, SettingsPage.Display);
            ApplyPageSettings(settings, SettingsPage.Keyboard);
            ApplyPageSettings(settings, SettingsPage.Controller);
            ApplyPageSettings(settings, SettingsPage.Accessibility);
        }

        private void ApplyPageSettings(GameSettingsData settings, SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Audio:
                    AudioListener.volume = settings.masterVolume;
                    ApplyAudioMixerSettings(settings);
                    ApplyAudioOutputDevice(settings);
                    break;
                case SettingsPage.Graphics:
                    ApplyGraphicsSettings(settings);
                    break;
                case SettingsPage.Display:
                    ApplyDisplaySettings(settings);
                    break;
                case SettingsPage.Keyboard:
                    ApplyBindingOverrides(settings, BindingDevice.Keyboard);
                    break;
                case SettingsPage.Controller:
                    ApplyBindingOverrides(settings, BindingDevice.Controller);
                    break;
                case SettingsPage.Accessibility:
                    ApplyAccessibilitySettings(settings);
                    break;
            }
        }

        private void ApplyAudioMixerSettings(GameSettingsData settings)
        {
            if (audioMixer == null)
            {
                return;
            }

            SetMixerVolume(masterVolumeParameter, settings.masterVolume);
            SetMixerVolume(musicVolumeParameter, settings.musicVolume);
            SetMixerVolume(sfxVolumeParameter, settings.sfxVolume);
        }

        private void SetMixerVolume(string parameterName, float volume)
        {
            if (string.IsNullOrEmpty(parameterName))
            {
                return;
            }

            float decibels = volume <= 0.001f ? -80f : Mathf.Log10(Mathf.Clamp01(volume)) * 20f;
            audioMixer.SetFloat(parameterName, decibels);
        }

        private void ApplyAudioOutputDevice(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            RefreshAudioOutputDevices();
            ResolveAudioOutputSelection(settings);
            AudioOutputDeviceInfo device = GetAudioOutputDevice(settings.audioOutputIndex);
            if (audioOutputDeviceProvider == null || device == null)
            {
                return;
            }

            if (!audioOutputDeviceProvider.ApplyOutputDevice(device, out string error) && !string.IsNullOrEmpty(error))
            {
                Debug.LogWarning("Could not apply audio output device '" + device.displayName + "': " + error);
            }
        }

        private void ApplyAccessibilitySettings(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            float scale = TextScaleValues[Mathf.Clamp(settings.textScaleIndex, 0, TextScaleValues.Length - 1)];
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

                if (settings.highContrast)
                {
                    binding.text.color = IsAccentColor(binding.baseColor) ? Color.yellow : Color.white;
                }
                else
                {
                    binding.text.color = binding.baseColor;
                }
            }
        }

        private bool IsAccentColor(Color color)
        {
            return color.r > 0.75f && color.g > 0.55f && color.b < 0.5f;
        }

        private void ApplyGraphicsSettings(GameSettingsData settings)
        {
            int qualityCount = GetQualityOptionCount();
            if (qualityCount > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(settings.qualityIndex, 0, qualityCount - 1), true);
            }

            QualitySettings.shadowResolution = ToUnityShadowResolution(settings.shadowQualityIndex);
            QualitySettings.shadows = settings.shadowsEnabled
                ? (settings.shadowQualityIndex <= 0 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All)
                : UnityEngine.ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = settings.anisotropicFiltering ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.antiAliasing = settings.antiAliasing ? 4 : 0;

            UniversalRenderPipelineAsset urpAsset = GetCurrentUniversalRenderPipelineAsset();
            if (urpAsset != null)
            {
                urpAsset.renderScale = Mathf.Clamp(settings.renderScale, 0.5f, 1.5f);
                urpAsset.msaaSampleCount = settings.antiAliasing ? 4 : 1;
                int shadowMapSize = ShadowMapSizes[Mathf.Clamp(settings.shadowQualityIndex, 0, ShadowMapSizes.Length - 1)];
                urpAsset.mainLightShadowmapResolution = shadowMapSize;
                urpAsset.additionalLightsShadowmapResolution = shadowMapSize;
            }
        }

        private void ApplyDisplaySettings(GameSettingsData settings)
        {
            RefreshDisplayOptions();
            settings.resolutionIndex = Mathf.Clamp(settings.resolutionIndex, 0, Mathf.Max(0, resolutionOptions.Count - 1));
            settings.displayIndex = Mathf.Clamp(settings.displayIndex, 0, Mathf.Max(0, displayOptions.Count - 1));
            settings.screenModeIndex = Mathf.Clamp(settings.screenModeIndex, 0, ScreenModeValues.Length - 1);
            settings.fpsCapIndex = Mathf.Clamp(settings.fpsCapIndex, 0, FpsValues.Length - 1);

            if (displayOptions.Count > 0 && settings.displayIndex < displayOptions.Count)
            {
                DisplayInfo displayInfo = displayOptions[settings.displayIndex];
                Screen.MoveMainWindowTo(displayInfo, Vector2Int.zero);
            }

            if (resolutionOptions.Count > 0)
            {
                Resolution resolution = resolutionOptions[settings.resolutionIndex];
                Screen.SetResolution(resolution.width, resolution.height, ScreenModeValues[settings.screenModeIndex]);
            }

            QualitySettings.vSyncCount = settings.vsync ? 1 : 0;
            Application.targetFrameRate = settings.vsync ? -1 : FpsValues[settings.fpsCapIndex];
        }

        private void ShowDisplayConfirmation()
        {
            displayConfirmationActive = true;
            displayConfirmationDeadline = Time.unscaledTime + 10f;
            ShowGroup(displayConfirmDialogGroup, true);
        }

        private void KeepDisplaySettings()
        {
            displayConfirmationActive = false;
            displayRollbackSettings = null;
            ShowGroup(displayConfirmDialogGroup, false);
        }

        private void RevertDisplaySettingsAfterTimeout()
        {
            if (displayRollbackSettings == null)
            {
                KeepDisplaySettings();
                return;
            }

            CopyPage(displayRollbackSettings, savedSettings, SettingsPage.Display);
            CopyPage(displayRollbackSettings, draftSettings, SettingsPage.Display);
            SaveSettings(savedSettings);
            ApplyDisplaySettings(savedSettings);
            RefreshDisplayControls();
            UpdateDirtyState(SettingsPage.Display);
            displayConfirmationActive = false;
            displayRollbackSettings = null;
            ShowGroup(displayConfirmDialogGroup, false);
            SetPageHelp(SettingsPage.Display, new HelpCopy("Display settings reverted.", "Impostazioni display ripristinate."));
        }

        private void ApplyBindingOverrides(GameSettingsData settings, BindingDevice device)
        {
            if (InputSystem.actions == null)
            {
                return;
            }

            if (device == BindingDevice.Keyboard)
            {
                for (int i = 0; i < KeyboardBindings.Length; i++)
                {
                    ApplyBindingOverride(KeyboardBindings[i], "Keyboard&Mouse", settings.keyboardBindings[i]);
                }
            }
            else
            {
                ApplyBindingOverride("Move", null, "Gamepad", ControllerMoveOptions[Mathf.Clamp(settings.controllerMoveIndex, 0, ControllerMoveOptions.Length - 1)]);
                ApplyBindingOverride("Look", null, "Gamepad", ControllerLookOptions[Mathf.Clamp(settings.controllerLookIndex, 0, ControllerLookOptions.Length - 1)]);

                for (int i = 0; i < ControllerBindings.Length; i++)
                {
                    ApplyBindingOverride(ControllerBindings[i], "Gamepad", settings.controllerBindings[i]);
                }
            }
        }

        private void ApplyBindingOverride(BindingDefinition binding, string group, string path)
        {
            ApplyBindingOverride(binding.actionName, binding.partName, group, path);
        }

        private void ApplyBindingOverride(string actionName, string partName, string group, string path)
        {
            InputAction action = InputSystem.actions.FindAction(actionName, false);
            if (action == null)
            {
                return;
            }

            int bindingIndex = FindBindingIndex(action, group, partName);
            if (bindingIndex >= 0)
            {
                action.ApplyBindingOverride(bindingIndex, path);
            }
        }

        private int FindBindingIndex(InputAction action, string group, string partName)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(group) && (string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(group)))
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(partName) && !string.Equals(binding.name, partName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return i;
            }

            return -1;
        }

        private void BeginRebind(BindingDevice device, int bindingIndex)
        {
            CancelRebind();
            pendingRebindDevice = device;
            pendingRebindIndex = bindingIndex;
            SetStatus(TextToken.ListeningForBinding);
            RefreshBindingListeningText();

            rebindSubscription = InputSystem.onAnyButtonPress
                .Where(IsValidControlForPendingRebind)
                .CallOnce(CompleteRebind);
        }

        private bool IsValidControlForPendingRebind(InputControl control)
        {
            if (control == null)
            {
                return false;
            }

            if (pendingRebindDevice == BindingDevice.Keyboard)
            {
                return control.device is Keyboard || control.device is Mouse;
            }

            return control.device is Gamepad || control.device is Joystick;
        }

        private void CompleteRebind(InputControl control)
        {
            string path = control.path;
            if (pendingRebindDevice == BindingDevice.Keyboard && pendingRebindIndex >= 0 && pendingRebindIndex < draftSettings.keyboardBindings.Length)
            {
                if (HasBindingConflict(draftSettings.keyboardBindings, pendingRebindIndex, path))
                {
                    SetStatus(TextToken.BindingConflict);
                    FinishRebindWithoutChange();
                    return;
                }

                draftSettings.keyboardBindings[pendingRebindIndex] = path;
                RefreshKeyboardBindingControls();
                UpdateDirtyState(SettingsPage.Keyboard);
            }
            else if (pendingRebindDevice == BindingDevice.Controller && pendingRebindIndex >= 0 && pendingRebindIndex < draftSettings.controllerBindings.Length)
            {
                if (HasBindingConflict(draftSettings.controllerBindings, pendingRebindIndex, path))
                {
                    SetStatus(TextToken.BindingConflict);
                    FinishRebindWithoutChange();
                    return;
                }

                draftSettings.controllerBindings[pendingRebindIndex] = path;
                RefreshControllerBindingControls();
                UpdateDirtyState(SettingsPage.Controller);
            }

            FinishRebindWithoutChange();
        }

        private void FinishRebindWithoutChange()
        {
            pendingRebindIndex = -1;
            rebindSubscription?.Dispose();
            rebindSubscription = null;
            RefreshKeyboardBindingControls();
            RefreshControllerBindingControls();
        }

        private bool HasBindingConflict(string[] bindings, int currentIndex, string path)
        {
            for (int i = 0; i < bindings.Length; i++)
            {
                if (i != currentIndex && string.Equals(bindings[i], path, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void ResetKeyboardBindings()
        {
            CancelRebind();
            for (int i = 0; i < KeyboardBindings.Length; i++)
            {
                draftSettings.keyboardBindings[i] = KeyboardBindings[i].defaultPath;
            }

            RefreshKeyboardBindingControls();
            UpdateDirtyState(SettingsPage.Keyboard);
            SetStatus(TextToken.BindingReset);
        }

        private void ResetControllerBindings()
        {
            CancelRebind();
            draftSettings.controllerMoveIndex = 0;
            draftSettings.controllerLookIndex = 0;
            for (int i = 0; i < ControllerBindings.Length; i++)
            {
                draftSettings.controllerBindings[i] = ControllerBindings[i].defaultPath;
            }

            RefreshControllerBindingControls();
            UpdateDirtyState(SettingsPage.Controller);
            SetStatus(TextToken.BindingReset);
        }

        private void CancelCurrentRebindFromButton()
        {
            CancelRebind();
            SetStatus(TextToken.BindingCanceled);
        }

        private void CancelRebind()
        {
            if (rebindSubscription != null)
            {
                rebindSubscription.Dispose();
                rebindSubscription = null;
            }

            pendingRebindIndex = -1;
            RefreshKeyboardBindingControls();
            RefreshControllerBindingControls();
        }

        private void RefreshBindingListeningText()
        {
            string text = language == MainMenuLanguage.Italian ? "Premi un input..." : "Press an input...";
            if (pendingRebindDevice == BindingDevice.Keyboard && keyboardBindingValueTexts != null && pendingRebindIndex >= 0 && pendingRebindIndex < keyboardBindingValueTexts.Length)
            {
                keyboardBindingValueTexts[pendingRebindIndex].text = text;
            }
            else if (pendingRebindDevice == BindingDevice.Controller && controllerBindingValueTexts != null && pendingRebindIndex >= 0 && pendingRebindIndex < controllerBindingValueTexts.Length)
            {
                controllerBindingValueTexts[pendingRebindIndex].text = text;
            }
        }

        private void RefreshPageControls(SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Audio:
                    RefreshAudioControls();
                    break;
                case SettingsPage.Gameplay:
                    RefreshGameplayControls();
                    break;
                case SettingsPage.Graphics:
                    RefreshGraphicsControls();
                    break;
                case SettingsPage.Display:
                    RefreshDisplayControls();
                    break;
                case SettingsPage.Keyboard:
                    RefreshKeyboardBindingControls();
                    break;
                case SettingsPage.Controller:
                    RefreshControllerBindingControls();
                    break;
                case SettingsPage.Accessibility:
                    RefreshAccessibilityControls();
                    break;
            }
        }

        private void RefreshAudioControls()
        {
            if (draftSettings == null)
            {
                return;
            }

            masterVolumeSlider?.SetValueWithoutNotify(draftSettings.masterVolume);
            musicVolumeSlider?.SetValueWithoutNotify(draftSettings.musicVolume);
            sfxVolumeSlider?.SetValueWithoutNotify(draftSettings.sfxVolume);
            uiSubmitVolumeSlider?.SetValueWithoutNotify(draftSettings.uiSubmitVolume);
            uiBackVolumeSlider?.SetValueWithoutNotify(draftSettings.uiBackVolume);
            uiHoverVolumeSlider?.SetValueWithoutNotify(draftSettings.uiHoverVolume);
            uiErrorVolumeSlider?.SetValueWithoutNotify(draftSettings.uiErrorVolume);
            SetText(masterVolumeValueText, FormatPercent(draftSettings.masterVolume));
            SetText(musicVolumeValueText, FormatPercent(draftSettings.musicVolume));
            SetText(sfxVolumeValueText, FormatPercent(draftSettings.sfxVolume));
            SetText(uiSubmitVolumeValueText, FormatPercent(draftSettings.uiSubmitVolume));
            SetText(uiBackVolumeValueText, FormatPercent(draftSettings.uiBackVolume));
            SetText(uiHoverVolumeValueText, FormatPercent(draftSettings.uiHoverVolume));
            SetText(uiErrorVolumeValueText, FormatPercent(draftSettings.uiErrorVolume));
            if (audioOutputDevices.Count == 0)
            {
                RefreshAudioOutputDevices();
            }

            ResolveAudioOutputSelection(draftSettings);
            AudioOutputDeviceInfo audioOutput = GetAudioOutputDevice(draftSettings.audioOutputIndex);
            string audioOutputLabel = audioOutput != null ? audioOutput.displayName : "System Default";
            SetText(audioOutputValueText, Localize(audioOutputLabel, audioOutputLabel));
        }

        private void RefreshAudioOutputDevices()
        {
            audioOutputDevices.Clear();
            if (audioOutputDeviceProvider != null)
            {
                List<AudioOutputDeviceInfo> devices = audioOutputDeviceProvider.GetOutputDevices();
                if (devices != null)
                {
                    for (int i = 0; i < devices.Count; i++)
                    {
                        if (devices[i] != null)
                        {
                            audioOutputDevices.Add(devices[i]);
                        }
                    }
                }
            }

            if (audioOutputDevices.Count == 0)
            {
                audioOutputDevices.Add(new AudioOutputDeviceInfo
                {
                    id = string.Empty,
                    displayName = "System Default",
                    isSystemDefault = true,
                    canApply = true
                });
            }
        }

        private int GetAudioOutputOptionCount()
        {
            return Mathf.Max(1, audioOutputDevices.Count);
        }

        private AudioOutputDeviceInfo GetAudioOutputDevice(int index)
        {
            if (audioOutputDevices.Count == 0)
            {
                RefreshAudioOutputDevices();
            }

            index = Mathf.Clamp(index, 0, Mathf.Max(0, audioOutputDevices.Count - 1));
            return audioOutputDevices.Count > 0 ? audioOutputDevices[index] : null;
        }

        private string GetAudioOutputDeviceId(int index)
        {
            AudioOutputDeviceInfo device = GetAudioOutputDevice(index);
            return device != null ? device.id : string.Empty;
        }

        private void ResolveAudioOutputSelection(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }

            if (audioOutputDevices.Count == 0)
            {
                RefreshAudioOutputDevices();
            }

            int resolvedIndex = -1;
            if (!string.IsNullOrEmpty(settings.audioOutputDeviceId))
            {
                for (int i = 0; i < audioOutputDevices.Count; i++)
                {
                    if (audioOutputDevices[i] != null && audioOutputDevices[i].id == settings.audioOutputDeviceId)
                    {
                        resolvedIndex = i;
                        break;
                    }
                }
            }

            if (resolvedIndex < 0)
            {
                resolvedIndex = Mathf.Clamp(settings.audioOutputIndex, 0, Mathf.Max(0, audioOutputDevices.Count - 1));
            }

            settings.audioOutputIndex = resolvedIndex;
            settings.audioOutputDeviceId = GetAudioOutputDeviceId(resolvedIndex);
        }

        private void RefreshGameplayControls()
        {
            SetText(autoAdvanceValueText, FormatOnOff(draftSettings.autoAdvanceDialogues));
        }

        private void RefreshGraphicsControls()
        {
            renderScaleSlider?.SetValueWithoutNotify(draftSettings.renderScale);
            SetText(graphicsQualityValueText, GetQualityLabel(draftSettings.qualityIndex));
            SetText(renderScaleValueText, Mathf.RoundToInt(draftSettings.renderScale * 100f) + "%");
            SetText(shadowQualityValueText, LocalizedOption(ShadowQualityEnglish, ShadowQualityItalian, draftSettings.shadowQualityIndex));
            SetText(shadowsValueText, FormatOnOff(draftSettings.shadowsEnabled));
            SetText(anisotropicValueText, FormatOnOff(draftSettings.anisotropicFiltering));
            SetText(antialiasingValueText, FormatOnOff(draftSettings.antiAliasing));
        }

        private void RefreshDisplayControls()
        {
            RefreshDisplayOptions();
            draftSettings.resolutionIndex = Mathf.Clamp(draftSettings.resolutionIndex, 0, Mathf.Max(0, resolutionOptions.Count - 1));
            draftSettings.displayIndex = Mathf.Clamp(draftSettings.displayIndex, 0, Mathf.Max(0, displayOptions.Count - 1));
            SetText(resolutionValueText, GetResolutionLabel(draftSettings.resolutionIndex));
            SetText(monitorValueText, GetMonitorLabel(draftSettings.displayIndex));
            SetText(screenModeValueText, GetScreenModeLabel(draftSettings.screenModeIndex));
            SetText(vsyncValueText, FormatOnOff(draftSettings.vsync));
            SetText(fpsValueText, GetFpsLabel(draftSettings.fpsCapIndex));
        }

        private void RefreshKeyboardBindingControls()
        {
            if (keyboardBindingValueTexts == null || draftSettings == null)
            {
                return;
            }

            SetText(keyboardResetValueText, Localize("Reset", "Ripristina"));
            SetText(keyboardCancelValueText, Localize("Cancel", "Annulla"));

            for (int i = 0; i < keyboardBindingValueTexts.Length; i++)
            {
                if (pendingRebindDevice == BindingDevice.Keyboard && pendingRebindIndex == i)
                {
                    continue;
                }

                SetText(keyboardBindingValueTexts[i], PathToDisplay(draftSettings.keyboardBindings[i]));
            }
        }

        private void RefreshControllerBindingControls()
        {
            if (draftSettings == null)
            {
                return;
            }

            SetText(controllerMoveValueText, PathToDisplay(ControllerMoveOptions[Mathf.Clamp(draftSettings.controllerMoveIndex, 0, ControllerMoveOptions.Length - 1)]));
            SetText(controllerLookValueText, PathToDisplay(ControllerLookOptions[Mathf.Clamp(draftSettings.controllerLookIndex, 0, ControllerLookOptions.Length - 1)]));
            SetText(controllerResetValueText, Localize("Reset", "Ripristina"));
            SetText(controllerCancelValueText, Localize("Cancel", "Annulla"));

            if (controllerBindingValueTexts == null)
            {
                return;
            }

            for (int i = 0; i < controllerBindingValueTexts.Length; i++)
            {
                if (pendingRebindDevice == BindingDevice.Controller && pendingRebindIndex == i)
                {
                    continue;
                }

                SetText(controllerBindingValueTexts[i], PathToDisplay(draftSettings.controllerBindings[i]));
            }
        }

        private void RefreshAccessibilityControls()
        {
            if (draftSettings == null)
            {
                return;
            }

            SetText(textScaleValueText, LocalizedOption(TextScaleEnglish, TextScaleItalian, draftSettings.textScaleIndex));
            SetText(inputSensitivityValueText, LocalizedOption(InputSensitivityEnglish, InputSensitivityItalian, draftSettings.inputSensitivityIndex));
            SetText(highContrastValueText, FormatOnOff(draftSettings.highContrast));
            SetText(reduceMotionValueText, FormatOnOff(draftSettings.reduceMotion));
            SetText(subtitlesValueText, FormatOnOff(draftSettings.subtitles));
        }

        private void UpdateDirtyState(SettingsPage page)
        {
            if (!pageDirtyTexts.TryGetValue(page, out Text dirtyText))
            {
                return;
            }

            dirtyText.text = IsPageDirty(page)
                ? Localize("Unsaved changes", "Modifiche non salvate")
                : string.Empty;
        }

        private bool IsPageDirty(SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Audio:
                    return !FloatEqual(draftSettings.masterVolume, savedSettings.masterVolume) ||
                           !FloatEqual(draftSettings.musicVolume, savedSettings.musicVolume) ||
                           !FloatEqual(draftSettings.sfxVolume, savedSettings.sfxVolume) ||
                           !FloatEqual(draftSettings.uiSubmitVolume, savedSettings.uiSubmitVolume) ||
                           !FloatEqual(draftSettings.uiBackVolume, savedSettings.uiBackVolume) ||
                           !FloatEqual(draftSettings.uiHoverVolume, savedSettings.uiHoverVolume) ||
                           !FloatEqual(draftSettings.uiErrorVolume, savedSettings.uiErrorVolume) ||
                           draftSettings.audioOutputIndex != savedSettings.audioOutputIndex ||
                           draftSettings.audioOutputDeviceId != savedSettings.audioOutputDeviceId;
                case SettingsPage.Gameplay:
                    return draftSettings.autoAdvanceDialogues != savedSettings.autoAdvanceDialogues;
                case SettingsPage.Graphics:
                    return draftSettings.qualityIndex != savedSettings.qualityIndex ||
                           !FloatEqual(draftSettings.renderScale, savedSettings.renderScale) ||
                           draftSettings.shadowQualityIndex != savedSettings.shadowQualityIndex ||
                           draftSettings.shadowsEnabled != savedSettings.shadowsEnabled ||
                           draftSettings.anisotropicFiltering != savedSettings.anisotropicFiltering ||
                           draftSettings.antiAliasing != savedSettings.antiAliasing;
                case SettingsPage.Display:
                    return draftSettings.resolutionIndex != savedSettings.resolutionIndex ||
                           draftSettings.displayIndex != savedSettings.displayIndex ||
                           draftSettings.screenModeIndex != savedSettings.screenModeIndex ||
                           draftSettings.vsync != savedSettings.vsync ||
                           draftSettings.fpsCapIndex != savedSettings.fpsCapIndex;
                case SettingsPage.Keyboard:
                    return !BindingsEqual(draftSettings.keyboardBindings, savedSettings.keyboardBindings);
                case SettingsPage.Controller:
                    return draftSettings.controllerMoveIndex != savedSettings.controllerMoveIndex ||
                           draftSettings.controllerLookIndex != savedSettings.controllerLookIndex ||
                           !BindingsEqual(draftSettings.controllerBindings, savedSettings.controllerBindings);
                case SettingsPage.Accessibility:
                    return draftSettings.textScaleIndex != savedSettings.textScaleIndex ||
                           draftSettings.inputSensitivityIndex != savedSettings.inputSensitivityIndex ||
                           draftSettings.highContrast != savedSettings.highContrast ||
                           draftSettings.reduceMotion != savedSettings.reduceMotion ||
                           draftSettings.subtitles != savedSettings.subtitles;
                default:
                    return false;
            }
        }

        private void CopyPage(GameSettingsData source, GameSettingsData target, SettingsPage page)
        {
            switch (page)
            {
                case SettingsPage.Audio:
                    target.masterVolume = source.masterVolume;
                    target.musicVolume = source.musicVolume;
                    target.sfxVolume = source.sfxVolume;
                    target.uiSubmitVolume = source.uiSubmitVolume;
                    target.uiBackVolume = source.uiBackVolume;
                    target.uiHoverVolume = source.uiHoverVolume;
                    target.uiErrorVolume = source.uiErrorVolume;
                    target.audioOutputIndex = source.audioOutputIndex;
                    target.audioOutputDeviceId = source.audioOutputDeviceId;
                    break;
                case SettingsPage.Gameplay:
                    target.autoAdvanceDialogues = source.autoAdvanceDialogues;
                    break;
                case SettingsPage.Graphics:
                    target.qualityIndex = source.qualityIndex;
                    target.renderScale = source.renderScale;
                    target.shadowQualityIndex = source.shadowQualityIndex;
                    target.shadowsEnabled = source.shadowsEnabled;
                    target.anisotropicFiltering = source.anisotropicFiltering;
                    target.antiAliasing = source.antiAliasing;
                    break;
                case SettingsPage.Display:
                    target.resolutionIndex = source.resolutionIndex;
                    target.displayIndex = source.displayIndex;
                    target.screenModeIndex = source.screenModeIndex;
                    target.vsync = source.vsync;
                    target.fpsCapIndex = source.fpsCapIndex;
                    break;
                case SettingsPage.Keyboard:
                    Array.Copy(source.keyboardBindings, target.keyboardBindings, target.keyboardBindings.Length);
                    break;
                case SettingsPage.Controller:
                    target.controllerMoveIndex = source.controllerMoveIndex;
                    target.controllerLookIndex = source.controllerLookIndex;
                    Array.Copy(source.controllerBindings, target.controllerBindings, target.controllerBindings.Length);
                    break;
                case SettingsPage.Accessibility:
                    target.textScaleIndex = source.textScaleIndex;
                    target.inputSensitivityIndex = source.inputSensitivityIndex;
                    target.highContrast = source.highContrast;
                    target.reduceMotion = source.reduceMotion;
                    target.subtitles = source.subtitles;
                    break;
            }
        }

        private GameSettingsData LoadSettings()
        {
            var settings = new GameSettingsData
            {
                masterVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.master", AudioListener.volume > 0f ? AudioListener.volume : 1f),
                musicVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.music", 1f),
                sfxVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.sfx", 1f),
                uiSubmitVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.ui_submit", 1f),
                uiBackVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.ui_back", 1f),
                uiHoverVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.ui_hover", 1f),
                uiErrorVolume = PlayerPrefs.GetFloat(SettingsPrefix + "audio.ui_error", 1f),
                audioOutputIndex = PlayerPrefs.GetInt(SettingsPrefix + "audio.output", 0),
                audioOutputDeviceId = PlayerPrefs.GetString(SettingsPrefix + "audio.output_device_id", string.Empty),
                autoAdvanceDialogues = PlayerPrefs.GetInt(SettingsPrefix + "game.auto_advance", 0) == 1,
                qualityIndex = PlayerPrefs.GetInt(SettingsPrefix + "graphics.quality", QualitySettings.GetQualityLevel()),
                renderScale = PlayerPrefs.GetFloat(SettingsPrefix + "graphics.render_scale", GetCurrentRenderScale()),
                shadowQualityIndex = PlayerPrefs.GetInt(SettingsPrefix + "graphics.shadow_quality", FromUnityShadowResolution(QualitySettings.shadowResolution)),
                shadowsEnabled = PlayerPrefs.GetInt(SettingsPrefix + "graphics.shadows", QualitySettings.shadows == UnityEngine.ShadowQuality.Disable ? 0 : 1) == 1,
                anisotropicFiltering = PlayerPrefs.GetInt(SettingsPrefix + "graphics.anisotropic", QualitySettings.anisotropicFiltering == AnisotropicFiltering.Disable ? 0 : 1) == 1,
                antiAliasing = PlayerPrefs.GetInt(SettingsPrefix + "graphics.antialiasing", QualitySettings.antiAliasing > 0 ? 1 : 0) == 1,
                resolutionIndex = PlayerPrefs.GetInt(SettingsPrefix + "display.resolution", FindCurrentResolutionIndex()),
                displayIndex = PlayerPrefs.GetInt(SettingsPrefix + "display.monitor", 0),
                screenModeIndex = PlayerPrefs.GetInt(SettingsPrefix + "display.mode", FindCurrentScreenModeIndex()),
                vsync = PlayerPrefs.GetInt(SettingsPrefix + "display.vsync", QualitySettings.vSyncCount > 0 ? 1 : 0) == 1,
                fpsCapIndex = PlayerPrefs.GetInt(SettingsPrefix + "display.fps", FindCurrentFpsIndex()),
                controllerMoveIndex = PlayerPrefs.GetInt(SettingsPrefix + "bindings.controller.move", 0),
                controllerLookIndex = PlayerPrefs.GetInt(SettingsPrefix + "bindings.controller.look", 0),
                textScaleIndex = PlayerPrefs.GetInt(SettingsPrefix + "accessibility.text_scale", 1),
                inputSensitivityIndex = PlayerPrefs.GetInt(SettingsPrefix + "accessibility.input_sensitivity", 1),
                highContrast = PlayerPrefs.GetInt(SettingsPrefix + "accessibility.high_contrast", 0) == 1,
                reduceMotion = PlayerPrefs.GetInt(SettingsPrefix + "accessibility.reduce_motion", 0) == 1,
                subtitles = PlayerPrefs.GetInt(SettingsPrefix + "accessibility.subtitles", 1) == 1,
                keyboardBindings = LoadBindings(KeyboardBindings, BindingDevice.Keyboard),
                controllerBindings = LoadBindings(ControllerBindings, BindingDevice.Controller)
            };

            ClampSettings(settings);
            return settings;
        }

        private void SaveSettings(GameSettingsData settings)
        {
            ClampSettings(settings);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.master", settings.masterVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.music", settings.musicVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.sfx", settings.sfxVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.ui_submit", settings.uiSubmitVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.ui_back", settings.uiBackVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.ui_hover", settings.uiHoverVolume);
            PlayerPrefs.SetFloat(SettingsPrefix + "audio.ui_error", settings.uiErrorVolume);
            PlayerPrefs.SetInt(SettingsPrefix + "audio.output", settings.audioOutputIndex);
            PlayerPrefs.SetString(SettingsPrefix + "audio.output_device_id", settings.audioOutputDeviceId ?? string.Empty);
            PlayerPrefs.SetInt(SettingsPrefix + "game.auto_advance", settings.autoAdvanceDialogues ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "graphics.quality", settings.qualityIndex);
            PlayerPrefs.SetFloat(SettingsPrefix + "graphics.render_scale", settings.renderScale);
            PlayerPrefs.SetInt(SettingsPrefix + "graphics.shadow_quality", settings.shadowQualityIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "graphics.shadows", settings.shadowsEnabled ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "graphics.anisotropic", settings.anisotropicFiltering ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "graphics.antialiasing", settings.antiAliasing ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "display.resolution", settings.resolutionIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "display.monitor", settings.displayIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "display.mode", settings.screenModeIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "display.vsync", settings.vsync ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "display.fps", settings.fpsCapIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "bindings.controller.move", settings.controllerMoveIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "bindings.controller.look", settings.controllerLookIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "accessibility.text_scale", settings.textScaleIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "accessibility.input_sensitivity", settings.inputSensitivityIndex);
            PlayerPrefs.SetInt(SettingsPrefix + "accessibility.high_contrast", settings.highContrast ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "accessibility.reduce_motion", settings.reduceMotion ? 1 : 0);
            PlayerPrefs.SetInt(SettingsPrefix + "accessibility.subtitles", settings.subtitles ? 1 : 0);
            SaveBindings(KeyboardBindings, BindingDevice.Keyboard, settings.keyboardBindings);
            SaveBindings(ControllerBindings, BindingDevice.Controller, settings.controllerBindings);
            PlayerPrefs.Save();
        }

        private void ClampSettings(GameSettingsData settings)
        {
            settings.masterVolume = Mathf.Clamp01(settings.masterVolume);
            settings.musicVolume = Mathf.Clamp01(settings.musicVolume);
            settings.sfxVolume = Mathf.Clamp01(settings.sfxVolume);
            settings.uiSubmitVolume = Mathf.Clamp01(settings.uiSubmitVolume);
            settings.uiBackVolume = Mathf.Clamp01(settings.uiBackVolume);
            settings.uiHoverVolume = Mathf.Clamp01(settings.uiHoverVolume);
            settings.uiErrorVolume = Mathf.Clamp01(settings.uiErrorVolume);
            ResolveAudioOutputSelection(settings);
            settings.qualityIndex = Mathf.Clamp(settings.qualityIndex, 0, Mathf.Max(0, GetQualityOptionCount() - 1));
            settings.renderScale = Mathf.Clamp(settings.renderScale, 0.5f, 1.5f);
            settings.shadowQualityIndex = Mathf.Clamp(settings.shadowQualityIndex, 0, ShadowQualityEnglish.Length - 1);
            settings.resolutionIndex = Mathf.Clamp(settings.resolutionIndex, 0, Mathf.Max(0, resolutionOptions.Count - 1));
            settings.displayIndex = Mathf.Clamp(settings.displayIndex, 0, Mathf.Max(0, displayOptions.Count - 1));
            settings.screenModeIndex = Mathf.Clamp(settings.screenModeIndex, 0, ScreenModeValues.Length - 1);
            settings.fpsCapIndex = Mathf.Clamp(settings.fpsCapIndex, 0, FpsValues.Length - 1);
            settings.controllerMoveIndex = Mathf.Clamp(settings.controllerMoveIndex, 0, ControllerMoveOptions.Length - 1);
            settings.controllerLookIndex = Mathf.Clamp(settings.controllerLookIndex, 0, ControllerLookOptions.Length - 1);
            settings.textScaleIndex = Mathf.Clamp(settings.textScaleIndex, 0, TextScaleValues.Length - 1);
            settings.inputSensitivityIndex = Mathf.Clamp(settings.inputSensitivityIndex, 0, InputSensitivityEnglish.Length - 1);
            EnsureBindingArray(ref settings.keyboardBindings, KeyboardBindings, BindingDevice.Keyboard);
            EnsureBindingArray(ref settings.controllerBindings, ControllerBindings, BindingDevice.Controller);
        }

        private string[] LoadBindings(BindingDefinition[] definitions, BindingDevice device)
        {
            var bindings = new string[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                bindings[i] = PlayerPrefs.GetString(GetBindingKey(device, definitions[i]), definitions[i].defaultPath);
            }

            return bindings;
        }

        private void SaveBindings(BindingDefinition[] definitions, BindingDevice device, string[] bindings)
        {
            for (int i = 0; i < definitions.Length; i++)
            {
                PlayerPrefs.SetString(GetBindingKey(device, definitions[i]), bindings[i]);
            }
        }

        private void EnsureBindingArray(ref string[] bindings, BindingDefinition[] definitions, BindingDevice device)
        {
            if (bindings != null && bindings.Length == definitions.Length)
            {
                for (int i = 0; i < bindings.Length; i++)
                {
                    if (string.IsNullOrEmpty(bindings[i]))
                    {
                        bindings[i] = definitions[i].defaultPath;
                    }
                }

                return;
            }

            bindings = LoadBindings(definitions, device);
        }

        private string GetBindingKey(BindingDevice device, BindingDefinition definition)
        {
            return SettingsPrefix + "bindings." + (device == BindingDevice.Keyboard ? "keyboard." : "controller.") + definition.id;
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

        private void CreateOrUpdateSaveSlot(int slotIndex, string location)
        {
            if (slotIndex < 0 || slotIndex >= saveSlots.Length)
            {
                return;
            }

            string sceneName = string.IsNullOrEmpty(newGameSceneName) ? SceneManager.GetActiveScene().name : newGameSceneName;
            GameSaveData data = GameSaveManager.CreateNewGame(slotIndex, sceneName, string.IsNullOrEmpty(location) ? defaultLocationName : location);
            saveSlots[slotIndex] = data != null ? LoadSaveSlot(slotIndex) : new SaveSlotInfo { exists = false, slotIndex = slotIndex };
            SetStatus(TextToken.NewGameCreated);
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
                if (saveSlots[i] != null && saveSlots[i].exists && saveSlots[i].savedAtUtcTicks > latestTicks)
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
                bool canSelect = saveSlotMenuMode == SaveSlotMenuMode.NewGame || hasSave;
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
            DateTime savedAt = new DateTime(slot.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime();
            string timestamp = savedAt.ToString("yyyy-MM-dd HH:mm");
            string location = string.IsNullOrEmpty(slot.location) ? defaultLocationName : slot.location;
            int progress = Mathf.Clamp(slot.progressPercent, 0, 100);
            string progressText = Localize("Progress", "Progresso") + " " + progress + "%";
            string playtimeText = FormatPlaytime(slot.playtimeSeconds);
            return Localize(
                "Slot " + (slot.slotIndex + 1) + " - " + location + Environment.NewLine + progressText + " - " + playtimeText + " - " + timestamp,
                "Slot " + (slot.slotIndex + 1) + " - " + location + Environment.NewLine + progressText + " - " + playtimeText + " - " + timestamp);
        }

        private string FormatPlaytime(double playtimeSeconds)
        {
            int totalMinutes = Mathf.Max(0, Mathf.FloorToInt((float)playtimeSeconds / 60f));
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;
            return Localize("Playtime", "Tempo giocato") + " " + hours + "h " + minutes + "m";
        }

        private void LaunchGameScene(string requestedSceneName, int slotIndex)
        {
            GameSaveManager.SetActiveSlot(slotIndex);
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(requestedSceneName))
            {
                if (Application.CanStreamedLevelBeLoaded(requestedSceneName))
                {
                    SceneManager.LoadScene(requestedSceneName);
                    return;
                }

                Debug.LogWarning("Scene '" + requestedSceneName + "' is not in Build Settings. Hiding menu instead.");
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(false);
        }

        private void ShowConfirmation(string titleEnglish, string titleItalian, string bodyEnglish, string bodyItalian, string confirmEnglish, string confirmItalian, Action onConfirm)
        {
            pendingConfirmationAction = onConfirm;
            confirmationTitleText.text = Localize(titleEnglish, titleItalian);
            confirmationBodyText.text = Localize(bodyEnglish, bodyItalian);
            confirmationConfirmLabel.text = Localize(confirmEnglish, confirmItalian);
            confirmationCancelLabel.text = Localize("Cancel", "Annulla");
            ShowGroup(confirmationDialogGroup, true);
        }

        private void ConfirmDialogAction()
        {
            Action action = pendingConfirmationAction;
            pendingConfirmationAction = null;
            ShowGroup(confirmationDialogGroup, false);
            action?.Invoke();
        }

        private void CancelConfirmationDialog()
        {
            PlayUiBack();
            pendingConfirmationAction = null;
            ShowGroup(confirmationDialogGroup, false);
        }

        private void SetLanguage(MainMenuLanguage nextLanguage)
        {
            language = nextLanguage;
            PlayerPrefs.SetString(LanguagePreferenceKey, language == MainMenuLanguage.Italian ? ItalianCode : EnglishCode);
            PlayerPrefs.Save();
            SyncUnityLocale(language);
            UpdateLocalizedText();
            SelectSelectable(language == MainMenuLanguage.English ? englishButton : italianButton);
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

            foreach (SettingsPage page in pageGroups.Keys)
            {
                UpdateDirtyState(page);
            }

            RefreshAudioControls();
            RefreshGameplayControls();
            RefreshGraphicsControls();
            RefreshDisplayControls();
            RefreshKeyboardBindingControls();
            RefreshControllerBindingControls();
            RefreshAccessibilityControls();
            RefreshLoadGameSlots();
            RefreshBindingListeningText();
            UpdateLanguageButtonState();
            UpdateActiveHelpText();
        }

        private void SetLanguageButtonVisual(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            image.color = selected ? new Color(0.36f, 0.28f, 0.13f, 0.96f) : new Color(0.12f, 0.14f, 0.16f, 0.94f);

            ColorBlock colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = selected ? new Color(0.46f, 0.35f, 0.16f, 1f) : new Color(0.2f, 0.23f, 0.26f, 1f);
            colors.pressedColor = new Color(0.54f, 0.41f, 0.19f, 1f);
            button.colors = colors;
        }

        private void UpdateLanguageButtonState()
        {
            SetLanguageButtonVisual(englishButton, language == MainMenuLanguage.English);
            SetLanguageButtonVisual(italianButton, language == MainMenuLanguage.Italian);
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
            return token == TextToken.SaveUnavailable || token == TextToken.BindingConflict;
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
                    return Localize(CommonLocalizationTable, "common.status.save_unavailable", "No save system is connected yet.", "Nessun sistema di salvataggio collegato.");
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
                    return Localize(CommonLocalizationTable, "common.status.binding_conflict", "Input is already assigned.", "Input gia assegnato.");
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
                        return "Input gia assegnato.";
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

        private void SetPageHelp(SettingsPage page, HelpCopy help)
        {
            activeHelp = help;
            if (pageHelpTexts.TryGetValue(page, out Text helpText))
            {
                helpText.text = Localize(help.english, help.italian);
            }
        }

        private void UpdateActiveHelpText()
        {
            foreach (KeyValuePair<SettingsPage, Text> pair in pageHelpTexts)
            {
                if (pair.Value != null && pair.Value.gameObject.activeInHierarchy)
                {
                    pair.Value.text = Localize(activeHelp.english, activeHelp.italian);
                }
            }
        }

        private void AttachHelp(GameObject target, string english, string italian)
        {
            MainMenuHelpTarget helpTarget = target.GetComponent<MainMenuHelpTarget>();
            if (helpTarget == null)
            {
                helpTarget = target.AddComponent<MainMenuHelpTarget>();
            }

            helpTarget.Configure(english, italian);

            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.AddComponent<EventTrigger>();
            }

            AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => activeHelp = new HelpCopy(english, italian));
            AddEventTrigger(trigger, EventTriggerType.Select, _ => activeHelp = new HelpCopy(english, italian));
            AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => UpdateActiveHelpText());
            AddEventTrigger(trigger, EventTriggerType.Select, _ => UpdateActiveHelpText());
            if (target.GetComponent<Button>() == null)
            {
                AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => PlayUiHover());
            }
        }

        private void AddEventTrigger(EventTrigger trigger, EventTriggerType type, UnityAction<BaseEventData> action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }

        private bool AnyButtonWasPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return true;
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

        private void EnsureUiAudioSource()
        {
            if (uiAudioSource != null)
            {
                return;
            }

            uiAudioSource = gameObject.AddComponent<AudioSource>();
            uiAudioSource.playOnAwake = false;
            uiAudioSource.ignoreListenerPause = true;
        }

        private void PlayUiSubmit()
        {
            PlayUiClip(uiSubmitClip, GetUiSubmitVolume());
        }

        private void PlayUiBack()
        {
            PlayUiClip(uiBackClip, GetUiBackVolume());
        }

        private void PlayUiHover()
        {
            PlayUiClip(uiHoverClip, GetUiHoverVolume());
        }

        private void PlayUiError()
        {
            PlayUiClip(uiErrorClip != null ? uiErrorClip : uiBackClip, GetUiErrorVolume());
        }

        private void PlayUiClip(AudioClip clip, float volume)
        {
            if (uiAudioSource != null && clip != null)
            {
                uiAudioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        private float GetUiSubmitVolume()
        {
            return draftSettings != null ? draftSettings.uiSubmitVolume : savedSettings != null ? savedSettings.uiSubmitVolume : 1f;
        }

        private float GetUiBackVolume()
        {
            return draftSettings != null ? draftSettings.uiBackVolume : savedSettings != null ? savedSettings.uiBackVolume : 1f;
        }

        private float GetUiHoverVolume()
        {
            return draftSettings != null ? draftSettings.uiHoverVolume : savedSettings != null ? savedSettings.uiHoverVolume : 1f;
        }

        private float GetUiErrorVolume()
        {
            return draftSettings != null ? draftSettings.uiErrorVolume : savedSettings != null ? savedSettings.uiErrorVolume : 1f;
        }

        private Button CreateCategoryButton(Transform parent, string name, string english, string italian, UnityAction onClick)
        {
            Button button = CreateLocalizedButton(name, parent, english, italian, onClick, out _);
            SetLayout(button.gameObject, 420f, 48f);
            return button;
        }

        private Button CreateLocalizedButton(string name, Transform parent, string english, string italian, UnityAction onClick, out Text label)
        {
            var button = CreateButton(name, parent, onClick, out label);
            LocalizationBinding localization = GetLocalizationBinding(english);
            RegisterLocalizedLabel(label, english, italian, localization.tableName, localization.entryKey);
            label.text = Localize(localization.tableName, localization.entryKey, english, italian);
            return button;
        }

        private Button CreateButton(string name, Transform parent, UnityAction onClick, out Text label)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(EventTrigger));
            buttonObject.transform.SetParent(parent, false);

            var rectTransform = buttonObject.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(360f, 64f);

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.16f, 0.94f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(PlayUiSubmit);
            button.onClick.AddListener(onClick);

            var trigger = buttonObject.GetComponent<EventTrigger>();
            AddEventTrigger(trigger, EventTriggerType.PointerEnter, _ => PlayUiHover());
            AddEventTrigger(trigger, EventTriggerType.Select, _ => PlayUiHover());

            ColorBlock colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = new Color(0.2f, 0.23f, 0.26f, 1f);
            colors.pressedColor = new Color(0.54f, 0.41f, 0.19f, 1f);
            colors.selectedColor = new Color(0.24f, 0.27f, 0.3f, 1f);
            colors.disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.5f);
            button.colors = colors;

            var layout = buttonObject.GetComponent<LayoutElement>();
            layout.minHeight = 52f;
            layout.preferredHeight = 60f;
            layout.minWidth = 220f;
            layout.preferredWidth = 360f;

            label = CreateText("Label", buttonObject.transform, string.Empty, 24, paleTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchToParent(label.rectTransform);

            return button;
        }

        private Text CreateLocalizedText(string name, Transform parent, string english, string italian, int fontSize, Color color, TextAnchor alignment, FontStyle style)
        {
            LocalizationBinding localization = GetLocalizationBinding(english);
            Text text = CreateText(name, parent, Localize(localization.tableName, localization.entryKey, english, italian), fontSize, color, alignment, style);
            RegisterLocalizedLabel(text, english, italian, localization.tableName, localization.entryKey);
            return text;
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

        private Text CreateText(string name, Transform parent, string content, int fontSize, Color color, TextAnchor alignment, FontStyle style)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);

            var text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = GetDefaultFont();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, fontSize - 10);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;

            textStyleBindings.Add(new TextStyleBinding(text, fontSize, color));
            if (savedSettings != null)
            {
                ApplyAccessibilitySettings(savedSettings);
            }

            return text;
        }

        private CanvasGroup CreateGroup(string name, Transform parent)
        {
            var groupObject = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            groupObject.transform.SetParent(parent, false);
            StretchToParent(groupObject.GetComponent<RectTransform>());
            return groupObject.GetComponent<CanvasGroup>();
        }

        private RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            var panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);

            var image = panelObject.GetComponent<Image>();
            image.color = color;

            return panelObject.GetComponent<RectTransform>();
        }

        private void CreateAccentLine(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
        {
            var line = CreatePanel(name, parent, goldColor);
            SetAnchoredRect(line, anchorMin, anchorMax, size, position);
        }

        private void ShowGroup(CanvasGroup group, bool visible)
        {
            if (group == null)
            {
                return;
            }

            if (!Application.isPlaying || savedSettings == null || savedSettings.reduceMotion)
            {
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
                return;
            }

            if (groupTransitions.TryGetValue(group, out Coroutine existing) && existing != null)
            {
                StopCoroutine(existing);
            }

            group.blocksRaycasts = visible;
            group.interactable = false;
            groupTransitions[group] = StartCoroutine(FadeGroupRoutine(group, visible));
        }

        private IEnumerator FadeGroupRoutine(CanvasGroup group, bool visible)
        {
            float startAlpha = group.alpha;
            float targetAlpha = visible ? 1f : 0f;
            float duration = 0.12f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            group.alpha = targetAlpha;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            groupTransitions[group] = null;
        }

        private void SelectSelectable(Selectable selectable)
        {
            if (selectable == null || EventSystem.current == null)
            {
                return;
            }

            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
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

        private string FormatPercent(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
        }

        private string FormatOnOff(bool enabled)
        {
            return enabled ? Localize("On", "Attivo") : Localize("Off", "Disattivo");
        }

        private string GetQualityLabel(int index)
        {
            string[] names = QualitySettings.names;
            if (names != null && names.Length > 0)
            {
                return names[Mathf.Clamp(index, 0, names.Length - 1)];
            }

            return Localize("Default", "Predefinita");
        }

        private int GetQualityOptionCount()
        {
            string[] names = QualitySettings.names;
            return names == null || names.Length == 0 ? 1 : names.Length;
        }

        private string LocalizedOption(string[] englishOptions, string[] italianOptions, int index)
        {
            int clampedIndex = Mathf.Clamp(index, 0, englishOptions.Length - 1);
            string english = englishOptions[clampedIndex];
            string italian = italianOptions[Mathf.Clamp(index, 0, italianOptions.Length - 1)];
            return Localize(english, italian);
        }

        private string GetResolutionLabel(int index)
        {
            if (resolutionOptions.Count == 0)
            {
                return Screen.width + " x " + Screen.height;
            }

            Resolution resolution = resolutionOptions[Mathf.Clamp(index, 0, resolutionOptions.Count - 1)];
            return resolution.width + " x " + resolution.height;
        }

        private string GetMonitorLabel(int index)
        {
            if (displayOptions.Count == 0)
            {
                return Localize("Main Display", "Display principale");
            }

            DisplayInfo display = displayOptions[Mathf.Clamp(index, 0, displayOptions.Count - 1)];
            string name = string.IsNullOrEmpty(display.name) ? Localize("Display", "Display") : display.name;
            return (Mathf.Clamp(index, 0, displayOptions.Count - 1) + 1) + ". " + name;
        }

        private string GetScreenModeLabel(int index)
        {
            switch (ScreenModeValues[Mathf.Clamp(index, 0, ScreenModeValues.Length - 1)])
            {
                case FullScreenMode.ExclusiveFullScreen:
                    return Localize("Exclusive Fullscreen", "Schermo intero esclusivo");
                case FullScreenMode.FullScreenWindow:
                    return Localize("Fullscreen Window", "Schermo intero finestra");
                case FullScreenMode.MaximizedWindow:
                    return Localize("Maximized Window", "Finestra massimizzata");
                case FullScreenMode.Windowed:
                default:
                    return Localize("Windowed", "In finestra");
            }
        }

        private string GetFpsLabel(int index)
        {
            int value = FpsValues[Mathf.Clamp(index, 0, FpsValues.Length - 1)];
            return value <= 0 ? Localize("Unlimited", "Illimitati") : value.ToString();
        }

        private string PathToDisplay(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return Localize("Unassigned", "Non assegnato");
            }

            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        private int NextIndex(int current, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            return (current + 1) % count;
        }

        private bool FloatEqual(float left, float right)
        {
            return Mathf.Abs(left - right) < 0.001f;
        }

        private bool BindingsEqual(string[] left, string[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }

            for (int i = 0; i < left.Length; i++)
            {
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private UnityEngine.ShadowResolution ToUnityShadowResolution(int index)
        {
            switch (Mathf.Clamp(index, 0, ShadowQualityEnglish.Length - 1))
            {
                case 0:
                    return UnityEngine.ShadowResolution.Low;
                case 1:
                    return UnityEngine.ShadowResolution.Medium;
                case 2:
                    return UnityEngine.ShadowResolution.High;
                default:
                    return UnityEngine.ShadowResolution.VeryHigh;
            }
        }

        private int FromUnityShadowResolution(UnityEngine.ShadowResolution resolution)
        {
            switch (resolution)
            {
                case UnityEngine.ShadowResolution.Low:
                    return 0;
                case UnityEngine.ShadowResolution.Medium:
                    return 1;
                case UnityEngine.ShadowResolution.High:
                    return 2;
                default:
                    return 3;
            }
        }

        private UniversalRenderPipelineAsset GetCurrentUniversalRenderPipelineAsset()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset currentAsset)
            {
                return currentAsset;
            }

            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset qualityAsset)
            {
                return qualityAsset;
            }

            return GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        }

        private float GetCurrentRenderScale()
        {
            UniversalRenderPipelineAsset asset = GetCurrentUniversalRenderPipelineAsset();
            return asset != null ? asset.renderScale : 1f;
        }

        private void RefreshDisplayOptions()
        {
            resolutionOptions.Clear();
            Resolution[] resolutions = Screen.resolutions;
            for (int i = 0; i < resolutions.Length; i++)
            {
                bool exists = false;
                for (int j = 0; j < resolutionOptions.Count; j++)
                {
                    if (resolutionOptions[j].width == resolutions[i].width && resolutionOptions[j].height == resolutions[i].height)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    resolutionOptions.Add(resolutions[i]);
                }
            }

            if (resolutionOptions.Count == 0)
            {
                var current = new Resolution();
                current.width = Screen.width;
                current.height = Screen.height;
                resolutionOptions.Add(current);
            }

            displayOptions.Clear();
            Screen.GetDisplayLayout(displayOptions);
            if (displayOptions.Count == 0)
            {
                displayOptions.Add(Screen.mainWindowDisplayInfo);
            }
        }

        private int FindCurrentResolutionIndex()
        {
            for (int i = 0; i < resolutionOptions.Count; i++)
            {
                if (resolutionOptions[i].width == Screen.width && resolutionOptions[i].height == Screen.height)
                {
                    return i;
                }
            }

            return 0;
        }

        private int FindCurrentScreenModeIndex()
        {
            for (int i = 0; i < ScreenModeValues.Length; i++)
            {
                if (ScreenModeValues[i] == Screen.fullScreenMode)
                {
                    return i;
                }
            }

            return 1;
        }

        private int FindCurrentFpsIndex()
        {
            for (int i = 0; i < FpsValues.Length; i++)
            {
                if (FpsValues[i] == Application.targetFrameRate)
                {
                    return i;
                }
            }

            return 0;
        }

        private static void StretchToParent(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
        }

        private static void SetAnchoredRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.sizeDelta = size;
            rectTransform.anchoredPosition = position;
            rectTransform.localScale = Vector3.one;
        }

        private static Font GetDefaultFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private sealed class GameSettingsData
        {
            public float masterVolume;
            public float musicVolume;
            public float sfxVolume;
            public float uiSubmitVolume;
            public float uiBackVolume;
            public float uiHoverVolume;
            public float uiErrorVolume;
            public int audioOutputIndex;
            public string audioOutputDeviceId;
            public bool autoAdvanceDialogues;
            public int qualityIndex;
            public float renderScale;
            public int shadowQualityIndex;
            public bool shadowsEnabled;
            public bool anisotropicFiltering;
            public bool antiAliasing;
            public int resolutionIndex;
            public int displayIndex;
            public int screenModeIndex;
            public bool vsync;
            public int fpsCapIndex;
            public int controllerMoveIndex;
            public int controllerLookIndex;
            public int textScaleIndex;
            public int inputSensitivityIndex;
            public bool highContrast;
            public bool reduceMotion;
            public bool subtitles;
            public string[] keyboardBindings;
            public string[] controllerBindings;

            public GameSettingsData Clone()
            {
                return new GameSettingsData
                {
                    masterVolume = masterVolume,
                    musicVolume = musicVolume,
                    sfxVolume = sfxVolume,
                    uiSubmitVolume = uiSubmitVolume,
                    uiBackVolume = uiBackVolume,
                    uiHoverVolume = uiHoverVolume,
                    uiErrorVolume = uiErrorVolume,
                    audioOutputIndex = audioOutputIndex,
                    audioOutputDeviceId = audioOutputDeviceId,
                    autoAdvanceDialogues = autoAdvanceDialogues,
                    qualityIndex = qualityIndex,
                    renderScale = renderScale,
                    shadowQualityIndex = shadowQualityIndex,
                    shadowsEnabled = shadowsEnabled,
                    anisotropicFiltering = anisotropicFiltering,
                    antiAliasing = antiAliasing,
                    resolutionIndex = resolutionIndex,
                    displayIndex = displayIndex,
                    screenModeIndex = screenModeIndex,
                    vsync = vsync,
                    fpsCapIndex = fpsCapIndex,
                    controllerMoveIndex = controllerMoveIndex,
                    controllerLookIndex = controllerLookIndex,
                    textScaleIndex = textScaleIndex,
                    inputSensitivityIndex = inputSensitivityIndex,
                    highContrast = highContrast,
                    reduceMotion = reduceMotion,
                    subtitles = subtitles,
                    keyboardBindings = (string[])keyboardBindings.Clone(),
                    controllerBindings = (string[])controllerBindings.Clone()
                };
            }
        }

        [Serializable]
        private sealed class SaveSlotInfo
        {
            public bool exists;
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

        private sealed class BindingDefinition
        {
            public readonly string id;
            public readonly string actionName;
            public readonly string partName;
            public readonly string labelEnglish;
            public readonly string labelItalian;
            public readonly string defaultPath;
            public readonly string helpEnglish;
            public readonly string helpItalian;

            public BindingDefinition(string id, string actionName, string partName, string labelEnglish, string labelItalian, string defaultPath, string helpEnglish, string helpItalian)
            {
                this.id = id;
                this.actionName = actionName;
                this.partName = partName;
                this.labelEnglish = labelEnglish;
                this.labelItalian = labelItalian;
                this.defaultPath = defaultPath;
                this.helpEnglish = helpEnglish;
                this.helpItalian = helpItalian;
            }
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

        private struct HelpCopy
        {
            public readonly string english;
            public readonly string italian;

            public HelpCopy(string english, string italian)
            {
                this.english = english;
                this.italian = italian;
            }
        }
    }
}
