using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class PauseMenuView : MonoBehaviour
    {
        [Header("Root")]
        public Canvas canvas;
        public SettingsMenuView sharedSettingsView;
        public CanvasGroup rootGroup;
        public CanvasGroup mainGroup;
        public CanvasGroup loadGameGroup;
        public CanvasGroup settingsGroup;
        public CanvasGroup settingsHubGroup;
        public CanvasGroup confirmationGroup;
        public CanvasGroup unsavedGroup;
        public CanvasGroup displayConfirmGroup;

        [Header("Main Panel")]
        public Text titleText;
        public Text statusText;
        public Button resumeButton;
        public Button saveButton;
        public Button loadGameButton;
        public Button settingsButton;
        public Button returnToMainMenuButton;
        public Button exitGameButton;
        public Text resumeLabel;
        public Text saveLabel;
        public Text loadGameLabel;
        public Text settingsLabel;
        public Text returnToMainMenuLabel;
        public Text exitGameLabel;

        [Header("Load Game")]
        public Text loadGameTitleText;
        public Button loadGameBackButton;
        public Text loadGameBackLabel;
        public MainMenuSaveSlotView[] saveSlots = System.Array.Empty<MainMenuSaveSlotView>();

        [Header("Settings Hub")]
        public Text settingsTitleText;
        public Text languageTitleText;
        public Button englishButton;
        public Button italianButton;
        public Text englishLabel;
        public Text italianLabel;
        public Button audioCategoryButton;
        public Button gameplayCategoryButton;
        public Button graphicsCategoryButton;
        public Button displayCategoryButton;
        public Button keyboardCategoryButton;
        public Button controllerCategoryButton;
        public Button accessibilityCategoryButton;
        public Button settingsHubBackButton;
        public Text settingsHubBackLabel;

        [Header("Settings Pages")]
        public MainMenuSettingsPageView audioPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView gameplayPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView graphicsPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView displayPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView keyboardPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView controllerPage = new MainMenuSettingsPageView();
        public MainMenuSettingsPageView accessibilityPage = new MainMenuSettingsPageView();

        [Header("Audio Settings")]
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Slider uiSubmitVolumeSlider;
        public Slider uiBackVolumeSlider;
        public Slider uiHoverVolumeSlider;
        public Slider uiErrorVolumeSlider;
        public Button audioOutputButton;
        public Text masterVolumeValueText;
        public Text musicVolumeValueText;
        public Text sfxVolumeValueText;
        public Text uiSubmitVolumeValueText;
        public Text uiBackVolumeValueText;
        public Text uiHoverVolumeValueText;
        public Text uiErrorVolumeValueText;
        public Text audioOutputValueText;

        [Header("Game Settings")]
        public Button autoAdvanceButton;
        public Text autoAdvanceValueText;

        [Header("Graphics Settings")]
        public Button graphicsQualityButton;
        public Slider renderScaleSlider;
        public Button shadowQualityButton;
        public Button shadowsButton;
        public Button anisotropicButton;
        public Button antialiasingButton;
        public Text graphicsQualityValueText;
        public Text renderScaleValueText;
        public Text shadowQualityValueText;
        public Text shadowsValueText;
        public Text anisotropicValueText;
        public Text antialiasingValueText;

        [Header("Display Settings")]
        public Button resolutionButton;
        public Button monitorButton;
        public Button screenModeButton;
        public Button vsyncButton;
        public Button fpsButton;
        public Text resolutionValueText;
        public Text monitorValueText;
        public Text screenModeValueText;
        public Text vsyncValueText;
        public Text fpsValueText;

        [Header("Keyboard Bindings")]
        public Button keyboardResetButton;
        public Button keyboardCancelButton;
        public Text keyboardResetValueText;
        public Text keyboardCancelValueText;
        public MainMenuBindingRowView[] keyboardBindingRows = System.Array.Empty<MainMenuBindingRowView>();

        [Header("Controller Bindings")]
        public Button controllerMoveButton;
        public Button controllerLookButton;
        public Button controllerResetButton;
        public Button controllerCancelButton;
        public Text controllerMoveValueText;
        public Text controllerLookValueText;
        public Text controllerResetValueText;
        public Text controllerCancelValueText;
        public MainMenuBindingRowView[] controllerBindingRows = System.Array.Empty<MainMenuBindingRowView>();

        [Header("Accessibility Settings")]
        public Button textScaleButton;
        public Button inputSensitivityButton;
        public Button highContrastButton;
        public Button reduceMotionButton;
        public Button subtitlesButton;
        public Text textScaleValueText;
        public Text inputSensitivityValueText;
        public Text highContrastValueText;
        public Text reduceMotionValueText;
        public Text subtitlesValueText;

        [Header("Confirmation Dialog")]
        public Text confirmationTitleText;
        public Text confirmationBodyText;
        public Button confirmationConfirmButton;
        public Button confirmationCancelButton;
        public Text confirmationConfirmLabel;
        public Text confirmationCancelLabel;

        [Header("Unsaved Dialog")]
        public Text unsavedTitleText;
        public Text unsavedBodyText;
        public Button unsavedApplyButton;
        public Button unsavedDiscardButton;
        public Button unsavedCancelButton;
        public Text unsavedApplyLabel;
        public Text unsavedDiscardLabel;
        public Text unsavedCancelLabel;

        [Header("Display Confirmation Dialog")]
        public Text displayConfirmTitleText;
        public Text displayConfirmBodyText;
        public Button displayConfirmKeepButton;
        public Button displayConfirmRevertButton;
        public Text displayConfirmKeepLabel;
        public Text displayConfirmRevertLabel;

        public bool HasCoreReferences()
        {
            bool hasSettings = sharedSettingsView != null && sharedSettingsView.HasCoreReferences ||
                               settingsGroup != null && settingsHubGroup != null && unsavedGroup != null && displayConfirmGroup != null;
            return canvas != null &&
                   rootGroup != null &&
                   mainGroup != null &&
                   loadGameGroup != null &&
                   hasSettings &&
                   confirmationGroup != null &&
                   resumeButton != null &&
                   saveButton != null &&
                   loadGameButton != null &&
                   settingsButton != null &&
                   returnToMainMenuButton != null &&
                   exitGameButton != null;
        }
    }
}
