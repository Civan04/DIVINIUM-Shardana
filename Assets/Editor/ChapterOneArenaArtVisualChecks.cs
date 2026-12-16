using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneArenaArtVisualChecks
    {
        public static void Run()
        {
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                var camera = nodes.Select(n => n.GetComponent<Camera>()).First(c => c != null && c.CompareTag("MainCamera"));
                foreach (var canvas in nodes.Select(n => n.GetComponent<Canvas>()).Where(c => c != null)) canvas.gameObject.SetActive(false);
                camera.GetComponent<ZoneCameraController>().enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.04f, .075f, .12f);
                ChapterOneArenaLightingBuilder.ApplyPreview(scene);
                camera.backgroundColor = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(ChapterOneArenaLightingBuilder.ProfilePath).CameraBackgroundColor;
                foreach (string shotName in new[] { "01 - Arena and public", "02 - Cleito addresses the arena" })
                {
                    var shot = nodes.Single(n => n.name == shotName);
                    camera.transform.SetPositionAndRotation(shot.position, shot.rotation);
                    camera.fieldOfView = shotName.StartsWith("01") ? 58 : 45;
                    foreach (var actor in nodes.Select(n => n.GetComponent<PlayerSpritePresenter>()).Where(p => p != null))
                        actor.Renderer.transform.rotation = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
                    foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                        Capture(camera, (shotName.StartsWith("01") ? "ArenaArchitecture" : "ArenaRoyalCourt") + size.x + ".png", size.x, size.y);
                }
                camera.transform.position = new Vector3(0, 6, 0);
                camera.transform.LookAt(new Vector3(12, 14.2f, 5.2f)); camera.fieldOfView = 65;
                Capture(camera, "ArenaVaultInside1920.png", 1920, 1080);
                var gateway = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneArenaArtBuilder.PrefabFolder + "/ArenaGateway.prefab"));
                try
                {
                    gateway.layer = 31; camera.cullingMask = 1 << 31;
                    camera.transform.position = new Vector3(3.4f, 2.8f, -6);
                    camera.transform.LookAt(new Vector3(0, 2, 0)); camera.fieldOfView = 45;
                    Capture(camera, "ArenaGatewaySurface1920.png", 1920, 1080, 12);
                }
                finally { Object.DestroyImmediate(gateway); }
                Debug.Log("ARENA VISUAL CHECK PASS: native scene GPU-rendered in wide/Court shots at 1080p, 640x480 and ultrawide. Editor render, not a gameplay run.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void VerifyRuntimeNight()
        {
            var environment = WorldEnvironmentController.Instance;
            if (environment == null || environment.CurrentPhase != TimeOfDayPhase.Night ||
                AssetDatabase.GetAssetPath(environment.CurrentTimeProfile) != ChapterOneArenaLightingBuilder.ProfilePath)
                throw new InvalidOperationException("Arena did not initialize its scene-only night profile.");
            var moon = RenderSettings.sun;
            if (moon == null || moon.name != ChapterOneArenaLightingBuilder.MoonName || !moon.isActiveAndEnabled ||
                Quaternion.Angle(moon.transform.rotation, Quaternion.Euler(environment.CurrentTimeProfile.SunEulerAngles)) > .1f)
                throw new InvalidOperationException("World environment did not retain the explicitly assigned moon.");
            var lights = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Light>()).Where(l => l.isActiveAndEnabled).ToArray();
            if (lights.Count(l => l.type == LightType.Directional) != 1 ||
                lights.Any(l => l.type == LightType.Spot) ||
                lights.Count(l => l.type == LightType.Point && l.shadows == LightShadows.None && l.name == "Entrance light") != 7 ||
                lights.Count(l => l.type == LightType.Point && l.shadows == LightShadows.Soft && l.name == "Court flame light") != 2 ||
                lights.Count(l => l.type == LightType.Point && l.shadows == LightShadows.None && l.name == ChapterOneArenaLightingBuilder.BounceName) != 1 ||
                !Mathf.Approximately(moon.intensity, environment.CurrentTimeProfile.SunIntensity) ||
                RenderSettings.ambientSkyColor != environment.CurrentTimeProfile.AmbientSkyColor)
                throw new InvalidOperationException("Arena has uncontrolled daylight or missing entrance lamps at runtime.");
            Debug.Log("ARENA NIGHT RUNTIME PASS: narrative night, explicit moon and nine local fixtures retained after New Game/scene transition.");
        }

        public static IEnumerator VerifyIntroductionLighting()
        {
            // Let the authored camera settle; do not reposition it or advance the conversation.
            yield return new WaitForSecondsRealtime(4);
            VerifyRuntimeNight();
            foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(640,480), new Vector2Int(2560,1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaWarmCourt" + size.x + ".png", size.x, size.y);
            yield return VerifyRuntimeGraphics();
        }

        public static IEnumerator VerifyCombatLighting()
        {
            VerifyRuntimeNight();
            if (!Object.FindFirstObjectByType<DiviniumShardana.Combat.CombatWorldStage>().IsActive)
                throw new InvalidOperationException("Arena lighting check requires the real combat stage.");
            foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(640,480), new Vector2Int(2560,1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaWarmCombat" + size.x + ".png", size.x, size.y);
            Debug.Log("ARENA WARM LIGHT PLAY MODE PASS: native Ordalia stage, nine point flames and retained scene-only moon/ambient at three viewport sizes.");
        }

        public static IEnumerator VerifyRuntimeGraphics()
        {
            var original = GameSettingsStore.Load();
            var test = original.Clone();
            var apply = typeof(MainMenuController).Assembly.GetType("DiviniumShardana.UI.SettingsMenuController")
                .GetMethod("ApplyGraphics", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                for (int quality = 0; quality < QualitySettings.names.Length; quality++)
                {
                    test.qualityIndex = quality; test.shadowQualityIndex = 0; test.shadowsEnabled = true;
                    apply.Invoke(null, new object[] { test });
                    yield return null;
                    var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || EditorUtility.IsPersistent(pipeline) || pipeline.shadowDistance <= 0)
                        throw new InvalidOperationException("Arena graphics did not use a shadow-enabled runtime clone.");
                    float distance = pipeline.shadowDistance;
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaNightShadowsOnQuality" + quality + ".png", 640, 480);
                    test.shadowsEnabled = false; apply.Invoke(null, new object[] { test });
                    yield return null;
                    pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || pipeline.shadowDistance != 0)
                        throw new InvalidOperationException("Arena shadows off left URP shadow passes active.");
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaNightShadowsOffQuality" + quality + ".png", 640, 480);
                    test.shadowsEnabled = true; apply.Invoke(null, new object[] { test });
                    pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    if (pipeline == null || !Mathf.Approximately(pipeline.shadowDistance, distance))
                        throw new InvalidOperationException("Arena shadow settings did not restore after toggling.");
                    VerifyRuntimeNight();
                }
                Debug.Log("ARENA NIGHT GRAPHICS PASS: shadows on/off/on via shared settings, every quality profile, native pipeline assets unchanged.");
            }
            finally { apply.Invoke(null, new object[] { original }); }
        }

        internal static void Capture(Camera camera, string file, int width, int height, int minimumColors = 30)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", file), pixels.EncodeToPNG());
                // Night gradients occupy few 4-bit buckets; inspect native RGB precision instead.
                if (pixels.GetPixels32().Select(c => c.r + c.g * 256 + c.b * 65536).Distinct().Count() < minimumColors)
                    throw new InvalidOperationException("Arena preview is blank or missing materials: " + file);
            }
            finally { camera.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); Object.DestroyImmediate(pixels); }
        }
    }
}
