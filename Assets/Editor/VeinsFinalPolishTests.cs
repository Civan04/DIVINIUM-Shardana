using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsFinalPolishTests
    {
        [TestCase("arrival"),TestCase("collector"),TestCase("gallery"),TestCase("lower")]
        [TestCase("E"),TestCase("G"),TestCase("P"),TestCase("Q")]
        public void EveryWaterTileRetainsEightCentimetresAboveItsFoundedBed(string zone)
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();float drop=VeinsApprovedLayoutBuilder.DrainDistance(zone);
            Assert.That(drop,Is.GreaterThan(0));
            foreach(var tile in layout.water.Single(z=>z.id==zone).tiles)
                Assert.That(tile.yLevel-drop-tile.bed,Is.EqualTo(.08f).Within(.001f),zone+" at "+tile.x+","+tile.y);
            Assert.That(layout.water.Any(z=>z.id=="E_pozze"),Is.False,"No overlapping residual pool mesh.");
        }

        [Test]
        public void GCoveredFeederBelongsToTheNetworkNotTheLocallyDrainedPool()
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();
            Assert.That(layout.water.Single(z=>z.id=="G").tiles.All(t=>t.x>=94),Is.True);
            Assert.That(layout.water.Single(z=>z.id=="collector").tiles.Any(t=>t.x>=91&&t.x<94&&t.y>=161&&t.y<163),Is.True);
        }

        [Test]
        public void WaterfallTracksBothActualWaterLevelsAndDisappearsWhenTheyEqualize()
        {
            var upper=new GameObject("Network",typeof(MeshRenderer));var lower=new GameObject("G",typeof(MeshRenderer));
            var root=new GameObject("Waterfall",typeof(MeshFilter),typeof(MeshRenderer));
            var mesh=new Mesh{vertices=new Vector3[4],uv=new[]{Vector2.up,Vector2.one,Vector2.right,Vector2.zero},triangles=new[]{0,1,2,0,2,3}};
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh=mesh;root.transform.position=new Vector3(0,-2.15f,0);
                var link=root.AddComponent<WorldWaterfallLink>();link.Configure(upper.GetComponent<Renderer>(),-2.15f,lower.GetComponent<Renderer>(),-1.55f,2);
                void Refresh()=>typeof(WorldWaterfallLink).GetMethod("RefreshGeometry",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(link,null);
                Refresh();Assert.That(link.IsFlowVisible,Is.False);
                lower.transform.position=Vector3.down*1.37f;Refresh();Assert.That(link.IsFlowVisible,Is.True);
                var dynamic=root.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(dynamic.bounds.size.z,Is.EqualTo(2).Within(.001f));Assert.That(dynamic.bounds.size.y,Is.EqualTo(.79f).Within(.001f));
                Assert.That(dynamic.vertexCount,Is.GreaterThan(200),"The spillway must not regress to a flat quad.");
                Assert.That(dynamic.bounds.min.x,Is.LessThan(-.5f),"Most of the flow belongs below the existing bank.");
                Assert.That(dynamic.bounds.max.x,Is.LessThanOrEqualTo(.021f),"The flow must not protrude into an exposed curtain.");
                Assert.That(dynamic.normals.All(n=>n.x<0),Is.True,"Flow faces the chamber's west bank.");
                upper.transform.position=Vector3.down*.77f;Refresh();Assert.That(link.IsFlowVisible,Is.False);
                upper.transform.position=lower.transform.position=Vector3.zero;Refresh();Assert.That(link.IsFlowVisible,Is.False,"Restored full state must not show a stale fall.");
                lower.transform.position=Vector3.down*1.37f;Refresh();Assert.That(link.IsFlowVisible,Is.True,"Restored local drain derives from real surface positions.");
                typeof(WorldWaterfallLink).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(link,null);
                Assert.That(root.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(mesh));
                Assert.That(root.GetComponent<Renderer>().enabled,Is.False);
            }
            finally{Object.DestroyImmediate(root);Object.DestroyImmediate(upper);Object.DestroyImmediate(lower);Object.DestroyImmediate(mesh);}
        }

        [Test]
        public void AuthoredSceneKeepsClosedDoorsResidualDrainEndpointsAndCombatVisibility()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var art=all.Single(t=>t.name==VeinsApprovedLayoutBuilder.LayoutName);VeinsApprovedLayoutBuilder.ReadLayout();
                var north=art.Find("Porta chiusa - stanza di servizio settentrionale");var south=art.Find("Porta scenografica opposta alla scorciatoia K");
                Assert.That(Vector3.Distance(north.position,VeinsApprovedLayoutBuilder.At(7.5f,104)),Is.LessThan(.001f));
                Assert.That(Vector3.Dot(north.right,Vector3.right),Is.GreaterThan(.999f));
                Assert.That(Vector3.Distance(south.position,VeinsApprovedLayoutBuilder.At(78,167)),Is.LessThan(.001f));
                Assert.That(Vector3.Dot(south.right,Vector3.forward),Is.GreaterThan(.999f));
                foreach(var motion in all.Select(t=>t.GetComponent<WorldMechanismPresentation>()).Where(m=>m!=null))
                {
                    var parts=new SerializedObject(motion).FindProperty("parts");
                    for(int i=0;i<parts.arraySize;i++)
                    {
                        var part=parts.GetArrayElementAtIndex(i);var target=part.FindPropertyRelative("transform").objectReferenceValue as Transform;
                        if(target==null||!target.name.StartsWith("Acqua - "))continue;
                        float drop=VeinsApprovedLayoutBuilder.DrainDistance(target.name.Substring(8));
                        Assert.That(part.FindPropertyRelative("closedPosition").vector3Value.y-part.FindPropertyRelative("openPosition").vector3Value.y,Is.EqualTo(drop).Within(.001f));
                    }
                }
                foreach(var ambience in all.Select(t=>t.GetComponent<WorldAmbienceAudio>()).Where(a=>a!=null))
                {
                    var serialized=new SerializedObject(ambience);Assert.That(serialized.FindProperty("drainedVolumeMultiplier").floatValue,Is.EqualTo(.18f).Within(.001f));
                    Assert.That(serialized.FindProperty("waterRegionAnchor").objectReferenceValue,Is.Not.Null);
                    Assert.That(serialized.FindProperty("stopAfterFlag").stringValue,Is.Empty);
                }
                var fall=all.Single(t=>t.GetComponent<WorldWaterfallLink>()!=null);
                Assert.That(fall.GetComponentsInChildren<Collider>(),Is.Empty);
                var channel=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");
                Assert.That(fall.GetComponent<Renderer>().sharedMaterial.shader,Is.SameAs(channel.shader));
                Assert.That(ShaderUtil.ShaderHasError(fall.GetComponent<Renderer>().sharedMaterial.shader),Is.False);
                var stage=new SerializedObject(all.Single(t=>t.GetComponent<CombatWorldStage>()!=null).GetComponent<CombatWorldStage>()).FindProperty("explorationVisuals");
                Assert.That(Enumerable.Range(0,stage.arraySize).Any(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue==fall.GetComponent<Renderer>()),Is.True);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void ExistingAmbienceStillStopsOnDrainUnlessResidualSoundWasExplicitlyRequested()
        {
            var go=new GameObject("Default ambience");
            try
            {
                var sound=go.AddComponent<WorldAmbienceAudio>();sound.ConfigureDrain(null,"test");
                Assert.That(new SerializedObject(sound).FindProperty("drainedVolumeMultiplier").floatValue,Is.EqualTo(0));
            }
            finally{Object.DestroyImmediate(go);}
        }
    }
}
