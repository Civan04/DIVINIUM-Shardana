using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class WorldMapOverlayBuilder
    {
        public const string HomeScene = "Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity";
        private static readonly Color Surface = new Color(17f / 255, 24f / 255, 43f / 255, .97f);
        private static readonly Color Gold = new Color(199f / 255, 161f / 255, 91f / 255, 1);

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                GameIconsBuilder.Build(); Build(); InstallHomeArrival(); WorldMapRouteValidator.ValidateAll();
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void Build()
        {
            AddDestinations(); AddTranslations();
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                if (view.mapDestinationsButton != null)
                {
                    bool changed = AddMenuArrow(view);
                    changed |= FitLocalMap(view);
                    var markerData = new SerializedObject(view.worldMapView.markerTemplate);
                    var symbol = markerData.FindProperty("markerImage").objectReferenceValue as Image;
                    if (symbol.rectTransform.localRotation != Quaternion.identity)
                    { symbol.rectTransform.localRotation = Quaternion.identity; changed = true; }
                    if (changed) PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
                    return;
                }
                var page = view.mapPanel.transform;
                var canvas = Rect("Map Canvas", page); Stretch(canvas, 0);
                var header = (RectTransform)view.mapTabButton.transform.parent.parent;
                var content = (RectTransform)page.parent;
                canvas.offsetMax = new Vector2(0, -Mathf.Max(0, header.rect.height + 12 + content.offsetMax.y));
                var local = (RectTransform)view.localMapRoot.transform;
                var previousSurface = (RectTransform)local.parent;
                // Keep scene-specific overrides on the retired layout, not on the full-width surface.
                var surface = Rect("Map Surface", canvas); Stretch(surface, 0);
                foreach (var child in previousSurface.Cast<Transform>().ToArray()) child.SetParent(surface, false);
                Stretch(local, 4); Stretch((RectTransform)view.worldMapRoot.transform, 4);

                var modes = (RectTransform)view.localMapButton.transform.parent;
                modes.SetParent(canvas, false); Fixed(modes, new Vector2(0, 1), new Vector2(16, -16), new Vector2(292, 56));
                modes.gameObject.AddComponent<Image>().color = Surface;
                var group = modes.GetComponent<HorizontalLayoutGroup>(); group.spacing = 4;
                group.padding = new RectOffset(4, 4, 4, 4);

                view.mapDestinationsButton = Button("Destinations", canvas, view, "Destinazioni", out view.mapDestinationsLabel);
                Fixed((RectTransform)view.mapDestinationsButton.transform, Vector2.one, new Vector2(-16, -16), new Vector2(264, 56));
                AddMenuArrow(view);
                var nav = view.worldMapButton.navigation; nav.selectOnDown = view.mapDestinationsButton; view.worldMapButton.navigation = nav;
                view.mapDestinationsButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft = view.worldMapButton, selectOnUp = view.mapTabButton, selectOnDown = view.mapZoomSlider };

                var location = Rect("Area Information", canvas);
                Fixed(location, Vector2.zero, new Vector2(16, 16), new Vector2(620, 96));
                location.gameObject.AddComponent<Image>().color = Surface;
                Vertical(location, 8, 2);
                MoveText(view.mapAreaNameText, location, 30);
                MoveText(view.mapExplorationText, location, 24);

                BuildZoom(canvas, view);
                BuildDetails(canvas, view);
                BuildDestinations(canvas, view);
                StyleMarker(view);
                FitLocalMap(view);
                foreach (Transform child in page)
                    if (child != canvas) child.gameObject.SetActive(false);
                PanelTransitionCoordinator.SetVisibleImmediate(view.mapDestinationsPopup, false);
                PanelTransitionCoordinator.SetVisibleImmediate(view.mapSelectionPanel, false);
                view.mapDestinationsButton.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets(); }
        }

        private static void BuildZoom(RectTransform canvas, GameMenuView view)
        {
            var zoom = Rect("Compact Zoom", canvas); Box(zoom);
            Fixed(zoom, new Vector2(1, 0), new Vector2(-16, 16), new Vector2(408, 60));
            view.mapZoomLabel.gameObject.SetActive(false);
            view.mapZoomOutButton = Button("Zoom Out", zoom, view, "-", out _);
            Fixed((RectTransform)view.mapZoomOutButton.transform, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(44, 44));
            view.mapZoomInButton = Button("Zoom In", zoom, view, "+", out _);
            Fixed((RectTransform)view.mapZoomInButton.transform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(44, 44));
            var slider = view.mapZoomSlider; slider.transform.SetParent(zoom, false);
            Fixed((RectTransform)slider.transform, new Vector2(.5f, .5f), new Vector2(-28, 0), new Vector2(200, 40));
            var background = slider.transform.Find("Background") as RectTransform;
            if (background != null)
            {
                CenterTrack(background); background.GetComponent<Image>().color = new Color(.34f, .42f, .47f, 1);
            }
            var fillArea = slider.fillRect.parent as RectTransform; CenterTrack(fillArea);
            slider.fillRect.anchorMin = Vector2.zero; slider.fillRect.anchorMax = Vector2.one;
            slider.fillRect.offsetMin = slider.fillRect.offsetMax = Vector2.zero;
            slider.fillRect.GetComponent<Image>().color = Gold;
            var handleArea = (RectTransform)slider.handleRect.parent;
            handleArea.anchorMin = new Vector2(0, .5f); handleArea.anchorMax = new Vector2(1, .5f);
            handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
            slider.handleRect.sizeDelta = new Vector2(16, 24);
            slider.handleRect.GetComponent<Image>().color = new Color(243f / 255, 232f / 255, 206f / 255, 1);
            var sliderColors = slider.colors; sliderColors.normalColor = sliderColors.highlightedColor = sliderColors.selectedColor = Color.white;
            sliderColors.pressedColor = Gold; slider.colors = sliderColors;
            view.mapZoomValueText.transform.SetParent(zoom, false);
            Fixed(view.mapZoomValueText.rectTransform, new Vector2(1, .5f), new Vector2(-58, 0), new Vector2(72, 40));
            TextStyle(view.mapZoomValueText, 24); view.mapZoomValueText.alignment = TextAnchor.MiddleCenter;
            var nav = slider.navigation; nav.mode = Navigation.Mode.Explicit; nav.selectOnUp = view.worldMapButton;
            nav.selectOnLeft = null; nav.selectOnRight = null; slider.navigation = nav;
        }

        private static bool AddMenuArrow(GameMenuView view)
        {
            if (view.mapDestinationsButton.transform.Find("Expand") != null) return false;
            var source = view.inventoryCategoryDropdown.transform.Find("Arrow")?.GetComponent<Image>();
            RectTransform rect;
            if (source != null)
            {
                var arrow = Object.Instantiate(source, view.mapDestinationsButton.transform); arrow.name = "Expand";
                rect = arrow.rectTransform; arrow.color = view.mapDestinationsLabel.color; arrow.raycastTarget = false;
            }
            else
            {
                rect = Rect("Expand", view.mapDestinationsButton.transform);
                var arrow = rect.gameObject.AddComponent<Text>(); arrow.font = view.mapTabLabel.font;
                arrow.text = "v"; arrow.color = view.mapDestinationsLabel.color; TextStyle(arrow, 22);
                arrow.alignment = TextAnchor.MiddleCenter;
            }
            Fixed(rect, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(20, 28));
            view.mapDestinationsLabel.rectTransform.offsetMax = new Vector2(-40, -8);
            return true;
        }

        private static bool FitLocalMap(GameMenuView view)
        {
            var local = view.localMapRoot.transform as RectTransform;
            if (local.parent.name == "Local Map Fit") return false;
            var previous = view.mapPanel.GetComponentsInChildren<AspectRatioFitter>(true).FirstOrDefault();
            var fit = Rect("Local Map Fit", local.parent); Stretch(fit, 0);
            var aspect = fit.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = previous != null ? previous.aspectRatio : 1.6f;
            local.SetParent(fit, false); Stretch(local, 4);
            return true;
        }

        private static void CenterTrack(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0, .5f); rect.anchorMax = new Vector2(1, .5f);
            rect.offsetMin = new Vector2(8, -3); rect.offsetMax = new Vector2(-8, 3);
        }

        private static void BuildDetails(RectTransform canvas, GameMenuView view)
        {
            var panel = Rect("Map Selection", canvas); Box(panel);
            Fixed(panel, Vector2.zero, new Vector2(16, 128), new Vector2(452, 344));
            view.mapSelectionPanel = panel.gameObject.AddComponent<CanvasGroup>();
            var viewport = Rect("Details Viewport", panel); Stretch(viewport, 16); viewport.offsetMax = new Vector2(-60, -16);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Details Content", viewport); TopContent(content); Vertical(content, 0, 12);
            var scroll = panel.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 32;
            MoveText(view.selectedMarkerCategoryText, content, 24);
            MoveText(view.selectedMarkerNameText, content, 32);
            MoveText(view.selectedMarkerDescriptionText, content, 26);
            MoveText(view.mapFastTravelStatusText, content, 26);
            var travel = view.mapFastTravelButton.transform as RectTransform; travel.SetParent(content, false);
            Stretch(travel, 0); Layout(travel, 56);
            TextStyle(view.mapFastTravelButtonLabel, 28);
            view.mapSelectionCloseButton = Button("Close Selection", panel, view, "X", out _);
            Fixed((RectTransform)view.mapSelectionCloseButton.transform, Vector2.one, new Vector2(-8, -8), new Vector2(40, 40));
        }

        private static void BuildDestinations(RectTransform canvas, GameMenuView view)
        {
            var popup = Rect("Destinations Popup", canvas); Stretch(popup, 0);
            view.mapDestinationsPopup = popup.gameObject.AddComponent<CanvasGroup>();
            var backdrop = popup.gameObject.AddComponent<Image>(); backdrop.color = Color.clear;
            view.mapDestinationsBackdropButton = popup.gameObject.AddComponent<Button>();
            view.mapDestinationsBackdropButton.targetGraphic = backdrop;
            view.mapDestinationsBackdropButton.transition = Selectable.Transition.None;
            view.mapDestinationsBackdropButton.navigation = new Navigation { mode = Navigation.Mode.None };
            var panel = Rect("Destination List", popup); Box(panel);
            var blocker = panel.gameObject.AddComponent<Button>(); blocker.targetGraphic = panel.GetComponent<Image>();
            blocker.transition = Selectable.Transition.None; blocker.navigation = new Navigation { mode = Navigation.Mode.None };
            Fixed(panel, Vector2.one, new Vector2(-16, -84), new Vector2(420, 440));
            var title = view.knownLocationsTitleText; title.transform.SetParent(panel, false); TextStyle(title, 26);
            title.alignment = TextAnchor.MiddleLeft;
            Fixed(title.rectTransform, new Vector2(0, 1), new Vector2(16, -12), new Vector2(340, 64));
            view.mapDestinationsCloseButton = Button("Close Destinations", panel, view, "X", out _);
            Fixed((RectTransform)view.mapDestinationsCloseButton.transform, Vector2.one, new Vector2(-8, -8), new Vector2(40, 40));
            var scroll = view.markerListContent.GetComponentInParent<ScrollRect>();
            var list = (RectTransform)scroll.transform; list.SetParent(panel, false); Stretch(list, 12);
            list.offsetMax = new Vector2(-12, -88); scroll.scrollSensitivity = 40;
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var row = view.markerListItemTemplate.gameObject.AddComponent<MapDestinationRow>();
            row.label = view.markerListItemTemplate.GetComponentInChildren<Text>(true); TextStyle(row.label, 28);
            var rowRect = view.markerListItemTemplate.transform as RectTransform; Layout(rowRect, 68);
            row.label.rectTransform.anchorMin = Vector2.zero; row.label.rectTransform.anchorMax = Vector2.one;
            row.label.rectTransform.offsetMin = new Vector2(68, 4); row.label.rectTransform.offsetMax = new Vector2(-12, -4);
            row.label.alignment = TextAnchor.MiddleLeft;
            var icon = Rect("Destination Icon", rowRect); row.icon = icon.gameObject.AddComponent<Image>();
            row.icon.preserveAspect = true; row.icon.raycastTarget = false;
            Fixed(icon, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(44, 44));
        }

        private static void StyleMarker(GameMenuView view)
        {
            var marker = view.worldMapView.markerTemplate;
            var data = new SerializedObject(marker);
            var icon = data.FindProperty("markerImage").objectReferenceValue as Image;
            var selected = data.FindProperty("selectionImage").objectReferenceValue as Image;
            var button = marker.Button;
            var background = marker.GetComponent<Image>();
            if (background == null) background = marker.gameObject.AddComponent<Image>();
            background.sprite = null; background.color = Color.white;
            button.targetGraphic = background; button.colors = view.mapTabButton.colors;
            var colors = button.colors; colors.normalColor = Surface; button.colors = colors;
            if (icon == background)
            {
                icon = Rect("Destination Symbol", marker.transform).gameObject.AddComponent<Image>();
                marker.ConfigureReferences(button, icon, selected, marker.Label);
            }
            var root = marker.transform as RectTransform; root.sizeDelta = new Vector2(52, 52);
            Fixed(icon.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
            icon.preserveAspect = true; icon.raycastTarget = false;
            icon.rectTransform.localRotation = Quaternion.identity;
            Fixed(selected.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 60));
            selected.rectTransform.localRotation = Quaternion.identity;
            selected.sprite = Resources.Load<GameIconCatalog>("UI/GameIconCatalog").Find("map_selection");
            selected.color = new Color(1, 1, 1, 0); selected.raycastTarget = false;
            selected.transform.SetAsLastSibling();
        }

        private static void AddDestinations()
        {
            var data = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath);
            int count = data.Locations.Count;
            data.AddIfMissing(new WorldMapLocation("ft_sa_domu", WorldMapLocationKind.Home, "Sa domu de Mari Ermi", "Sa domu de Mari Ermi",
                "GF01_SA_DOMU_FOUND", "GF03_FAST_TRAVEL_UNLOCKED", new Vector2(.23f, .47f), "Chapter01_SaDomu", "sa_domu_entry"));
            data.AddIfMissing(new WorldMapLocation("ft_atlantis_gate_camp", WorldMapLocationKind.Camp, "Atlantis Camp", "Campo di Atlantide",
                "GF05_GATE_CAMP_OPEN", "GF05_GATE_CAMP_OPEN", new Vector2(.72f, .48f)));
            if (data.Locations.Count != count) EditorUtility.SetDirty(data);
        }

        private static void InstallHomeArrival()
        {
            string before = File.ReadAllText(HomeScene);
            var scene = EditorSceneManager.OpenScene(HomeScene);
            var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SceneArrivalPoint>(true));
            var point = points.Single(value => value.ArrivalId == "sa_domu_entry");
            if (point.GetComponent<WorldMapArrival>() != null) return;
            point.gameObject.AddComponent<WorldMapArrival>().Configure("ft_sa_domu", point);
            EditorSceneManager.SaveScene(scene);
            string after = File.ReadAllText(HomeScene);
            var pattern = new Regex(@"^--- !u!\d+ &(-?\d+)[^\r\n]*\r?\n", RegexOptions.Multiline);
            System.Collections.Generic.Dictionary<string, string> Records(string text)
            {
                var matches = pattern.Matches(text).Cast<Match>().ToArray();
                return matches.Select((m, i) => new { id = m.Groups[1].Value,
                    body = text.Substring(m.Index, (i + 1 < matches.Length ? matches[i + 1].Index : text.Length) - m.Index) })
                    .ToDictionary(value => value.id, value => value.body);
            }
            var old = Records(before); var current = Records(after);
            string guid = Regex.Match(File.ReadAllText("Assets/Scripts/Mapping/WorldMapArrival.cs.meta"), @"guid: (\w+)").Groups[1].Value;
            string added = current.Values.Single(value => value.Contains("guid: " + guid));
            string owner = Regex.Match(added, @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
            string narrowed = pattern.Replace(after, match => match.Value);
            foreach (var pair in old) if (pair.Key != owner && current.ContainsKey(pair.Key)) narrowed = narrowed.Replace(current[pair.Key], pair.Value);
            File.WriteAllText(HomeScene, narrowed, new UTF8Encoding(false)); AssetDatabase.ImportAsset(HomeScene);
        }

        private static void AddTranslations()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu");
            var entries = new[] {
                new[] { "map.destinations", "Destinations", "Destinazioni" }, new[] { "map.discovered_destinations", "Destinations discovered", "Destinazioni scoperte" },
                new[] { "map.no_destinations", "No destinations discovered", "Nessuna destinazione scoperta" },
                new[] { "map.home", "Home", "Casa" }, new[] { "map.camp", "Camp", "Accampamento" },
                new[] { "map.destination_unavailable", "The destination area is not available yet.", "La zona di arrivo non \u00e8 ancora disponibile." },
                new[] { "map.destination.ft_sa_domu", "Sa domu de Mari Ermi", "Sa domu de Mari Ermi" },
                new[] { "map.destination.ft_atlantis_gate_camp", "Atlantis Camp", "Campo di Atlantide" } };
            for (int i = 1; i <= 2; i++)
            {
                var table = collection.GetTable(i == 1 ? "en" : "it") as StringTable;
                foreach (var entry in entries) if (table.GetEntry(entry[0]) == null)
                { table.AddEntry(entry[0], entry[i]); EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData); }
            }
        }

        private static RectTransform Rect(string name, Transform parent)
        { var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect; }
        private static void Stretch(RectTransform rect, float inset)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = Vector2.one * .5f; rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset; }
        private static void Fixed(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static void Box(RectTransform rect)
        { rect.gameObject.AddComponent<Image>().color = Surface; var outline = rect.gameObject.AddComponent<Outline>(); outline.effectColor = Gold; outline.effectDistance = new Vector2(1, -1); }
        private static VerticalLayoutGroup Vertical(RectTransform rect, int padding, float spacing)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.padding = new RectOffset(padding, padding, padding, padding);
            group.spacing = spacing; group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true; group.childForceExpandHeight = false; return group;
        }
        private static void TopContent(RectTransform rect)
        {
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        private static void Layout(RectTransform rect, float height)
        {
            var layout = rect.GetComponent<LayoutElement>(); if (layout == null) layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height; layout.flexibleHeight = 0;
        }
        private static void TextStyle(Text text, int size)
        {
            text.fontSize = size; text.resizeTextForBestFit = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate; text.raycastTarget = false;
        }
        private static void MoveText(Text text, RectTransform parent, int size)
        {
            text.transform.SetParent(parent, false); TextStyle(text, size); text.alignment = TextAnchor.UpperLeft;
            var layout = text.GetComponent<LayoutElement>(); if (layout != null) { layout.minHeight = 0; layout.preferredHeight = -1; layout.flexibleHeight = 0; }
            Stretch(text.rectTransform, 0);
        }
        private static Button Button(string name, Transform parent, GameMenuView view, string value, out Text label)
        {
            var rect = Rect(name, parent); var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.colors = view.mapTabButton.colors;
            var colors = button.colors; colors.normalColor = Surface; button.colors = colors;
            var child = Rect("Label", rect); Stretch(child, value.Length == 1 ? 2 : 8); label = child.gameObject.AddComponent<Text>();
            label.font = view.mapTabLabel.font; label.color = view.mapTabLabel.color; label.text = value; TextStyle(label, 26);
            label.alignment = TextAnchor.MiddleCenter; return button;
        }
    }
}
