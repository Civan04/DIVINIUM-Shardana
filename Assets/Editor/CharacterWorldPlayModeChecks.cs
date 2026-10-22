using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CharacterWorldPlayModeChecks
    {
        private const string Key = "divinium.character_world.";
        private static IEnumerator checks;
        private static double deadline;
        private static Keyboard keyboard;

        static CharacterWorldPlayModeChecks() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            GameSaveManager.ActiveSlotIndex = -1;
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 90;
                checks = Verify(); EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error)
                    ? "CHARACTER WORLD PLAY MODE PASSED: real E interaction from four sides, cardinal idle through paused dialogue, solid body, ground shadow, rendered lighting and partial body shadow. Lighting is a controlled render fixture, not an FPS benchmark."
                    : "CHARACTER WORLD PLAY MODE FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Character test timed out.");
                if (checks.MoveNext()) return;
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error); }
            (checks as IDisposable)?.Dispose();
            if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Verify()
        {
            while (!GameSaveSession.IsGameplayReady) yield return null;
            for (int i = 0; i < 12; i++) yield return null;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            var movement = player.GetComponent<CharacterController>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var npc = GameObject.Find("Guide Beacon").GetComponent<NpcDialogueInteractable>();
            var presenter = npc.GetComponentInChildren<PlayerSpritePresenter>();
            var controller = UnityEngine.Object.FindFirstObjectByType<DialogueController>();
            var body = npc.GetComponent<Collider>();
            Quaternion bodyRotation = body.transform.rotation;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            try
            {
                keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                foreach (Vector3 side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    movement.enabled = false;
                    player.transform.position = presenter.Renderer.transform.position + side * 1.8f;
                    player.transform.rotation = Quaternion.LookRotation(-side);
                    movement.enabled = true;
                    for (int i = 0; i < 4; i++) yield return null;
                    // Exercise the native CharacterController against the scene NPC, not only collider presence.
                    for (int i = 0; i < 24; i++) movement.Move(-side * .1f);
                    Require(Vector3.Dot(player.transform.position - npc.transform.position, side) > .6f,
                        "Player crossed the NPC body from " + side);
                    Require(ReferenceEquals(interaction.RefreshTarget(), npc), "NPC is not interactable from " + side);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(UnityEngine.InputSystem.Key.E));
                    for (int i = 0; i < 3; i++) yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    for (int i = 0; i < 3; i++) yield return null;
                    Require(DialogueController.IsDialogueActive && controller.ActiveDialogue == npc.Dialogue,
                        "Real E input did not open NPC dialogue from " + side);
                    var expected = PlayerSpritePresenter.ResolveCardinalDirection(player.transform.position - npc.transform.position, Camera.main.transform.rotation);
                    Require(presenter.Renderer.sprite == presenter.AnimationProfile.Sample(expected, false, false, 0),
                        "NPC did not face its interlocutor from " + side);
                    Require(body.transform.rotation == bodyRotation && !body.isTrigger, "Conversation rotated/changed physical body.");
                    Require(presenter.GetComponentInChildren<CharacterGroundShadow>().ShadowRenderer.enabled, "NPC contact shadow disappeared during dialogue.");
                    controller.AbortDialogue();
                    double until = EditorApplication.timeSinceStartup + .7;
                    while (EditorApplication.timeSinceStartup < until) yield return null;
                }
                InputSystem.RemoveDevice(keyboard); keyboard = null;
                VerifyLighting();
            }
            finally
            {
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            }
        }

        private static void VerifyLighting()
        {
            var existingLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            bool[] enabled = existingLights.Select(l => l.enabled).ToArray();
            var root = new GameObject("Controlled character lighting fixture");
            var previousAmbient = RenderSettings.ambientMode; Color previousColor = RenderSettings.ambientLight;
            var previousPipeline = QualitySettings.renderPipeline;
            var pipeline = UnityEngine.Object.Instantiate(GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset);
            try
            {
                pipeline.shadowDistance = 50; pipeline.additionalLightsShadowmapResolution = 512;
                QualitySettings.renderPipeline = pipeline;
                foreach (var light in existingLights) light.enabled = false;
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
                root.transform.position = new Vector3(1000, 0, 1000);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JonahSpriteBuilder.PrefabPath);
                var actor = UnityEngine.Object.Instantiate(prefab, root.transform);
                actor.transform.localPosition = Vector3.zero;
                var p = actor.GetComponent<PlayerSpritePresenter>(); p.enabled = false;
                p.Renderer.transform.rotation = Quaternion.identity;
                var cameraObject = new GameObject("Fixture camera"); cameraObject.transform.SetParent(root.transform, false);
                var camera = cameraObject.AddComponent<Camera>(); camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                camera.transform.localPosition = new Vector3(0, 1, -5); camera.transform.localRotation = Quaternion.identity;
                camera.orthographic = true; camera.orthographicSize = 1.15f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                camera.nearClipPlane = .1f; camera.farClipPlane = 10;
                var lamp = new GameObject("Fixture lamp"); lamp.transform.SetParent(root.transform, false);
                lamp.transform.localPosition = new Vector3(0, 3, -3); lamp.transform.LookAt(root.transform.position + Vector3.up);
                var spot = lamp.AddComponent<Light>(); spot.type = LightType.Spot; spot.spotAngle = 70; spot.range = 8;
                spot.shadows = LightShadows.Hard;
                spot.GetUniversalAdditionalLightData();
                spot.intensity = 0;
                var dark = Capture(camera, "CharacterBodyDark.png");
                spot.intensity = 30;
                var lit = Capture(camera, "CharacterBodyLit.png");
                Require(Difference(dark, lit, false) > .015f, "Body did not react to a real URP additional light.");
                var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube); blocker.transform.SetParent(root.transform, false);
                blocker.transform.localPosition = new Vector3(0, 2, -1.5f); blocker.transform.localScale = new Vector3(1.5f, .45f, .15f);
                UnityEngine.Object.DestroyImmediate(blocker.GetComponent<Collider>());
                blocker.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                blocker.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter01/AtlantisStone.mat");
                var occluded = Capture(camera, "CharacterBodyShadowed.png");
                float shadowDifference = Difference(lit, occluded, true);
                Require(shadowDifference > .002f, "Body did not receive the occluder's shadow: " + shadowDifference);
                var shader = p.Renderer.sharedMaterial.shader;
                Require(!ShaderUtil.ShaderHasError(shader), "Character shader has compiler errors.");
                Debug.Log("CHARACTER LIGHTING PIXELS PASSED: additional light delta=" + Difference(dark, lit, false) + ", shadow delta=" + shadowDifference);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                for (int i = 0; i < existingLights.Length; i++) existingLights[i].enabled = enabled[i];
                RenderSettings.ambientMode = previousAmbient; RenderSettings.ambientLight = previousColor;
                QualitySettings.renderPipeline = previousPipeline; UnityEngine.Object.DestroyImmediate(pipeline);
            }
        }

        private static Color32[] Capture(Camera camera, string name)
        {
            var target = RenderTexture.GetTemporary(256, 256, 24);
            var texture = new Texture2D(256, 256, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            try
            {
                Physics.SyncTransforms(); camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", name)), texture.EncodeToPNG());
                return texture.GetPixels32();
            }
            finally { camera.targetTexture = null; RenderTexture.active = old; UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target); }
        }

        private static float Difference(Color32[] first, Color32[] second, bool darkeningOnly)
        {
            float sum = 0;
            for (int i = 0; i < first.Length; i++)
            {
                int delta = first[i].r + first[i].g + first[i].b - second[i].r - second[i].g - second[i].b;
                sum += darkeningOnly ? Mathf.Max(0, delta) : Mathf.Abs(delta);
            }
            return sum / (first.Length * 3 * 255);
        }

        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
