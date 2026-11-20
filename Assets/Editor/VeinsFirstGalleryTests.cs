using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsFirstGalleryTests
    {
        [TestCase("VeinsFirstGallery")][TestCase("VeinsFirstServiceRoom")][TestCase("VeinsSluiceLeaf")]
        [TestCase("VeinsWallCommand")][TestCase("VeinsWallWinch")][TestCase("VeinsFirstDescent")]
        public void ModelsHaveCanonicalSourcesTexturedExportsAndColliders(string name)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+name+".bbmodel"),Is.True);
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab");Assert.That(p,Is.Not.Null);
            if(name=="VeinsWallCommand"||name=="VeinsWallWinch")Assert.That(p.GetComponentsInChildren<Collider>(),Is.Empty,"A small wall control must not push the camera into the player.");
            else Assert.That(p.GetComponentsInChildren<Collider>().Length,Is.GreaterThan(0));
            Assert.That(p.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.mainTexture!=null)),Is.True);
            foreach(var f in p.GetComponentsInChildren<MeshFilter>())Assert.That(f.sharedMesh.uv.All(uv=>float.IsFinite(uv.x)&&float.IsFinite(uv.y)&&uv.x>=0&&uv.x<=1&&uv.y>=0&&uv.y<=1),Is.True);
            if(name=="VeinsSluiceLeaf")Assert.That(p.GetComponentsInChildren<MeshCollider>(),Is.Empty,"Moving parts must have only their controlled blocker.");
        }
        [Test]
        public void DiscoverySupportAndRearmRemainIndependentWithoutASecondObstacle()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root=all.Single(t=>t.name==VeinsFirstGalleryBuilder.RootName);Assert.That(root.position,Is.EqualTo(VeinsFirstGalleryBuilder.Origin));
                var retired=all.Single(t=>t.name=="01 - Pareti, sponde e archi").Cast<Transform>().Where(t=>VeinsFirstGalleryBuilder.Replaced.Any(r=>t.position.x>=r.xMin-.01f&&t.position.x<=r.xMax+.01f&&t.position.z>=r.yMin-.01f&&t.position.z<=r.yMax+.01f));
                Assert.That(retired,Is.Empty,"Retired sector perimeter geometry survived.");
                var supports=all.Select(t=>t.GetComponent<CompanionSupportInteractable>()).Where(s=>s!=null).ToArray();Assert.That(supports.Length,Is.EqualTo(3));
                Assert.That(supports.Count(s=>s.transform.IsChildOf(root)),Is.EqualTo(1),"The First Battito still has just its original support.");
                var action=supports.Single(s=>s.InteractionId==FirstBattitoLayoutMigration.SupportId);
                Assert.That(root.Find("Introduzione al primo Sostenere").GetComponent<DiviniumShardana.World.WorldDialogueTrigger>().Dialogue.ConversationId,Is.EqualTo(VeinsStabilityBuilder.IntroId));
                var supportData=new SerializedObject(action);Assert.That(supportData.FindProperty("migrateLegacyEntranceProgress").boolValue,Is.False);
                Assert.That(supportData.FindProperty("prerequisites.conditions").arraySize,Is.EqualTo(2));
                Assert.That(supportData.FindProperty("prerequisites.conditions").GetArrayElementAtIndex(1).FindPropertyRelative("key").stringValue,Is.EqualTo(VeinsStabilityBuilder.IntroId));
                Assert.That(supportData.FindProperty("prerequisites").FindPropertyRelative("conditions").GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue,Is.EqualTo(ChapterOneVeinsContentBuilder.FirstDiscoveryId));
                var command=root.Find("Comando di riarmo").GetComponent<ContextualWorldInteractable>();var data=new SerializedObject(command);
                Assert.That(data.FindProperty("requireLineOfSight").boolValue,Is.True);
                Assert.That(data.FindProperty("prerequisites").FindPropertyRelative("conditions").arraySize,Is.EqualTo(2));
                var motion=new SerializedObject(root.Find("Sigillo del Primo Battito").GetComponent<WorldMechanismPresentation>());
                Assert.That(motion.FindProperty("parts").arraySize,Is.EqualTo(3));Assert.That(motion.FindProperty("blockGameplayDuringAnimation").boolValue,Is.True);
                var reaction=root.Find("Reazione dopo il riarmo").GetComponent<WorldDialogueTrigger>();Assert.That(new SerializedObject(reaction).FindProperty("waitForMechanism").objectReferenceValue,Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<CameraZone>().Length,Is.EqualTo(4));
                var outline=root.Find("Contorni del vano di servizio");Assert.That(outline.GetComponentsInChildren<LineRenderer>(true).Length,Is.EqualTo(12));Assert.That(outline.GetComponentsInChildren<Collider>(true),Is.Empty);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset");var v=mesh.vertices;var t=mesh.triangles;
                for(int i=0;i<t.Length;i+=3){var p=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;Assert.That(VeinsFirstGalleryBuilder.Replaced.Any(r=>r.Contains(new Vector2(p.x,p.z))),Is.False,"Old shared floor survived at "+p);}
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void OptionalCommandSightCannotActivateThroughAnOpaqueWall()
        {
            var caller=new GameObject("Caller");var action=new GameObject("Command");var wall=new GameObject("Opaque wall");
            try
            {
                caller.transform.position=new Vector3(600,0,0);action.transform.position=new Vector3(600,1,3);wall.transform.position=new Vector3(600,1,1.5f);
                var box=wall.AddComponent<BoxCollider>();box.size=new Vector3(3,3,.6f);
                var command=action.AddComponent<ContextualWorldInteractable>();command.ConfigureLineOfSight(action.transform);
                var method=typeof(ContextualWorldInteractable).GetMethod("HasLineOfSight",BindingFlags.NonPublic|BindingFlags.Instance);
                Physics.SyncTransforms();Assert.That((bool)method.Invoke(command,new object[]{caller}),Is.False);
                box.enabled=false;Physics.SyncTransforms();Assert.That((bool)method.Invoke(command,new object[]{caller}),Is.True);
            }
            finally{Object.DestroyImmediate(caller);Object.DestroyImmediate(action);Object.DestroyImmediate(wall);}
        }
        [Test]
        public void TheFollowingCompanionDoesNotPullTheCameraIntoTheLeader()
        {
            var root=new GameObject("Camera companion fixture");
            try
            {
                var camera=new GameObject("Camera");camera.transform.SetParent(root.transform,false);var controller=camera.AddComponent<ZoneCameraController>();
                var buddy=new GameObject("Companion");buddy.transform.SetParent(root.transform,false);buddy.AddComponent<DiviniumShardana.Party.CompanionFollower>();
                var body=new GameObject("Body");body.transform.SetParent(buddy.transform,false);
                var wall=new GameObject("Wall");wall.transform.SetParent(root.transform,false);
                var ignore=typeof(ZoneCameraController).GetMethod("IsIgnoredObstruction",BindingFlags.Instance|BindingFlags.NonPublic);
                Assert.That((bool)ignore.Invoke(controller,new object[]{body.transform}),Is.True);
                Assert.That((bool)ignore.Invoke(controller,new object[]{wall.transform}),Is.False);
            }
            finally{Object.DestroyImmediate(root);}
        }
        [Test]
        public void WaterKeepsTheBendUVSeamAndUpwardFaces()
        {
            var bend=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/BendWater.asset");var gallery=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/FirstGalleryWater.asset");
            Assert.That(gallery.normals.All(n=>n.y>.99f),Is.True);
            for(int i=0;i<2;i++){Assert.That(Vector3.Distance(bend.vertices[bend.vertexCount-2+i],gallery.vertices[i]),Is.LessThan(.00001f));Assert.That(Vector2.Distance(bend.uv[bend.vertexCount-2+i],gallery.uv[i]),Is.LessThan(.00001f));}
        }
        [TestCase(false)][TestCase(true)]
        public void LegacyRearmOpensOnlyTheNewPrerequisiteWithoutRewards(bool rearmed)
        {
            var data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene");data.bronze=123;
            data.customData.Add(new SaveKeyValue{key=VeinsLayoutSaveMigration.VersionKey,value="2"});data.player.position=new SerializableVector3(new Vector3(-45,0,-22));
            if(rearmed)data.customData.Add(new SaveKeyValue{key="world.exploration.interaction.pz_c1_ven_01",value="1"});
            string party=JsonUtility.ToJson(data.party),inventory=string.Join("|",data.inventory.Select(v=>JsonUtility.ToJson(v)));
            Assert.That(FirstBattitoLayoutMigration.Migrate(data),Is.True);Assert.That(FirstBattitoLayoutMigration.Migrate(data),Is.False);
            Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction."+FirstBattitoLayoutMigration.SupportId),Is.EqualTo(rearmed));
            Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction."+VeinsLayoutSaveMigration.SupportId),Is.False);
            Assert.That(data.player.position.x,Is.EqualTo(rearmed?-15:-22));Assert.That(data.bronze,Is.EqualTo(123));Assert.That(JsonUtility.ToJson(data.party),Is.EqualTo(party));Assert.That(string.Join("|",data.inventory.Select(v=>JsonUtility.ToJson(v))),Is.EqualTo(inventory));
        }
        [Test]
        public void ExistingBendSavesRemainAtTheirPosition()
        {
            var data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene");var p=new Vector3(-31,.03f,-28.5f);data.player.position=new SerializableVector3(p);
            FirstBattitoLayoutMigration.Migrate(data);Assert.That(data.player.position.ToVector3(),Is.EqualTo(p));
        }
        [Test]
        public void LegacyPatrolVictoryKeepsItsReturnRouteEvenWithoutTheOldRearmKey()
        {
            var data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene");
            data.customData.Add(new SaveKeyValue{key="world.exploration.encounter.gf01_veins_patrol",value="1"});
            FirstBattitoLayoutMigration.Migrate(data);
            Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction.pz_c1_ven_01"&&e.value=="1"),Is.True);
            Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction."+FirstBattitoLayoutMigration.SupportId&&e.value=="1"),Is.True);
        }
    }
}
