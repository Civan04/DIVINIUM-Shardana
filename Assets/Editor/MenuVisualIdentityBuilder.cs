using System;
using System.Collections.Generic;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class MenuVisualIdentityBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/MainMenuView.prefab";
        private const string PauseMenuPrefabPath = "Assets/Prefabs/UI/PauseMenuView.prefab";
        private const string SettingsPrefabPath = "Assets/Prefabs/UI/SettingsMenuView.prefab";
        private const string ThemePath = "Assets/Art/UI/DiviniumUiTheme.asset";
        private const string MenuFontPath = "Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf";
        private const string BodyFontPath = "Assets/Fonts/Alegreya/static/Alegreya-Regular.ttf";

        [MenuItem("DIVINIUM/UI/Apply Shared Visual Identity")]
        public static void ApplySharedVisualIdentity()
        {
            DiviniumUiTheme theme = EnsureTheme();

            ApplyPrefab<MainMenuView>(
                MainMenuPrefabPath,
                view => StyleMainMenu(view, theme));
            ApplyPrefab<PauseMenuView>(
                PauseMenuPrefabPath,
                view => StylePauseMenu(view, theme));
            StyleSettingsPrefab(theme);

            ApplyScene<MainMenuView>(
                MainMenuScenePath,
                view => StyleMainMenu(view, theme));
            ApplyScene<PauseMenuView>(
                CheatRoomScenePath,
                view => StylePauseMenu(view, theme));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Shared menu visual identity applied without changing layout geometry.");
        }

        public static void ApplyFromCommandLine()
        {
            ApplySharedVisualIdentity();
        }

        private static DiviniumUiTheme EnsureTheme()
        {
            DiviniumUiTheme theme = AssetDatabase.LoadAssetAtPath<
                DiviniumUiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<DiviniumUiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            Font menuFont = AssetDatabase.LoadAssetAtPath<Font>(MenuFontPath);
            Font bodyFont = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
            if (menuFont == null || bodyFont == null)
            {
                throw new MissingReferenceException(
                    "Alegreya menu or body font could not be loaded.");
            }

            var serializedTheme = new SerializedObject(theme);
            SerializedProperty menuFontProperty = serializedTheme.FindProperty(
                "menuFont");
            SerializedProperty bodyFontProperty = serializedTheme.FindProperty(
                "bodyFont");
            if (menuFontProperty.objectReferenceValue == null)
            {
                menuFontProperty.objectReferenceValue = menuFont;
            }
            if (bodyFontProperty.objectReferenceValue == null)
            {
                bodyFontProperty.objectReferenceValue = bodyFont;
            }
            serializedTheme.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static void StyleMainMenu(
            MainMenuView view,
            DiviniumUiTheme theme)
        {
            SettingsMenuView sharedSettings = view.sharedSettingsView;
            var primaryButtons = new HashSet<Button>
            {
                view.continueButton,
                view.newGameButton,
                view.loadGameButton,
                view.settingsButton,
                view.creditsButton,
                view.exitGameButton
            };

            ApplySharedTheme(view, sharedSettings, theme);
            StyleAllButtons(view, sharedSettings, primaryButtons, theme);
            StyleMenuText(view.splashPromptText, theme, 20, 24);
            StyleSecondaryText(view.statusText, theme, 20, 24);
            StyleBodyText(view.versionLabel, theme, 15, 18);
            StyleTitle(view.settingsTitleText, theme);
            StyleTitle(view.loadGameTitleText, theme);
            StyleTitle(view.creditsTitleText, theme);
            StyleTitle(view.confirmationTitleText, theme);
            StyleTitle(view.unsavedTitleText, theme);
            StyleTitle(view.displayConfirmTitleText, theme);
            StyleBodyText(view.creditsBodyText, theme, 15, 24);
            StyleSecondaryText(view.confirmationBodyText, theme, 20, 24);
            StyleSecondaryText(view.unsavedBodyText, theme, 20, 24);
            StyleSecondaryText(view.displayConfirmBodyText, theme, 20, 24);

            StyleSaveSlots(view.saveSlots, theme);
            StyleRemainingTexts(view, sharedSettings, theme);
            foreach (Button button in primaryButtons)
            {
                StylePrimaryCommand(button, theme);
            }
        }

        private static void StylePauseMenu(
            PauseMenuView view,
            DiviniumUiTheme theme)
        {
            SettingsMenuView sharedSettings = view.sharedSettingsView;
            var primaryButtons = new HashSet<Button>
            {
                view.resumeButton,
                view.saveButton,
                view.loadGameButton,
                view.settingsButton,
                view.returnToMainMenuButton,
                view.exitGameButton
            };

            ApplySharedTheme(view, sharedSettings, theme);
            StyleAllButtons(view, sharedSettings, primaryButtons, theme);
            StyleTitle(view.titleText, theme);
            StyleSecondaryText(view.statusText, theme, 20, 24);
            StyleTitle(view.loadGameTitleText, theme);
            StyleTitle(view.settingsTitleText, theme);
            StyleTitle(view.languageTitleText, theme);
            StyleTitle(view.confirmationTitleText, theme);
            StyleTitle(view.unsavedTitleText, theme);
            StyleTitle(view.displayConfirmTitleText, theme);
            StyleSecondaryText(view.confirmationBodyText, theme, 20, 24);
            StyleSecondaryText(view.unsavedBodyText, theme, 20, 24);
            StyleSecondaryText(view.displayConfirmBodyText, theme, 20, 24);

            StyleSaveSlots(view.saveSlots, theme);
            StyleRemainingTexts(view, sharedSettings, theme);
            foreach (Button button in primaryButtons)
            {
                StylePrimaryCommand(button, theme);
            }
        }

        private static void StyleAllButtons(
            Component root,
            SettingsMenuView sharedSettings,
            HashSet<Button> primaryButtons,
            DiviniumUiTheme theme)
        {
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null || primaryButtons.Contains(button) ||
                    IsInsideSharedSettings(button, sharedSettings))
                {
                    continue;
                }

                StyleUtilityButton(button, theme);
            }
        }

        private static void StylePrimaryCommand(
            Button button,
            DiviniumUiTheme theme)
        {
            if (button == null)
            {
                return;
            }

            ConfigureButtonColors(
                button,
                new Color(theme.Abyss.r, theme.Abyss.g, theme.Abyss.b, 0f),
                WithAlpha(theme.Slate, 0.28f),
                WithAlpha(theme.Bronze, 0.32f),
                WithAlpha(theme.Slate, 0.34f),
                WithAlpha(theme.Abyss, 0f),
                theme.SelectionDuration);

            Text label = button.GetComponentInChildren<Text>(true);
            StyleMenuText(label, theme, 32, 38);
            if (label == null)
            {
                return;
            }

            Image accent = EnsureSelectionAccent(button, theme);
            Shadow glow = label.GetComponent<Shadow>();
            if (glow == null)
            {
                glow = label.gameObject.AddComponent<Shadow>();
            }
            glow.effectDistance = new Vector2(1f, -1f);
            glow.useGraphicAlpha = true;
            glow.effectColor = WithAlpha(theme.MutedGold, 0f);

            MenuSelectionVisual visual = button.GetComponent<
                MenuSelectionVisual>();
            if (visual == null)
            {
                visual = button.gameObject.AddComponent<
                    MenuSelectionVisual>();
            }
            visual.Configure(theme, button, label, accent, glow);
            EditorUtility.SetDirty(visual);
        }

        private static Image EnsureSelectionAccent(
            Button button,
            DiviniumUiTheme theme)
        {
            Transform existing = button.transform.Find("Selection Accent");
            GameObject accentObject;
            if (existing != null)
            {
                accentObject = existing.gameObject;
            }
            else
            {
                accentObject = new GameObject(
                    "Selection Accent",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                accentObject.transform.SetParent(button.transform, false);
            }

            RectTransform rect = accentObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(10f, 0f);
            rect.sizeDelta = new Vector2(4f, 28f);
            rect.localScale = Vector3.one;

            Image image = accentObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = WithAlpha(theme.Bronze, 0f);
            image.enabled = false;
            return image;
        }

        private static void StyleUtilityButton(
            Button button,
            DiviniumUiTheme theme)
        {
            if (button == null)
            {
                return;
            }

            ConfigureButtonColors(
                button,
                WithAlpha(theme.Abyss, 0.9f),
                WithAlpha(theme.Slate, 1f),
                WithAlpha(theme.Bronze, 0.95f),
                WithAlpha(theme.Slate, 1f),
                WithAlpha(theme.Abyss, 0.45f),
                0.18f);
            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.font = theme.MenuFont;
                label.color = theme.PrimaryText;
            }
        }

        private static void ConfigureButtonColors(
            Button button,
            Color normal,
            Color highlighted,
            Color pressed,
            Color selected,
            Color disabled,
            float fadeDuration)
        {
            Image image = button.targetGraphic as Image;
            if (image == null)
            {
                image = button.GetComponent<Image>();
            }
            if (image == null)
            {
                image = button.gameObject.AddComponent<Image>();
            }

            image.color = Color.white;
            image.raycastTarget = true;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = pressed;
            colors.selectedColor = selected;
            colors.disabledColor = disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = fadeDuration;
            button.colors = colors;
        }

        private static void StyleRemainingTexts(
            Component root,
            SettingsMenuView sharedSettings,
            DiviniumUiTheme theme)
        {
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text == null || IsInsideSharedSettings(text, sharedSettings))
                {
                    continue;
                }

                Button parentButton = text.GetComponentInParent<Button>();
                if (parentButton != null &&
                    parentButton.GetComponent<MenuSelectionVisual>() != null)
                {
                    continue;
                }

                if (text.name.IndexOf("Title", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    StyleTitle(text, theme);
                }
                else if (ContainsAny(
                    text.name,
                    "Logo",
                    "Brand",
                    "Header"))
                {
                    text.font = theme.MenuFont;
                    text.color = theme.PrimaryText;
                }
                else if (parentButton != null)
                {
                    text.font = theme.MenuFont;
                    text.color = theme.PrimaryText;
                }
                else
                {
                    text.font = theme.BodyFont;
                    if (!IsAccent(text.color, theme))
                    {
                        text.color = theme.PrimaryText;
                    }
                }
            }
        }

        private static void StyleSettingsPrefab(DiviniumUiTheme theme)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                SettingsPrefabPath);
            try
            {
                SettingsMenuView view = root.GetComponentInChildren<
                    SettingsMenuView>(true);
                if (view == null)
                {
                    throw new MissingReferenceException(
                        SettingsPrefabPath + " does not contain SettingsMenuView.");
                }

                ApplySharedTheme(view, null, theme);
                Text[] texts = root.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = texts[i];
                    bool isTitle = text.name.IndexOf(
                        "Title",
                        StringComparison.OrdinalIgnoreCase) >= 0;
                    bool inRow = text.GetComponentInParent<
                        SettingsRowLayout>() != null;
                    bool inButton = text.GetComponentInParent<Button>() != null;

                    text.font = isTitle || inButton && !inRow
                        ? theme.MenuFont
                        : theme.BodyFont;
                    if (isTitle)
                    {
                        text.color = theme.MutedGold;
                    }
                    else if (text.name.IndexOf(
                        "Dirty",
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        text.color = theme.Bronze;
                    }
                    else if (ContainsAny(
                        text.name,
                        "Help",
                        "Body",
                        "Description"))
                    {
                        text.color = theme.InactiveText;
                    }
                    else
                    {
                        text.color = theme.PrimaryText;
                    }
                }

                Button[] buttons = root.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    StyleUtilityButton(buttons[i], theme);
                    Text label = buttons[i].GetComponentInChildren<Text>(true);
                    if (label != null && label.GetComponentInParent<
                        SettingsRowLayout>() != null)
                    {
                        label.font = theme.BodyFont;
                    }
                }

                Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
                for (int i = 0; i < sliders.Length; i++)
                {
                    StyleSlider(sliders[i], theme);
                }

                Scrollbar[] scrollbars = root.GetComponentsInChildren<
                    Scrollbar>(true);
                for (int i = 0; i < scrollbars.Length; i++)
                {
                    StyleScrollbar(scrollbars[i], theme);
                }

                PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplySharedTheme(
            Component root,
            SettingsMenuView excludedSettings,
            DiviniumUiTheme theme)
        {
            EnsureThemeContext(root, theme);
            StyleSurfaceImages(root, excludedSettings, theme);
            StyleGraphicEffects(root, excludedSettings, theme);

            Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                if (!IsInsideSharedSettings(sliders[i], excludedSettings))
                {
                    StyleSlider(sliders[i], theme);
                }
            }

            Scrollbar[] scrollbars = root.GetComponentsInChildren<
                Scrollbar>(true);
            for (int i = 0; i < scrollbars.Length; i++)
            {
                if (!IsInsideSharedSettings(scrollbars[i], excludedSettings))
                {
                    StyleScrollbar(scrollbars[i], theme);
                }
            }
        }

        private static void EnsureThemeContext(
            Component root,
            DiviniumUiTheme theme)
        {
            DiviniumUiThemeContext context = root.GetComponent<
                DiviniumUiThemeContext>();
            if (context == null)
            {
                context = root.gameObject.AddComponent<
                    DiviniumUiThemeContext>();
            }
            context.Configure(theme);
            EditorUtility.SetDirty(context);
        }

        private static void StyleSurfaceImages(
            Component root,
            SettingsMenuView excludedSettings,
            DiviniumUiTheme theme)
        {
            Image[] images = root.GetComponentsInChildren<Image>(true);
            bool settingsRoot = root is SettingsMenuView;
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null ||
                    IsInsideSharedSettings(image, excludedSettings) ||
                    IsContentArtwork(image))
                {
                    continue;
                }

                image.color = ResolveSurfaceColor(
                    image,
                    theme,
                    settingsRoot);
                EditorUtility.SetDirty(image);
            }
        }

        private static Color ResolveSurfaceColor(
            Image image,
            DiviniumUiTheme theme,
            bool settingsRoot)
        {
            Color source = image.color;
            float alpha = source.a;
            string name = image.name.ToLowerInvariant();

            if (name.Contains("dimmer"))
            {
                return WithAlpha(theme.Abyss, alpha);
            }
            if (name.Contains("gold"))
            {
                return WithAlpha(theme.MutedGold, alpha);
            }
            if (name.Contains("accent"))
            {
                return WithAlpha(
                    Near(source, theme.NaturalAccent, 0.015f) ||
                    LooksTeal(source)
                        ? theme.NaturalAccent
                        : theme.Bronze,
                    alpha);
            }
            if (ContainsAny(
                name,
                "rule",
                "divider",
                "separator",
                "border"))
            {
                return WithAlpha(theme.Bronze, alpha);
            }
            if (name.Contains("frame"))
            {
                return WithAlpha(
                    Color.Lerp(theme.Abyss, theme.Slate, 0.62f),
                    alpha);
            }
            if (name.Contains("help panel"))
            {
                return WithAlpha(
                    Color.Lerp(theme.Abyss, theme.Slate, 0.25f),
                    alpha);
            }
            if (name == "background" &&
                image.GetComponentInParent<Slider>() == null &&
                image.GetComponentInParent<Scrollbar>() == null)
            {
                return WithAlpha(
                    settingsRoot
                        ? theme.Slate
                        : Color.Lerp(theme.Abyss, theme.Slate, 0.25f),
                    alpha);
            }

            return MapImageColor(source, theme);
        }

        private static Color MapImageColor(
            Color source,
            DiviniumUiTheme theme)
        {
            if (source.a <= 0f || IsThemeColor(source, theme))
            {
                return source;
            }

            float alpha = source.a;
            if (LooksTeal(source))
            {
                return WithAlpha(theme.NaturalAccent, alpha);
            }
            if (LooksBronze(source))
            {
                return WithAlpha(theme.Bronze, alpha);
            }
            if (Near(
                source,
                new Color(0.914f, 0.867f, 0.761f),
                0.08f))
            {
                return WithAlpha(theme.Parchment, alpha);
            }
            if (Near(
                source,
                new Color(0.68f, 0.67f, 0.63f),
                0.12f))
            {
                return WithAlpha(theme.InactiveText, alpha);
            }

            float maximum = Mathf.Max(source.r, source.g, source.b);
            if (maximum < 0.025f)
            {
                return WithAlpha(theme.Abyss, alpha);
            }
            if (maximum < 0.085f)
            {
                return WithAlpha(
                    Color.Lerp(theme.Abyss, theme.Slate, 0.25f),
                    alpha);
            }
            if (maximum < 0.17f && source.b >= source.r * 0.9f)
            {
                return WithAlpha(
                    Color.Lerp(theme.Abyss, theme.Slate, 0.62f),
                    alpha);
            }
            if (maximum < 0.32f && source.b > source.r)
            {
                return WithAlpha(theme.Slate, alpha);
            }
            return source;
        }

        private static void StyleGraphicEffects(
            Component root,
            SettingsMenuView excludedSettings,
            DiviniumUiTheme theme)
        {
            Shadow[] effects = root.GetComponentsInChildren<Shadow>(true);
            for (int i = 0; i < effects.Length; i++)
            {
                Shadow effect = effects[i];
                if (effect == null ||
                    IsInsideSharedSettings(effect, excludedSettings) ||
                    effect.GetComponentInParent<MenuSelectionVisual>() != null)
                {
                    continue;
                }

                effect.effectColor = WithAlpha(
                    effect is Outline ? theme.Bronze : theme.Abyss,
                    effect.effectColor.a);
                EditorUtility.SetDirty(effect);
            }
        }

        private static bool IsContentArtwork(Image image)
        {
            if (image.sprite == null)
            {
                return false;
            }

            string role = BuildRole(image.transform);
            return ContainsAny(
                role,
                "binding icon",
                "glyph",
                "icon",
                "logo",
                "portrait",
                "character art",
                "background",
                "background art",
                "game artwork");
        }

        private static bool IsThemeColor(
            Color color,
            DiviniumUiTheme theme)
        {
            return Near(color, theme.Abyss, 0.015f) ||
                Near(color, theme.Slate, 0.015f) ||
                Near(color, theme.Parchment, 0.015f) ||
                Near(color, theme.PrimaryText, 0.015f) ||
                Near(color, theme.InactiveText, 0.015f) ||
                Near(color, theme.Bronze, 0.015f) ||
                Near(color, theme.MutedGold, 0.015f) ||
                Near(color, theme.NaturalAccent, 0.015f) ||
                Near(color, theme.Leviathan, 0.015f) ||
                Near(
                    color,
                    Color.Lerp(theme.Abyss, theme.Slate, 0.25f),
                    0.015f) ||
                Near(
                    color,
                    Color.Lerp(theme.Abyss, theme.Slate, 0.62f),
                    0.015f);
        }

        private static string BuildRole(Transform target)
        {
            string role = string.Empty;
            Transform current = target;
            for (int i = 0; i < 4 && current != null; i++)
            {
                role += " " + current.name.ToLowerInvariant();
                current = current.parent;
            }
            return role;
        }

        private static bool LooksTeal(Color color)
        {
            return color.r < 0.3f && color.g > 0.42f &&
                color.b > 0.38f &&
                Mathf.Abs(color.g - color.b) < 0.28f;
        }

        private static bool LooksBronze(Color color)
        {
            return color.r > 0.58f && color.g > 0.38f &&
                color.g <= 0.72f && color.b < 0.38f &&
                color.r > color.g;
        }

        private static bool Near(
            Color first,
            Color second,
            float tolerance)
        {
            return Mathf.Abs(first.r - second.r) <= tolerance &&
                Mathf.Abs(first.g - second.g) <= tolerance &&
                Mathf.Abs(first.b - second.b) <= tolerance;
        }

        private static bool ContainsAny(
            string value,
            params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (value.IndexOf(
                    terms[i],
                    StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void StyleSlider(
            Slider slider,
            DiviniumUiTheme theme)
        {
            Image[] images = slider.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image.name.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    image.color = theme.MutedGold;
                }
                else if (image.name.IndexOf("Handle", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    image.color = theme.Parchment;
                }
                else if (image.name.IndexOf("Background", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    image.color = theme.Slate;
                }
            }
        }

        private static void StyleScrollbar(
            Scrollbar scrollbar,
            DiviniumUiTheme theme)
        {
            Image[] images = scrollbar.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                image.color = image == scrollbar.targetGraphic
                    ? Color.white
                    : WithAlpha(theme.Abyss, 0.9f);
            }

            ColorBlock colors = scrollbar.colors;
            colors.normalColor = theme.Bronze;
            colors.highlightedColor = theme.MutedGold;
            colors.pressedColor = theme.Parchment;
            colors.selectedColor = theme.MutedGold;
            colors.disabledColor = WithAlpha(theme.InactiveText, 0.35f);
            colors.fadeDuration = 0.18f;
            scrollbar.colors = colors;
        }

        private static void StyleSaveSlots(
            MainMenuSaveSlotView[] slots,
            DiviniumUiTheme theme)
        {
            if (slots == null)
            {
                return;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                MainMenuSaveSlotView slot = slots[i];
                if (slot?.labelText == null)
                {
                    continue;
                }
                slot.labelText.font = theme.BodyFont;
                slot.labelText.color = theme.PrimaryText;
            }
        }

        private static void StyleTitle(
            Text text,
            DiviniumUiTheme theme)
        {
            if (text == null)
            {
                return;
            }
            text.font = theme.MenuFont;
            text.color = theme.MutedGold;
            text.fontSize = Mathf.Clamp(text.fontSize, 38, 48);
        }

        private static void StyleMenuText(
            Text text,
            DiviniumUiTheme theme,
            int minimumSize,
            int maximumSize)
        {
            if (text == null)
            {
                return;
            }
            text.font = theme.MenuFont;
            text.color = WithAlpha(
                theme.InactiveText,
                theme.InactiveTextAlpha);
            text.fontSize = Mathf.Clamp(
                text.fontSize,
                minimumSize,
                maximumSize);
        }

        private static void StyleSecondaryText(
            Text text,
            DiviniumUiTheme theme,
            int minimumSize,
            int maximumSize)
        {
            StyleBodyText(text, theme, minimumSize, maximumSize);
        }

        private static void StyleBodyText(
            Text text,
            DiviniumUiTheme theme,
            int minimumSize,
            int maximumSize)
        {
            if (text == null)
            {
                return;
            }
            text.font = theme.BodyFont;
            text.color = theme.PrimaryText;
            text.fontSize = Mathf.Clamp(
                text.fontSize,
                minimumSize,
                maximumSize);
        }

        private static bool IsInsideSharedSettings(
            Component component,
            SettingsMenuView sharedSettings)
        {
            return component != null && sharedSettings != null &&
                component.transform.IsChildOf(sharedSettings.transform);
        }

        private static bool IsAccent(
            Color color,
            DiviniumUiTheme theme)
        {
            return ColorsClose(color, theme.Bronze) ||
                ColorsClose(color, theme.MutedGold);
        }

        private static bool ColorsClose(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.05f &&
                Mathf.Abs(left.g - right.g) < 0.05f &&
                Mathf.Abs(left.b - right.b) < 0.05f;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void ApplyScene<T>(
            string path,
            Action<T> style)
            where T : Component
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            T view = UnityEngine.Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
            if (view == null)
            {
                throw new MissingReferenceException(
                    path + " does not contain " + typeof(T).Name + ".");
            }

            style(view);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ApplyPrefab<T>(
            string path,
            Action<T> style)
            where T : Component
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                T view = root.GetComponentInChildren<T>(true);
                if (view == null)
                {
                    throw new MissingReferenceException(
                        path + " does not contain " + typeof(T).Name + ".");
                }
                style(view);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
