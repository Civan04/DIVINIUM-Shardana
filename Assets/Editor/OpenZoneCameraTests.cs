using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class OpenZoneCameraTests
    {
        private sealed class Fixture:IDisposable
        {
            public readonly GameObject Target=new GameObject("Orbit target"),Root=new GameObject("Orbit camera",typeof(Camera));
            public readonly CameraProfile Profile=ScriptableObject.CreateInstance<CameraProfile>();
            public readonly InputActionAsset Controls=ScriptableObject.CreateInstance<InputActionAsset>();
            public readonly ZoneCameraController Rig;
            public readonly OpenZoneCameraOrbit Orbit;
            private readonly float timeScale;
            public Fixture()
            {
                timeScale=Time.timeScale;Time.timeScale=1;
                Profile.Configure(new Vector3(0,4,-7),Vector3.up,55);
                Rig=Root.AddComponent<ZoneCameraController>();Rig.Configure(Target.transform,Profile);Rig.ConfigureOcclusionAvoidance(false,0);
                var map=Controls.AddActionMap("Player");map.AddAction("CameraLook",InputActionType.Value,expectedControlLayout:"Vector2");map.AddAction("CameraDrag",InputActionType.Button);map.AddAction("CameraRecenter",InputActionType.Button);
                Orbit=Root.AddComponent<OpenZoneCameraOrbit>();Orbit.Configure(Profile,Controls);Rig.SnapToActiveProfile();
            }
            public void Dispose(){Object.DestroyImmediate(Root);Object.DestroyImmediate(Target);Object.DestroyImmediate(Profile);Object.DestroyImmediate(Controls);Time.timeScale=timeScale;}
        }
        [Test]
        public void CrownVolumesAreOptInAndDoNotTurnOtherTriggersIntoCameraObstacles()
        {
            using var f=new Fixture();var obstacle=new GameObject("Crown trigger",typeof(BoxCollider));
            try
            {
                obstacle.transform.position=Vector3.Lerp(Vector3.up,f.Profile.WorldOffset,.6f);
                obstacle.GetComponent<BoxCollider>().isTrigger=true;Physics.SyncTransforms();
                f.Rig.ConfigureOcclusionAvoidance(true,Physics.DefaultRaycastLayers);
                f.Rig.ConfigureCameraVolumes(true);f.Rig.SnapToActiveProfile();
                Assert.That(Vector3.Distance(f.Root.transform.position,f.Profile.WorldOffset),Is.LessThan(.001));
                obstacle.AddComponent<CameraOcclusionVolume>();f.Rig.SnapToActiveProfile();
                Assert.That(Vector3.Distance(f.Root.transform.position,Vector3.up),Is.LessThan(5));
                Assert.That(obstacle.GetComponent<BoxCollider>().isTrigger,Is.True);
                f.Rig.ConfigureCameraVolumes(false);f.Rig.SnapToActiveProfile();
                Assert.That(Vector3.Distance(f.Root.transform.position,f.Profile.WorldOffset),Is.LessThan(.001));
            }
            finally{Object.DestroyImmediate(obstacle);}
        }
        [Test]
        public void OrbitDoesNotFollowTheCharactersFacingAndPreservesTheProfileAsset()
        {
            using var f=new Fixture();var initial=f.Profile.WorldOffset;
            f.Orbit.Rotate(new Vector2(280,0),true,.016f);f.Rig.SnapToActiveProfile();
            var offset=f.Root.transform.position-f.Target.transform.position;float yaw=f.Orbit.Yaw;
            f.Target.transform.rotation=Quaternion.Euler(0,170,0);f.Target.transform.position=Vector3.forward*4;
            f.Rig.SnapToActiveProfile();
            Assert.That(f.Orbit.Yaw,Is.EqualTo(yaw).Within(.001));
            Assert.That(Vector3.Distance(f.Root.transform.position-f.Target.transform.position,offset),Is.LessThan(.001));
            Assert.That(f.Profile.WorldOffset,Is.EqualTo(initial));
        }
        [Test]
        public void PitchIsClampedAndMouseDeltaIsNotMultipliedByFrameDuration()
        {
            using var f=new Fixture();float yaw=f.Orbit.Yaw;
            f.Orbit.Rotate(new Vector2(100,10000),true,.001f);float first=Mathf.DeltaAngle(yaw,f.Orbit.Yaw);
            Assert.That(f.Orbit.Pitch,Is.EqualTo(14));
            yaw=f.Orbit.Yaw;f.Orbit.Rotate(new Vector2(100,-10000),true,.04f);
            Assert.That(Mathf.DeltaAngle(yaw,f.Orbit.Yaw),Is.EqualTo(first).Within(.001));
            Assert.That(f.Orbit.Pitch,Is.EqualTo(48));
        }
        [Test]
        public void StickRotationUsesSecondsAndCannotJumpAfterALongFrame()
        {
            using var f=new Fixture();float yaw=f.Orbit.Yaw;
            f.Orbit.Rotate(Vector2.right,false,.02f);
            Assert.That(Mathf.DeltaAngle(yaw,f.Orbit.Yaw),Is.EqualTo(2.5f).Within(.001));
            yaw=f.Orbit.Yaw;f.Orbit.Rotate(Vector2.right,false,2);
            Assert.That(Mathf.DeltaAngle(yaw,f.Orbit.Yaw),Is.EqualTo(6.25f).Within(.001));
        }
        [Test]
        public void AuthoredCameraZoneOverridesOrbitWithoutErasingThePlayersAngle()
        {
            using var f=new Fixture();var root=new GameObject("Authored zone");var fixedProfile=ScriptableObject.CreateInstance<CameraProfile>();
            try
            {
                f.Orbit.Rotate(new Vector2(150,30),true,.016f);float yaw=f.Orbit.Yaw;
                fixedProfile.Configure(new Vector3(5,3,0),Vector3.up,60);
                var zone=root.AddComponent<CameraZone>();zone.Configure(fixedProfile,f.Rig,10);f.Rig.EnterZone(zone);f.Rig.SnapToActiveProfile();
                Assert.That(f.Orbit.CanOrbit,Is.False);f.Orbit.Rotate(new Vector2(800,0),true,.016f);
                Assert.That(f.Orbit.Yaw,Is.EqualTo(yaw));Assert.That(Vector3.Distance(f.Root.transform.position,fixedProfile.WorldOffset),Is.LessThan(.001));
                f.Rig.ExitZone(zone);f.Rig.SnapToActiveProfile();Assert.That(f.Orbit.CanOrbit,Is.True);Assert.That(f.Orbit.Yaw,Is.EqualTo(yaw));
            }
            finally{Object.DestroyImmediate(root);Object.DestroyImmediate(fixedProfile);}
        }
        [Test]
        public void PausesAndAnExternalCameraOwnerSuppressManualInputAndRecentering()
        {
            using var f=new Fixture();float yaw=f.Orbit.Yaw;
            Time.timeScale=0;f.Target.transform.rotation=Quaternion.Euler(0,90,0);f.Orbit.Recenter();f.Orbit.Rotate(Vector2.right,true,.02f);
            Assert.That(f.Orbit.Yaw,Is.EqualTo(yaw));Time.timeScale=1;
            f.Rig.enabled=false;f.Orbit.Rotate(Vector2.right,true,.02f);Assert.That(f.Orbit.Yaw,Is.EqualTo(yaw));
            f.Rig.enabled=true;f.Orbit.Recenter();Assert.That(f.Orbit.Yaw,Is.EqualTo(90).Within(.001));
        }
        [Test]
        public void DisablingOrbitReturnsToTheExistingZoneController()
        {
            using var f=new Fixture();f.Orbit.Rotate(new Vector2(500,0),true,.01f);
            typeof(OpenZoneCameraOrbit).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f.Orbit,null);
            f.Rig.SnapToActiveProfile();Assert.That(Vector3.Distance(f.Root.transform.position,f.Profile.WorldOffset),Is.LessThan(.001));
            Assert.That(f.Controls.FindAction("Player/CameraLook").enabled,Is.False);
        }
        [Test]
        public void ExistingScenesDoNotOptIntoManualCameraRotation()
        {
            foreach(var path in new[]{VeinsDungeonBuilder.ScenePath,ChapterOneArenaArtBuilder.ScenePath,"Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity"})
            {
                var scene=EditorSceneManager.OpenPreviewScene(path);
                try{Assert.That(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<OpenZoneCameraOrbit>(true)),Is.Empty,path);}
                finally{EditorSceneManager.ClosePreviewScene(scene);}
            }
        }
        [Test]
        public void StudyHasCompleteGeometryAndNoSaveSessionOrCampaignExits()
        {
            var scene=EditorSceneManager.OpenPreviewScene(CrossroadsStudyBuilder.ScenePath);
            try
            {
                var roots=scene.GetRootGameObjects();var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(all.Count(t=>t.GetComponent<OpenZoneCameraOrbit>()!=null),Is.EqualTo(1));
                Assert.That(all.Any(t=>t.GetComponent<GameSaveSession>()!=null||t.GetComponent<StorySceneExitInteractable>()!=null),Is.False);
                Assert.That(all.Count(t=>t.name.StartsWith("Casa indicativa ")),Is.EqualTo(3),"Study placements only, not a canonical house count.");
                Assert.That(all.Where(t=>t.name=="Margine acqua").All(t=>t.gameObject.layer==2&&t.GetComponent<Renderer>()==null),Is.True);
                foreach(var collider in roots.SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true)))
                    Assert.That(collider.transform.lossyScale.x>0&&collider.transform.lossyScale.y>0&&collider.transform.lossyScale.z>0,Is.True,"Box collision must not inherit the OBJ mirror: "+collider.name);
                foreach(var renderer in roots.SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)))
                {
                    Assert.That(renderer.GetComponent<MeshFilter>().sharedMesh,Is.Not.Null,renderer.name);
                    Assert.That(renderer.sharedMaterials.All(m=>m!=null&&m.shader!=null&&!ShaderUtil.ShaderHasError(m.shader)),Is.True,renderer.name);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void GeographicAxesAndStudyScaleAreExplicitAndRoutesHaveSupportedDryWaypoints()
        {
            var data=CrossroadsStudyBuilder.Read();Assert.That(data.studyOnly,Is.True);
            var c=data.points.Single(p=>p.id=="C");var d=data.points.Single(p=>p.id=="D");var a=data.points.Single(p=>p.id=="A");
            Assert.That(c.x,Is.EqualTo(0));Assert.That(c.z,Is.EqualTo(0));Assert.That(d.x,Is.LessThan(c.x));Assert.That(a.x,Is.GreaterThan(c.x));
            Assert.That(data.atlantide.x,Is.GreaterThan(a.x));Assert.That(data.points.Single(p=>p.id=="E").z,Is.GreaterThan(0));Assert.That(data.points.Single(p=>p.id=="F").z,Is.LessThan(0));
            foreach(var p in data.points.Where(p=>p.id!="A"))Assert.That(CrossroadsStudyBuilder.Height(data,p.x,p.z),Is.GreaterThan(.5f),p.id);
            Assert.That(data.heights.Length,Is.EqualTo((data.grid.columns+1)*(data.grid.rows+1)));
        }
        [Test]
        public void FoliageMaterialsUseTheRequestedRepositoriesAndProvideInteractionWeights()
        {
            var grass=AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data+"/CoastalGrass.mat");var leaves=AssetDatabase.LoadAssetAtPath<Material>(CrossroadsStudyBuilder.Data+"/CoastalLeaves.mat");
            Assert.That(AssetDatabase.GetAssetPath(grass.shader),Does.StartWith("Assets/ThirdParty/InteractiveGrass/"));
            Assert.That(AssetDatabase.GetAssetPath(leaves.shader),Does.StartWith("Assets/ThirdParty/StylizedTrees/"));
            Assert.That(grass.HasProperty("_InteractorPosition"),Is.True);Assert.That(leaves.GetTexture("_Opacity_Mask"),Is.Not.Null);
            string graph=System.IO.File.ReadAllText(AssetDatabase.GetAssetPath(leaves.shader));
            var target=graph.Trim().Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries).First(record=>record.Contains("UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget"));
            Assert.That(JsonUtility.FromJson<DepthTarget>(target).m_ZTestMode,Is.EqualTo((int)UnityEngine.Rendering.CompareFunction.LessEqual),"Foliage must not import with depth test Never.");
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(CrossroadsStudyBuilder.Data+"/CoastalGrass0.asset");
            Assert.That(mesh.colors.Length,Is.EqualTo(mesh.vertexCount));Assert.That(mesh.colors.Max(c=>c.r)-mesh.colors.Min(c=>c.r),Is.GreaterThan(.3f));
        }
        [Serializable] private sealed class DepthTarget { public int m_ZTestMode; }
    }
}
