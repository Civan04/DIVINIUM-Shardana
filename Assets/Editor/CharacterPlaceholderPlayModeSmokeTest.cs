using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CharacterPlaceholderPlayModeSmokeTest
    {
        private const string Key = "divinium.placeholder_smoke.";
        private static IEnumerator checks;
        private static double deadline;

        static CharacterPlaceholderPlayModeSmokeTest() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Run this diagnostic in the isolated verification project only.");
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            GameSaveManager.ActiveSlotIndex = -1;
            SessionState.SetBool(Key + "running", true);
            SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 35;
                checks = CheckScene();
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error)
                    ? "MANNEQUIN PLAY MODE PASSED: actual CheatRoom NPC/enemy visuals, feet/scale, patrol animation, pause, defeat/reset visibility, render. Defeat/reset is a state fixture, not a combat victory."
                    : "MANNEQUIN PLAY MODE FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Placeholder test timed out.");
                if (checks.MoveNext()) return;
            }
            catch (Exception error)
            {
                SessionState.SetString(Key + "error", error.ToString());
                Debug.LogException(error);
            }
            (checks as IDisposable)?.Dispose();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator CheckScene()
        {
            for (int i = 0; i < 12; i++) yield return null;
            while (!GameSaveSession.IsGameplayReady) yield return null;
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
            var visuals = UnityEngine.Object.FindObjectsByType<PlayerSpritePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.AnimationProfile == profile).ToArray();
            Require(visuals.Length == 3, "Expected two enemy visuals and the Guide Beacon NPC.");
            foreach (var visual in visuals)
            {
                Require(visual.gameObject.activeInHierarchy, "Unexpected hidden actor: " + visual.name);
                Require(Mathf.Abs(visual.transform.lossyScale.y - 1) < .001f, "Carrier changed sprite scale.");
                Require(Mathf.Abs(visual.transform.position.y) < .05f, "Feet are not on the floor.");
            }

            var enemy = GameObject.Find("Prototype Visible Enemy").GetComponent<WorldEnemyController>();
            var actor = enemy.EncounterActor;
            var presenter = enemy.GetComponentInChildren<PlayerSpritePresenter>();
            var renderer = presenter.GetComponentInChildren<SpriteRenderer>();
            var sprites = new HashSet<Sprite>();
            Vector3 start = enemy.transform.position;
            double until = EditorApplication.timeSinceStartup + 2;
            while (EditorApplication.timeSinceStartup < until)
            {
                sprites.Add(renderer.sprite);
                yield return null;
            }
            Require((enemy.transform.position - start).sqrMagnitude > .01f, "Actual enemy patrol did not move.");
            Require(sprites.Count > 1, "Actual enemy movement did not animate the mannequin.");

            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return null;
                Vector3 paused = enemy.transform.position;
                Sprite pausedSprite = renderer.sprite;
                for (int i = 0; i < 12; i++) yield return null;
                Require((enemy.transform.position - paused).sqrMagnitude < .000001f, "Enemy moved while paused.");
                Require(renderer.sprite == pausedSprite, "World placeholder animated while paused.");

                var state = UnityEngine.Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
                Require(state.MarkEncounterDefeated(actor.WorldEncounterId), "Could not stage defeated fixture.");
                Require(!renderer.gameObject.activeInHierarchy, "Defeated encounter still shows its sprite.");
                Require(state.ClearEncounterDefeated(actor.WorldEncounterId), "Could not reset defeated fixture.");
                Require(renderer.gameObject.activeInHierarchy, "Reset encounter did not restore its sprite.");
                Capture(renderer.transform.position + Vector3.up * .85f);
            }
            finally { Time.timeScale = previousScale; }
        }

        private static void Capture(Vector3 focus)
        {
            var camera = Camera.main;
            camera.transform.position = focus - camera.transform.forward * 7;
            camera.orthographic = true;
            camera.orthographicSize = 2;
            var target = RenderTexture.GetTemporary(960, 720, 24);
            var texture = new Texture2D(960, 720, TextureFormat.RGB24, false);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); texture.Apply();
                Require(texture.GetPixels32().Where((p, i) => i % 127 == 0).Select(p => p.r + "," + p.g + "," + p.b).Distinct().Count() > 30,
                    "Actual scene render is blank.");
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "MannequinCheatRoom.png")), texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
