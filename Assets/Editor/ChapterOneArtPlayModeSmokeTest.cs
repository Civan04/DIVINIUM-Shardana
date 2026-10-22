using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneArtPlayModeSmokeTest
    {
        private const string Key = "divinium.c1_art_smoke.";
        private static double deadline;
        private static int frame;
        private static Transform jonah;
        private static SpriteRenderer renderer;
        private static Vector3 start;
        private static Sprite previous;
        private static bool changedFrame;
        private static float oldScale;
        private static PlayerSpritePresenter[] cast;
        private static IEnumerator cleitoChecks;
        private static readonly Vector3[] Facings = { Vector3.back, Vector3.forward, Vector3.right, Vector3.left,
            new Vector3(1, 0, -1), new Vector3(-1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) };

        static ChapterOneArtPlayModeSmokeTest() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene(ChapterOneEnvironmentKitBuilder.PreviewPath);
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 40;
                oldScale = Time.timeScale; frame = 0; changedFrame = false; cleitoChecks = null;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error) ? "C1 ART PLAY MODE PASSED: current cast and mannequin, all eight idle directions, Cleito eight-direction walks and four action poses, diagonal motion, paused scripted walk, feet, portal/floor collision, 1080p/low/ultrawide renders." : "C1 ART PLAY MODE FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Art smoke test timed out.");
                frame++;
                if (frame < 12) return;
                if (frame == 12)
                {
                    jonah = GameObject.Find("Jonah - scale reference").transform;
                    renderer = jonah.GetComponentInChildren<SpriteRenderer>(); start = jonah.position;
                    var presenter = jonah.GetComponent<PlayerSpritePresenter>();
                    presenter.ConfigureSceneActor(presenter.AnimationProfile, jonah, renderer, renderer.transform, Vector3.back, true);
                    Require(renderer.sprite.name == "jonah_fronte_idle", "Jonah initial direction is wrong.");
                    Require(renderer.color == Color.white && !renderer.flipX, "Jonah was tinted/mirrored.");
                    Require(Physics.Raycast(new Vector3(0, 2, 5), Vector3.down, out var hit, 3), "Portal opening has no floor.");
                    Require(Mathf.Abs(hit.point.y) < 0.03f, "Portal lintel blocks the 2m-high opening.");
                    Require(Physics.Raycast(new Vector3(-1.5f, 1, 4), Vector3.forward, 2), "Portal pier has no collision.");
                    Capture("JonahKaelo1080.png", 1920, 1080, new Vector3(0, 4.3f, -6), new Vector3(0, 0.9f, 0), 2.2f);
                    Capture("JonahKaeloLow.png", 640, 480, new Vector3(0, 4.3f, -6), new Vector3(0, 0.9f, 0), 2.2f);
                    Capture("ChapterOneKitUltrawide.png", 1720, 720, new Vector3(3, 12, -15), new Vector3(3, 0, 3), 6.8f);
                    Time.timeScale = 0;
                    previous = renderer.sprite;
                    cast = CurrentCharacterSpriteBuilder.Characters.Select((name, index) =>
                    {
                        var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath(name));
                        var visual = JonahSpriteBuilder.CreateVisual("Current cast preview - " + name, profile, null, Vector3.back, false);
                        visual.transform.position = new Vector3((index - (CurrentCharacterSpriteBuilder.Characters.Length - 1) / 2f) * 1.5f, 0, -14);
                        return visual.GetComponent<PlayerSpritePresenter>();
                    }).ToArray();
                }
                if (frame == 16)
                {
                    Capture("CurrentCast1080.png", 1920, 1080, new Vector3(0, 4, -22), new Vector3(0, .85f, -14), 3.2f);
                    Capture("CurrentCastLow.png", 640, 480, new Vector3(0, 4, -22), new Vector3(0, .85f, -14), 4.2f);
                    Capture("CurrentCastUltrawide.png", 1720, 720, new Vector3(0, 4, -22), new Vector3(0, .85f, -14), 3.2f);
                }
                if (frame >= 18 && frame < 50)
                {
                    int direction = (frame - 18) / 4;
                    if ((frame - 18) % 4 == 0)
                        foreach (var presenter in cast)
                        {
                            var image = presenter.GetComponentInChildren<SpriteRenderer>();
                            presenter.ConfigureSceneActor(presenter.AnimationProfile, presenter.transform, image, image.transform, Facings[direction]);
                        }
                    if ((frame - 18) % 4 == 2)
                        foreach (var presenter in cast)
                        {
                            var image = presenter.GetComponentInChildren<SpriteRenderer>();
                            Require(image.sprite == presenter.AnimationProfile.Sample((PlayerSpriteDirection)direction, false, false, 0),
                                "Wrong rendered cast direction: " + presenter.name + "/" + direction);
                            Require(image.color == Color.white && !image.flipX, "Cast was tinted or mirrored.");
                        }
                }
                if (frame > 12 && frame <= 70)
                {
                    changedFrame |= renderer.sprite != previous && (renderer.sprite.name.Contains("_1") || renderer.sprite.name.Contains("_2") || renderer.sprite.name.Contains("_3"));
                    jonah.position += new Vector3(0.02f, 0, -0.02f);
                    Require(renderer.transform.localPosition == Vector3.zero, "Billboard feet drifted.");
                    Require(!renderer.flipX, "Asymmetric equipment was mirrored.");
                }
                if (frame == 71)
                {
                    Require(changedFrame, "Scripted walk did not animate while the world was paused.");
                    Require((jonah.position - start).sqrMagnitude > 0.5f, "Presenter overwrote the moving actor transform.");
                }
                if (frame >= 76)
                {
                    if (frame == 76)
                    {
                        Require(renderer.sprite.name == "jonah_basso_destra_idle", "Idle did not keep last scripted diagonal direction.");
                        cleitoChecks = CheckCleito();
                    }
                    if (cleitoChecks.MoveNext()) return;
                    (cleitoChecks as IDisposable)?.Dispose();
                    Time.timeScale = oldScale;
                    EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
                }
            }
            catch (Exception error)
            {
                (cleitoChecks as IDisposable)?.Dispose();
                Time.timeScale = oldScale; SessionState.SetString(Key + "error", error.ToString());
                Debug.LogException(error); EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
            }
        }

        private static IEnumerator CheckCleito()
        {
            var presenter = cast.Single(p => p.name.EndsWith(" - Cleito", StringComparison.Ordinal));
            var image = presenter.GetComponentInChildren<SpriteRenderer>();
            for (int direction = 0; direction < Facings.Length; direction++)
            {
                presenter.ConfigureSceneActor(presenter.AnimationProfile, presenter.transform, image, image.transform, Facings[direction], true);
                var seen = new HashSet<Sprite>();
                double until = EditorApplication.timeSinceStartup + presenter.AnimationProfile.CycleDuration(false) + .2;
                while (EditorApplication.timeSinceStartup < until)
                {
                    presenter.transform.position += Facings[direction] * .005f;
                    yield return null;
                    seen.Add(image.sprite);
                    Require(image.transform.localPosition == Vector3.zero && !image.flipX, "Cleito feet/mirroring changed during walk.");
                }
                for (int phase = 0; phase < 3; phase++)
                    Require(seen.Contains(presenter.AnimationProfile.Sample((PlayerSpriteDirection)direction, true, false, phase * .25f)),
                        "Cleito walk phase was not rendered: " + direction + "/" + phase);
                for (int settle = 0; settle < 3; settle++) yield return null;
                Require(image.sprite == presenter.AnimationProfile.Sample((PlayerSpriteDirection)direction, false, false, 0),
                    "Cleito did not return to the matching idle.");
            }
            foreach (PlayerSpritePose pose in new[] { PlayerSpritePose.Inspect, PlayerSpritePose.Pickup, PlayerSpritePose.Hurt, PlayerSpritePose.Kneel })
                for (int direction = 0; direction < 4; direction++)
                {
                    Require(presenter.PlayPose(pose, 1, Facings[direction]), "Cleito action was rejected.");
                    for (int settle = 0; settle < 3; settle++) yield return null;
                    Require(image.sprite == presenter.AnimationProfile.SamplePose((PlayerSpriteDirection)direction, pose),
                        "Cleito action was not rendered: " + pose + "/" + direction);
                    presenter.ClearPose();
                }
            presenter.ConfigureSceneActor(presenter.AnimationProfile, presenter.transform, image, image.transform, Vector3.back, true);
            for (int settle = 0; settle < 3; settle++) yield return null;
            Vector3 position = presenter.transform.position;
            Capture("Cleito1080.png", 1920, 1080, position + new Vector3(0, 4, -8), position + Vector3.up * .85f, 1.5f);
            Capture("CleitoLow.png", 640, 480, position + new Vector3(0, 4, -8), position + Vector3.up * .85f, 1.5f);
        }

        private static void Capture(string name, int width, int height, Vector3 position, Vector3 focus, float size)
        {
            var camera = Camera.main; camera.transform.position = position; camera.transform.LookAt(focus); camera.orthographicSize = size;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                var pixels = texture.GetPixels32();
                Require(pixels.Where((pixel, i) => i % 127 == 0).Select(pixel => pixel.r + "," + pixel.g + "," + pixel.b).Distinct().Count() > 30,
                    "Rendered preview is blank: " + name);
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", name)), texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
