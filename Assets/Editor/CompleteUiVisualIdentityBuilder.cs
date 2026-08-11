using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Economy;
using DiviniumShardana.Investigation;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class CompleteUiVisualIdentityBuilder
    {
        private const string ThemePath =
            "Assets/Art/UI/DiviniumUiTheme.asset";
        private const string GameMenuPath =
            "Assets/Prefabs/UI/GameMenuView.prefab";
        private const string CombatPath =
            "Assets/Prefabs/UI/CombatView.prefab";
        private const string DialoguePath =
            "Assets/Prefabs/UI/DialogueSystem.prefab";
        private const string GameOverPath =
            "Assets/Prefabs/UI/GameOverView.prefab";
        private const string ShopPath =
            "Assets/Prefabs/UI/ShopView.prefab";
        private const string CheatConsolePath =
            "Assets/Resources/UI/CheatConsole.prefab";
        private const string InvestigationPath =
            "Assets/Resources/UI/InvestigationBoard.prefab";
        private const string NarrativePath =
            "Assets/Resources/UI/NarrativeSlideshow.prefab";
        private const string WorldEnvironmentPath =
            "Assets/Prefabs/Gameplay/WorldEnvironment.prefab";

        [MenuItem("DIVINIUM/UI/Complete Gameplay Visual Identity")]
        public static void ApplyVisualIdentity()
        {
            DiviniumUiTheme theme = LoadTheme();

            StylePrefab(GameMenuPath, theme, StyleGameMenu);
            StylePrefab(CombatPath, theme, StyleCombat);
            StylePrefab(DialoguePath, theme, StyleDialogue);
            StylePrefab(GameOverPath, theme, StyleGameOver);
            StylePrefab(ShopPath, theme, StyleShop);
            StylePrefab(CheatConsolePath, theme, null);
            StylePrefab(InvestigationPath, theme, StyleInvestigation);
            StylePrefab(NarrativePath, theme, StyleNarrative);
            StylePrefab(
                WorldEnvironmentPath,
                theme,
                StyleWorldEnvironment);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Gameplay UI visual identity completed without changing layout geometry.");
        }

        public static void ApplyFromCommandLine()
        {
            ApplyVisualIdentity();
        }

        private static DiviniumUiTheme LoadTheme()
        {
            DiviniumUiTheme theme =
                AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>(ThemePath);
            if (theme == null || theme.MenuFont == null ||
                theme.BodyFont == null)
            {
                throw new MissingReferenceException(
                    "DiviniumUiTheme and its Alegreya fonts must be configured first.");
            }
            return theme;
        }

        private static void StylePrefab(
            string path,
            DiviniumUiTheme theme,
            Action<GameObject, DiviniumUiTheme> customize)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                throw new MissingReferenceException(
                    "UI prefab could not be loaded: " + path);
            }

            try
            {
                DiviniumUiThemeContext context =
                    root.GetComponent<DiviniumUiThemeContext>();
                if (context == null)
                {
                    context = root.AddComponent<DiviniumUiThemeContext>();
                }
                context.Configure(theme);

                StyleImages(root, theme);
                StyleTexts(root, theme);
                StyleSliders(root, theme);
                StyleScrollbars(root, theme);
                customize?.Invoke(root, theme);

                EditorUtility.SetDirty(context);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleGameMenu(
            GameObject root,
            DiviniumUiTheme theme)
        {
            GameMenuView view = root.GetComponentInChildren<GameMenuView>(true);
            RequireView(view, GameMenuPath);

            StyleSelectionButtons(
                theme,
                view.mapTabButton,
                view.missionsTabButton,
                view.inventoryTabButton,
                view.partyTabButton,
                view.closeButton,
                view.mapFastTravelButton,
                view.questTrackButton,
                view.inventoryUseButton,
                view.partyCompositionButton,
                view.partyTechniqueDetailsCloseButton,
                view.trackedQuestSection?.headerButton,
                view.assignedQuestSection?.headerButton,
                view.completedQuestSection?.headerButton);

            AddSelectionVisual(view.markerListItemTemplate, theme);
            AddSelectionVisual(view.questObjectiveTemplate, theme);
            AddSelectionVisual(view.inventoryItemTemplate, theme);
            AddSelectionVisual(view.partyRosterItemTemplate, theme);
            AddSelectionVisual(view.partySlotTemplate, theme);
            AddSelectionVisual(view.partyTechniqueTemplate, theme);
        }

        private static void StyleCombat(
            GameObject root,
            DiviniumUiTheme theme)
        {
            CombatView view = root.GetComponentInChildren<CombatView>(true);
            RequireView(view, CombatPath);

            Button[] fixedButtons =
            {
                view.undoButton,
                view.confirmButton,
                view.backButton,
                view.logToggleButton,
                view.resultContinueButton
            };
            StyleSelectionButtons(theme, fixedButtons);
            EnsureHoverAudio(fixedButtons);
            AddSelectionVisual(view.optionTemplate, theme);
            StyleCombatPresentation(view.presentationPlayer, theme);
        }

        private static void StyleDialogue(
            GameObject root,
            DiviniumUiTheme theme)
        {
            DialogueView view = root.GetComponentInChildren<DialogueView>(true);
            RequireView(view, DialoguePath);

            Button[] fixedButtons =
            {
                view.AdvanceButton,
                view.AutoPlayButton,
                view.FastForwardButton,
                view.LogButton,
                view.CloseLogButton
            };
            StyleSelectionButtons(theme, fixedButtons);
            EnsureHoverAudio(fixedButtons);

            DialogueChoiceButtonView[] choices = view.Choices;
            if (choices == null)
            {
                return;
            }
            for (int i = 0; i < choices.Length; i++)
            {
                AddSelectionVisual(choices[i], theme);
            }
        }

        private static void StyleGameOver(
            GameObject root,
            DiviniumUiTheme theme)
        {
            GameOverView view = root.GetComponentInChildren<GameOverView>(true);
            RequireView(view, GameOverPath);

            Button[] buttons =
            {
                view.retryCheckpointButton,
                view.loadLastSaveButton,
                view.mainMenuButton
            };
            StyleSelectionButtons(theme, buttons);
            EnsureHoverAudio(buttons);
        }

        private static void StyleShop(
            GameObject root,
            DiviniumUiTheme theme)
        {
            ShopView view = root.GetComponentInChildren<ShopView>(true);
            RequireView(view, ShopPath);

            StyleSelectionButtons(
                theme,
                view.closeButton,
                view.purchaseButton);
            StyleUtilityButton(view.decreaseQuantityButton, theme);
            StyleUtilityButton(view.increaseQuantityButton, theme);
            EnsureHoverAudio(
                view.closeButton,
                view.decreaseQuantityButton,
                view.increaseQuantityButton,
                view.purchaseButton);
            AddSelectionVisual(view.stockItemTemplate, theme);
        }

        private static void StyleInvestigation(
            GameObject root,
            DiviniumUiTheme theme)
        {
            InvestigationView view =
                root.GetComponentInChildren<InvestigationView>(true);
            RequireView(view, InvestigationPath);

            StyleSelectionButtons(theme, view.closeButton);
            EnsureHoverAudio(view.closeButton);
            AddSelectionVisual(view.clueTemplate, theme);
            AddSelectionVisual(view.hypothesisTemplate, theme);
            EnsureHoverAudio(
                view.clueTemplate != null
                    ? view.clueTemplate.button
                    : null,
                view.hypothesisTemplate != null
                    ? view.hypothesisTemplate.button
                    : null);
        }

        private static void StyleNarrative(
            GameObject root,
            DiviniumUiTheme theme)
        {
            NarrativeSlideshowView view =
                root.GetComponentInChildren<NarrativeSlideshowView>(true);
            RequireView(view, NarrativePath);

            Button[] buttons = { view.continueButton, view.skipButton };
            StyleSelectionButtons(theme, buttons);
            EnsureHoverAudio(buttons);
        }

        private static void StyleWorldEnvironment(
            GameObject root,
            DiviniumUiTheme theme)
        {
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (!BuildRole(texts[i].transform).Contains("world status"))
                {
                    continue;
                }

                texts[i].font = theme.MenuFont;
                texts[i].color = theme.Parchment;
                EditorUtility.SetDirty(texts[i]);
            }
        }

        private static void StyleTexts(
            GameObject root,
            DiviniumUiTheme theme)
        {
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text target = texts[i];
                string role = BuildRole(target.transform);
                bool inButton = target.GetComponentInParent<Button>() != null;
                bool heading = ContainsAny(
                    role,
                    "title",
                    "chapter",
                    "speaker name",
                    "header",
                    "screen title",
                    "tab");

                target.font = inButton || heading
                    ? theme.MenuFont
                    : theme.BodyFont;

                if (IsSemanticAlert(target.color))
                {
                    continue;
                }
                if (inButton)
                {
                    target.color = theme.PrimaryText;
                }
                else if (heading || ContainsAny(
                    role,
                    "bronze value",
                    "price",
                    "round",
                    "phase"))
                {
                    target.color = theme.MutedGold;
                }
                else if (ContainsAny(
                    role,
                    "status",
                    "source",
                    "field condition",
                    "active state"))
                {
                    target.color = theme.NaturalAccent;
                }
                else if (ContainsAny(
                    role,
                    "body",
                    "description",
                    "help",
                    "detail",
                    "instruction",
                    "metadata",
                    "subtitle",
                    "conversation log",
                    "combat log",
                    "log text",
                    "log content",
                    "progress",
                    "count",
                    "level",
                    "role",
                    "availability",
                    "location"))
                {
                    target.color = theme.InactiveText;
                }
                else
                {
                    target.color = theme.PrimaryText;
                }
                EditorUtility.SetDirty(target);
            }
        }

        private static void StyleImages(
            GameObject root,
            DiviniumUiTheme theme)
        {
            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                image.color = MapImageColor(
                    image.color,
                    BuildRole(image.transform),
                    theme);
                EditorUtility.SetDirty(image);
            }
        }

        private static Color MapImageColor(
            Color source,
            string role,
            DiviniumUiTheme theme)
        {
            if (source.a <= 0f || source.maxColorComponent > 1.01f)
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
                return WithAlpha(
                    role.Contains("gold")
                        ? theme.MutedGold
                        : theme.Bronze,
                    alpha);
            }
            if (Near(source, new Color(0.914f, 0.867f, 0.761f), 0.08f))
            {
                return WithAlpha(theme.Parchment, alpha);
            }
            if (Near(source, new Color(0.68f, 0.67f, 0.63f), 0.12f))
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

        private static void StyleSliders(
            GameObject root,
            DiviniumUiTheme theme)
        {
            Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
            for (int i = 0; i < sliders.Length; i++)
            {
                Image[] images = sliders[i].GetComponentsInChildren<Image>(true);
                string sliderRole = BuildRole(sliders[i].transform);
                for (int j = 0; j < images.Length; j++)
                {
                    Image image = images[j];
                    string name = image.name.ToLowerInvariant();
                    if (name.Contains("fill"))
                    {
                        image.color = sliderRole.Contains("health")
                            ? theme.NaturalAccent
                            : theme.MutedGold;
                    }
                    else if (name.Contains("handle"))
                    {
                        image.color = theme.Parchment;
                    }
                    else if (name.Contains("background"))
                    {
                        image.color = WithAlpha(theme.Abyss, 0.86f);
                    }
                    EditorUtility.SetDirty(image);
                }
            }
        }

        private static void StyleScrollbars(
            GameObject root,
            DiviniumUiTheme theme)
        {
            Scrollbar[] scrollbars =
                root.GetComponentsInChildren<Scrollbar>(true);
            for (int i = 0; i < scrollbars.Length; i++)
            {
                Image[] images =
                    scrollbars[i].GetComponentsInChildren<Image>(true);
                for (int j = 0; j < images.Length; j++)
                {
                    Image image = images[j];
                    image.color = image.name.IndexOf(
                        "Handle",
                        StringComparison.OrdinalIgnoreCase) >= 0
                        ? theme.Bronze
                        : WithAlpha(theme.Abyss, 0.82f);
                    EditorUtility.SetDirty(image);
                }
            }
        }

        private static void StyleSelectionButtons(
            DiviniumUiTheme theme,
            params Button[] buttons)
        {
            if (buttons == null)
            {
                return;
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                StyleSelectionButton(buttons[i], theme);
            }
        }

        private static void StyleSelectionButton(
            Button button,
            DiviniumUiTheme theme)
        {
            if (button == null)
            {
                return;
            }

            StyleUtilityButton(button, theme);
            AddSelectionVisual(button, theme);
        }

        private static void StyleUtilityButton(
            Button button,
            DiviniumUiTheme theme)
        {
            if (button == null)
            {
                return;
            }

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
            colors.normalColor = WithAlpha(theme.Abyss, 0.92f);
            colors.highlightedColor = theme.Slate;
            colors.pressedColor = WithAlpha(theme.Bronze, 0.92f);
            colors.selectedColor = theme.Slate;
            colors.disabledColor = WithAlpha(theme.Abyss, 0.42f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = Mathf.Max(0.08f, theme.SelectionDuration);
            button.colors = colors;

            Text label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.font = theme.MenuFont;
                label.color = theme.PrimaryText;
            }
            EditorUtility.SetDirty(button);
            EditorUtility.SetDirty(image);
        }

        private static void AddSelectionVisual(
            Component source,
            DiviniumUiTheme theme)
        {
            if (source == null)
            {
                return;
            }
            AddSelectionVisual(
                source.GetComponentInChildren<Button>(true),
                theme);
        }

        private static void AddSelectionVisual(
            Button button,
            DiviniumUiTheme theme)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null)
            {
                return;
            }
            label.font = theme.MenuFont;

            Image accent = EnsureSelectionAccent(button, theme);
            Shadow glow = label.GetComponent<Shadow>();
            if (glow == null)
            {
                glow = label.gameObject.AddComponent<Shadow>();
            }
            glow.effectDistance = new Vector2(1f, -1f);
            glow.useGraphicAlpha = true;
            glow.effectColor = WithAlpha(theme.MutedGold, 0f);

            MenuSelectionVisual visual =
                button.GetComponent<MenuSelectionVisual>();
            if (visual == null)
            {
                visual = button.gameObject.AddComponent<MenuSelectionVisual>();
            }
            visual.Configure(theme, button, label, accent, glow);
            EditorUtility.SetDirty(label);
            EditorUtility.SetDirty(glow);
            EditorUtility.SetDirty(visual);
        }

        private static Image EnsureSelectionAccent(
            Button button,
            DiviniumUiTheme theme)
        {
            Transform existing = button.transform.Find("Selection Accent");
            GameObject accentObject = existing != null
                ? existing.gameObject
                : new GameObject(
                    "Selection Accent",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(LayoutElement));
            if (existing == null)
            {
                accentObject.transform.SetParent(button.transform, false);
            }

            RectTransform rect = accentObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            rect.sizeDelta = new Vector2(3f, 20f);
            rect.localScale = Vector3.one;
            rect.SetAsFirstSibling();

            LayoutElement layout = accentObject.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = accentObject.AddComponent<LayoutElement>();
            }
            layout.ignoreLayout = true;

            Image image = accentObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = WithAlpha(theme.Bronze, 0f);
            image.enabled = false;
            return image;
        }

        private static void EnsureHoverAudio(params Button[] buttons)
        {
            if (buttons == null)
            {
                return;
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null ||
                    button.GetComponent<UISelectableAudioFeedback>() != null)
                {
                    continue;
                }
                button.gameObject.AddComponent<UISelectableAudioFeedback>();
            }
        }

        private static void StyleCombatPresentation(
            CombatPresentationPlayer presentation,
            DiviniumUiTheme theme)
        {
            if (presentation == null)
            {
                return;
            }

            var serialized = new SerializedObject(presentation);
            SetColor(serialized, "actionColor", theme.PrimaryText);
            SetColor(
                serialized,
                "damageColor",
                new Color32(184, 71, 61, 255));
            SetColor(serialized, "criticalColor", theme.MutedGold);
            SetColor(serialized, "recoveryColor", theme.NaturalAccent);
            SetColor(
                serialized,
                "energyColor",
                Color.Lerp(theme.Leviathan, theme.Parchment, 0.18f));
            SetColor(serialized, "guardColor", theme.Bronze);
            SetColor(serialized, "neutralColor", theme.InactiveText);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presentation);
        }

        private static void SetColor(
            SerializedObject serialized,
            string propertyName,
            Color value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.colorValue = value;
            }
        }

        private static void RequireView(Component view, string path)
        {
            if (view == null)
            {
                throw new MissingReferenceException(
                    "Expected view component is missing from " + path);
            }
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

        private static bool ContainsAny(string value, params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (value.Contains(terms[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSemanticAlert(Color color)
        {
            return color.r > 0.45f &&
                color.r > color.g * 1.45f &&
                color.r > color.b * 1.2f;
        }

        private static bool LooksTeal(Color color)
        {
            return color.r < 0.3f && color.g > 0.42f &&
                color.b > 0.38f && Mathf.Abs(color.g - color.b) < 0.28f;
        }

        private static bool LooksBronze(Color color)
        {
            return color.r > 0.58f && color.g > 0.38f &&
                color.g < 0.72f && color.b < 0.38f &&
                color.r > color.g;
        }

        private static bool Near(Color first, Color second, float tolerance)
        {
            return Mathf.Abs(first.r - second.r) <= tolerance &&
                Mathf.Abs(first.g - second.g) <= tolerance &&
                Mathf.Abs(first.b - second.b) <= tolerance;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }
    }
}
