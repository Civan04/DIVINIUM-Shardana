using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsArrivalRoomTests
    {
        [TestCase("VeinsArrivalRoom")]
        [TestCase("VeinsDryConnector")]
        [TestCase("VeinsServiceDoor")]
        public void NativeSourceHasTexturedCollidableExport(string name)
        {
            Assert.That(File.ReadAllText(VeinsDungeonBuilder.Art + "/Sources/" + name + ".bbmodel"), Does.Contain("VeinsArrivalPalette.png"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.transform.GetChild(0).localScale.x, Is.EqualTo(-1));
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.All(p => float.IsFinite(p.x) && float.IsFinite(p.y) && p.x >= 0 && p.y >= 0 && p.x <= 1 && p.y <= 1), Is.True);
                Assert.That(mesh.normals.All(n => float.IsFinite(n.x) && float.IsFinite(n.y) && float.IsFinite(n.z)), Is.True);
                Assert.That(filter.GetComponent<MeshCollider>()?.sharedMesh, Is.SameAs(mesh));
            }
            foreach (var material in prefab.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials))
            {
                Assert.That(material, Is.Not.Null);
                Assert.That(material.mainTexture, Is.Not.Null);
                Assert.That(material.mainTexture.filterMode, Is.EqualTo(FilterMode.Point));
            }
        }

        [Test]
        public void ArrivalUsesTheSameJonahAndLeavesTheOtherMechanismsIntact()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var room = nodes.Single(t => t.name == VeinsArrivalRoomBuilder.RootName);
                Assert.That(room.position, Is.EqualTo(VeinsArrivalRoomBuilder.Origin));
                Assert.That(room.GetComponentsInChildren<MeshCollider>().Length, Is.GreaterThanOrEqualTo(3));
                Assert.That(room.GetComponent<ScenePlayerPlacementBounds>(), Is.Not.Null);
                Assert.That(nodes.Select(t => t.GetComponent<CompanionFollower>()).Count(c => c != null), Is.EqualTo(1));
                Assert.That(nodes.Select(t => t.GetComponent<WorldEncounterActor>()).Count(c => c != null), Is.EqualTo(6));
                Assert.That(nodes.Single(t => t.name == "Arrival - veins_entry").position, Is.EqualTo(VeinsArrivalRoomBuilder.Arrival));
                var intro = room.parent;
                Assert.That(intro.Find("Porta di servizio").position, Is.EqualTo(VeinsArrivalRoomBuilder.DoorInteraction));
                foreach (string obsolete in new[] { "VeinsParatia4", "VeinsArch4", "VeinsDebris", "Porta di servizio/VeinsConsole" })
                    Assert.That(intro.Find(obsolete), Is.Null, obsolete);
                var opening = intro.Find("Incontro con Jonah").GetComponent<WorldDialogueTrigger>();
                Assert.That(new SerializedObject(opening).FindProperty("startOnSceneReady").boolValue, Is.True);
                Assert.That(opening.Dialogue.BlackRevealNodeId, Is.EqualTo("line_1"));
                Assert.That(opening.Dialogue.BlackOpeningHoldDuration, Is.EqualTo(2));
                Assert.That(room.Find("Limite raccordo esterno"), Is.Null, "Retired outer landing must not retain its old collider.");
                var stage = nodes.Select(t => t.GetComponent<CombatWorldStage>()).Single(c => c != null);
                var visuals = new SerializedObject(stage).FindProperty("explorationVisuals");
                var references = Enumerable.Range(0, visuals.arraySize)
                    .Select(i => visuals.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                Assert.That(references.All(r => r != null), Is.True, "Deleted modules left stale battle references.");
                Assert.That(room.GetComponentsInChildren<Renderer>(true).All(r => references.Contains(r)), Is.True,
                    "Arrival room must also hide when the battle stage is active.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ReplacedFloorIsRemovedWithoutChangingOtherSectors()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset");
            var vertices = mesh.vertices;
            var indices = mesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var center = (vertices[indices[i]] + vertices[indices[i+1]] + vertices[indices[i+2]]) / 3;
                foreach (var rectangle in VeinsArrivalRoomCleanup.ReplacedFloors)
                    Assert.That(rectangle.Contains(new Vector2(center.x, center.z)), Is.False, "Old floor under approved room: " + center);
            }
            var copy = Object.Instantiate(mesh);
            try
            {
                VeinsArrivalRoomCleanup.TrimFloor(copy);
                var trimmed = copy.vertices;
                Assert.That(copy.triangles.Select(i => trimmed[i]), Is.EqualTo(indices.Select(i => vertices[i])),
                    "Cleanup must be geometrically idempotent.");
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [TestCase("line_1", true)]
        [TestCase("missing", false)]
        [TestCase("line_0", false)]
        [TestCase("end", false)]
        public void BlackOpeningRequiresAnExistingLaterLine(string reveal, bool valid)
        {
            var source = AssetDatabase.LoadAssetAtPath<DiviniumShardana.Dialogue.DialogueAsset>(
                "Assets/Dialogue/Chapter01/Data/JonahIntroduction.asset");
            var copy = Object.Instantiate(source);
            try
            {
                copy.ConfigureBlackOpening(reveal);
                Assert.That(copy.IsValid(out _), Is.EqualTo(valid));
                copy.ConfigureBlackBackdrop(false);
                Assert.That(copy.BlackRevealNodeId, Is.Null);
                Assert.That(copy.IsValid(out _), Is.True);
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [TestCase("ArrivalCamera")]
        [TestCase("ArrivalConnectorCamera")]
        [TestCase("ArrivalLandingCamera")]
        [TestCase("ArrivalDoorCamera")]
        public void LocalCameraUsesRearFollowInsteadOfTheOldOverheadView(string name)
        {
            var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data + "/" + name + ".asset");
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.WorldOffset.y, Is.InRange(2, 4));
            Assert.That(new Vector2(profile.WorldOffset.x, profile.WorldOffset.z).magnitude, Is.GreaterThan(4));
            Assert.That(profile.LookOffset.y, Is.InRange(.9f, 1.3f));
        }
    }
}
