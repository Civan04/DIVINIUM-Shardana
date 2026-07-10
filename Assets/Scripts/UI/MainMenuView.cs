using System;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuView : MonoBehaviour
    {
        [Header("Root")]
        public Canvas canvas;
        public SettingsMenuView sharedSettingsView;
        public CanvasGroup splashGroup;
        public CanvasGroup mainMenuGroup;
        public CanvasGroup settingsGroup;
        public CanvasGroup settingsHubGroup;
        public CanvasGroup loadGameGroup;
        public CanvasGroup creditsGroup;
        public CanvasGroup confirmationDialogGroup;
        public CanvasGroup unsavedDialogGroup;
        public CanvasGroup displayConfirmDialogGroup;

        [Header("Splash")]
        public Text splashPromptText;

        [Header("Main Menu")]
        public Button continueButton;
        public Button newGameButton;
        public Button loadGameButton;
        public Button settingsButton;
        public Button creditsButton;
        public Button exitGameButton;
        public Text statusText;
        public Text versionLabel;

        [Header("Settings Hub")]
        public Text settingsTitleText;
        public Button englishButton;
        public Button italianButton;
        public Button audioCategoryButton;
        public Button gameplayCategoryButton;
        public Button graphicsCategoryButton;
        public Button displayCategoryButton;
        public Button keyboardCategoryButton;
        public Button controllerCategoryButton;
        public Button accessibilityCategoryButton;
        public Button settingsHubBackButton;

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
        public MainMenuBindingRowView[] keyboardBindingRows = Array.Empty<MainMenuBindingRowView>();

        [Header("Controller Bindings")]
        public Button controllerMoveButton;
        public Button controllerLookButton;
        public Button controllerResetButton;
        public Button controllerCancelButton;
        public Text controllerMoveValueText;
        public Text controllerLookValueText;
        public Text controllerResetValueText;
        public Text controllerCancelValueText;
        public MainMenuBindingRowView[] controllerBindingRows = Array.Empty<MainMenuBindingRowView>();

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

        [Header("Load Game")]
        public Text loadGameTitleText;
        public Button loadGameBackButton;
        public MainMenuSaveSlotView[] saveSlots = Array.Empty<MainMenuSaveSlotView>();

        [Header("Credits")]
        public Text creditsTitleText;
        public Text creditsBodyText;
        public Button creditsBackButton;

        [Header("Confirmation Dialog")]
        public Text confirmationTitleText;
        public Text confirmationBodyText;
        public Text confirmationConfirmLabel;
        public Text confirmationCancelLabel;
        public Button confirmationConfirmButton;
        public Button confirmationCancelButton;

        [Header("Unsaved Dialog")]
        public Text unsavedTitleText;
        public Text unsavedBodyText;
        public Text unsavedApplyLabel;
        public Text unsavedDiscardLabel;
        public Text unsavedCancelLabel;
        public Button unsavedApplyButton;
        public Button unsavedDiscardButton;
        public Button unsavedCancelButton;

        [Header("Display Confirmation Dialog")]
        public Text displayConfirmTitleText;
        public Text displayConfirmBodyText;
        public Text displayConfirmKeepLabel;
        public Text displayConfirmRevertLabel;
        public Button displayConfirmKeepButton;
        public Button displayConfirmRevertButton;

        public bool HasCoreReferences()
        {
            bool hasSettings = sharedSettingsView != null && sharedSettingsView.HasCoreReferences ||
                               settingsGroup != null && settingsHubGroup != null && unsavedDialogGroup != null && displayConfirmDialogGroup != null;
            return splashGroup != null &&
                   mainMenuGroup != null &&
                   hasSettings &&
                   loadGameGroup != null &&
                   creditsGroup != null &&
                   confirmationDialogGroup != null;
        }
    }

    [Serializable]
    public sealed class MainMenuSettingsPageView
    {
        public CanvasGroup group;
        public Text helpText;
        public Text dirtyText;
        public Button applyButton;
        public Button backButton;
        public Selectable firstSelectable;
    }

    [Serializable]
    public sealed class MainMenuSaveSlotView
    {
        public Button button;
        public Text labelText;
    }

    [Serializable]
    public sealed class MainMenuBindingRowView
    {
        public Text valueText;
        public Button rebindButton;
    }
}
