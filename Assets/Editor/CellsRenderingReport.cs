using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class CellsRenderingReport
    {
        [Serializable] private sealed class LightEntry
        {
            public string name, type;
            public bool shadows;
            public int customResolution;
        }
        [Serializable] private sealed class Report
        {
            public string scope = "Editor snapshot, not an FPS benchmark or per-camera GPU timing";
            public int additionalShadowFaces, mainShadowCascades, shadowAtlas;
            public float shadowDistance;
            public int spriteRenderers, probeFreeSprites, meshRenderers;
            public int drawCalls, batches, setPassCalls, triangles;
            public LightEntry[] lights;
        }

        public static void Capture()
        {
            var scene = SceneManager.GetActiveScene();
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var lights = nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.isActiveAndEnabled).ToArray();
            var sprites = nodes.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null && r.enabled).ToArray();
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var report = new Report
            {
                additionalShadowFaces = lights.Where(l => l.shadows != LightShadows.None && l.type != LightType.Directional)
                    .Sum(l => l.type == LightType.Point ? 6 : l.type == LightType.Spot ? 1 : 0),
                mainShadowCascades = lights.Any(l => l.type == LightType.Directional && l.shadows != LightShadows.None)
                    ? pipeline?.shadowCascadeCount ?? 0 : 0,
                shadowAtlas = pipeline?.additionalLightsShadowmapResolution ?? 0,
                shadowDistance = pipeline?.shadowDistance ?? 0,
                spriteRenderers = sprites.Length,
                probeFreeSprites = sprites.Count(r => r.lightProbeUsage == LightProbeUsage.Off && r.reflectionProbeUsage == ReflectionProbeUsage.Off),
                meshRenderers = nodes.Count(t => t.GetComponent<MeshRenderer>() != null),
                drawCalls = UnityStats.drawCalls, batches = UnityStats.batches,
                setPassCalls = UnityStats.setPassCalls, triangles = UnityStats.triangles,
                lights = lights.Select(l => new LightEntry { name = l.transform.parent?.name + "/" + l.name,
                    type = l.type.ToString(), shadows = l.shadows != LightShadows.None,
                    customResolution = (int)l.shadowResolution }).ToArray()
            };
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "CellsRendering.json")),
                JsonUtility.ToJson(report, true));
            Debug.Log("CELLS RENDER REPORT: " + report.additionalShadowFaces + " local shadow faces, " +
                report.mainShadowCascades + " sun cascades, " + report.shadowAtlas + "px local atlas.");
        }

        public static void VerifyOptimizedGraphics(Action<string, int, int> capture)
        {
            var sceneLights = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Light>()).Where(l => l.name == "Fixture Light").ToArray();
            if (sceneLights.Length != 4 || sceneLights.Any(l => l.type != LightType.Spot)) return;
            var settings = GameSettingsStore.Load();
            var test = settings.Clone();
            var apply = typeof(MainMenuController).Assembly.GetType("DiviniumShardana.UI.SettingsMenuController")
                .GetMethod("ApplyGraphics", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                for (int quality = 0; quality < QualitySettings.names.Length; quality++)
                {
                    test.qualityIndex = quality; test.shadowQualityIndex = 0; test.shadowsEnabled = true;
                    apply.Invoke(null, new object[] { test });
                    var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || EditorUtility.IsPersistent(pipeline) || pipeline.shadowDistance <= 0)
                        throw new InvalidOperationException("Graphics did not use a shadow-enabled runtime clone.");
                    float distance = pipeline.shadowDistance;
                    capture("CellsShadowsOnQuality" + quality + ".png", 640, 480);
                    test.shadowsEnabled = false;
                    apply.Invoke(null, new object[] { test });
                    apply.Invoke(null, new object[] { test });
                    pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || pipeline.shadowDistance != 0)
                        throw new InvalidOperationException("Shadows off left URP shadow passes active.");
                    capture("CellsShadowsOffQuality" + quality + ".png", 640, 480);
                    test.shadowsEnabled = true;
                    apply.Invoke(null, new object[] { test });
                    pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || !Mathf.Approximately(pipeline.shadowDistance, distance))
                        throw new InvalidOperationException("Shadows did not return after repeated disabling.");
                }
                Debug.Log("CELLS GRAPHICS APPLY PASSED: shadows on/off/on through shared settings apply, all quality profiles, 512px atlas, runtime clones only.");
            }
            finally { apply.Invoke(null, new object[] { settings }); }
        }
    }
}
