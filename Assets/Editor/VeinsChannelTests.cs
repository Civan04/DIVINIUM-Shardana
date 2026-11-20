using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsChannelTests
    {
        [TestCase(0,0,.075f,0)]
        [TestCase(0,0,1.5f,0)]
        [TestCase(3,4,1.5f,5)]
        public void FollowerDoesNotWaitForTheMotorsVerticalStep(float x,float z,float height,float expected)
        {
            var measure=typeof(CompanionFollower).GetMethod("TrailDistance",BindingFlags.NonPublic|BindingFlags.Static);
            Assert.That(measure,Is.Not.Null);
            Assert.That((float)measure.Invoke(null,new object[]{Vector3.zero,new Vector3(x,height,z)}),Is.EqualTo(expected).Within(.00001f));
        }
        [TestCase("VeinsChannelStraight")]
        [TestCase("VeinsChannelInlet")]
        [TestCase("VeinsWoodCrossing")]
        [TestCase("VeinsChannelOutlet")]
        public void NativeModelsHaveValidTexturedExports(string model)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab");
            Assert.That(prefab,Is.Not.Null);
            Assert.That(prefab.transform.GetChild(0).localScale.x,Is.EqualTo(-1));
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())
            {
                Assert.That(filter.sharedMesh.uv.Length,Is.EqualTo(filter.sharedMesh.vertexCount));
                Assert.That(filter.sharedMesh.uv.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
            }
            foreach(var renderer in prefab.GetComponentsInChildren<Renderer>())
                Assert.That(renderer.sharedMaterials.All(m=>m!=null&&m.mainTexture!=null),Is.True);
            if(model=="VeinsWoodCrossing")
            {Assert.That(prefab.GetComponent<BoxCollider>().size,Is.EqualTo(new Vector3(3,.16f,2.5f)));Assert.That(prefab.GetComponentsInChildren<MeshCollider>(),Is.Empty);}
            else if(model=="VeinsChannelInlet")
            {
                Assert.That(prefab.GetComponentsInChildren<MeshCollider>(),Is.Empty);
                Assert.That(prefab.GetComponentsInChildren<BoxCollider>().Length,Is.EqualTo(20));
                var bars=prefab.GetComponentsInChildren<MapSightSurface>();
                Assert.That(bars.Length,Is.EqualTo(10));Assert.That(bars.All(b=>!b.BlocksSight&&!b.GetComponent<Collider>().isTrigger),Is.True);
            }
            else Assert.That(prefab.GetComponentsInChildren<MeshCollider>().Length,Is.GreaterThan(0));
        }
        [Test]
        public void BarriersBlockMovementButNotCameraOrMapSight()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                    .Single(t=>t.name==VeinsChannelBuilder.RootName);
                Assert.That(root.position,Is.EqualTo(VeinsChannelBuilder.Origin));
                var edges=root.GetComponentsInChildren<MapSightSurface>().Where(s=>s.gameObject.layer==2).ToArray();
                Assert.That(edges.Length,Is.EqualTo(6));
                foreach(var edge in edges)
                {
                    Assert.That(edge.GetComponent<Collider>().isTrigger,Is.False);
                    Assert.That(edge.BlocksSight,Is.False);
                    Assert.That((Physics.DefaultRaycastLayers&(1<<edge.gameObject.layer)),Is.Zero);
                }
                Assert.That(Physics.GetIgnoreLayerCollision(0,2),Is.False);
                var water=root.Find("Acqua del primo canale");
                Assert.That(water.GetComponent<Collider>(),Is.Null);
                Assert.That(water.GetComponent<Renderer>().sharedMaterial.shader,
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<Shader>("Assets/ThirdParty/InteractiveStylizedWater/Assets/Shaders/StylizedWater.shadergraph")));
                Assert.That(new SerializedObject(root.parent.Find("1 - Sotto l'Arena/Camera asciutta - pianta approvata")
                    .GetComponent<ScenePlayerPlacementBounds>()).FindProperty("requireSupportedGround").boolValue,Is.True);
                var recruitment=root.parent.Find("1 - Sotto l'Arena/Passaggio dopo il reclutamento");
                Assert.That(recruitment.GetComponent<DiviniumShardana.World.WorldMechanismPresentation>(),Is.Null);
                Assert.That(new SerializedObject(recruitment.GetComponent<StoryRouteGateInteractable>())
                    .FindProperty("lockedVisual").objectReferenceValue,Is.SameAs(recruitment.GetChild(0).gameObject));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [TestCase("ChannelCamera")][TestCase("ChannelInletCamera")][TestCase("ChannelOutletCamera")]
        public void CamerasFollowFromWithinTheAuthoredTunnel(string name)
        {
            var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/"+name+".asset");
            Assert.That(profile,Is.Not.Null);Assert.That(profile.WorldOffset.y,Is.InRange(2.5f,3.2f));
            Assert.That(Mathf.Abs(profile.WorldOffset.z),Is.GreaterThan(4));
        }
        [Test]
        public void OldFloorDoesNotRemainUnderTheChannelOrItsWater()
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset");
            var points=mesh.vertices;var indices=mesh.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                var p=(points[indices[i]]+points[indices[i+1]]+points[indices[i+2]])/3;
                Assert.That(VeinsChannelBuilder.RetiredFloor.Any(r=>r.Contains(new Vector2(p.x,p.z))),Is.False,"Old floor still overlaps at "+p);
            }
        }
    }
}
