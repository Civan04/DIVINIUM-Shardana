using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyPlayModeChecks
    {
        private const float NavigationRadius=.62f;
        private static IEnumerator DressingReview(PlayerMotor player,OpenZoneCameraOrbit orbit,ZoneCameraController rig,CrossroadsStudyBuilder.Layout data)
        {
            var plan=CrossroadsStudyBuilder.ReadDressing();var follower=Object.FindFirstObjectByType<CompanionFollower>();
            Require(follower!=null&&follower.IsFollowing&&follower.IsAvailable,"Jonah did not follow using the real party/follower components.");
            Require(Vector3.Distance(player.transform.position,follower.transform.position)<3.5f,"Jonah became stranded on the main route.");
            var leaf=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).First().GetLODs()[0].renderers.First(r=>r.name.StartsWith("Leaf_"));
            var block=new MaterialPropertyBlock();
            try{
                Time.timeScale=0;yield return Frames(2);leaf.GetPropertyBlock(block);
                Require(block.GetFloat("_Wind_Strength")==0,"Paused trees still animate.");
            }finally{Time.timeScale=1;}
            yield return Frames(2);leaf.GetPropertyBlock(block);
            float expected=DiviniumShardana.Settings.GameSettingsStore.ReduceMotion?0:.035f;
            Require(Mathf.Abs(block.GetFloat("_Wind_Strength")-expected)<.001f,"Tree motion did not resume according to Reduce Motion.");
            var original=player.transform.position;float yaw=orbit.Yaw,pitch=orbit.Pitch;
            foreach(var camp in plan.camps){
                var destination=camp.at.Position;destination.y=CrossroadsStudyBuilder.Height(data,destination.x,destination.z);
                foreach(var waypoint in FindWalkablePath(player,follower,data,plan,destination))yield return Input.Walk(player,waypoint);
                yield return Input.Delay(.5f);
                Require(Vector3.Distance(player.transform.position,follower.transform.position)<3.5f,"Jonah cannot reach camp "+camp.id);
                orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,0)/.14f,(orbit.Pitch-18)/.14f),true,.016f);rig.SnapToActiveProfile();
                yield return Input.Delay(.2f);yield return Shot("Focolare_"+camp.id);
                foreach(var waypoint in FindWalkablePath(player,follower,data,plan,original))yield return Input.Walk(player,waypoint);
                Debug.Log("CROSSROADS CAMP WALK VERIFIED: "+camp.id);
            }
            var settings=DiviniumShardana.Settings.GameSettingsStore.Load();var hold=settings.Clone();hold.sprintModeIndex=0;
            try{
                DiviniumShardana.Settings.GameSettingsStore.Save(hold);
                var target=original+Vector3.right*3;target.y=CrossroadsStudyBuilder.Height(data,target.x,target.z);
                bool ran=false;double stop=UnityEditor.EditorApplication.timeSinceStartup+5;
                while(Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude>.18f){
                    Require(UnityEditor.EditorApplication.timeSinceStartup<stop,"Short bound-sprint check timed out.");
                    Input.MoveTowards(player,target,true);ran|=player.IsRunning;yield return null;
                }
                Require(ran,"The bound sprint command did not activate running.");Input.StopMovement();yield return Frames(2);
            }finally{Input.StopMovement();DiviniumShardana.Settings.GameSettingsStore.Save(settings);}
            yield return Input.Walk(player,original);yield return Input.Delay(.4f);
            Require(Vector3.Distance(player.transform.position,follower.transform.position)<3.5f,"Jonah did not recover the following distance after sprinting.");
            var gate=Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(g=>g.GateId=="gf01_salinas_flock");
            Require(!gate.IsOpen,"The flock opened before its original story flag.");
            var progress=Object.FindFirstObjectByType<GameProgressSaveComponent>();var snapshot=new GameSaveData();progress.CaptureSave(snapshot);
            try{
                progress.UnlockFlag(GameProgressFlags.SalinasRouteOpen);gate.RefreshState(true);yield return Frames(2);
                Require(gate.IsOpen&&!gate.GetComponent<BoxCollider>().enabled,"The original flock unlock no longer opens the collider.");
            }finally{progress.RestoreSave(snapshot);gate.RefreshState(true);}
            Require(!gate.IsOpen,"The temporary gate fixture was not restored.");
            var controller=player.GetComponent<CharacterController>();int probes=0;
            try{
                for(int i=0;i<plan.boundary.Length&&probes<6;i++){
                    if(plan.boundaryOpenings.Contains(i))continue;
                    var a=plan.boundary[i].Position;var b=plan.boundary[(i+1)%plan.boundary.Length].Position;
                    var center=(a+b)/2;var direction=(b-a).normalized;var outward=new Vector3(direction.z,0,-direction.x);
                    if(CrossroadsStudyBuilder.Inside(plan.boundary,center+outward))outward=-outward;
                    var inside=center-outward*1.2f;inside.y=CrossroadsStudyBuilder.Height(data,inside.x,inside.z)+.02f;
                    if(!CanStand(inside,player,follower,data))continue;
                    controller.enabled=false;player.transform.position=inside;controller.enabled=true;Physics.SyncTransforms();
                    controller.Move(outward*4);yield return Frames(2);
                    Require(Vector3.Dot(player.transform.position-center,outward)<.05f,"Player crossed boundary segment "+i);
                    probes++;
                }
                Require(probes>=3,"Too few dry-land boundary probes.");
            }finally{
                controller.enabled=false;player.transform.position=original;controller.enabled=true;Physics.SyncTransforms();
                orbit.Rotate(new Vector2(Mathf.DeltaAngle(orbit.Yaw,yaw)/.14f,(orbit.Pitch-pitch)/.14f),true,.016f);rig.SnapToActiveProfile();
            }
            yield return Input.Delay(.4f);
            Debug.Log("CROSSROADS DRESSING VERIFIED: real Jonah follower along main routes and physical walks to both decorative camps; "+probes+" actual CharacterController boundary pushes; original flock flag opens/closes the gate in an in-memory fixture, no save session or campaign mutations.");
        }
        private static bool CanStand(Vector3 p,PlayerMotor player,CompanionFollower follower,CrossroadsStudyBuilder.Layout data)
        {
            if(CrossroadsStudyBuilder.Height(data,p.x,p.z)<.55f)return false;
            return !Physics.OverlapCapsule(p+Vector3.up*.72f,p+Vector3.up*1.5f,NavigationRadius,~0,QueryTriggerInteraction.Ignore)
                .Any(c=>!c.transform.IsChildOf(player.transform)&&!c.transform.IsChildOf(follower.transform));
        }
        // Verification-only grid search checks the real colliders; it adds no runtime navigation system.
        private static List<Vector3> FindWalkablePath(PlayerMotor player,CompanionFollower follower,CrossroadsStudyBuilder.Layout data,CrossroadsStudyBuilder.Dressing plan,Vector3 destination)
        {
            Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
            Vector3 Position(Vector2Int c)=>new Vector3(c.x,CrossroadsStudyBuilder.Height(data,c.x,c.y)+.02f,c.y);
            var start=Cell(player.transform.position);var goal=Cell(destination);
            var queue=new Queue<Vector2Int>();var previous=new Dictionary<Vector2Int,Vector2Int>();var valid=new Dictionary<Vector2Int,bool>();
            queue.Enqueue(start);previous[start]=start;
            var steps=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            while(queue.Count>0&&!previous.ContainsKey(goal)){
                var cell=queue.Dequeue();
                foreach(var step in steps){
                    var next=cell+step;if(previous.ContainsKey(next))continue;
                    var p=Position(next);
                    if(!valid.TryGetValue(next,out bool clear)){
                        clear=CrossroadsStudyBuilder.Inside(plan.boundary,p)&&CanStand(p,player,follower,data);valid[next]=clear;
                    }
                    if(!clear)continue;
                    var from=Position(cell);var delta=p-from;
                    if(Physics.CapsuleCastAll(from+Vector3.up*.72f,from+Vector3.up*1.5f,NavigationRadius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore)
                        .Any(h=>!h.collider.transform.IsChildOf(player.transform)&&!h.collider.transform.IsChildOf(follower.transform)))continue;
                    previous[next]=cell;queue.Enqueue(next);
                }
            }
            Require(previous.ContainsKey(goal),"No collision-safe path to "+destination);
            var path=new List<Vector2Int>();for(var c=goal;c!=start;c=previous[c])path.Add(c);path.Add(start);path.Reverse();
            var result=new List<Vector3>();
            for(int i=1;i<path.Count;i++)if(i==path.Count-1||path[i]-path[i-1]!=path[i+1]-path[i])result.Add(Position(path[i]));
            result.Add(destination);return result;
        }
    }
}
