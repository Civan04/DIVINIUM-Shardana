using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsCameraStabilityTests
    {
        private static void Apply(ZoneCameraController c,float dt,bool snap=false)=>typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,new object[]{dt,snap});
        [Test]
        public void StableBearingDoesNotFollowThePlayersFacingOrDirectionOfTravel()
        {
            var body=new GameObject("Follow target");var go=new GameObject("Stable camera");var profile=ScriptableObject.CreateInstance<CameraProfile>();
            try
            {
                profile.Configure(new Vector3(-4,3,0),Vector3.up,60);var c=go.AddComponent<ZoneCameraController>();c.Configure(body.transform,profile);c.ConfigureStability(.3f,42,.3f);c.ConfigureOcclusionAvoidance(false,0);Apply(c,1,true);var bearing=go.transform.rotation;
                foreach(float yaw in new[]{0f,90f,180f,270f}){body.transform.rotation=Quaternion.Euler(0,yaw,0);body.transform.position+=Vector3.right;Apply(c,.016f);Assert.That(Quaternion.Angle(bearing,go.transform.rotation),Is.LessThan(.001f));}
            }finally{Object.DestroyImmediate(go);Object.DestroyImmediate(body);Object.DestroyImmediate(profile);}
        }
        [Test]
        public void DirectionChangesAreRateLimitedEvenAfterALongFrame()
        {
            var body=new GameObject("Follow target");var go=new GameObject("Stable camera");var a=ScriptableObject.CreateInstance<CameraProfile>();var b=ScriptableObject.CreateInstance<CameraProfile>();var zone=new GameObject("Zone");
            try
            {
                a.Configure(new Vector3(-4,3,0),Vector3.up,60);b.Configure(new Vector3(4,3,0),Vector3.up,60);
                var c=go.AddComponent<ZoneCameraController>();c.Configure(body.transform,a);c.ConfigureStability(0,42,.3f);c.ConfigureOcclusionAvoidance(false,0);Apply(c,1,true);
                var z=zone.AddComponent<CameraZone>();z.Configure(b,c,10);c.EnterZone(z);var before=go.transform.rotation;Apply(c,1);
                Assert.That(Quaternion.Angle(before,go.transform.rotation),Is.LessThanOrEqualTo(2.101f));
            }finally{Object.DestroyImmediate(zone);Object.DestroyImmediate(go);Object.DestroyImmediate(body);Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
        }
        [Test]
        public void AZoneRetainsItsPlayerNearTheExitButDoesNotExpandItsEntrance()
        {
            var body = new GameObject("Zone boundary player");
            var go = new GameObject("Stable camera zone");
            try
            {
                var player = body.AddComponent<PlayerMotor>();
                var zone = go.AddComponent<CameraZone>();
                zone.Configure(null, null, 0);
                zone.GetComponent<BoxCollider>().size = Vector3.one * 2;
                zone.ConfigureBoundaryStability(.25f);
                var contains = typeof(CameraZone).GetMethod("ContainsPlayer", BindingFlags.NonPublic | BindingFlags.Instance);
                var inside = typeof(CameraZone).GetField("playerInside", BindingFlags.NonPublic | BindingFlags.Instance);
                body.transform.position = new Vector3(1.1f, 0, 0);
                Assert.That((bool)contains.Invoke(zone, new object[]{player}), Is.False);
                inside.SetValue(zone, true);
                Assert.That((bool)contains.Invoke(zone, new object[]{player}), Is.True);
                body.transform.position = new Vector3(1.26f, 0, 0);
                Assert.That((bool)contains.Invoke(zone, new object[]{player}), Is.False);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(body); }
        }
        [Test]
        public void VeinsZonesUseStableFramingAndFourApprovedCollectorSectors()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var camera = all.Select(t => t.GetComponent<ZoneCameraController>()).Single(c => c != null);
                var data = new SerializedObject(camera);
                Assert.That(data.FindProperty("maximumAngularSpeed").floatValue, Is.EqualTo(42));
                Assert.That(data.FindProperty("zoneSwitchDelay").floatValue, Is.GreaterThan(0));
                Assert.That(data.FindProperty("obstructionProbeRadius").floatValue, Is.EqualTo(.24f).Within(.001f));
                Assert.That(data.FindProperty("obstructionPadding").floatValue, Is.EqualTo(.08f).Within(.001f));
                var lens=camera.GetComponent<Camera>();lens.aspect=3440f/1440; lens.fieldOfView=90;
                Assert.That(lens.nearClipPlane,Is.EqualTo(.1f).Within(.0001f));
                float nearRadius=lens.nearClipPlane*Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad)*Mathf.Sqrt(1+lens.aspect*lens.aspect);
                Assert.That(camera.EffectiveObstructionProbeRadius,Is.GreaterThanOrEqualTo(nearRadius-.0001f));
                var world = all.Single(t => t.name == VeinsDungeonBuilder.RootName);
                var zones = world.GetComponentsInChildren<CameraZone>(true);
                Assert.That(zones, Is.Not.Empty);
                foreach (var zone in zones)
                    Assert.That(new SerializedObject(zone).FindProperty("boundaryHysteresis").floatValue, Is.InRange(.25f,.4f), zone.name);
                var collector = zones.Where(z => z.name.StartsWith("Camera D ")).ToArray();
                Assert.That(collector.Length, Is.EqualTo(4));
                Assert.That(collector.All(z => z.Footprint.Count == 3), Is.True);
                var reserve = zones.Single(z => z.name == "Camera G");
                Assert.That(reserve.Profile.WorldOffset, Is.EqualTo(new Vector3(-4,2.8f,0)),
                    "The basin and command share one fixed world bearing, not a camera per bank.");
                Assert.That(reserve.Footprint.Count, Is.EqualTo(4));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        [Test]
        public void VersionOneReturnSavesRecoverWithoutInventingSupportOrRearm()
        {
            var d=new GameSaveData{sceneName="Chapter01_Veins"};d.player.position=new SerializableVector3(new Vector3(22,-1.475f,15));
            d.customData.Add(new SaveKeyValue{key=PressureGalleryLayoutSaveMigration.VersionKey,value="1"});d.customData.Add(new SaveKeyValue{key="world.exploration.encounter.gf01_veins_patrol",value="1"});
            d.checkpoint=new CheckpointSaveData{valid=true,checkpointId="old_return",sceneName=d.sceneName,position=d.player.position};
            Assert.That(PressureGalleryLayoutSaveMigration.Migrate(d),Is.True);Assert.That(d.player.position.ToVector3(),Is.EqualTo(PressureGalleryLayoutSaveMigration.ReturnEntry));Assert.That(d.checkpoint.position.ToVector3(),Is.EqualTo(PressureGalleryLayoutSaveMigration.ReturnEntry));
            Assert.That(d.customData.Count,Is.EqualTo(2));Assert.That(PressureGalleryLayoutSaveMigration.Migrate(d),Is.False);
        }
    }
}
