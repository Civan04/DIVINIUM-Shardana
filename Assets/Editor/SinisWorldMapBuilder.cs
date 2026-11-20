using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class SinisWorldMapBuilder
    {
        public const string ArtFolder = "Assets/Art/UI/WorldMap/";
        private const string Manifest = "Docs/Design/Cartografia/Sinis_Localita_Percorsi.json";
        [Serializable] private sealed class Cartography { public Place[] locations; public float[] bounds; }
        [Serializable] private sealed class Place { public string id; public string name; public float lon; public float lat; }

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Map/Apply Approved Sinis Cartography")]
        public static void Apply()
        {
            var source = JsonUtility.FromJson<Cartography>(File.ReadAllText(Manifest));
            if (source.locations.Length != 9 || source.bounds.Length != 4) throw new InvalidDataException("Incomplete Sinis manifest.");
            Vector2 Geo(float longitude, float latitude) => new Vector2(
                Mathf.InverseLerp(source.bounds[0], source.bounds[2], longitude),
                Mathf.InverseLerp(source.bounds[1], source.bounds[3], latitude));
            Vector2 Position(string id)
            {
                var place = source.locations.Single(value => value.id == id);
                return Geo(place.lon, place.lat);
            }
            Sprite LoadIcon(string name) => Import(ArtFolder + name + "MapMarker.png");
            Sprite inn = LoadIcon("Inn"), home = LoadIcon("Home"), angelic = LoadIcon("Atlantis"), demonic = LoadIcon("Demonic");
            var definition = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>(WorldMapBuilder.DataPath);
            if (definition == null) throw new InvalidOperationException("Install the existing world map first.");
            foreach (string id in new[] { "sarchittu", "campo_entroterra", "agartha", "malu_entu", "atlantide" })
            {
                var place = source.locations.Single(value => value.id == id);
                string flag = id == "atlantide" ? GameProgressFlags.PactActive : "world.location." + id + ".revealed";
                definition.AddIfMissing(new WorldMapLocation(id, WorldMapLocationKind.Landmark, place.name, place.name, flag, "", Position(id)));
                AddTranslation("map.destination." + id, place.name, place.name);
            }
            foreach (var location in definition.Locations)
            {
                if (location.Id == "ft_atlantis_gate_camp")
                {
                    // A provisional icon near Atlantis, not a new playable C5 arrival.
                    location.ConfigureMapPresentation(Position("atlantide") + new Vector2(.0225f, -.0125f), null);
                    continue;
                }
                var place = source.locations.Single(value => value.id == location.Id);
                bool isSpecial = place.id == "atlantide" || place.id == "agartha" || place.id == "malu_entu";
                var icon = place.id == "atlantide" ? angelic : place.id == "agartha" || place.id == "malu_entu" ? demonic :
                    place.id == "ft_sa_domu" || place.id == "campo_entroterra" ? home : inn;
                location.ConfigureMapPresentation(Position(place.id), icon, isSpecial ? 52 : 40);
            }
            definition.Configure(Import(WorldMapBuilder.ArtPath), definition.Locations);
            MapAreaDefinition Area(string suffix) => AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(
                "Assets/Mapping/Story/Chapter01/MapArea_Chapter01_" + suffix + ".asset");
            Rect Region(Vector2 center, float width, float height) => new Rect(center - new Vector2(width, height) * .5f, new Vector2(width, height));
            var segments = new List<WorldMapPositionSegment>();
            void Segment(float x1, float z1, float x2, float z2, Vector2 start, Vector2 end) =>
                segments.Add(new WorldMapPositionSegment(new Vector2(x1, z1), new Vector2(x2, z2), start, end));
            Vector2 atlantis = Position("atlantide"), house = Position("ft_sa_domu");
            Vector2 dam = Geo(8.445f, 39.966f), exterior = Geo(8.419f, 39.965f);
            Vector2 crossroads = Geo(8.409f, 39.956f), fork = house + new Vector2(.003f, 0);
            Segment(0, -21, 0, 22, atlantis, dam);
            Segment(0, 22, 0, 37, dam, exterior);
            Segment(0, 37, 0, 46, exterior, crossroads);
            Segment(0, 46, -18, 46, crossroads, fork);
            Segment(-18, 46, -38, 46, fork, house);
            Segment(-18, 46, -18, 58, fork, Geo(8.416f, 39.978f));
            Segment(0, 46, 10, 46, crossroads, Geo(8.410f, 39.943f));
            var ownedAreas = new[] { Area("Cells"), Area("Arena"), Area("Veins"), Area("SaDomu") };
            var additionalPlacements = definition.AreaPlacements.Where(value => !ownedAreas.Contains(value.Area)).ToArray();
            definition.ConfigureAreaPlacements(new[] {
                new WorldMapAreaPlacement(Area("Cells"), Region(atlantis, .004f, .004f)),
                new WorldMapAreaPlacement(Area("Arena"), Region(atlantis, .006f, .006f), "atlantide"),
                new WorldMapAreaPlacement(Area("Veins"), segments),
                new WorldMapAreaPlacement(Area("SaDomu"), Region(house, .003f, .003f)) }.Concat(additionalPlacements));
            EditorUtility.SetDirty(definition);
            AddTranslation("map.landmark", "Location", "Localit\u00e0");
            AddPlayerMarker();
            AssetDatabase.SaveAssets();
            WorldMapRouteValidator.Validate(definition);
            Debug.Log("SINIS MAP INSTALLED: clean artwork, gated landmarks, original travel routes retained, four calibrated C1 areas.");
        }

        private static Sprite Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void AddPlayerMarker()
        {
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                var map = view.worldMapView;
                if (map.playerMarker == null)
                {
                    var marker = UnityEngine.Object.Instantiate(view.fullMapView.PlayerMarker, map.artwork.transform);
                    marker.name = "World Player Marker";
                    var heading = marker.Find("Heading");
                    if (heading != null) UnityEngine.Object.DestroyImmediate(heading.gameObject);
                    foreach (var image in marker.GetComponentsInChildren<Image>(true))
                    {
                        image.color = new Color(243f / 255, 232f / 255, 206f / 255, 1);
                        image.raycastTarget = false;
                        var outline = image.gameObject.AddComponent<Outline>();
                        outline.effectColor = new Color(17f / 255, 24f / 255, 43f / 255, 1);
                        outline.effectDistance = new Vector2(2, -2);
                    }
                    map.playerMarker = marker; marker.gameObject.SetActive(false);
                }
                var background = map.markerTemplate.GetComponent<Image>();
                ((RectTransform)map.markerTemplate.transform).pivot = Vector2.one * .5f;
                background.sprite = Resources.Load<GameIconCatalog>("UI/GameIconCatalog").Find("map_selection");
                var colors = map.markerTemplate.Button.colors;
                colors.normalColor = Color.clear;
                map.markerTemplate.Button.colors = colors;
                var credit = map.transform.Find("Geographic Attribution");
                if (credit != null) UnityEngine.Object.DestroyImmediate(credit.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddTranslation(string key, string english, string italian)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu");
            foreach (string language in new[] { "en", "it" })
            {
                var table = (StringTable)collection.GetTable(language);
                string value = language == "it" ? italian : english;
                var entry = table.GetEntry(key);
                if (entry != null && entry.LocalizedValue == value) continue;
                table.AddEntry(key, value); EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData);
            }
        }
    }
}
