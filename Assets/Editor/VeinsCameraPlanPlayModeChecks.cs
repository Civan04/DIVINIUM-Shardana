using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class VeinsCameraPlanPlayModeChecks
    {
        private const string Key = "divinium.veins.camera_plan.";
        private const string Output = "Library/VeinsCameraChecks";
        private static readonly FieldInfo storage = typeof(GameSaveManager).GetField("storageOverride",BindingFlags.Static|BindingFlags.NonPublic);
        private static readonly Stack<IEnumerator> work = new Stack<IEnumerator>();
        [Serializable] private sealed class Pose { public string name,profile; public Vector3 position; public float distance,fieldOfView,feetDepth,headDepth,nearClip; public Vector2 feet,head; public bool blocked; }
        [Serializable] private sealed class Report { public List<Pose> poses = new List<Pose>(); public int walkFrames,profileChanges,clippedFrames,visibleClippedFrames; public float maximumAngularSpeed,heldInputDeviation,longestClipping,worstClippingDistance,worstClippingFov,longestVisibleClipping,maximumVisibleOverflow; public Vector3 worstClippingPosition,worstClippingFeet,worstClippingHead,worstVisibleClippingPosition; public string worstVisibleSprite; public Vector3[] worstVisibleCorners; }
        private static readonly Dictionary<Sprite,Rect> opaqueBounds = new Dictionary<Sprite,Rect>();
        private static readonly Dictionary<string,(Color32[] pixels,int width)> sourcePixels = new Dictionary<string,(Color32[],int)>();
        private static Report report;
        private static double deadline;
        private static int lastFrame;
        private static bool watch;
        private static Quaternion previousBearing;
        private static string previousProfile;
        private static float clippingDuration,visibleClippingDuration;
        private static Exception frameError;
        private static VeinsCameraVerificationFrameSampler sampler;
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static ZoneCameraController Rig => Camera.main.GetComponent<ZoneCameraController>();
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static string RouteScope => Environment.GetCommandLineArgs().Contains("-veins-camera-shortcut") ? "shortcut circuit and diagnostic room poses" :
            Environment.GetCommandLineArgs().Contains("-veins-camera-dam") ? "dam/stair circuit and diagnostic room poses" :
            Environment.GetCommandLineArgs().Contains("-veins-camera-late") ? "late circuit and diagnostic room poses" : "full camera circuit, right O checked independently between its closed endpoints";
        static VeinsCameraPlanPlayModeChecks() => EditorApplication.playModeStateChanged += Changed;

        public static void RunFromCommandLine()
        {
            Require(Application.companyName=="Divinium Save Verification" && (Application.isBatchMode||Environment.GetCommandLineArgs().Contains("-veins-camera-real")),"Use the isolated verification checkout.");
            SessionState.SetInt(Key+"slot",GameSaveManager.ActiveSlotIndex);
            SessionState.SetString(Key+"settings",JsonUtility.ToJson(GameSettingsStore.Load()));
            SessionState.SetString(Key+"directory",Path.Combine(Path.GetTempPath(),"divinium-camera-"+Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Key+"running",true);SessionState.EraseString(Key+"error");
            SetStorage();
            var source=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json"));
            source.slotIndex=0; source.player.position=new SerializableVector3(new Vector3(-42,-.0f,-44.5f));
            Require(GameSaveManager.Save(source),"Cannot stage the earned post-dam fixture.");
            EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);EditorApplication.EnterPlaymode();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetStorage()
        {
            if(!SessionState.GetBool(Key+"running",false))return;
            string directory=SessionState.GetString(Key+"directory","");Directory.CreateDirectory(directory);
            storage.SetValue(null,new GameSaveStorage(directory));GameSaveManager.ActiveSlotIndex=0;
        }
        private static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key+"running",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                deadline=EditorApplication.timeSinceStartup+1000;lastFrame=-1;watch=false;report=new Report();
                frameError=null;
                sampler=new GameObject("Temporary camera frame sampler"){hideFlags=HideFlags.HideAndDontSave}.AddComponent<VeinsCameraVerificationFrameSampler>();
                work.Clear();work.Push(Input.WithInput(Verify()));EditorApplication.update+=Tick;
            }
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            if(sampler!=null)Object.DestroyImmediate(sampler.gameObject);sampler=null;
            EditorApplication.update-=Tick;SessionState.SetBool(Key+"running",false);storage.SetValue(null,null);
            GameSaveManager.ActiveSlotIndex=SessionState.GetInt(Key+"slot",-1);
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key+"settings","")));
            string directory=SessionState.GetString(Key+"directory","");if(Directory.Exists(directory))Directory.Delete(directory,true);
            string error=SessionState.GetString(Key+"error","");
            Debug.Log(string.IsNullOrEmpty(error)?"VEINS CAMERA PLAY MODE PASS: "+RouteScope+"; fixed bearings, framing and isolated earned fixture, not a fresh C1 playthrough.":"VEINS CAMERA PLAY MODE FAILED: "+error);
            EditorApplication.Exit(string.IsNullOrEmpty(error)?0:1);
        }
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Camera checks timed out.");
                if(frameError!=null)throw frameError;
                while(work.Count>0)
                {
                    var next=work.Peek();if(!next.MoveNext()){(work.Pop() as IDisposable)?.Dispose();continue;}
                    if(next.Current is IEnumerator child){work.Push(child);continue;}return;
                }
            }
            catch(Exception error)
            {
                SessionState.SetString(Key+"error",error.ToString()+"; player="+Player?.transform.position);Debug.LogException(error);
                while(work.Count>0)(work.Pop() as IDisposable)?.Dispose();
            }
            Directory.CreateDirectory(Output);File.WriteAllText(Output+"/Report.json",JsonUtility.ToJson(report,true));
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        internal static void SampleFrame()
        {
            if(Camera.main==null||report==null)return;
            try
            {
                if(watch)
                {
                    float speed=Quaternion.Angle(previousBearing,Camera.main.transform.rotation)/Mathf.Max(.0001f,Time.unscaledDeltaTime);
                    report.maximumAngularSpeed=Mathf.Max(report.maximumAngularSpeed,speed);
                    Require(speed<43,"Uncontrolled camera rotation: "+speed);
                    string profile=Rig.ActiveProfile?.name;if(profile!=previousProfile){report.profileChanges++;previousProfile=profile;}
                    report.walkFrames++;
                    Vector3 feet=Camera.main.WorldToViewportPoint(Player.transform.position+Vector3.up*.05f);
                    Vector3 head=Camera.main.WorldToViewportPoint(Player.transform.position+Vector3.up*1.7f);
                    bool clipped=feet.z<=Camera.main.nearClipPlane||head.z<=Camera.main.nearClipPlane||feet.x<0||feet.x>1||feet.y<0||head.y>1;
                    clippingDuration=clipped?clippingDuration+Time.unscaledDeltaTime:0;
                    if(clipped)report.clippedFrames++;
                    if(clippingDuration>report.longestClipping){report.longestClipping=clippingDuration;report.worstClippingPosition=Player.transform.position;
                        report.worstClippingDistance=Rig.CurrentCameraDistance;report.worstClippingFov=Camera.main.fieldOfView;report.worstClippingFeet=feet;report.worstClippingHead=head;}
                    var renderer=Player.GetComponentInChildren<PlayerSpritePresenter>().Renderer;
                    var corners=OpaqueCorners(renderer).Select(Camera.main.WorldToViewportPoint).ToArray();
                    bool visibleClipped=corners.Any(p=>p.z<=Camera.main.nearClipPlane||p.x<0||p.x>1||p.y<0||p.y>1);
                    float overflow=corners.Max(p=>Mathf.Max(-p.x,p.x-1,-p.y,p.y-1,Camera.main.nearClipPlane-p.z));
                    visibleClippingDuration=visibleClipped?visibleClippingDuration+Time.unscaledDeltaTime:0;
                    if(visibleClipped)report.visibleClippedFrames++;
                    report.longestVisibleClipping=Mathf.Max(report.longestVisibleClipping,visibleClippingDuration);
                    if(overflow>report.maximumVisibleOverflow)
                    {
                        report.maximumVisibleOverflow=overflow;report.worstVisibleClippingPosition=Player.transform.position;
                        report.worstVisibleSprite=renderer.sprite.name;report.worstVisibleCorners=corners;
                    }
                }
                if(Camera.main!=null)previousBearing=Camera.main.transform.rotation;
            }
            catch(Exception error){frameError=error;}
        }
        private static IEnumerator Verify()
        {
            yield return Input.Wait(()=>GameSaveSession.IsGameplayReady,"World restore stalled.");
            if(Application.isBatchMode)Camera.main.aspect=16f/9;
            VeinsApprovedLayoutBuilder.ReadLayout();Directory.CreateDirectory(Output);
            var before=Save.CaptureCurrentStateSnapshot();
            foreach(var pose in new[]{("A",3.5f,178f),("B",28.5f,127.5f),("B1",49f,150f),("C",45f,135.5f),
                ("CanaleAlto",16.5f,118f),("CanaleBasso",11.5f,170f),("Dovest",67f,138f),("Dnord",78f,126.5f),("Dest",89.5f,138f),("Dsud",78f,149.5f),
                ("E",52.5f,114.5f),("Ecorridoio",63.55f,111.33f),("F",98f,110.5f),("G",92.5f,156.5f),("H",57f,162f),("I",112f,133.5f),("L",112f,102f),
                ("M",112f,114f),("K",90f,100f),("N",112f,89.5f),("Osinistro",94f,76f),("Odestro",130f,76f),("P",114.5f,53f),("Q",114.5f,41f)})
            {
                yield return Place(pose.Item2,pose.Item3);yield return FinishTalk();Record(pose.Item1);
                if(!Application.isBatchMode&&new[]{"A","C","Dovest","Dnord","Ecorridoio","G","I","L","K","N","Q"}.Contains(pose.Item1))yield return Capture(pose.Item1,1920,1080);
            }
            File.WriteAllText(Output+"/Poses.json",JsonUtility.ToJson(report,true));
            before=Save.CaptureCurrentStateSnapshot();
            yield return VerifyHeldInput();
            bool shortcut=Environment.GetCommandLineArgs().Contains("-veins-camera-shortcut");
            if(shortcut)
            {
                yield return Place(112,102);yield return FinishTalk();
                yield return Route(new[]{new Vector2(103,100),new Vector2(81,100),new Vector2(78,106),new Vector2(78,112),
                    new Vector2(78,106),new Vector2(78,100),new Vector2(103,100),new Vector2(112,103)});
            }
            else
            {
            bool dam=Environment.GetCommandLineArgs().Contains("-veins-camera-dam");
            if(!dam)
            {
            bool late=Environment.GetCommandLineArgs().Contains("-veins-camera-late");
            if(!late)
            {
            yield return Place(3.5f,178);
            yield return Route(new[]{new Vector2(9,178),new Vector2(16.5f,178),new Vector2(16.5f,140),new Vector2(28.5f,140),new Vector2(28.5f,135.5f),new Vector2(28.5f,127.5f),new Vector2(28.5f,135.5f),new Vector2(49,135.5f),new Vector2(49,150),new Vector2(49,141),new Vector2(60,141),new Vector2(67,141)});
            yield return Route(new[]{new Vector2(67,126.5f),new Vector2(89.5f,126.5f),new Vector2(89.5f,149.5f),new Vector2(67,149.5f),new Vector2(67,126.5f)});
            yield return Route(new[]{new Vector2(75.5f,126.5f),new Vector2(75.5f,116.5f),new Vector2(63.5f,116.5f),new Vector2(63.5f,119.5f),new Vector2(52.5f,119.5f),new Vector2(52.5f,114.5f),new Vector2(52.5f,108.5f),new Vector2(63.5f,108.5f),new Vector2(63.5f,111.5f),new Vector2(98,111.5f),new Vector2(98,116.5f),new Vector2(80.5f,116.5f),new Vector2(80.5f,126.5f),new Vector2(89.5f,126.5f)});
            }
            else
            {
                yield return Place(98,116.5f);
                yield return Route(new[]{new Vector2(80.5f,116.5f),new Vector2(80.5f,126.5f),new Vector2(89.5f,126.5f)});
            }
            yield return Route(new[]{new Vector2(89.5f,149.5f),new Vector2(80.5f,149.5f),new Vector2(80.5f,159.5f),new Vector2(92.5f,159.5f),new Vector2(92.5f,156.5f),new Vector2(103.5f,156.5f),new Vector2(103.5f,167.5f),new Vector2(92.5f,167.5f),new Vector2(92.5f,164.5f),new Vector2(68,164.5f),new Vector2(53,162),new Vector2(63.5f,159.5f),new Vector2(75.5f,159.5f),new Vector2(75.5f,149.5f),new Vector2(89.5f,149.5f),new Vector2(89.5f,135.5f)});
            yield return Route(new[]{new Vector2(102,135.5f),new Vector2(102,133.5f),new Vector2(122.5f,133.5f),new Vector2(122.5f,135.5f),new Vector2(129.5f,135.5f),new Vector2(129.5f,102.5f),new Vector2(119,102.5f),new Vector2(112,102),new Vector2(103,100),new Vector2(81,100),new Vector2(78,106),new Vector2(78,112),new Vector2(78,106),new Vector2(78,100),new Vector2(103,100),new Vector2(112,103),new Vector2(112,114),new Vector2(112,103),new Vector2(109.5f,103),new Vector2(109.5f,90),new Vector2(112,90)});
            yield return Route(new[]{new Vector2(94,90),new Vector2(94,62),new Vector2(118,62),new Vector2(94,62),new Vector2(94,90),new Vector2(112,90)});
            yield return Place(130,76);yield return Route(new[]{new Vector2(130,62),new Vector2(130,90),new Vector2(130,76)});
            yield return Place(118,62);yield return Route(new[]{new Vector2(114.5f,62),new Vector2(114.5f,43),new Vector2(114.5f,38.6f),new Vector2(112,38.6f)});
            }
            else {yield return Place(114.5f,43);yield return Route(new[]{new Vector2(114.5f,38.6f),new Vector2(112,38.6f)});}
            foreach(var point in new[]{new Vector2(112,37.5f),new Vector2(111.1f,37.4f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(111.1f,37.45f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(114,37.45f)})yield return Walk(point,true);
            Require(Player.transform.position.y<-9,"The drained descent did not reach the bed.");Record("ScalaFondo");
            if(!Application.isBatchMode)yield return Capture("ScalaFondo",1920,1080);
            yield return Route(new[]{new Vector2(114.5f,24),new Vector2(104,24),new Vector2(104,20.6f),new Vector2(104,24),new Vector2(120,24),new Vector2(120,20.6f)});
            }
            var after=Save.CaptureCurrentStateSnapshot();
            Require(after.bronze==before.bronze&&JsonUtility.ToJson(after.party)==JsonUtility.ToJson(before.party)&&
                string.Join("|",after.inventory.Select(item=>JsonUtility.ToJson(item)))==string.Join("|",before.inventory.Select(item=>JsonUtility.ToJson(item))),"Camera traversal changed resources.");
            yield return Place(67,126.5f);
            if(!Application.isBatchMode){yield return Capture("AngoloD",640,360);yield return Capture("AngoloD",3440,1440);}
            foreach(var pose in report.poses)Require(!pose.blocked&&pose.feetDepth>pose.nearClip&&pose.headDepth>pose.nearClip&&pose.feet.y>0&&pose.head.y<1&&pose.feet.x>0&&pose.feet.x<1,"Unusable settled camera pose: "+JsonUtility.ToJson(pose));
            Require(report.longestClipping<.5f,"Player cropped during traversal at "+report.worstClippingPosition+" for "+report.longestClipping+" seconds.");
            Require(report.visibleClippedFrames==0,"Visible sprite cropped during traversal: "+report.worstVisibleSprite+" at "+report.worstVisibleClippingPosition+" for "+report.longestVisibleClipping+" seconds.");
            Require(report.walkFrames>100,"The late-frame camera sampler did not run.");
            Debug.Log("CAMERA WALK MATRIX: "+report.walkFrames+" continuous frames, "+report.profileChanges+" profile changes, maximum "+report.maximumAngularSpeed+" degrees/s; "+RouteScope);
        }
        internal static Rect OpaqueLocalBounds(Sprite sprite)
        {
            if(opaqueBounds.TryGetValue(sprite,out var bounds))return bounds;
            string path=AssetDatabase.GetAssetPath(sprite);
            if(!sourcePixels.TryGetValue(path,out var source))
            {
                var texture=new Texture2D(2,2);
                try
                {
                    Require(ImageConversion.LoadImage(texture,File.ReadAllBytes(path)),"Cannot read sprite source: "+path);
                    source=(texture.GetPixels32(),texture.width);sourcePixels.Add(path,source);
                }
                finally {Object.DestroyImmediate(texture);}
            }
            Rect rect=sprite.rect;int x0=(int)rect.xMin,y0=(int)rect.yMin,x1=(int)rect.xMax,y1=(int)rect.yMax;
            int left=x1,bottom=y1,right=x0,top=y0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
            {
                if(source.pixels[y*source.width+x].a==0)continue;
                left=Math.Min(left,x);bottom=Math.Min(bottom,y);right=Math.Max(right,x+1);top=Math.Max(top,y+1);
            }
            Require(right>left&&top>bottom,"Empty sprite source: "+sprite.name);
            bounds=Rect.MinMaxRect((left-x0-sprite.pivot.x)/sprite.pixelsPerUnit,(bottom-y0-sprite.pivot.y)/sprite.pixelsPerUnit,
                (right-x0-sprite.pivot.x)/sprite.pixelsPerUnit,(top-y0-sprite.pivot.y)/sprite.pixelsPerUnit);
            opaqueBounds.Add(sprite,bounds);return bounds;
        }
        private static IEnumerable<Vector3> OpaqueCorners(SpriteRenderer renderer)
        {
            Rect bounds=OpaqueLocalBounds(renderer.sprite);
            foreach(float x in new[]{bounds.xMin,bounds.xMax})foreach(float y in new[]{bounds.yMin,bounds.yMax})
                yield return renderer.transform.TransformPoint(new Vector3(renderer.flipX?-x:x,renderer.flipY?-y:y,0));
        }
        private static IEnumerator Place(float x,float y)
        {
            watch=false;Input.StopMovement();var body=Player.GetComponent<CharacterController>();body.enabled=false;
            Player.transform.position=VeinsApprovedLayoutBuilder.At(x,y)+Vector3.up*.04f;body.enabled=true;Player.StopMotion();Physics.SyncTransforms();
            Rig.RefreshActiveZones(Player);Rig.SnapToActiveProfile();yield return Input.Delay(.4f);
        }
        private static IEnumerator FinishTalk()
        {
            double end=EditorApplication.timeSinceStartup+40;
            while(DialogueController.IsDialogueActive)
            {
                Require(EditorApplication.timeSinceStartup<end,"An incidental dialogue did not close.");
                if(DialogueController.Instance.IsWaitingForChoice)DialogueController.Instance.SelectChoice(0);
                else DialogueController.Instance.AdvanceDialogue();
                yield return Input.Delay(.08f);
            }
            yield return Input.Delay(.2f);
        }
        private static void Record(string name)
        {
            var camera=Camera.main;var feet=camera.WorldToViewportPoint(Player.transform.position+Vector3.up*.05f);var head=camera.WorldToViewportPoint(Player.transform.position+Vector3.up*1.7f);
            Vector3 look=Player.transform.position+Rig.ActiveProfile.LookOffset,delta=camera.transform.position-look;
            var art=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.LayoutName);
            bool Blocked(Vector3 sample)
            {
                Vector3 offset=camera.transform.position-sample;float maximum=Mathf.Max(0,offset.magnitude-camera.nearClipPlane);
                if(Rig.ActiveProfile.NearPlaneCutawayMargin>0)
                {
                    Vector3 normal=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
                    Vector3 point=Player.transform.position-normal*Rig.ActiveProfile.NearPlaneCutawayMargin;
                    float denominator=-Vector3.Dot(offset.normalized,normal);
                    if(denominator>0)maximum=Mathf.Min(maximum,Mathf.Max(0,Vector3.Dot(sample-point,normal)/denominator));
                }
                return Physics.RaycastAll(sample,offset.normalized,maximum,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Any(hit=>hit.collider is MeshCollider&&hit.transform.IsChildOf(art));
            }
            bool blocked=new[]{look,Player.transform.position+Vector3.up*.05f,Player.transform.position+Vector3.up*1.7f}.Any(Blocked);
            report.poses.Add(new Pose{name=name,profile=Rig.ActiveProfile.name,position=Player.transform.position,distance=Rig.CurrentCameraDistance,fieldOfView=camera.fieldOfView,feet=feet,head=head,feetDepth=feet.z,headDepth=head.z,nearClip=camera.nearClipPlane,blocked=blocked});
        }
        private static IEnumerator Route(Vector2[] points){foreach(var point in points)yield return Walk(point);}
        private static IEnumerator VerifyHeldInput()
        {
            yield return Place(60,141);yield return FinishTalk();Vector3 start=Player.transform.position;
            Vector3 heading=Player.MovementInputForward;
            string profile=Rig.ActiveProfile.name;
            var pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up});
                double end=EditorApplication.timeSinceStartup+3.2;
                while(EditorApplication.timeSinceStartup<end)
                {
                    yield return null;
                    report.heldInputDeviation=Mathf.Max(report.heldInputDeviation,Vector3.Angle(Player.MovementInputForward,heading));
                }
                Vector3 delta=Vector3.ProjectOnPlane(Player.transform.position-start,Vector3.up);
                Require(delta.x>3&&report.heldInputDeviation<2,"Held movement followed the camera turn: "+delta);
                Require(Rig.ActiveProfile.name!=profile,"The held-input check did not cross a camera boundary.");
            }
            finally {InputSystem.RemoveDevice(pad);Input.StopMovement();}
            yield return Input.Delay(.2f);
        }
        private static IEnumerator Walk(Vector2 point,bool precise=false)
        {
            var target=VeinsApprovedLayoutBuilder.At(point.x,point.y);double end=EditorApplication.timeSinceStartup+50;
            Gamepad pad=InputSystem.AddDevice<Gamepad>();Vector2 heldStick=Vector2.zero;
            previousBearing=Camera.main.transform.rotation;clippingDuration=visibleClippingDuration=0;watch=true;
            try
            {
                while(Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up).magnitude>(precise?.06f:.22f))
                {
                    Require(EditorApplication.timeSinceStartup<end,"Blocked camera route to "+point);
                    Require(!CombatController.IsCombatActive,"Earned camera fixture replayed a battle.");
                    if(DialogueController.IsDialogueActive)
                    {
                        watch=false;Input.StopMovement();yield return FinishTalk();previousBearing=Camera.main.transform.rotation;watch=true;continue;
                    }
                    var delta=Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up);
                    float minimum=Mathf.Min(.95f,InputSystem.settings.defaultDeadzoneMin+.12f);
                    float speed=precise?Mathf.Lerp(.25f,.7f,Mathf.Clamp01(delta.magnitude)):Mathf.Clamp(delta.magnitude/1.25f,minimum,1);
                    var stick=new Vector2(Vector3.Dot(delta.normalized,Player.MovementInputRight),Vector3.Dot(delta.normalized,Player.MovementInputForward))*speed;
                    if(heldStick.sqrMagnitude>.001f&&Vector2.Angle(heldStick,stick)>10)
                    {
                        InputSystem.QueueStateEvent(pad,new GamepadState());heldStick=Vector2.zero;yield return null;continue;
                    }
                    if(heldStick.sqrMagnitude<.001f)heldStick=stick.normalized;
                    var state=new GamepadState{leftStick=stick};
                    if(!precise&&delta.magnitude>1.5f)state=state.WithButton(GamepadButton.LeftStick);
                    InputSystem.QueueStateEvent(pad,state);
                    yield return null;
                }
            }
            finally {Input.StopMovement();if(pad!=null)InputSystem.RemoveDevice(pad);watch=false;}
            Debug.Log("CAMERA ROUTE REACHED: "+point+" / "+Rig.ActiveProfile.name);
            yield return Input.Delay(.1f);
        }
        private static IEnumerator Capture(string name,int width,int height)
        {
            var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);
            type.GetMethod("SetCustomResolution",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(window,new object[]{new Vector2(width,height),"DIVINIUM Camera Verification"});window.Repaint();
            yield return Input.Wait(()=>Screen.width==width&&Screen.height==height,"Game View size did not settle.",15);yield return Input.Delay(.25f);
            string path=Path.GetFullPath(Output+"/"+name+"_"+width+".png");if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);
            yield return Input.Wait(()=>File.Exists(path),"Camera screenshot did not finish.",15);
        }
        private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
    [DefaultExecutionOrder(10000)]
    internal sealed class VeinsCameraVerificationFrameSampler : MonoBehaviour
    {
        private void LateUpdate()=>VeinsCameraPlanPlayModeChecks.SampleFrame();
    }
}
