using System;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    internal enum SharedSettingsPage
    {
        Audio,
        Gameplay,
        Graphics,
        Display,
        Keyboard,
        Controller,
        Accessibility,
        Language
    }

    [Serializable]
    internal sealed class SettingsMenuReferences
    {
        public CanvasGroup root;
        public CanvasGroup hub;
        public CanvasGroup unsavedDialog;
        public CanvasGroup displayConfirmDialog;
        public Text unsavedTitle;
        public Text unsavedBody;
        public Text unsavedApplyLabel;
        public Text unsavedDiscardLabel;
        public Text unsavedCancelLabel;
        public Button unsavedApplyButton;
        public Button unsavedDiscardButton;
        public Button unsavedCancelButton;
        public Text displayConfirmTitle;
        public Text displayConfirmBody;
        public Text displayConfirmKeepLabel;
        public Text displayConfirmRevertLabel;
        public Button displayConfirmKeepButton;
        public Button displayConfirmRevertButton;
        public Button englishButton;
        public Button italianButton;
        public Button audioCategoryButton;
        public Button gameplayCategoryButton;
        public Button graphicsCategoryButton;
        public Button displayCategoryButton;
        public Button keyboardCategoryButton;
        public Button controllerCategoryButton;
        public Button accessibilityCategoryButton;
        public Button languageCategoryButton;
        public Button hubBackButton;
        public MainMenuSettingsPageView audioPage;
        public MainMenuSettingsPageView gameplayPage;
        public MainMenuSettingsPageView graphicsPage;
        public MainMenuSettingsPageView displayPage;
        public MainMenuSettingsPageView keyboardPage;
        public MainMenuSettingsPageView controllerPage;
        public MainMenuSettingsPageView accessibilityPage;
        public MainMenuSettingsPageView languagePage;
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Slider uiVolumeSlider;
        public Button audioOutputButton;
        public Button dynamicRangeButton;
        public Button muteAudioWhenUnfocusedButton;
        public Text masterVolumeValueText;
        public Text musicVolumeValueText;
        public Text sfxVolumeValueText;
        public Text uiVolumeValueText;
        public Text audioOutputValueText;
        public Text dynamicRangeValueText;
        public Text muteAudioWhenUnfocusedValueText;
        public Button autoAdvanceButton;
        public Text autoAdvanceValueText;
        public Button narrativeAutoAdvanceButton;
        public Text narrativeAutoAdvanceValueText;
        public Button dialogueTextSpeedButton;
        public Text dialogueTextSpeedValueText;
        public Button autoAdvanceDelayButton;
        public Text autoAdvanceDelayValueText;
        public Button fastForwardModeButton;
        public Text fastForwardModeValueText;
        public Button rememberCombatCommandsButton;
        public Text rememberCombatCommandsValueText;
        public Button rememberCombatTargetButton;
        public Text rememberCombatTargetValueText;
        public Button combatPresentationSpeedButton;
        public Text combatPresentationSpeedValueText;
        public Button combatHintsButton;
        public Text combatHintsValueText;
        public Button autoOpenCombatLogButton;
        public Text autoOpenCombatLogValueText;
        public Button minimapOrientationButton;
        public Text minimapOrientationValueText;
        public Button questIndicatorsButton;
        public Text questIndicatorsValueText;
        public Button interactionPromptsButton;
        public Text interactionPromptsValueText;
        public Button rememberTrackedQuestButton;
        public Text rememberTrackedQuestValueText;
        public Button sprintModeButton;
        public Text sprintModeValueText;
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
        public Button resolutionButton;
        public Button monitorButton;
        public Button screenModeButton;
        public Button vsyncButton;
        public Button fpsButton;
        public Button brightnessButton;
        public Text resolutionValueText;
        public Text monitorValueText;
        public Text screenModeValueText;
        public Text vsyncValueText;
        public Text fpsValueText;
        public Text brightnessValueText;
        public Button keyboardResetButton;
        public Button keyboardCancelButton;
        public Text keyboardResetValueText;
        public Text keyboardCancelValueText;
        public MainMenuBindingRowView[] keyboardBindingRows;
        public Button controllerMoveButton;
        public Button controllerVibrationButton;
        public Button controllerDeadzoneButton;
        public Button controllerResetButton;
        public Button controllerCancelButton;
        public Text controllerMoveValueText;
        public Text controllerVibrationValueText;
        public Text controllerDeadzoneValueText;
        public Text controllerResetValueText;
        public Text controllerCancelValueText;
        public MainMenuBindingRowView[] controllerBindingRows;
        public Button textScaleButton;
        public Button highContrastButton;
        public Button reduceMotionButton;
        public Button subtitlesButton;
        public Button cameraShakeButton;
        public Button reduceFlashesButton;
        public Button subtitleSizeButton;
        public Button subtitleBackgroundButton;
        public Text textScaleValueText;
        public Text highContrastValueText;
        public Text reduceMotionValueText;
        public Text subtitlesValueText;
        public Text cameraShakeValueText;
        public Text reduceFlashesValueText;
        public Text subtitleSizeValueText;
        public Text subtitleBackgroundValueText;

        public bool IsValid =>
            root != null && hub != null && unsavedDialog != null && displayConfirmDialog != null &&
            englishButton != null && italianButton != null && audioCategoryButton != null && gameplayCategoryButton != null &&
            graphicsCategoryButton != null && displayCategoryButton != null && keyboardCategoryButton != null &&
            controllerCategoryButton != null && accessibilityCategoryButton != null && hubBackButton != null &&
            HasPage(audioPage) && HasPage(gameplayPage) && HasPage(graphicsPage) && HasPage(displayPage) &&
            HasPage(keyboardPage) && HasPage(controllerPage) && HasPage(accessibilityPage) &&
            languageCategoryButton != null && HasPage(languagePage) &&
            masterVolumeSlider != null && musicVolumeSlider != null && sfxVolumeSlider != null && uiVolumeSlider != null &&
            audioOutputButton != null && dynamicRangeButton != null &&
            muteAudioWhenUnfocusedButton != null && autoAdvanceButton != null &&
            narrativeAutoAdvanceButton != null && dialogueTextSpeedButton != null &&
            autoAdvanceDelayButton != null && fastForwardModeButton != null &&
            rememberCombatCommandsButton != null &&
            rememberCombatTargetButton != null &&
            combatPresentationSpeedButton != null &&
            combatHintsButton != null && autoOpenCombatLogButton != null &&
            minimapOrientationButton != null && questIndicatorsButton != null &&
            interactionPromptsButton != null &&
            rememberTrackedQuestButton != null && sprintModeButton != null &&
            graphicsQualityButton != null && renderScaleSlider != null &&
            shadowQualityButton != null && shadowsButton != null && anisotropicButton != null && antialiasingButton != null &&
            resolutionButton != null && monitorButton != null && screenModeButton != null && vsyncButton != null && fpsButton != null &&
            brightnessButton != null &&
            keyboardResetButton != null && keyboardCancelButton != null && HasBindingRows(keyboardBindingRows, 14) &&
            controllerMoveButton != null && controllerVibrationButton != null &&
            controllerDeadzoneButton != null && controllerResetButton != null &&
            controllerCancelButton != null &&
            HasBindingRows(controllerBindingRows, 10) && textScaleButton != null &&
            highContrastButton != null && reduceMotionButton != null && subtitlesButton != null &&
            cameraShakeButton != null && reduceFlashesButton != null &&
            subtitleSizeButton != null && subtitleBackgroundButton != null &&
            unsavedApplyButton != null && unsavedDiscardButton != null && unsavedCancelButton != null &&
            displayConfirmKeepButton != null && displayConfirmRevertButton != null;

        private static bool HasPage(MainMenuSettingsPageView page)
        {
            return page != null && page.group != null && page.helpText != null && page.applyButton != null && page.backButton != null;
        }

        private static bool HasBindingRows(MainMenuBindingRowView[] rows, int minimumCount)
        {
            if (rows == null || rows.Length < minimumCount)
            {
                return false;
            }

            for (int i = 0; i < minimumCount; i++)
            {
                if (rows[i] == null || rows[i].valueText == null || rows[i].rebindButton == null)
                {
                    return false;
                }
            }
            return true;
        }

        public static SettingsMenuReferences From(MainMenuView view)
        {
            return view == null ? null : Create(
                view.settingsGroup, view.settingsHubGroup, view.unsavedDialogGroup, view.displayConfirmDialogGroup,
                view.unsavedTitleText, view.unsavedBodyText, view.unsavedApplyLabel, view.unsavedDiscardLabel, view.unsavedCancelLabel,
                view.unsavedApplyButton, view.unsavedDiscardButton, view.unsavedCancelButton,
                view.displayConfirmTitleText, view.displayConfirmBodyText, view.displayConfirmKeepLabel, view.displayConfirmRevertLabel,
                view.displayConfirmKeepButton, view.displayConfirmRevertButton,
                view.englishButton, view.italianButton, view.audioCategoryButton, view.gameplayCategoryButton,
                view.graphicsCategoryButton, view.displayCategoryButton, view.keyboardCategoryButton, view.controllerCategoryButton,
                view.accessibilityCategoryButton, view.settingsHubBackButton,
                view.audioPage, view.gameplayPage, view.graphicsPage, view.displayPage, view.keyboardPage, view.controllerPage, view.accessibilityPage,
                view.masterVolumeSlider, view.musicVolumeSlider, view.sfxVolumeSlider, view.uiVolumeSlider, view.audioOutputButton,
                view.masterVolumeValueText, view.musicVolumeValueText, view.sfxVolumeValueText, view.uiVolumeValueText, view.audioOutputValueText,
                view.autoAdvanceButton, view.autoAdvanceValueText,
                view.graphicsQualityButton, view.renderScaleSlider, view.shadowQualityButton, view.shadowsButton, view.anisotropicButton,
                view.antialiasingButton, view.graphicsQualityValueText, view.renderScaleValueText, view.shadowQualityValueText,
                view.shadowsValueText, view.anisotropicValueText, view.antialiasingValueText,
                view.resolutionButton, view.monitorButton, view.screenModeButton, view.vsyncButton, view.fpsButton,
                view.resolutionValueText, view.monitorValueText, view.screenModeValueText, view.vsyncValueText, view.fpsValueText,
                view.keyboardResetButton, view.keyboardCancelButton, view.keyboardResetValueText, view.keyboardCancelValueText, view.keyboardBindingRows,
                view.controllerMoveButton, view.controllerResetButton, view.controllerCancelButton,
                view.controllerMoveValueText, view.controllerResetValueText, view.controllerCancelValueText,
                view.controllerBindingRows, view.textScaleButton, view.highContrastButton, view.reduceMotionButton,
                view.subtitlesButton, view.textScaleValueText, view.highContrastValueText,
                view.reduceMotionValueText, view.subtitlesValueText);
        }

        public static SettingsMenuReferences From(SettingsMenuView view)
        {
            return view != null ? view.References : null;
        }

        public static SettingsMenuReferences From(PauseMenuView view)
        {
            return view == null ? null : Create(
                view.settingsGroup, view.settingsHubGroup, view.unsavedGroup, view.displayConfirmGroup,
                view.unsavedTitleText, view.unsavedBodyText, view.unsavedApplyLabel, view.unsavedDiscardLabel, view.unsavedCancelLabel,
                view.unsavedApplyButton, view.unsavedDiscardButton, view.unsavedCancelButton,
                view.displayConfirmTitleText, view.displayConfirmBodyText, view.displayConfirmKeepLabel, view.displayConfirmRevertLabel,
                view.displayConfirmKeepButton, view.displayConfirmRevertButton,
                view.englishButton, view.italianButton, view.audioCategoryButton, view.gameplayCategoryButton,
                view.graphicsCategoryButton, view.displayCategoryButton, view.keyboardCategoryButton, view.controllerCategoryButton,
                view.accessibilityCategoryButton, view.settingsHubBackButton,
                view.audioPage, view.gameplayPage, view.graphicsPage, view.displayPage, view.keyboardPage, view.controllerPage, view.accessibilityPage,
                view.masterVolumeSlider, view.musicVolumeSlider, view.sfxVolumeSlider, view.uiVolumeSlider, view.audioOutputButton,
                view.masterVolumeValueText, view.musicVolumeValueText, view.sfxVolumeValueText, view.uiVolumeValueText, view.audioOutputValueText,
                view.autoAdvanceButton, view.autoAdvanceValueText,
                view.graphicsQualityButton, view.renderScaleSlider, view.shadowQualityButton, view.shadowsButton, view.anisotropicButton,
                view.antialiasingButton, view.graphicsQualityValueText, view.renderScaleValueText, view.shadowQualityValueText,
                view.shadowsValueText, view.anisotropicValueText, view.antialiasingValueText,
                view.resolutionButton, view.monitorButton, view.screenModeButton, view.vsyncButton, view.fpsButton,
                view.resolutionValueText, view.monitorValueText, view.screenModeValueText, view.vsyncValueText, view.fpsValueText,
                view.keyboardResetButton, view.keyboardCancelButton, view.keyboardResetValueText, view.keyboardCancelValueText, view.keyboardBindingRows,
                view.controllerMoveButton, view.controllerResetButton, view.controllerCancelButton,
                view.controllerMoveValueText, view.controllerResetValueText, view.controllerCancelValueText,
                view.controllerBindingRows, view.textScaleButton, view.highContrastButton, view.reduceMotionButton,
                view.subtitlesButton, view.textScaleValueText, view.highContrastValueText,
                view.reduceMotionValueText, view.subtitlesValueText);
        }

        private static SettingsMenuReferences Create(
            CanvasGroup root, CanvasGroup hub, CanvasGroup unsavedDialog, CanvasGroup displayConfirmDialog,
            Text unsavedTitle, Text unsavedBody, Text unsavedApplyLabel, Text unsavedDiscardLabel, Text unsavedCancelLabel,
            Button unsavedApplyButton, Button unsavedDiscardButton, Button unsavedCancelButton,
            Text displayConfirmTitle, Text displayConfirmBody, Text displayConfirmKeepLabel, Text displayConfirmRevertLabel,
            Button displayConfirmKeepButton, Button displayConfirmRevertButton,
            Button englishButton, Button italianButton, Button audioCategoryButton, Button gameplayCategoryButton,
            Button graphicsCategoryButton, Button displayCategoryButton, Button keyboardCategoryButton, Button controllerCategoryButton,
            Button accessibilityCategoryButton, Button hubBackButton,
            MainMenuSettingsPageView audioPage, MainMenuSettingsPageView gameplayPage, MainMenuSettingsPageView graphicsPage,
            MainMenuSettingsPageView displayPage, MainMenuSettingsPageView keyboardPage, MainMenuSettingsPageView controllerPage,
            MainMenuSettingsPageView accessibilityPage,
            Slider masterVolumeSlider, Slider musicVolumeSlider, Slider sfxVolumeSlider, Slider uiVolumeSlider, Button audioOutputButton,
            Text masterVolumeValueText, Text musicVolumeValueText, Text sfxVolumeValueText, Text uiVolumeValueText, Text audioOutputValueText,
            Button autoAdvanceButton, Text autoAdvanceValueText,
            Button graphicsQualityButton, Slider renderScaleSlider, Button shadowQualityButton, Button shadowsButton,
            Button anisotropicButton, Button antialiasingButton, Text graphicsQualityValueText, Text renderScaleValueText,
            Text shadowQualityValueText, Text shadowsValueText, Text anisotropicValueText, Text antialiasingValueText,
            Button resolutionButton, Button monitorButton, Button screenModeButton, Button vsyncButton, Button fpsButton,
            Text resolutionValueText, Text monitorValueText, Text screenModeValueText, Text vsyncValueText, Text fpsValueText,
            Button keyboardResetButton, Button keyboardCancelButton, Text keyboardResetValueText, Text keyboardCancelValueText,
            MainMenuBindingRowView[] keyboardBindingRows,
            Button controllerMoveButton, Button controllerResetButton, Button controllerCancelButton,
            Text controllerMoveValueText, Text controllerResetValueText, Text controllerCancelValueText,
            MainMenuBindingRowView[] controllerBindingRows,
            Button textScaleButton, Button highContrastButton, Button reduceMotionButton,
            Button subtitlesButton, Text textScaleValueText, Text highContrastValueText,
            Text reduceMotionValueText, Text subtitlesValueText)
        {
            return new SettingsMenuReferences
            {
                root = root,
                hub = hub,
                unsavedDialog = unsavedDialog,
                displayConfirmDialog = displayConfirmDialog,
                unsavedTitle = unsavedTitle,
                unsavedBody = unsavedBody,
                unsavedApplyLabel = unsavedApplyLabel,
                unsavedDiscardLabel = unsavedDiscardLabel,
                unsavedCancelLabel = unsavedCancelLabel,
                unsavedApplyButton = unsavedApplyButton,
                unsavedDiscardButton = unsavedDiscardButton,
                unsavedCancelButton = unsavedCancelButton,
                displayConfirmTitle = displayConfirmTitle,
                displayConfirmBody = displayConfirmBody,
                displayConfirmKeepLabel = displayConfirmKeepLabel,
                displayConfirmRevertLabel = displayConfirmRevertLabel,
                displayConfirmKeepButton = displayConfirmKeepButton,
                displayConfirmRevertButton = displayConfirmRevertButton,
                englishButton = englishButton,
                italianButton = italianButton,
                audioCategoryButton = audioCategoryButton,
                gameplayCategoryButton = gameplayCategoryButton,
                graphicsCategoryButton = graphicsCategoryButton,
                displayCategoryButton = displayCategoryButton,
                keyboardCategoryButton = keyboardCategoryButton,
                controllerCategoryButton = controllerCategoryButton,
                accessibilityCategoryButton = accessibilityCategoryButton,
                hubBackButton = hubBackButton,
                audioPage = audioPage,
                gameplayPage = gameplayPage,
                graphicsPage = graphicsPage,
                displayPage = displayPage,
                keyboardPage = keyboardPage,
                controllerPage = controllerPage,
                accessibilityPage = accessibilityPage,
                masterVolumeSlider = masterVolumeSlider,
                musicVolumeSlider = musicVolumeSlider,
                sfxVolumeSlider = sfxVolumeSlider,
                uiVolumeSlider = uiVolumeSlider,
                audioOutputButton = audioOutputButton,
                masterVolumeValueText = masterVolumeValueText,
                musicVolumeValueText = musicVolumeValueText,
                sfxVolumeValueText = sfxVolumeValueText,
                uiVolumeValueText = uiVolumeValueText,
                audioOutputValueText = audioOutputValueText,
                autoAdvanceButton = autoAdvanceButton,
                autoAdvanceValueText = autoAdvanceValueText,
                graphicsQualityButton = graphicsQualityButton,
                renderScaleSlider = renderScaleSlider,
                shadowQualityButton = shadowQualityButton,
                shadowsButton = shadowsButton,
                anisotropicButton = anisotropicButton,
                antialiasingButton = antialiasingButton,
                graphicsQualityValueText = graphicsQualityValueText,
                renderScaleValueText = renderScaleValueText,
                shadowQualityValueText = shadowQualityValueText,
                shadowsValueText = shadowsValueText,
                anisotropicValueText = anisotropicValueText,
                antialiasingValueText = antialiasingValueText,
                resolutionButton = resolutionButton,
                monitorButton = monitorButton,
                screenModeButton = screenModeButton,
                vsyncButton = vsyncButton,
                fpsButton = fpsButton,
                resolutionValueText = resolutionValueText,
                monitorValueText = monitorValueText,
                screenModeValueText = screenModeValueText,
                vsyncValueText = vsyncValueText,
                fpsValueText = fpsValueText,
                keyboardResetButton = keyboardResetButton,
                keyboardCancelButton = keyboardCancelButton,
                keyboardResetValueText = keyboardResetValueText,
                keyboardCancelValueText = keyboardCancelValueText,
                keyboardBindingRows = keyboardBindingRows ?? Array.Empty<MainMenuBindingRowView>(),
                controllerMoveButton = controllerMoveButton,
                controllerResetButton = controllerResetButton,
                controllerCancelButton = controllerCancelButton,
                controllerMoveValueText = controllerMoveValueText,
                controllerResetValueText = controllerResetValueText,
                controllerCancelValueText = controllerCancelValueText,
                controllerBindingRows = controllerBindingRows ?? Array.Empty<MainMenuBindingRowView>(),
                textScaleButton = textScaleButton,
                highContrastButton = highContrastButton,
                reduceMotionButton = reduceMotionButton,
                subtitlesButton = subtitlesButton,
                textScaleValueText = textScaleValueText,
                highContrastValueText = highContrastValueText,
                reduceMotionValueText = reduceMotionValueText,
                subtitlesValueText = subtitlesValueText
            };
        }
    }

    internal sealed class SettingsMenuHost
    {
        public AudioMixer audioMixer;
        public string masterVolumeParameter;
        public string musicVolumeParameter;
        public string sfxVolumeParameter;
        public string uiVolumeParameter;
        public Func<bool> isItalian;
        public Action<bool> setItalian;
        public Func<string, string, string> localize;
        public Action<Button, UnityEngine.Events.UnityAction> bindButton;
        public Action<Slider, UnityEngine.Events.UnityAction<float>> bindSlider;
        public Action<CanvasGroup, bool> showGroup;
        public Action<Selectable> select;
        public Action close;
        public Action playBack;
        public Action playError;
        public Action<string, string> setStatus;
        public Action<float, bool> applyAccessibility;
    }

    internal sealed class SettingsMenuController : IDisposable
    {
        private const float DisplayConfirmationSeconds = 10f;
        private const string DynamicRangeThresholdParameter =
            "DynamicRangeThreshold";
        private const string DynamicRangeMakeupGainParameter =
            "DynamicRangeMakeupGain";

        private static readonly string[] ShadowQualityEnglish = { "Low", "Medium", "High", "Ultra" };
        private static readonly string[] ShadowQualityItalian = { "Bassa", "Media", "Alta", "Ultra" };
        private static readonly string[] TextScaleEnglish = { "Small", "Normal", "Large" };
        private static readonly string[] TextScaleItalian = { "Piccolo", "Normale", "Grande" };
        private static readonly string[] DynamicRangeEnglish =
            { "Full", "Balanced", "Night" };
        private static readonly string[] DynamicRangeItalian =
            { "Completa", "Bilanciata", "Notte" };
        private static readonly string[] BrightnessEnglish =
            { "Much Darker", "Darker", "Neutral", "Brighter", "Much Brighter" };
        private static readonly string[] BrightnessItalian =
            { "Molto scura", "Scura", "Neutra", "Chiara", "Molto chiara" };
        private static readonly string[] CameraShakeEnglish =
            { "Off", "Low", "Normal", "High" };
        private static readonly string[] CameraShakeItalian =
            { "Disattivata", "Bassa", "Normale", "Alta" };
        private static readonly string[] SubtitleSizeEnglish =
            { "Small", "Normal", "Large" };
        private static readonly string[] SubtitleSizeItalian =
            { "Piccoli", "Normali", "Grandi" };
        private static readonly string[] SubtitleBackgroundEnglish =
            { "Off", "Subtle", "Strong" };
        private static readonly string[] SubtitleBackgroundItalian =
            { "Disattivato", "Leggero", "Marcato" };
        private static readonly string[] DialogueTextSpeedEnglish =
            { "Slow", "Normal", "Fast" };
        private static readonly string[] DialogueTextSpeedItalian =
            { "Lenta", "Normale", "Veloce" };
        private static readonly string[] AutoAdvanceDelayEnglish =
            { "Short", "Normal", "Long" };
        private static readonly string[] AutoAdvanceDelayItalian =
            { "Breve", "Normale", "Lungo" };
        private static readonly string[] FastForwardModeEnglish =
            { "All Lines", "Read Lines Only" };
        private static readonly string[] FastForwardModeItalian =
            { "Tutte le battute", "Solo battute gi\u00e0 lette" };
        private static readonly string[] CombatPresentationSpeedEnglish =
            { "Slow", "Normal", "Fast" };
        private static readonly string[] CombatPresentationSpeedItalian =
            { "Lenta", "Normale", "Veloce" };
        private static readonly string[] MinimapOrientationEnglish =
            { "North Up", "Rotate with Player" };
        private static readonly string[] MinimapOrientationItalian =
            { "Nord in alto", "Ruota col giocatore" };
        private static readonly string[] SprintModeEnglish =
            { "Hold", "Toggle" };
        private static readonly string[] SprintModeItalian =
            { "Pressione continua", "Attiva/Disattiva" };
        private static readonly string[] ControllerVibrationEnglish =
            { "Off", "Low", "Normal", "High" };
        private static readonly string[] ControllerVibrationItalian =
            { "Disattivata", "Bassa", "Normale", "Alta" };
        private static readonly string[] ControllerDeadzoneEnglish =
            { "Low", "Normal", "High" };
        private static readonly string[] ControllerDeadzoneItalian =
            { "Bassa", "Normale", "Alta" };
        private static readonly float[] TextScaleValues = { 0.9f, 1f, 1.15f };
        private static readonly int[] ShadowMapSizes = { 512, 1024, 2048, 4096 };
        private static readonly int[] FpsValues = { -1, 30, 60, 90, 120, 144, 240 };
        private static readonly FullScreenMode[] ScreenModeValues =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.MaximizedWindow,
            FullScreenMode.Windowed
        };

        private static readonly Dictionary<UniversalRenderPipelineAsset,
            UniversalRenderPipelineAsset> RuntimeUrpAssets =
            new Dictionary<UniversalRenderPipelineAsset,
                UniversalRenderPipelineAsset>();
        private static readonly Dictionary<UniversalRenderPipelineAsset, float> RuntimeShadowDistances =
            new Dictionary<UniversalRenderPipelineAsset, float>();

        private static readonly string[] ControllerMoveOptions = { "<Gamepad>/leftStick", "<Gamepad>/dpad" };
        private static readonly BindingDefinition[] KeyboardBindings =
        {
            new BindingDefinition("move_up", "Move", "up", "<Keyboard>/w"),
            new BindingDefinition("move_down", "Move", "down", "<Keyboard>/s"),
            new BindingDefinition("move_left", "Move", "left", "<Keyboard>/a"),
            new BindingDefinition("move_right", "Move", "right", "<Keyboard>/d"),
            new BindingDefinition("pause", "Pause", null, "<Keyboard>/escape"),
            new BindingDefinition("game_menu", "OpenGameMenu", null, "<Keyboard>/tab"),
            new BindingDefinition("attack", "Attack", null, "<Mouse>/leftButton"),
            new BindingDefinition("interact", "Interact", null, "<Keyboard>/e"),
            new BindingDefinition("sprint", "Sprint", null, "<Keyboard>/leftShift"),
            new BindingDefinition("previous", "Previous", null, "<Keyboard>/1"),
            new BindingDefinition("next", "Next", null, "<Keyboard>/2"),
            new BindingDefinition("dialogue_auto", "DialogueAuto", null, "<Keyboard>/c"),
            new BindingDefinition("dialogue_fast", "DialogueFastForward", null, "<Keyboard>/f"),
            new BindingDefinition("dialogue_log", "DialogueLog", null, "<Keyboard>/l"),
            new BindingDefinition("world_ability", "WorldAbilityWheel", null, "<Keyboard>/q")
        };

        private static readonly BindingDefinition[] ControllerBindings =
        {
            new BindingDefinition("pause", "Pause", null, "<Gamepad>/start"),
            new BindingDefinition("game_menu", "OpenGameMenu", null, "<Gamepad>/select"),
            new BindingDefinition("attack", "Attack", null, "<Gamepad>/buttonWest"),
            new BindingDefinition("interact", "Interact", null, "<Gamepad>/buttonNorth"),
            new BindingDefinition("sprint", "Sprint", null, "<Gamepad>/leftStickPress"),
            new BindingDefinition("previous", "Previous", null, "<Gamepad>/dpad/left"),
            new BindingDefinition("next", "Next", null, "<Gamepad>/dpad/right"),
            new BindingDefinition("dialogue_auto", "DialogueAuto", null, "<Gamepad>/rightShoulder"),
            new BindingDefinition("dialogue_fast", "DialogueFastForward", null, "<Gamepad>/rightTrigger"),
            new BindingDefinition("dialogue_log", "DialogueLog", null, "<Gamepad>/rightStickPress"),
            new BindingDefinition("world_ability", "WorldAbilityWheel", null, "<Gamepad>/leftShoulder")
        };

        private readonly SettingsMenuReferences view;
        private readonly SettingsMenuHost host;
        private readonly Dictionary<SharedSettingsPage, MainMenuSettingsPageView> pages = new Dictionary<SharedSettingsPage, MainMenuSettingsPageView>();
        private readonly Dictionary<SharedSettingsPage, HelpCopy> defaultHelp = new Dictionary<SharedSettingsPage, HelpCopy>();
        private readonly List<Resolution> resolutions = new List<Resolution>();
        private readonly List<DisplayInfo> displays = new List<DisplayInfo>();
        private readonly List<AudioOutputDeviceInfo> audioDevices = new List<AudioOutputDeviceInfo>();
        private readonly IAudioOutputDeviceProvider audioOutputProvider;

        private GameSettingsData saved;
        private GameSettingsData draft;
        private GameSettingsData displayRollback;
        private SharedSettingsPage? activePage;
        private SharedSettingsPage? pendingBackPage;
        private bool savedItalian;
        private bool draftItalian;
        private CanvasGroup unsavedReturnGroup;
        private CanvasGroup displayReturnGroup;
        private IDisposable rebindSubscription;
        private BindingDevice pendingRebindDevice;
        private int pendingRebindIndex = -1;
        private bool displayConfirmationActive;
        private bool returnToHubAfterDisplayConfirmation;
        private bool isOpen;
        private float displayConfirmationDeadline;

        public bool IsOpen => isOpen;
        public bool ReduceMotion => saved != null && saved.reduceMotion;

        public SettingsMenuController(SettingsMenuReferences references, SettingsMenuHost settingsHost)
        {
            view = references ?? throw new ArgumentNullException(nameof(references));
            host = settingsHost ?? throw new ArgumentNullException(nameof(settingsHost));
            audioOutputProvider = AudioOutputDeviceProviderFactory.Create();
            RegisterPages();
            RefreshAudioDevices();
            RefreshDisplayOptions();
            saved = LoadSettings();
            draft = saved.Clone();
            savedItalian = draftItalian = host.isItalian?.Invoke() == true;
            ApplyAll(saved);
            WireView();
            RefreshLanguage();
            Hide();
        }

        public void Dispose()
        {
            rebindSubscription?.Dispose();
            rebindSubscription = null;
        }

        public void Open()
        {
            CancelRebind();
            RefreshAudioDevices();
            RefreshDisplayOptions();
            saved = LoadSettings();
            draft = saved.Clone();
            savedItalian = draftItalian = host.isItalian?.Invoke() == true;
            isOpen = true;
            Show(view.root, true);
            ShowHub();
        }

        public void Hide()
        {
            CancelRebind();
            isOpen = false;
            activePage = null;
            pendingBackPage = null;
            displayConfirmationActive = false;
            Show(view.hub, false);
            HidePages();
            Show(view.unsavedDialog, false);
            Show(view.displayConfirmDialog, false);
            Show(view.root, false);
        }

        public void Tick()
        {
            if (!displayConfirmationActive)
            {
                return;
            }

            float remaining = displayConfirmationDeadline - Time.unscaledTime;
            if (remaining <= 0f)
            {
                RevertDisplaySettings();
                return;
            }

            SetText(view.displayConfirmBody, BuildDisplayConfirmationBody(Mathf.CeilToInt(remaining)));
        }

        public void HandleBack()
        {
            if (pendingBackPage.HasValue)
            {
                CancelPendingBack();
                return;
            }

            if (displayConfirmationActive)
            {
                KeepDisplaySettings();
                return;
            }

            if (activePage.HasValue)
            {
                TryBackFromPage(activePage.Value);
                return;
            }

            Close();
        }

        public void RefreshLanguage()
        {
            SetText(view.unsavedTitle, Localize("Unsaved Changes", "Modifiche non salvate"));
            SetText(view.unsavedBody, Localize("You changed settings without applying them. What do you want to do?", "Hai modificato le impostazioni senza applicarle. Cosa vuoi fare?"));
            SetText(view.unsavedApplyLabel, Localize("Apply", "Conferma"));
            SetText(view.unsavedDiscardLabel, Localize("Discard", "Scarta"));
            SetText(view.unsavedCancelLabel, Localize("Cancel", "Annulla"));
            SetText(view.displayConfirmTitle, Localize("Confirm Display Settings", "Conferma impostazioni display"));
            SetText(view.displayConfirmKeepLabel, Localize("Keep", "Mantieni"));
            SetText(view.displayConfirmRevertLabel, Localize("Revert", "Ripristina"));

            foreach (KeyValuePair<SharedSettingsPage, MainMenuSettingsPageView> pair in pages)
            {
                MainMenuSettingsPageView page = pair.Value;
                SetText(GetButtonLabel(page.applyButton), Localize("Apply", "Conferma"));
                SetText(GetButtonLabel(page.backButton), Localize("Back", "Indietro"));
                UpdateDirtyState(pair.Key);
            }

            UpdateLanguageButtons();
            RefreshAllControls();
            if (activePage.HasValue)
            {
                SetPageHelp(activePage.Value, defaultHelp[activePage.Value]);
            }
        }

        private void RegisterPages()
        {
            RegisterPage(SharedSettingsPage.Audio, view.audioPage,
                "Adjust overall loudness, music, effects, and the preferred audio output target.",
                "Regola volume generale, musica, effetti e dispositivo audio preferito.");
            RegisterPage(SharedSettingsPage.Gameplay, view.gameplayPage,
                "Change player-facing gameplay preferences.",
                "Modifica le preferenze di gioco visibili al giocatore.");
            RegisterPage(SharedSettingsPage.Graphics, view.graphicsPage,
                "Tune visual quality, render scale, shadows, anisotropic filtering, and anti-aliasing.",
                "Regola qualit\u00e0 visiva, scala di rendering, ombre, filtro anisotropico e antialiasing.");
            RegisterPage(SharedSettingsPage.Display, view.displayPage,
                "Adjust resolution, monitor, screen mode, VSync, and maximum frame rate.",
                "Regola risoluzione, monitor, modalit\u00e0 schermo, VSync e FPS massimi.");
            RegisterPage(SharedSettingsPage.Keyboard, view.keyboardPage,
                "Select a command and press a new keyboard or mouse input.",
                "Seleziona un comando e premi un nuovo input da tastiera o mouse.");
            RegisterPage(SharedSettingsPage.Controller, view.controllerPage,
                "Select a command and press a new controller input.",
                "Seleziona un comando e premi un nuovo input del controller.");
            RegisterPage(SharedSettingsPage.Accessibility, view.accessibilityPage,
                "Adjust readability, motion, contrast, and subtitle preferences.",
                "Regola leggibilit\u00e0, movimento, contrasto e preferenze sottotitoli.");
            RegisterPage(SharedSettingsPage.Language, view.languagePage,
                "Choose the interface and text language, then confirm to apply it.",
                "Scegli la lingua dell'interfaccia e dei testi, poi conferma per applicarla.");
        }

        private void RegisterPage(SharedSettingsPage page, MainMenuSettingsPageView pageView, string englishHelp, string italianHelp)
        {
            pages[page] = pageView ?? new MainMenuSettingsPageView();
            defaultHelp[page] = new HelpCopy(englishHelp, italianHelp);
        }

        private void WireView()
        {
            BindButton(view.englishButton, () => Change(SharedSettingsPage.Language, () => draftItalian = false));
            BindButton(view.italianButton, () => Change(SharedSettingsPage.Language, () => draftItalian = true));
            BindButton(view.languageCategoryButton, () => OpenPage(SharedSettingsPage.Language));
            BindButton(view.audioCategoryButton, () => OpenPage(SharedSettingsPage.Audio));
            BindButton(view.gameplayCategoryButton, () => OpenPage(SharedSettingsPage.Gameplay));
            BindButton(view.graphicsCategoryButton, () => OpenPage(SharedSettingsPage.Graphics));
            BindButton(view.displayCategoryButton, () => OpenPage(SharedSettingsPage.Display));
            BindButton(view.keyboardCategoryButton, () => OpenPage(SharedSettingsPage.Keyboard));
            BindButton(view.controllerCategoryButton, () => OpenPage(SharedSettingsPage.Controller));
            BindButton(view.accessibilityCategoryButton, () => OpenPage(SharedSettingsPage.Accessibility));
            BindButton(view.hubBackButton, Close);

            foreach (KeyValuePair<SharedSettingsPage, MainMenuSettingsPageView> pair in pages)
            {
                SharedSettingsPage page = pair.Key;
                BindButton(pair.Value.applyButton, () => ApplyPage(page));
                BindButton(pair.Value.backButton, () => TryBackFromPage(page));
            }

            BindSlider(view.masterVolumeSlider, value => Change(SharedSettingsPage.Audio, () => draft.masterVolume = Mathf.Clamp01(value)));
            BindSlider(view.musicVolumeSlider, value => Change(SharedSettingsPage.Audio, () => draft.musicVolume = Mathf.Clamp01(value)));
            BindSlider(view.sfxVolumeSlider, value => Change(SharedSettingsPage.Audio, () => draft.sfxVolume = Mathf.Clamp01(value)));
            BindSlider(view.uiVolumeSlider, value => Change(SharedSettingsPage.Audio, () => draft.uiVolume = Mathf.Clamp01(value)));
            BindButton(view.audioOutputButton, () =>
            {
                RefreshAudioDevices();
                draft.audioOutputIndex = NextIndex(draft.audioOutputIndex, audioDevices.Count);
                draft.audioOutputDeviceId = GetAudioDeviceId(draft.audioOutputIndex);
                RefreshPage(SharedSettingsPage.Audio);
            });
            BindButton(view.dynamicRangeButton, () => Change(
                SharedSettingsPage.Audio,
                () => draft.dynamicRangeIndex = NextIndex(
                    draft.dynamicRangeIndex,
                    DynamicRangeEnglish.Length)));
            BindButton(view.muteAudioWhenUnfocusedButton, () => Change(
                SharedSettingsPage.Audio,
                () => draft.muteAudioWhenUnfocused =
                    !draft.muteAudioWhenUnfocused));

            BindButton(view.autoAdvanceButton, () => Change(SharedSettingsPage.Gameplay, () => draft.autoAdvanceDialogues = !draft.autoAdvanceDialogues));
            BindButton(view.narrativeAutoAdvanceButton, () => Change(SharedSettingsPage.Gameplay, () => draft.autoAdvanceNarrativeSequences = !draft.autoAdvanceNarrativeSequences));
            BindButton(view.dialogueTextSpeedButton, () => Change(SharedSettingsPage.Gameplay, () => draft.dialogueTextSpeedIndex = NextIndex(draft.dialogueTextSpeedIndex, DialogueTextSpeedEnglish.Length)));
            BindButton(view.autoAdvanceDelayButton, () => Change(SharedSettingsPage.Gameplay, () => draft.autoAdvanceDelayIndex = NextIndex(draft.autoAdvanceDelayIndex, AutoAdvanceDelayEnglish.Length)));
            BindButton(view.fastForwardModeButton, () => Change(SharedSettingsPage.Gameplay, () => draft.fastForwardModeIndex = NextIndex(draft.fastForwardModeIndex, FastForwardModeEnglish.Length)));
            BindButton(view.rememberCombatCommandsButton, () => Change(SharedSettingsPage.Gameplay, () => draft.rememberPreviousCombatCommands = !draft.rememberPreviousCombatCommands));
            BindButton(view.rememberCombatTargetButton, () => Change(SharedSettingsPage.Gameplay, () => draft.rememberLastCombatTarget = !draft.rememberLastCombatTarget));
            BindButton(view.combatPresentationSpeedButton, () => Change(SharedSettingsPage.Gameplay, () => draft.combatPresentationSpeedIndex = NextIndex(draft.combatPresentationSpeedIndex, CombatPresentationSpeedEnglish.Length)));
            BindButton(view.combatHintsButton, () => Change(SharedSettingsPage.Gameplay, () => draft.combatHints = !draft.combatHints));
            BindButton(view.autoOpenCombatLogButton, () => Change(SharedSettingsPage.Gameplay, () => draft.autoOpenCombatLog = !draft.autoOpenCombatLog));
            BindButton(view.minimapOrientationButton, () => Change(SharedSettingsPage.Gameplay, () => draft.minimapOrientationIndex = NextIndex(draft.minimapOrientationIndex, MinimapOrientationEnglish.Length)));
            BindButton(view.questIndicatorsButton, () => Change(SharedSettingsPage.Gameplay, () => draft.showQuestIndicators = !draft.showQuestIndicators));
            BindButton(view.interactionPromptsButton, () => Change(SharedSettingsPage.Gameplay, () => draft.showInteractionPrompts = !draft.showInteractionPrompts));
            BindButton(view.rememberTrackedQuestButton, () => Change(SharedSettingsPage.Gameplay, () => draft.rememberTrackedQuest = !draft.rememberTrackedQuest));
            BindButton(view.sprintModeButton, () => Change(SharedSettingsPage.Gameplay, () => draft.sprintModeIndex = NextIndex(draft.sprintModeIndex, SprintModeEnglish.Length)));
            BindButton(view.graphicsQualityButton, () => Change(SharedSettingsPage.Graphics, () => draft.qualityIndex = NextIndex(draft.qualityIndex, GetQualityCount())));
            BindSlider(view.renderScaleSlider, value => Change(SharedSettingsPage.Graphics, () => draft.renderScale = Mathf.Round(Mathf.Clamp(value, 0.5f, 1.5f) * 20f) / 20f));
            BindButton(view.shadowQualityButton, () => Change(SharedSettingsPage.Graphics, () => draft.shadowQualityIndex = NextIndex(draft.shadowQualityIndex, ShadowQualityEnglish.Length)));
            BindButton(view.shadowsButton, () => Change(SharedSettingsPage.Graphics, () => draft.shadowsEnabled = !draft.shadowsEnabled));
            BindButton(view.anisotropicButton, () => Change(SharedSettingsPage.Graphics, () => draft.anisotropicFiltering = !draft.anisotropicFiltering));
            BindButton(view.antialiasingButton, () => Change(SharedSettingsPage.Graphics, () => draft.antiAliasing = !draft.antiAliasing));

            BindButton(view.resolutionButton, () => Change(SharedSettingsPage.Display, () => draft.resolutionIndex = NextIndex(draft.resolutionIndex, resolutions.Count)));
            BindButton(view.monitorButton, () => Change(SharedSettingsPage.Display, () => draft.displayIndex = NextIndex(draft.displayIndex, displays.Count)));
            BindButton(view.screenModeButton, () => Change(SharedSettingsPage.Display, () => draft.screenModeIndex = NextIndex(draft.screenModeIndex, ScreenModeValues.Length)));
            BindButton(view.vsyncButton, () => Change(SharedSettingsPage.Display, () => draft.vsync = !draft.vsync));
            BindButton(view.fpsButton, () => Change(SharedSettingsPage.Display, () => draft.fpsCapIndex = NextIndex(draft.fpsCapIndex, FpsValues.Length)));
            BindButton(view.brightnessButton, () => Change(
                SharedSettingsPage.Display,
                () => draft.brightnessIndex = NextIndex(
                    draft.brightnessIndex,
                    BrightnessEnglish.Length)));

            BindButton(view.keyboardResetButton, ResetKeyboardBindings);
            BindButton(view.keyboardCancelButton, CancelCurrentRebind);
            WireBindingRows(view.keyboardBindingRows, BindingDevice.Keyboard);
            BindButton(view.controllerMoveButton, () => Change(SharedSettingsPage.Controller, () => draft.controllerMoveIndex = NextIndex(draft.controllerMoveIndex, ControllerMoveOptions.Length)));
            BindButton(view.controllerVibrationButton, () => Change(SharedSettingsPage.Controller, () => draft.controllerVibrationIndex = NextIndex(draft.controllerVibrationIndex, ControllerVibrationEnglish.Length)));
            BindButton(view.controllerDeadzoneButton, () => Change(SharedSettingsPage.Controller, () => draft.controllerDeadzoneIndex = NextIndex(draft.controllerDeadzoneIndex, ControllerDeadzoneEnglish.Length)));
            BindButton(view.controllerResetButton, ResetControllerBindings);
            BindButton(view.controllerCancelButton, CancelCurrentRebind);
            WireBindingRows(view.controllerBindingRows, BindingDevice.Controller);

            BindButton(view.textScaleButton, () => Change(SharedSettingsPage.Accessibility, () => draft.textScaleIndex = NextIndex(draft.textScaleIndex, TextScaleValues.Length)));
            BindButton(view.highContrastButton, () => Change(SharedSettingsPage.Accessibility, () => draft.highContrast = !draft.highContrast));
            BindButton(view.reduceMotionButton, () => Change(SharedSettingsPage.Accessibility, () => draft.reduceMotion = !draft.reduceMotion));
            BindButton(view.subtitlesButton, () => Change(SharedSettingsPage.Accessibility, () => draft.subtitles = !draft.subtitles));
            BindButton(view.cameraShakeButton, () => Change(
                SharedSettingsPage.Accessibility,
                () => draft.cameraShakeIndex = NextIndex(
                    draft.cameraShakeIndex,
                    CameraShakeEnglish.Length)));
            BindButton(view.reduceFlashesButton, () => Change(
                SharedSettingsPage.Accessibility,
                () => draft.reduceFlashes = !draft.reduceFlashes));
            BindButton(view.subtitleSizeButton, () => Change(
                SharedSettingsPage.Accessibility,
                () => draft.subtitleSizeIndex = NextIndex(
                    draft.subtitleSizeIndex,
                    SubtitleSizeEnglish.Length)));
            BindButton(view.subtitleBackgroundButton, () => Change(
                SharedSettingsPage.Accessibility,
                () => draft.subtitleBackgroundIndex = NextIndex(
                    draft.subtitleBackgroundIndex,
                    SubtitleBackgroundEnglish.Length)));

            BindButton(view.unsavedApplyButton, ApplyPendingBack);
            BindButton(view.unsavedDiscardButton, DiscardPendingBack);
            BindButton(view.unsavedCancelButton, CancelPendingBack);
            BindButton(view.displayConfirmKeepButton, KeepDisplaySettings);
            BindButton(view.displayConfirmRevertButton, RevertDisplaySettings);
            WireHelpTargets();
        }

        private void WireBindingRows(MainMenuBindingRowView[] rows, BindingDevice device)
        {
            for (int i = 0; rows != null && i < rows.Length; i++)
            {
                int index = i;
                if (rows[i] != null)
                {
                    BindButton(rows[i].rebindButton, () => BeginRebind(device, index));
                }
            }
        }

        private void WireHelpTargets()
        {
            if (view.root == null)
            {
                return;
            }

            MainMenuHelpTarget[] targets = view.root.GetComponentsInChildren<MainMenuHelpTarget>(true);
            for (int i = 0; i < targets.Length; i++)
            {
                MainMenuHelpTarget target = targets[i];
                if (target == null)
                {
                    continue;
                }

                SharedSettingsPage page = GetPageForTransform(target.transform);
                EventTrigger trigger = target.GetComponent<EventTrigger>();
                if (trigger == null)
                {
                    trigger = target.gameObject.AddComponent<EventTrigger>();
                }

                AddTrigger(trigger, EventTriggerType.PointerEnter, _ => SetPageHelp(page, new HelpCopy(target.English, target.Italian)));
                AddTrigger(trigger, EventTriggerType.Select, _ => SetPageHelp(page, new HelpCopy(target.English, target.Italian)));
            }
        }

        private SharedSettingsPage GetPageForTransform(Transform target)
        {
            foreach (KeyValuePair<SharedSettingsPage, MainMenuSettingsPageView> pair in pages)
            {
                if (pair.Value?.group != null && target.IsChildOf(pair.Value.group.transform))
                {
                    return pair.Key;
                }
            }

            return SharedSettingsPage.Audio;
        }

        private void OpenPage(SharedSettingsPage page)
        {
            CancelRebind();
            activePage = page;
            Show(view.hub, false);
            HidePages();
            RefreshPage(page);
            SetPageHelp(page, defaultHelp[page]);
            MainMenuSettingsPageView pageView = pages[page];
            Show(pageView.group, true);
            SettingsScrollView scrollView = pageView.group != null
                ? pageView.group.GetComponentInChildren<
                    SettingsScrollView>(true)
                : null;
            scrollView?.ResetToTop();
            Select(pageView.firstSelectable != null
                ? pageView.firstSelectable
                : pageView.applyButton);
        }

        private void ShowHub()
        {
            CancelRebind();
            activePage = null;
            Show(view.root, true);
            HidePages();
            Show(view.unsavedDialog, false);
            Show(view.displayConfirmDialog, false);
            Show(view.hub, true);
            UpdateLanguageButtons();
            Select(view.gameplayCategoryButton);
        }

        private void Close()
        {
            host.playBack?.Invoke();
            Hide();
            host.close?.Invoke();
        }

        private void HidePages()
        {
            foreach (MainMenuSettingsPageView page in pages.Values)
            {
                Show(page?.group, false);
            }
        }

        private void TryBackFromPage(SharedSettingsPage page)
        {
            CancelRebind();
            if (!IsPageDirty(page))
            {
                ShowHub();
                return;
            }

            pendingBackPage = page;
            unsavedReturnGroup = pages[page].group;
            Show(unsavedReturnGroup, false);
            Show(view.unsavedDialog, true);
            Select(view.unsavedCancelButton);
        }

        private void ApplyPendingBack()
        {
            bool displayChanged = pendingBackPage == SharedSettingsPage.Display && IsPageDirty(SharedSettingsPage.Display);
            if (pendingBackPage.HasValue)
            {
                ApplyPage(pendingBackPage.Value);
            }

            pendingBackPage = null;
            unsavedReturnGroup = null;
            Show(view.unsavedDialog, false);
            if (displayConfirmationActive)
            {
                returnToHubAfterDisplayConfirmation = displayChanged;
                return;
            }

            ShowHub();
        }

        private void DiscardPendingBack()
        {
            if (pendingBackPage.HasValue)
            {
                CopyPage(saved, draft, pendingBackPage.Value);
                if (pendingBackPage.Value == SharedSettingsPage.Language) draftItalian = savedItalian;
                host.setStatus?.Invoke("Changes discarded.", "Modifiche scartate.");
            }

            pendingBackPage = null;
            unsavedReturnGroup = null;
            Show(view.unsavedDialog, false);
            ShowHub();
        }

        private void CancelPendingBack()
        {
            CanvasGroup returnGroup = unsavedReturnGroup;
            SharedSettingsPage? page = pendingBackPage;
            pendingBackPage = null;
            unsavedReturnGroup = null;
            Show(view.unsavedDialog, false);
            Show(returnGroup, true);
            if (page.HasValue)
            {
                MainMenuSettingsPageView pageView = pages[page.Value];
                Select(pageView.firstSelectable != null ? pageView.firstSelectable : pageView.applyButton);
            }
        }

        private void Change(SharedSettingsPage page, Action change)
        {
            change?.Invoke();
            RefreshPage(page);
        }

        private void ApplyPage(SharedSettingsPage page)
        {
            if (page == SharedSettingsPage.Language)
            {
                savedItalian = draftItalian;
                host.setItalian?.Invoke(savedItalian);
                RefreshPage(page);
                SetPageHelp(page, new HelpCopy("Settings applied.", "Impostazioni confermate."));
                host.setStatus?.Invoke("Settings applied.", "Impostazioni confermate.");
                if (view.languagePage?.group != null && view.languagePage.group.gameObject.activeInHierarchy)
                    Select(view.languagePage.applyButton);
                return;
            }
            bool wasDirty = IsPageDirty(page);
            if (page == SharedSettingsPage.Display && wasDirty)
            {
                displayRollback = saved.Clone();
            }

            CopyPage(draft, saved, page);
            SaveSettings(saved);
            ApplyPageSettings(saved, page);
            RefreshPage(page);
            SetPageHelp(page, new HelpCopy("Settings applied.", "Impostazioni confermate."));
            host.setStatus?.Invoke("Settings applied.", "Impostazioni confermate.");
            if (page == SharedSettingsPage.Display && wasDirty)
            {
                ShowDisplayConfirmation();
            }
        }

        private void RefreshAllControls()
        {
            if (draft == null)
            {
                return;
            }

            foreach (SharedSettingsPage page in pages.Keys)
            {
                RefreshPage(page);
            }
        }

        private void RefreshPage(SharedSettingsPage page)
        {
            switch (page)
            {
                case SharedSettingsPage.Language:
                    UpdateLanguageButtons();
                    if (view.languagePage != null) view.languagePage.firstSelectable = draftItalian ? view.italianButton : view.englishButton;
                    break;
                case SharedSettingsPage.Audio:
                    RefreshAudioControls();
                    break;
                case SharedSettingsPage.Gameplay:
                    SetText(view.autoAdvanceValueText, FormatOnOff(draft.autoAdvanceDialogues));
                    SetText(view.narrativeAutoAdvanceValueText, FormatOnOff(draft.autoAdvanceNarrativeSequences));
                    SetText(view.dialogueTextSpeedValueText, LocalizedOption(DialogueTextSpeedEnglish, DialogueTextSpeedItalian, draft.dialogueTextSpeedIndex));
                    SetText(view.autoAdvanceDelayValueText, LocalizedOption(AutoAdvanceDelayEnglish, AutoAdvanceDelayItalian, draft.autoAdvanceDelayIndex));
                    SetText(view.fastForwardModeValueText, LocalizedOption(FastForwardModeEnglish, FastForwardModeItalian, draft.fastForwardModeIndex));
                    SetText(view.rememberCombatCommandsValueText, FormatOnOff(draft.rememberPreviousCombatCommands));
                    SetText(view.rememberCombatTargetValueText, FormatOnOff(draft.rememberLastCombatTarget));
                    SetText(view.combatPresentationSpeedValueText, LocalizedOption(CombatPresentationSpeedEnglish, CombatPresentationSpeedItalian, draft.combatPresentationSpeedIndex));
                    SetText(view.combatHintsValueText, FormatOnOff(draft.combatHints));
                    SetText(view.autoOpenCombatLogValueText, FormatOnOff(draft.autoOpenCombatLog));
                    SetText(view.minimapOrientationValueText, LocalizedOption(MinimapOrientationEnglish, MinimapOrientationItalian, draft.minimapOrientationIndex));
                    SetText(view.questIndicatorsValueText, FormatOnOff(draft.showQuestIndicators));
                    SetText(view.interactionPromptsValueText, FormatOnOff(draft.showInteractionPrompts));
                    SetText(view.rememberTrackedQuestValueText, FormatOnOff(draft.rememberTrackedQuest));
                    SetText(view.sprintModeValueText, LocalizedOption(SprintModeEnglish, SprintModeItalian, draft.sprintModeIndex));
                    break;
                case SharedSettingsPage.Graphics:
                    RefreshGraphicsControls();
                    break;
                case SharedSettingsPage.Display:
                    RefreshDisplayControls();
                    break;
                case SharedSettingsPage.Keyboard:
                    RefreshKeyboardControls();
                    break;
                case SharedSettingsPage.Controller:
                    RefreshControllerControls();
                    break;
                case SharedSettingsPage.Accessibility:
                    RefreshAccessibilityControls();
                    break;
            }

            UpdateDirtyState(page);
        }

        private void RefreshAudioControls()
        {
            view.masterVolumeSlider?.SetValueWithoutNotify(draft.masterVolume);
            view.musicVolumeSlider?.SetValueWithoutNotify(draft.musicVolume);
            view.sfxVolumeSlider?.SetValueWithoutNotify(draft.sfxVolume);
            view.uiVolumeSlider?.SetValueWithoutNotify(draft.uiVolume);
            SetText(view.masterVolumeValueText, FormatPercent(draft.masterVolume));
            SetText(view.musicVolumeValueText, FormatPercent(draft.musicVolume));
            SetText(view.sfxVolumeValueText, FormatPercent(draft.sfxVolume));
            SetText(view.uiVolumeValueText, FormatPercent(draft.uiVolume));
            ResolveAudioSelection(draft);
            AudioOutputDeviceInfo device = GetAudioDevice(draft.audioOutputIndex);
            SetText(view.audioOutputValueText, device != null ? device.displayName : Localize("System Default", "Predefinito di sistema"));
            SetText(view.dynamicRangeValueText, LocalizedOption(
                DynamicRangeEnglish,
                DynamicRangeItalian,
                draft.dynamicRangeIndex));
            SetText(
                view.muteAudioWhenUnfocusedValueText,
                FormatOnOff(draft.muteAudioWhenUnfocused));
        }

        private void RefreshGraphicsControls()
        {
            view.renderScaleSlider?.SetValueWithoutNotify(draft.renderScale);
            SetText(view.graphicsQualityValueText, GetQualityLabel(draft.qualityIndex));
            SetText(view.renderScaleValueText, Mathf.RoundToInt(draft.renderScale * 100f) + "%");
            SetText(view.shadowQualityValueText, LocalizedOption(ShadowQualityEnglish, ShadowQualityItalian, draft.shadowQualityIndex));
            SetText(view.shadowsValueText, FormatOnOff(draft.shadowsEnabled));
            SetText(view.anisotropicValueText, FormatOnOff(draft.anisotropicFiltering));
            SetText(view.antialiasingValueText, FormatOnOff(draft.antiAliasing));
        }

        private void RefreshDisplayControls()
        {
            RefreshDisplayOptions();
            draft.resolutionIndex = Mathf.Clamp(draft.resolutionIndex, 0, Mathf.Max(0, resolutions.Count - 1));
            draft.displayIndex = Mathf.Clamp(draft.displayIndex, 0, Mathf.Max(0, displays.Count - 1));
            SetText(view.resolutionValueText, GetResolutionLabel(draft.resolutionIndex));
            SetText(view.monitorValueText, GetMonitorLabel(draft.displayIndex));
            SetText(view.screenModeValueText, GetScreenModeLabel(draft.screenModeIndex));
            SetText(view.vsyncValueText, FormatOnOff(draft.vsync));
            SetText(view.fpsValueText, GetFpsLabel(draft.fpsCapIndex));
            SetText(view.brightnessValueText, LocalizedOption(
                BrightnessEnglish,
                BrightnessItalian,
                draft.brightnessIndex));
        }

        private void RefreshKeyboardControls()
        {
            SetText(view.keyboardResetValueText, Localize("Reset", "Ripristina"));
            SetText(view.keyboardCancelValueText, Localize("Cancel", "Annulla"));
            RefreshBindingRows(view.keyboardBindingRows, draft.keyboardBindings, BindingDevice.Keyboard);
        }

        private void RefreshControllerControls()
        {
            string movePath = ControllerMoveOptions[Mathf.Clamp(
                draft.controllerMoveIndex,
                0,
                ControllerMoveOptions.Length - 1)];
            SetBindingDisplay(
                view.controllerMoveButton,
                view.controllerMoveValueText,
                movePath,
                PathToDisplay(movePath));
            SetText(view.controllerVibrationValueText, LocalizedOption(
                ControllerVibrationEnglish,
                ControllerVibrationItalian,
                draft.controllerVibrationIndex));
            SetText(view.controllerDeadzoneValueText, LocalizedOption(
                ControllerDeadzoneEnglish,
                ControllerDeadzoneItalian,
                draft.controllerDeadzoneIndex));
            SetText(view.controllerResetValueText, Localize("Reset", "Ripristina"));
            SetText(view.controllerCancelValueText, Localize("Cancel", "Annulla"));
            RefreshBindingRows(view.controllerBindingRows, draft.controllerBindings, BindingDevice.Controller);
        }

        private void RefreshBindingRows(MainMenuBindingRowView[] rows, string[] bindings, BindingDevice device)
        {
            for (int i = 0; rows != null && bindings != null && i < rows.Length && i < bindings.Length; i++)
            {
                MainMenuBindingRowView row = rows[i];
                if (row?.valueText == null)
                {
                    continue;
                }

                if (pendingRebindDevice == device && pendingRebindIndex == i)
                {
                    InputGlyphDisplay pendingDisplay = row.rebindButton != null
                        ? row.rebindButton.GetComponent<InputGlyphDisplay>()
                        : null;
                    string pendingText = Localize(
                        "Press an input...",
                        "Premi un input...");
                    if (pendingDisplay != null)
                    {
                        pendingDisplay.ShowFallback(pendingText);
                    }
                    else
                    {
                        row.valueText.text = pendingText;
                    }
                    continue;
                }

                SetBindingDisplay(
                    row.rebindButton,
                    row.valueText,
                    bindings[i],
                    PathToDisplay(bindings[i]));
            }
        }

        private static void SetBindingDisplay(
            Button button,
            Text valueText,
            string controlPath,
            string fallback)
        {
            InputGlyphDisplay glyphDisplay = button != null
                ? button.GetComponent<InputGlyphDisplay>()
                : null;
            if (glyphDisplay != null)
            {
                glyphDisplay.SetControlPath(controlPath, fallback);
                return;
            }

            SetText(valueText, fallback);
        }

        private void RefreshAccessibilityControls()
        {
            SetText(view.textScaleValueText, LocalizedOption(TextScaleEnglish, TextScaleItalian, draft.textScaleIndex));
            SetText(view.highContrastValueText, FormatOnOff(draft.highContrast));
            SetText(view.reduceMotionValueText, FormatOnOff(draft.reduceMotion));
            SetText(view.subtitlesValueText, FormatOnOff(draft.subtitles));
            SetText(view.cameraShakeValueText, LocalizedOption(
                CameraShakeEnglish,
                CameraShakeItalian,
                draft.cameraShakeIndex));
            SetText(
                view.reduceFlashesValueText,
                FormatOnOff(draft.reduceFlashes));
            SetText(view.subtitleSizeValueText, LocalizedOption(
                SubtitleSizeEnglish,
                SubtitleSizeItalian,
                draft.subtitleSizeIndex));
            SetText(view.subtitleBackgroundValueText, LocalizedOption(
                SubtitleBackgroundEnglish,
                SubtitleBackgroundItalian,
                draft.subtitleBackgroundIndex));
        }

        private void UpdateDirtyState(SharedSettingsPage page)
        {
            MainMenuSettingsPageView pageView = pages[page];
            SetText(pageView?.dirtyText, IsPageDirty(page) ? Localize("Unsaved changes", "Modifiche non salvate") : string.Empty);
        }

        private bool IsPageDirty(SharedSettingsPage page)
        {
            if (draft == null || saved == null)
            {
                return false;
            }

            switch (page)
            {
                case SharedSettingsPage.Language:
                    return draftItalian != savedItalian;
                case SharedSettingsPage.Audio:
                    return !FloatEqual(draft.masterVolume, saved.masterVolume) || !FloatEqual(draft.musicVolume, saved.musicVolume) ||
                           !FloatEqual(draft.sfxVolume, saved.sfxVolume) || !FloatEqual(draft.uiVolume, saved.uiVolume) ||
                           draft.audioOutputIndex != saved.audioOutputIndex ||
                           draft.audioOutputDeviceId != saved.audioOutputDeviceId ||
                           draft.dynamicRangeIndex != saved.dynamicRangeIndex ||
                           draft.muteAudioWhenUnfocused !=
                               saved.muteAudioWhenUnfocused;
                case SharedSettingsPage.Gameplay:
                    return draft.autoAdvanceDialogues != saved.autoAdvanceDialogues ||
                        draft.autoAdvanceNarrativeSequences != saved.autoAdvanceNarrativeSequences ||
                        draft.dialogueTextSpeedIndex != saved.dialogueTextSpeedIndex ||
                        draft.autoAdvanceDelayIndex != saved.autoAdvanceDelayIndex ||
                        draft.fastForwardModeIndex != saved.fastForwardModeIndex ||
                        draft.rememberPreviousCombatCommands !=
                            saved.rememberPreviousCombatCommands ||
                        draft.rememberLastCombatTarget !=
                            saved.rememberLastCombatTarget ||
                        draft.combatPresentationSpeedIndex !=
                            saved.combatPresentationSpeedIndex ||
                        draft.combatHints != saved.combatHints ||
                        draft.autoOpenCombatLog != saved.autoOpenCombatLog ||
                        draft.minimapOrientationIndex != saved.minimapOrientationIndex ||
                        draft.showQuestIndicators != saved.showQuestIndicators ||
                        draft.showInteractionPrompts != saved.showInteractionPrompts ||
                        draft.rememberTrackedQuest != saved.rememberTrackedQuest ||
                        draft.sprintModeIndex != saved.sprintModeIndex;
                case SharedSettingsPage.Graphics:
                    return draft.qualityIndex != saved.qualityIndex || !FloatEqual(draft.renderScale, saved.renderScale) ||
                           draft.shadowQualityIndex != saved.shadowQualityIndex || draft.shadowsEnabled != saved.shadowsEnabled ||
                           draft.anisotropicFiltering != saved.anisotropicFiltering || draft.antiAliasing != saved.antiAliasing;
                case SharedSettingsPage.Display:
                    return draft.resolutionIndex != saved.resolutionIndex || draft.displayIndex != saved.displayIndex ||
                           draft.screenModeIndex != saved.screenModeIndex || draft.vsync != saved.vsync ||
                           draft.fpsCapIndex != saved.fpsCapIndex ||
                           draft.brightnessIndex != saved.brightnessIndex;
                case SharedSettingsPage.Keyboard:
                    return !BindingsEqual(draft.keyboardBindings, saved.keyboardBindings);
                case SharedSettingsPage.Controller:
                    return draft.controllerMoveIndex != saved.controllerMoveIndex ||
                        draft.controllerVibrationIndex != saved.controllerVibrationIndex ||
                        draft.controllerDeadzoneIndex != saved.controllerDeadzoneIndex ||
                        !BindingsEqual(draft.controllerBindings, saved.controllerBindings);
                case SharedSettingsPage.Accessibility:
                    return draft.textScaleIndex != saved.textScaleIndex ||
                        draft.highContrast != saved.highContrast || draft.reduceMotion != saved.reduceMotion ||
                        draft.subtitles != saved.subtitles ||
                        draft.cameraShakeIndex != saved.cameraShakeIndex ||
                        draft.reduceFlashes != saved.reduceFlashes ||
                        draft.subtitleSizeIndex != saved.subtitleSizeIndex ||
                        draft.subtitleBackgroundIndex !=
                            saved.subtitleBackgroundIndex;
                default:
                    return false;
            }
        }

        private static void CopyPage(GameSettingsData source, GameSettingsData target, SharedSettingsPage page)
        {
            switch (page)
            {
                case SharedSettingsPage.Audio:
                    target.masterVolume = source.masterVolume;
                    target.musicVolume = source.musicVolume;
                    target.sfxVolume = source.sfxVolume;
                    target.uiVolume = source.uiVolume;
                    target.audioOutputIndex = source.audioOutputIndex;
                    target.audioOutputDeviceId = source.audioOutputDeviceId;
                    target.dynamicRangeIndex = source.dynamicRangeIndex;
                    target.muteAudioWhenUnfocused =
                        source.muteAudioWhenUnfocused;
                    break;
                case SharedSettingsPage.Gameplay:
                    target.autoAdvanceDialogues = source.autoAdvanceDialogues;
                    target.autoAdvanceNarrativeSequences = source.autoAdvanceNarrativeSequences;
                    target.dialogueTextSpeedIndex = source.dialogueTextSpeedIndex;
                    target.autoAdvanceDelayIndex = source.autoAdvanceDelayIndex;
                    target.fastForwardModeIndex = source.fastForwardModeIndex;
                    target.rememberPreviousCombatCommands =
                        source.rememberPreviousCombatCommands;
                    target.rememberLastCombatTarget =
                        source.rememberLastCombatTarget;
                    target.combatPresentationSpeedIndex =
                        source.combatPresentationSpeedIndex;
                    target.combatHints = source.combatHints;
                    target.autoOpenCombatLog = source.autoOpenCombatLog;
                    target.minimapOrientationIndex = source.minimapOrientationIndex;
                    target.showQuestIndicators = source.showQuestIndicators;
                    target.showInteractionPrompts = source.showInteractionPrompts;
                    target.rememberTrackedQuest = source.rememberTrackedQuest;
                    target.sprintModeIndex = source.sprintModeIndex;
                    break;
                case SharedSettingsPage.Graphics:
                    target.qualityIndex = source.qualityIndex;
                    target.renderScale = source.renderScale;
                    target.shadowQualityIndex = source.shadowQualityIndex;
                    target.shadowsEnabled = source.shadowsEnabled;
                    target.anisotropicFiltering = source.anisotropicFiltering;
                    target.antiAliasing = source.antiAliasing;
                    break;
                case SharedSettingsPage.Display:
                    target.resolutionIndex = source.resolutionIndex;
                    target.displayIndex = source.displayIndex;
                    target.screenModeIndex = source.screenModeIndex;
                    target.vsync = source.vsync;
                    target.fpsCapIndex = source.fpsCapIndex;
                    target.brightnessIndex = source.brightnessIndex;
                    break;
                case SharedSettingsPage.Keyboard:
                    target.keyboardBindings = (string[])source.keyboardBindings.Clone();
                    break;
                case SharedSettingsPage.Controller:
                    target.controllerMoveIndex = source.controllerMoveIndex;
                    target.controllerVibrationIndex = source.controllerVibrationIndex;
                    target.controllerDeadzoneIndex = source.controllerDeadzoneIndex;
                    target.controllerBindings = (string[])source.controllerBindings.Clone();
                    break;
                case SharedSettingsPage.Accessibility:
                    target.textScaleIndex = source.textScaleIndex;
                    target.highContrast = source.highContrast;
                    target.reduceMotion = source.reduceMotion;
                    target.subtitles = source.subtitles;
                    target.cameraShakeIndex = source.cameraShakeIndex;
                    target.reduceFlashes = source.reduceFlashes;
                    target.subtitleSizeIndex = source.subtitleSizeIndex;
                    target.subtitleBackgroundIndex =
                        source.subtitleBackgroundIndex;
                    break;
            }
        }

        private void ApplyAll(GameSettingsData settings)
        {
            ApplyPageSettings(settings, SharedSettingsPage.Audio);
            ApplyPageSettings(settings, SharedSettingsPage.Graphics);
            ApplyPageSettings(settings, SharedSettingsPage.Display);
            ApplyPageSettings(settings, SharedSettingsPage.Keyboard);
            ApplyPageSettings(settings, SharedSettingsPage.Controller);
            ApplyPageSettings(settings, SharedSettingsPage.Accessibility);
        }

        private void ApplyPageSettings(GameSettingsData settings, SharedSettingsPage page)
        {
            switch (page)
            {
                case SharedSettingsPage.Audio:
                    AudioListener.volume = host.audioMixer == null ? settings.masterVolume : 1f;
                    SetMixerVolume(host.masterVolumeParameter, settings.masterVolume);
                    SetMixerVolume(host.musicVolumeParameter, settings.musicVolume);
                    SetMixerVolume(host.sfxVolumeParameter, settings.sfxVolume);
                    SetMixerVolume(host.uiVolumeParameter, settings.uiVolume);
                    SetMixerParameter(
                        DynamicRangeThresholdParameter,
                        GameSettingsStore.GetDynamicRangeThreshold(
                            settings.dynamicRangeIndex));
                    SetMixerParameter(
                        DynamicRangeMakeupGainParameter,
                        GameSettingsStore.GetDynamicRangeMakeupGain(
                            settings.dynamicRangeIndex));
                    ApplyAudioOutput(settings);
                    break;
                case SharedSettingsPage.Graphics:
                    ApplyGraphics(settings);
                    break;
                case SharedSettingsPage.Display:
                    ApplyDisplay(settings);
                    break;
                case SharedSettingsPage.Keyboard:
                    ApplyBindingOverrides(settings, BindingDevice.Keyboard);
                    break;
                case SharedSettingsPage.Controller:
                    if (InputSystem.settings != null)
                    {
                        InputSystem.settings.defaultDeadzoneMin =
                            GameSettingsStore.GetControllerDeadzone(
                                settings.controllerDeadzoneIndex);
                    }
                    ApplyBindingOverrides(settings, BindingDevice.Controller);
                    break;
                case SharedSettingsPage.Accessibility:
                    host.applyAccessibility?.Invoke(TextScaleValues[Mathf.Clamp(settings.textScaleIndex, 0, TextScaleValues.Length - 1)], settings.highContrast);
                    break;
            }

            AccessibilityRuntimeController.Apply(settings);
        }

        private void SetMixerVolume(string parameterName, float volume)
        {
            if (host.audioMixer != null && !string.IsNullOrEmpty(parameterName))
            {
                host.audioMixer.SetFloat(parameterName, volume <= 0.001f ? -80f : Mathf.Log10(Mathf.Clamp01(volume)) * 20f);
            }
        }

        private void SetMixerParameter(string parameterName, float value)
        {
            if (host.audioMixer != null &&
                !string.IsNullOrEmpty(parameterName))
            {
                host.audioMixer.SetFloat(parameterName, value);
            }
        }

        private void ApplyAudioOutput(GameSettingsData settings)
        {
            RefreshAudioDevices();
            ResolveAudioSelection(settings);
            AudioOutputDeviceInfo device = GetAudioDevice(settings.audioOutputIndex);
            if (audioOutputProvider != null && device != null && !audioOutputProvider.ApplyOutputDevice(device, out string error) && !string.IsNullOrEmpty(error))
            {
                Debug.LogWarning("Could not apply audio output device '" + device.displayName + "': " + error);
            }
        }

        private static void ApplyGraphics(GameSettingsData settings)
        {
            string[] qualityNames = QualitySettings.names;
            if (qualityNames != null && qualityNames.Length > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(settings.qualityIndex, 0, qualityNames.Length - 1), true);
            }

            QualitySettings.shadowResolution = ToShadowResolution(settings.shadowQualityIndex);
            QualitySettings.shadows = settings.shadowsEnabled
                ? (settings.shadowQualityIndex <= 0 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All)
                : UnityEngine.ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = settings.anisotropicFiltering ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.antiAliasing = settings.antiAliasing ? 4 : 0;

            UniversalRenderPipelineAsset asset = GetWritableUrpAsset();
            if (asset != null)
            {
                ApplyUrpShadowVisibility(asset, settings.shadowsEnabled);
                asset.renderScale = Mathf.Clamp(settings.renderScale, 0.5f, 1.5f);
                asset.msaaSampleCount = settings.antiAliasing ? 4 : 1;
                int shadowMapSize = ShadowMapSizes[Mathf.Clamp(settings.shadowQualityIndex, 0, ShadowMapSizes.Length - 1)];
                asset.mainLightShadowmapResolution = shadowMapSize;
                asset.additionalLightsShadowmapResolution = shadowMapSize;
            }
        }

        private static void ApplyUrpShadowVisibility(UniversalRenderPipelineAsset asset, bool enabled)
        {
            if (!RuntimeShadowDistances.TryGetValue(asset, out float distance))
            {
                distance = asset.shadowDistance;
                RuntimeShadowDistances[asset] = distance;
            }
            // URP does not consume QualitySettings.shadows; a zero distance disables its shadow passes.
            asset.shadowDistance = enabled ? distance : 0f;
        }

        private void ApplyDisplay(GameSettingsData settings)
        {
            RefreshDisplayOptions();
            ClampSettings(settings);
            if (displays.Count > 0)
            {
                Screen.MoveMainWindowTo(displays[settings.displayIndex], Vector2Int.zero);
            }

            if (resolutions.Count > 0)
            {
                Resolution resolution = resolutions[settings.resolutionIndex];
                Screen.SetResolution(resolution.width, resolution.height, ScreenModeValues[settings.screenModeIndex]);
            }

            QualitySettings.vSyncCount = settings.vsync ? 1 : 0;
            Application.targetFrameRate = settings.vsync ? -1 : FpsValues[settings.fpsCapIndex];
        }

        private static void ApplyBindingOverrides(GameSettingsData settings, BindingDevice device)
        {
            if (InputSystem.actions == null)
            {
                return;
            }

            if (device == BindingDevice.Keyboard)
            {
                for (int i = 0; i < KeyboardBindings.Length; i++)
                {
                    ApplyBindingOverride(KeyboardBindings[i].actionName, KeyboardBindings[i].partName, "Keyboard&Mouse", settings.keyboardBindings[i]);
                }
                return;
            }

            ApplyBindingOverride("Move", null, "Gamepad", ControllerMoveOptions[Mathf.Clamp(settings.controllerMoveIndex, 0, ControllerMoveOptions.Length - 1)]);
            for (int i = 0; i < ControllerBindings.Length; i++)
            {
                ApplyBindingOverride(ControllerBindings[i].actionName, ControllerBindings[i].partName, "Gamepad", settings.controllerBindings[i]);
            }
        }

        private static void ApplyBindingOverride(string actionName, string partName, string group, string path)
        {
            InputAction action = InputSystem.actions.FindAction(actionName, false);
            if (action == null)
            {
                return;
            }

            int index = FindBindingIndex(action, group, partName);
            if (index >= 0)
            {
                action.ApplyBindingOverride(index, path);
            }
        }

        private static int FindBindingIndex(InputAction action, string group, string partName)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                if (binding.isComposite || (!string.IsNullOrEmpty(group) && (string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(group))))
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

        private void BeginRebind(BindingDevice device, int index)
        {
            CancelRebind();
            pendingRebindDevice = device;
            pendingRebindIndex = index;
            host.setStatus?.Invoke("Press an input...", "Premi un input...");
            RefreshKeyboardControls();
            RefreshControllerControls();
            rebindSubscription = InputSystem.onAnyButtonPress.Where(IsValidRebindControl).CallOnce(CompleteRebind);
        }

        private bool IsValidRebindControl(InputControl control)
        {
            return control != null && (pendingRebindDevice == BindingDevice.Keyboard
                ? control.device is Keyboard || control.device is Mouse
                : control.device is Gamepad || control.device is Joystick);
        }

        private void CompleteRebind(InputControl control)
        {
            string[] bindings = pendingRebindDevice == BindingDevice.Keyboard ? draft.keyboardBindings : draft.controllerBindings;
            SharedSettingsPage page = pendingRebindDevice == BindingDevice.Keyboard ? SharedSettingsPage.Keyboard : SharedSettingsPage.Controller;
            if (pendingRebindIndex < 0 || pendingRebindIndex >= bindings.Length)
            {
                FinishRebind();
                return;
            }

            if (HasBindingConflict(bindings, pendingRebindIndex, control.path))
            {
                host.setStatus?.Invoke("Binding conflict.", "Conflitto binding.");
                host.playError?.Invoke();
                FinishRebind();
                return;
            }

            bindings[pendingRebindIndex] = control.path;
            FinishRebind();
            RefreshPage(page);
        }

        private void FinishRebind()
        {
            pendingRebindIndex = -1;
            rebindSubscription?.Dispose();
            rebindSubscription = null;
            RefreshKeyboardControls();
            RefreshControllerControls();
        }

        private void CancelRebind()
        {
            rebindSubscription?.Dispose();
            rebindSubscription = null;
            pendingRebindIndex = -1;
        }

        private void CancelCurrentRebind()
        {
            CancelRebind();
            RefreshKeyboardControls();
            RefreshControllerControls();
            host.setStatus?.Invoke("Binding canceled.", "Binding annullato.");
        }

        private void ResetKeyboardBindings()
        {
            CancelRebind();
            for (int i = 0; i < KeyboardBindings.Length; i++)
            {
                draft.keyboardBindings[i] = KeyboardBindings[i].defaultPath;
            }
            RefreshPage(SharedSettingsPage.Keyboard);
            host.setStatus?.Invoke("Bindings reset.", "Binding ripristinati.");
        }

        private void ResetControllerBindings()
        {
            CancelRebind();
            draft.controllerMoveIndex = 0;
            for (int i = 0; i < ControllerBindings.Length; i++)
            {
                draft.controllerBindings[i] = ControllerBindings[i].defaultPath;
            }
            RefreshPage(SharedSettingsPage.Controller);
            host.setStatus?.Invoke("Bindings reset.", "Binding ripristinati.");
        }

        private void ShowDisplayConfirmation()
        {
            displayConfirmationActive = true;
            displayConfirmationDeadline = Time.unscaledTime + DisplayConfirmationSeconds;
            displayReturnGroup = view.displayPage?.group;
            SetText(view.displayConfirmBody, BuildDisplayConfirmationBody((int)DisplayConfirmationSeconds));
            Show(view.root, true);
            Show(displayReturnGroup, false);
            Show(view.displayConfirmDialog, true);
            Select(view.displayConfirmKeepButton);
        }

        private void KeepDisplaySettings()
        {
            displayConfirmationActive = false;
            displayRollback = null;
            Show(view.displayConfirmDialog, false);
            RestoreAfterDisplayConfirmation();
        }

        private void RevertDisplaySettings()
        {
            if (displayRollback == null)
            {
                KeepDisplaySettings();
                return;
            }

            CopyPage(displayRollback, saved, SharedSettingsPage.Display);
            CopyPage(displayRollback, draft, SharedSettingsPage.Display);
            SaveSettings(saved);
            ApplyDisplay(saved);
            AccessibilityRuntimeController.Apply(saved);
            displayConfirmationActive = false;
            displayRollback = null;
            Show(view.displayConfirmDialog, false);
            RefreshPage(SharedSettingsPage.Display);
            RestoreAfterDisplayConfirmation();
            SetPageHelp(SharedSettingsPage.Display, new HelpCopy("Display settings reverted.", "Impostazioni display ripristinate."));
        }

        private void RestoreAfterDisplayConfirmation()
        {
            CanvasGroup returnGroup = displayReturnGroup;
            displayReturnGroup = null;
            if (returnToHubAfterDisplayConfirmation)
            {
                returnToHubAfterDisplayConfirmation = false;
                ShowHub();
                return;
            }

            Show(returnGroup, true);
            Select(view.displayPage?.firstSelectable != null ? view.displayPage.firstSelectable : view.displayPage?.applyButton);
        }

        private string BuildDisplayConfirmationBody(int seconds)
        {
            return Localize(
                "Keep these display settings? Reverting in " + seconds + " seconds.",
                "Mantenere queste impostazioni display? Ripristino tra " + seconds + " secondi.");
        }

        private GameSettingsData LoadSettings()
        {
            GameSettingsData defaults = new GameSettingsData
            {
                masterVolume = AudioListener.volume > 0f
                    ? AudioListener.volume
                    : 1f,
                qualityIndex = QualitySettings.GetQualityLevel(),
                renderScale = GetCurrentRenderScale(),
                shadowQualityIndex = FromShadowResolution(
                    QualitySettings.shadowResolution),
                shadowsEnabled = QualitySettings.shadows !=
                    UnityEngine.ShadowQuality.Disable,
                anisotropicFiltering = QualitySettings.anisotropicFiltering !=
                    AnisotropicFiltering.Disable,
                antiAliasing = QualitySettings.antiAliasing > 0,
                resolutionIndex = FindCurrentResolutionIndex(),
                screenModeIndex = FindCurrentScreenModeIndex(),
                vsync = QualitySettings.vSyncCount > 0,
                fpsCapIndex = FindCurrentFpsIndex(),
                keyboardBindings = LoadBindings(
                    KeyboardBindings,
                    BindingDevice.Keyboard),
                controllerBindings = LoadBindings(
                    ControllerBindings,
                    BindingDevice.Controller)
            };
            GameSettingsData settings = GameSettingsStore.Load(defaults);
            ClampSettings(settings);
            return settings;
        }

        private void SaveSettings(GameSettingsData settings)
        {
            ClampSettings(settings);
            SaveBindings(KeyboardBindings, BindingDevice.Keyboard, settings.keyboardBindings);
            SaveBindings(ControllerBindings, BindingDevice.Controller, settings.controllerBindings);
            GameSettingsStore.Save(settings);
        }

        private void ClampSettings(GameSettingsData settings)
        {
            settings.masterVolume = Mathf.Clamp01(settings.masterVolume);
            settings.musicVolume = Mathf.Clamp01(settings.musicVolume);
            settings.sfxVolume = Mathf.Clamp01(settings.sfxVolume);
            settings.uiVolume = Mathf.Clamp01(settings.uiVolume);
            ResolveAudioSelection(settings);
            settings.dynamicRangeIndex = Mathf.Clamp(
                settings.dynamicRangeIndex,
                0,
                DynamicRangeEnglish.Length - 1);
            settings.dialogueTextSpeedIndex = Mathf.Clamp(
                settings.dialogueTextSpeedIndex,
                0,
                DialogueTextSpeedEnglish.Length - 1);
            settings.autoAdvanceDelayIndex = Mathf.Clamp(
                settings.autoAdvanceDelayIndex,
                0,
                AutoAdvanceDelayEnglish.Length - 1);
            settings.fastForwardModeIndex = Mathf.Clamp(
                settings.fastForwardModeIndex,
                0,
                FastForwardModeEnglish.Length - 1);
            settings.combatPresentationSpeedIndex = Mathf.Clamp(
                settings.combatPresentationSpeedIndex,
                0,
                CombatPresentationSpeedEnglish.Length - 1);
            settings.minimapOrientationIndex = Mathf.Clamp(
                settings.minimapOrientationIndex,
                0,
                MinimapOrientationEnglish.Length - 1);
            settings.sprintModeIndex = Mathf.Clamp(
                settings.sprintModeIndex,
                0,
                SprintModeEnglish.Length - 1);
            settings.qualityIndex = Mathf.Clamp(settings.qualityIndex, 0, Mathf.Max(0, GetQualityCount() - 1));
            settings.renderScale = Mathf.Clamp(settings.renderScale, 0.5f, 1.5f);
            settings.shadowQualityIndex = Mathf.Clamp(settings.shadowQualityIndex, 0, ShadowQualityEnglish.Length - 1);
            settings.resolutionIndex = Mathf.Clamp(settings.resolutionIndex, 0, Mathf.Max(0, resolutions.Count - 1));
            settings.displayIndex = Mathf.Clamp(settings.displayIndex, 0, Mathf.Max(0, displays.Count - 1));
            settings.screenModeIndex = Mathf.Clamp(settings.screenModeIndex, 0, ScreenModeValues.Length - 1);
            settings.fpsCapIndex = Mathf.Clamp(settings.fpsCapIndex, 0, FpsValues.Length - 1);
            settings.brightnessIndex = Mathf.Clamp(
                settings.brightnessIndex,
                0,
                BrightnessEnglish.Length - 1);
            settings.controllerMoveIndex = Mathf.Clamp(settings.controllerMoveIndex, 0, ControllerMoveOptions.Length - 1);
            settings.controllerVibrationIndex = Mathf.Clamp(
                settings.controllerVibrationIndex,
                0,
                ControllerVibrationEnglish.Length - 1);
            settings.controllerDeadzoneIndex = Mathf.Clamp(
                settings.controllerDeadzoneIndex,
                0,
                ControllerDeadzoneEnglish.Length - 1);
            settings.textScaleIndex = Mathf.Clamp(settings.textScaleIndex, 0, TextScaleValues.Length - 1);
            settings.cameraShakeIndex = Mathf.Clamp(
                settings.cameraShakeIndex,
                0,
                CameraShakeEnglish.Length - 1);
            settings.subtitleSizeIndex = Mathf.Clamp(
                settings.subtitleSizeIndex,
                0,
                SubtitleSizeEnglish.Length - 1);
            settings.subtitleBackgroundIndex = Mathf.Clamp(
                settings.subtitleBackgroundIndex,
                0,
                SubtitleBackgroundEnglish.Length - 1);
            EnsureBindings(ref settings.keyboardBindings, KeyboardBindings, BindingDevice.Keyboard);
            EnsureBindings(ref settings.controllerBindings, ControllerBindings, BindingDevice.Controller);
        }

        private static string[] LoadBindings(BindingDefinition[] definitions, BindingDevice device)
        {
            string[] result = new string[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                result[i] = GameSettingsStore.LoadBinding(
                    ToSettingsDevice(device),
                    definitions[i].id,
                    definitions[i].defaultPath);
            }
            MigrateLegacyControllerMenuBinding(definitions, device, result);
            return result;
        }

        private static void MigrateLegacyControllerMenuBinding(
            BindingDefinition[] definitions,
            BindingDevice device,
            string[] bindings)
        {
            if (device != BindingDevice.Controller ||
                PlayerPrefs.HasKey(GameSettingsKeys.Binding(
                    GameSettingsInputDevice.Controller,
                    "pause")))
            {
                return;
            }

            string gameMenuKey = GameSettingsKeys.Binding(
                GameSettingsInputDevice.Controller,
                "game_menu");
            if (!PlayerPrefs.HasKey(gameMenuKey))
            {
                return;
            }

            for (int i = 0; i < definitions.Length; i++)
            {
                if (definitions[i].id == "game_menu" &&
                    string.Equals(
                        bindings[i],
                        "<Gamepad>/start",
                        StringComparison.OrdinalIgnoreCase))
                {
                    bindings[i] = "<Gamepad>/select";
                    return;
                }
            }
        }

        private static void SaveBindings(BindingDefinition[] definitions, BindingDevice device, string[] bindings)
        {
            for (int i = 0; i < definitions.Length && i < bindings.Length; i++)
            {
                GameSettingsStore.SaveBinding(
                    ToSettingsDevice(device),
                    definitions[i].id,
                    bindings[i]);
            }
        }

        private static void EnsureBindings(ref string[] bindings, BindingDefinition[] definitions, BindingDevice device)
        {
            if (bindings == null || bindings.Length != definitions.Length)
            {
                bindings = LoadBindings(definitions, device);
                return;
            }

            for (int i = 0; i < bindings.Length; i++)
            {
                if (string.IsNullOrEmpty(bindings[i]))
                {
                    bindings[i] = definitions[i].defaultPath;
                }
            }
        }

        private static GameSettingsInputDevice ToSettingsDevice(BindingDevice device)
        {
            return device == BindingDevice.Keyboard
                ? GameSettingsInputDevice.Keyboard
                : GameSettingsInputDevice.Controller;
        }

        private void RefreshAudioDevices()
        {
            audioDevices.Clear();
            List<AudioOutputDeviceInfo> devices = audioOutputProvider?.GetOutputDevices();
            if (devices != null)
            {
                for (int i = 0; i < devices.Count; i++)
                {
                    if (devices[i] != null)
                    {
                        audioDevices.Add(devices[i]);
                    }
                }
            }

            if (audioDevices.Count == 0)
            {
                audioDevices.Add(new AudioOutputDeviceInfo
                {
                    id = string.Empty,
                    displayName = "System Default",
                    isSystemDefault = true,
                    canApply = true
                });
            }
        }

        private AudioOutputDeviceInfo GetAudioDevice(int index)
        {
            if (audioDevices.Count == 0)
            {
                RefreshAudioDevices();
            }
            return audioDevices[Mathf.Clamp(index, 0, audioDevices.Count - 1)];
        }

        private string GetAudioDeviceId(int index)
        {
            return GetAudioDevice(index)?.id ?? string.Empty;
        }

        private void ResolveAudioSelection(GameSettingsData settings)
        {
            if (audioDevices.Count == 0)
            {
                RefreshAudioDevices();
            }

            int index = -1;
            if (!string.IsNullOrEmpty(settings.audioOutputDeviceId))
            {
                index = audioDevices.FindIndex(device => device != null && device.id == settings.audioOutputDeviceId);
            }

            settings.audioOutputIndex = index >= 0 ? index : Mathf.Clamp(settings.audioOutputIndex, 0, audioDevices.Count - 1);
            settings.audioOutputDeviceId = GetAudioDeviceId(settings.audioOutputIndex);
        }

        private void RefreshDisplayOptions()
        {
            resolutions.Clear();
            Resolution[] available = Screen.resolutions;
            for (int i = 0; i < available.Length; i++)
            {
                bool duplicate = resolutions.Exists(item => item.width == available[i].width && item.height == available[i].height);
                if (!duplicate)
                {
                    resolutions.Add(available[i]);
                }
            }

            if (resolutions.Count == 0)
            {
                resolutions.Add(new Resolution { width = Screen.width, height = Screen.height });
            }

            displays.Clear();
            Screen.GetDisplayLayout(displays);
            if (displays.Count == 0)
            {
                displays.Add(Screen.mainWindowDisplayInfo);
            }
        }

        private int FindCurrentResolutionIndex()
        {
            int index = resolutions.FindIndex(item => item.width == Screen.width && item.height == Screen.height);
            return index >= 0 ? index : 0;
        }

        private static int FindCurrentScreenModeIndex()
        {
            int index = Array.IndexOf(ScreenModeValues, Screen.fullScreenMode);
            return index >= 0 ? index : 1;
        }

        private static int FindCurrentFpsIndex()
        {
            int index = Array.IndexOf(FpsValues, Application.targetFrameRate);
            return index >= 0 ? index : 0;
        }

        private static UniversalRenderPipelineAsset GetCurrentUrpAsset()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset current)
            {
                return current;
            }
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset quality)
            {
                return quality;
            }
            return GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        }

        private static UniversalRenderPipelineAsset GetWritableUrpAsset()
        {
            UniversalRenderPipelineAsset source = GetCurrentUrpAsset();
            if (source == null || !Application.isPlaying)
            {
                return source;
            }

            foreach (UniversalRenderPipelineAsset runtimeAsset in
                     RuntimeUrpAssets.Values)
            {
                if (source == runtimeAsset)
                {
                    return runtimeAsset;
                }
            }

            if (!RuntimeUrpAssets.TryGetValue(source,
                    out UniversalRenderPipelineAsset clone) || clone == null)
            {
                clone = UnityEngine.Object.Instantiate(source);
                clone.name = source.name + " (Runtime)";
                clone.hideFlags = HideFlags.HideAndDontSave;
                RuntimeUrpAssets[source] = clone;
            }

            QualitySettings.renderPipeline = clone;
            return clone;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeUrpAssets()
        {
            RuntimeUrpAssets.Clear();
            RuntimeShadowDistances.Clear();
        }

        private static float GetCurrentRenderScale()
        {
            UniversalRenderPipelineAsset asset = GetCurrentUrpAsset();
            return asset != null ? asset.renderScale : 1f;
        }

        private static UnityEngine.ShadowResolution ToShadowResolution(int index)
        {
            switch (Mathf.Clamp(index, 0, 3))
            {
                case 0: return UnityEngine.ShadowResolution.Low;
                case 1: return UnityEngine.ShadowResolution.Medium;
                case 2: return UnityEngine.ShadowResolution.High;
                default: return UnityEngine.ShadowResolution.VeryHigh;
            }
        }

        private static int FromShadowResolution(UnityEngine.ShadowResolution resolution)
        {
            switch (resolution)
            {
                case UnityEngine.ShadowResolution.Low: return 0;
                case UnityEngine.ShadowResolution.Medium: return 1;
                case UnityEngine.ShadowResolution.High: return 2;
                default: return 3;
            }
        }

        private string GetResolutionLabel(int index)
        {
            Resolution resolution = resolutions[Mathf.Clamp(index, 0, resolutions.Count - 1)];
            return resolution.width + " x " + resolution.height;
        }

        private string GetMonitorLabel(int index)
        {
            int clamped = Mathf.Clamp(index, 0, displays.Count - 1);
            string name = string.IsNullOrEmpty(displays[clamped].name) ? Localize("Display", "Display") : displays[clamped].name;
            return (clamped + 1) + ". " + name;
        }

        private string GetScreenModeLabel(int index)
        {
            switch (ScreenModeValues[Mathf.Clamp(index, 0, ScreenModeValues.Length - 1)])
            {
                case FullScreenMode.ExclusiveFullScreen: return Localize("Exclusive Fullscreen", "Schermo intero esclusivo");
                case FullScreenMode.FullScreenWindow: return Localize("Fullscreen Window", "Schermo intero finestra");
                case FullScreenMode.MaximizedWindow: return Localize("Maximized Window", "Finestra massimizzata");
                default: return Localize("Windowed", "In finestra");
            }
        }

        private string GetFpsLabel(int index)
        {
            int value = FpsValues[Mathf.Clamp(index, 0, FpsValues.Length - 1)];
            return value <= 0 ? Localize("Unlimited", "Illimitati") : value.ToString();
        }

        private int GetQualityCount()
        {
            string[] names = QualitySettings.names;
            return names == null || names.Length == 0 ? 1 : names.Length;
        }

        private string GetQualityLabel(int index)
        {
            string[] names = QualitySettings.names;
            return names != null && names.Length > 0 ? names[Mathf.Clamp(index, 0, names.Length - 1)] : Localize("Default", "Predefinita");
        }

        private string FormatOnOff(bool value)
        {
            return value ? Localize("On", "Attivo") : Localize("Off", "Disattivo");
        }

        private static string FormatPercent(float value)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
        }

        private string LocalizedOption(string[] english, string[] italian, int index)
        {
            int clamped = Mathf.Clamp(index, 0, english.Length - 1);
            return Localize(english[clamped], italian[clamped]);
        }

        private string PathToDisplay(string path)
        {
            return string.IsNullOrEmpty(path)
                ? Localize("Unassigned", "Non assegnato")
                : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        private void SetPageHelp(SharedSettingsPage page, HelpCopy copy)
        {
            SetText(pages[page]?.helpText, Localize(copy.english, copy.italian));
        }

        private void UpdateLanguageButtons()
        {
            bool italian = draftItalian;
            SetLanguageButtonVisual(view.englishButton, !italian);
            SetLanguageButtonVisual(view.italianButton, italian);
        }

        private static void SetLanguageButtonVisual(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }

            Color normal = selected
                ? new Color32(169, 120, 60, 245)
                : new Color32(17, 24, 43, 240);
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = Color.white;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = selected
                ? new Color32(199, 161, 91, 255)
                : new Color32(38, 52, 71, 255);
            colors.pressedColor = new Color32(169, 120, 60, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color32(17, 24, 43, 115);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.18f;
            button.colors = colors;
        }

        private string Localize(string english, string italian)
        {
            return host.localize != null ? host.localize(english, italian) : host.isItalian?.Invoke() == true ? italian : english;
        }

        private void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            host.bindButton?.Invoke(button, action);
        }

        private void BindSlider(Slider slider, UnityEngine.Events.UnityAction<float> action)
        {
            host.bindSlider?.Invoke(slider, action);
        }

        private void Show(CanvasGroup group, bool visible)
        {
            host.showGroup?.Invoke(group, visible);
        }

        private void Select(Selectable selectable)
        {
            host.select?.Invoke(selectable);
        }

        private static void SetText(Text text, string value)
        {
            if (text != null)
            {
                text.text = value ?? string.Empty;
            }
        }

        private static Text GetButtonLabel(Button button)
        {
            return button != null ? button.GetComponentInChildren<Text>(true) : null;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> action)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }

        private static int NextIndex(int current, int count)
        {
            return count <= 0 ? 0 : (current + 1) % count;
        }

        private static bool FloatEqual(float left, float right)
        {
            return Mathf.Abs(left - right) < 0.001f;
        }

        private static bool BindingsEqual(string[] left, string[] right)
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

        private static bool HasBindingConflict(string[] bindings, int currentIndex, string path)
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

        private enum BindingDevice
        {
            Keyboard,
            Controller
        }

        private sealed class BindingDefinition
        {
            public readonly string id;
            public readonly string actionName;
            public readonly string partName;
            public readonly string defaultPath;

            public BindingDefinition(string id, string actionName, string partName, string defaultPath)
            {
                this.id = id;
                this.actionName = actionName;
                this.partName = partName;
                this.defaultPath = defaultPath;
            }
        }

        private readonly struct HelpCopy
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
