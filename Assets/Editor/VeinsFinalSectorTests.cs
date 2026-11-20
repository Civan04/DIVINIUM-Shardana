using System;
using System.IO;
using System.Linq;
using System.Reflection;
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

namespace DiviniumShardana.Editor
{
    public sealed class VeinsFinalSectorTests
    {
        [TestCase(75,48,true,.025f)] [TestCase(44,54,true,-.725f)] [TestCase(44,70,false,-1.475f)]
        [TestCase(36,71,false,-1.475f)] [TestCase(50.6f,70,true,-1.475f)] [TestCase(0,78,true,-1.475f)]
        [TestCase(-10,78,true,-2.225f)] [TestCase(-19.5f,78,true,-2.975f)] [TestCase(-29,77,false,-1.475f)] [TestCase(-38,104,true,-2.975f)]
        public void DryGroundMatchesApprovedPlan(float x,float z,bool expected,float y)
        {Assert.That(FinalVeinsLayoutSaveMigration.GroundAt(x,z,out float floor),Is.EqualTo(expected));Assert.That(floor,Is.EqualTo(y).Within(.001f));}
        [Test]
        public void LegacyNodoRetainsBothSupportsWithoutDuplicatingCompletionOrRewards()
        {
            var d=Data(new Vector3(0,-1.5f,70));Mark(d,"world.puzzle.solved."+FinalVeinsLayoutSaveMigration.NodeId);
            Assert.That(FinalVeinsLayoutSaveMigration.Migrate(d),Is.True);Assert.That(d.player.position.ToVector3(),Is.EqualTo(FinalVeinsLayoutSaveMigration.SafePresidio));
            foreach(string id in new[]{FinalVeinsLayoutSaveMigration.EntrySupportId,FinalVeinsLayoutSaveMigration.ExitSupportId})Assert.That(d.customData.Count(e=>e.key=="world.exploration.interaction."+id),Is.EqualTo(1));
            Assert.That(d.bronze,Is.EqualTo(77));Assert.That(d.customData.Any(e=>e.key=="world.exploration.interaction."+FinalVeinsLayoutSaveMigration.NodeId),Is.False);Assert.That(FinalVeinsLayoutSaveMigration.Migrate(d),Is.False);
        }
        [Test]
        public void MigrationPreservesSafePositionsAndDoesNotOpenNewSupports()
        {
            var d=Data(FinalVeinsLayoutSaveMigration.SafeNode);FinalVeinsLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(FinalVeinsLayoutSaveMigration.SafeNode));
            Assert.That(d.customData.Any(e=>e.key.Contains("node_entry_support")||e.key.Contains("node_exit_support")),Is.False);
            d=Data(new Vector3(50.6f,-1.475f,70));FinalVeinsLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(FinalVeinsLayoutSaveMigration.SafeNode));
            d=Data(new Vector3(75,.025f,48));SceneArrivalCoordinator.SetPendingArrival(d,"veins_entry");FinalVeinsLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(new Vector3(75,.025f,48)));
        }
        [Test]
        public void RecoveryDoesNotBypassThePresidioOrClosedDam()
        {
            var d=Data(new Vector3(-10,-2.225f,78));Mark(d,"world.puzzle.solved."+FinalVeinsLayoutSaveMigration.NodeId);FinalVeinsLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(FinalVeinsLayoutSaveMigration.SafePresidio));
            d=Data(new Vector3(-38,-2.975f,104));Mark(d,"world.puzzle.solved."+FinalVeinsLayoutSaveMigration.NodeId);Mark(d,"world.exploration.encounter.gf01_veins_outlet_guard");FinalVeinsLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(FinalVeinsLayoutSaveMigration.SafeDam));
        }
        [Test]
        public void FogMigrationRetainsKnownInteriorAndLeavesNewMarginsUnseen()
        {
            var d=Data(FinalVeinsLayoutSaveMigration.SafeFork);d.customData.Add(new SaveKeyValue{key="map.discovery.gf01_veins_layout2",value="{\"version\":1,\"resolution\":32,\"discoveredBits\":\""+Convert.ToBase64String(Enumerable.Repeat((byte)255,128).ToArray())+"\"}"});
            FinalVeinsLayoutSaveMigration.Migrate(d);var p=JsonUtility.FromJson<Fog>(d.customData.Single(e=>e.key.StartsWith("map.discovery.")).value);var bytes=Convert.FromBase64String(p.discoveredBits);
            Assert.That((bytes[0]&1)!=0,Is.True);Assert.That((bytes[^1]&128)!=0,Is.False);Assert.That(p.resolution,Is.EqualTo(32));
        }
        [Serializable] private sealed class Fog{public int resolution;public string discoveredBits;}
        [Test]
        public void SupportSightRejectsAnOpaqueWall()
        {
            var root=new GameObject("Sight fixture");try{
                var action=root.AddComponent<CompanionSupportInteractable>();var player=new GameObject("Player");player.transform.SetParent(root.transform);var sight=new GameObject("Sight");sight.transform.SetParent(root.transform);sight.transform.position=new Vector3(2,1,0);action.ConfigureLineOfSight(sight.transform);
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform);wall.transform.position=new Vector3(1,1,0);wall.transform.localScale=new Vector3(.2f,2,2);Physics.SyncTransforms();
                var method=typeof(CompanionSupportInteractable).GetMethod("HasLineOfSight",BindingFlags.NonPublic|BindingFlags.Instance);Assert.That((bool)method.Invoke(action,new object[]{player}),Is.True,"Own children are excluded; use an independent wall below.");
                wall.transform.SetParent(null);try{Physics.SyncTransforms();Assert.That((bool)method.Invoke(action,new object[]{player}),Is.False);}finally{Object.DestroyImmediate(wall);}
            }finally{Object.DestroyImmediate(root);}
        }
        [Test]
        public void SceneHasCanonicalModulesTwoSlabsAndWarmDawnWithoutPrematureExit()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();var root=all.Single(t=>t.name==VeinsFinalSectorBuilder.RootName);
                Assert.That(root.GetComponent<FinalVeinsLayoutSaveMigration>(),Is.Not.Null);Assert.That(root.GetComponentsInChildren<CameraZone>().Length,Is.EqualTo(VeinsFinalSectorBuilder.CameraCount));
                foreach(string model in VeinsFinalSectorBuilder.Models){Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+model+".bbmodel"),Is.True);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab");Assert.That(prefab,Is.Not.Null);foreach(var mesh in prefab.GetComponentsInChildren<MeshFilter>()){Assert.That(mesh.sharedMesh.vertexCount,Is.GreaterThan(0));Assert.That(mesh.sharedMesh.uv.Length,Is.EqualTo(mesh.sharedMesh.vertexCount));}}
                Assert.That(root.GetComponentsInChildren<CompanionSupportInteractable>().Select(s=>s.InteractionId),Is.EquivalentTo(new[]{FinalVeinsLayoutSaveMigration.EntrySupportId,FinalVeinsLayoutSaveMigration.ExitSupportId}));
                Assert.That(all.Single(t=>t.name=="Alba dalla soglia").GetComponent<Light>().color.r,Is.GreaterThan(.9f));Assert.That(all.Single(t=>t.name=="Alba dalla soglia").GetComponent<Light>().color.b,Is.LessThan(.6f));
                Assert.That(all.Select(t=>t.GetComponent<WorldStoryThreshold>()).Single(t=>t!=null).transform.position,Is.EqualTo(new Vector3(-38,-2.975f,106)));
                Assert.That(all.Any(t=>t.name=="Acqua Nodo"||t.name=="Fondo 28 53"||t.name=="VeinsGalleryLegacyLink"),Is.False);
                Assert.That(AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/BocchePanoramaCamera.asset").LookOffset.y,Is.GreaterThanOrEqualTo(1.2f),"The obstruction probe must look above the exterior floor.");Assert.That(all.Single(t=>t.name=="Passaggio dopo il titolo").gameObject.layer,Is.EqualTo(2));
                var motion=all.Single(t=>t.name=="Diga delle Bocche").GetComponent<WorldMechanismPresentation>();var parts=new SerializedObject(motion).FindProperty("parts");Assert.That(parts.arraySize,Is.EqualTo(2),"One persisted result opens pedestrian and hydraulic gates.");
                var stage=all.Select(t=>t.GetComponent<CombatWorldStage>()).Single(t=>t!=null);var visuals=new SerializedObject(stage).FindProperty("explorationVisuals");var registered=Enumerable.Range(0,visuals.arraySize).Select(i=>visuals.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                foreach(var t in new[]{root,all.Single(t=>t.name=="5 - Nodo delle Tre Correnti"),all.Single(t=>t.name=="6 - Bocche, Diga e soglia esterna")})foreach(var renderer in t.GetComponentsInChildren<Renderer>(true))Assert.That(registered,Does.Contain(renderer),"New world geometry must not float in combat.");
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        private static GameSaveData Data(Vector3 p){var d=new GameSaveData{sceneName="Chapter01_Veins",bronze=77};d.player.position=new SerializableVector3(p);Mark(d,"world.exploration.encounter.gf01_veins_checkpoint");return d;}
        private static void Mark(GameSaveData d,string key)=>d.customData.Add(new SaveKeyValue{key=key,value="1"});
        [TestCase(true)] [TestCase(false)]
        public void FailedThresholdCannotRearmFromAnExitContactAlone(bool failed)
        {
            var root=new GameObject("Threshold contact");var player=new GameObject("Player contact");try{
                var threshold=root.AddComponent<WorldStoryThreshold>();var motor=player.AddComponent<PlayerMotor>();var type=typeof(WorldStoryThreshold);var attempted=type.GetField("attempted",BindingFlags.NonPublic|BindingFlags.Instance);attempted.SetValue(threshold,true);type.GetField("<LastError>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(threshold,failed?"Failed storage":null);
                type.GetMethod("OnTriggerExit",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(threshold,new object[]{motor.GetComponent<CharacterController>()});Assert.That((bool)attempted.GetValue(threshold),Is.EqualTo(failed));
            }finally{Object.DestroyImmediate(player);Object.DestroyImmediate(root);}
        }
    }
}
