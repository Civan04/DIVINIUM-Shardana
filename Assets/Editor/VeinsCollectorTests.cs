using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsCollectorTests
    {
        [TestCase("VeinsCollectorBasin")]
        [TestCase("VeinsCollectorShell")]
        [TestCase("VeinsCollectorBridge")]
        public void CanonicalNativeModelsHaveTexturedSolidExports(string model)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art + "/Sources/" + model + ".bbmodel"), Is.True);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<MeshCollider>(), Is.Not.Empty);
            Assert.That(prefab.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m != null && m.mainTexture != null)), Is.True);
            Assert.That(prefab.GetComponentsInChildren<MeshFilter>().All(f => f.sharedMesh.uv.All(p => float.IsFinite(p.x) && float.IsFinite(p.y) && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1)), Is.True);
        }

        [Test]
        public void CollectorPreservesNativeProgressionAndRemovesItsRetiredFloor()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root = all.Single(t => t.name == VeinsCollectorBuilder.RootName);
                Assert.That(root.position, Is.EqualTo(CollectorLayoutSaveMigration.Origin));
                Assert.That(root.GetComponent<CollectorLayoutSaveMigration>(), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<CameraZone>().Length, Is.EqualTo(6));
                Assert.That(root.GetComponentsInChildren<Light>().All(l => l.shadows == LightShadows.None), Is.True);
                var d06 = all.Single(t => t.name == "Primo affaccio sul Collettore");
                Assert.That(d06.position, Is.EqualTo(CollectorLayoutSaveMigration.Entry));
                var serialized = new SerializedObject(d06.GetComponent<WorldDialogueTrigger>());
                Assert.That(serialized.FindProperty("dialogue").objectReferenceValue.name, Is.EqualTo("VeinsCollectorView"));
                Assert.That(all.Count(t => t.GetComponent<WorldEncounterActor>() != null), Is.EqualTo(6));
                Assert.That(all.Count(t => t.name.StartsWith("B1 -") || t.name.StartsWith("B2 -") || t.name.StartsWith("B3 -") || t.name.StartsWith("B4 -")), Is.EqualTo(4));
                Assert.That(root.GetComponentsInChildren<WorldPickupInteractable>(), Is.Empty);
                Assert.That(root.Find("Acqua continua del Collettore").GetComponent<Collider>(), Is.Null);
                foreach (var c in root.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("Limite")))
                { Assert.That(c.gameObject.layer, Is.EqualTo(2)); Assert.That(c.GetComponent<MapSightSurface>(), Is.Not.Null); }
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset");
                var v = mesh.vertices; var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var center = (v[indices[i]] + v[indices[i + 1]] + v[indices[i + 2]]) / 3;
                    Assert.That(VeinsCollectorBuilder.Footprint.Contains(new Vector2(center.x, center.z)), Is.False, "Retired D floor remains at " + center);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(-3, -6, true)] [TestCase(8, -8, true)] [TestCase(19, 5, true)]
        [TestCase(8, 2, true)] [TestCase(2, 0, false)] [TestCase(12, 0, false)]
        [TestCase(0, 2, false)]
        public void CurrentGroundUsesDiagonalBridgeAndContinuousBanks(float x, float z, bool expected)
        {
            Assert.That(CollectorLayoutSaveMigration.GroundAt(x, z, out float height), Is.EqualTo(expected));
            Assert.That(height, Is.EqualTo(-1.475f));
            Assert.That(VeinsChannelBuilder.GroundAt(x, z, out _), Is.EqualTo(expected));
        }

        [TestCase(false)] [TestCase(true)]
        public void UnsafeLegacyBridgeAndCheckpointRecoverWithoutRewards(bool won)
        {
            var data = GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene");
            data.player.position = new SerializableVector3(new Vector3(0, -1.5f, 2));
            data.checkpoint = new CheckpointSaveData { valid = true, checkpointId = "original", sceneName = data.sceneName, position = data.player.position };
            if (won) data.customData.Add(new SaveKeyValue { key = "world.exploration.encounter.gf01_veins_patrol", value = "1" });
            int count = data.customData.Count, bronze = data.bronze;
            string party = JsonUtility.ToJson(data.party), inventory = string.Join("|", data.inventory.Select(i => JsonUtility.ToJson(i)));
            Assert.That(CollectorLayoutSaveMigration.Migrate(data), Is.True); Assert.That(CollectorLayoutSaveMigration.Migrate(data), Is.False);
            var expected = won ? CollectorLayoutSaveMigration.Entry : PatrolLayoutSaveMigration.SafeBefore;
            Assert.That(data.player.position.ToVector3(), Is.EqualTo(expected)); Assert.That(data.checkpoint.position.ToVector3(), Is.EqualTo(expected));
            Assert.That(data.customData.Count, Is.EqualTo(count + 1)); Assert.That(data.bronze, Is.EqualTo(bronze));
            Assert.That(JsonUtility.ToJson(data.party), Is.EqualTo(party)); Assert.That(string.Join("|", data.inventory.Select(i => JsonUtility.ToJson(i))), Is.EqualTo(inventory));
        }

        [TestCase(-3, -1.475f, -6)] [TestCase(8, -1.475f, 2)] [TestCase(-24, -3, 23)]
        public void ValidBankBridgeAndOtherEnvironmentsArePreserved(float x, float y, float z)
        {
            var data = GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene");
            var p = new Vector3(x, y, z); data.player.position = new SerializableVector3(p);
            CollectorLayoutSaveMigration.Migrate(data); Assert.That(data.player.position.ToVector3(), Is.EqualTo(p));
        }

        [TestCase(8, 3.6f)] [TestCase(-1.2f, 2)]
        public void LegacyCapsuleClearanceRejectsNewBridgeRailsAndPoolCurbs(float x, float z)
        {
            var data = GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene");
            var point = new Vector3(x, -1.5f, z);
            Assert.That(CollectorLayoutSaveMigration.GroundAt(x, z, out _), Is.True);
            Assert.That(CollectorLayoutSaveMigration.HasLegacyClearance(point), Is.False);
            data.player.position = new SerializableVector3(point);
            data.customData.Add(new SaveKeyValue { key = "world.exploration.encounter.gf01_veins_patrol", value = "1" });
            CollectorLayoutSaveMigration.Migrate(data);
            Assert.That(data.player.position.ToVector3(), Is.EqualTo(CollectorLayoutSaveMigration.Entry));
        }

        [TestCase(16, -1.475f)] [TestCase(20, -.725f)] [TestCase(24, .025f)]
        public void RebuiltShortcutRampHasNoHalfMetreStep(float z, float expected)
        {
            Assert.That(VeinsChannelBuilder.GroundAt(25.5f, z, out float height), Is.True);
            Assert.That(height, Is.EqualTo(expected).Within(.001f));
            Assert.That(VeinsChannelBuilder.GroundAt(30,18,out _),Is.False,"The retired ramp must not remain as a second return.");
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsReturnRamp.prefab"),Is.Not.Null);
        }
    }
}
