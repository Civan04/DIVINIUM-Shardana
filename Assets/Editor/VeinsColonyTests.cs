using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsColonyTests
    {
        private const string PatrolFlag = "world.exploration.encounter.gf01_veins_patrol";
        private static readonly string[] Models = { "VeinsColonyRoom", "VeinsColonyChannel", "VeinsBlobPantry", "VeinsColonyWestRamp", "VeinsColonyReturn" };

        [Serializable] private sealed class Kit { public Encounter[] encounters; public Chest dryChest; }
        [Serializable] private sealed class Encounter { public string id, enemyId, rewardItemId; public int count, rewardQuantity; }
        [Serializable] private sealed class Chest { public string pickupId, itemId; public int quantity, bronze; }

        [TestCase("VeinsColonyRoom")]
        [TestCase("VeinsColonyChannel")]
        [TestCase("VeinsBlobPantry")]
        [TestCase("VeinsColonyWestRamp")]
        [TestCase("VeinsColonyReturn")]
        public void FiveNativeModelsRetainSourcesTexturedExportsAndSolidMeshColliders(string model)
        {
            Assert.That(VeinsColonyBuilder.Models, Is.EqualTo(Models));
            foreach (string extension in new[] { ".obj", ".mtl" })
                Assert.That(File.Exists(VeinsDungeonBuilder.Art + "/Exports/" + model + extension), Is.True, model + extension);
            Assert.That(File.Exists(VeinsDungeonBuilder.Art + "/Sources/" + model + ".bbmodel"), Is.True);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filters, Is.Not.Empty);
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                Assert.That(mesh, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(mesh), Does.EndWith("/" + model + ".obj"));
                Assert.That(mesh.triangles, Is.Not.Empty);
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.All(p => float.IsFinite(p.x) && float.IsFinite(p.y) && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1), Is.True);
                Assert.That(filter.GetComponent<MeshCollider>(), Is.Not.Null);
                Assert.That(filter.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(mesh));
                Assert.That(filter.GetComponent<MeshCollider>().isTrigger, Is.False);
            }
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (var material in renderers.SelectMany(r => r.sharedMaterials))
            {
                Assert.That(material, Is.Not.Null);
                Assert.That(material.mainTexture, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(material.mainTexture), Is.Not.Empty);
                Assert.That(material.shader.name, Does.Not.Contain("Error"));
            }
        }

        [Test]
        public void SceneRetainsSixEncountersFourOriginalChestsAndOnlySixNewCameraZones()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root = all.Single(t => t.name == VeinsColonyBuilder.RootName);
                Assert.That(root.position, Is.EqualTo(new Vector3(-31, -3, 1)));
                Assert.That(root.position, Is.EqualTo(ColonyLayoutSaveMigration.Origin));
                Assert.That(root.GetComponent<ColonyLayoutSaveMigration>(), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<CameraZone>(true).Length, Is.EqualTo(6));
                Assert.That(all.Single(t => t.name == VeinsDungeonBuilder.RootName).GetComponentsInChildren<CameraZone>(true).Length, Is.EqualTo(VeinsFinalSectorBuilder.TotalCameraCount));
                foreach (string model in Models)
                {
                    var instance = root.Find(model);
                    Assert.That(instance, Is.Not.Null, model);
                    Assert.That(instance.position, Is.EqualTo(root.position));
                    Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(instance.gameObject),
                        Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab")));
                }
                var encounters = all.Select(t => t.GetComponent<WorldEncounterActor>()).Where(a => a != null).ToArray();
                Assert.That(encounters.Select(a => a.WorldEncounterId), Is.EquivalentTo(new[] {
                    "gf01_veins_patrol", "gf01_veins_colony", "gf01_veins_blob", "gf01_veins_checkpoint", "gf01_veins_maintenance_elite", "gf01_veins_outlet_guard" }));
                var kit = JsonUtility.FromJson<Kit>(File.ReadAllText(VeinsBestiaryContentBuilder.ContractPath));
                foreach (var contract in kit.encounters)
                {
                    var actor = encounters.Single(a => a.WorldEncounterId == contract.id);
                    Assert.That(actor.Encounter.TotalEnemyCount, Is.EqualTo(contract.count));
                    Assert.That(actor.Encounter.Enemies.All(e => e.Enemy.EnemyId == contract.enemyId), Is.True);
                    Assert.That(actor.PersistVictory, Is.True);
                    Assert.That(actor.Encounter.ItemRewards.Select(r => r.ItemId), Is.EqualTo(string.IsNullOrEmpty(contract.rewardItemId) ? Array.Empty<string>() : new[] { contract.rewardItemId }));
                    Assert.That(actor.Encounter.ItemRewards.Sum(r => r.Quantity), Is.EqualTo(contract.rewardQuantity));
                }
                Assert.That(all.Count(t => t.GetComponent<WorldChestPresentation>() != null), Is.EqualTo(4));
                var pickups = all.Select(t => t.GetComponent<WorldPickupInteractable>()).Where(p => p != null).ToArray();
                Assert.That(pickups.Length, Is.EqualTo(3));
                AssertChest(pickups.Single(p => p.PickupId == ChapterOneVeinsContentBuilder.BandageReserveId.ToLowerInvariant()), "linen_bandage", 2, 0);
                AssertChest(pickups.Single(p => p.PickupId == ChapterOneVeinsContentBuilder.CorePickupId.ToLowerInvariant()), "vein_core", 1, 0);
                AssertChest(pickups.Single(p => p.PickupId == kit.dryChest.pickupId), kit.dryChest.itemId, kit.dryChest.quantity, kit.dryChest.bronze);
                Assert.That(root.GetComponentsInChildren<WorldPickupInteractable>(true), Is.Empty);
                var colony = encounters.Single(a => a.WorldEncounterId == "gf01_veins_colony");
                var blob = encounters.Single(a => a.WorldEncounterId == "gf01_veins_blob");
                Assert.That(colony.transform.position, Is.EqualTo(new Vector3(-29.4f, -2.975f, 5.5f)));
                Assert.That(root.GetComponentInChildren<VeinsColonyService>(true).transform.position, Is.EqualTo(colony.transform.position));
                Assert.That(blob.transform.position, Is.EqualTo(new Vector3(-23.9f, -2.975f, 24.2f)));
                var visual = blob.transform.Find("Presenza visibile");
                Assert.That(visual.localPosition, Is.EqualTo(new Vector3(-1.25f, 0, 0)));
                Assert.That(visual.position.x, Is.EqualTo(-25.15f).Within(.001f));
                Assert.That(ColonyLayoutSaveMigration.GroundAt(visual.position.x, visual.position.z, out _), Is.True, "The current mannequin must stand on the dry edge, not span the water.");
                Assert.That(new SerializedObject(colony).FindProperty("hideWhenActivationConditionsFail").boolValue, Is.True);
                Assert.That(encounters.Where(a => a != colony).All(a => !new SerializedObject(a).FindProperty("hideWhenActivationConditionsFail").boolValue), Is.True, "Visibility opt-in must not change patrols or other encounters.");
                var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/VeinsQuietWaters.asset");
                Assert.That(quest.Rewards.FixedExperience, Is.Zero);
                Assert.That(quest.Rewards.ExpectedLevelExperienceFraction, Is.Zero);
                Assert.That(quest.Rewards.Bronze, Is.Zero);
                Assert.That(quest.Rewards.Items, Is.Empty);
                var stage = new SerializedObject(all.Single(t => t.GetComponent<CombatWorldStage>() != null).GetComponent<CombatWorldStage>()).FindProperty("explorationVisuals");
                var hiddenInBattle = Enumerable.Range(0, stage.arraySize).Select(i => stage.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                Assert.That(root.GetComponentsInChildren<Renderer>(true).All(r => hiddenInBattle.Contains(r)), Is.True);
                Assert.That(root.GetComponentsInChildren<Light>(true).All(l => l.shadows == LightShadows.None), Is.True);
                foreach (var edge in root.GetComponentsInChildren<BoxCollider>(true).Where(c => c.name.StartsWith("Limite")))
                {
                    Assert.That(edge.gameObject.layer, Is.EqualTo(2));
                    Assert.That(edge.isTrigger, Is.False);
                    Assert.That(edge.GetComponent<MapSightSurface>(), Is.Not.Null);
                }
                Assert.That(all.Any(t => t.name == "Acqua Colonia" || t.name == "Fondo -29 4"), Is.False);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset");
                var vertices = mesh.vertices; var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var center = (vertices[triangles[i]] + vertices[triangles[i + 1]] + vertices[triangles[i + 2]]) / 3;
                    Assert.That(VeinsColonyBuilder.Replaced.Any(r => r.Contains(new Vector2(center.x, center.z))), Is.False, "Retired E/F floor at " + center);
                }
                var flow = new SerializedObject(root.GetComponent<WorldWaterFlowPresentation>());
                Assert.That(flow.FindProperty("defeatedEncounterId").stringValue, Is.EqualTo("gf01_veins_blob"));
                Assert.That(flow.FindProperty("interactionId").stringValue, Is.Empty);
                Assert.That(flow.FindProperty("gate").objectReferenceValue, Is.Null);
                Assert.That(flow.FindProperty("surfaces").arraySize, Is.EqualTo(1));
                Assert.That(flow.FindProperty("surfaces").GetArrayElementAtIndex(0).objectReferenceValue,
                    Is.SameAs(root.Find("Alimentazione della colonia").GetComponent<Renderer>()));
                var pool = root.Find("Acqua della colonia");
                Assert.That(pool.GetComponent<Renderer>().enabled && pool.gameObject.activeSelf, Is.True);
                Assert.That(pool.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(pool.GetComponentsInChildren<WorldMechanismPresentation>(true), Is.Empty);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(-20, 4, true, -2.975f)] [TestCase(-23.5f, 15, true, -2.975f)]
        [TestCase(-26.5f, 5.5f, false, -2.975f)] [TestCase(-26.5f, 15, false, -2.975f)]
        [TestCase(-26.5f, 24, false, -2.975f)] [TestCase(-26.5f, 21.7f, true, -2.975f)]
        [TestCase(-17, 4, true, -2.975f)] [TestCase(-11.5f, 4, true, -2.225f)]
        [TestCase(-6, 4, true, -1.475f)] [TestCase(0, 14, true, -1.475f)]
        [TestCase(0, 17, true, -2.225f)] [TestCase(0, 20, true, -2.975f)]
        public void NativeGroundAndSharedPathfinderAgree(float x, float z, bool dry, float expected)
        {
            Assert.That(ColonyLayoutSaveMigration.GroundAt(x, z, out float height), Is.EqualTo(dry));
            Assert.That(height, Is.EqualTo(expected).Within(.001f));
            Assert.That(VeinsChannelBuilder.GroundAt(x, z, out float shared), Is.EqualTo(dry));
            Assert.That(shared, Is.EqualTo(expected).Within(.001f));
        }

        [TestCase(false)] [TestCase(true)]
        public void UnsafeLegacyPlayerAndCheckpointRespectPatrolVictoryAndAreIdempotent(bool won)
        {
            foreach (var point in new[] { new Vector3(-25.5f, -3, 5.5f), new Vector3(-26.5f, -3, 15),
                new Vector3(-26.5f, -3, 24), new Vector3(-22.8f, -3, 5.5f), new Vector3(-26.5f, -3, 20.6f), new Vector3(-20, 0, 4) })
            {
                var data = Legacy(point, won); string resources = Resources(data);
                Assert.That(ColonyLayoutSaveMigration.HasLegacyClearance(point) && Mathf.Abs(point.y + 2.975f) < .8f, Is.False);
                var expected = !won ? PatrolLayoutSaveMigration.SafeBefore : point.z >= 19 ? ColonyLayoutSaveMigration.SafePantry : ColonyLayoutSaveMigration.SafeColony;
                Assert.That(ColonyLayoutSaveMigration.Migrate(data), Is.True);
                Assert.That(data.player.position.ToVector3(), Is.EqualTo(expected), point.ToString());
                Assert.That(data.checkpoint.position.ToVector3(), Is.EqualTo(expected));
                Assert.That(Resources(data), Is.EqualTo(resources));
                string migrated = JsonUtility.ToJson(data);
                Assert.That(ColonyLayoutSaveMigration.Migrate(data), Is.False);
                Assert.That(JsonUtility.ToJson(data), Is.EqualTo(migrated));
                Assert.That(data.customData.Count(e => e.key == ColonyLayoutSaveMigration.VersionKey), Is.EqualTo(1));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void ValidDrySavesKeepXZAndNormalizeFloorWithEitherPatrolFlag(bool won)
        {
            foreach (var p in new[] { new Vector3(-20, -3, 4), new Vector3(-23.5f, -3, 15), new Vector3(-26.5f, -3, 21.7f),
                new Vector3(-20, -3, 22), new Vector3(-11.5f, -2.25f, 4), new Vector3(0, -2.25f, 17), new Vector3(-25.15f, -3, 24.2f) })
            {
                var data = Legacy(p, won); string resources = Resources(data);
                Assert.That(ColonyLayoutSaveMigration.HasLegacyClearance(p), Is.True);
                Assert.That(ColonyLayoutSaveMigration.GroundAt(p.x, p.z, out float floor), Is.True);
                var expected = new Vector3(p.x, floor, p.z);
                ColonyLayoutSaveMigration.Migrate(data);
                Assert.That(data.player.position.ToVector3(), Is.EqualTo(expected));
                Assert.That(data.checkpoint.position.ToVector3(), Is.EqualTo(expected));
                Assert.That(Resources(data), Is.EqualTo(resources));
            }
        }

        [Test]
        public void PendingArrivalForeignCheckpointsOutsideFootprintsAndVersionedSavesAreNotRelocated()
        {
            var unsafePoint = new Vector3(-25.5f, -3, 5.5f);
            var data = Legacy(unsafePoint, true);
            SceneArrivalCoordinator.SetPendingArrival(data, "veins_entry");
            ColonyLayoutSaveMigration.Migrate(data);
            Assert.That(data.player.position.ToVector3(), Is.EqualTo(unsafePoint));
            Assert.That(data.checkpoint.position.ToVector3(), Is.EqualTo(ColonyLayoutSaveMigration.SafeColony));
            foreach (bool valid in new[] { false, true })
            {
                data = Legacy(new Vector3(8, -1.475f, 2), false);
                data.checkpoint.valid = valid; data.checkpoint.sceneName = valid ? "AnotherScene" : data.sceneName;
                data.checkpoint.position = new SerializableVector3(unsafePoint);
                ColonyLayoutSaveMigration.Migrate(data);
                Assert.That(data.player.position.ToVector3(), Is.EqualTo(new Vector3(8, -1.475f, 2)));
                Assert.That(data.checkpoint.position.ToVector3(), Is.EqualTo(unsafePoint));
            }
            data = Legacy(unsafePoint, true); data.sceneName = "AnotherScene";
            string original = JsonUtility.ToJson(data);
            Assert.That(ColonyLayoutSaveMigration.Migrate(data), Is.False);
            Assert.That(JsonUtility.ToJson(data), Is.EqualTo(original));
            data = Legacy(unsafePoint, true);
            data.customData.Add(new SaveKeyValue { key = ColonyLayoutSaveMigration.VersionKey, value = "1" });
            original = JsonUtility.ToJson(data);
            Assert.That(ColonyLayoutSaveMigration.Migrate(data), Is.False);
            Assert.That(JsonUtility.ToJson(data), Is.EqualTo(original));
            Assert.That(ColonyLayoutSaveMigration.Migrate(null), Is.False);
        }

        [Test]
        public void ActivationVisibilityIsOptInAndCanRestoreVisualsWithoutDisablingActor()
        {
            var root = new GameObject("Isolated colony activation visibility");
            try
            {
                var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform);
                root.AddComponent<BoxCollider>();
                var actor = root.AddComponent<WorldEncounterActor>();
                actor.Configure("colony_visibility_fixture", null, WorldEncounterTriggerMode.Contact, true, null, null, configuredVisualRoot: visual.transform);
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.ProgressFlag, "colony_test_missing_story_flag");
                var conditions = new StoryConditionSet(); conditions.Configure(StoryConditionMatchMode.All, new[] { condition });
                actor.ConfigureAccess(conditions);
                Assert.That(StoryConditionEvaluator.Evaluate(conditions, StoryConditionContext.ResolveScene()), Is.False);
                Assert.That(new SerializedObject(actor).FindProperty("hideWhenActivationConditionsFail").boolValue, Is.False);
                actor.ConfigureActivationVisibility(false);
                Assert.That(visual.activeSelf, Is.True, "Default preserves existing patrol presentation.");
                actor.ConfigureActivationVisibility(true);
                Assert.That(visual.activeSelf, Is.False);
                Assert.That(actor.enabled && root.activeSelf, Is.True);
                actor.ConfigureAccess(new StoryConditionSet()); actor.ConfigureActivationVisibility(true);
                Assert.That(visual.activeSelf, Is.True);
                Assert.That(actor.enabled && root.activeSelf, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EncounterFlowUsesOnlyItsSourceAndOldConfigureClearsEncounterSource()
        {
            var root = new GameObject("Isolated colony flow configuration");
            try
            {
                var flow = root.AddComponent<WorldWaterFlowPresentation>();
                flow.ConfigureEncounterFlow(null, "gf01_veins_blob", Array.Empty<Renderer>());
                var data = new SerializedObject(flow);
                Assert.That(data.FindProperty("defeatedEncounterId").stringValue, Is.EqualTo("gf01_veins_blob"));
                Assert.That(data.FindProperty("interactionId").stringValue, Is.Empty);
                Assert.That(data.FindProperty("gate").objectReferenceValue, Is.Null);
                flow.Configure(null, "original_mechanism", null, Array.Empty<Renderer>()); data.Update();
                Assert.That(data.FindProperty("defeatedEncounterId").stringValue, Is.Empty);
                Assert.That(data.FindProperty("interactionId").stringValue, Is.EqualTo("original_mechanism"));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void AssertChest(WorldPickupInteractable chest, string item, int quantity, int bronze)
        { Assert.That(chest.ItemId, Is.EqualTo(item)); Assert.That(chest.ItemQuantity, Is.EqualTo(quantity)); Assert.That(chest.Bronze, Is.EqualTo(bronze)); }

        private static GameSaveData Legacy(Vector3 point, bool won)
        {
            var data = GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene"); data.bronze = 123;
            data.player.position = new SerializableVector3(point);
            data.checkpoint = new CheckpointSaveData { valid = true, checkpointId = "unchanged", sceneName = data.sceneName, position = data.player.position };
            data.customData.Add(new SaveKeyValue { key = PatrolFlag, value = won ? "1" : "0" });
            data.customData.Add(new SaveKeyValue { key = "unrelated.colony.test", value = "keep" });
            return data;
        }

        private static string Resources(GameSaveData data) => JsonUtility.ToJson(data.party) + "|" + data.bronze + "|" +
            string.Join("|", data.inventory.Select(e => JsonUtility.ToJson(e))) + "|" + string.Join("|", data.quests.Select(e => JsonUtility.ToJson(e))) + "|" +
            string.Join("|", data.unlockedFlags) + "|" + string.Join("|", data.customData.Where(e => e.key != ColonyLayoutSaveMigration.VersionKey).Select(e => JsonUtility.ToJson(e)));
    }
}
