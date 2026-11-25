using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsConsoleRefinementTests
    {
        [TestCase("B")]
        [TestCase("Q")]
        public void BothCommandsUseTheSameSupportedTerminalAndKeepTheirIds(string room)
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var roots=scene.GetRootGameObjects();string id=room=="B"?ChapterOneVeinsContentBuilder.FirstBattitoId:ChapterOneVeinsContentBuilder.DamId;
                var action=roots.SelectMany(r=>r.GetComponentsInChildren<ContextualWorldInteractable>(true)).Single(a=>a.InteractionId==id.ToLowerInvariant());
                var terminal=action.transform.Find("VeinsConsole");Assert.That(terminal,Is.Not.Null);Assert.That(action.transform.Find("VeinsWallCommand"),Is.Null);
                var body=terminal.GetComponent<BoxCollider>();Assert.That(body,Is.Not.Null);Assert.That(body.isTrigger,Is.False);Assert.That(body.size,Is.EqualTo(VeinsApprovedLayoutBuilder.ConsoleBodySize));
                var renderers=terminal.GetComponentsInChildren<MeshRenderer>();Assert.That(renderers.Length,Is.GreaterThan(0));
                var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                Assert.That(renderers.All(r=>r.sharedMaterials.All(m=>m==material)),Is.True);
                Assert.That(renderers.Min(r=>r.bounds.min.y),Is.EqualTo(room=="B"?0:-4.5f).Within(.025f));
                Assert.That(renderers.Max(r=>r.bounds.max.y)-renderers.Min(r=>r.bounds.min.y),Is.EqualTo(1.86f).Within(.025f));
                Physics.SyncTransforms();var layout=VeinsApprovedLayoutBuilder.ReadLayout();var bounds=body.bounds;
                if(room=="B"){
                    var plan=layout.plan.rooms.Single(r=>r.id=="B");var center=VeinsApprovedLayoutBuilder.At(plan.box[0]+plan.box[2]/2,plan.box[1]+.5f);
                    Assert.That(Vector3.Distance(terminal.position,center),Is.LessThan(.01f));Assert.That(Vector3.Distance(action.transform.position,center+Vector3.up*1.15f),Is.LessThan(.01f));
                    Assert.That(layout.plan.commands.Single(c=>c.id=="B").mount,Is.EqualTo("console"));
                }
                foreach(float x in new[]{bounds.min.x+.035f,bounds.center.x,bounds.max.x-.035f})foreach(float z in new[]{bounds.min.z+.035f,bounds.center.z,bounds.max.z-.035f}){
                    float px=x+45.5f,py=133.5f-z;
                    var ground=layout.ground.FirstOrDefault(t=>px>=t.x&&px<t.x+t.width&&py>=t.y&&py<t.y+t.height);
                    Assert.That(ground,Is.Not.Null);Assert.That(ground.water,Is.Null.Or.Empty);Assert.That(bounds.min.y,Is.EqualTo(ground.floor).Within(.025f));
                }
                Assert.That(terminal.GetComponentsInChildren<Light>(),Is.Empty);
                var stage=new SerializedObject(roots.SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single()).FindProperty("explorationVisuals");
                var hidden=Enumerable.Range(0,stage.arraySize).Select(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();Assert.That(renderers.All(r=>hidden.Contains(r)),Is.True);
                if(room=="B"){var point=new SerializedObject(action).FindProperty("sightPoint").objectReferenceValue as Transform;Assert.That(point,Is.Not.Null);Assert.That(point.position.z,Is.LessThan(terminal.position.z));}
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void ShelvesAreScaledOnlyInTheSceneWithTheirSolidBody()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.DetailRootName);
                Physics.SyncTransforms();
                foreach(var item in VeinsApprovedLayoutBuilder.ReadDetails().items.Where(i=>i.model=="VeinsMaintenanceShelf")){
                    var shelf=root.Find(item.room+"/"+item.id);Assert.That(shelf.localScale,Is.EqualTo(Vector3.one*1.6f));
                    Assert.That(shelf.GetComponent<BoxCollider>().bounds.size.y,Is.EqualTo(1.856f).Within(.01f));
                    Assert.That(shelf.GetComponentsInChildren<MonoBehaviour>().OfType<IInteractable>(),Is.Empty);
                }
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/Veins/VeinsMaintenanceShelf.prefab");Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void NorthernDamSconcesSitBetweenTheThreeMouthsOnFlatMasonry()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);
                var lighting=world.Find("Luci artificiali coerenti");var fixtures=lighting.Cast<Transform>().Where(t=>t.name=="VeinsLamp"&&Mathf.Abs(133.5f-t.position.z-20)<.5f&&t.position.x+45.5f>102&&t.position.x+45.5f<122).ToArray();
                Assert.That(fixtures.Length,Is.EqualTo(2));
                foreach(float x in new[]{108f,116}){
                    var fixture=fixtures.Single(t=>Mathf.Abs(t.position.x+45.5f-x)<.01f);
                    Assert.That(Vector3.Dot(fixture.forward,Vector3.back),Is.GreaterThan(.99f));
                    Assert.That(new[]{104f,112,120}.All(exit=>Mathf.Abs(x-exit)>2.25f),Is.True);
                    Assert.That(lighting.GetComponentsInChildren<Light>().Count(l=>l.name.StartsWith("Luce calda ")&&Vector3.Distance(l.transform.position,fixture.position+Vector3.back*.36f+Vector3.up*.85f)<.02f),Is.EqualTo(1));
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void OnlyTheOriginalArrivalTorchCastsProjectedPointShadows()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var lights=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Where(l=>l.type==LightType.Point&&l.shadows!=LightShadows.None).ToArray();
                Assert.That(lights.Length,Is.EqualTo(1));Assert.That(lights[0].name,Is.EqualTo("Luce calda 0"));
                var room=VeinsApprovedLayoutBuilder.ReadLayout().plan.rooms.Single(r=>r.id=="A");
                Assert.That(lights[0].transform.position.x,Is.InRange(room.box[0]-45.5f,room.box[0]+room.box[2]-45.5f));
                Assert.That(lights[0].transform.position.z,Is.InRange(133.5f-room.box[1]-room.box[3],133.5f-room.box[1]));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
