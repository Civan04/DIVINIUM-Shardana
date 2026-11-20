using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsRefinementTests
    {
        private sealed class RevealFixture:IDisposable
        {
            public readonly GameObject root=new GameObject("Perception presentation fixture");
            public readonly ExplorationStateSaveComponent state;
            public readonly ContextualWorldInteractable action;
            public readonly GameObject visual;
            public RevealFixture(bool perception=true)
            {
                state=root.AddComponent<ExplorationStateSaveComponent>();
                visual=new GameObject("Outline");visual.transform.SetParent(root.transform,false);
                action=root.AddComponent<ContextualWorldInteractable>();
                action.Configure("fixture.reveal",perception,null,null,null,state,visual:visual);
                state.MarkInteractionCompleted("fixture.reveal");
            }
            public void Reveal()=>Invoke("RevealPerception");
            public void Tick(float seconds,bool available=true)=>Invoke("TickPerceptionPreview",seconds,available);
            public void Lifecycle(string message)=>Invoke(message);
            private void Invoke(string name,params object[] values)=>typeof(ContextualWorldInteractable).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(action,values);
            public void Dispose()=>Object.DestroyImmediate(root);
        }

        [Test] public void CompletedDiscoveryDoesNotKeepItsOutlinePermanentlyEnabled()
        {
            using(var f=new RevealFixture())
            {
                Assert.That(f.visual.activeSelf,Is.False);
                f.Reveal();Assert.That(f.visual.activeSelf,Is.True);
                f.Tick(3.9f);Assert.That(f.visual.activeSelf,Is.True);
                f.Tick(.2f);Assert.That(f.visual.activeSelf,Is.False);
                Assert.That(f.action.IsCompleted,Is.True);
            }
        }
        [Test] public void DialogueOrMenuPauseDoesNotConsumeThePreview()
        {
            using(var f=new RevealFixture())
            {f.Reveal();f.Tick(12,false);Assert.That(f.visual.activeSelf,Is.True);f.Tick(4.1f);Assert.That(f.visual.activeSelf,Is.False);}
        }
        [Test] public void RepeatingThePreviewDoesNotGrantOrModifySavedProgress()
        {
            using(var f=new RevealFixture())
            {
                var before=new GameSaveData();f.state.CaptureSave(before);
                f.Reveal();f.Tick(4.1f);f.Reveal();Assert.That(f.visual.activeSelf,Is.True);
                var after=new GameSaveData();f.state.CaptureSave(after);
                Assert.That(JsonUtility.ToJson(after),Is.EqualTo(JsonUtility.ToJson(before)));
            }
        }
        [Test] public void DisablingAndRestoringTheInteractionDoesNotReplayItsPreview()
        {
            using(var f=new RevealFixture())
            {f.Reveal();f.Lifecycle("OnDisable");Assert.That(f.visual.activeSelf,Is.False);f.Lifecycle("OnEnable");Assert.That(f.visual.activeSelf,Is.False);Assert.That(f.action.IsCompleted,Is.True);}
        }
        [Test] public void NonPerceptionVisualsKeepTheirExistingPersistentBehaviour()
        {
            using(var f=new RevealFixture(false)){Assert.That(f.visual.activeSelf,Is.True);f.Tick(20);Assert.That(f.visual.activeSelf,Is.True);}
        }
        [Test] public void RestoringInPlaceClearsOnlyTheTransientPreview()
        {
            using(var f=new RevealFixture())
            {
                var save=new GameSaveData();f.state.CaptureSave(save);
                f.Reveal();Assert.That(f.visual.activeSelf,Is.True);
                f.state.RestoreSave(save);
                Assert.That(f.visual.activeSelf,Is.False);Assert.That(f.action.IsCompleted,Is.True);
                f.Reveal();Assert.That(f.visual.activeSelf,Is.True);
            }
            using(var f=new RevealFixture(false))
            {
                var save=new GameSaveData();f.state.CaptureSave(save);f.state.RestoreSave(save);
                Assert.That(f.visual.activeSelf,Is.True);
            }
        }

        [Test] public void SceneUsesOneTemporaryOwnerForEachPerceptionAndAStationarySafetyBlocker()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var actions=all.Select(t=>t.GetComponent<ContextualWorldInteractable>()).Where(a=>a!=null&&a.IsPerception).ToArray();
                Assert.That(actions.Length,Is.EqualTo(3));
                foreach(var action in actions)
                {
                    var data=new SerializedObject(action);var visual=(GameObject)data.FindProperty("discoveredVisual").objectReferenceValue;
                    Assert.That(visual,Is.Not.Null);Assert.That(visual.activeSelf,Is.False);
                    Assert.That(visual.GetComponent<WorldMechanismPresentation>(),Is.Null);
                    foreach(var owner in all.Select(t=>t.GetComponent<WorldMechanismPresentation>()).Where(p=>p!=null))
                        foreach(string field in new[]{"openVisuals","closedVisuals"})
                        {
                            var list=new SerializedObject(owner).FindProperty(field);
                            for(int i=0;i<list.arraySize;i++)Assert.That(list.GetArrayElementAtIndex(i).objectReferenceValue,Is.Not.SameAs(visual),"Another mechanism controls the temporary outline.");
                        }
                    Assert.That(data.FindProperty("perceptionRevealSeconds").floatValue,Is.EqualTo(4));
                }
                var root=all.Single(t=>t.name==VeinsBranchesBuilder.RootName);
                Assert.That(root.Find("Sfogo Sepolto/VeinsReserveGate"),Is.Null);
                var barrier=root.Find("Sfogo Sepolto/"+VeinsBranchesBuilder.WaterBarrierName);
                Assert.That(barrier.GetComponentsInChildren<Renderer>(true),Is.Empty);
                var motion=new SerializedObject(root.Find("Sfogo Sepolto").GetComponent<WorldMechanismPresentation>());
                Assert.That(motion.FindProperty("parts").arraySize,Is.EqualTo(1));
                var part=motion.FindProperty("parts").GetArrayElementAtIndex(0);
                var moving=(Transform)part.FindPropertyRelative("transform").objectReferenceValue;
                Assert.That(moving.name,Is.EqualTo("Acqua mobile dello Sfogo"));
                Assert.That(part.FindPropertyRelative("blocker").objectReferenceValue,Is.SameAs(barrier.GetComponent<BoxCollider>()));
                Assert.That(part.FindPropertyRelative("openPosition").vector3Value.y,Is.LessThan(part.FindPropertyRelative("closedPosition").vector3Value.y-1.4f));
                Assert.That(Vector3.Dot(root.Find("B3 - Deposito asciutto").forward,Vector3.right),Is.GreaterThan(.99f));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void ArrivalConnectorFloorStillSpansTheFullPortalThickness()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsDryConnector.prefab");
            var instance=Object.Instantiate(prefab);
            try
            {
                instance.transform.position=new Vector3(961,0,955.5f);
                Physics.SyncTransforms();
                var ray=new Ray(new Vector3(964.25f,2,955.5f),Vector3.down);
                var hits=instance.GetComponentsInChildren<MeshCollider>().Select(c=>c.Raycast(ray,out var hit,5)?hit.point.y:float.NaN);
                Assert.That(hits.Any(y=>Mathf.Abs(y-.025f)<.001f),Is.True,"Shortening the visible join must not leave a follower-blocking floor gap.");
            }
            finally{Object.DestroyImmediate(instance);}
        }
        [TestCase("VeinsColonyWestRamp")][TestCase("VeinsColonyReturn")][TestCase("VeinsColonyChannel")]
        [TestCase("VeinsReserveRamp")][TestCase("VeinsDryStoreHall")][TestCase("VeinsObservation")][TestCase("VeinsReserveRoom")]
        [TestCase("VeinsDryConnector")][TestCase("VeinsPatrolCacheRoom")][TestCase("VeinsPatrolConnector")][TestCase("VeinsFirstDescent")]
        [TestCase("VeinsCollectorShell")]
        public void RefinedNativeModelsHaveFiniteTexturedSolidMeshes(string name)
        {
            Assert.That(File.Exists(VeinsDungeonBuilder.Art+"/Sources/"+name+".bbmodel"),Is.True);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab");
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh=filter.sharedMesh;Assert.That(mesh.triangles,Is.Not.Empty);
                Assert.That(filter.GetComponent<MeshCollider>().sharedMesh,Is.SameAs(mesh));
                Assert.That(mesh.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)),Is.True);
                Assert.That(mesh.uv.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&v.x>=0&&v.x<=1&&v.y>=0&&v.y<=1),Is.True);
                var vertices=mesh.vertices;var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)Assert.That(Vector3.Cross(vertices[triangles[i+1]]-vertices[triangles[i]],vertices[triangles[i+2]]-vertices[triangles[i]]).sqrMagnitude,Is.GreaterThan(1e-14f),name+" degenerate triangle "+i);
                Assert.That(filter.GetComponent<Renderer>().sharedMaterial.mainTexture,Is.Not.Null);
            }
        }
        [Test] public void ReserveWaterCoversTheRampMouthWithoutCoveringTheNorthBank()
        {
            var mesh=VeinsBranchesBuilder.CreateReserveWaterMesh();
            try
            {
                var points=mesh.vertices.Select(p=>p+BranchesLayoutSaveMigration.Origin).ToArray();
                var triangles=mesh.triangles;float area=0;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var cross=Vector3.Cross(points[triangles[i+1]]-points[triangles[i]],points[triangles[i+2]]-points[triangles[i]]);
                    Assert.That(cross.y,Is.GreaterThan(0));area+=cross.magnitude*.5f;
                }
                Assert.That(area,Is.EqualTo(26.5f).Within(.001f));
                Assert.That(points.Max(p=>p.z),Is.EqualTo(-23));
                Assert.That(points.Where(p=>p.z> -24.25f).All(p=>p.x>=9&&p.x<=11),Is.True);
                Assert.That(points.All(p=>Mathf.Abs(p.y+3.15f)<.001f),Is.True);
                for(int i=0;i<points.Length;i++)Assert.That(mesh.uv[i],Is.EqualTo(new Vector2((points[i].x-5)*.5f,(points[i].z+28.25f)*.5f)));
                var saved=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/ReserveWater.asset");
                Assert.That(saved.vertices,Is.EqualTo(mesh.vertices));Assert.That(saved.triangles,Is.EqualTo(triangles));
            }
            finally{Object.DestroyImmediate(mesh);}
        }
        [Test] public void ReserveCameraLooksAtThePlayerRatherThanInsideTheRail()
        {
            var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ReserveRoomCamera.asset");
            Assert.That(profile.LookOffset,Is.EqualTo(Vector3.up));
        }
        [Serializable] private sealed class NativeDetails { public Detail[] elements; }
        [Serializable] private sealed class Detail { public string name;public float[] from,to;public DetailFaces faces; }
        [Serializable] private sealed class DetailFaces { public DetailFace north,south,east,west,up,down;public DetailFace[] All=>new[]{north,south,east,west,up,down}; }
        [Serializable] private sealed class DetailFace { public string texture; }
        [TestCase("VeinsReserveRoom","G west localized moss")]
        [TestCase("VeinsReserveRoom","G south drainage inset")]
        [TestCase("VeinsColonyChannel","EF west damp moss")]
        [TestCase("VeinsCollectorShell","North wall bronze fastening")]
        [TestCase("VeinsCollectorShell","North wall occasional moss")]
        [TestCase("VeinsCollectorShell","West wall mineral deposit")]
        [TestCase("VeinsCollectorShell","East wall occasional moss")]
        public void WallDetailsHaveOnlyTheirExposedFace(string model,string name)
        {
            var detail=JsonUtility.FromJson<NativeDetails>(File.ReadAllText(VeinsDungeonBuilder.Art+"/Sources/"+model+".bbmodel")).elements.Single(e=>e.name==name);
            Assert.That(detail.faces.All.Count(f=>!string.IsNullOrEmpty(f?.texture)),Is.EqualTo(1),string.Join(",",detail.faces.All.Select(f=>f?.texture??"<null>")));
            if(name=="EF west damp moss")Assert.That(detail.to[0]/16-31,Is.GreaterThan(-27.49f));
            if(name=="East wall occasional moss")Assert.That(detail.from[2]/16,Is.GreaterThan(11.2f));
            if(name=="G south drainage inset")Assert.That(detail.to[2]/16-31,Is.LessThan(-28.23f));
        }
    }
}
