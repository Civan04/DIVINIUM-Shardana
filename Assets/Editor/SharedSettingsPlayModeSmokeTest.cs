using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using System.IO;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class SharedSettingsPlayModeSmokeTest
    {
        private const string StageKey = "divinium.shared_settings_smoke.stage";
        private const string ErrorKey = "divinium.shared_settings_smoke.error";
        private const string LanguageKey = "divinium.shared_settings_smoke.language";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string AudioMixerPath = "Assets/Audio/MainAudioMixer.mixer";
        private const string UiThemePath = "Assets/Art/UI/DiviniumUiTheme.asset";

        static SharedSettingsPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("DIVINIUM/Settings/Run Shared Settings Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetInt(StageKey, 1);
            SessionState.EraseString(ErrorKey);
            SessionState.SetString(LanguageKey, PlayerPrefs.GetString("divinium.language", "en"));
            EditorSceneManager.OpenScene(MainMenuScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0)
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    if (stage == 1)
                    {
                        TestMainMenu();
                    }
                    else
                    {
                        TestPauseMenu();
                    }
                }
                catch (Exception exception)
                {
                    SessionState.SetString(ErrorKey, exception.ToString());
                }
                EditorApplication.ExitPlaymode();
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            string error = SessionState.GetString(ErrorKey, string.Empty);
            if (!string.IsNullOrEmpty(error))
            {
                Finish(1, "Shared settings Play Mode smoke test failed: " + error);
                return;
            }

            if (stage == 1)
            {
                SessionState.SetInt(StageKey, 2);
                EditorSceneManager.OpenScene(CheatRoomScenePath);
                var saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
                if (saveSession != null)
                {
                    var data = new SerializedObject(saveSession);
                    foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                        data.FindProperty(field).boolValue = false;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorApplication.delayCall += EditorApplication.EnterPlaymode;
                return;
            }

            Finish(0, "Shared settings Play Mode smoke test passed in MainMenu and CheatRoom.");
        }

        private static void TestMainMenu()
        {
            MainMenuController controller = UnityEngine.Object
                .FindFirstObjectByType<MainMenuController>(
                    FindObjectsInactive.Include);
            MainMenuView menu = UnityEngine.Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            Require(controller != null && menu != null &&
                menu.sharedSettingsView != null,
                "MainMenu shared settings view is missing.");
            RequireAndDisablePanelTransitions(controller);
            RequireUiAudioService();
            MethodInfo showMainMenu = typeof(MainMenuController).GetMethod(
                "ShowMainMenu",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(showMainMenu != null,
                "MainMenuController no longer exposes its splash transition.");
            showMainMenu.Invoke(controller, null);
            RequireMenuVisualIdentity(
                "MainMenu",
                menu,
                menu.continueButton,
                menu.newGameButton,
                menu.loadGameButton,
                menu.settingsButton,
                menu.creditsButton,
                menu.exitGameButton);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                CaptureLayout(menu, "MainMenu", 1280, 720);
                CaptureLayout(menu, "MainMenu", 1720, 720);
                CaptureLayout(menu, "MainMenu", 800, 600);
                CaptureMainMenuSecondaryPanels(menu);
            }
            menu.settingsButton.onClick.Invoke();
            TestSettingsFlow(menu.sharedSettingsView);
        }

        private static void TestPauseMenu()
        {
            PauseMenuController controller = UnityEngine.Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            PauseMenuView menu = UnityEngine.Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
            Require(controller != null && menu != null && menu.sharedSettingsView != null, "CheatRoom pause settings view is missing.");
            RequireAndDisablePanelTransitions(controller);
            RequireUiAudioService();
            controller.OpenPauseMenu();
            RequireMenuVisualIdentity(
                "PauseMenu",
                menu,
                menu.resumeButton,
                menu.saveButton,
                menu.loadGameButton,
                menu.settingsButton,
                menu.returnToMainMenuButton,
                menu.exitGameButton);
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                CaptureLayout(menu, "PauseMenu", 1280, 720);
                CaptureLayout(menu, "PauseMenu", 1720, 720);
                CaptureLayout(menu, "PauseMenu", 800, 600);
                CapturePauseMenuSecondaryPanels(menu);
            }
            controller.ShowSettingsMenu();
            TestSettingsFlow(menu.sharedSettingsView);
            controller.ResumeGame();
        }

        private static void CaptureMainMenuSecondaryPanels(
            MainMenuView menu)
        {
            menu.loadGameButton.onClick.Invoke();
            CaptureLayout(menu, "MainMenu_Load", 1280, 720);
            CaptureLayout(menu, "MainMenu_Load", 800, 600);
            menu.loadGameBackButton.onClick.Invoke();

            menu.creditsButton.onClick.Invoke();
            CaptureLayout(menu, "MainMenu_Credits", 1280, 720);
            CaptureLayout(menu, "MainMenu_Credits", 800, 600);
            menu.creditsBackButton.onClick.Invoke();

            menu.exitGameButton.onClick.Invoke();
            Require(IsVisible(menu.confirmationDialogGroup),
                "MainMenu exit confirmation did not open.");
            CaptureLayout(menu, "MainMenu_Confirmation", 1280, 720);
            CaptureLayout(menu, "MainMenu_Confirmation", 800, 600);
            menu.confirmationCancelButton.onClick.Invoke();
        }

        private static void CapturePauseMenuSecondaryPanels(
            PauseMenuView menu)
        {
            menu.loadGameButton.onClick.Invoke();
            CaptureLayout(menu, "PauseMenu_Load", 1280, 720);
            CaptureLayout(menu, "PauseMenu_Load", 800, 600);
            menu.loadGameBackButton.onClick.Invoke();

            menu.returnToMainMenuButton.onClick.Invoke();
            Require(IsVisible(menu.confirmationGroup),
                "PauseMenu return confirmation did not open.");
            CaptureLayout(menu, "PauseMenu_Confirmation", 1280, 720);
            CaptureLayout(menu, "PauseMenu_Confirmation", 800, 600);
            menu.confirmationCancelButton.onClick.Invoke();
        }

        private static void TestSettingsFlow(SettingsMenuView settingsView)
        {
            RequireSettingsVisualIdentity(settingsView);
            RequireInputGlyphDisplays(settingsView);
            RequireAlignedInputRows(settingsView);
            RequireNoLegacyUiVolumeRows(settingsView);
            RequireScrollableLayout(settingsView);
            SerializedProperty references = new SerializedObject(settingsView).FindProperty("references");
            RequireFirstSettingsFocus(references);
            CanvasGroup root = GetObject<CanvasGroup>(references, "root");
            CanvasGroup hub = GetObject<CanvasGroup>(references, "hub");
            Require(IsVisible(root) && IsVisible(hub), "Settings hub did not open.");
            VerifyAllPageRowGeometryAndMouseWheel(references);

            GetObject<Button>(references, "audioCategoryButton").onClick.Invoke();
            Slider master = GetObject<Slider>(references, "masterVolumeSlider");
            Slider uiVolume = GetObject<Slider>(references, "uiVolumeSlider");
            SerializedProperty audioPage = references.FindPropertyRelative("audioPage");
            Button audioApply = GetObject<Button>(audioPage, "applyButton");
            VerifyUiMixerVolume(uiVolume, audioApply);

            VerifyOptionChanges(
                references,
                new[]
                {
                    "dynamicRangeButton",
                    "muteAudioWhenUnfocusedButton"
                },
                new[]
                {
                    "dynamicRangeValueText",
                    "muteAudioWhenUnfocusedValueText"
                });

            master.value = master.value > 0.5f ? 0.35f : 0.8f;
            uiVolume.value = uiVolume.value > 0.5f ? 0.4f : 0.85f;
            GetObject<Button>(audioPage, "backButton").onClick.Invoke();
            Require(IsVisible(GetObject<CanvasGroup>(references, "unsavedDialog")), "Unsaved changes dialog did not open.");
            GetObject<Button>(references, "unsavedDiscardButton").onClick.Invoke();
            Require(IsVisible(hub), "Settings hub was not restored after discard.");

            VerifyGameplaySettings(references);
            VerifyAccessibilityAndDisplaySettings(references);
            VerifyKeyboardScrolling(settingsView, references);
            VerifyControllerGlyphs(settingsView, references);

            VerifyLanguageSettings(references);

            GetObject<Button>(references, "hubBackButton").onClick.Invoke();
            Require(!root.gameObject.activeSelf, "Settings root did not close.");
        }

        private static void VerifyLanguageSettings(SerializedProperty references)
        {
            string original = PlayerPrefs.GetString("divinium.language", "en");
            var page = references.FindPropertyRelative("languagePage");
            var category = GetObject<Button>(references, "languageCategoryButton");
            var next = GetObject<Button>(references, original == "it" ? "englishButton" : "italianButton");
            var previous = GetObject<Button>(references, original == "it" ? "italianButton" : "englishButton");
            category.onClick.Invoke(); next.onClick.Invoke();
            Require(PlayerPrefs.GetString("divinium.language", "en") == original &&
                !string.IsNullOrEmpty(GetObject<Text>(page, "dirtyText").text), "Language changed before Apply or did not become dirty.");
            GetObject<Button>(page, "backButton").onClick.Invoke();
            Require(IsVisible(GetObject<CanvasGroup>(references, "unsavedDialog")) && !GetObject<CanvasGroup>(page, "group").gameObject.activeSelf,
                "Language Back did not replace the page with its unsaved dialog.");
            GetObject<Button>(references, "unsavedCancelButton").onClick.Invoke();
            Require(IsVisible(GetObject<CanvasGroup>(page, "group")) && !string.IsNullOrEmpty(GetObject<Text>(page, "dirtyText").text),
                "Cancel lost the pending language selection.");
            GetObject<Button>(page, "backButton").onClick.Invoke(); GetObject<Button>(references, "unsavedDiscardButton").onClick.Invoke();
            Require(PlayerPrefs.GetString("divinium.language", "en") == original, "Discard saved the pending language.");
            category.onClick.Invoke();
            Require(string.IsNullOrEmpty(GetObject<Text>(page, "dirtyText").text), "Discard did not clear the language draft.");
            next.onClick.Invoke(); GetObject<Button>(page, "applyButton").onClick.Invoke();
            string expected = original == "it" ? "en" : "it";
            Require(PlayerPrefs.GetString("divinium.language", "en") == expected &&
                UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code == expected,
                "Apply did not persist and select the Unity locale.");
            previous.onClick.Invoke(); GetObject<Button>(page, "backButton").onClick.Invoke();
            GetObject<Button>(references, "unsavedApplyButton").onClick.Invoke();
            Require(PlayerPrefs.GetString("divinium.language", "en") == original && IsVisible(GetObject<CanvasGroup>(references, "hub")),
                "Language Apply from the unsaved dialog did not return to the hub.");
        }

        private static void RequireInputGlyphDisplays(
            SettingsMenuView settingsView)
        {
            InputGlyphDisplay[] displays = settingsView
                .GetComponentsInChildren<InputGlyphDisplay>(true)
                .Where(glyph => glyph.GetComponentInParent<UICommandGlyph>(true) == null).ToArray();
            var references = new SerializedObject(settingsView).FindProperty("references");
            int expected = references.FindPropertyRelative("keyboardBindingRows").arraySize +
                references.FindPropertyRelative("controllerBindingRows").arraySize + 1;
            Require(displays.Length == expected,
                "Shared settings must configure glyphs for every binding and controller movement row.");
            for (int i = 0; i < displays.Length; i++)
            {
                Require(displays[i].Catalog != null &&
                    displays[i].IconImage != null &&
                    displays[i].FallbackText != null,
                    "A shared settings input glyph is incomplete.");
                Require(displays[i].IconImage.transform.parent ==
                    displays[i].FallbackText.transform,
                    "An input glyph is not aligned with its binding value.");
            }
        }

        private static void RequireAlignedInputRows(
            SettingsMenuView settingsView)
        {
            SerializedProperty references = new SerializedObject(settingsView)
                .FindProperty("references");
            RequireBindingRowLayout(
                references.FindPropertyRelative("keyboardBindingRows"),
                14,
                4);
            RequireBindingRowLayout(
                references.FindPropertyRelative("controllerBindingRows"),
                10,
                0);
        }

        private static void RequireBindingRowLayout(
            SerializedProperty rows,
            int expectedCount,
            int pauseIndex)
        {
            Require(rows != null && rows.arraySize == expectedCount,
                "Binding settings contain an incomplete row list.");
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                Button button = row.FindPropertyRelative("rebindButton")
                    .objectReferenceValue as Button;
                Require(button != null,
                    "Binding row " + i + " has no rebind button.");
                Transform rowTransform = button.transform.parent;
                HorizontalLayoutGroup layout = rowTransform != null
                    ? rowTransform.GetComponent<HorizontalLayoutGroup>()
                    : null;
                Require(layout != null &&
                    Mathf.Approximately(layout.spacing, 10f) &&
                    layout.childControlWidth &&
                    layout.childControlHeight &&
                    !layout.childForceExpandWidth &&
                    !layout.childForceExpandHeight,
                    "Binding row columns are not normalized: " +
                    (rowTransform != null ? rowTransform.name : i.ToString()));
                Text[] texts = rowTransform.GetComponentsInChildren<Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    Require(texts[textIndex].fontSize == 24,
                        "Binding row text size is inconsistent: " +
                        rowTransform.name);
                }
            }

            Button pauseButton = rows.GetArrayElementAtIndex(pauseIndex)
                .FindPropertyRelative("rebindButton")
                .objectReferenceValue as Button;
            Require(pauseButton != null && pauseButton.name == "Rebind pause",
                "Pause binding is missing or ordered incorrectly.");
        }

        private static void RequireScrollableLayout(SettingsMenuView settingsView)
        {
            SettingsScrollView[] scrollViews =
                settingsView.GetComponentsInChildren<SettingsScrollView>(true);
            Require(scrollViews.Length == 8,
                "Expected one shared scroll view for every settings page.");

            int rowCount = 0;
            for (int i = 0; i < scrollViews.Length; i++)
            {
                SettingsScrollView scrollView = scrollViews[i];
                ScrollRect scrollRect = scrollView.ScrollRect;
                Require(scrollRect != null && scrollView.Viewport != null &&
                    scrollView.Content != null,
                    "A settings scroll view is missing core references.");
                Require(!scrollRect.horizontal && scrollRect.vertical,
                    "Settings pages must scroll vertically only.");
                Require(scrollRect.verticalScrollbar != null &&
                    scrollRect.verticalScrollbarVisibility ==
                    ScrollRect.ScrollbarVisibility.AutoHide,
                    "Settings scrollbar must appear only when content overflows.");
                Require(scrollRect.content == scrollView.Content &&
                    scrollRect.viewport == scrollView.Viewport,
                    "Settings ScrollRect references do not match its view.");
                Graphic viewportGraphic = scrollView.Viewport
                    .GetComponent<Graphic>();
                Require(viewportGraphic != null &&
                    viewportGraphic.raycastTarget,
                    "A settings viewport cannot receive mouse-wheel input: " +
                    scrollView.transform.parent.name);

                SettingsRowLayout[] rows = scrollView.Content
                    .GetComponentsInChildren<SettingsRowLayout>(true);
                rowCount += rows.Length;
                for (int j = 0; j < rows.Length; j++)
                {
                    Require(Mathf.Approximately(
                            rows[j].RowHeight,
                            SettingsRowLayout.DefaultHeight) &&
                        Mathf.Approximately(
                            rows[j].LayoutElement.preferredHeight,
                            SettingsRowLayout.DefaultHeight) &&
                        Mathf.Approximately(
                            rows[j].LayoutElement.minHeight,
                            SettingsRowLayout.DefaultHeight),
                        "Settings row has an inconsistent height: " +
                        rows[j].name);
                    Require(Mathf.Approximately(
                            rows[j].LayoutElement.flexibleWidth,
                            1f),
                        "Settings row does not fill the shared width: " +
                        rows[j].name);
                }
            }

            Require(rowCount == 74,
                "Expected 74 normalized settings rows, found " + rowCount + ".");
        }

        private static void VerifyAllPageRowGeometryAndMouseWheel(
            SerializedProperty references)
        {
            string[] categoryFields =
            {
                "audioCategoryButton",
                "gameplayCategoryButton",
                "graphicsCategoryButton",
                "displayCategoryButton",
                "keyboardCategoryButton",
                "controllerCategoryButton",
                "accessibilityCategoryButton",
                "languageCategoryButton"
            };
            string[] pageFields =
            {
                "audioPage",
                "gameplayPage",
                "graphicsPage",
                "displayPage",
                "keyboardPage",
                "controllerPage",
                "accessibilityPage",
                "languagePage"
            };

            int rowCount = 0;
            int overflowingPages = 0;
            for (int i = 0; i < pageFields.Length; i++)
            {
                GetObject<Button>(references, categoryFields[i])
                    .onClick.Invoke();
                SerializedProperty page = references
                    .FindPropertyRelative(pageFields[i]);
                CanvasGroup group = GetObject<CanvasGroup>(page, "group");
                SettingsScrollView scrollView = group
                    .GetComponentInChildren<SettingsScrollView>(true);
                Require(scrollView != null,
                    pageFields[i] + " has no settings scroll view.");

                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    scrollView.Content);
                Canvas.ForceUpdateCanvases();
                SettingsRowLayout[] allRows = scrollView.Content
                    .GetComponentsInChildren<SettingsRowLayout>(true);
                var rows = new System.Collections.Generic.List<
                    SettingsRowLayout>();
                for (int rowIndex = 0; rowIndex < allRows.Length;
                    rowIndex++)
                {
                    if (allRows[rowIndex].transform.parent ==
                        scrollView.Content)
                    {
                        rows.Add(allRows[rowIndex]);
                    }
                }
                Require(rows.Count > 0,
                    pageFields[i] + " has no direct setting rows.");
                rowCount += rows.Count;

                RectTransform referenceRect =
                    rows[0].transform as RectTransform;
                for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                {
                    SettingsRowLayout row = rows[rowIndex];
                    RectTransform rowRect = row.transform as RectTransform;
                    Require(Mathf.Abs(rowRect.rect.width -
                            referenceRect.rect.width) < 0.5f &&
                        Mathf.Abs(rowRect.anchoredPosition.x -
                            referenceRect.anchoredPosition.x) < 0.5f &&
                        Mathf.Abs(rowRect.rect.height -
                            SettingsRowLayout.DefaultHeight) < 0.5f,
                        "Settings row rectangle is misaligned: " +
                        row.name + " (" + rowRect.rect.width + "x" +
                        rowRect.rect.height + ").");

                    HorizontalLayoutGroup layout = row
                        .GetComponent<HorizontalLayoutGroup>();
                    Require(layout != null &&
                        layout.padding.left == 18 &&
                        layout.padding.right == 18 &&
                        layout.padding.top == 4 &&
                        layout.padding.bottom == 4 &&
                        layout.childAlignment == TextAnchor.MiddleCenter,
                        "Settings row padding is inconsistent: " +
                        row.name);
                }

                scrollView.ResetToTop();
                if (scrollView.Content.rect.height >
                    scrollView.Viewport.rect.height + 0.5f)
                {
                    overflowingPages++;
                    float initialY = scrollView.Content
                        .anchoredPosition.y;
                    var scrollEvent = new PointerEventData(
                        EventSystem.current)
                    {
                        scrollDelta = Vector2.down
                    };
                    GameObject handler = ExecuteEvents.ExecuteHierarchy(
                        scrollView.Viewport.gameObject,
                        scrollEvent,
                        ExecuteEvents.scrollHandler);
                    Canvas.ForceUpdateCanvases();
                    Require(handler == scrollView.ScrollRect.gameObject &&
                        scrollView.Content.anchoredPosition.y >
                        initialY + 0.1f,
                        "Mouse wheel did not scroll overflowing page: " +
                        pageFields[i]);
                }

                GetObject<Button>(page, "backButton").onClick.Invoke();
            }

            Require(rowCount == 74,
                "Expected 74 aligned rows while opening every page, found " +
                rowCount + ".");
            Require(overflowingPages >= 4,
                "Too few settings pages expose their overflowing rows.");
        }

        private static void VerifyAccessibilityAndDisplaySettings(
            SerializedProperty references)
        {
            GetObject<Button>(references, "displayCategoryButton")
                .onClick.Invoke();
            VerifyOptionChanges(
                references,
                new[] { "brightnessButton" },
                new[] { "brightnessValueText" });
            SerializedProperty displayPage = references
                .FindPropertyRelative("displayPage");
            GetObject<Button>(displayPage, "backButton").onClick.Invoke();
            Require(
                IsVisible(GetObject<CanvasGroup>(
                    references,
                    "unsavedDialog")),
                "Brightness did not enter the display unsaved flow.");
            GetObject<Button>(references, "unsavedDiscardButton")
                .onClick.Invoke();

            GetObject<Button>(references, "accessibilityCategoryButton")
                .onClick.Invoke();
            VerifyOptionChanges(
                references,
                new[]
                {
                    "cameraShakeButton",
                    "reduceFlashesButton",
                    "subtitleSizeButton",
                    "subtitleBackgroundButton"
                },
                new[]
                {
                    "cameraShakeValueText",
                    "reduceFlashesValueText",
                    "subtitleSizeValueText",
                    "subtitleBackgroundValueText"
                });
            SerializedProperty accessibilityPage = references
                .FindPropertyRelative("accessibilityPage");
            GetObject<Button>(accessibilityPage, "backButton")
                .onClick.Invoke();
            Require(
                IsVisible(GetObject<CanvasGroup>(
                    references,
                    "unsavedDialog")),
                "Accessibility settings did not enter the unsaved flow.");
            GetObject<Button>(references, "unsavedDiscardButton")
                .onClick.Invoke();
        }

        private static void VerifyOptionChanges(
            SerializedProperty references,
            string[] buttonFields,
            string[] valueFields)
        {
            Require(buttonFields.Length == valueFields.Length,
                "Settings option test arrays do not match.");
            for (int i = 0; i < buttonFields.Length; i++)
            {
                Text value = GetObject<Text>(references, valueFields[i]);
                string previous = value.text;
                GetObject<Button>(references, buttonFields[i])
                    .onClick.Invoke();
                Require(value.text != previous,
                    buttonFields[i] + " did not refresh its value.");
            }
        }

        private static void VerifyGameplaySettings(
            SerializedProperty references)
        {
            GetObject<Button>(references, "gameplayCategoryButton")
                .onClick.Invoke();
            string[] buttonFields =
            {
                "autoAdvanceButton",
                "narrativeAutoAdvanceButton",
                "dialogueTextSpeedButton",
                "autoAdvanceDelayButton",
                "fastForwardModeButton",
                "rememberCombatCommandsButton",
                "combatPresentationSpeedButton",
                "rememberCombatTargetButton",
                "combatHintsButton",
                "minimapOrientationButton",
                "questIndicatorsButton",
                "interactionPromptsButton",
                "rememberTrackedQuestButton",
                "sprintModeButton"
            };
            string[] valueFields =
            {
                "autoAdvanceValueText",
                "narrativeAutoAdvanceValueText",
                "dialogueTextSpeedValueText",
                "autoAdvanceDelayValueText",
                "fastForwardModeValueText",
                "rememberCombatCommandsValueText",
                "combatPresentationSpeedValueText",
                "rememberCombatTargetValueText",
                "combatHintsValueText",
                "minimapOrientationValueText",
                "questIndicatorsValueText",
                "interactionPromptsValueText",
                "rememberTrackedQuestValueText",
                "sprintModeValueText"
            };

            for (int i = 0; i < buttonFields.Length; i++)
            {
                Text value = GetObject<Text>(references, valueFields[i]);
                string previous = value.text;
                GetObject<Button>(references, buttonFields[i])
                    .onClick.Invoke();
                Require(value.text != previous,
                    buttonFields[i] + " did not refresh its value.");
            }

            SerializedProperty gameplayPage = references
                .FindPropertyRelative("gameplayPage");
            RequireGameplayRowsVisible(
                gameplayPage,
                references,
                buttonFields);
            GetObject<Button>(gameplayPage, "backButton")
                .onClick.Invoke();
            Require(
                IsVisible(GetObject<CanvasGroup>(
                    references,
                    "unsavedDialog")),
                "Gameplay settings did not enter the unsaved flow.");
            GetObject<Button>(references, "unsavedDiscardButton")
                .onClick.Invoke();
        }

        private static void RequireFirstSettingsFocus(
            SerializedProperty references)
        {
            string[] pageNames =
            {
                "audioPage",
                "gameplayPage",
                "graphicsPage",
                "displayPage",
                "keyboardPage",
                "controllerPage",
                "accessibilityPage"
            };
            for (int i = 0; i < pageNames.Length; i++)
            {
                SerializedProperty page =
                    references.FindPropertyRelative(pageNames[i]);
                CanvasGroup group = GetObject<CanvasGroup>(page, "group");
                Selectable first = GetObject<Selectable>(
                    page,
                    "firstSelectable");
                SettingsScrollView scrollView = group
                    .GetComponentInChildren<SettingsScrollView>(true);
                Require(scrollView != null &&
                    first.transform.IsChildOf(scrollView.Content),
                    pageNames[i] +
                    " does not focus its first setting when opened.");
            }
        }

        private static void VerifyKeyboardScrolling(
            SettingsMenuView settingsView,
            SerializedProperty references)
        {
            GetObject<Button>(references, "keyboardCategoryButton")
                .onClick.Invoke();
            SerializedProperty keyboardPage =
                references.FindPropertyRelative("keyboardPage");
            CanvasGroup keyboardGroup =
                GetObject<CanvasGroup>(keyboardPage, "group");
            SettingsScrollView scrollView = keyboardGroup
                .GetComponentInChildren<SettingsScrollView>(true);
            Require(scrollView != null,
                "Keyboard settings page has no scroll view.");

            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollView.Content);
            Canvas.ForceUpdateCanvases();
            Require(scrollView.Content.rect.height >
                scrollView.Viewport.rect.height,
                "Keyboard settings content does not overflow its viewport.");

            SettingsRowLayout[] rows = scrollView.Content
                .GetComponentsInChildren<SettingsRowLayout>(true);
            Selectable lastSelectable = rows[rows.Length - 1]
                .GetComponentInChildren<Selectable>(true);
            Require(lastSelectable != null,
                "Last keyboard settings row has no selectable control.");
            scrollView.ScrollRect.verticalNormalizedPosition = 1f;
            scrollView.EnsureVisible(lastSelectable);
            Require(scrollView.Content.anchoredPosition.y > 0.1f,
                "Controller focus did not scroll the last keyboard row into view.");

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                string context = settingsView
                    .GetComponentInParent<PauseMenuView>(true) != null
                    ? "Settings_Pause"
                    : "Settings_Main";
                CaptureLayout(settingsView, context, 1280, 720);
                CaptureLayout(settingsView, context, 1720, 720);
                CaptureLayout(settingsView, context, 800, 600);
            }

            GetObject<Button>(keyboardPage, "backButton").onClick.Invoke();
        }

        private static void VerifyControllerGlyphs(
            SettingsMenuView settingsView,
            SerializedProperty references)
        {
            GetObject<Button>(references, "controllerCategoryButton")
                .onClick.Invoke();
            SerializedProperty controllerPage =
                references.FindPropertyRelative("controllerPage");
            CanvasGroup controllerGroup =
                GetObject<CanvasGroup>(controllerPage, "group");
            InputGlyphDisplay[] displays = controllerGroup
                .GetComponentsInChildren<InputGlyphDisplay>(true)
                .Where(glyph => glyph.GetComponentInParent<UICommandGlyph>(true) == null).ToArray();
            Require(displays.Length == references.FindPropertyRelative("controllerBindingRows").arraySize + 1,
                "Controller settings must show movement and all binding glyphs.");

            string[] preferenceButtons =
            {
                "controllerVibrationButton",
                "controllerDeadzoneButton"
            };
            string[] preferenceValues =
            {
                "controllerVibrationValueText",
                "controllerDeadzoneValueText"
            };
            for (int i = 0; i < preferenceButtons.Length; i++)
            {
                Text value = GetObject<Text>(references, preferenceValues[i]);
                string previous = value.text;
                GetObject<Button>(references, preferenceButtons[i])
                    .onClick.Invoke();
                Require(value.text != previous,
                    preferenceButtons[i] + " did not refresh its value.");
            }

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                string context = settingsView
                    .GetComponentInParent<PauseMenuView>(true) != null
                    ? "Settings_Controller_Pause"
                    : "Settings_Controller_Main";
                CaptureLayout(settingsView, context, 1280, 720);
                CaptureLayout(settingsView, context, 1720, 720);
                CaptureLayout(settingsView, context, 800, 600);
            }

            GetObject<Button>(controllerPage, "backButton").onClick.Invoke();
            Require(
                IsVisible(GetObject<CanvasGroup>(
                    references,
                    "unsavedDialog")),
                "Controller preferences did not enter the unsaved flow.");
            GetObject<Button>(references, "unsavedDiscardButton")
                .onClick.Invoke();
        }

        private static void CaptureLayout(
            Component visualRoot,
            string context,
            int width,
            int height)
        {
            Camera camera = Camera.main != null
                ? Camera.main
                : UnityEngine.Object.FindFirstObjectByType<Camera>();
            Canvas canvas = visualRoot.GetComponentInParent<Canvas>();
            Require(camera != null && canvas != null,
                context + " screenshot has no camera or canvas.");
            string path = Path.Combine(
                Path.GetTempPath(),
                "DiviniumUI_" + context + "_" + width + "x" +
                height + ".png");

            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32);
            var texture = new Texture2D(
                width,
                height,
                TextureFormat.RGB24,
                false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                UiTextReadabilityAssertions.AssertVisibleTextFits(
                    visualRoot,
                    context);
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    visualRoot,
                    context);
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(
                    new Rect(0f, 0f, width, height),
                    0,
                    0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Require(ContainsDiviniumPalette(texture),
                    context + " was blank or visually incomplete at " +
                    width + "x" + height + ".");
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousWorldCamera;
                canvas.planeDistance = previousPlaneDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsDiviniumPalette(Texture2D texture)
        {
            int darkSamples = 0;
            int lightSamples = 0;
            int bronzeSamples = 0;
            for (int y = 0; y < texture.height; y += 6)
            {
                for (int x = 0; x < texture.width; x += 6)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f +
                        pixel.g * 0.7152f + pixel.b * 0.0722f;
                    if (luminance < 0.12f)
                    {
                        darkSamples++;
                    }
                    if (luminance > 0.5f)
                    {
                        lightSamples++;
                    }
                    if (pixel.r > 0.3f && pixel.r > pixel.g * 1.15f &&
                        pixel.g > pixel.b * 1.15f)
                    {
                        bronzeSamples++;
                    }
                }
            }
            return darkSamples > 100 && lightSamples > 20 &&
                bronzeSamples > 10;
        }

        private static void RequireMenuVisualIdentity(
            string context,
            Component menu,
            params Button[] buttons)
        {
            DiviniumUiTheme theme = AssetDatabase.LoadAssetAtPath<
                DiviniumUiTheme>(UiThemePath);
            Require(theme != null && theme.MenuFont != null &&
                theme.BodyFont != null,
                "Shared DIVINIUM UI theme is missing its fonts.");
            RequireThemeContext(context, menu, theme);
            RequireMenuSurfaceTheme(context, menu, theme);
            Require(buttons != null && buttons.Length == 6,
                context + " does not expose its six primary commands.");

            MenuSelectionVisual selectedVisual = null;
            int textScaleIndex = Mathf.Clamp(
                GameSettingsStore.Load().textScaleIndex,
                0,
                2);
            float[] textScales = { 0.9f, 1f, 1.15f };
            int minimumFontSize = Mathf.RoundToInt(
                32f * textScales[textScaleIndex]);
            int maximumFontSize = Mathf.RoundToInt(
                38f * textScales[textScaleIndex]);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                Require(button != null,
                    context + " primary command " + i + " is missing.");
                MenuSelectionVisual visual = button.GetComponent<
                    MenuSelectionVisual>();
                Require(visual != null && visual.HasCoreReferences &&
                    visual.Theme == theme && visual.Selectable == button,
                    context + " command lacks its shared selection visual: " +
                    button.name);
                Require(visual.Label.font == theme.MenuFont &&
                    visual.Label.fontSize >= minimumFontSize &&
                    visual.Label.fontSize <= maximumFontSize,
                    context + " command typography is inconsistent: " +
                    button.name);
                Require(visual.Accent.transform.IsChildOf(button.transform),
                    context + " selection accent is detached: " +
                    button.name);
                if (button.IsInteractable() && selectedVisual == null)
                {
                    selectedVisual = visual;
                }
            }

            Require(selectedVisual != null && EventSystem.current != null,
                context + " has no selectable command or EventSystem.");
            EventSystem.current.SetSelectedGameObject(
                selectedVisual.Selectable.gameObject);
            selectedVisual.RefreshImmediate();
            Require(selectedVisual.HighlightProgress > 0.99f &&
                selectedVisual.Accent.enabled,
                context + " selected command did not reveal its accent.");

            Text[] texts = menu.GetComponentsInChildren<Text>(true);
            bool foundBodyFont = false;
            for (int i = 0; i < texts.Length; i++)
            {
                foundBodyFont |= texts[i].font == theme.BodyFont;
            }
            Require(foundBodyFont,
                context + " does not use the shared body font.");
        }

        private static void RequireSettingsVisualIdentity(
            SettingsMenuView settingsView)
        {
            DiviniumUiTheme theme = AssetDatabase.LoadAssetAtPath<
                DiviniumUiTheme>(UiThemePath);
            Require(theme != null && theme.MenuFont != null &&
                theme.BodyFont != null,
                "Shared settings visual theme is missing.");
            RequireThemeContext("Settings", settingsView, theme);
            RequireSettingsSurfaceTheme(settingsView, theme);

            Text[] texts = settingsView.GetComponentsInChildren<Text>(true);
            int menuTextCount = 0;
            int bodyTextCount = 0;
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                bool inRow = text.GetComponentInParent<
                    SettingsRowLayout>() != null;
                if (text.font == theme.MenuFont)
                {
                    menuTextCount++;
                }
                if (text.font == theme.BodyFont)
                {
                    bodyTextCount++;
                }
                Require(!inRow || text.font == theme.BodyFont,
                    "Settings row does not use the body font: " + text.name);
            }

            Require(menuTextCount > 10 && bodyTextCount > 20,
                "Settings typography does not contain both semantic font roles.");
        }

        private static void RequireThemeContext(
            string context,
            Component root,
            DiviniumUiTheme theme)
        {
            DiviniumUiThemeContext themeContext = root.GetComponent<
                DiviniumUiThemeContext>();
            Require(
                themeContext != null && themeContext.Theme == theme,
                context + " does not use the shared DIVINIUM UI theme context.");
        }

        private static void RequireMenuSurfaceTheme(
            string context,
            Component root,
            DiviniumUiTheme theme)
        {
            Color darkSurface = Color.Lerp(
                theme.Abyss,
                theme.Slate,
                0.25f);
            Color raisedSurface = Color.Lerp(
                theme.Abyss,
                theme.Slate,
                0.62f);
            SettingsMenuView nestedSettings = root.GetComponentInChildren<
                SettingsMenuView>(true);
            Image[] images = root.GetComponentsInChildren<Image>(true);
            int frameCount = 0;
            int dimmerCount = 0;
            int accentCount = 0;
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (nestedSettings != null &&
                    image.transform.IsChildOf(nestedSettings.transform))
                {
                    continue;
                }

                string name = image.name.ToLowerInvariant();
                if (name.Contains("frame"))
                {
                    RequireColor(
                        context,
                        image,
                        image.GetComponentInParent<Selectable>(true) != null ? raisedSurface : theme.Abyss);
                    frameCount++;
                }
                else if (name.Contains("dimmer"))
                {
                    RequireColor(context, image, theme.Abyss);
                    dimmerCount++;
                }
                else if (name == "background" &&
                    image.GetComponentInParent<Slider>() == null &&
                    image.GetComponentInParent<Scrollbar>() == null)
                {
                    RequireColor(context, image, image.GetComponentInParent<Selectable>(true) != null ? darkSurface : theme.Abyss);
                }
                else if (name.Contains("gold"))
                {
                    RequireColor(context, image, theme.MutedGold);
                    accentCount++;
                }
                else if (name.Contains("accent") ||
                    name.Contains("rule") ||
                    name.Contains("divider") ||
                    name.Contains("separator") ||
                    name.Contains("border"))
                {
                    Require(
                        ColorsClose(image.color, theme.Bronze, 0.015f) ||
                        ColorsClose(
                            image.color,
                            theme.NaturalAccent,
                            0.015f),
                        context + " accent " + image.name +
                        " is outside the shared theme: " + image.color + ".");
                    accentCount++;
                }
            }

            Require(frameCount >= 2,
                context + " has too few themed panel frames.");
            Require(dimmerCount >= 1,
                context + " has no themed dialog dimmer.");
            Require(accentCount >= 1,
                context + " has no themed visual accent.");
        }

        private static void RequireSettingsSurfaceTheme(
            SettingsMenuView root,
            DiviniumUiTheme theme)
        {
            Color darkSurface = Color.Lerp(
                theme.Abyss,
                theme.Slate,
                0.25f);
            Color raisedSurface = Color.Lerp(
                theme.Abyss,
                theme.Slate,
                0.62f);
            string[] frames =
            {
                "Settings Hub Frame",
                "Audio Frame",
                "Game Frame",
                "Graphics Frame",
                "Display Frame",
                "Keyboard Bindings Frame",
                "Controller Bindings Frame",
                "Accessibility Frame",
                "Unsaved Dialog Frame",
                "Display Confirmation Frame"
            };
            for (int i = 0; i < frames.Length; i++)
            {
                RequireSurfaceColor(
                    root,
                    frames[i],
                    theme.Abyss,
                    false);
            }

            RequireSurfaceColor(
                root,
                "Background",
                theme.Slate, // Existing toggle chrome, not the enclosing panel surface.
                false);
            RequireSurfaceColor(
                root,
                "Help Panel",
                theme.Abyss,
                false);
            RequireSurfaceColor(
                root,
                "Unsaved Dimmer",
                theme.Abyss,
                false);
            RequireSurfaceColor(
                root,
                "Display Confirmation Dimmer",
                theme.Abyss,
                false);

            SettingsRowLayout[] rows = root.GetComponentsInChildren<
                SettingsRowLayout>(true);
            int themedRows = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                Image rowSurface = rows[i].GetComponent<Image>();
                if (rowSurface == null)
                {
                    continue;
                }
                RequireColor("Settings", rowSurface,
                    rowSurface.GetComponentInParent<Selectable>(true) != null ? raisedSurface : theme.Abyss);
                themedRows++;
            }
            Require(themedRows >= 30,
                "Settings pages do not expose enough themed row surfaces.");
        }

        private static void RequireSurfaceColor(
            Component root,
            string objectName,
            Color expected,
            bool excludeNestedSettings)
        {
            Image image = FindSurfaceImage(
                root,
                objectName,
                excludeNestedSettings);
            Require(image != null,
                root.name + " is missing themed surface " + objectName + ".");
            RequireColor(root.name, image, expected);
        }

        private static void RequireColor(
            string context,
            Image image,
            Color expected)
        {
            Require(
                ColorsClose(image.color, expected, 0.015f),
                context + " surface " + image.name +
                " is outside the shared theme. Expected " + expected +
                ", found " + image.color + ".");
        }

        private static Image FindSurfaceImage(
            Component root,
            string objectName,
            bool excludeNestedSettings)
        {
            SettingsMenuView nestedSettings = excludeNestedSettings
                ? root.GetComponentInChildren<SettingsMenuView>(true)
                : null;
            Transform[] transforms = root.GetComponentsInChildren<Transform>(
                true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform candidate = transforms[i];
                if (candidate.name != objectName ||
                    nestedSettings != null &&
                    candidate.IsChildOf(nestedSettings.transform))
                {
                    continue;
                }

                Image image = candidate.GetComponent<Image>();
                if (image == null ||
                    objectName == "Background" &&
                    (image.GetComponentInParent<Slider>() != null ||
                     image.GetComponentInParent<Scrollbar>() != null))
                {
                    continue;
                }
                return image;
            }
            return null;
        }

        private static bool ColorsClose(
            Color first,
            Color second,
            float tolerance)
        {
            return Mathf.Abs(first.r - second.r) <= tolerance &&
                Mathf.Abs(first.g - second.g) <= tolerance &&
                Mathf.Abs(first.b - second.b) <= tolerance;
        }

        private static void RequireNoLegacyUiVolumeRows(SettingsMenuView settingsView)
        {
            string[] legacyNames =
            {
                "Submit UI Volume Row",
                "Back UI Volume Row",
                "Hover UI Volume Row",
                "Error UI Volume Row"
            };
            Transform[] transforms = settingsView.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                for (int j = 0; j < legacyNames.Length; j++)
                {
                    Require(transforms[i].name != legacyNames[j], "Legacy UI volume row is still present: " + legacyNames[j]);
                }
            }
        }

        private static void RequireUiAudioService()
        {
            Require(UIAudioService.IsConfigured, "UI audio service is not routed to an AudioMixer group.");
            Require(UIAudioService.OutputGroupName == "UI", "UI audio service is not routed to the UI mixer group.");
            UIAudioProfile profile = UIAudioService.ActiveProfile;
            Require(profile != null && profile.HasCoreCues,
                "UI audio service has no complete shared profile.");
            UIAudioCue submit = profile.GetCue(UISound.Submit);
            UIAudioCue back = profile.GetCue(UISound.Back);
            UIAudioCue hover = profile.GetCue(UISound.Hover);
            UIAudioCue error = profile.GetCue(UISound.Error);
            Require(submit.AccentClip != null &&
                submit.AccentClip != submit.PrimaryClip,
                "Submit cue is missing its subtle selection accent.");
            Require(back.PrimaryClip != error.PrimaryClip,
                "Back and error cues must use distinct clips.");
            Require(hover.Volume < back.Volume &&
                back.Volume < submit.Volume,
                "UI cue volumes do not preserve the intended hierarchy.");
            Require(submit.MinimumInterval > 0f &&
                back.MinimumInterval > 0f &&
                hover.MinimumInterval > 0f &&
                error.MinimumInterval > 0f,
                "UI cues do not suppress duplicate triggers.");
            UIAudioService[] services = UnityEngine.Object.FindObjectsByType<UIAudioService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Require(services.Length == 1, "Expected exactly one persistent UI audio service.");
            AudioSource[] sources = services[0].GetComponents<AudioSource>();
            Require(sources.Length == 1,
                "UI audio service must own exactly one AudioSource.");
            Require(sources[0].spatialBlend == 0f &&
                sources[0].ignoreListenerPause &&
                sources[0].bypassReverbZones,
                "UI AudioSource is not configured as an unpaused 2D source.");
        }

        private static void VerifyUiMixerVolume(Slider slider, Button applyButton)
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath);
            Require(mixer != null, "MainAudioMixer asset is missing.");
            float original = slider.value;
            float testValue = original > 0.5f ? 0.4f : 0.85f;
            try
            {
                slider.value = testValue;
                applyButton.onClick.Invoke();
                Require(mixer.GetFloat("UIVolume", out float decibels), "UIVolume is not exposed on MainAudioMixer.");
                Require(
                    mixer.GetFloat(
                        "DynamicRangeThreshold",
                        out _) &&
                    mixer.GetFloat(
                        "DynamicRangeMakeupGain",
                        out _),
                    "Dynamic range compressor parameters are not exposed " +
                    "on MainAudioMixer.");
                float expected = Mathf.Log10(testValue) * 20f;
                Require(Mathf.Abs(decibels - expected) < 0.05f, "UI Volume was not applied to MainAudioMixer.");
            }
            finally
            {
                slider.value = original;
                applyButton.onClick.Invoke();
            }
        }

        private static T GetObject<T>(SerializedProperty parent, string name) where T : UnityEngine.Object
        {
            T value = parent.FindPropertyRelative(name)?.objectReferenceValue as T;
            Require(value != null, "Missing settings reference: " + name);
            return value;
        }

        private static void RequireGameplayRowsVisible(
            SerializedProperty page,
            SerializedProperty references,
            string[] buttonFields)
        {
            CanvasGroup group = GetObject<CanvasGroup>(page, "group");
            SettingsScrollView scroll = group.GetComponentInChildren<
                SettingsScrollView>(true);
            Require(scroll != null,
                "Gameplay settings page has no scroll view.");
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.Content);
            Canvas.ForceUpdateCanvases();
            Require(
                scroll.Content.rect.height > scroll.Viewport.rect.height,
                "Gameplay settings should overflow and use its scrollbar.");
            Rect viewportRect = scroll.Viewport.rect;
            for (int i = 0; i < buttonFields.Length; i++)
            {
                Button button = GetObject<Button>(
                    references,
                    buttonFields[i]);
                scroll.EnsureVisible(button);
                Canvas.ForceUpdateCanvases();
                SettingsRowLayout row = button.GetComponentInParent<
                    SettingsRowLayout>();
                Require(row != null,
                    buttonFields[i] + " has no settings row.");
                Bounds bounds = RectTransformUtility
                    .CalculateRelativeRectTransformBounds(
                        scroll.Viewport,
                        row.transform);
                Require(
                    bounds.max.y > viewportRect.yMin &&
                    bounds.min.y < viewportRect.yMax,
                    row.name + " is outside the gameplay settings viewport.");
            }
        }

        private static bool IsVisible(CanvasGroup group)
        {
            return group != null && group.gameObject.activeInHierarchy && group.blocksRaycasts && group.alpha > 0.5f;
        }

        private static void RequireAndDisablePanelTransitions(
            MonoBehaviour controller)
        {
            const BindingFlags flags = BindingFlags.Instance |
                BindingFlags.NonPublic;
            FieldInfo enabledField = controller.GetType().GetField(
                "usePanelTransitions",
                flags);
            FieldInfo durationField = controller.GetType().GetField(
                "panelTransitionDuration",
                flags);
            Require(enabledField != null && durationField != null,
                controller.GetType().Name +
                " is missing shared panel transition settings.");
            Require((bool)enabledField.GetValue(controller),
                controller.GetType().Name +
                " does not have panel transitions enabled.");
            Require((float)durationField.GetValue(controller) > 0f,
                controller.GetType().Name +
                " has an invalid panel transition duration.");

            // The rest of this smoke test intentionally exercises many menu
            // states synchronously. Runtime fading has its own timed test.
            enabledField.SetValue(controller, false);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            string originalLanguage = SessionState.GetString(LanguageKey, "en");
            PlayerPrefs.SetString("divinium.language", originalLanguage);
            PlayerPrefs.Save();
            SessionState.EraseInt(StageKey);
            SessionState.EraseString(ErrorKey);
            SessionState.EraseString(LanguageKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
