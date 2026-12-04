using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsCameraPlanTests
    {
        [Test]
        public void FramingBoundsUseOpaquePixelsRatherThanTransparentSpritePadding()
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(KaeloSpriteBuilder.SpriteFolder+"/kaelo_idle_retro.png");
            Rect bounds=VeinsCameraPlanPlayModeChecks.OpaqueLocalBounds(sprite);
            Assert.That(bounds.xMin,Is.EqualTo(-15f/32).Within(.0001f));
            Assert.That(bounds.xMax,Is.EqualTo(11f/32).Within(.0001f));
            Assert.That(bounds.yMin,Is.EqualTo(0).Within(.0001f));
            Assert.That(bounds.yMax,Is.EqualTo(52f/32).Within(.0001f));
            Assert.That(bounds.height,Is.LessThan(sprite.rect.height/sprite.pixelsPerUnit));
        }
        [Test]
        public void HeldInputKeepsItsWorldHeadingUntilReleaseOrIntentionalDirectionChange()
        {
            var body=new GameObject("Movement continuity fixture");var camera=new GameObject("Movement camera");
            try
            {
                var player=body.AddComponent<PlayerMotor>();player.SetMovementCamera(camera.transform);
                player.ConfigureCameraInputContinuity(true);camera.transform.rotation=Quaternion.Euler(0,90,0);
                var method=typeof(PlayerMotor).GetMethod("GetCameraRelativeDirection",BindingFlags.Instance|BindingFlags.NonPublic);
                Vector3 Move(Vector2 input)=>(Vector3)method.Invoke(player,new object[]{input});
                Assert.That(Vector3.Distance(Move(Vector2.up),Vector3.right),Is.LessThan(.001f));
                camera.transform.rotation=Quaternion.Euler(0,270,0);
                Assert.That(Vector3.Distance(Move(new Vector2(.01f,1)),Vector3.right),Is.LessThan(.02f));
                Assert.That(Vector3.Distance(Move(Vector2.right),Vector3.forward),Is.LessThan(.001f));
                Move(Vector2.zero);Assert.That(Vector3.Distance(Move(Vector2.up),Vector3.left),Is.LessThan(.001f));
                player.ConfigureCameraInputContinuity(false);camera.transform.rotation=Quaternion.identity;
                Assert.That(Vector3.Distance(Move(Vector2.up),Vector3.forward),Is.LessThan(.001f));
            }
            finally {Object.DestroyImmediate(body);Object.DestroyImmediate(camera);}
        }
        [Test]
        public void CloseFramingKeepsThePlayerVisibleWithoutLookingThroughAWall()
        {
            var target=new GameObject("Camera target");var root=new GameObject("Interior camera",typeof(Camera));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);var profile=ScriptableObject.CreateInstance<CameraProfile>();
            try
            {
                wall.transform.position=new Vector3(-1.5f,2,0);wall.transform.localScale=new Vector3(.1f,6,8);
                var camera=root.GetComponent<Camera>();camera.nearClipPlane=.1f;camera.aspect=16f/9;
                profile.Configure(new Vector3(-4,2.8f,0),Vector3.up*1.1f,60);
                var rig=root.AddComponent<ZoneCameraController>();rig.Configure(target.transform,profile);rig.ConfigureStability(.22f,42,.25f);
                rig.ConfigureCloseFraming(2.1f,80);Physics.SyncTransforms();
                typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{1f,true});
                Assert.That(camera.fieldOfView,Is.GreaterThan(60).And.LessThanOrEqualTo(80));
                Assert.That(camera.WorldToViewportPoint(Vector3.up*.05f).y,Is.GreaterThan(0));
                Assert.That(camera.WorldToViewportPoint(Vector3.up*1.7f).y,Is.LessThan(1));
                Assert.That(root.transform.position.x,Is.GreaterThan(-1.45f));
                target.transform.position=Vector3.forward;
                typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{.016f,false});
                Assert.That(camera.WorldToViewportPoint(target.transform.position+Vector3.up).x,Is.EqualTo(.5f).Within(.001f),
                    "Fixed-bearing follow lag must not crop a lateral step near a wall.");
            }
            finally {Object.DestroyImmediate(target);Object.DestroyImmediate(root);Object.DestroyImmediate(wall);Object.DestroyImmediate(profile);}
        }
        [Test]
        public void ConvexFootprintsRespectDiagonalsRetentionAndLocalTransforms()
        {
            var go = new GameObject("Diagonal camera fixture");
            try
            {
                var zone = go.AddComponent<CameraZone>(); zone.Configure(null,null,0);
                go.GetComponent<BoxCollider>().size = new Vector3(4,4,4);
                zone.ConfigureFootprint(new Vector2(-2,-2),new Vector2(2,-2),new Vector2(-2,2));
                zone.ConfigureBoundaryStability(.3f);
                go.transform.SetPositionAndRotation(new Vector3(8,-3,20),Quaternion.Euler(0,90,0));
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(-1,0,-1))),Is.True);
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(1,0,1))),Is.False);
                zone.ConfigureRetentionFootprint(new Vector2(-2,-2),new Vector2(2,-2),new Vector2(2,2),new Vector2(-2,2));
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(1,0,1))),Is.False);
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(1,0,1)),true),Is.True);
                zone.ConfigureRetentionFootprint(null);
                Vector3 near = go.transform.TransformPoint(new Vector3(.1f,0,.1f));
                Assert.That(zone.ContainsWorldPoint(near),Is.False); Assert.That(zone.ContainsWorldPoint(near,true),Is.True);
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(.3f,0,.3f)),true),Is.False);
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(-1,3,-1)),true),Is.False);
                zone.ConfigureFootprint(new Vector2(-2,2),new Vector2(2,-2),new Vector2(-2,-2));
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(-1,0,-1))),Is.True);
                Assert.That(zone.ContainsWorldPoint(go.transform.TransformPoint(new Vector3(1,0,1))),Is.False);
                Assert.Throws<ArgumentException>(()=>zone.ConfigureFootprint(Vector2.zero,Vector2.one,new Vector2(2,2)));
                Assert.Throws<ArgumentException>(()=>zone.ConfigureFootprint(Vector2.zero,Vector2.right,new Vector2(.2f,.2f),Vector2.one,Vector2.up));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryApprovedArrowResolvesToItsFixedWorldBearing()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var zones = Zones(scene); VeinsApprovedLayoutBuilder.ReadLayout();
                foreach (var arrow in VeinsCameraPlanBuilder.ReadContract().arrows)
                {
                    Vector3 point = VeinsApprovedLayoutBuilder.At(arrow.point.x,arrow.point.y)+Vector3.up;
                    var selected = zones.Where(z=>z.ContainsWorldPoint(point)).OrderByDescending(z=>z.Priority).FirstOrDefault();
                    Assert.That(selected,Is.Not.Null,arrow.id);
                    Vector3 look = selected.Profile.LookOffset-selected.Profile.WorldOffset;
                    Vector2 bearing = new Vector2(look.x,-look.z).normalized;
                    Assert.That(Vector2.Distance(bearing,arrow.direction),Is.LessThan(.001f),arrow.id+" / "+selected.name);
                }
                var roomM=zones.Single(z=>z.name=="Camera M");
                Vector3 doorway=VeinsApprovedLayoutBuilder.At(112,109)+Vector3.up;
                Assert.That(roomM.ContainsWorldPoint(doorway),Is.False,"Do not rotate through the jamb on entry.");
                Assert.That(roomM.ContainsWorldPoint(doorway,true),Is.True,"Keep the room view until returning into L.");
                Assert.That(roomM.ContainsWorldPoint(VeinsApprovedLayoutBuilder.At(112,104)+Vector3.up,true),Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void AllApprovedBoundariesRemainOnZoneEdges()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var edges = Zones(scene).SelectMany(zone=>new[]{zone.Footprint,zone.RetentionFootprint}.SelectMany(polygon=>polygon.Select((point,index)=>new[]{
                    zone.transform.TransformPoint(new Vector3(point.x,0,point.y)),
                    zone.transform.TransformPoint(new Vector3(polygon[(index+1)%polygon.Count].x,0,polygon[(index+1)%polygon.Count].y))}))).ToArray();
                foreach(var boundary in VeinsCameraPlanBuilder.ReadContract().boundaries)
                foreach(var line in boundary.lines)
                for(int segment=1;segment<line.points.Length;segment++)for(int step=0;step<=10;step++)
                {
                    Vector2 p = Vector2.Lerp(line.points[segment-1],line.points[segment],step/10f);
                    Vector2 world = new Vector2(p.x-45.5f,133.5f-p.y);
                    float distance = edges.Min(edge=>Distance(world,new Vector2(edge[0].x,edge[0].z),new Vector2(edge[1].x,edge[1].z)));
                    Assert.That(distance,Is.LessThan(.015f),boundary.id+" at "+p);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ObstructedHalfTurnUsesTheOpenSideAndStillReachesTheApprovedBearing()
        {
            var target=new GameObject("Half-turn target");var root=new GameObject("Half-turn camera",typeof(Camera));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);var zoneRoot=new GameObject("Half-turn zone");
            var a=ScriptableObject.CreateInstance<CameraProfile>();var b=ScriptableObject.CreateInstance<CameraProfile>();
            try
            {
                wall.transform.position=new Vector3(0,2,1.2f);wall.transform.localScale=new Vector3(20,5,.1f);
                a.Configure(new Vector3(4,2.8f,0),Vector3.up*1.1f,60);b.Configure(new Vector3(-4,2.8f,0),Vector3.up*1.1f,60);
                var rig=root.AddComponent<ZoneCameraController>();rig.Configure(target.transform,a);rig.ConfigureStability(0,42,.25f);rig.ConfigureCloseFraming(2.1f,90);
                void Apply(float dt,bool snap=false)=>typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{dt,snap});
                Physics.SyncTransforms();Apply(1,true);var zone=zoneRoot.AddComponent<CameraZone>();zone.Configure(b,rig,10);rig.EnterZone(zone);
                Apply(.016f);Assert.That(root.transform.position.z,Is.LessThan(0),"Turn over the open channel, not into the north wall.");
                for(int i=0;i<300;i++)Apply(.016f);
                Assert.That(Quaternion.Angle(root.transform.rotation,Quaternion.LookRotation(b.LookOffset-b.WorldOffset)),Is.LessThan(.1f));
            }
            finally {Object.DestroyImmediate(target);Object.DestroyImmediate(root);Object.DestroyImmediate(wall);Object.DestroyImmediate(zoneRoot);Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
        }
        [Test]
        public void InteriorCutawayClipsOnlyTheRearViewAndRestoresTheNormalCamera()
        {
            var target=new GameObject("Cutaway target");var root=new GameObject("Cutaway camera",typeof(Camera));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);var profile=ScriptableObject.CreateInstance<CameraProfile>();
            try
            {
                var camera=root.GetComponent<Camera>();camera.nearClipPlane=.1f;camera.aspect=16f/9;
                wall.transform.position=new Vector3(0,1,-.6f);wall.transform.localScale=new Vector3(8,5,.1f);
                profile.Configure(new Vector3(0,1.9f,-3.3f),Vector3.up*1.3f,60);profile.ConfigureNearPlaneCutaway(.2f);
                var rig=root.AddComponent<ZoneCameraController>();rig.Configure(target.transform,profile);rig.ConfigureStability(.22f,42,.25f);rig.ConfigureCloseFraming(2.1f,90);
                Physics.SyncTransforms();
                void Apply()=>typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{1f,true});
                Vector4 Clip(Vector3 p)=>camera.projectionMatrix*camera.worldToCameraMatrix*new Vector4(p.x,p.y,p.z,1);
                Apply();Assert.That(camera.nearClipPlane,Is.EqualTo(.1f).Within(.001f));
                Assert.That(camera.ViewportPointToRay(new Vector3(.5f,0,0)).origin.y,Is.GreaterThan(0),
                    "The optical cutaway must not expose a void below the floor.");
                foreach(var point in new[]{Vector3.up*.05f,Vector3.up*1.7f})
                {
                    var screen=camera.WorldToViewportPoint(point);Assert.That(screen.z,Is.GreaterThan(camera.nearClipPlane));
                    Assert.That(screen.y,Is.InRange(0,1));
                    var clip=Clip(point);Assert.That(clip.z,Is.GreaterThanOrEqualTo(-clip.w).And.LessThanOrEqualTo(clip.w));
                }
                var wallClip=Clip(wall.transform.position);Assert.That(wallClip.z,Is.LessThan(-wallClip.w));
                target.transform.position=Vector3.back;
                typeof(ZoneCameraController).GetMethod("ApplyCamera",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,new object[]{.016f,false});
                Assert.That(rig.CurrentCameraDistance,Is.EqualTo(Vector3.Distance(profile.WorldOffset,profile.LookOffset)).Within(.001f),
                    "Reverse movement must not compress the narrow stair view.");
                target.transform.position=Vector3.zero;Apply();
                Assert.That(wall.GetComponent<Collider>().enabled,Is.True);Assert.That(wall.GetComponent<Renderer>().enabled,Is.True);
                rig.enabled=false;typeof(ZoneCameraController).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,null);
                Assert.That(camera.nearClipPlane,Is.EqualTo(.1f).Within(.001f));
                wallClip=Clip(wall.transform.position);Assert.That(wallClip.z,Is.GreaterThan(-wallClip.w));
                rig.enabled=true;profile.ConfigureNearPlaneCutaway(0);Apply();
                Assert.That(camera.nearClipPlane,Is.EqualTo(.1f).Within(.001f));Assert.That(rig.IsViewObstructed,Is.True);
            }
            finally {Object.DestroyImmediate(target);Object.DestroyImmediate(root);Object.DestroyImmediate(wall);Object.DestroyImmediate(profile);}
        }
        [Test]
        public void ShortcutFramingKeepsDistanceWithoutChangingItsApprovedDirections()
        {
            foreach(string name in new[]{"Corridor89_100","Corridor78_106"})
            {
                var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/VeinsDungeon/Approved"+name+"Camera.asset");
                Assert.That(profile.WorldOffset.y,Is.EqualTo(1.9f).Within(.001f));
                Assert.That(profile.LookOffset.y,Is.EqualTo(1.3f).Within(.001f));
                Assert.That(profile.FieldOfView,Is.EqualTo(42).Within(.001f));
                Assert.That(profile.NearPlaneCutawayMargin,Is.EqualTo(1f).Within(.001f));
                Vector3 forward=Vector3.ProjectOnPlane(profile.LookOffset-profile.WorldOffset,Vector3.up).normalized;
                Assert.That(Vector3.Angle(forward,name=="Corridor89_100"?Vector3.left:Vector3.back),Is.LessThan(.001f));
            }
        }
        [Test]
        public void DamStairsUseLowerFramingWithoutChangingTheApprovedBearing()
        {
            var scene=EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var zones=Zones(scene);VeinsApprovedLayoutBuilder.ReadLayout();
                CameraProfile At(float x,float y,float floor)=>zones.Where(z=>z.ContainsWorldPoint(
                    VeinsApprovedLayoutBuilder.At(x,y,floor)+Vector3.up)).OrderByDescending(z=>z.Priority).First().Profile;
                var platform=At(114.5f,41,-4.5f);
                foreach(var profile in new[]{At(112,38.6f,-4.5f),At(114,37.45f,-9.3f)})
                {
                    Assert.That(profile.WorldOffset.y,Is.LessThan(2));
                    Assert.That(profile.LookOffset.y,Is.GreaterThan(1.2f),"The sight ray must clear the stair handrails.");
                    Assert.That(profile.NearPlaneCutawayMargin,Is.EqualTo(.2f).Within(.001f));
                    Assert.That(Vector3.Angle(Vector3.ProjectOnPlane(profile.LookOffset-profile.WorldOffset,Vector3.up),Vector3.forward),Is.LessThan(.001f));
                }
                Assert.That(platform.WorldOffset.y,Is.EqualTo(3.3f).Within(.001f),"The platform keeps its approved wider view.");
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test]
        public void CurrentDryGroundHasNoUncoveredCameraGaps()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var zones=Zones(scene); var layout=VeinsApprovedLayoutBuilder.ReadLayout();
                var missing=layout.ground.Where(tile=>string.IsNullOrEmpty(tile.water))
                    .Where(tile=>!zones.Any(zone=>zone.ContainsWorldPoint(VeinsApprovedLayoutBuilder.At(tile.x+.125f,tile.y+.125f)+Vector3.up)))
                    .Take(12).Select(tile=>tile.x+","+tile.y).ToArray();
                Assert.That(missing,Is.Empty,"Uncovered dry ground: "+string.Join("; ",missing));
                Assert.That(zones.All(z=>z.UsesFootprint),Is.True);
                var player=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerMotor>(true)).Single();
                Assert.That(new SerializedObject(player).FindProperty("preserveHeadingAcrossCameraChanges").boolValue,Is.True,
                    "Input continuity must survive saving the player prefab instance.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private static CameraZone[] Zones(Scene scene)=>scene.GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName)
            .GetComponentsInChildren<CameraZone>(true);
        private static float Distance(Vector2 point,Vector2 a,Vector2 b)
        {
            Vector2 edge=b-a;return Vector2.Distance(point,a+edge*Mathf.Clamp01(Vector2.Dot(point-a,edge)/edge.sqrMagnitude));
        }
    }
}
