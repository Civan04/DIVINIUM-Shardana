using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class GameMenuPartyTechniqueBuilder
    {
        private const string PrefabPath =
            "Assets/Prefabs/UI/GameMenuView.prefab";
        private const string ThemePath =
            "Assets/Art/UI/DiviniumUiTheme.asset";
        private const float TechniqueRowHeight = 58f;
        private const float StatisticsOverviewHeight = 250f;

        [MenuItem("DIVINIUM/Game Menu/Build Party Details Interface")]
        public static void Build()
        {
            DiviniumUiTheme theme =
                AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>(ThemePath);
            if (theme == null || theme.MenuFont == null || theme.BodyFont == null)
            {
                throw new MissingReferenceException(
                    "The configured DIVINIUM UI theme is required.");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                GameMenuView view =
                    root.GetComponentInChildren<GameMenuView>(true);
                if (view == null || view.partyStatsTitleText == null ||
                    view.partyStatsContent == null ||
                    view.partyTechniquesTitleText == null ||
                    view.rootGroup == null)
                {
                    throw new MissingReferenceException(
                        "GameMenuView Party references are incomplete.");
                }

                BuildStatsOverview(view, theme);
                BuildTechniqueList(view, theme);
                BuildDetailsDialog(view, theme);
                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetLocalizationEntries();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Game Menu Party details interface rebuilt.");
        }

        private static void BuildStatsOverview(
            GameMenuView view,
            DiviniumUiTheme theme)
        {
            Transform section = view.partyStatsTitleText.transform.parent;
            Transform existingOverview = section.Find(
                "Party Statistics Overview");
            int siblingIndex;
            if (existingOverview != null)
            {
                siblingIndex = existingOverview.GetSiblingIndex();
                Object.DestroyImmediate(existingOverview.gameObject);
            }
            else
            {
                siblingIndex = view.partyStatsContent.transform
                    .GetSiblingIndex();
                Object.DestroyImmediate(view.partyStatsContent.gameObject);
            }

            GameObject overviewObject = CreateUiObject(
                "Party Statistics Overview",
                section,
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            overviewObject.transform.SetSiblingIndex(siblingIndex);
            HorizontalLayoutGroup overviewLayout =
                overviewObject.GetComponent<HorizontalLayoutGroup>();
            overviewLayout.padding = new RectOffset(4, 4, 2, 2);
            overviewLayout.spacing = 16f;
            overviewLayout.childAlignment = TextAnchor.MiddleCenter;
            overviewLayout.childControlWidth = true;
            overviewLayout.childControlHeight = true;
            overviewLayout.childForceExpandWidth = false;
            overviewLayout.childForceExpandHeight = true;
            LayoutElement overviewElement =
                overviewObject.GetComponent<LayoutElement>();
            overviewElement.minHeight = StatisticsOverviewHeight;
            overviewElement.preferredHeight = StatisticsOverviewHeight;
            overviewElement.flexibleWidth = 1f;

            GameObject chartPane = CreateUiObject(
                "Radar Chart",
                overviewObject.transform,
                typeof(LayoutElement));
            LayoutElement chartElement = chartPane.GetComponent<LayoutElement>();
            chartElement.minWidth = 250f;
            chartElement.preferredWidth = 290f;
            chartElement.flexibleWidth = 0.75f;
            chartElement.minHeight = StatisticsOverviewHeight - 4f;
            chartElement.preferredHeight = StatisticsOverviewHeight - 4f;

            PartyStatRadarGraphic radar = CreateRadarGraphic(
                chartPane.transform,
                theme);
            Text[] labels = CreateRadarLabels(chartPane.transform, theme);

            Image divider = CreateImage(
                "Statistics Divider",
                overviewObject.transform,
                DiviniumUiPalette.WithAlpha(theme.Bronze, 0.48f),
                false);
            LayoutElement dividerElement =
                divider.gameObject.AddComponent<LayoutElement>();
            dividerElement.minWidth = 1f;
            dividerElement.preferredWidth = 1f;
            dividerElement.flexibleWidth = 0f;

            GameObject valuesObject = CreateUiObject(
                "Party Statistics Values",
                overviewObject.transform,
                typeof(GridLayoutGroup),
                typeof(LayoutElement));
            RectTransform values = valuesObject.GetComponent<RectTransform>();
            GridLayoutGroup valuesLayout =
                valuesObject.GetComponent<GridLayoutGroup>();
            valuesLayout.padding = new RectOffset(4, 4, 4, 4);
            valuesLayout.cellSize = new Vector2(142f, 60f);
            valuesLayout.spacing = new Vector2(10f, 12f);
            valuesLayout.childAlignment = TextAnchor.MiddleCenter;
            valuesLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            valuesLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
            valuesLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            valuesLayout.constraintCount = 3;
            LayoutElement valuesElement =
                valuesObject.GetComponent<LayoutElement>();
            valuesElement.minWidth = 320f;
            valuesElement.preferredWidth = 460f;
            valuesElement.flexibleWidth = 1.25f;
            valuesElement.minHeight = StatisticsOverviewHeight - 4f;
            valuesElement.preferredHeight = StatisticsOverviewHeight - 4f;

            GameMenuPartyStatItem template = CreateStatTemplate(values, theme);
            template.gameObject.SetActive(false);

            view.partyStatRadarGraphic = radar;
            view.partyStatRadarAxisLabels = labels;
            view.partyStatsContent = values;
            view.partyStatTemplate = template;
        }

        private static PartyStatRadarGraphic CreateRadarGraphic(
            Transform parent,
            DiviniumUiTheme theme)
        {
            GameObject radarObject = CreateUiObject(
                "Radar",
                parent,
                typeof(CanvasRenderer),
                typeof(PartyStatRadarGraphic));
            RectTransform rect = radarObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(192f, 192f);
            PartyStatRadarGraphic radar =
                radarObject.GetComponent<PartyStatRadarGraphic>();
            radar.raycastTarget = false;
            radar.ConfigureAppearance(
                DiviniumUiPalette.WithAlpha(theme.NaturalAccent, 0.34f),
                DiviniumUiPalette.WithAlpha(theme.NaturalAccent, 0.56f),
                DiviniumUiPalette.WithAlpha(theme.Bronze, 0.3f),
                DiviniumUiPalette.WithAlpha(theme.MutedGold, 0.96f),
                theme.PrimaryText);
            return radar;
        }

        private static Text[] CreateRadarLabels(
            Transform parent,
            DiviniumUiTheme theme)
        {
            string[] names = { "ATK", "DEF", "TEC", "SPD", "ACC", "EVA" };
            Vector2[] anchors =
            {
                new Vector2(0.5f, 1f),
                new Vector2(1f, 0.72f),
                new Vector2(1f, 0.28f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 0.28f),
                new Vector2(0f, 0.72f)
            };
            Vector2[] pivots =
            {
                new Vector2(0.5f, 1f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f)
            };
            TextAnchor[] alignments =
            {
                TextAnchor.MiddleCenter,
                TextAnchor.MiddleRight,
                TextAnchor.MiddleRight,
                TextAnchor.MiddleCenter,
                TextAnchor.MiddleLeft,
                TextAnchor.MiddleLeft
            };
            Vector2[] positions =
            {
                new Vector2(0f, -1f),
                new Vector2(-4f, 0f),
                new Vector2(-4f, 0f),
                new Vector2(0f, 1f),
                new Vector2(4f, 0f),
                new Vector2(4f, 0f)
            };

            var labels = new Text[PartyStatRadarGraphic.AxisCount];
            for (int i = 0; i < labels.Length; i++)
            {
                Text label = CreateText(
                    "Radar Axis " + names[i],
                    parent,
                    theme.MenuFont,
                    15,
                    theme.MutedGold,
                    alignments[i]);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = anchors[i];
                rect.anchorMax = anchors[i];
                rect.pivot = pivots[i];
                rect.anchoredPosition = positions[i];
                rect.sizeDelta = new Vector2(72f, 28f);
                label.text = names[i];
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 15;
                labels[i] = label;
            }
            return labels;
        }

        private static GameMenuPartyStatItem CreateStatTemplate(
            RectTransform parent,
            DiviniumUiTheme theme)
        {
            GameObject itemObject = CreateUiObject(
                "Party Stat Template",
                parent,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(GameMenuPartyStatItem));
            Image background = itemObject.GetComponent<Image>();
            background.color = DiviniumUiPalette.WithAlpha(theme.Slate, 0.78f);
            background.raycastTarget = false;

            HorizontalLayoutGroup layout =
                itemObject.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(11, 11, 7, 7);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            Text label = CreateText(
                "Label",
                itemObject.transform,
                theme.MenuFont,
                16,
                theme.MutedGold,
                TextAnchor.MiddleLeft);
            label.text = "ATK";
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 16;
            LayoutElement labelElement =
                label.gameObject.AddComponent<LayoutElement>();
            labelElement.minWidth = 42f;
            labelElement.flexibleWidth = 1f;

            Text value = CreateText(
                "Value",
                itemObject.transform,
                theme.BodyFont,
                19,
                theme.PrimaryText,
                TextAnchor.MiddleRight);
            value.text = "0";
            LayoutElement valueElement =
                value.gameObject.AddComponent<LayoutElement>();
            valueElement.minWidth = 44f;
            valueElement.preferredWidth = 50f;

            GameMenuPartyStatItem item =
                itemObject.GetComponent<GameMenuPartyStatItem>();
            item.Configure(label, value);
            return item;
        }

        public static void ApplyFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void BuildTechniqueList(
            GameMenuView view,
            DiviniumUiTheme theme)
        {
            Transform section = view.partyTechniquesTitleText.transform.parent;
            Transform legacyText = section.Find("Techniques");
            int siblingIndex = view.partyTechniquesTitleText.transform
                .GetSiblingIndex() + 1;
            if (legacyText != null)
            {
                siblingIndex = legacyText.GetSiblingIndex();
                Object.DestroyImmediate(legacyText.gameObject);
            }

            Transform existing = section.Find("Party Techniques Content");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject contentObject = CreateUiObject(
                "Party Techniques Content",
                section,
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));
            contentObject.transform.SetSiblingIndex(siblingIndex);
            RectTransform content = contentObject.GetComponent<RectTransform>();
            SetStretch(content);

            VerticalLayoutGroup layout =
                contentObject.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter =
                contentObject.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            LayoutElement contentElement =
                contentObject.GetComponent<LayoutElement>();
            contentElement.minHeight = TechniqueRowHeight * 4f + 24f;
            contentElement.preferredHeight = TechniqueRowHeight * 4f + 24f;

            GameMenuPartyTechniqueItem template =
                CreateTechniqueTemplate(content, theme);
            template.gameObject.SetActive(false);

            Text emptyText = CreateText(
                "Party Techniques Empty",
                content,
                theme.BodyFont,
                18,
                theme.InactiveText,
                TextAnchor.MiddleLeft);
            LayoutElement emptyElement =
                emptyText.gameObject.AddComponent<LayoutElement>();
            emptyElement.minHeight = TechniqueRowHeight;
            emptyElement.preferredHeight = TechniqueRowHeight;
            emptyText.text = "No techniques available.";
            emptyText.gameObject.SetActive(false);

            view.partyTechniquesContent = content;
            view.partyTechniqueTemplate = template;
            view.partyTechniquesEmptyText = emptyText;
        }

        private static GameMenuPartyTechniqueItem CreateTechniqueTemplate(
            RectTransform parent,
            DiviniumUiTheme theme)
        {
            GameObject itemObject = CreateUiObject(
                "Party Technique Template",
                parent,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(GameMenuPartyTechniqueItem),
                typeof(MenuSelectionVisual),
                typeof(UISelectableAudioFeedback));
            RectTransform rect = itemObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, TechniqueRowHeight);

            Image background = itemObject.GetComponent<Image>();
            background.color = DiviniumUiPalette.WithAlpha(theme.Abyss, 0.96f);
            background.raycastTarget = true;

            Button button = itemObject.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = theme.SelectionDuration;
            button.colors = colors;

            LayoutElement element = itemObject.GetComponent<LayoutElement>();
            element.minHeight = TechniqueRowHeight;
            element.preferredHeight = TechniqueRowHeight;
            element.flexibleWidth = 1f;

            Image accent = CreateImage(
                "Selection Accent",
                rect,
                theme.Bronze,
                false);
            RectTransform accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.pivot = new Vector2(0.5f, 0.5f);
            accentRect.anchoredPosition = new Vector2(9f, 0f);
            accentRect.sizeDelta = new Vector2(3f, 30f);
            accent.enabled = false;

            Text nameText = CreateText(
                "Technique Name",
                rect,
                theme.MenuFont,
                19,
                theme.PrimaryText,
                TextAnchor.MiddleLeft);
            SetAnchors(
                nameText.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(0.72f, 1f),
                new Vector2(22f, 5f),
                new Vector2(-8f, -5f));
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 14;
            nameText.resizeTextMaxSize = 19;

            Text statusText = CreateText(
                "Technique State",
                rect,
                theme.MenuFont,
                15,
                theme.MutedGold,
                TextAnchor.MiddleRight);
            SetAnchors(
                statusText.rectTransform,
                new Vector2(0.72f, 0f),
                new Vector2(1f, 1f),
                new Vector2(8f, 5f),
                new Vector2(-18f, -5f));
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 11;
            statusText.resizeTextMaxSize = 15;

            Shadow glow = nameText.gameObject.AddComponent<Shadow>();
            glow.effectColor = DiviniumUiPalette.WithAlpha(
                theme.MutedGold,
                theme.GlowAlpha);
            glow.effectDistance = new Vector2(1f, -1f);
            glow.useGraphicAlpha = true;

            GameMenuPartyTechniqueItem item =
                itemObject.GetComponent<GameMenuPartyTechniqueItem>();
            item.Configure(button, background, accent, nameText, statusText);
            itemObject.GetComponent<MenuSelectionVisual>().Configure(
                theme,
                button,
                nameText,
                accent,
                glow);
            return item;
        }

        private static void BuildDetailsDialog(
            GameMenuView view,
            DiviniumUiTheme theme)
        {
            Transform existing = FindDescendant(
                view.rootGroup.transform,
                "Party Technique Details");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject overlay = CreateUiObject(
                "Party Technique Details",
                view.rootGroup.transform,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup));
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            SetStretch(overlayRect);
            Image overlayImage = overlay.GetComponent<Image>();
            overlayImage.color = DiviniumUiPalette.WithAlpha(theme.Abyss, 0.97f);
            overlayImage.raycastTarget = true;
            CanvasGroup overlayGroup = overlay.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 1f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;

            GameObject panel = CreateUiObject(
                "Technique Details Panel",
                overlayRect,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(VerticalLayoutGroup));
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            SetAnchors(
                panelRect,
                new Vector2(0.17f, 0.11f),
                new Vector2(0.83f, 0.89f),
                Vector2.zero,
                Vector2.zero);
            Image panelImage = panel.GetComponent<Image>();
            panelImage.color = DiviniumUiPalette.WithAlpha(theme.Slate, 0.995f);
            panelImage.raycastTarget = true;

            VerticalLayoutGroup panelLayout =
                panel.GetComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(30, 30, 24, 24);
            panelLayout.spacing = 14f;
            panelLayout.childAlignment = TextAnchor.UpperLeft;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            GameObject header = CreateUiObject(
                "Header",
                panelRect,
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            HorizontalLayoutGroup headerLayout =
                header.GetComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 16f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;
            LayoutElement headerElement = header.GetComponent<LayoutElement>();
            headerElement.minHeight = 58f;
            headerElement.preferredHeight = 58f;

            Text title = CreateText(
                "Technique Name",
                header.transform,
                theme.MenuFont,
                30,
                theme.PrimaryText,
                TextAnchor.MiddleLeft);
            LayoutElement titleElement =
                title.gameObject.AddComponent<LayoutElement>();
            titleElement.flexibleWidth = 1f;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 20;
            title.resizeTextMaxSize = 30;

            Text state = CreateText(
                "Technique State",
                header.transform,
                theme.MenuFont,
                16,
                theme.MutedGold,
                TextAnchor.MiddleRight);
            LayoutElement stateElement =
                state.gameObject.AddComponent<LayoutElement>();
            stateElement.minWidth = 130f;
            stateElement.preferredWidth = 150f;

            Button closeButton = CreateCloseButton(
                header.transform,
                theme);

            Image divider = CreateImage(
                "Header Divider",
                panelRect,
                theme.Bronze,
                false);
            LayoutElement dividerElement =
                divider.gameObject.AddComponent<LayoutElement>();
            dividerElement.minHeight = 2f;
            dividerElement.preferredHeight = 2f;

            ScrollRect scrollRect = CreateDetailsScroll(
                panelRect,
                theme,
                out RectTransform content);

            Text description = CreateText(
                "Description",
                content,
                theme.BodyFont,
                20,
                theme.PrimaryText,
                TextAnchor.UpperLeft);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Overflow;
            ContentSizeFitter descriptionFitter =
                description.gameObject.AddComponent<ContentSizeFitter>();
            descriptionFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LayoutElement descriptionElement =
                description.gameObject.AddComponent<LayoutElement>();
            descriptionElement.minHeight = 92f;

            CreateDivider(content, theme);
            CreateDetailRow(
                content,
                theme,
                "Energy Cost",
                out Text costLabel,
                out Text costValue,
                42f);
            CreateDetailRow(
                content,
                theme,
                "Target",
                out Text targetLabel,
                out Text targetValue,
                42f);
            CreateDetailRow(
                content,
                theme,
                "Power",
                out Text powerLabel,
                out Text powerValue,
                58f);
            CreateDetailRow(
                content,
                theme,
                "Accuracy",
                out Text accuracyLabel,
                out Text accuracyValue,
                42f);
            CreateDetailRow(
                content,
                theme,
                "Effects",
                out Text effectsLabel,
                out Text effectsValue,
                70f);
            CreateDetailRow(
                content,
                theme,
                "Properties",
                out Text propertiesLabel,
                out Text propertiesValue,
                70f);

            view.partyTechniqueDetailsPanel = overlay;
            view.partyTechniqueDetailsScrollRect = scrollRect;
            view.partyTechniqueDetailsTitleText = title;
            view.partyTechniqueDetailsStateText = state;
            view.partyTechniqueDetailsDescriptionText = description;
            view.partyTechniqueCostLabelText = costLabel;
            view.partyTechniqueCostValueText = costValue;
            view.partyTechniqueTargetLabelText = targetLabel;
            view.partyTechniqueTargetValueText = targetValue;
            view.partyTechniquePowerLabelText = powerLabel;
            view.partyTechniquePowerValueText = powerValue;
            view.partyTechniqueAccuracyLabelText = accuracyLabel;
            view.partyTechniqueAccuracyValueText = accuracyValue;
            view.partyTechniqueEffectsLabelText = effectsLabel;
            view.partyTechniqueEffectsValueText = effectsValue;
            view.partyTechniquePropertiesLabelText = propertiesLabel;
            view.partyTechniquePropertiesValueText = propertiesValue;
            view.partyTechniqueDetailsCloseButton = closeButton;
            overlay.SetActive(false);
        }

        private static ScrollRect CreateDetailsScroll(
            RectTransform parent,
            DiviniumUiTheme theme,
            out RectTransform content)
        {
            GameObject scrollObject = CreateUiObject(
                "Details Scroll",
                parent,
                typeof(ScrollRect),
                typeof(LayoutElement));
            LayoutElement scrollElement =
                scrollObject.GetComponent<LayoutElement>();
            scrollElement.minHeight = 220f;
            scrollElement.flexibleHeight = 1f;

            GameObject viewportObject = CreateUiObject(
                "Viewport",
                scrollObject.transform,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Mask));
            RectTransform viewport =
                viewportObject.GetComponent<RectTransform>();
            SetAnchors(
                viewport,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-18f, 0f));
            Image viewportImage = viewportObject.GetComponent<Image>();
            // The graphic stays hidden through showMaskGraphic, but its alpha
            // must remain opaque so the stencil reliably reveals the content.
            viewportImage.color = Color.white;
            viewportImage.raycastTarget = true;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentObject = CreateUiObject(
                "Content",
                viewport,
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup contentLayout =
                contentObject.GetComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(2, 8, 2, 12);
            contentLayout.spacing = 12f;
            contentLayout.childAlignment = TextAnchor.UpperLeft;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter contentFitter =
                contentObject.GetComponent<ContentSizeFitter>();
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Scrollbar scrollbar = CreateScrollbar(
                scrollObject.transform,
                theme);
            ScrollRect scrollRect = scrollObject.GetComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.scrollSensitivity = 34f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;
            return scrollRect;
        }

        private static Scrollbar CreateScrollbar(
            Transform parent,
            DiviniumUiTheme theme)
        {
            GameObject scrollbarObject = CreateUiObject(
                "Scrollbar",
                parent,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Scrollbar));
            RectTransform scrollbarRect =
                scrollbarObject.GetComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(1f, 0f);
            scrollbarRect.anchorMax = new Vector2(1f, 1f);
            scrollbarRect.pivot = new Vector2(1f, 0.5f);
            scrollbarRect.anchoredPosition = Vector2.zero;
            scrollbarRect.sizeDelta = new Vector2(10f, 0f);
            Image background = scrollbarObject.GetComponent<Image>();
            background.color = DiviniumUiPalette.WithAlpha(theme.Abyss, 0.8f);

            GameObject slidingArea = CreateUiObject(
                "Sliding Area",
                scrollbarRect);
            RectTransform slidingRect =
                slidingArea.GetComponent<RectTransform>();
            SetAnchors(
                slidingRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(2f, 2f),
                new Vector2(-2f, -2f));

            Image handle = CreateImage(
                "Handle",
                slidingRect,
                theme.Bronze,
                true);
            SetStretch(handle.rectTransform);
            Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }

        private static Button CreateCloseButton(
            Transform parent,
            DiviniumUiTheme theme)
        {
            GameObject buttonObject = CreateUiObject(
                "Close",
                parent,
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(LayoutElement),
                typeof(UISelectableAudioFeedback));
            Image background = buttonObject.GetComponent<Image>();
            background.color = theme.Abyss;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = background;
            LayoutElement element = buttonObject.GetComponent<LayoutElement>();
            element.minWidth = 52f;
            element.preferredWidth = 52f;
            element.minHeight = 52f;
            element.preferredHeight = 52f;
            Text label = CreateText(
                "Label",
                buttonObject.transform,
                theme.MenuFont,
                24,
                theme.PrimaryText,
                TextAnchor.MiddleCenter);
            SetStretch(label.rectTransform);
            label.text = "X";

            Image accent = CreateImage(
                "Selection Accent",
                buttonObject.transform,
                theme.Bronze,
                false);
            RectTransform accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(5f, 0f);
            accentRect.sizeDelta = new Vector2(3f, 24f);
            accent.enabled = false;
            MenuSelectionVisual selection =
                buttonObject.AddComponent<MenuSelectionVisual>();
            selection.Configure(theme, button, label, accent, null);
            return button;
        }

        private static void CreateDetailRow(
            RectTransform parent,
            DiviniumUiTheme theme,
            string initialLabel,
            out Text label,
            out Text value,
            float minimumHeight)
        {
            GameObject row = CreateUiObject(
                initialLabel + " Row",
                parent,
                typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter),
                typeof(LayoutElement));
            HorizontalLayoutGroup layout =
                row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = row.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LayoutElement rowElement = row.GetComponent<LayoutElement>();
            rowElement.minHeight = minimumHeight;

            label = CreateText(
                "Label",
                row.transform,
                theme.MenuFont,
                18,
                theme.MutedGold,
                TextAnchor.UpperLeft);
            label.text = initialLabel;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement labelElement =
                label.gameObject.AddComponent<LayoutElement>();
            labelElement.minWidth = 180f;
            labelElement.preferredWidth = 180f;

            value = CreateText(
                "Value",
                row.transform,
                theme.BodyFont,
                18,
                theme.PrimaryText,
                TextAnchor.UpperLeft);
            value.text = "-";
            value.horizontalOverflow = HorizontalWrapMode.Wrap;
            value.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement valueElement =
                value.gameObject.AddComponent<LayoutElement>();
            valueElement.minWidth = 180f;
            valueElement.flexibleWidth = 1f;
        }

        private static void CreateDivider(
            RectTransform parent,
            DiviniumUiTheme theme)
        {
            Image divider = CreateImage(
                "Divider",
                parent,
                DiviniumUiPalette.WithAlpha(theme.Bronze, 0.72f),
                false);
            LayoutElement element =
                divider.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 1f;
            element.preferredHeight = 1f;
        }

        private static void SetLocalizationEntries()
        {
            StringTableCollection collection = LocalizationEditorSettings
                .GetStringTableCollection("UI_GameMenu");
            if (collection == null)
            {
                throw new MissingReferenceException(
                    "UI_GameMenu localization collection is missing.");
            }

            StringTable english = collection.GetTable("en") as StringTable;
            StringTable italian = collection.GetTable("it") as StringTable;
            if (english == null || italian == null)
            {
                throw new MissingReferenceException(
                    "UI_GameMenu requires English and Italian tables.");
            }

            collection.RemoveEntry("party.role.tactical_attacker");
            collection.RemoveEntry("party.role.controller");
            collection.RemoveEntry("party.stat.hp");
            SetEntry(english, italian, "party.role.attacker", "Attacker", "Attaccante");
            SetEntry(english, italian, "party.role.support", "Support", "Supporto");
            SetEntry(english, italian, "party.role.tank", "Tank", "Tank");
            SetEntry(english, italian, "party.role.healer", "Healer", "Guaritore");
            SetEntry(english, italian, "party.no_techniques", "No techniques available.", "Nessuna tecnica disponibile.");
            SetEntry(english, italian, "party.technique.unlocked", "UNLOCKED", "SBLOCCATA");
            SetEntry(english, italian, "party.technique.locked", "LOCKED", "BLOCCATA");
            SetEntry(english, italian, "party.technique.locked_feedback", "This technique is still locked.", "Questa tecnica \u00e8 ancora bloccata.");
            SetEntry(english, italian, "party.technique.cost", "Energy cost", "Costo Energia");
            SetEntry(english, italian, "party.technique.target", "Target", "Bersaglio");
            SetEntry(english, italian, "party.technique.power", "Power", "Potenza");
            SetEntry(english, italian, "party.technique.accuracy", "Accuracy", "Precisione");
            SetEntry(english, italian, "party.technique.effects", "Effects", "Effetti");
            SetEntry(english, italian, "party.technique.properties", "Properties", "Propriet\u00e0");
            SetEntry(english, italian, "party.technique.no_direct_damage", "No direct damage", "Nessun danno diretto");
            SetEntry(english, italian, "party.technique.fixed_power", "FIXED", "FISSA");
            SetEntry(english, italian, "party.technique.defense_ignored", "DEF ignored", "DIF ignorata");
            SetEntry(english, italian, "party.technique.not_applicable", "Not applicable", "Non applicabile");
            SetEntry(english, italian, "party.technique.infallible", "Infallible", "Infallibile");
            SetEntry(english, italian, "party.technique.base_accuracy", "base", "base");
            SetEntry(english, italian, "party.technique.no_additional_effects", "No additional effects", "Nessun effetto aggiuntivo");
            SetEntry(english, italian, "party.technique.round", "round", "round");
            SetEntry(english, italian, "party.technique.rounds", "rounds", "round");
            SetEntry(english, italian, "party.technique.once_per_battle", "Once per battle", "Una volta per battaglia");
            SetEntry(english, italian, "party.technique.initiative_priority", "Initiative priority", "Priorit\u00e0 iniziativa");
            SetEntry(english, italian, "party.technique.self_target", "Self-target allowed", "Pu\u00f2 bersagliare chi la usa");
            SetEntry(english, italian, "party.technique.no_special_properties", "No special properties", "Nessuna propriet\u00e0 speciale");

            SetEntry(english, italian, "party.technique.target.self", "Self", "Se stesso");
            SetEntry(english, italian, "party.technique.target.single_ally", "One ally", "Un alleato");
            SetEntry(english, italian, "party.technique.target.all_allies", "All allies", "Tutti gli alleati");
            SetEntry(english, italian, "party.technique.target.single_enemy", "One enemy", "Un nemico");
            SetEntry(english, italian, "party.technique.target.all_enemies", "All enemies", "Tutti i nemici");
            SetEntry(english, italian, "party.technique.target.any_combatant", "Any combatant", "Qualsiasi combattente");
            SetEntry(english, italian, "party.technique.target.all_combatants", "All combatants", "Tutti i combattenti");

            SetEntry(english, italian, "party.technique.effect.heal", "Healing", "Cura");
            SetEntry(english, italian, "party.technique.effect.energy", "Energy recovery", "Recupero Energia");
            SetEntry(english, italian, "party.technique.effect.analyze_formation", "Analyze formation", "Analizza la formazione");
            SetEntry(english, italian, "party.technique.effect.remove_modifier", "Remove one negative effect", "Rimuove un effetto negativo");
            SetEntry(english, italian, "party.technique.effect.revive", "Revival", "Rianimazione");
            SetEntry(english, italian, "party.technique.effect.apply_status", "Apply", "Applica");
            SetEntry(english, italian, "party.technique.effect.status", "status", "status");
            SetEntry(english, italian, "party.technique.effect.remove_one_status", "Remove one common status", "Rimuove uno status comune");
            SetEntry(english, italian, "party.technique.effect.remove_all_statuses", "Remove all common statuses", "Rimuove tutti gli status comuni");
            SetEntry(english, italian, "party.technique.effect.remove_one_control", "Remove one control effect", "Rimuove un effetto di controllo");
            SetEntry(english, italian, "party.technique.effect.remove_all_controls", "Remove all control effects", "Rimuove tutti gli effetti di controllo");
            SetEntry(english, italian, "party.technique.effect.remove_positive", "Remove one positive status", "Rimuove uno status positivo");
            SetEntry(english, italian, "party.technique.effect.barrier", "Barrier", "Barriera");
            SetEntry(english, italian, "party.technique.effect.initiative", "Initiative shift", "Spostamento iniziativa");
            SetEntry(english, italian, "party.technique.effect.technique_initiative", "Charge initiative shift", "Spostamento iniziativa carica");
            SetEntry(english, italian, "party.technique.effect.reorder_allies", "Reorder allied actions", "Riordina le azioni alleate");

            SetEntry(english, italian, "party.technique.modifier.attack", "Attack modifier", "Modificatore Attacco");
            SetEntry(english, italian, "party.technique.modifier.defense", "Defense modifier", "Modificatore Difesa");
            SetEntry(english, italian, "party.technique.modifier.technique", "Technique modifier", "Modificatore Tecnica");
            SetEntry(english, italian, "party.technique.modifier.speed", "Speed modifier", "Modificatore Velocit\u00e0");
            SetEntry(english, italian, "party.technique.modifier.accuracy", "Accuracy modifier", "Modificatore Precisione");
            SetEntry(english, italian, "party.technique.modifier.evasion", "Evasion modifier", "Modificatore Schivata");
            SetEntry(english, italian, "party.technique.modifier.damage_taken", "Damage received modifier", "Modificatore danni ricevuti");
            SetEntry(english, italian, "party.technique.modifier.regeneration", "Regeneration", "Rigenerazione");
            SetEntry(english, italian, "party.technique.modifier.provoke", "Provoke", "Provocazione");
            SetEntry(english, italian, "party.technique.modifier.abyssal_mark", "Abyssal Mark", "Marchio Abissale");
            SetEntry(english, italian, "party.technique.modifier.infallible", "Infallible next attack", "Prossimo attacco infallibile");
            SetEntry(english, italian, "party.technique.modifier.cost", "Technique cost reduction", "Riduzione costo tecniche");
            SetEntry(english, italian, "party.technique.modifier.initiative", "Initiative modifier", "Modificatore iniziativa");

            EditorUtility.SetDirty(english);
            EditorUtility.SetDirty(italian);
            EditorUtility.SetDirty(english.SharedData);
        }

        private static void SetEntry(
            StringTable english,
            StringTable italian,
            string key,
            string englishValue,
            string italianValue)
        {
            SetEntry(english, key, englishValue);
            SetEntry(italian, key, italianValue);
        }

        private static void SetEntry(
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

        private static GameObject CreateUiObject(
            string name,
            Transform parent,
            params System.Type[] components)
        {
            GameObject gameObject = new GameObject(
                name,
                typeof(RectTransform));
            gameObject.layer = parent != null ? parent.gameObject.layer : 5;
            gameObject.transform.SetParent(parent, false);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != typeof(RectTransform))
                {
                    gameObject.AddComponent(components[i]);
                }
            }
            return gameObject;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            int fontSize,
            Color color,
            TextAnchor alignment)
        {
            GameObject textObject = CreateUiObject(
                name,
                parent,
                typeof(CanvasRenderer),
                typeof(Text));
            Text text = textObject.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1f;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Color color,
            bool raycastTarget)
        {
            GameObject imageObject = CreateUiObject(
                name,
                parent,
                typeof(CanvasRenderer),
                typeof(Image));
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static void SetStretch(RectTransform rect)
        {
            SetAnchors(
                rect,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
        }

        private static void SetAnchors(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
        }

        private static Transform FindDescendant(
            Transform root,
            string name)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == name)
                {
                    return transforms[i];
                }
            }
            return null;
        }
    }
}
