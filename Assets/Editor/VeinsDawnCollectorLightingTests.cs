using System.Linq;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsDawnCollectorLightingTests
    {
        [Test]
        public void DawnCoversTheOriginalMouthsWithoutAddingTunnelPieces()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);
                var lights=world.Find("Luci artificiali coerenti");
                var thresholds=lights.Cast<Transform>().Where(t=>t.name.StartsWith("Soglia alba R")).ToArray();
                Assert.That(thresholds,Is.Empty);
                var skies=lights.Cast<Transform>().Where(t=>t.name=="Chiarore d'alba").Select(t=>t.GetComponent<MeshRenderer>()).ToArray();
                Assert.That(skies.Length,Is.EqualTo(3));
                foreach(float x in new[]{104f,112,120})foreach(float y in new[]{-9.2f,-7.5f,-5.65f})foreach(float edge in new[]{-1.45f,0,1.45f}){
                    var sky=skies.Single(r=>Mathf.Abs(r.bounds.center.x-(x-45.5f))<.01f);
                    Assert.That(sky.bounds.center.z,Is.EqualTo(119.9f).Within(.01f));
                    Assert.That(sky.bounds.min.y,Is.LessThan(-9.3f));Assert.That(sky.bounds.max.y,Is.GreaterThan(-4));
                    var eye=new Vector3(x-45.5f,-7.7f,116);
                    var aperture=new Vector3(x-45.5f+edge,y,119.5f);
                    var ray=new Ray(eye,aperture-eye);var plane=new Plane(Vector3.back,sky.bounds.center);
                    Assert.That(plane.Raycast(ray,out float distance),Is.True);
                    var point=ray.GetPoint(distance);
                    Assert.That(point.x,Is.InRange(sky.bounds.min.x,sky.bounds.max.x));
                    Assert.That(point.y,Is.InRange(sky.bounds.min.y,sky.bounds.max.y));
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void NineCollectorInlaysStayThinOpaqueAndNonInteractive()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var bands=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.StartsWith("Incisioni luminose")).ToArray();
                Assert.That(bands.Count(t=>t.name.EndsWith(" I")),Is.EqualTo(3));
                Assert.That(bands.Count(t=>t.name.EndsWith(" N")),Is.EqualTo(6));
                foreach(var band in bands){
                    Assert.That(band.GetComponentsInChildren<Collider>(),Is.Empty);
                    var mesh=band.GetComponentInChildren<MeshFilter>().sharedMesh;
                    Assert.That(mesh.bounds.size.x,Is.EqualTo(1.632f).Within(.01f));
                    Assert.That(mesh.bounds.size.y,Is.EqualTo(.69f).Within(.01f));
                    var material=band.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                    Assert.That(material.GetFloat("_Surface"),Is.Zero);Assert.That(material.IsKeywordEnabled("_EMISSION"),Is.True);
                    Assert.That(material.GetColor("_EmissionColor").maxColorComponent,Is.LessThanOrEqualTo(1));
                    var light=band.GetComponentInChildren<Light>();
                    Assert.That(light.shadows,Is.EqualTo(LightShadows.None));Assert.That(light.range,Is.LessThanOrEqualTo(3));
                    Assert.That(light.intensity,Is.LessThanOrEqualTo(1));Assert.That(light.color.b,Is.GreaterThan(light.color.r));
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void AddedLightingPreservesShadowBudgetAndCombatVisibility()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try{
                var roots=scene.GetRootGameObjects();var world=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);
                var lighting=world.Find("Luci artificiali coerenti");
                Assert.That(lighting.GetComponentsInChildren<Light>().Count(l=>l.shadows!=LightShadows.None),Is.EqualTo(1));
                var dawn=lighting.GetComponentsInChildren<Light>().Where(l=>l.name=="Alba oltre la bocca").ToArray();Assert.That(dawn.Length,Is.EqualTo(3));
                foreach(var light in dawn){
                    Assert.That(light.transform.position.z,Is.InRange(116f,118f));
                    Assert.That(light.transform.position.y,Is.InRange(-6.5f,-5.8f));
                    Assert.That(light.range,Is.LessThanOrEqualTo(9));Assert.That(light.intensity,Is.LessThanOrEqualTo(5));
                    Assert.That(light.shadows,Is.EqualTo(LightShadows.None));
                }
                var stage=new SerializedObject(roots.SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single()).FindProperty("explorationVisuals");
                var hidden=Enumerable.Range(0,stage.arraySize).Select(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();
                Assert.That(lighting.GetComponentsInChildren<Renderer>().All(r=>hidden.Contains(r)),Is.True);
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
