using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneArenaArtTests
    {
        [Test]
        public void NativeModulesHaveOneCanonicalSourceAndCombinedUnityMesh()
        {
            foreach (string name in ChapterOneArenaArtBuilder.Modules)
            {
                Assert.That(File.Exists(ChapterOneArenaArtBuilder.ArtFolder + "/Sources/" + name + ".bbmodel"), Is.True, name);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneArenaArtBuilder.PrefabFolder + "/" + name + ".prefab");
                Assert.That(prefab, Is.Not.Null, name);
                Assert.That(prefab.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1), name);
                var mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount, Is.GreaterThan(0), name);
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount), name);
                Assert.That(mesh.vertices.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)), Is.True, name);
            }
        }

        [Test]
        public void PaletteRemainsPointFilteredAndUncompressed()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ChapterOneArenaArtBuilder.ArtFolder + "/Textures/ArenaPalette.png");
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        }

        [Test]
        public void CleitoUsesAStableSeatedPoseForAllCardinalDirections()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/CleitoExplorationAnimations.asset");
            string[] fields = { "front", "back", "right", "left" };
            var data = new SerializedObject(profile);
            for (int d = 0; d < fields.Length; d++)
            {
                var frames = data.FindProperty(fields[d]).FindPropertyRelative("seated");
                Assert.That(frames.arraySize, Is.EqualTo(4));
                var held = frames.GetArrayElementAtIndex(2).objectReferenceValue;
                foreach (float cycle in new[] { 0, .5f, 1, 10, 1000 })
                    Assert.That(profile.SamplePose((PlayerSpriteDirection)d, PlayerSpritePose.Seated, cycle), Is.EqualTo(held));
            }
        }

        [Test]
        public void ArenaStagingPreservesSystemsAndUsesApprovedCourtSprites()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(nodes.Count(n => n.GetComponent<ArenaOpeningDirector>() != null), Is.EqualTo(1));
                Assert.That(nodes.Count(n => n.GetComponent<ArenaCinematicCamera>() != null), Is.EqualTo(1));
                Assert.That(nodes.Count(n => n.GetComponent<StorySeatedActor>() != null), Is.EqualTo(1));
                Assert.That(nodes.Any(n => n.name.StartsWith("Arena Pillar ") || n.name == "Arena Floor"), Is.False);
                foreach (string name in new[] { "Caliel - MANNEQUIN", "Chamuel - MANNEQUIN" })
                {
                    var actor = nodes.Single(n => n.name == name);
                    Assert.That(actor.GetComponent<CapsuleCollider>(), Is.Not.Null);
                    string character = name.StartsWith("Caliel") ? "Caliel" : "Chamuel";
                    Assert.That(actor.GetComponentInChildren<PlayerSpritePresenter>().AnimationProfile, Is.SameAs(ChapterOneSpriteIntegration.Profile(character)));
                }
                Assert.That(nodes.Count(n => n.name.StartsWith("Spectator - MANNEQUIN")), Is.EqualTo(126));
                var camera = nodes.Select(n => n.GetComponent<ArenaCinematicCamera>()).First(c => c != null);
                var data = new SerializedObject(camera);
                foreach (string field in new[] { "story", "warrior", "followCamera", "wideShot", "courtShot", "courtSpeaker" })
                    Assert.That(data.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
                int triangles = nodes.Select(n => n.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null)
                    .Sum(f => f.sharedMesh.triangles.Length / 3);
                Assert.That(triangles, Is.LessThan(70000), "Keep this modular environment affordable.");
            }
            finally { Restore(setup); }
        }

        [Test]
        public void CourtGuardsStandOnThePatioInFrontOfTheColumnsAndRemainInFrame()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var guards = nodes.Where(n => n.name == "Court guard - MANNEQUIN").OrderBy(n => n.position.x).ToArray();
                var platform = nodes.Select(n => n.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null)
                    .Single(f => f.sharedMesh.name == "ArenaRoyalPlatform").GetComponent<MeshCollider>();
                var camera = nodes.Select(n => n.GetComponent<Camera>()).First(c => c != null && c.CompareTag("MainCamera"));
                Assert.That(guards.Length, Is.EqualTo(2));
                Physics.SyncTransforms();
                for (int i = 0; i < guards.Length; i++)
                {
                    var guard = guards[i];
                    Assert.That(guard.position.x, Is.EqualTo((i == 0 ? -1 : 1) * ChapterOneArenaArtBuilder.CourtGuardOffsetX).Within(.001f));
                    Assert.That(guard.position.z, Is.EqualTo(ChapterOneArenaArtBuilder.CourtGuardZ).Within(.001f));
                    var body = guard.GetComponent<CapsuleCollider>();
                    foreach (var offset in new[] { Vector3.zero, Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    {
                        Assert.That(platform.Raycast(new Ray(guard.position + offset * body.radius + Vector3.up, Vector3.down), out var floor, 2), Is.True);
                        Assert.That(floor.point.y, Is.EqualTo(guard.position.y).Within(.01f), "Keep the complete guard footprint on the patio.");
                    }
                }
                foreach (string shotName in new[] { "01 - Arena and public", "02 - Cleito addresses the arena" })
                {
                    var shot = nodes.Single(n => n.name == shotName);
                    camera.transform.SetPositionAndRotation(shot.position, shot.rotation);
                    camera.fieldOfView = shotName.StartsWith("01") ? 58 : 45;
                    foreach (float aspect in new[] { 4f / 3, 16f / 9 })
                    {
                        camera.aspect = aspect;
                        foreach (var guard in guards)
                            foreach (float height in new[] { .25f, .9f, 1.4f })
                                foreach (float side in new[] { -.28f, .28f })
                                {
                                    var point = guard.position + Vector3.up * height + Vector3.right * side;
                                    var viewport = camera.WorldToViewportPoint(point);
                                    Assert.That(viewport.z, Is.GreaterThan(0));
                                    Assert.That(viewport.x, Is.InRange(0f, 1f), shotName);
                                    Assert.That(viewport.y, Is.InRange(0f, 1f), shotName);
                                    var ray = new Ray(camera.transform.position, point - camera.transform.position);
                                    Assert.That(platform.Raycast(ray, out _, Vector3.Distance(ray.origin, point) - .01f), Is.False, "A Court column hides a guard: " + shotName);
                                }
                    }
                }
                foreach (var canvas in nodes.Select(n => n.GetComponent<Canvas>()).Where(c => c != null)) canvas.gameObject.SetActive(false);
                foreach (var actor in nodes.Select(n => n.GetComponent<PlayerSpritePresenter>()).Where(p => p != null))
                    actor.Renderer.transform.rotation = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
                ChapterOneArenaLightingBuilder.ApplyPreview(scene);
                Directory.CreateDirectory("Logs");
                camera.aspect = 4f / 3;
                ChapterOneArenaArtVisualChecks.Capture(camera, "Logs/ArenaCourtGuards.png", 1280, 960);
            }
            finally { Restore(setup); }
        }

        [Test]
        public void WalkwayIsContinuousAndTheBrokenTributeActuallyOpensAHole()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var floors = nodes.Select(n => n.GetComponent<MeshCollider>()).Where(c => c != null && c.name.StartsWith("ArenaFloorSector")).ToArray();
                Physics.SyncTransforms();
                foreach (float z in new[] { -8, -7, -6.2f, -4, -2, 0, .5f })
                {
                    var ray = new Ray(new Vector3(0, 1, z), Vector3.down);
                    Assert.That(floors.Any(c => c.Raycast(ray, out var hit, 2) && Mathf.Abs(hit.point.y) < .02f), Is.True, "Ground under route z=" + z);
                }
                var stone = nodes.Single(n => n.name == "Ritual Stone");
                var centerRay = new Ray(ChapterOneArenaArtBuilder.Center + Vector3.up * 4, Vector3.down);
                Assert.That(stone.GetComponentsInChildren<MeshCollider>().Any(c => c.Raycast(centerRay, out _, 5)), Is.True);
                stone.gameObject.SetActive(false); Physics.SyncTransforms();
                Assert.That(scene.GetPhysicsScene().Raycast(centerRay.origin, centerRay.direction, out _, 6, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore), Is.False, "The breach must not retain the old invisible floor.");
            }
            finally { Restore(setup); }
        }

        private static void Restore(SceneSetup[] setup)
        {
            if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void EntrancesSitOnTheUpperWalkwayAgainstTheArenaWalls()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var filters = nodes.Select(n => n.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null).ToArray();
                var entrances = filters.Where(f => f.sharedMesh.name == "ArenaGateway").ToArray();
                Assert.That(entrances.Length, Is.EqualTo(7));
                Assert.That(filters.Count(f => f.sharedMesh.name == "ArenaEntranceWallSector"), Is.EqualTo(7));
                foreach (var entrance in entrances)
                {
                    Assert.That(entrance.transform.position.y, Is.EqualTo(ChapterOneArenaArtBuilder.EntranceHeight).Within(.001));
                    Assert.That(Vector3.ProjectOnPlane(entrance.transform.position - ChapterOneArenaArtBuilder.Center, Vector3.up).magnitude,
                        Is.EqualTo(ChapterOneArenaArtBuilder.EntranceRadius).Within(.001));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void EntranceWallHasAnActualArchedOpeningInsteadOfStoneBehindTheDoor()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneArenaArtBuilder.PrefabFolder + "/ArenaEntranceWallSector.prefab");
            var root = Object.Instantiate(prefab);
            try
            {
                var wall = root.GetComponent<MeshCollider>();
                Physics.SyncTransforms();
                Assert.That(wall.Raycast(new Ray(new Vector3(0, 6, 27), Vector3.forward), out _, 4), Is.False);
                Assert.That(wall.Raycast(new Ray(new Vector3(2, 6, 27), Vector3.forward), out _, 4), Is.True);
                Assert.That(wall.Raycast(new Ray(new Vector3(0, 8.25f, 27), Vector3.forward), out _, 4), Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CleitoUpperLegContactMatchesTheTopOfTheThroneSeat()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var cleito = nodes.Select(n => n.GetComponent<StorySeatedActor>()).First(c => c != null).GetComponent<PlayerSpritePresenter>();
                var throne = nodes.Select(n => n.GetComponent<MeshFilter>()).First(f => f != null && f.sharedMesh.name == "ArenaThrone");
                var sprite = cleito.AnimationProfile.SamplePose(PlayerSpriteDirection.Front, PlayerSpritePose.Seated, 0);
                float contact = (ChapterOneArenaArtBuilder.CleitoSeatPixelY - sprite.pivot.y) / sprite.pixelsPerUnit;
                Assert.That(cleito.Renderer.transform.TransformPoint(Vector3.up * contact).y,
                    Is.EqualTo(throne.transform.TransformPoint(Vector3.up * ChapterOneArenaArtBuilder.ThroneSeatHeight).y).Within(.001));
                Assert.That(cleito.MotionRoot.position.y, Is.EqualTo(3.75f).Within(.001), "Do not lift the physical actor off the Court floor.");
                Assert.That(cleito.transform.position.y, Is.GreaterThan(cleito.MotionRoot.position.y));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void DarkRecessCoversTheWholeDoorwayIncludingItsCurvedTop()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneArenaArtBuilder.PrefabFolder + "/ArenaGateway.prefab");
            var root = Object.Instantiate(prefab);
            try
            {
                var shape = root.GetComponent<MeshCollider>();
                Physics.SyncTransforms();
                for (float x = -.85f; x <= .86f; x += .17f)
                    foreach (float y in new[] { .2f, 1.4f, 2.55f })
                    {
                        Assert.That(shape.Raycast(new Ray(new Vector3(x, y, -.3f), Vector3.forward), out var hit, 2), Is.True);
                        Assert.That(hit.point.z, Is.EqualTo(.43f).Within(.001));
                    }
                for (float angle = -80; angle <= 80; angle += 10)
                {
                    float x = .94f * Mathf.Sin(angle * Mathf.Deg2Rad);
                    float y = 2.6f + .94f * Mathf.Cos(angle * Mathf.Deg2Rad);
                    Assert.That(shape.Raycast(new Ray(new Vector3(x, y, -.3f), Vector3.forward), out var hit, 2), Is.True,
                        "Dark arch backing is missing at " + angle);
                    Assert.That(hit.point.z, Is.EqualTo(.43f).Within(.001));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void VaultClosesEverySpaceBetweenRibsAndKeepsTheCentralOculusOpen()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var roofs = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true))
                    .Where(f => f.sharedMesh != null && f.sharedMesh.name == "ArenaRoofSector").ToArray();
                Assert.That(roofs.Length, Is.EqualTo(12));
                var colliders = roofs.Select(f => { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c; }).ToArray();
                Physics.SyncTransforms();
                for (float angle = 2.5f; angle < 360; angle += 5)
                    foreach (float radius in new[] { 9f, 18f, 28.5f })
                    {
                        var origin = ChapterOneArenaArtBuilder.Center + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                        Assert.That(colliders.Any(c => c.Raycast(new Ray(origin, Vector3.up), out _, 20)), Is.True,
                            "Missing inside-facing vault surface at " + angle + " degrees, r=" + radius);
                    }
                Assert.That(colliders.Any(c => c.Raycast(new Ray(ChapterOneArenaArtBuilder.Center, Vector3.up), out _, 25)), Is.False);
            }
            finally { Restore(setup); }
        }

        [TestCase(.37f)]
        [TestCase(.68f)]
        public void CourtFramingKeepsTheSeatedSpeakerAboveTheDialoguePanel(float safeBottom)
        {
            var root = new GameObject("Arena framing check");
            try
            {
                var camera = root.AddComponent<Camera>();
                camera.transform.position = new Vector3(0, 7.1f, 20);
                var feet = new Vector3(0, 3.75f, 28.35f);
                var rotation = Quaternion.LookRotation(new Vector3(0, 4.8f, 28.35f) - camera.transform.position);
                camera.fieldOfView = 45; camera.aspect = 4f / 3;
                camera.transform.rotation = ArenaCinematicCamera.FrameSpeakerAbovePanel(camera.transform.position, rotation, 45, feet, safeBottom);
                Assert.That(camera.WorldToViewportPoint(feet).y, Is.GreaterThanOrEqualTo(safeBottom - .001f));
                Assert.That(camera.WorldToViewportPoint(feet + Vector3.up * 1.4f).y, Is.LessThan(1), "Do not push her head offscreen.");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
