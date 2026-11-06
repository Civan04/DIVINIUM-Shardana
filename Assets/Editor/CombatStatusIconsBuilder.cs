using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatStatusIconsBuilder
    {
        public const string Folder = "Assets/Art/UI/Combat/StatusIcons";
        public static readonly string[] Conditions = { "defending", "dodging", "barrier", "charging", "modifier" };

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

        [MenuItem("DIVINIUM/Combat/Install Single Status Badge and Pixel Icons")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var icons = new List<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:StatusDefinition", new[] { "Assets/GameData/Combat/Statuses" }).OrderBy(value => AssetDatabase.GUIDToAssetPath(value)))
            {
                var status = AssetDatabase.LoadAssetAtPath<StatusDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (status.Icon != null) { icons.Add(status.Icon); continue; }
                var sprite = EnsureIcon(status.StatusId, (int)status.Category);
                icons.Add(sprite);
                var data = new SerializedObject(status); data.FindProperty("icon").objectReferenceValue = sprite;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (string id in Conditions) icons.Add(EnsureIcon(id, 2));
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var card = root.GetComponent<CombatView>().combatantCardTemplate;
                if (card.HasStatusBadgeReferences)
                {
                    if (card.AdditionalStatusText.rectTransform.anchorMax.y < .7f)
                    {
                        card.AdditionalStatusText.rectTransform.anchorMax = new Vector2(1, .7f);
                        PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                    }
                    return;
                }
                var data = new SerializedObject(card);
                var name = (Text)data.FindProperty("nameText").objectReferenceValue;
                var level = (Text)data.FindProperty("levelText").objectReferenceValue;
                var header = name.transform.parent;
                header.GetComponent<HorizontalLayoutGroup>().spacing = 4;
                var levelLayout = level.GetComponent<LayoutElement>();
                levelLayout.minWidth = levelLayout.preferredWidth = 56; levelLayout.flexibleWidth = 0;
                level.alignment = TextAnchor.MiddleLeft;
                var slot = new GameObject("Single status slot - after level", typeof(RectTransform), typeof(LayoutElement));
                slot.transform.SetParent(header, false); slot.layer = header.gameObject.layer;
                var layout = slot.GetComponent<LayoutElement>();
                layout.minWidth = layout.preferredWidth = 40; layout.minHeight = layout.preferredHeight = 40;
                layout.flexibleWidth = layout.flexibleHeight = 0;
                var icon = new GameObject("First active status - no cycling", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                icon.transform.SetParent(slot.transform, false); icon.layer = slot.layer;
                var rect = (RectTransform)icon.transform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, .6f); rect.sizeDelta = Vector2.one * 32;
                var image = icon.GetComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
                var count = new GameObject("Additional statuses +N", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                count.transform.SetParent(slot.transform, false); count.layer = slot.layer;
                rect = (RectTransform)count.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(1, .7f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var text = count.GetComponent<Text>(); text.font = level.font; text.fontSize = 18; text.color = DiviniumUiPalette.PrimaryText(card);
                text.alignment = TextAnchor.LowerRight; text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Overflow;
                var shadow = count.AddComponent<Shadow>(); shadow.effectColor = DiviniumUiPalette.Abyss(card); shadow.effectDistance = new Vector2(1, -1);
                data.FindProperty("statusIcon").objectReferenceValue = image;
                data.FindProperty("additionalStatusText").objectReferenceValue = text;
                foreach (string id in Conditions) data.FindProperty(id == "defending" ? "defendingIcon" : id == "dodging" ? "dodgingIcon" : id + "Icon").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/" + id + ".png");
                data.ApplyModifiedPropertiesWithoutUndo(); icon.SetActive(false); count.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "status.details.rounds", "Remaining rounds: {0}", "Round rimanenti: {0}");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "status.details.value", "Effect value: {0}", "Valore effetto: {0}");
            ContactSheet(icons);
        }

        private static Sprite EnsureIcon(string id, int category)
        {
            string path = Folder + "/" + id + ".png";
            if (!File.Exists(path))
            {
                var pixels = new PixelGlyph(category);
                pixels.Draw(id);
                var texture = pixels.Texture();
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaIsTransparency = true;
                importer.isReadable = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings); importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ContactSheet(List<Sprite> icons)
        {
            var texture = new Texture2D(6 * 64, 6 * 64, TextureFormat.RGBA32, false);
            var pixels = Enumerable.Repeat(new Color32(17, 24, 43, 255), texture.width * texture.height).ToArray();
            for (int i = 0; i < icons.Count; i++)
            {
                var icon = icons[i].texture.GetPixels32();
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                    if (icon[y * 32 + x].a > 0)
                        for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++)
                            pixels[((5 - i / 6) * 64 + y * 2 + dy) * texture.width + i % 6 * 64 + x * 2 + dx] = icon[y * 32 + x];
            }
            texture.SetPixels32(pixels); texture.Apply();
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../CombatStatusIcons_Contact.png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        // Integer-grid primitives keep every symbol crisp and independently editable as a PNG.
        private sealed class PixelGlyph
        {
            private readonly Color32[] pixels = new Color32[1024];
            private readonly Color32 ink = new Color32(243, 232, 206, 255);
            private readonly Color32 accent;
            public PixelGlyph(int category) { accent = category == 0 ? new Color32(122, 187, 158, 255) : category == 1 ? new Color32(225, 121, 106, 255) : new Color32(199, 161, 91, 255); }
            private void Dot(int x, int y, Color32 color) { if (x >= 1 && x <= 30 && y >= 1 && y <= 30) pixels[y * 32 + x] = color; }
            private void Rect(int x, int y, int w, int h, Color32 color) { for (int a = x; a < x + w; a++) for (int b = y; b < y + h; b++) Dot(a, b, color); }
            private void Line(int x, int y, int endX, int endY, Color32 color, int thickness = 2)
            {
                int dx = Math.Abs(endX - x), sx = x < endX ? 1 : -1, dy = -Math.Abs(endY - y), sy = y < endY ? 1 : -1, error = dx + dy;
                while (true)
                {
                    Rect(x, y, thickness, thickness, color); if (x == endX && y == endY) break;
                    int twice = 2 * error; if (twice >= dy) { error += dy; x += sx; } if (twice <= dx) { error += dx; y += sy; }
                }
            }
            private void Shield()
            { Line(6, 25, 25, 25, ink); Line(6, 25, 7, 12, ink); Line(25, 25, 24, 12, ink); Line(7, 12, 15, 5, ink); Line(24, 12, 15, 5, ink); }
            private void Plus(int x, int y, Color32 color) { Rect(x - 4, y - 1, 10, 3, color); Rect(x - 1, y - 4, 3, 10, color); }
            private void Arrow(int x, int y, bool up)
            { Line(x, y - 5, x, y + 5, accent); int tip = up ? y + 5 : y - 5; Line(x, tip, x - 4, up ? tip - 4 : tip + 4, accent); Line(x, tip, x + 4, up ? tip - 4 : tip + 4, accent); }
            private void Clock()
            { Line(10, 25, 21, 25, ink); Line(21, 25, 26, 20, ink); Line(26, 20, 26, 10, ink); Line(26, 10, 21, 5, ink); Line(21, 5, 10, 5, ink); Line(10, 5, 5, 10, ink); Line(5, 10, 5, 20, ink); Line(5, 20, 10, 25, ink); Line(15, 15, 15, 23, accent); Line(15, 15, 21, 12, accent); }
            private void Boot(int x, int y)
            { Rect(x, y + 4, 5, 10, ink); Rect(x, y, 10, 5, ink); Rect(x + 2, y + 2, 5, 2, accent); }
            private void Thread()
            { Line(6, 5, 23, 25, ink); Rect(20, 22, 2, 2, accent); Line(7, 21, 5, 16, accent); Line(5, 16, 12, 13, accent); Line(12, 13, 19, 10, accent); Line(19, 10, 26, 15, accent); }
            private void Sword()
            { Line(9, 5, 23, 25, ink, 3); Line(8, 12, 17, 6, accent); Rect(21, 25, 4, 2, ink); }
            private void Person(int x, int y)
            { Rect(x + 2, y + 13, 5, 5, ink); Rect(x, y + 4, 9, 8, ink); Rect(x, y, 3, 5, ink); Rect(x + 6, y, 3, 5, ink); }
            private void Link(int x, int y)
            { Line(x, y, x + 6, y, ink); Line(x, y, x, y + 7, ink); Line(x + 6, y, x + 6, y + 7, ink); Line(x, y + 7, x + 6, y + 7, ink); }
            public void Draw(string id)
            {
                switch (id)
                {
                    case "bleeding": for (int y = 5; y < 25; y++) { int w = y < 13 ? 7 : Math.Max(1, (26 - y) / 2); Rect(15 - w, y, w * 2, 1, accent); } Rect(10, 9, 2, 6, ink); break;
                    case "abyssal_mark": Line(4, 15, 11, 22, ink); Line(11, 22, 20, 22, ink); Line(20, 22, 27, 15, ink); Line(27, 15, 20, 8, ink); Line(20, 8, 11, 8, ink); Line(11, 8, 4, 15, ink); Rect(13, 11, 5, 9, accent); Rect(15, 13, 1, 5, ink); break;
                    case "vigor": Sword(); Arrow(6, 23, true); break;
                    case "weakened": Sword(); Rect(14, 13, 7, 4, new Color32()); Arrow(25, 8, false); break;
                    case "defense_up": Shield(); Arrow(15, 16, true); break;
                    case "fracture": Shield(); Line(18, 25, 12, 17, accent); Line(12, 17, 18, 15, accent); Line(18, 15, 13, 7, accent); break;
                    case "protected": Shield(); Plus(15, 17, accent); break;
                    case "defending": Shield(); Line(10, 20, 20, 20, accent); break;
                    case "barrier": Shield(); Line(3, 28, 28, 28, accent); Line(3, 28, 3, 9, accent); Line(28, 28, 28, 9, accent); break;
                    case "clarity": Line(15, 27, 6, 15, ink); Line(6, 15, 15, 4, ink); Line(15, 4, 25, 15, ink); Line(25, 15, 15, 27, ink); Plus(15, 15, accent); break;
                    case "focus": Line(15, 26, 5, 7, ink); Line(5, 7, 26, 7, ink); Line(26, 7, 15, 26, ink); Rect(13, 12, 5, 5, accent); break;
                    case "exposed": Line(5, 11, 5, 21, ink); Line(5, 21, 11, 21, ink); Line(25, 20, 25, 10, ink); Line(25, 10, 19, 10, ink); Line(8, 15, 23, 15, accent); Line(15, 8, 15, 24, accent); break;
                    case "haste": for (int x = 3; x < 19; x += 8) { Line(x, 6, x + 8, 15, ink); Line(x + 8, 15, x, 24, accent); } break;
                    case "slowed": Clock(); Arrow(27, 5, false); break;
                    case "delay_immunity": Clock(); Plus(24, 24, accent); break;
                    case "bound": Link(5, 7); Link(13, 17); Line(10, 13, 16, 19, accent); Line(5, 5, 24, 27, accent, 1); break;
                    case "immobilized": Boot(9, 8); Rect(5, 5, 22, 3, accent); Rect(5, 5, 3, 9, accent); Rect(24, 5, 3, 9, accent); break;
                    case "concordant_steps": Boot(4, 5); Boot(17, 13); Line(5, 26, 12, 26, accent); break;
                    case "dodging": Boot(12, 5); Line(4, 22, 14, 27, accent); Line(14, 27, 25, 21, accent); Line(25, 21, 26, 25, accent); break;
                    case "thread": Thread(); break;
                    case "unsevered_thread": Thread(); Line(5, 26, 26, 26, accent); Line(5, 26, 5, 9, accent); break;
                    case "stunned": Plus(15, 20, accent); Plus(6, 8, ink); Plus(25, 9, ink); break;
                    case "silenced": Line(6, 18, 25, 18, ink); Line(6, 12, 25, 12, ink); Line(7, 26, 24, 5, accent); break;
                    case "reduced_healing": Plus(15, 15, ink); Line(6, 25, 25, 5, accent); break;
                    case "provoked": Rect(7, 5, 2, 22, ink); Rect(10, 17, 16, 10, accent); Rect(17, 21, 2, 5, ink); Rect(17, 18, 2, 2, ink); break;
                    case "control_resistance": Shield(); Link(11, 13); Rect(11, 16, 8, 2, accent); break;
                    case "off_balance": Line(15, 4, 15, 22, ink); Line(4, 4, 26, 4, ink); Line(5, 21, 25, 13, accent); Line(5, 21, 3, 14, ink); Line(3, 14, 10, 14, ink); Line(25, 13, 22, 6, ink); break;
                    case "countercurrent": for (int y = 7; y <= 23; y += 8) { Line(4, y, 11, y + 3, ink); Line(11, y + 3, 19, y - 2, accent); Line(19, y - 2, 26, y + 1, ink); } break;
                    case "shared_burden": Person(3, 4); Person(20, 4); Line(7, 25, 24, 25, accent); Line(15, 25, 15, 18, accent); break;
                    case "bearer_burden": Person(11, 4); Rect(5, 23, 22, 5, accent); Line(5, 23, 10, 14, ink); Line(26, 23, 20, 14, ink); break;
                    case "burden_anchor": Line(15, 6, 15, 26, ink); Line(9, 21, 22, 21, accent); Line(5, 13, 15, 6, ink); Line(26, 13, 15, 6, ink); Rect(13, 25, 5, 3, accent); break;
                    case "dike_guard": for (int x = 4; x < 28; x += 8) Rect(x, 8, 6, 17, ink); Rect(4, 5, 24, 3, accent); Rect(11, 16, 11, 3, accent); break;
                    case "exhausted": Line(6, 26, 25, 26, ink); Line(6, 5, 25, 5, ink); Line(8, 25, 21, 6, ink); Line(23, 25, 10, 6, ink); Arrow(26, 10, false); break;
                    case "charging": Line(6, 26, 25, 26, ink); Line(6, 5, 25, 5, ink); Line(8, 25, 21, 6, ink); Line(23, 25, 10, 6, ink); Rect(11, 21, 9, 3, accent); Rect(13, 8, 6, 3, accent); break;
                    case "modifier": Arrow(9, 17, true); Arrow(22, 14, false); Line(7, 5, 25, 27, ink, 1); break;
                    default: throw new InvalidOperationException("No approved status glyph: " + id);
                }
            }
            public Texture2D Texture()
            {
                var output = new Color32[1024];
                for (int y = 1; y < 31; y++) for (int x = 1; x < 31; x++) if (pixels[y * 32 + x].a > 0)
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) output[(y + dy) * 32 + x + dx] = new Color32(8, 12, 21, 255);
                for (int i = 0; i < output.Length; i++) if (pixels[i].a > 0) output[i] = pixels[i];
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false); texture.SetPixels32(output); texture.Apply(); return texture;
            }
        }
    }
}
