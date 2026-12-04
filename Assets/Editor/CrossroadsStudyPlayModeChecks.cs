using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static partial class CrossroadsStudyPlayModeChecks
    {
        private const string Key="divinium.crossroads.study.check";
        private static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        private static bool started;
        private static double deadline;
        private static string ReviewDirectory=>Environment.GetCommandLineArgs().Contains("-crossroads-atlantis-views")?"Library/AtlantisViews":Environment.GetCommandLineArgs().Contains("-crossroads-dressing-frame")?
            (Environment.GetCommandLineArgs().Contains("-crossroads-landscape-only")?"Library/CrossroadsDressingViews":"Library/CrossroadsDressingChecks"):"Library/CrossroadsStudyChecks";
        static CrossroadsStudyPlayModeChecks()
        {
            EditorApplication.playModeStateChanged+=Changed;
            Application.logMessageReceived+=(message,trace,type)=>{
                if(type==LogType.Exception&&trace.Contains("UnityEditor.Search.SearchDatabase")&&SessionState.GetBool(Key,false))SessionState.SetBool(Key+"index",true);
            };
        }
        public static void Run()
        {
            try
            {
                if(Application.companyName!="Divinium Save Verification"||!Environment.GetCommandLineArgs().Contains("-crossroads-study-frame"))throw new InvalidOperationException("Use the isolated study review process.");
                SessionState.SetBool(Key,true);SessionState.EraseString(Key+"error");
                EditorSceneManager.OpenScene(CrossroadsStudyBuilder.ScenePath);CrossroadsStudyBuilder.Audit(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                EditorApplication.EnterPlaymode();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){started=false;deadline=EditorApplication.timeSinceStartup+900;EditorApplication.update+=Tick;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.update-=Tick;string error=SessionState.GetString(Key+"error","");SessionState.SetBool(Key,false);
            Debug.Log(error==""?"CROSSROADS STUDY PLAY MODE PASSED":"CROSSROADS STUDY PLAY MODE FAILED: "+error);EditorApplication.Exit(error==""?0:1);
        }
        private static void Tick()
        {
            try
            {
                if(SessionState.GetBool(Key+"index",false)){SessionState.SetBool(Key+"index",false);if(EditorApplication.isPaused)EditorApplication.isPaused=false;}
                Require(EditorApplication.timeSinceStartup<deadline,"Study review timed out.");
                if(!started){started=true;stack.Clear();stack.Push(Input.WithInput(Review()));}
                if(stack.Count>0){var routine=stack.Peek();if(!routine.MoveNext())(stack.Pop()as IDisposable)?.Dispose();else if(routine.Current is IEnumerator nested)stack.Push(nested);return;}
            }
            catch(Exception error){SessionState.SetString(Key+"error",error.ToString());while(stack.Count>0)(stack.Pop()as IDisposable)?.Dispose();}
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        private static IEnumerator Review()
        {
            Directory.CreateDirectory(ReviewDirectory);
            var player=Object.FindFirstObjectByType<PlayerMotor>();var orbit=Object.FindFirstObjectByType<OpenZoneCameraOrbit>();var rig=Camera.main.GetComponent<ZoneCameraController>();
            var externalPointers=InputSystem.devices.Where(d=>d.enabled&&(d is Mouse||d is Gamepad)).ToArray();
            foreach(var device in externalPointers)InputSystem.DisableDevice(device);
            var mouse=InputSystem.AddDevice<Mouse>();var pad=InputSystem.AddDevice<Gamepad>();
            RenderTexture physicsTarget=null;
            var sun=RenderSettings.sun;var sunShadows=sun!=null?sun.shadows:LightShadows.None;
            if(Environment.GetCommandLineArgs().Contains("-crossroads-no-render")){
                physicsTarget=new RenderTexture(64,64,16);Camera.main.targetTexture=physicsTarget;
                if(sun!=null)sun.shadows=LightShadows.None;
            }
            try
            {
                yield return Input.Delay(.8f);Require(orbit.CanOrbit&&GameSaveSession.IsGameplayReady,"Study camera/player did not initialize.");
                Require(Object.FindFirstObjectByType<GameSaveSession>()==null,"Study owns a save session.");
                if(Environment.GetCommandLineArgs().Contains("-crossroads-atlantis-views")){
                    yield return AtlantisViews(player,orbit,rig);
                    if(Environment.GetCommandLineArgs().Contains("-crossroads-landscape-frame"))yield return LandscapeViews(player,orbit,rig,CrossroadsStudyBuilder.Read());
                    yield break;
                }
                if(Environment.GetCommandLineArgs().Contains("-crossroads-landscape-only")){yield return LandscapeViews(player,orbit,rig,CrossroadsStudyBuilder.Read());yield break;}
                if(Environment.GetCommandLineArgs().Contains("-crossroads-vegetation-only")){yield return VegetationDiagnostic();yield break;}
                float yaw=orbit.Yaw;
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(100,0)});yield return Frames(3);
                Require(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Yaw))<.01f,"Hovering the mouse rotated the camera without dragging.");
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(100,0)}.WithButton(MouseButton.Right));yield return Frames(3);
                Require(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Yaw)-14)<.1f,"Mouse dragging did not use the bound camera action: delta="+Mathf.DeltaAngle(yaw,orbit.Yaw)+", canOrbit="+orbit.CanOrbit);
                InputSystem.QueueStateEvent(mouse,new MouseState());yaw=orbit.Yaw;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right*.8f});yield return Input.Delay(.4f);
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return Frames(3);
                Require(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Yaw))>10,"Right-stick camera action did not rotate.");
                yaw=orbit.Yaw;Time.timeScale=0;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right});yield return Input.Delay(.2f);
                Require(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Yaw))<.01f,"Paused camera accepted input.");
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return Frames(2);Time.timeScale=1;
                yaw=orbit.Yaw;rig.enabled=false;orbit.Rotate(new Vector2(400,0),true,.016f);
                Require(Mathf.Abs(Mathf.DeltaAngle(yaw,orbit.Yaw))<.01f,"A cinematic camera owner did not suppress orbit.");rig.enabled=true;
                var beforeYaw=orbit.Yaw;player.transform.rotation=Quaternion.Euler(0,35,0);yield return Frames(2);
                Require(Mathf.Abs(Mathf.DeltaAngle(beforeYaw,orbit.Yaw))<.01f,"Character facing pulled the camera behind its back.");
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(UnityEngine.InputSystem.Key.C));yield return Frames(3);
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return Frames(2);
                Require(Mathf.Abs(Mathf.DeltaAngle(35,orbit.Yaw))<.1f,"Bound recenter action did not use the actor heading.");
                var zoneRoot=new GameObject("Review fixed camera zone");zoneRoot.transform.position=Vector3.one*-1000;
                var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(new Vector3(0,3,-6),Vector3.up,55);
                var zone=zoneRoot.AddComponent<CameraZone>();zone.Configure(profile,rig,200);rig.EnterZone(zone);yield return Input.Delay(.5f);
                Require(!orbit.CanOrbit&&rig.ActiveProfile==profile,"Authored zone did not take camera ownership.");
                rig.ExitZone(zone);yield return Input.Delay(.5f);Require(orbit.CanOrbit&&Mathf.Abs(Mathf.DeltaAngle(35,orbit.Yaw))<.1f,"Leaving the zone lost the player camera angle.");
                Object.Destroy(zoneRoot);Object.Destroy(profile);
                orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,90)/.14f,0),true,.016f);yield return Input.Delay(.6f);yield return Shot("A_Riva_Verso_Atlantide");
                var data=CrossroadsStudyBuilder.Read();var route=data.routes.Single(r=>r.id=="riva_case");
                foreach(var p in route.points.Skip(1).Take(route.points.Length-2))yield return Input.Walk(player,new Vector3(p.x,CrossroadsStudyBuilder.Height(data,p.x,p.z),p.z));
                var d=data.points.Single(p=>p.id=="D");yield return Input.Walk(player,new Vector3(d.x+7,CrossroadsStudyBuilder.Height(data,d.x+7,d.z),d.z));
                orbit.Recenter();yield return Input.Delay(.5f);yield return Shot("D_Case_Artwork_Studio");
                var presenter=player.GetComponentInChildren<PlayerSpritePresenter>();var sprites=new HashSet<Sprite>();
                for(int i=0;i<4;i++){orbit.Rotate(new Vector2(90/.14f,0),true,.016f);yield return Input.Delay(.4f);sprites.Add(presenter.Renderer.sprite);}
                Require(sprites.Count>=3,"Camera orbit did not select the front/back/side character frames.");
                foreach(var p in route.points.Reverse().Skip(1).Where(p=>p.x<20))yield return Input.Walk(player,new Vector3(p.x,CrossroadsStudyBuilder.Height(data,p.x,p.z),p.z));
                var c=data.points.Single(p=>p.id=="C");yield return Input.Walk(player,new Vector3(c.x,CrossroadsStudyBuilder.Height(data,c.x,c.z),c.z));
                foreach(string id in new[]{"putzu_idu","maimoni"}){
                    var branch=data.routes.Single(r=>r.id==id);
                    foreach(var p in branch.points.Skip(1)){
                        var stop=p.Position;
                        if(p==branch.points.Last())stop=Vector3.MoveTowards(stop,branch.points[branch.points.Length-2].Position,2.2f);
                        stop.y=CrossroadsStudyBuilder.Height(data,stop.x,stop.z);yield return Input.Walk(player,stop);
                    }
                    yield return Shot(id=="putzu_idu"?"E_Percorso_Nord":"F_Percorso_Sud");
                    foreach(var p in branch.points.Reverse().Skip(1))yield return Input.Walk(player,new Vector3(p.x,CrossroadsStudyBuilder.Height(data,p.x,p.z),p.z));
                }
                orbit.Recenter();yield return Input.Delay(.5f);yield return Shot("C_Crocevia_Aperto");
                Debug.Log("CROSSROADS MAIN ROUTES VERIFIED: shore, houses, both closed branches and real mouse/gamepad camera controls.");
                yield return DressingReview(player,orbit,rig,data);
                var grass=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r=>r.name=="Erba interattiva 0");
                var block=new MaterialPropertyBlock();grass.GetPropertyBlock(block);
                Require(Vector3.Distance(block.GetVector("_InteractorPosition"),player.transform.position)<.05f,"Grass interactor does not track the player through its property block.");
                Require(grass.sharedMaterial.HasProperty("_InteractorPosition"),"Grass shader must declare the per-renderer interactor property.");
                var camera=Camera.main;rig.enabled=false;var originalPosition=camera.transform.position;var originalRotation=camera.transform.rotation;float originalFov=camera.fieldOfView;
                camera.transform.position=new Vector3(40,130,-90);camera.transform.LookAt(new Vector3(40,0,2));camera.fieldOfView=75;
                yield return Input.Delay(.3f);yield return Shot("Pianta_3D_Diagnostica");
                var tree=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).First();var center=tree.transform.position+Vector3.up*1.6f;
                tree.ForceLOD(0);camera.transform.position=center+new Vector3(4,1.7f,-5);camera.transform.LookAt(center);camera.fieldOfView=55;
                yield return Input.Delay(.3f);yield return Shot("Vegetazione_Dettaglio_Diagnostico");tree.ForceLOD(-1);
                camera.transform.SetPositionAndRotation(originalPosition,originalRotation);camera.fieldOfView=originalFov;rig.enabled=true;
                if(Environment.GetCommandLineArgs().Contains("-crossroads-landscape-frame"))yield return LandscapeViews(player,orbit,rig,data);
                Debug.Log("CROSSROADS STUDY VERIFIED: physical walking A to D, north/south branches, genuine mouse drag, gamepad stick, recenter, pause/cinematic ownership, authored zone return and directional sprite frames. Study only: no campaign/save certification or final city/house art approval.");
            }
            finally{
                Time.timeScale=1;if(mouse!=null)InputSystem.RemoveDevice(mouse);if(pad!=null)InputSystem.RemoveDevice(pad);
                foreach(var device in externalPointers)if(device.added)InputSystem.EnableDevice(device);
                if(physicsTarget!=null){if(Camera.main!=null)Camera.main.targetTexture=null;physicsTarget.Release();Object.Destroy(physicsTarget);}
                if(sun!=null)sun.shadows=sunShadows;
            }
        }
        private static IEnumerator Frames(int count){int end=Time.frameCount+count;while(Time.frameCount<end)yield return null;}
        private static IEnumerator LandscapeViews(PlayerMotor player,OpenZoneCameraOrbit orbit,ZoneCameraController rig,CrossroadsStudyBuilder.Layout data)
        {
            var controller=player.GetComponent<CharacterController>();var position=player.transform.position;
            float yaw=orbit.Yaw,pitch=orbit.Pitch;
            try{
                foreach(var point in data.points){
                    var p=point.Position+(point.id=="A"?Vector3.left*4:point.id=="D"?Vector3.right*7:Vector3.zero);p.y=CrossroadsStudyBuilder.Height(data,p.x,p.z)+.08f;
                    if(point.id=="E"||point.id=="F"){
                        var branch=data.routes.Single(r=>r.id==(point.id=="E"?"putzu_idu":"maimoni"));
                        p=Vector3.MoveTowards(point.Position,branch.points[branch.points.Length-2].Position,2.2f);
                        p.y=CrossroadsStudyBuilder.Height(data,p.x,p.z)+.08f;
                    }
                    controller.enabled=false;player.transform.position=p;controller.enabled=true;Physics.SyncTransforms();
                    foreach(float bearing in new[]{0f,90f,180f,270f}){
                        orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,bearing)/.14f,(orbit.Pitch-14)/.14f),true,.016f);rig.SnapToActiveProfile();
                        yield return Input.Delay(.15f);yield return Shot("Paesaggio_"+point.id+"_"+bearing);
                    }
                    orbit.Rotate(new Vector2(0,-(48-orbit.Pitch)/.14f),true,.016f);rig.SnapToActiveProfile();
                    yield return Input.Delay(.15f);yield return Shot("Paesaggio_"+point.id+"_Alto");
                }
                foreach(var camp in CrossroadsStudyBuilder.ReadDressing().camps){
                    var p=camp.at.Position+new Vector3(2.4f,0,-2);p.y=CrossroadsStudyBuilder.Height(data,p.x,p.z)+.02f;
                    controller.enabled=false;player.transform.position=p;controller.enabled=true;Physics.SyncTransforms();
                    orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,0)/.14f,(orbit.Pitch-18)/.14f),true,.016f);rig.SnapToActiveProfile();
                    yield return Input.Delay(.3f);yield return Shot("Focolare_"+camp.id);
                }
                var camera=Camera.main;rig.enabled=false;
                camera.transform.position=new Vector3(30,110,-90);camera.transform.LookAt(new Vector3(30,0,5));
                yield return Input.Delay(.2f);yield return Shot("Boschi_Pianta_Diagnostica");rig.enabled=true;
                foreach(var view in new[]{("A",90f),("C",0f),("D",270f)}){
                    var point=data.points.Single(p=>p.id==view.Item1);var p=point.Position+(point.id=="A"?Vector3.left*4:point.id=="D"?Vector3.right*7:Vector3.zero);
                    p.y=CrossroadsStudyBuilder.Height(data,p.x,p.z)+.08f;controller.enabled=false;player.transform.position=p;controller.enabled=true;Physics.SyncTransforms();
                    orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,view.Item2)/.14f,(orbit.Pitch-14)/.14f),true,.016f);rig.SnapToActiveProfile();
                    yield return Input.Delay(.15f);yield return Shot("Paesaggio_"+point.id+"_Ultrawide",1920,810);
                }
                Debug.Log("CROSSROADS LANDSCAPE VIEWS PASSED: 30 A-F orientations, three ultrawide views, both camps and one diagnostic overview; visual fixtures, not extra campaign routes.");
            }finally{
                controller.enabled=false;player.transform.position=position;controller.enabled=true;Physics.SyncTransforms();
                orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,yaw)/.14f,(orbit.Pitch-pitch)/.14f),true,.016f);rig.SnapToActiveProfile();
            }
        }
        private static IEnumerator VegetationDiagnostic()
        {
            var camera=Camera.main;camera.GetComponent<ZoneCameraController>().enabled=false;
            var tree=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).OrderByDescending(t=>t.size).First();tree.ForceLOD(0);
            var center=tree.transform.position+Vector3.up*1.7f;camera.transform.position=center+new Vector3(4,1.5f,-5);camera.transform.LookAt(center);camera.fieldOfView=55;
            var renderers=tree.GetLODs()[0].renderers.Where(r=>r.name.StartsWith("Leaf_")).ToArray();
            var originals=renderers.Select(r=>r.sharedMaterial).ToArray();
            var white=new Material(originals[0]);white.SetTexture("_Opacity_Mask",Texture2D.whiteTexture);
            var lit=new Material(Shader.Find("Universal Render Pipeline/Lit"));lit.SetColor("_BaseColor",Color.green);
            try
            {
                yield return Input.Delay(.3f);yield return Shot("Leaf_Original");
                foreach(var renderer in renderers)renderer.sharedMaterial=white;
                yield return Input.Delay(.3f);yield return Shot("Leaf_WhiteMask");
                foreach(var renderer in renderers)renderer.sharedMaterial=lit;
                yield return Input.Delay(.3f);yield return Shot("Leaf_Lit");
            }
            finally{for(int i=0;i<renderers.Length;i++)renderers[i].sharedMaterial=originals[i];Object.Destroy(white);Object.Destroy(lit);tree.ForceLOD(-1);}
        }
        private static IEnumerator Shot(string name,int width=1920,int height=1080)
        {
            if(Environment.GetCommandLineArgs().Contains("-crossroads-no-render"))yield break;
            var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);
            type.GetMethod("SetCustomResolution",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(window,new object[]{new Vector2(width,height),"Crossroads Review "+width+"x"+height});window.Focus();window.Repaint();
            double deadline=EditorApplication.timeSinceStartup+25;
            while(Screen.width!=width||Screen.height!=height){
                Require(EditorApplication.timeSinceStartup<deadline,"Game View resolution did not settle: requested "+width+"x"+height+", actual "+Screen.width+"x"+Screen.height);
                window.Repaint();yield return null;
            }
            yield return Input.Delay(.2f);
            string path=Path.GetFullPath(Path.Combine(ReviewDirectory,name+".png"));if(File.Exists(path))File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);yield return Input.Wait(()=>File.Exists(path),"Study Game View capture was not written.");
            var texture=new Texture2D(2,2);try{texture.LoadImage(File.ReadAllBytes(path));int magenta=texture.GetPixels32().Count(p=>p.r>245&&p.b>245&&p.g<10);Require(magenta<30,"Study has a visible missing shader/material.");}finally{Object.Destroy(texture);}
        }
    }
}
