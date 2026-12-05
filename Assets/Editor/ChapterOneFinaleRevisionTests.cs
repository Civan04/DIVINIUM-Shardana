using System;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneFinaleRevisionTests
    {
        private static void Scene(string path,Action<Transform[]> check)
        {var scene=EditorSceneManager.OpenPreviewScene(path);try{check(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray());}finally{EditorSceneManager.ClosePreviewScene(scene);}}
        [Test] public void HousePreparationHasNoMovingBedsAndUsesBlackoutWithApprovedAudio()
        {
            Scene(ChapterOneAlphaClosureBuilder.House,all=>{
                var preparation=all.Select(t=>t.GetComponent<WorldPreparationInteractable>()).Single(p=>p!=null);
                var data=new SerializedObject(preparation);var parts=data.FindProperty("parts");Assert.That(parts.arraySize,Is.EqualTo(2));
                for(int i=0;i<2;i++){var part=parts.GetArrayElementAtIndex(i);Assert.That(part.FindPropertyRelative("closedPosition").vector3Value,Is.EqualTo(part.FindPropertyRelative("openPosition").vector3Value));}
                Assert.That(data.FindProperty("blackout").objectReferenceValue,Is.Not.Null);
                Assert.That(data.FindProperty("clutter").objectReferenceValue,Is.Not.Null);
                var sounds=data.FindProperty("workSounds");Assert.That(sounds.arraySize,Is.EqualTo(3));
                for(int i=0;i<3;i++)Assert.That(AssetDatabase.GetAssetPath(sounds.GetArrayElementAtIndex(i).objectReferenceValue),Does.StartWith("Assets/Audio/World/"));
            });
        }
        [Test] public void BedsLampsAndTableShareTheRoomSymmetryAxis()
        {
            Scene(ChapterOneAlphaClosureBuilder.House,all=>{
                var beds=all.Where(t=>t.name.StartsWith("Giaciglio provvisorio ")).OrderBy(t=>t.position.x).ToArray();
                Assert.That(beds.Length,Is.EqualTo(2));Assert.That(beds.Sum(t=>t.position.x),Is.EqualTo(6).Within(.001));
                Assert.That(beds[0].position.z,Is.EqualTo(beds[1].position.z));
                var lamps=all.Where(t=>t.name=="SaDomuWallLamp").ToArray();Assert.That(lamps.Sum(t=>t.position.x),Is.EqualTo(6).Within(.001));
                Assert.That(all.Single(t=>t.name=="SaDomuTable").position.x,Is.EqualTo(3));
                Assert.That(all.Where(t=>t.name=="Water Mark").SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).All(r=>!r.enabled),Is.True);
            });
        }
        [Test] public void EveningActorsStandAtOppositeEndsOfTheTableWithoutMovingTheSaveActor()
        {
            Scene(ChapterOneAlphaClosureBuilder.House,all=>{
                Assert.That(all.Count(t=>t.GetComponent<ShelterTableau>()!=null),Is.EqualTo(1));
                var lead=all.Single(t=>t.name=="Kaelo - allestimento");var friend=all.Single(t=>t.name=="Jonah - prima serata");
                Assert.That(lead.position.x+friend.position.x,Is.EqualTo(6).Within(.001));
                Assert.That(lead.position.z,Is.EqualTo(friend.position.z));
                // Legacy carriers retain disabled presenters; check the actual rendered actor.
                Assert.That(lead.GetComponentsInChildren<PlayerSpritePresenter>(true).Single(p=>p.enabled).Renderer.transform.position.y,Is.Zero.Within(.001));
                Assert.That(friend.GetComponentsInChildren<PlayerSpritePresenter>(true).Single(p=>p.enabled).Renderer.transform.position.y,Is.Zero.Within(.001));
            });
        }
        [Test] public void ShoreArrivalIsDryAndFacesAtlantis()
        {
            Scene(ChapterOneTerritoryBuilder.ScenePath,all=>{
                var point=all.Single(t=>t.GetComponent<SceneArrivalPoint>()?.ArrivalId==ChapterOneVeinsContentBuilder.ExteriorArrivalId);
                var layout=TerritoryScaleStudyBuilder.Read();var dressing=TerritoryScaleStudyBuilder.ReadDressing();
                Assert.That(point.position.y,Is.GreaterThan(.25f));
                Assert.That(point.position.y-TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,point.position.x,point.position.z),Is.EqualTo(.03f).Within(.002));
                Assert.That(Vector3.Dot(point.forward,Vector3.ProjectOnPlane(layout.cityCentre-point.position,Vector3.up).normalized),Is.GreaterThan(.99f));
                var logo=all.Select(t=>t.GetComponent<ChapterOneTerritoryStage>()).Single(s=>s!=null).WorldLogo;
                Assert.That(logo.sharedMaterial.shader.name,Is.EqualTo("DIVINIUM/Cinematic World Logo"));
            });
        }
        [Test] public void MaimoniWallExtendsOutsideThePlayableWidthAndTheFlockStillExists()
        {
            Scene(ChapterOneTerritoryBuilder.ScenePath,all=>{
                var root=all.Single(t=>t.name=="Maimoni - cancello e mura");
                var walls=root.Cast<Transform>().Where(t=>t.name=="MariErmiRoadWall").ToArray();Assert.That(walls.Length,Is.EqualTo(300));
                Assert.That(walls.Max(t=>t.localPosition.x)-walls.Min(t=>t.localPosition.x),Is.GreaterThan(1180));
                var centres=walls.Where(t=>t.localPosition.x>0).Select(t=>t.localPosition.x).OrderBy(x=>x).ToArray();
                for(int i=1;i<centres.Length;i++)Assert.That(centres[i]-centres[i-1],Is.EqualTo(4).Within(.001),"Wall modules must touch without coplanar overlap.");
                Assert.That(walls.All(t=>t.GetComponentInChildren<MeshCollider>()!=null),Is.True);
                Assert.That(all.Any(t=>t.GetComponent<StoryRouteGateInteractable>()?.GateId=="gf01_salinas_flock"),Is.True);
            });
        }
        [Test] public void ClearingsReuseApprovedVegetationInSharedBatches()
        {
            Scene(ChapterOneTerritoryBuilder.ScenePath,all=>{
                var root=all.Single(t=>t.name==ChapterOneAlphaClosureBuilder.RadureName);
                Assert.That(root.GetComponentsInChildren<TerritoryForestRenderer>().Sum(r=>r.TreeCount),Is.GreaterThan(500));
                Assert.That(root.GetComponentsInChildren<TerritoryGrassRenderer>().Sum(r=>r.Count),Is.GreaterThan(8000));
                Assert.That(root.GetComponentsInChildren<TerritoryForestRenderer>().All(r=>r.PartCount>0&&r.TreeCount<=1023),Is.True);
                Assert.That(root.GetComponentsInChildren<CapsuleCollider>().Length,Is.GreaterThan(300));
            });
        }
    }
}
