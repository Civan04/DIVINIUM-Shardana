using System.Collections.Generic;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class SharedSettingsMenuBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/MainMenuView.prefab";
        private const string PauseMenuPrefabPath = "Assets/Prefabs/UI/PauseMenuView.prefab";
        private const string SharedSettingsPrefabPath = "Assets/Prefabs/UI/SettingsMenuView.prefab";
        private const float SettingsRowHeight = 60f;
        private const float SettingsFrameHeight = 780f;
        private const float SettingsViewportHeight = 430f;
        private const float SettingsRowSpacing = 8f;
        private const float SettingsScrollbarWidth = 18f;
        private const float SettingsScrollbarGap = 10f;

        private static readonly string[] SettingsPageNames =
        {
            "Audio Page",
            "Game Page",
            "Graphics Page",
            "Display Page",
            "Keyboard Bindings Page",
            "Controller Bindings Page",
            "Accessibility Page"
        };

        private static readonly GameplaySettingRow[] GameplaySettingRows =
        {
            new GameplaySettingRow(
                "Narrative Auto Advance Row",
                "Narrative Auto Advance Value Button",
                "narrativeAutoAdvanceButton",
                "narrativeAutoAdvanceValueText",
                "settings.game.narrative_auto_advance.label",
                "settings.game.narrative_auto_advance.help",
                "Auto Advance Narrative Sequences",
                "Avanzamento automatico sequenze narrative",
                "Automatically advances narrative slideshow panels after their reading delay.",
                "Avanza automaticamente le schermate delle sequenze narrative dopo il tempo di lettura."),
            new GameplaySettingRow(
                "Dialogue Text Speed Row",
                "Dialogue Text Speed Value Button",
                "dialogueTextSpeedButton",
                "dialogueTextSpeedValueText",
                "settings.game.dialogue_text_speed.label",
                "settings.game.dialogue_text_speed.help",
                "Dialogue Text Speed",
                "Velocit\u00e0 testo dialoghi",
                "Changes how quickly dialogue text is revealed.",
                "Modifica la velocit\u00e0 con cui viene mostrato il testo dei dialoghi."),
            new GameplaySettingRow(
                "Auto Advance Delay Row",
                "Auto Advance Delay Value Button",
                "autoAdvanceDelayButton",
                "autoAdvanceDelayValueText",
                "settings.game.auto_advance_delay.label",
                "settings.game.auto_advance_delay.help",
                "Auto Advance Delay",
                "Ritardo avanzamento automatico",
                "Changes the wait before automatic dialogue and narrative advancement.",
                "Modifica l'attesa prima dell'avanzamento automatico di dialoghi e sequenze narrative."),
            new GameplaySettingRow(
                "Fast Forward Mode Row",
                "Fast Forward Mode Value Button",
                "fastForwardModeButton",
                "fastForwardModeValueText",
                "settings.game.fast_forward_mode.label",
                "settings.game.fast_forward_mode.help",
                "Fast Forward Mode",
                "Modalit\u00e0 avanzamento rapido",
                "Chooses whether fast forward affects every dialogue line or only lines already read in this save.",
                "Sceglie se l'avanzamento rapido agisce su tutte le battute o solo su quelle gi\u00e0 lette nel salvataggio."),
            new GameplaySettingRow(
                "Remember Combat Commands Row",
                "Remember Combat Commands Value Button",
                "rememberCombatCommandsButton",
                "rememberCombatCommandsValueText",
                "settings.game.remember_combat_commands.label",
                "settings.game.remember_combat_commands.help",
                "Remember Previous Turn Commands",
                "Ricorda comandi del turno precedente",
                "Prefills valid Attack, Technique, Heal, Defend, and Dodge commands from the previous turn. Items and Escape are never repeated.",
                "Precompila i comandi validi Attacco, Tecnica, Cura, Difendi e Schiva del turno precedente. Oggetti e Fuga non vengono mai ripetuti."),
            new GameplaySettingRow(
                "Combat Presentation Speed Row",
                "Combat Presentation Speed Value Button",
                "combatPresentationSpeedButton",
                "combatPresentationSpeedValueText",
                "settings.game.combat_presentation_speed.label",
                "settings.game.combat_presentation_speed.help",
                "Combat Presentation Speed",
                "Velocit\u00e0 presentazione combattimento",
                "Changes the speed of combat transitions, action feedback, and visual pauses without changing battle rules.",
                "Modifica la velocit\u00e0 di transizioni, feedback delle azioni e pause visive senza cambiare le regole della battaglia."),
        };

        [MenuItem("DIVINIUM/Settings/Rebuild Shared Settings Menu")]
        public static void RebuildSharedSettingsMenu()
        {
            Scene mainMenuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuView mainSceneView = Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            if (mainSceneView == null || mainSceneView.settingsGroup == null)
            {
                throw new MissingReferenceException("The MainMenu scene does not contain a source settings panel.");
            }

            GameObject sharedPrefab = CreateSharedPrefab(mainSceneView);
            AddGameplaySettings();
            sharedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                SharedSettingsPrefabPath);
            ReplaceMainSettings(mainSceneView, sharedPrefab);
            EditorSceneManager.MarkSceneDirty(mainMenuScene);
            EditorSceneManager.SaveScene(mainMenuScene);

            Scene gameplayScene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            PauseMenuView pauseSceneView = Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
            if (pauseSceneView == null || pauseSceneView.settingsGroup == null)
            {
                throw new MissingReferenceException("The Gameplay scene does not contain a source pause settings panel.");
            }

            ReplacePauseSettings(pauseSceneView, sharedPrefab);
            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene);

            ReplaceSettingsInMainPrefab(sharedPrefab);
            ReplaceSettingsInPausePrefab(sharedPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Shared settings menu rebuilt and connected to MainMenu and Gameplay.");
        }

        [MenuItem("DIVINIUM/Settings/Validate Shared Settings Menu")]
        public static void ValidateSharedSettingsMenu()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            ValidateSceneView(Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include), "MainMenu");

            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            ValidateSceneView(Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include), "Gameplay");

            ValidatePrefab<MainMenuView>(MainMenuPrefabPath);
            ValidatePrefab<PauseMenuView>(PauseMenuPrefabPath);
            Debug.Log("Shared settings menu validation passed for both scenes and prefabs.");
        }

        [MenuItem("DIVINIUM/Settings/Normalize Shared Settings Layout")]
        public static void NormalizeSharedSettingsLayout()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                SharedSettingsPrefabPath);
            int normalizedRows = 0;
            try
            {
                for (int i = 0; i < SettingsPageNames.Length; i++)
                {
                    Transform page = FindDescendant(
                        root.transform,
                        SettingsPageNames[i]);
                    Transform contentTransform = page != null
                        ? FindDescendant(page, "Content")
                        : null;
                    RectTransform content = contentTransform as RectTransform;
                    if (content == null)
                    {
                        throw new MissingReferenceException(
                            "Could not find Content inside " +
                            SettingsPageNames[i] + ".");
                    }

                    EnsureScrollableContent(content);
                    ConfigurePageFrame(content);
                    normalizedRows += NormalizeRows(content);
                }

                ConfigureFirstSelectables(root);

                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    SharedSettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Shared settings layout normalized across " +
                SettingsPageNames.Length + " pages and " +
                normalizedRows + " rows.");
        }

        [MenuItem("DIVINIUM/Settings/Add Gameplay Settings")]
        public static void AddGameplaySettings()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                SharedSettingsPrefabPath);
            try
            {
                SettingsMenuView settingsView =
                    root.GetComponent<SettingsMenuView>();
                Transform gamePage = FindDescendant(
                    root.transform,
                    "Game Page");
                RectTransform content = gamePage != null
                    ? FindDescendant(gamePage, "Content") as RectTransform
                    : null;
                Transform template = content != null
                    ? FindDescendant(
                        content,
                        "Auto Advance Dialogues Row")
                    : null;
                if (settingsView == null || content == null ||
                    template == null)
                {
                    throw new MissingReferenceException(
                        "The shared Game settings page is incomplete.");
                }

                var serializedView = new SerializedObject(settingsView);
                SerializedProperty references = serializedView
                    .FindProperty("references");
                int firstSibling = template.GetSiblingIndex() + 1;
                for (int i = 0; i < GameplaySettingRows.Length; i++)
                {
                    ConfigureGameplaySettingRow(
                        content,
                        template,
                        firstSibling + i,
                        GameplaySettingRows[i],
                        references);
                }
                serializedView.ApplyModifiedPropertiesWithoutUndo();

                EnsureScrollableContent(content);
                ConfigurePageFrame(content);
                NormalizeRows(content);
                ConfigureFirstSelectables(root);
                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    SharedSettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetGameplayLocalizationEntries();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Gameplay settings added to the shared settings menu.");
        }

        private static void ConfigureGameplaySettingRow(
            RectTransform content,
            Transform template,
            int siblingIndex,
            GameplaySettingRow definition,
            SerializedProperty references)
        {
            Transform row = FindDescendant(content, definition.rowName);
            if (row == null)
            {
                GameObject clone = Object.Instantiate(
                    template.gameObject,
                    content,
                    false);
                clone.name = definition.rowName;
                row = clone.transform;
            }
            row.SetSiblingIndex(siblingIndex);

            Transform labelTransform = row.Find("Label");
            Button button = row.GetComponentInChildren<Button>(true);
            Text label = labelTransform != null
                ? labelTransform.GetComponent<Text>()
                : null;
            Text value = button != null
                ? button.GetComponentInChildren<Text>(true)
                : null;
            if (label == null || button == null || value == null)
            {
                throw new MissingReferenceException(
                    definition.rowName + " is missing its label or value button.");
            }

            button.name = definition.buttonName;
            label.text = definition.englishLabel;
            MainMenuLocalizedText localizedLabel =
                label.GetComponent<MainMenuLocalizedText>();
            if (localizedLabel == null)
            {
                localizedLabel = label.gameObject.AddComponent<
                    MainMenuLocalizedText>();
            }
            localizedLabel.Configure(
                label,
                definition.englishLabel,
                definition.italianLabel,
                "UI_Settings",
                definition.labelKey);

            MainMenuHelpTarget[] helpTargets =
                row.GetComponentsInChildren<MainMenuHelpTarget>(true);
            for (int i = 0; i < helpTargets.Length; i++)
            {
                helpTargets[i].Configure(
                    definition.englishHelp,
                    definition.italianHelp);
            }

            references.FindPropertyRelative(definition.buttonField)
                .objectReferenceValue = button;
            references.FindPropertyRelative(definition.valueField)
                .objectReferenceValue = value;
            EditorUtility.SetDirty(row.gameObject);
        }

        private static void SetGameplayLocalizationEntries()
        {
            StringTableCollection collection = LocalizationEditorSettings
                .GetStringTableCollection("UI_Settings");
            if (collection == null)
            {
                throw new MissingReferenceException(
                    "UI_Settings localization collection is missing.");
            }

            StringTable english = collection.GetTable("en") as StringTable;
            StringTable italian = collection.GetTable("it") as StringTable;
            if (english == null || italian == null)
            {
                throw new MissingReferenceException(
                    "UI_Settings requires both English and Italian tables.");
            }

            for (int i = 0; i < GameplaySettingRows.Length; i++)
            {
                GameplaySettingRow row = GameplaySettingRows[i];
                SetTableEntry(english, row.labelKey, row.englishLabel);
                SetTableEntry(italian, row.labelKey, row.italianLabel);
                SetTableEntry(english, row.helpKey, row.englishHelp);
                SetTableEntry(italian, row.helpKey, row.italianHelp);
            }
            EditorUtility.SetDirty(english);
            EditorUtility.SetDirty(italian);
            EditorUtility.SetDirty(english.SharedData);
        }

        private static void SetTableEntry(
            StringTable table,
            string key,
            string value)
        {
            StringTableEntry entry = table.GetEntry(key);
            if (entry == null)
            {
                table.AddEntry(key, value);
            }
            else
            {
                entry.Value = value;
            }
        }

        private static void EnsureScrollableContent(RectTransform content)
        {
            SettingsScrollView existing =
                content.GetComponentInParent<SettingsScrollView>(true);
            if (existing != null)
            {
                ConfigureScrollView(
                    existing.GetComponent<ScrollRect>(),
                    existing,
                    existing.Viewport,
                    content);
                ConfigureScrollContainer(
                    existing.transform as RectTransform);
                ConfigureContent(content);
                return;
            }

            RectTransform originalParent = content.parent as RectTransform;
            if (originalParent == null)
            {
                throw new MissingReferenceException(
                    content.name + " has no RectTransform parent.");
            }

            int siblingIndex = content.GetSiblingIndex();
            RectState originalState = new RectState(content);
            Vector2 originalSize = content.sizeDelta;

            GameObject scrollObject = new GameObject(
                "Settings Scroll View",
                typeof(RectTransform),
                typeof(ScrollRect),
                typeof(SettingsScrollView));
            RectTransform scrollTransform =
                scrollObject.GetComponent<RectTransform>();
            scrollTransform.SetParent(originalParent, false);
            originalState.Apply(scrollTransform);
            scrollTransform.sizeDelta = new Vector2(
                originalSize.x + SettingsScrollbarWidth +
                SettingsScrollbarGap,
                SettingsViewportHeight);
            scrollTransform.SetSiblingIndex(siblingIndex);

            GameObject viewportObject = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(Image),
                typeof(Mask));
            RectTransform viewport =
                viewportObject.GetComponent<RectTransform>();
            viewport.SetParent(scrollTransform, false);
            Stretch(viewport);
            viewport.offsetMax = new Vector2(
                -(SettingsScrollbarWidth + SettingsScrollbarGap),
                0f);
            Image viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = Color.white;
            viewportImage.raycastTarget = false;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            Scrollbar scrollbar = CreateScrollbar(scrollTransform);
            content.SetParent(viewport, false);
            ConfigureContent(content);

            ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
            SettingsScrollView settingsScrollView =
                scrollObject.GetComponent<SettingsScrollView>();
            ConfigureScrollView(
                scrollRect,
                settingsScrollView,
                viewport,
                content,
                scrollbar);
            ConfigureScrollContainer(scrollTransform);
        }

        private static void ConfigurePageFrame(RectTransform content)
        {
            SettingsScrollView scrollView =
                content.GetComponentInParent<SettingsScrollView>(true);
            RectTransform frame = scrollView != null
                ? scrollView.transform.parent as RectTransform
                : null;
            if (frame == null)
            {
                throw new MissingReferenceException(
                    "Settings page content has no frame.");
            }

            frame.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical,
                SettingsFrameHeight);
            VerticalLayoutGroup layout =
                frame.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = frame.gameObject.AddComponent<VerticalLayoutGroup>();
            }
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = SettingsRowSpacing;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static void ConfigureScrollContainer(RectTransform scrollTransform)
        {
            if (scrollTransform == null)
            {
                throw new MissingReferenceException(
                    "Settings scroll container has no RectTransform.");
            }

            scrollTransform.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical,
                SettingsViewportHeight);
            LayoutElement scrollLayout =
                scrollTransform.GetComponent<LayoutElement>();
            if (scrollLayout == null)
            {
                scrollLayout =
                    scrollTransform.gameObject.AddComponent<LayoutElement>();
            }
            scrollLayout.minWidth = scrollTransform.sizeDelta.x;
            scrollLayout.preferredWidth = scrollTransform.sizeDelta.x;
            scrollLayout.minHeight = SettingsViewportHeight;
            scrollLayout.preferredHeight = SettingsViewportHeight;
            scrollLayout.flexibleWidth = 0f;
            scrollLayout.flexibleHeight = 0f;
        }

        private static void ConfigureScrollView(
            ScrollRect scrollRect,
            SettingsScrollView settingsScrollView,
            RectTransform viewport,
            RectTransform content,
            Scrollbar scrollbar = null)
        {
            if (scrollRect == null || settingsScrollView == null ||
                viewport == null)
            {
                throw new MissingReferenceException(
                    "Settings scroll view is incomplete.");
            }

            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 36f;
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            if (scrollbar != null)
            {
                scrollRect.verticalScrollbar = scrollbar;
            }
            scrollRect.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;
            scrollRect.verticalScrollbarSpacing = SettingsScrollbarGap;
            settingsScrollView.Configure(scrollRect, viewport, content);
        }

        private static void ConfigureContent(RectTransform content)
        {
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, content.sizeDelta.y);

            VerticalLayoutGroup layout =
                content.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            }
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = SettingsRowSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter =
                content.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            }
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static int NormalizeRows(RectTransform content)
        {
            int count = 0;
            for (int i = 0; i < content.childCount; i++)
            {
                Transform child = content.GetChild(i);
                if (!child.name.EndsWith(" Row"))
                {
                    continue;
                }

                SettingsRowLayout row =
                    child.GetComponent<SettingsRowLayout>();
                if (row == null)
                {
                    row = child.gameObject.AddComponent<SettingsRowLayout>();
                }
                row.Configure(SettingsRowHeight);

                RectTransform rect = child as RectTransform;
                if (rect != null)
                {
                    rect.SetSizeWithCurrentAnchors(
                        RectTransform.Axis.Vertical,
                        SettingsRowHeight);
                }
                count++;
            }
            return count;
        }

        private static void ConfigureFirstSelectables(GameObject root)
        {
            SettingsMenuView view = root.GetComponent<SettingsMenuView>();
            if (view == null)
            {
                throw new MissingReferenceException(
                    "Shared settings prefab has no SettingsMenuView.");
            }

            SerializedObject serializedView = new SerializedObject(view);
            SerializedProperty references =
                serializedView.FindProperty("references");
            SetFirstSelectable(
                root.transform,
                references,
                "audioPage",
                "Master Volume Slider");
            SetFirstSelectable(
                root.transform,
                references,
                "gameplayPage",
                "Auto Advance Dialogues Value Button");
            SetFirstSelectable(
                root.transform,
                references,
                "graphicsPage",
                "Graphics Quality Value Button");
            SetFirstSelectable(
                root.transform,
                references,
                "displayPage",
                "Resolution Value Button");
            SetFirstSelectable(
                root.transform,
                references,
                "keyboardPage",
                "Rebind move_up");
            SetFirstSelectable(
                root.transform,
                references,
                "controllerPage",
                "Movement Control Value Button");
            SetFirstSelectable(
                root.transform,
                references,
                "accessibilityPage",
                "Text Size Value Button");
            serializedView.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFirstSelectable(
            Transform root,
            SerializedProperty references,
            string pagePropertyName,
            string controlName)
        {
            Transform control = FindDescendant(root, controlName);
            Selectable selectable = control != null
                ? control.GetComponent<Selectable>()
                : null;
            SerializedProperty page =
                references.FindPropertyRelative(pagePropertyName);
            SerializedProperty firstSelectable = page != null
                ? page.FindPropertyRelative("firstSelectable")
                : null;
            if (selectable == null || firstSelectable == null)
            {
                throw new MissingReferenceException(
                    "Could not configure first selectable '" +
                    controlName + "' for " + pagePropertyName + ".");
            }
            firstSelectable.objectReferenceValue = selectable;
        }

        private static Scrollbar CreateScrollbar(RectTransform parent)
        {
            GameObject scrollbarObject = new GameObject(
                "Scrollbar",
                typeof(RectTransform),
                typeof(Image),
                typeof(Scrollbar));
            RectTransform scrollbarTransform =
                scrollbarObject.GetComponent<RectTransform>();
            scrollbarTransform.SetParent(parent, false);
            scrollbarTransform.anchorMin = new Vector2(1f, 0f);
            scrollbarTransform.anchorMax = new Vector2(1f, 1f);
            scrollbarTransform.pivot = new Vector2(1f, 0.5f);
            scrollbarTransform.anchoredPosition = Vector2.zero;
            scrollbarTransform.sizeDelta = new Vector2(
                SettingsScrollbarWidth,
                0f);

            Image background = scrollbarObject.GetComponent<Image>();
            background.color = new Color(
                0.0667f,
                0.0941f,
                0.1686f,
                0.82f);

            GameObject slidingAreaObject = new GameObject(
                "Sliding Area",
                typeof(RectTransform));
            RectTransform slidingArea =
                slidingAreaObject.GetComponent<RectTransform>();
            slidingArea.SetParent(scrollbarTransform, false);
            Stretch(slidingArea);
            slidingArea.offsetMin = new Vector2(2f, 2f);
            slidingArea.offsetMax = new Vector2(-2f, -2f);

            GameObject handleObject = new GameObject(
                "Handle",
                typeof(RectTransform),
                typeof(Image));
            RectTransform handle = handleObject.GetComponent<RectTransform>();
            handle.SetParent(slidingArea, false);
            Stretch(handle);
            Image handleImage = handleObject.GetComponent<Image>();
            handleImage.color = new Color(
                0.6627f,
                0.4706f,
                0.2353f,
                1f);

            Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static Transform FindDescendant(
            Transform root,
            string objectName)
        {
            if (root.name == objectName)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindDescendant(
                    root.GetChild(i),
                    objectName);
                if (match != null)
                {
                    return match;
                }
            }
            return null;
        }

        private static void ValidateSceneView(MainMenuView view, string sceneName)
        {
            if (view == null || !view.HasCoreReferences() || view.sharedSettingsView == null || !view.sharedSettingsView.HasCoreReferences)
            {
                throw new MissingReferenceException(sceneName + " has an incomplete shared settings view.");
            }
        }

        private static void ValidateSceneView(PauseMenuView view, string sceneName)
        {
            if (view == null || !view.HasCoreReferences() || view.sharedSettingsView == null || !view.sharedSettingsView.HasCoreReferences)
            {
                throw new MissingReferenceException(sceneName + " has an incomplete shared settings view.");
            }
        }

        private static void ValidatePrefab<T>(string path) where T : Component
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                T view = root.GetComponentInChildren<T>(true);
                SettingsMenuView settings = root.GetComponentInChildren<SettingsMenuView>(true);
                if (view == null || settings == null || !settings.HasCoreReferences)
                {
                    throw new MissingReferenceException(path + " has an incomplete shared settings view.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateSharedPrefab(MainMenuView sourceView)
        {
            CanvasGroup settingsRoot = sourceView.settingsGroup;
            MoveDialogInsideSettings(settingsRoot, sourceView.unsavedDialogGroup);
            MoveDialogInsideSettings(settingsRoot, sourceView.displayConfirmDialogGroup);

            SettingsMenuView settingsView = settingsRoot.GetComponent<SettingsMenuView>();
            if (settingsView == null)
            {
                settingsView = settingsRoot.gameObject.AddComponent<SettingsMenuView>();
            }
            settingsView.Capture(sourceView);

            GameObject clone = Object.Instantiate(settingsRoot.gameObject);
            clone.name = "Settings Menu";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(clone, SharedSettingsPrefabPath);
            Object.DestroyImmediate(clone);
            if (prefab == null ||
                prefab.GetComponent<SettingsMenuView>() == null)
            {
                throw new MissingReferenceException(
                    "Could not create the shared SettingsMenuView prefab.");
            }
            return prefab;
        }

        private static void MoveDialogInsideSettings(CanvasGroup settingsRoot, CanvasGroup dialog)
        {
            if (dialog != null && !dialog.transform.IsChildOf(settingsRoot.transform))
            {
                dialog.transform.SetParent(settingsRoot.transform, true);
            }
        }

        private static void ReplaceMainSettings(MainMenuView view, GameObject sharedPrefab)
        {
            GameObject instance = ReplaceSettingsRoots(
                view.settingsGroup,
                view.unsavedDialogGroup,
                view.displayConfirmDialogGroup,
                sharedPrefab);
            view.sharedSettingsView = instance.GetComponent<SettingsMenuView>();
            EditorUtility.SetDirty(view);
        }

        private static void ReplacePauseSettings(PauseMenuView view, GameObject sharedPrefab)
        {
            GameObject instance = ReplaceSettingsRoots(
                view.settingsGroup,
                view.unsavedGroup,
                view.displayConfirmGroup,
                sharedPrefab);
            view.sharedSettingsView = instance.GetComponent<SettingsMenuView>();
            EditorUtility.SetDirty(view);
        }

        private static GameObject ReplaceSettingsRoots(CanvasGroup settings, CanvasGroup unsaved, CanvasGroup displayConfirm, GameObject sharedPrefab)
        {
            if (settings == null)
            {
                throw new MissingReferenceException("Cannot replace a missing settings root.");
            }

            Transform parent = settings.transform.parent;
            int siblingIndex = settings.transform.GetSiblingIndex();
            RectState rectState = new RectState(settings.GetComponent<RectTransform>());
            List<GameObject> roots = GetTopLevelRoots(settings, unsaved, displayConfirm);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sharedPrefab, parent);
            instance.name = settings.gameObject.name;
            rectState.Apply(instance.GetComponent<RectTransform>());
            instance.transform.SetSiblingIndex(siblingIndex);

            for (int i = 0; i < roots.Count; i++)
            {
                Object.DestroyImmediate(roots[i]);
            }
            return instance;
        }

        private static List<GameObject> GetTopLevelRoots(params CanvasGroup[] groups)
        {
            var candidates = new List<GameObject>();
            for (int i = 0; i < groups.Length; i++)
            {
                GameObject candidate = groups[i] != null ? groups[i].gameObject : null;
                if (candidate != null && !candidates.Contains(candidate))
                {
                    candidates.Add(candidate);
                }
            }

            var roots = new List<GameObject>();
            for (int i = 0; i < candidates.Count; i++)
            {
                bool nested = false;
                for (int j = 0; j < candidates.Count; j++)
                {
                    if (i != j && candidates[i].transform.IsChildOf(candidates[j].transform))
                    {
                        nested = true;
                        break;
                    }
                }
                if (!nested)
                {
                    roots.Add(candidates[i]);
                }
            }
            return roots;
        }

        private static void ReplaceSettingsInMainPrefab(GameObject sharedPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabPath);
            try
            {
                MainMenuView view = root.GetComponentInChildren<MainMenuView>(true);
                if (view == null || view.settingsGroup == null)
                {
                    throw new MissingReferenceException("MainMenuView.prefab has no settings source.");
                }
                ReplaceMainSettings(view, sharedPrefab);
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ReplaceSettingsInPausePrefab(GameObject sharedPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PauseMenuPrefabPath);
            try
            {
                PauseMenuView view = root.GetComponentInChildren<PauseMenuView>(true);
                if (view == null || view.settingsGroup == null)
                {
                    throw new MissingReferenceException("PauseMenuView.prefab has no settings source.");
                }
                ReplacePauseSettings(view, sharedPrefab);
                PrefabUtility.SaveAsPrefabAsset(root, PauseMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private readonly struct GameplaySettingRow
        {
            public readonly string rowName;
            public readonly string buttonName;
            public readonly string buttonField;
            public readonly string valueField;
            public readonly string labelKey;
            public readonly string helpKey;
            public readonly string englishLabel;
            public readonly string italianLabel;
            public readonly string englishHelp;
            public readonly string italianHelp;

            public GameplaySettingRow(
                string configuredRowName,
                string configuredButtonName,
                string configuredButtonField,
                string configuredValueField,
                string configuredLabelKey,
                string configuredHelpKey,
                string configuredEnglishLabel,
                string configuredItalianLabel,
                string configuredEnglishHelp,
                string configuredItalianHelp)
            {
                rowName = configuredRowName;
                buttonName = configuredButtonName;
                buttonField = configuredButtonField;
                valueField = configuredValueField;
                labelKey = configuredLabelKey;
                helpKey = configuredHelpKey;
                englishLabel = configuredEnglishLabel;
                italianLabel = configuredItalianLabel;
                englishHelp = configuredEnglishHelp;
                italianHelp = configuredItalianHelp;
            }
        }

        private readonly struct RectState
        {
            private readonly Vector2 anchorMin;
            private readonly Vector2 anchorMax;
            private readonly Vector2 anchoredPosition;
            private readonly Vector2 sizeDelta;
            private readonly Vector2 pivot;
            private readonly Vector3 localScale;
            private readonly Quaternion localRotation;

            public RectState(RectTransform rect)
            {
                anchorMin = rect.anchorMin;
                anchorMax = rect.anchorMax;
                anchoredPosition = rect.anchoredPosition;
                sizeDelta = rect.sizeDelta;
                pivot = rect.pivot;
                localScale = rect.localScale;
                localRotation = rect.localRotation;
            }

            public void Apply(RectTransform rect)
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.anchoredPosition = anchoredPosition;
                rect.sizeDelta = sizeDelta;
                rect.pivot = pivot;
                rect.localScale = localScale;
                rect.localRotation = localRotation;
            }
        }
    }
}
