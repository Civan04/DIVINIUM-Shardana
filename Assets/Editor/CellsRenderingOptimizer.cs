using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class CellsRenderingOptimizer
    {
        public const int FixtureShadowResolution = 128;

        public static void ConfigureFixture(Light light)
        {
            if (light.type != LightType.Point) return;
            light.type = LightType.Spot;
            light.spotAngle = 110;
            light.innerSpotAngle = 70;
            light.transform.localRotation = Quaternion.Euler(50, 180, 0);
            // URP's Custom inspector stores a pixel count in this native field, not the built-in enum tier.
            var lightSettings = new SerializedObject(light);
            lightSettings.FindProperty("m_Shadows.m_Resolution").intValue = FixtureShadowResolution;
            lightSettings.ApplyModifiedPropertiesWithoutUndo();
            var data = light.GetUniversalAdditionalLightData();
            var serialized = new SerializedObject(data);
            serialized.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue =
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            data.softShadowQuality = SoftShadowQuality.Low;
        }

        public static void ConfigureUnlitSprite(SpriteRenderer renderer)
        {
            if (renderer.sharedMaterial == null) return;
            string shader = renderer.sharedMaterial.shader.name;
            if (shader != "Sprites/Default" && shader != "Universal Render Pipeline/2D/Sprite-Unlit-Default") return;
            if (renderer.lightProbeUsage == LightProbeUsage.Off && renderer.reflectionProbeUsage == ReflectionProbeUsage.Off) return;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        public static void EnsureIndirectFill(Transform layout)
        {
            if (layout.Find("Cell Indirect Fill") != null) return;
            var node = new GameObject("Cell Indirect Fill"); node.transform.SetParent(layout, false);
            node.transform.localPosition = new Vector3(0, 1.9f, -4.35f);
            var light = node.AddComponent<Light>(); light.type = LightType.Point;
            light.color = new Color(.79f, .87f, .79f); light.intensity = 4; light.range = 4.5f;
            light.shadows = LightShadows.None;
        }

        [MenuItem("DIVINIUM/Art/Optimize Cells Rendering")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before optimizing Cells.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            string path = ChapterOneCellsArtBuilder.ScenePath;
            string before = File.ReadAllText(path);
            try
            {
                var scene = EditorSceneManager.OpenScene(path);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var layout = nodes.Single(t => t.name == ChapterOneCellsLayoutBuilder.LayoutName);
                string snapshot = Snapshot(nodes);
                var fixtures = layout.GetComponentsInChildren<Light>(true).Where(l => l.name == "Fixture Light").ToArray();
                if (fixtures.Length != 4) throw new InvalidOperationException("Expected the four known Cells fixtures; refusing to replace custom lighting.");
                bool converting = fixtures.Any(l => l.type == LightType.Point);
                foreach (var light in fixtures) ConfigureFixture(light);
                if (converting) EnsureIndirectFill(layout);
                var fill = nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Directional && l.transform.parent == null).ToArray();
                if (fill.Length == 1) fill[0].shadows = LightShadows.None;
                foreach (var renderer in nodes.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null))
                {
                    ConfigureUnlitSprite(renderer);
                }
                if (snapshot == Snapshot(nodes)) { Debug.Log("Cells rendering already optimized; preserving custom fixture settings."); return; }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save optimized Cells.");
                PreserveLogic(path, before, new HashSet<string>(fixtures.Select(l =>
                    GlobalObjectId.GetGlobalObjectIdSlow(l.GetComponent<UniversalAdditionalLightData>()).targetObjectId.ToString())));
                Debug.Log("CELLS RENDERING OPTIMIZED: four spotlight shadow faces, no indoor sun cascades, unlit actor probes disabled.");
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static string Snapshot(Transform[] nodes) => string.Join("\n", nodes.SelectMany(t => t.GetComponents<Component>())
            .Where(c => c is Light || c is SpriteRenderer || c is Transform || c is UniversalAdditionalLightData)
            .Select(c => c.GetInstanceID() + ":" + EditorJsonUtility.ToJson(c)));

        private static void PreserveLogic(string path, string before, HashSet<string> edited)
        {
            var records = new Regex(@"^--- !u!(?<type>\d+) &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var original = records.Matches(before).Cast<Match>().Where(m => m.Groups["type"].Value == "114")
                .ToDictionary(m => m.Groups["id"].Value, m => m.Value);
            string saved = records.Replace(File.ReadAllText(path), m =>
                !edited.Contains(m.Groups["id"].Value) && original.TryGetValue(m.Groups["id"].Value, out string old) ? old : m.Value);
            File.WriteAllText(path, saved, new UTF8Encoding(false));
        }

        public static void RunFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
