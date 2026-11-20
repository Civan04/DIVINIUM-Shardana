using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsPatrolTests
    {
        [TestCase("VeinsPatrolGallery")]
        [TestCase("VeinsPatrolCacheRoom")]
        [TestCase("VeinsPatrolConnector")]
        [TestCase("VeinsPatrolGrate")]
        public void CanonicalNativeModelsHaveTexturedExportsAndSolidColliders(string model)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+model+".bbmodel"),Is.True);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab");
            Assert.That(prefab,Is.Not.Null);Assert.That(prefab.GetComponentsInChildren<Collider>(),Is.Not.Empty);
            Assert.That(prefab.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.mainTexture!=null)),Is.True);
            foreach(var f in prefab.GetComponentsInChildren<MeshFilter>())
                Assert.That(f.sharedMesh.uv.All(p=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1),Is.True);
            if(model=="VeinsPatrolGrate")Assert.That(prefab.GetComponentsInChildren<MeshCollider>(),Is.Empty);
        }

        [Test]
        public void NativeSceneRetainsOneBauleAndPatrolWithTheSameContentsAndEncounter()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root=all.Single(t=>t.name==VeinsPatrolBuilder.RootName);
                Assert.That(root.position,Is.EqualTo(PatrolLayoutSaveMigration.Origin));
                var chest=all.Select(t=>t.GetComponent<WorldPickupInteractable>()).Single(c=>c!=null&&c.PickupId==ChapterOneVeinsContentBuilder.BandageReserveId.ToLowerInvariant());
                Assert.That(chest.transform.position,Is.EqualTo(PatrolLayoutSaveMigration.ChestPosition));
                Assert.That(chest.ItemId,Is.EqualTo("linen_bandage"));Assert.That(chest.ItemQuantity,Is.EqualTo(2));Assert.That(chest.Bronze,Is.Zero);
                var patrol=all.Select(t=>t.GetComponent<WorldEncounterActor>()).Single(c=>c!=null&&c.WorldEncounterId=="gf01_veins_patrol");
                Assert.That(patrol.transform.position,Is.EqualTo(PatrolLayoutSaveMigration.PatrolPosition));
                Assert.That(patrol.Encounter.TotalEnemyCount,Is.EqualTo(2));Assert.That(patrol.PersistVictory,Is.True);
                Assert.That(all.Count(t=>t.GetComponent<WorldEncounterActor>()!=null),Is.EqualTo(6));
                var gate=root.Find("Passaggio della Pattuglia");
                Assert.That(new SerializedObject(gate.GetComponent<StoryRouteGateInteractable>()).FindProperty("blockingColliders").arraySize,Is.Zero,
                    "Only the mechanism may disable its blocker, after the grate clears the doorway.");
                Assert.That(new SerializedObject(gate.GetComponent<WorldMechanismPresentation>()).FindProperty("parts").arraySize,Is.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<CameraZone>().Length,Is.EqualTo(5));
                Assert.That(root.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None),Is.True);
                Assert.That(all.Single(t=>t.name==VeinsFirstGalleryBuilder.RootName).position,Is.EqualTo(VeinsFirstGalleryBuilder.Origin));
                Assert.That(root.Find("Acqua continua del presidio").GetComponent<Collider>(),Is.Null);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset");
                var v=mesh.vertices;var indices=mesh.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    var center=(v[indices[i]]+v[indices[i+1]]+v[indices[i+2]])/3;
                    Assert.That(VeinsPatrolBuilder.Replaced.Any(r=>r.Contains(new Vector2(center.x,center.z))),Is.False,"Retired shared floor survived at "+center);
                }
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void TheFiveMetreCacheHasOnlyItsLateralConnectionAndNoWaterInside()
        {
            var origin=PatrolLayoutSaveMigration.Origin;
            bool Dry(float x,float z)=>PatrolLayoutSaveMigration.GroundAt(origin.x+x,origin.z+z,out _);
            Assert.That(Dry(-4.5f,5),Is.True);
            Assert.That(Dry(-1,5),Is.True);
            Assert.That(Dry(-1,2.5f),Is.False);
            Assert.That(Dry(-4.5f,2.4f),Is.False);Assert.That(Dry(-4.5f,7.6f),Is.False);
            Assert.That(Dry(8.25f,5),Is.False);Assert.That(Dry(8.25f,17.75f),Is.True,"The covered connector crosses above the culvert.");
            var water=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/PatrolWater.asset");
            Assert.That(water.normals.All(n=>n.y>.99f),Is.True);
            Assert.That(water.vertices.All(p=>p.x>=7.25f&&p.x<=9.25f),Is.True);
        }

        [TestCase(false,-9.75f,-18)] [TestCase(true,-9.75f,-18)]
        [TestCase(false,-2,-14)] [TestCase(true,-2,-14)]
        [TestCase(false,-22,-22)] [TestCase(true,-22,-22)]
        public void LegacyUnsafePositionsMigrateWithoutGrantingVictoryOrRewards(bool won,float x,float z)
        {
            var data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene");data.bronze=123;
            data.player.position=new SerializableVector3(new Vector3(x,-1.5f,z));
            data.checkpoint=new CheckpointSaveData{valid=true,checkpointId="test",sceneName="Chapter01_Veins",position=data.player.position};
            if(won)data.customData.Add(new SaveKeyValue{key="world.exploration.encounter.gf01_veins_patrol",value="1"});
            string party=JsonUtility.ToJson(data.party),inventory=string.Join("|",data.inventory.Select(v=>JsonUtility.ToJson(v)));
            int count=data.customData.Count;
            Assert.That(PatrolLayoutSaveMigration.Migrate(data),Is.True);Assert.That(PatrolLayoutSaveMigration.Migrate(data),Is.False);
            var expected=won?PatrolLayoutSaveMigration.SafeAfter:PatrolLayoutSaveMigration.SafeBefore;
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(expected));Assert.That(data.checkpoint.position.ToVector3(),Is.EqualTo(expected));
            Assert.That(data.customData.Count,Is.EqualTo(count+1));Assert.That(data.bronze,Is.EqualTo(123));
            Assert.That(JsonUtility.ToJson(data.party),Is.EqualTo(party));Assert.That(string.Join("|",data.inventory.Select(v=>JsonUtility.ToJson(v))),Is.EqualTo(inventory));
        }

        [TestCase(-22,0,-23)] [TestCase(-23,-1.475f,-18)] [TestCase(-15,-1.475f,-14)]
        public void ValidUpperRoomAndNativePatrolSavesAreNotRepositioned(float x,float y,float z)
        {
            var data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene");var point=new Vector3(x,y,z);
            data.player.position=new SerializableVector3(point);PatrolLayoutSaveMigration.Migrate(data);
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(point));
        }

        [TestCase(-24,-20.3f,-1.475f)]
        [TestCase(-22,-23,.025f)]
        public void CurrentFootprintsTakePrecedenceOverRetiredOverlappingRegions(float x,float z,float expected)
        {
            Assert.That(VeinsChannelBuilder.GroundAt(x,z,out float height),Is.True);
            Assert.That(height,Is.EqualTo(expected).Within(.001f));
        }
    }
}
