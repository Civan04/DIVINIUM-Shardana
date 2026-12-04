using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CrossroadsDressingTests
    {
        [Test]
        public void ForestsReplaceMiniaturesAndKeepFullSizeTreesClearOfRoutesAndClearings()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var data=CrossroadsStudyBuilder.Read();var plan=CrossroadsStudyBuilder.ReadDressing();
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(all.Any(t=>t.name.StartsWith("Arbusto di prova")),Is.False);
                var trees=all.Where(t=>t.name.StartsWith("Bosco V")).ToArray();
                Assert.That(trees.Length,Is.GreaterThan(100));
                foreach(var area in plan.forests)Assert.That(trees.Count(t=>t.name.StartsWith("Bosco "+area.id+" -")),Is.GreaterThan(10));
                foreach(var tree in trees){
                    var lods=tree.GetComponent<LODGroup>().GetLODs();Assert.That(lods.Length,Is.EqualTo(3));
                    var renderers=lods[0].renderers;var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    Assert.That(bounds.size.y,Is.InRange(5.99f,14.01f));
                    Assert.That(bounds.min.y,Is.EqualTo(CrossroadsStudyBuilder.LandscapeHeight(data,tree.position.x,tree.position.z)).Within(.03f));
                    Assert.That(CrossroadsStudyBuilder.PathDistance(tree.position),Is.GreaterThanOrEqualTo(plan.pathClearance-.01f));
                    foreach(var c in plan.clearings)Assert.That(Vector2.Distance(new Vector2(tree.position.x,tree.position.z),new Vector2(c.center.x,c.center.z)),Is.GreaterThan(c.radius+1.9f));
                    foreach(var c in plan.camps)Assert.That(Vector2.Distance(new Vector2(tree.position.x,tree.position.z),new Vector2(c.at.x,c.at.z)),Is.GreaterThan(c.radius+1.9f));
                    Assert.That(tree.GetComponent<CapsuleCollider>()!=null,Is.EqualTo(CrossroadsStudyBuilder.Inside(plan.boundary,tree.position)));
                    var crown=tree.GetComponentInChildren<CameraOcclusionVolume>();
                    Assert.That(crown,Is.Not.Null);Assert.That(crown.GetComponent<BoxCollider>().isTrigger,Is.True);
                    foreach(var renderer in renderers.Where(r=>r.name.IndexOf("trunk",System.StringComparison.OrdinalIgnoreCase)<0))
                        Assert.That(crown.GetComponent<BoxCollider>().bounds.Contains(renderer.bounds.center),Is.True);
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void EveryFixedBoundarySegmentHasAContinuousPhysicalBarrier()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var plan=CrossroadsStudyBuilder.ReadDressing();
                var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Confine esplorabile - rocce e collisioni nascoste");
                var barriers=root.Cast<Transform>().Where(t=>t.name.StartsWith("Confine ")).ToArray();
                Assert.That(barriers.Length,Is.EqualTo(plan.boundary.Length-plan.boundaryOpenings.Length));
                foreach(var rock in root.Cast<Transform>().Where(t=>t.name.StartsWith("Affioramento di confine ")))
                    Assert.That(rock.GetComponentsInChildren<MeshCollider>().Any(c=>c.enabled&&!c.isTrigger),Is.True,"Boundary rocks must not be ghost scenery.");
                for(int i=0;i<plan.boundary.Length;i++){
                    if(plan.boundaryOpenings.Contains(i))continue;
                    var edge=barriers.Single(t=>t.name=="Confine "+i);var body=edge.GetComponent<BoxCollider>();
                    Assert.That(body.isTrigger,Is.False);Assert.That(edge.gameObject.layer,Is.EqualTo(2));
                    Assert.That(body.size.z,Is.GreaterThan(Vector3.Distance(plan.boundary[i].Position,plan.boundary[(i+1)%plan.boundary.Length].Position)));
                    Assert.That(body.size.y,Is.GreaterThanOrEqualTo(5));
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void CampsAreGroundedDecorationsWithoutHiddenGameplayOrAudio()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var data=CrossroadsStudyBuilder.Read();var plan=CrossroadsStudyBuilder.ReadDressing();
                var camps=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.StartsWith("Focolare spento -")).ToArray();
                Assert.That(camps.Length,Is.EqualTo(2));
                foreach(var camp in camps){
                    Assert.That(camp.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty);
                    Assert.That(camp.GetComponentsInChildren<Collider>(true),Is.Empty);
                    Assert.That(camp.GetComponentsInChildren<AudioSource>(true),Is.Empty);
                    Assert.That(camp.GetComponentsInChildren<Light>(true),Is.Empty);
                    Assert.That(camp.position.y,Is.EqualTo(CrossroadsStudyBuilder.Height(data,camp.position.x,camp.position.z)+.015f).Within(.001f));
                    Assert.That(CrossroadsStudyBuilder.Inside(plan.boundary,camp.position),Is.True);
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void StudyHasOneRealJonahFollowerAndNoSaveSessionOrCompanionFootsteps()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var follower=all.Select(t=>t.GetComponent<CompanionFollower>()).Single(v=>v!=null);
                Assert.That(follower.CharacterId,Is.EqualTo("jonah"));Assert.That(follower.Presenter,Is.Not.Null);
                Assert.That(follower.GetComponentsInChildren<WorldFootstepAudio>(true),Is.Empty);
                Assert.That(all.Select(t=>t.GetComponent<GameSaveSession>()).Any(v=>v!=null),Is.False);
                var party=all.Select(t=>t.GetComponent<PartyRosterComponent>()).Single(v=>v!=null);
                Assert.That(party.CharacterCatalog.Find("jonah"),Is.Not.Null);
                var serialized=new SerializedObject(party).FindProperty("startingParty");
                Assert.That(serialized.arraySize,Is.EqualTo(2));
                Assert.That(serialized.GetArrayElementAtIndex(0).stringValue,Is.EqualTo("kaelo"));
                Assert.That(serialized.GetArrayElementAtIndex(1).stringValue,Is.EqualTo("jonah"));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void ExistingFlockConditionsAndMaimoniDialogueRemainTheSourceOfTruth()
        {
            var study=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            var original=EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try{
                var a=study.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var b=original.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var gate=a.Select(t=>t.GetComponent<StoryRouteGateInteractable>()).Single(t=>t!=null);
                var source=b.Select(t=>t.GetComponent<StoryRouteGateInteractable>()).Single(t=>t!=null&&t.GateId==gate.GateId);
                Assert.That(gate.GateId,Is.EqualTo("gf01_salinas_flock"));
                Assert.That(JsonUtility.ToJson(gate.OpenConditions),Is.EqualTo(JsonUtility.ToJson(source.OpenConditions)));
                var road=a.Single(t=>t.name=="Strada per Maimoni chiusa").GetComponent<NpcDialogueInteractable>();
                Assert.That(road.DefaultDialogue,Is.EqualTo(b.Single(t=>t.name=="Strada per Maimoni chiusa").GetComponent<NpcDialogueInteractable>().DefaultDialogue));
            }finally{EditorSceneManager.ClosePreviewScene(original);EditorSceneManager.ClosePreviewScene(study);}
        }
    }
}
