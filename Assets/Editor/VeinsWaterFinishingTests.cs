using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsWaterFinishingTests
    {
        [TestCase(104),TestCase(112),TestCase(120)]
        public void EachOutletHasContinuousShallowWaterOnItsActualFloor(float centre)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/OutletWater.asset");
            Assert.That(mesh,Is.Not.Null);
            var vertices=mesh.vertices.Where(v=>Mathf.Abs(v.x+45.5f-centre)<1.501f).ToArray();
            Assert.That(vertices.Length,Is.EqualTo(1152));
            Assert.That(vertices.Min(v=>v.x+45.5f),Is.EqualTo(centre-1.5f).Within(.001f));
            Assert.That(vertices.Max(v=>v.x+45.5f),Is.EqualTo(centre+1.5f).Within(.001f));
            Assert.That(vertices.Min(v=>133.5f-v.z),Is.EqualTo(14).Within(.001f));
            Assert.That(vertices.Max(v=>133.5f-v.z),Is.EqualTo(20).Within(.001f));
            foreach(var vertex in vertices)
                Assert.That(vertex.y,Is.EqualTo(VeinsApprovedLayoutBuilder.OutletSurfaceHeight(133.5f-vertex.z)).Within(.001f));
            Assert.That(vertices.All(v=>v.y+9.3f>=.0349f&&v.y+9.3f<=.0801f),Is.True);
            Assert.That(mesh.normals.All(n=>n.y>.99f),Is.True);
        }

        [Test]
        public void OutletFilmMeetsTheDrainedQSurfaceWithoutADepthStep()
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();var q=layout.water.Single(w=>w.id=="Q");
            float y=q.tiles[0].yLevel-VeinsApprovedLayoutBuilder.DrainDistance("Q");
            Assert.That(VeinsApprovedLayoutBuilder.OutletSurfaceHeight(20),Is.EqualTo(y).Within(.001f));
            Assert.That(VeinsApprovedLayoutBuilder.OutletSurfaceHeight(19)+9.3f,Is.EqualTo(.035f).Within(.001f));
        }

        [TestCase("GWaterfall"),TestCase("OutletWater")]
        public void LocalWaterMaterialsReuseTheChosenAssetWithoutWhiteInteractionEmission(string name)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");
            var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/"+name+".mat");
            Assert.That(material.shader,Is.SameAs(source.shader));
            Assert.That(AssetDatabase.GetAssetPath(material.shader),Does.Contain("ThirdParty/InteractiveStylizedWater/"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False);
            Assert.That(material.GetFloat("_InteractionRippleCutoff"),Is.GreaterThan(1));
            Assert.That(material.GetFloat("_WaveAmplitude"),Is.InRange(0,.0021f));
            Assert.That(material.GetFloat("_RefractionStrength"),Is.Zero);
            Assert.That(material.GetColor("_ShallowWater"),Is.EqualTo(source.GetColor("_ShallowWater")));
        }

        [Test]
        public void OutletWaterAddsNoColliderSaveOwnerOrMechanismAndHidesInBattle()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var water=all.Single(t=>t.name==VeinsApprovedLayoutBuilder.OutletWaterName);
                Assert.That(water.GetComponentsInChildren<Collider>(true),Is.Empty);
                Assert.That(water.GetComponents<MonoBehaviour>(),Is.Empty,"The outlet film has no saved state or blocking logic.");
                Assert.That(water.gameObject.layer,Is.EqualTo(4));
                Assert.That(water.GetComponent<MeshFilter>().sharedMesh.vertexCount,Is.EqualTo(3456));
                var stage=new SerializedObject(all.Single(t=>t.GetComponent<CombatWorldStage>()!=null).GetComponent<CombatWorldStage>()).FindProperty("explorationVisuals");
                Assert.That(Enumerable.Range(0,stage.arraySize).Any(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue==water.GetComponent<Renderer>()),Is.True);
                foreach(var motion in all.Select(t=>t.GetComponent<WorldMechanismPresentation>()).Where(m=>m!=null))
                {
                    var parts=new SerializedObject(motion).FindProperty("parts");
                    for(int i=0;i<parts.arraySize;i++)Assert.That(parts.GetArrayElementAtIndex(i).FindPropertyRelative("transform").objectReferenceValue,Is.Not.SameAs(water));
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
