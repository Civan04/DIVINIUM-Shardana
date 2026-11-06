using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Mapping;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Explicit, targeted migration; never rebuilds an interface or its bindings.
    public static class MapPreludePanelsBuilder
    {
        public static readonly string[] UiPrefabs = {
            "Assets/Prefabs/UI/SettingsMenuView.prefab", "Assets/Prefabs/UI/GameMenuView.prefab",
            "Assets/Prefabs/UI/CombatView.prefab", "Assets/Prefabs/UI/DialogueSystem.prefab",
            "Assets/Prefabs/UI/GameOverView.prefab", "Assets/Prefabs/UI/ShopView.prefab",
            "Assets/Prefabs/UI/CellsOpeningView.prefab", "Assets/Resources/UI/CheatConsole.prefab",
            "Assets/Resources/UI/LoadingScreen.prefab", "Assets/Resources/UI/NarrativeSlideshow.prefab",
            "Assets/Prefabs/Gameplay/WorldEnvironment.prefab",
            "Assets/Prefabs/UI/MainMenuView.prefab", "Assets/Prefabs/UI/PauseMenuView.prefab"
        };
        [MenuItem("DIVINIUM/UI/Install Dialogue-Inspired Panels And Map Sight")]
        public static void Apply()
        {
            foreach (string path in UiPrefabs)
                PatchPrefab(path, root => StylePanels(root));
            string gatePath = AssetDatabase.FindAssets("CellsGate2 t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath).Single();
            PatchPrefab(gatePath, root => {
                if (root.GetComponent<MapSightSurface>() != null) return false;
                root.AddComponent<MapSightSurface>(); return true;
            });
            PatchPrefab("Assets/Prefabs/UI/CombatView.prefab", root => {
                var data = new SerializedObject(root.GetComponent<CombatView>().presentationPlayer);
                var duration = data.FindProperty("openingDuration");
                // Preserve later Inspector tuning; migrate the previous fast default only.
                if (duration.floatValue >= .6f) return false;
                duration.floatValue = .65f;
                data.FindProperty("coveredHoldDuration").floatValue = .22f;
                return data.ApplyModifiedPropertiesWithoutUndo();
            });
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    string before = File.ReadAllText(path);
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    bool changed = false;
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        // Scene-owned UI and existing prefab overrides also need coverage.
                        foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                            changed |= StylePanels(canvas.gameObject);
                    }
                    if (changed)
                    {
                        EditorSceneManager.SaveScene(scene);
                        string narrowed = PreserveNonUiSceneRecords(before, File.ReadAllText(path));
                        File.WriteAllText(path, narrowed, new UTF8Encoding(false));
                        AssetDatabase.ImportAsset(path);
                    }
                }
            }
            finally
            {
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Map sight, paced battle handoff and dialogue-inspired surfaces installed; layout and bindings preserved.");
        }

        private static void PatchPrefab(string path, Func<GameObject, bool> patch)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { if (patch(root)) PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static string PreserveNonUiSceneRecords(string before, string after)
        {
            return MergeSceneRecords(before, after, (id, type, original) =>
                type == "1" || type == "224" || type == "1001" ||
                type == "114" && original.Contains("guid: fe87c0e1cc204ed48ad3b37840f39efc"));
        }

        public static string PreserveSceneRecords(string before, string after, ISet<long> editableRecords)
        {
            if (editableRecords == null) throw new ArgumentNullException(nameof(editableRecords));
            return MergeSceneRecords(before, after, (id, type, original) =>
                editableRecords.Contains(long.Parse(id, System.Globalization.CultureInfo.InvariantCulture)));
        }

        private static string MergeSceneRecords(string before, string after, Func<string, string, string, bool> canChange)
        {
            // Unity's serializer runs OnValidate for unrelated gameplay data too. Merge whole
            // serialized records, never individual YAML values, so those records remain verbatim.
            var header = new Regex(@"^--- !u!(\d+) &(-?\d+)[^\r\n]*\r?\n", RegexOptions.Multiline);
            if (!header.IsMatch(before) || !header.IsMatch(after))
                throw new InvalidOperationException("UI migration requires text-serialized Unity scenes.");
            Dictionary<string, string> Records(string text)
            {
                var matches = header.Matches(text).Cast<Match>().ToArray();
                return matches.Select((match, i) => new { id = match.Groups[2].Value,
                    body = text.Substring(match.Index, (i + 1 < matches.Length ? matches[i + 1].Index : text.Length) - match.Index) })
                    .ToDictionary(value => value.id, value => value.body);
            }
            var old = Records(before);
            var current = Records(after);
            if (old.Keys.Any(id => !current.ContainsKey(id)))
                throw new InvalidOperationException("UI migration unexpectedly removed an existing scene record.");
            var output = new StringBuilder(after.Substring(0, header.Match(after).Index));
            foreach (var match in header.Matches(after).Cast<Match>())
            {
                string id = match.Groups[2].Value;
                string type = match.Groups[1].Value;
                string body = current[id];
                if (old.TryGetValue(id, out string original) && !canChange(id, type, original))
                    body = original;
                output.Append(body);
            }
            return output.ToString();
        }

        public static bool StylePanels(GameObject root)
        {
            bool changed = false;
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (!IsSurface(image)) continue;
                Color desired = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(image), Mathf.Max(.94f, image.color.a));
                if (image.color != desired) { image.color = desired; EditorUtility.SetDirty(image); changed = true; }
                if (!NeedsFrame(image) || image.transform.Find("Dialogue Frame") != null) continue;
                var frame = CellsPresentationBuilder.Border(image);
                var layout = frame.GetComponent<LayoutElement>() ?? frame.AddComponent<LayoutElement>();
                layout.ignoreLayout = true;
                changed = true;
            }
            return changed;
        }

        private static bool IsSurface(Image image)
        {
            Color c = image.color;
            string name = image.name.ToLowerInvariant();
            if (c.a < .4f || image.GetComponentInParent<Selectable>(true) != null) return false;
            // Some scene-owned HUD plates still have the older neutral/brown tint.
            bool hud = name == "interaction prompt" || name == "interaction message" || name == "prompt" || name == "message" ||
                name == "status" && image.transform.parent != null && image.transform.parent.name == "Map Status Stack";
            if (hud) return true;
            if (image.sprite != null || c.r > .22f || c.g > .28f || c.b > .38f || c.b <= c.r * 1.2f) return false;
            if (new[] { "curtain", "shade", "veil", "shield", "vignette", "portrait", "icon", "glyph", "progress", "fill", "marker", "accent", "border" }
                .Any(name.Contains)) return false;
            return true;
        }

        private static bool NeedsFrame(Image image)
        {
            string name = image.name.ToLowerInvariant();
            bool panel = name.EndsWith("frame") || name == "panel" || name == "minimap" || name == "status" ||
                name == "result" || name.Contains("sliding panel") || name == "target selection - minimal prompt";
            if (!panel || name.Contains("help")) return false;
            // Full-screen sections remain unframed; only windows/tools get the box treatment.
            var rect = image.rectTransform;
            if (rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one &&
                rect.offsetMin == Vector2.zero && rect.offsetMax == Vector2.zero) return false;
            for (Transform parent = rect.parent; parent != null; parent = parent.parent)
                if (parent.Find("Dialogue Frame") != null) return false;
            return true;
        }
    }
}
