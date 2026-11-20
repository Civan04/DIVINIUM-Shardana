using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsBendTests
    {
        [Test]
        public void BendReplacesTemporaryOutletWithoutOverlappingOldFloor()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
                var root=all.Single(t=>t.name==VeinsBendBuilder.RootName);
                Assert.That(root.position,Is.EqualTo(VeinsBendBuilder.Origin));
                Assert.That(all.Any(t=>t.name=="Raccordo al blockout del Primo Battito"),Is.False);
                var edges=root.GetComponentsInChildren<MapSightSurface>();Assert.That(edges.Length,Is.EqualTo(24));
                Assert.That(edges.All(e=>e.gameObject.layer==2&&!e.BlocksSight&&!e.GetComponent<Collider>().isTrigger),Is.True);
                var cameras=root.GetComponentsInChildren<CameraZone>();Assert.That(cameras.Length,Is.EqualTo(2));
                Assert.That(cameras.Single(c=>c.name=="Camera uscita est").Profile.WorldOffset,Is.EqualTo(new Vector3(-5.5f,2.8f,0)));
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset");var v=mesh.vertices;var t=mesh.triangles;
                for(int i=0;i<t.Length;i+=3){var p=(v[t[i]]+v[t[i+1]]+v[t[i+2]])/3;Assert.That(VeinsBendBuilder.Footprint.Contains(new Vector2(p.x,p.z)),Is.False,"Old floor overlaps "+p);}
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void WaterIsContinuousAndUsesTheUpstreamShaderAtLowerNoiseDensity()
        {
            var a=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/ChannelWater.asset");
            var b=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/BendWater.asset");
            Assert.That(b,Is.Not.Null);Assert.That(b.normals.All(n=>n.y>.99f),Is.True);
            for(int i=0;i<2;i++)
            {
                var p=a.vertices[i==0?1:2]+VeinsChannelBuilder.Origin;
                Assert.That(Vector3.Distance(p,b.vertices[i]+VeinsBendBuilder.Origin),Is.LessThan(.0001f));
                Assert.That(Vector2.Distance(a.uv[i==0?1:2],b.uv[i]),Is.LessThan(.0001f));
            }
            var m=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");
            Assert.That(m.shader,Is.SameAs(AssetDatabase.LoadAssetAtPath<Shader>("Assets/ThirdParty/InteractiveStylizedWater/Assets/Shaders/StylizedWater.shadergraph")));
            Assert.That(m.GetFloat("_SurfaceScale"),Is.EqualTo(.32f).Within(.0001f));Assert.That(m.GetFloat("_NormalStrength"),Is.LessThan(.02f));
        }
        [TestCase(0)][TestCase(30)][TestCase(60)][TestCase(90)]
        public void ChannelTurnsRightWithoutBecomingWalkableWater(float degrees)
        {
            float a=degrees*Mathf.Deg2Rad;
            foreach(float r in new[]{1.5f,3.75f,6.5f})
            {var p=VeinsBendBuilder.Origin+new Vector3(-r*Mathf.Cos(a),0,r*Mathf.Sin(a));Assert.That(VeinsBendBuilder.GroundAt(p.x,p.z,out _),Is.EqualTo(r!=3.75f));}
        }
        [Test]
        public void NativeBendHasTexturedGeometryAndSolidPhysics()
        {
            var p=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsChannelBend.prefab");Assert.That(p,Is.Not.Null);
            Assert.That(p.GetComponentsInChildren<MeshCollider>().Length,Is.GreaterThan(0));
            foreach(var f in p.GetComponentsInChildren<MeshFilter>())Assert.That(f.sharedMesh.uv.Length,Is.EqualTo(f.sharedMesh.vertexCount));
            Assert.That(p.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.mainTexture!=null)),Is.True);
        }
    }
}
