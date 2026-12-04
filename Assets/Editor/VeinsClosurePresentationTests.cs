using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsClosurePresentationTests
    {
        [Test]
        public void FullCoverageIsAnExactEndpointEvenAfterAnAlmostCoveredFrame()
        {
            var root=new GameObject("Exact handoff",typeof(RectTransform),typeof(CanvasRenderer));
            try
            {
                var mask=root.AddComponent<CombatTransitionMask>();mask.SetCoverage(.9999995f);mask.SetCoverage(1);
                Assert.That(mask.Coverage,Is.EqualTo(1));mask.SetCoverage(0);Assert.That(mask.Coverage,Is.Zero);
            }
            finally{Object.DestroyImmediate(root);}
        }

        [TestCase(EncounterEntranceStyle.Atlantean,640,480)]
        [TestCase(EncounterEntranceStyle.Atlantean,1920,1080)]
        [TestCase(EncounterEntranceStyle.Atlantean,3440,1440)]
        [TestCase(EncounterEntranceStyle.Limarra,640,480)]
        [TestCase(EncounterEntranceStyle.Limarra,1920,1080)]
        [TestCase(EncounterEntranceStyle.Limarra,3440,1440)]
        [TestCase(EncounterEntranceStyle.Blob,640,480)]
        [TestCase(EncounterEntranceStyle.Blob,1920,1080)]
        [TestCase(EncounterEntranceStyle.Blob,3440,1440)]
        [TestCase(EncounterEntranceStyle.InfestedChest,640,480)]
        [TestCase(EncounterEntranceStyle.InfestedChest,1920,1080)]
        [TestCase(EncounterEntranceStyle.InfestedChest,3440,1440)]
        public void EveryEntranceMaskStartsEmptyAndEndsWithExactFullBlackCoverage(EncounterEntranceStyle style,int width,int height)
        {
            var root=new GameObject("Entrance mask",typeof(RectTransform),typeof(CanvasRenderer));
            var mask=root.AddComponent<CombatTransitionMask>();((RectTransform)root.transform).sizeDelta=new Vector2(width,height);
            mask.color=Color.black;
            var populate=typeof(CombatTransitionMask).GetMethod("OnPopulateMesh",BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly);
            var output=new Mesh();
            try
            {
                mask.SetStyle(style);Assert.That(mask.Style,Is.EqualTo(style));
                using(var helper=new VertexHelper())
                {
                    populate.Invoke(mask,new object[]{helper});Assert.That(helper.currentVertCount,Is.Zero);
                    float previous=0;
                    foreach(float p in new[]{.1f,.3f,.5f,.7f,.9f,1f})
                    {
                        mask.SetCoverage(p);populate.Invoke(mask,new object[]{helper});helper.FillMesh(output);
                        float area=Area(output);
                        Assert.That(area,Is.GreaterThan(previous),style+" must close monotonically.");previous=area;
                        Assert.That(output.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)),Is.True);
                    }
                    Assert.That(Area(output),Is.EqualTo(width*height).Within(8));
                    Assert.That(output.colors32.All(c=>c.r==0&&c.g==0&&c.b==0&&c.a==255),Is.True,"No bronze edge may remain at the handoff.");
                }
            }
            finally{Object.DestroyImmediate(output);Object.DestroyImmediate(root);}
        }

        private static float Area(Mesh mesh)
        {
            var v=mesh.vertices;var t=mesh.triangles;float area=0;
            for(int i=0;i<t.Length;i+=3)area+=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).magnitude*.5f;
            return area;
        }

        [TestCase(EncounterEntranceStyle.Atlantean)]
        [TestCase(EncounterEntranceStyle.Limarra)]
        [TestCase(EncounterEntranceStyle.Blob)]
        [TestCase(EncounterEntranceStyle.InfestedChest)]
        public void CancelledEntranceRestoresEveryVisualAndCanRunAgain(EncounterEntranceStyle style)
        {
            var before=GameSettingsStore.Load();var settings=GameSettingsStore.Load();settings.reduceMotion=settings.reduceFlashes=false;
            var root=new GameObject("Entrance");var body=new GameObject("Body");body.transform.SetParent(root.transform);
            var lid=new GameObject("Lid");lid.transform.SetParent(body.transform);lid.transform.localRotation=Quaternion.Euler(3,0,0);
            body.transform.localPosition=new Vector3(1,2,3);body.transform.localScale=new Vector3(.8f,1.1f,.9f);
            var position=body.transform.localPosition;var scale=body.transform.localScale;var rotation=lid.transform.localRotation;
            try
            {
                GameSettingsStore.Save(settings);var entrance=root.AddComponent<CombatEncounterEntrance>();entrance.Configure(style,new[]{body.transform},lid.transform);
                for(int i=0;i<2;i++)
                {
                    var routine=entrance.Play();Assert.That(routine.MoveNext(),Is.True);
                    typeof(CombatEncounterEntrance).GetMethod("ApplyPose",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(entrance,new object[]{.7f});
                    Assert.That(entrance.IsPlaying,Is.True);entrance.Restore();(routine as IDisposable)?.Dispose();
                    Assert.That(entrance.IsPlaying,Is.False);Assert.That(body.transform.localPosition,Is.EqualTo(position));
                    Assert.That(body.transform.localScale,Is.EqualTo(scale));Assert.That(Quaternion.Angle(lid.transform.localRotation,rotation),Is.LessThan(.001f));
                    Assert.DoesNotThrow(entrance.Restore);
                }
            }
            finally{GameSettingsStore.Save(before);Object.DestroyImmediate(root);}
        }

        [TestCase(true,false),TestCase(false,true),TestCase(true,true)]
        public void AccessibilitySkipsTheWorldPrelude(bool reduceMotion,bool reduceFlashes)
        {
            var before=GameSettingsStore.Load();var settings=GameSettingsStore.Load();settings.reduceMotion=reduceMotion;settings.reduceFlashes=reduceFlashes;
            var root=new GameObject("Accessible entrance");
            try
            {
                GameSettingsStore.Save(settings);var entrance=root.AddComponent<CombatEncounterEntrance>();entrance.Configure(EncounterEntranceStyle.Limarra,new[]{root.transform});
                Assert.That(entrance.Play().MoveNext(),Is.False);Assert.That(entrance.IsPlaying,Is.False);
            }
            finally{Object.DestroyImmediate(root);GameSettingsStore.Save(before);}
        }

        [Test]
        public void ArrivalUsesSharedWallDressingAndAllVeinsEncountersHaveExplicitEntrances()
        {
            string source=File.ReadAllText("Assets/Art/Environment/Chapter01/Veins/Sources/VeinsArrivalRoom.bbmodel");
            foreach(string legacy in new[]{"North wall ledge","Local moss","Local sediment","Wall bronze fastening","Settled debris"})Assert.That(source,Does.Not.Contain(legacy));
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var shelf=all.Single(t=>t.name=="a_shelf");Assert.That(shelf.localScale,Is.EqualTo(Vector3.one*VeinsApprovedLayoutBuilder.ShelfWorldScale));
                Assert.That(all.Any(t=>t.name=="a_seep"),Is.True);
                foreach(var actor in all.Select(t=>t.GetComponent<WorldEncounterActor>()).Where(a=>a!=null))
                {
                    var entrance=actor.GetComponent<CombatEncounterEntrance>();Assert.That(entrance,Is.Not.Null,actor.WorldEncounterId);
                    var expected=actor.WorldEncounterId=="gf01_veins_colony"?EncounterEntranceStyle.Limarra:actor.WorldEncounterId=="gf01_veins_blob"?EncounterEntranceStyle.Blob:
                        actor.GetComponent<WorldChestPresentation>()!=null?EncounterEntranceStyle.InfestedChest:EncounterEntranceStyle.Atlantean;
                    Assert.That(entrance.Style,Is.EqualTo(expected),actor.WorldEncounterId);
                    var serialized=new SerializedObject(entrance);var bodies=serialized.FindProperty("bodies");Assert.That(bodies.arraySize,Is.GreaterThan(0));
                    for(int i=0;i<bodies.arraySize;i++)Assert.That(bodies.GetArrayElementAtIndex(i).objectReferenceValue,Is.Not.Null);
                    if(expected==EncounterEntranceStyle.InfestedChest)Assert.That(serialized.FindProperty("lid").objectReferenceValue,Is.Not.Null);
                }
                Assert.That(all.Count(t=>t.GetComponent<CombatEncounterEntrance>()!=null),Is.EqualTo(6));
                var refs=new SerializedObject(all.Single(t=>t.GetComponent<CombatWorldStage>()!=null).GetComponent<CombatWorldStage>()).FindProperty("explorationVisuals");
                Assert.That(Enumerable.Range(0,refs.arraySize).All(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue!=null),Is.True,"Removed A meshes must not leave stale stage references.");
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
