using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class GameIconsBuilder
    {
        public const string Folder = "Assets/Art/UI/GameIcons";
        public const string CatalogPath = "Assets/Resources/UI/GameIconCatalog.asset";
        public static readonly string[] Symbols = {
            "element_neutral", "element_fire", "element_water", "element_earth", "element_air", "element_philotes", "element_neikos",
            "nature_human", "nature_angelic", "nature_demonic", "nature_human_angelic", "nature_human_demonic", "nature_angelic_demonic",
            "identity_unknown", "structure_artificial",
            "map_shop", "map_inn", "map_npc", "map_quest", "map_exit", "map_landmark", "map_city", "map_home", "map_camp", "map_selection", "experience",
            "ability_vision", "ability_support", "ability_locked"
        };
        public static readonly string[] Objects = {
            "bronze_powder", "clear_infusion", "golden_sip", "linen_bandage", "medicinal_poultice", "memory_fragment", "preserved_breath",
            "purified_salt", "resonant_fragment", "still_water", "taut_cord", "three_villages_preparation", "vein_core", "waking_salts",
            "abyss_scale", "amber_thread", "amber_vial", "bare_stone", "broken_mask", "broken_seal", "bulkhead_stone", "common_cup",
            "current_ring", "drivers_rope", "open_knot", "pit_tooth", "resonant_stone", "salt_crystal", "salt_eye", "unbroken_thread", "white_fragment",
            "bronze", "gf01_inscribed_weight"
        };

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Build(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/UI/Install Game Pixel Icons")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder + "/Symbols"); Directory.CreateDirectory(Folder + "/Objects");
            AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GameIconCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            foreach (string id in Symbols.Concat(Objects))
                if (catalog.AddIfMissing(id, EnsureIcon(id, Symbols.Contains(id) ? 32 : 64))) EditorUtility.SetDirty(catalog);
            var items = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            foreach (var item in items.Items)
            {
                if (item == null || item.Icon != null) continue;
                var sprite = catalog.Find(item.ItemId);
                if (sprite == null) throw new InvalidOperationException("No drawing for item " + item.ItemId);
                AssignItemIcon(item, sprite);
            }
            PatchPrefab("Assets/Prefabs/UI/GameMenuView.prefab", root => {
                var view = root.GetComponent<GameMenuView>();
                if (view.partyIdentityIcons != null) return false;
                view.partyIdentityIcons = IdentityRow(view.partyRoleText, catalog); return true;
            });
            PatchPrefab(CombatCommandHubBuilder.PrefabPath, root => {
                bool changed = false; var view = root.GetComponent<CombatView>();
                if (view.panels.inspectionView.identityIcons == null)
                {
                    view.panels.inspectionView.identityIcons = IdentityRow(view.panels.inspectionView.identity, catalog);
                    changed = true;
                }
                var option = view.optionTemplate;
                var data = new SerializedObject(option);
                if (data.FindProperty("iconImage").objectReferenceValue == null)
                {
                    var image = Image("Item icon - Bag only", option.transform, 32);
                    var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
                    rect.anchoredPosition = new Vector2(30, 0);
                    data.FindProperty("iconImage").objectReferenceValue = image; data.ApplyModifiedPropertiesWithoutUndo();
                    image.gameObject.SetActive(false); changed = true;
                }
                return changed;
            });
            AssetDatabase.SaveAssets();
            ContactSheet(Symbols, catalog, "GameIcons_Symbols.png", 6);
            ContactSheet(Objects, catalog, "GameIcons_Objects.png", 6);
            Debug.Log("Game icons installed: " + catalog.Count + "; existing PNGs, custom references and gameplay rules preserved.");
        }

        public static string IconPath(string id) => Folder + (Symbols.Contains(id) ? "/Symbols/" : "/Objects/") + id + ".png";

        private static void AssignItemIcon(ItemDefinition item, Sprite sprite)
        {
            string path = AssetDatabase.GetAssetPath(item), original = File.ReadAllText(path);
            var field = new Regex(@"^  icon: \{[^\r\n]+\}", RegexOptions.Multiline);
            if (field.Matches(original).Count != 1 ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long fileId))
                throw new InvalidOperationException("Cannot preserve the serialized item while assigning its icon: " + path);
            var data = new SerializedObject(item); data.FindProperty("icon").objectReferenceValue = sprite;
            data.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(item);
            // Unity also writes newly introduced default fields. Preserve the author's
            // exact item data and formatting, changing only this known native reference.
            string reference = "  icon: {fileID: " + fileId + ", guid: " + guid + ", type: 3}";
            File.WriteAllText(path, field.Replace(original, reference, 1), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        internal static Sprite EnsureIcon(string id, int size)
        {
            string path = IconPath(id);
            if (!File.Exists(path))
            {
                var texture = GameIconPixels.Draw(id, size);
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size; importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.isReadable = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException("Existing icon must import as Sprite: " + path);
        }

        private static void PatchPrefab(string path, Func<GameObject, bool> patch)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { if (patch(root)) PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static CombatIdentityIconView IdentityRow(Text label, GameIconCatalog catalog)
        {
            var original = label.rectTransform;
            var node = new GameObject("Identity icons and accessible label", typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            node.layer = label.gameObject.layer;
            var rect = (RectTransform)node.transform; rect.SetParent(original.parent, false); rect.SetSiblingIndex(original.GetSiblingIndex());
            rect.anchorMin = original.anchorMin; rect.anchorMax = original.anchorMax; rect.pivot = original.pivot;
            rect.sizeDelta = original.sizeDelta; rect.anchoredPosition = original.anchoredPosition;
            rect.localRotation = original.localRotation; rect.localScale = original.localScale;
            var source = label.GetComponent<LayoutElement>(); var layout = node.GetComponent<LayoutElement>();
            if (source != null)
            {
                layout.minHeight = source.minHeight; layout.preferredHeight = source.preferredHeight;
                layout.flexibleHeight = source.flexibleHeight; layout.flexibleWidth = source.flexibleWidth;
            }
            else { layout.minHeight = layout.preferredHeight = Mathf.Max(32, original.rect.height); }
            var horizontal = node.GetComponent<HorizontalLayoutGroup>(); horizontal.childAlignment = TextAnchor.MiddleLeft;
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = false; horizontal.spacing = 6;
            var nature = Image("Nature - respects revealed knowledge", rect, 28);
            var element = Image("Element - unknown is not neutral", rect, 28);
            nature.gameObject.SetActive(false); element.gameObject.SetActive(false);
            original.SetParent(rect, false);
            var textLayout = source != null ? source : label.gameObject.AddComponent<LayoutElement>();
            textLayout.minWidth = 0; textLayout.preferredWidth = 0; textLayout.flexibleWidth = 1;
            var result = node.AddComponent<CombatIdentityIconView>(); result.Configure(catalog, nature, element);
            return result;
        }

        private static Image Image(string name, Transform parent, int size)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            node.layer = parent.gameObject.layer; node.transform.SetParent(parent, false);
            var image = node.GetComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true; image.color = Color.white;
            image.rectTransform.sizeDelta = Vector2.one * size;
            var layout = node.GetComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = layout.minHeight = layout.preferredHeight = size;
            layout.flexibleWidth = layout.flexibleHeight = 0;
            return image;
        }

        private static void ContactSheet(string[] ids, GameIconCatalog catalog, string filename, int columns)
        {
            int cell = 96, rows = (ids.Length + columns - 1) / columns;
            var texture = new Texture2D(columns * cell, rows * cell, TextureFormat.RGBA32, false);
            var output = Enumerable.Repeat(new Color32(17, 24, 43, 255), texture.width * texture.height).ToArray();
            for (int i = 0; i < ids.Length; i++)
            {
                var source = catalog.Find(ids[i]).texture; var pixels = source.GetPixels32(); int scale = source.width == 32 ? 2 : 1;
                int left = i % columns * cell + 16, bottom = (rows - 1 - i / columns) * cell + 16;
                for (int y = 0; y < source.height; y++) for (int x = 0; x < source.width; x++)
                    if (pixels[y * source.width + x].a != 0)
                        for (int dy = 0; dy < scale; dy++) for (int dx = 0; dx < scale; dx++)
                            output[(bottom + y * scale + dy) * texture.width + left + x * scale + dx] = pixels[y * source.width + x];
            }
            texture.SetPixels32(output); texture.Apply();
            string previewFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/GameIcons"));
            Directory.CreateDirectory(previewFolder);
            File.WriteAllBytes(Path.Combine(previewFolder, filename), texture.EncodeToPNG()); Object.DestroyImmediate(texture);
        }
    }
}
