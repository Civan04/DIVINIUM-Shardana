using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class AtlantisLandmarkTests
    {
        [Test]
        public void NativeCityHasOneCompleteOpaqueTexturedThreeDimensionalMesh()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisLandmarkBuilder.Landmark);
            Assert.That(prefab,Is.Not.Null);Assert.That(prefab.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(prefab.GetComponentsInChildren<SpriteRenderer>(true),Is.Empty);
            var renderers=prefab.GetComponentsInChildren<MeshRenderer>(true);Assert.That(renderers.Length,Is.EqualTo(1));
            Assert.That(prefab.GetComponent<LODGroup>(),Is.Null);
            foreach(var renderer in renderers){
                Assert.That(renderer.sharedMaterial.renderQueue,Is.LessThan(2500));
                Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"),Is.Not.Null);
                var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.bounds.size.y,Is.GreaterThan(36));Assert.That(mesh.bounds.size.z,Is.GreaterThan(40));
                int nativeTriangles=File.ReadLines(AtlantisLandmarkBuilder.Art+"/Exports/AtlantisLandmark.obj")
                    .Where(line=>line.StartsWith("f ")).Sum(line=>line.Split(new[]{' ','\t'},System.StringSplitOptions.RemoveEmptyEntries).Length-3);
                Assert.That(mesh.triangles.Length,Is.EqualTo(nativeTriangles*3),"Every native exported polygon must survive import and triangulation.");
                Assert.That(mesh.normals.Length,Is.EqualTo(mesh.vertexCount));Assert.That(mesh.uv.Length,Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.All(v=>v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
                Assert.That(mesh.normals.All(n=>n.sqrMagnitude>.98f&&n.sqrMagnitude<1.02f),Is.True);
            }
            var texture=new Texture2D(2,2);
            try{texture.LoadImage(File.ReadAllBytes(AtlantisLandmarkBuilder.Art+"/Textures/AtlantisPalette.png"));Assert.That(texture.GetPixels32().All(p=>p.a==255),Is.True);}
            finally{Object.DestroyImmediate(texture);}
        }
        [Test]
        public void StudyUsesTheSharedLandmarkAtTheExistingAnchorAndBridgesEndOnDryLand()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(all.Any(t=>t.name.Contains("SOLO INGOMBRO")),Is.False);
                var city=all.Single(t=>t.name=="Atlantide - modello 3D dall'artwork");var data=CrossroadsStudyBuilder.Read();
                Assert.That(Vector3.Distance(city.position,data.atlantide.Position),Is.LessThan(.001f));
                Assert.That(city.localScale,Is.EqualTo(Vector3.one*AtlantisLandmarkBuilder.StudyScale));
                var bridges=city.Cast<Transform>().Where(t=>t.name.StartsWith("Raccordo a terra -")).ToArray();
                Assert.That(bridges.Length,Is.EqualTo(4));
                foreach(var bridge in bridges){
                    var bays=bridge.Cast<Transform>().Where(t=>t.name=="AtlantisCauseway").ToArray();Assert.That(bays,Is.Not.Empty);
                    var end=bays.Last().TransformPoint(Vector3.forward*3.3f);
                    Assert.That(CrossroadsStudyBuilder.LandscapeHeight(data,end.x,end.z),Is.GreaterThanOrEqualTo(.7f));
                    Assert.That(CrossroadsStudyBuilder.Inside(CrossroadsStudyBuilder.ReadDressing().boundary,end),Is.False);
                    Assert.That(bays.All(b=>Mathf.Abs(b.position.y-city.position.y)<.001f),Is.True,"Detached bridge deck.");
                }
                Assert.That(city.GetComponentsInChildren<Collider>(true),Is.Empty,"Landmark must not open a new playable route.");
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void ScenicTreesAreFullHeightAndDoNotEnlargeThePlayableWorld()
        {
            var data=CrossroadsStudyBuilder.Read();var g=data.grid;
            var plan=JsonUtility.FromJson<CrossroadsStudyBuilder.ScenicForestLayout>(File.ReadAllText(CrossroadsStudyBuilder.Data+"/ScenicForestLayout.json"));
            Assert.That(plan.trees.Length,Is.GreaterThan(250));
            foreach(var tree in plan.trees){
                Assert.That(tree.height,Is.InRange(7,13));
                Assert.That(tree.x>g.x-18&&tree.x<g.x+g.columns+18&&tree.z>g.z-18&&tree.z<g.z+g.rows+18,Is.False);
                Assert.That(CrossroadsStudyBuilder.LandscapeHeight(data,tree.x,tree.z),Is.GreaterThanOrEqualTo(.6f));
                Assert.That(tree.y,Is.EqualTo(CrossroadsStudyBuilder.ScenicHeight(data,tree.x,tree.z)).Within(.0001f));
            }
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Continuita boschiva esterna - solo paesaggio");
                Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(root.GetComponentsInChildren<MeshRenderer>().All(r=>r.shadowCastingMode==ShadowCastingMode.Off),Is.True);
                Assert.That(root.GetComponentsInChildren<MeshRenderer>().Length,Is.LessThan(plan.trees.Length));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void ReliefChangesOnlyDistantDrySceneryAndKeepsTheCoastAndGridSeams()
        {
            var data=CrossroadsStudyBuilder.Read();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(CrossroadsStudyBuilder.Data+"/CoastalSurroundings.asset");
            Assert.That(mesh.vertices.Max(v=>v.y),Is.GreaterThan(10));
            foreach(var p in mesh.vertices){
                float original=CrossroadsStudyBuilder.LandscapeHeight(data,p.x,p.z);
                if(original<.55f)Assert.That(p.y,Is.EqualTo(original).Within(.0001f),"Do not fill water to disguise scenery limits.");
                Assert.That(p.y,Is.EqualTo(CrossroadsStudyBuilder.ScenicHeight(data,p.x,p.z)).Within(.0001f));
            }
        }
    }
}
