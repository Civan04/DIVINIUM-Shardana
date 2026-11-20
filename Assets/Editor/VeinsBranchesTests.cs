using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsBranchesTests
    {
        [Serializable]private sealed class Native{public Element[] elements;}
        [Serializable]private sealed class Element{public string name;public float[] from,to;}
        [TestCase("VeinsReserveRoom")][TestCase("VeinsReserveRamp")][TestCase("VeinsDryStore")]
        [TestCase("VeinsDryStoreHall")][TestCase("VeinsObservation")]
        public void NativeSourcesHaveTexturedExportsAndSolidColliders(string name)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+name+".bbmodel"),Is.True);
            foreach(string ext in new[]{".obj",".mtl"})Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Exports/"+name+ext),Is.True);
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab");Assert.That(root,Is.Not.Null);
            var meshes=root.GetComponentsInChildren<MeshFilter>(true);Assert.That(meshes,Is.Not.Empty);
            foreach(var f in meshes){Assert.That(f.sharedMesh.triangles,Is.Not.Empty);Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount));
                Assert.That(f.sharedMesh.uv.All(p=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1),Is.True);
                Assert.That(f.GetComponent<MeshCollider>().sharedMesh,Is.SameAs(f.sharedMesh));Assert.That(f.GetComponent<Renderer>().sharedMaterial.mainTexture,Is.Not.Null);}
        }
        [Test]
        public void CollectorWindowKeepsItsLowerWallAndAddsOnlyTheSupportedOpening()
        {
            var native=JsonUtility.FromJson<Native>(File.ReadAllText(VeinsDungeonBuilder.Art+"/Sources/VeinsCollectorShell.bbmodel"));
            var wall=native.elements.Single(e=>e.name=="North F to S wall mineral stone");
            Assert.That(wall.from,Is.EqualTo(new[]{128f,8.8f,384f}).Within(.001f));
            Assert.That(wall.to,Is.EqualTo(new[]{320f,40.4f,393.6f}).Within(.001f));
            Assert.That(native.elements.Count(e=>e.name.StartsWith("S observation ")),Is.EqualTo(3));
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsCollectorShell.prefab");
            foreach(var mesh in prefab.GetComponentsInChildren<MeshFilter>(true))Assert.That(mesh.GetComponent<MeshCollider>().sharedMesh,Is.SameAs(mesh.sharedMesh));
        }
        [Test]
        public void ThreeBranchesRetainTheSixEncountersFourChestsAndNineLocalCameras()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root=all.Single(t=>t.name==VeinsBranchesBuilder.RootName);
                Assert.That(root.GetComponent<BranchesLayoutSaveMigration>(),Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<CameraZone>(true).Length,Is.EqualTo(9));
                Assert.That(all.Single(t=>t.name==VeinsDungeonBuilder.RootName).GetComponentsInChildren<CameraZone>(true).Length,Is.EqualTo(VeinsFinalSectorBuilder.TotalCameraCount));
                Assert.That(all.Count(t=>t.GetComponent<WorldEncounterActor>()!=null),Is.EqualTo(6));
                Assert.That(all.Count(t=>t.GetComponent<WorldChestPresentation>()!=null),Is.EqualTo(4));
                var pickups=root.GetComponentsInChildren<WorldPickupInteractable>(true);
                Assert.That(pickups.Select(p=>p.PickupId),Is.EquivalentTo(new[]{ChapterOneVeinsContentBuilder.CorePickupId,"gf01_veins_dry_chest"}));
                var core=pickups.Single(p=>p.ItemId=="vein_core");var bandage=pickups.Single(p=>p.ItemId=="linen_bandage");
                Assert.That(core.ItemQuantity,Is.EqualTo(1));Assert.That(bandage.ItemQuantity,Is.EqualTo(1));
                Assert.That(core.Bronze+bandage.Bronze,Is.Zero);Assert.That(core.IsCritical&&bandage.IsCritical,Is.True);
                Assert.That(core.transform.position,Is.EqualTo(new Vector3(8,-4.075f,-26.25f)));
                Assert.That(bandage.transform.position,Is.EqualTo(new Vector3(34.5f,-1.475f,-6)));
                Assert.That(root.GetComponentsInChildren<ContextualWorldInteractable>(true).Length,Is.EqualTo(2));
                Assert.That(root.GetComponentsInChildren<Light>().All(l=>l.shadows==LightShadows.None),Is.True);
                var motion=root.Find("Sfogo Sepolto").GetComponent<WorldMechanismPresentation>();
                var data=new SerializedObject(motion);Assert.That(data.FindProperty("parts").arraySize,Is.EqualTo(1));
                Assert.That(data.FindProperty("closedVisuals").arraySize,Is.Zero);
                var reaction=root.GetComponentsInChildren<WorldDialogueTrigger>(true).Single();
                Assert.That(new SerializedObject(reaction).FindProperty("waitForMechanism").objectReferenceValue,Is.SameAs(motion));
                Assert.That(reaction.Dialogue.ConversationId,Is.EqualTo("gf01_buried_reserve_panel"));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [TestCase(8,-10,false,-1.475f,true)][TestCase(8,-21,false,-2.975f,true)]
        [TestCase(8,-26.25f,false,-4.075f,false)][TestCase(8,-26.25f,true,-4.075f,true)]
        [TestCase(10,-25,true,-3.525f,true)][TestCase(10,-25,false,-2.975f,false)]
        [TestCase(32,-6,false,-1.475f,true)][TestCase(6,16,false,.025f,true)]
        [TestCase(16,16,false,-1.475f,true)][TestCase(16,23,false,-2.975f,false)]
        public void GroundUsesTheNewWalkwaysAndNeverTheRetiredRooms(float x,float z,bool drained,float expected,bool dry)
        {
            bool actual=BranchesLayoutSaveMigration.GroundAt(x,z,drained,out float height);
            Assert.That(actual,Is.EqualTo(dry));if(dry)Assert.That(height,Is.EqualTo(expected).Within(.001f));
        }
        private static GameSaveData Data(Vector3 p,bool won=true,bool drained=false)
        {
            var data=new GameSaveData{sceneName="Chapter01_Veins"};data.player.position=new SerializableVector3(p);
            if(won)data.customData.Add(new SaveKeyValue{key="world.exploration.encounter.gf01_veins_patrol",value="1"});
            if(drained)data.customData.Add(new SaveKeyValue{key="world.exploration.interaction."+BranchesLayoutSaveMigration.DrainId,value="1"});
            data.bronze=77;data.customData.Add(new SaveKeyValue{key="leave.me",value="same"});return data;
        }
        [Test]
        public void ObservationStairsKeepTheirVisualStepsAndUseOneContinuousCollisionRamp()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsBranchesBuilder.RootName);
                var native=JsonUtility.FromJson<Native>(File.ReadAllText(VeinsDungeonBuilder.Art+"/Sources/VeinsObservation.bbmodel"));
                Assert.That(native.elements.Count(e=>e.name.StartsWith("S supported step ")),Is.EqualTo(16));
                var visual=root.Find("VeinsObservation").GetComponentsInChildren<MeshFilter>(true).Single();
                var collision=visual.GetComponent<MeshCollider>().sharedMesh;
                Assert.That(visual.GetComponent<Renderer>().enabled,Is.True);
                Assert.That(collision,Is.Not.SameAs(visual.sharedMesh));
                Assert.That(collision.triangles.Length,Is.LessThan(visual.sharedMesh.triangles.Length));
                var vertices=collision.vertices;var triangles=collision.triangles;
                bool Stair(int index)
                {
                    var p=visual.transform.TransformPoint(vertices[index]);
                    return p.x>=8.999f&&p.x<=14.001f&&p.z>=14.599f&&p.z<=18.001f&&p.y<=.026f;
                }
                for(int i=0;i<triangles.Length;i+=3)Assert.That(Stair(triangles[i])&&Stair(triangles[i+1])&&Stair(triangles[i+2]),Is.False,"A visual riser still blocks the continuous ramp.");
                var ramp=root.Find("Collisione continua della scala");Assert.That(ramp.GetComponent<Renderer>(),Is.Null);
                Assert.That(ramp.GetComponent<MeshCollider>().sharedMesh.normals.All(n=>n.y>.9f),Is.True);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [TestCase(8,-3,-26)][TestCase(30,-1.5f,-14)][TestCase(16,0,23)]
        public void LegacyWaterAndRetiredRoomsRecoverWithoutChangingProgress(float x,float y,float z)
        {
            var data=Data(new Vector3(x,y,z));var old=data.customData.Select(e=>e.key+"="+e.value).ToArray();
            data.checkpoint=new CheckpointSaveData{valid=true,checkpointId="branch",sceneName=data.sceneName,position=data.player.position};
            Assert.That(BranchesLayoutSaveMigration.Migrate(data),Is.True);
            var safe=z>=14?BranchesLayoutSaveMigration.SafeObservation:x>=22?BranchesLayoutSaveMigration.SafeStore:BranchesLayoutSaveMigration.SafeReserve;
            Assert.That(data.player.position.ToVector3(),Is.EqualTo(safe));Assert.That(data.checkpoint.position.ToVector3(),Is.EqualTo(safe));
            Assert.That(data.bronze,Is.EqualTo(77));Assert.That(data.customData.Where(e=>e.key!=BranchesLayoutSaveMigration.VersionKey).Select(e=>e.key+"="+e.value),Is.EqualTo(old));
            Assert.That(BranchesLayoutSaveMigration.Migrate(data),Is.False);
        }
        [Test]
        public void DrainedLegacyBedAndValidBanksKeepTheirCoordinates()
        {
            foreach(var point in new[]{new Vector3(8,-3.8f,-26.25f),new Vector3(12,-3,-22.5f),new Vector3(32,-1.5f,-6)})
            {var d=Data(point,drained:true);BranchesLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.x,Is.EqualTo(point.x));Assert.That(d.player.position.z,Is.EqualTo(point.z));}
        }
        [Test]
        public void UnwonPatrolCannotBeBypassedByLegacyRecovery()
        {
            var d=Data(new Vector3(8,-3,-26),false);BranchesLayoutSaveMigration.Migrate(d);
            Assert.That(d.player.position.ToVector3(),Is.EqualTo(PatrolLayoutSaveMigration.SafeBefore));
        }
        [Test]
        public void NamedArrivalAndForeignCheckpointArePreserved()
        {
            var d=Data(new Vector3(8,-3,-26));SceneArrivalCoordinator.SetPendingArrival(d,"veins_entry");
            d.checkpoint=new CheckpointSaveData{valid=true,checkpointId="foreign",sceneName="Chapter01_Cells",position=d.player.position};
            BranchesLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(new Vector3(8,-3,-26)));
            Assert.That(d.checkpoint.position.ToVector3(),Is.EqualTo(new Vector3(8,-3,-26)));
        }
    }
}
