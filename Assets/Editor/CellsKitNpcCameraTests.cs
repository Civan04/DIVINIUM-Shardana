using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CellsKitNpcCameraTests
    {
        [Test]
        public void NpcMarkersTrackMovementWithoutPersistingOrEnablingTravel()
        {
            var go = new GameObject("NPC fixture");
            try
            {
                var sprite = go.AddComponent<SpriteRenderer>();
                var marker = go.AddComponent<NpcMapMarker>();
                marker.Configure(AssetDatabase.LoadAssetAtPath<GameIconCatalog>("Assets/Resources/UI/GameIconCatalog.asset"), sprite);
                void Lifecycle(string name) => typeof(NpcMapMarker).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(marker, null);
                // Edit Mode does not dispatch ordinary MonoBehaviour lifecycle callbacks.
                Lifecycle("OnEnable");
                Assert.That(NpcMapMarker.Active.Contains(marker), Is.True);
                Assert.That(marker.IsAvailable, Is.True);
                go.transform.position = new Vector3(4, 1, 2);
                Assert.That(marker.Definition.WorldPosition, Is.EqualTo(go.transform.position));
                Assert.That(marker.Definition.Icon, Is.Not.Null);
                Assert.That(marker.Definition.Category, Is.EqualTo(MapMarkerCategory.Npc));
                Assert.That(marker.Definition.FastTravelPoint || marker.Definition.VisibleBeforeDiscovered, Is.False);
                sprite.enabled = false; Assert.That(marker.IsAvailable, Is.False);
                sprite.enabled = true; go.SetActive(false);
                Lifecycle("OnDisable");
                Assert.That(NpcMapMarker.Active.Contains(marker), Is.False);
                go.SetActive(true); Lifecycle("OnEnable"); Assert.That(NpcMapMarker.Active.Contains(marker), Is.True);
                Lifecycle("OnDisable");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void NpcVisibilityReusesTheFogSampleBetweenDiscoveryTicks()
        {
            var root = new GameObject("Visibility cadence fixture"); var player = new GameObject("Observer fixture");
            try
            {
                var map = root.AddComponent<MapSystemController>();
                var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Cells.asset");
                player.transform.position = new Vector3(1000, 0, 1000); map.Configure(area, player.transform, null, null);
                var sampled = player.transform.position - Vector3.right * .1f;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(MapSystemController).GetField("hasVisibility", flags).SetValue(map, true);
                typeof(MapSystemController).GetField("visibilityPosition", flags).SetValue(map, sampled);
                var marker = new MapMarkerDefinition();
                marker.Configure("npc.fixture", "", "NPC", "Personaggio", "", "", "", player.transform.position + Vector3.forward,
                    MapMarkerCategory.Npc, Color.white, true);
                map.IsMarkerVisible(marker, MapPresentationMode.Minimap);
                map.IsMarkerVisible(marker, MapPresentationMode.FullMap);
                Assert.That(typeof(MapSystemController).GetField("visibilityPosition", flags).GetValue(map), Is.EqualTo(sampled));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(player); }
        }

        [Test]
        public void RecruitedFollowersDisappearImmediatelyAndRestoredNpcBecomesAvailableAgain()
        {
            var go = new GameObject("Recruitment fixture");
            try
            {
                var roster = go.AddComponent<PartyRosterComponent>();
                roster.Configure(AssetDatabase.LoadAssetAtPath<DiviniumShardana.Combat.CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<DiviniumShardana.Inventory.ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<DiviniumShardana.Combat.CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
                roster.Recruit("kaelo");
                var follower = go.AddComponent<CompanionFollower>(); follower.Configure("jonah", roster, null, null);
                var marker = go.AddComponent<NpcMapMarker>();
                marker.Configure(null, null);
                Assert.That(marker.IsAvailable, Is.True);
                roster.Recruit("jonah", 1, false);
                Assert.That(marker.IsAvailable, Is.False, "Do not wait a frame for follower motion to begin.");
                var save = new DiviniumShardana.SaveSystem.GameSaveData(); roster.CaptureSave(save);
                roster.RestoreSave(save); Assert.That(marker.IsAvailable, Is.False);
                roster.SetMemberAvailability("jonah", false); Assert.That(marker.IsAvailable, Is.True);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void RearWallCutawayAffectsOnlyItsCameraAndRestoresExistingVisibility()
        {
            var root = new GameObject("Cutaway fixture");
            try
            {
                var main = new GameObject("Main fixture").AddComponent<Camera>(); main.transform.SetParent(root.transform);
                var map = new GameObject("Map fixture").AddComponent<Camera>(); map.transform.SetParent(root.transform);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.SetParent(root.transform);
                var renderer = wall.GetComponent<Renderer>(); var collider = wall.GetComponent<Collider>();
                var framing = root.AddComponent<CellsCameraFraming>(); framing.ConfigureWallCutaway(main, new[] { renderer });
                void RenderEvent(string name, Camera camera) => typeof(CellsCameraFraming).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(framing, new object[] { default(UnityEngine.Rendering.ScriptableRenderContext), camera });
                foreach (bool alreadyHidden in new[] { false, true })
                {
                    renderer.forceRenderingOff = alreadyHidden;
                    RenderEvent("BeforeCamera", map); Assert.That(renderer.forceRenderingOff, Is.EqualTo(alreadyHidden));
                    RenderEvent("BeforeCamera", main); Assert.That(renderer.forceRenderingOff, Is.True);
                    Assert.That(collider.enabled, Is.True);
                    RenderEvent("AfterCamera", main); Assert.That(renderer.forceRenderingOff, Is.EqualTo(alreadyHidden));
                }
                renderer.forceRenderingOff = false; RenderEvent("BeforeCamera", main); framing.enabled = false;
                Assert.That(renderer.forceRenderingOff, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CellsFramingKeepsHeadAndFeetInViewAtThePlayableExtremes()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneCellsArtBuilder.ScenePath);
            try
            {
                var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single(c => c.CompareTag("MainCamera"));
                var controller = camera.GetComponent<ZoneCameraController>(); var profile = controller.ActiveProfile;
                var framing = controller.Target.GetComponent<CellsCameraFraming>();
                foreach (float aspect in new[] { 4f / 3, 16f / 9, 2560f / 1080 })
                foreach (float x in new[] { -1.45f, 0, 1.45f })
                foreach (float z in new[] { -6.4f, -5.5f, -3.5f, -1.5f })
                {
                    var position = new Vector3(x, 0, z); var target = framing.Resolve(position);
                    camera.transform.position = target + profile.WorldOffset; camera.transform.LookAt(target + profile.LookOffset);
                    camera.aspect = aspect; camera.fieldOfView = profile.FieldOfView;
                    foreach (var point in new[] { position, position + Vector3.up * 1.8f })
                    {
                        var view = camera.WorldToViewportPoint(point);
                        Assert.That(view.x, Is.InRange(.01f, .99f), "Horizontal clipping at " + position + ", aspect=" + aspect);
                        Assert.That(view.y, Is.InRange(.01f, .99f), "Vertical clipping at " + position);
                        Assert.That(view.z, Is.GreaterThan(camera.nearClipPlane));
                    }
                }
                var enclosure = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "CellsCameraEnclosure");
                Assert.That(enclosure.GetComponentsInChildren<Collider>(true), Is.Empty, "Camera scenery must not change the walkable room.");
                var map = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MapSystemController>(true)).Single();
                Assert.That(map.AreaDefinition.MapNearClipPlane(32, 0), Is.GreaterThan(0));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CellsCameraTracksPositionWithinTheRoomNotCharacterRotation()
        {
            var player = new GameObject("Player fixture"); var target = new GameObject("Camera target");
            try
            {
                var framing = target.AddComponent<CellsCameraFraming>(); framing.Configure(player.transform);
                player.transform.position = new Vector3(-1.15f, 0, -5.5f); framing.Refresh();
                var first = target.transform.position;
                player.transform.rotation = Quaternion.Euler(0, 180, 0); framing.Refresh();
                Assert.That(target.transform.position, Is.EqualTo(first));
                player.transform.position = new Vector3(1, 0, -1.5f); framing.Refresh();
                Assert.That(Vector3.Distance(target.transform.position, first), Is.GreaterThan(.3f));
                foreach (var position in new[] { new Vector3(-100, 0, -100), new Vector3(100, 0, 100) })
                {
                    player.transform.position = position; framing.Refresh();
                    Assert.That(target.transform.position.x, Is.InRange(-.9f, .9f));
                    Assert.That(target.transform.position.z, Is.InRange(-4.8f, -4f));
                }
            }
            finally { Object.DestroyImmediate(player); Object.DestroyImmediate(target); }
        }

        [TestCase("Assets/Scenes/CheatRoom.unity")]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity")]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity")]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity")]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity")]
        public void AuthoredCharactersHaveVisibleNpcIconsButPlayersAndEnemiesDoNot(string path)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var markers = nodes.Select(t => t.GetComponent<NpcMapMarker>()).Where(m => m != null).ToArray();
                Assert.That(markers, Is.Not.Empty);
                foreach (var marker in markers)
                {
                    var data = new SerializedObject(marker);
                    Assert.That(data.FindProperty("icons").objectReferenceValue, Is.Not.Null);
                    Assert.That(data.FindProperty("presentation").objectReferenceValue, Is.Not.Null);
                    Assert.That(marker.GetComponent<PlayerMotor>(), Is.Null);
                    Assert.That(marker.GetComponentInParent<DiviniumShardana.World.WorldEncounterActor>(), Is.Null);
                    Assert.That(marker.GetComponentInParent<DiviniumShardana.Combat.CombatStageActorView>(true), Is.Null);
                }
                foreach (var follower in nodes.Select(t => t.GetComponent<CompanionFollower>()).Where(f => f != null))
                    Assert.That(follower.GetComponent<NpcMapMarker>(), Is.Not.Null, follower.name);
                foreach (var staging in nodes.Select(t => t.GetComponent<DiviniumShardana.Story.WorldStoryPresentation>()).Where(s => s?.CompanionVisual != null))
                    Assert.That(staging.CompanionVisual.GetComponentsInChildren<NpcMapMarker>(true), Is.Empty, "Cutscene doubles do not belong on the map.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
