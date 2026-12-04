using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CrossroadsLandscapeTests
    {
        [Test]
        public void GeographicSurroundingsJoinEveryPlayableEdgeWithoutGapsOrOverlappingTriangles()
        {
            var data=CrossroadsStudyBuilder.Read();var g=data.grid;var s=data.surroundings;
            Assert.That(s.heights.Length,Is.EqualTo(s.x.Length*s.z.Length));
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(CrossroadsStudyBuilder.Data+"/CoastalSurroundings.asset");
            Assert.That(mesh,Is.Not.Null);var vertices=mesh.vertices;var indices=mesh.triangles;
            foreach(var vertex in vertices.Where(v=>v.x>=g.x&&v.x<=g.x+g.columns&&v.z>=g.z&&v.z<=g.z+g.rows&&(v.x==g.x||v.x==g.x+g.columns||v.z==g.z||v.z==g.z+g.rows)))
                Assert.That(vertex.y,Is.EqualTo(CrossroadsStudyBuilder.Height(data,vertex.x,vertex.z)).Within(.0001f),"Visible seam at the physical terrain edge.");
            Assert.That(indices.Length,Is.GreaterThan(1000));
            for(int i=0;i<indices.Length;i+=3){
                var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
                var center=(a+b+c)/3;
                Assert.That(center.x>g.x&&center.x<g.x+g.columns&&center.z>g.z&&center.z<g.z+g.rows,Is.False,"Background overlaps playable ground.");
                Assert.That(Vector3.Cross(b-a,c-a).y,Is.GreaterThan(0),"Degenerate or inverted terrain face.");
            }
            foreach(float x in new[]{g.x,g.x+g.columns})for(int z=0;z<=g.rows;z++)
                Assert.That(CrossroadsStudyBuilder.LandscapeHeight(data,x,g.z+z),Is.EqualTo(CrossroadsStudyBuilder.Height(data,x,g.z+z)).Within(.0001f));
            foreach(float z in new[]{g.z,g.z+g.rows})for(int x=0;x<=g.columns;x++)
                Assert.That(CrossroadsStudyBuilder.LandscapeHeight(data,g.x+x,z),Is.EqualTo(CrossroadsStudyBuilder.Height(data,g.x+x,z)).Within(.0001f));
        }
        [Test]
        public void OceanReachesBeyondTheFarPlaneAndLandEdgesAreInsideFullAtmosphericCover()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var camera=all.Select(t=>t.GetComponent<Camera>()).First(c=>c!=null);
                var water=all.First(t=>t.name=="Mare e stagni - livello di studio").GetComponent<MeshFilter>().sharedMesh.bounds;
                var backdrop=all.First(t=>t.name=="Paesaggio esterno - non percorribile");
                Assert.That(backdrop.GetComponentsInChildren<Collider>(),Is.Empty,"Scenery must not expand the playable world.");
                Assert.That(water.extents.x,Is.GreaterThan(camera.farClipPlane*2));Assert.That(water.extents.z,Is.GreaterThan(camera.farClipPlane*2));
                var s=CrossroadsStudyBuilder.Read().surroundings;var g=CrossroadsStudyBuilder.Read().grid;
                Assert.That(s.z.Last()-(g.z+g.rows),Is.GreaterThan(camera.farClipPlane+16));Assert.That(g.z-s.z.First(),Is.GreaterThan(camera.farClipPlane+16));
                Assert.That(s.x.Last()-(g.x+g.columns),Is.GreaterThan(camera.farClipPlane+16));
                Assert.That(g.x-s.x.First(),Is.GreaterThan(camera.farClipPlane+16));
                var material=backdrop.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(material.shader.name,Is.EqualTo("DIVINIUM/Coastal Ground"));Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void GroundUsesContinuousPathAndShoreWeightsAndDetailsLeaveTheRoutesClear()
        {
            var ground=AssetDatabase.LoadAssetAtPath<Mesh>(CrossroadsStudyBuilder.Data+"/CoastalTerrain.asset");
            Assert.That(ground.subMeshCount,Is.EqualTo(1));Assert.That(ground.colors.Length,Is.EqualTo(ground.vertexCount));
            Assert.That(ground.colors.Count(c=>c.r>.05f&&c.r<.95f),Is.GreaterThan(300),"Paths must blend instead of ending at triangle-sized steps.");
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try{
                var data=CrossroadsStudyBuilder.Read();
                var stones=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.StartsWith("Pietra costiera ")).ToArray();
                Assert.That(stones.Length,Is.EqualTo(85));
                foreach(var stone in stones)Assert.That(CrossroadsStudyBuilder.PathDistance(stone.position),Is.GreaterThanOrEqualTo(3.3f));
                Assert.That(data.points.Select(p=>p.id),Is.EquivalentTo(new[]{"A","B","C","D","E","F"}));
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
