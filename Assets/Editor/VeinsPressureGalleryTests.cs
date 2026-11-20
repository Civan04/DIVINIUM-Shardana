using System;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsPressureGalleryTests
    {
        [TestCase(25,8,true,-1.475f)] [TestCase(29,12,true,-1.475f)]
        [TestCase(40,6,false,-1.475f)] [TestCase(28,3,false,-1.475f)]
        [TestCase(54,18,true,-.725f)] [TestCase(25.5f,20,true,-.725f)]
        [TestCase(54,26,true,.025f)] [TestCase(35,26,true,.025f)]
        [TestCase(54,41,true,.025f)] [TestCase(50,48,true,-.725f)]
        public void GroundMatchesBanksRisesAndWater(float x,float z,bool expected,float y)
        { Assert.That(PressureGalleryLayoutSaveMigration.GroundAt(x,z,out float height),Is.EqualTo(expected)); Assert.That(height,Is.EqualTo(y).Within(.001f)); }
        [Test]
        public void LegacyPositionAndCheckpointRecoverWithoutRewardsOrProgressChanges()
        {
            foreach(int phase in new[]{0,1,2})
            {
                var data=Data(new Vector3(40,-1.5f,8));
                if(phase>=1)Mark(data,"interaction.",PressureGalleryLayoutSaveMigration.GalleryId);
                if(phase==2)Mark(data,"encounter.",PressureGalleryLayoutSaveMigration.CheckpointId);
                var previous=data.customData.Select(e=>e.key+"="+e.value).ToArray();
                data.checkpoint=new CheckpointSaveData{valid=true,checkpointId="pressure",sceneName=data.sceneName,position=data.player.position};
                Assert.That(PressureGalleryLayoutSaveMigration.Migrate(data),Is.True);
                var safe=phase==0?PressureGalleryLayoutSaveMigration.SafeBefore:phase==1?PressureGalleryLayoutSaveMigration.SafeJunction:PressureGalleryLayoutSaveMigration.SafeAfter;
                Assert.That(data.player.position.ToVector3(),Is.EqualTo(safe));Assert.That(data.checkpoint.position.ToVector3(),Is.EqualTo(safe));
                Assert.That(data.bronze,Is.EqualTo(77));Assert.That(data.customData.Where(e=>e.key!=PressureGalleryLayoutSaveMigration.VersionKey).Select(e=>e.key+"="+e.value),Is.EqualTo(previous));
                Assert.That(PressureGalleryLayoutSaveMigration.Migrate(data),Is.False);
            }
        }
        [Test]
        public void MigrationDoesNotBypassPatrolAndDoesNotInventTheRemovedSupport()
        {
            var d=Data(new Vector3(42,-1.475f,12));PressureGalleryLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(new Vector3(42,-1.475f,12)));
            d=Data(new Vector3(40,-1.5f,8));d.customData.Clear();PressureGalleryLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(PatrolLayoutSaveMigration.SafeBefore));
            d=Data(new Vector3(40,-1.5f,8));SceneArrivalCoordinator.SetPendingArrival(d,"veins_entry");PressureGalleryLayoutSaveMigration.Migrate(d);Assert.That(d.player.position.ToVector3(),Is.EqualTo(new Vector3(40,-1.5f,8)));
            Assert.That(PressureGalleryLayoutSaveMigration.Owns(19,11),Is.False,"Do not remap the actual Collector.");
            Assert.That(PressureGalleryLayoutSaveMigration.Owns(30,18),Is.True,"Retire the obsolete return ramp.");
        }
        [TestCase(48.5f,false)] [TestCase(48.5f,true)]
        public void LegacyRecoveryDoesNotPlaceThePlayerInsideAClosedMechanism(float x,bool braced)
        {
            var data=Data(new Vector3(x,-1.475f,12));if(braced)Mark(data,"interaction.",VeinsLayoutSaveMigration.SupportId);
            PressureGalleryLayoutSaveMigration.Migrate(data);Assert.That(data.player.position.ToVector3(),Is.EqualTo(PressureGalleryLayoutSaveMigration.SafeBefore));
            Assert.That(data.customData.Any(e=>e.key=="world.exploration.interaction."+PressureGalleryLayoutSaveMigration.GalleryId),Is.False);
        }
        [Test]
        public void SceneHasOneGalleryFourSluiceLeavesAndInternalOnlyWinch()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root=all.Single(t=>t.name==VeinsPressureGalleryBuilder.RootName);
                Assert.That(root.GetComponent<PressureGalleryLayoutSaveMigration>(),Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<CameraZone>(true).Length,Is.EqualTo(VeinsPressureGalleryBuilder.CameraCount));
                foreach(string model in VeinsPressureGalleryBuilder.Models.Take(7))Assert.That(root.Find(model),Is.Not.Null);
                Assert.That(root.Find("VeinsGalleryLegacyLink"),Is.Null,"The provisional final-sector link must be retired.");
                var gate=all.Single(t=>t.name=="Galleria delle Pressioni").GetComponent<WorldMechanismPresentation>();var parts=new SerializedObject(gate).FindProperty("parts");Assert.That(parts.arraySize,Is.EqualTo(4));
                for(int i=0;i<parts.arraySize;i++)
                {
                    var p=parts.GetArrayElementAtIndex(i);Assert.That(p.FindPropertyRelative("closedPosition").vector3Value.y-p.FindPropertyRelative("openPosition").vector3Value.y,Is.EqualTo(3).Within(.001f));
                    if(i%2==0)Assert.That(p.FindPropertyRelative("blocker").objectReferenceValue,Is.Not.Null);
                }
                var shortcut=all.Select(t=>t.GetComponent<WorldShortcutInteractable>()).Single(s=>s!=null&&s.ShortcutId==PressureGalleryLayoutSaveMigration.ShortcutId);
                Assert.That(new SerializedObject(shortcut).FindProperty("requireInnerSide").boolValue,Is.True);Assert.That(shortcut.InteractionTransform.forward.z,Is.LessThan(-.99f));
                var command=all.Select(t=>t.GetComponent<ContextualWorldInteractable>()).Single(a=>a!=null&&a.InteractionId==PressureGalleryLayoutSaveMigration.GalleryId);
                Assert.That(command.transform.position.x,Is.LessThan(48));Assert.That(new SerializedObject(command).FindProperty("dialogue").objectReferenceValue,Is.Null);
                var visual=root.Find("VeinsGalleryRise").GetComponentsInChildren<MeshFilter>(true).Single();Assert.That(visual.GetComponent<MeshCollider>().sharedMesh,Is.Not.SameAs(visual.sharedMesh));
                Assert.That(root.Find("Collisione continua della salita").GetComponent<MeshCollider>().sharedMesh.normals.All(n=>n.y>.95f),Is.True);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        private static GameSaveData Data(Vector3 p){var d=new GameSaveData{sceneName="Chapter01_Veins",bronze=77};d.player.position=new SerializableVector3(p);Mark(d,"encounter.","gf01_veins_patrol");return d;}
        private static void Mark(GameSaveData d,string prefix,string id)=>d.customData.Add(new SaveKeyValue{key="world.exploration."+prefix+id,value="1"});
    }
}
