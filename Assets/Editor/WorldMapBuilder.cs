using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class WorldMapBuilder
    {
        public const string DataPath = "Assets/Mapping/WorldMap.asset";
        public const string ArtPath = "Assets/Art/UI/WorldMap/DiviniumShardanaWorld.png";
        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                Build(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Map/Install World Map View")]
        public static void Build()
        {
            AddTranslations();
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var definition = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(DataPath);
            if (definition == null)
            {
                var cities = AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset");
                definition = ScriptableObject.CreateInstance<WorldMapDefinition>();
                definition.Configure(AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath), new[] {
                    new WorldMapLocation(cities.Find("salinas"), new Vector2(.29f, .72f)),
                    new WorldMapLocation(cities.Find("maimoni"), new Vector2(.28f, .22f)),
                    new WorldMapLocation(cities.Find("donigala"), new Vector2(.88f, .16f)) });
                AssetDatabase.CreateAsset(definition, DataPath);
            }
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                if (view.worldMapView != null)
                {
                    if (view.localMapRoot == null)
                    {
                        view.localMapRoot = view.fullMapView.GetComponent<CanvasGroup>();
                        if (view.localMapRoot == null) view.localMapRoot = view.fullMapView.gameObject.AddComponent<CanvasGroup>();
                        PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
                    }
                    if (ConfigureNavigation(view)) PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
                    return;
                }
                var local = (RectTransform)view.fullMapView.transform;
                Debug.Log("World map layout: " + local.name + " parent=" + local.parent.name +
                    " anchors=" + local.anchorMin + "/" + local.anchorMax + " offsets=" + local.offsetMin + "/" + local.offsetMax);
                var modes = Rect("Map Modes", local.parent);
                modes.anchorMin = new Vector2(local.anchorMin.x, 1); modes.anchorMax = new Vector2(local.anchorMax.x, 1);
                modes.offsetMin = new Vector2(local.offsetMin.x, local.offsetMax.y - 60);
                modes.offsetMax = new Vector2(local.offsetMax.x, local.offsetMax.y);
                var layout = modes.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 12; layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = true;
                view.localMapButton = ModeButton("Zone", modes, view, out view.localMapLabel);
                view.worldMapButton = ModeButton("World", modes, view, out view.worldMapLabel);
                ConfigureNavigation(view);
                local.offsetMax -= new Vector2(0, 72);
                view.localMapRoot = local.gameObject.GetComponent<CanvasGroup>();
                if (view.localMapRoot == null) view.localMapRoot = local.gameObject.AddComponent<CanvasGroup>();
                var world = Rect("World Map", local.parent);
                world.anchorMin = local.anchorMin; world.anchorMax = local.anchorMax;
                world.offsetMin = local.offsetMin; world.offsetMax = local.offsetMax;
                view.worldMapRoot = world.gameObject.AddComponent<CanvasGroup>();
                var background = world.gameObject.AddComponent<Image>(); background.color = new Color(.025f, .035f, .05f, 1);
                world.gameObject.AddComponent<RectMask2D>();
                var content = Rect("Artwork", world); content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, .5f);
                var image = content.gameObject.AddComponent<Image>(); image.sprite = definition.Artwork;
                var scroll = world.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = world; scroll.content = content; scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.inertia = false; scroll.scrollSensitivity = 0;
                var map = world.gameObject.AddComponent<WorldMapView>();
                map.definition = definition; map.scroll = scroll; map.artwork = image;
                var template = UnityEngine.Object.Instantiate(view.fullMapView.MarkerTemplate, content);
                template.name = "World Marker Template"; template.gameObject.SetActive(false);
                map.markerTemplate = template; view.worldMapView = map;
                PanelTransitionCoordinator.SetVisibleImmediate(view.worldMapRoot, false);
                PanelTransitionCoordinator.SetVisibleImmediate(view.localMapRoot, true);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets(); }
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }

        private static bool ConfigureNavigation(GameMenuView view)
        {
            bool changed = false;
            foreach (var button in new[] { view.localMapButton, view.worldMapButton })
            {
                var nav = button.navigation;
                var left = button == view.worldMapButton ? view.localMapButton : null;
                var right = button == view.localMapButton ? view.worldMapButton : null;
                Selectable down = button == view.worldMapButton && view.mapDestinationsButton != null ? view.mapDestinationsButton : view.mapZoomSlider;
                if (nav.mode == Navigation.Mode.Explicit && nav.selectOnLeft == left && nav.selectOnRight == right &&
                    nav.selectOnUp == view.mapTabButton && nav.selectOnDown == down) continue;
                button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                    selectOnUp = view.mapTabButton, selectOnDown = down }; changed = true;
            }
            return changed;
        }

        private static void AddTranslations()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu");
            var entries = new[] {
                new[] { "map.zone", "Zone", "Zona" }, new[] { "map.world", "World", "Mondo" },
                new[] { "map.inns", "Inns discovered", "Locande scoperte" }, new[] { "map.inn", "Inn", "Locanda" },
                new[] { "map.no_inns", "No inns discovered", "Nessuna locanda scoperta" },
                new[] { "map.arrival_unavailable", "The inn's destination area is not available yet.", "La zona di arrivo della locanda non \u00e8 ancora disponibile." },
                new[] { "map.inn_travel", "Fast travel leads to previously visited inns, when permitted by the story.", "Il viaggio rapido conduce alle locande gi\u00e0 visitate, quando la storia lo consente." },
                new[] { "map.story_blocked", "Travel is not permitted at this point in the story.", "La storia non consente di viaggiare in questo momento." } };
            for (int i = 1; i <= 2; i++)
            {
                var table = collection.GetTable(i == 1 ? "en" : "it") as StringTable;
                foreach (var entry in entries)
                    if (table.GetEntry(entry[0]) == null)
                    { table.AddEntry(entry[0], entry[i]); EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData); }
            }
        }

        private static Button ModeButton(string name, Transform parent, GameMenuView view, out Text label)
        {
            var rect = Rect(name, parent); var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.colors = view.mapTabButton.colors;
            var text = Rect("Label", rect); text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one;
            text.offsetMin = new Vector2(12, 4); text.offsetMax = new Vector2(-12, -4);
            label = text.gameObject.AddComponent<Text>(); label.font = view.mapTabLabel.font;
            label.fontSize = 26; label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = 26;
            label.alignment = TextAnchor.MiddleCenter; label.color = view.mapTabLabel.color;
            label.raycastTarget = false; label.text = name;
            rect.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            return button;
        }
    }
}
