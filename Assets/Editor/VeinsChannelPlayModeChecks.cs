using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsChannelPlayModeChecks
    {
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        public static IEnumerator Verify()
        {
            var gate=Object.FindObjectsByType<DiviniumShardana.Story.StoryRouteGateInteractable>(FindObjectsSortMode.None)
                .Single(g=>g.name=="Passaggio dopo il reclutamento");
            yield return Input.Delay(.1f);
            Require(gate.IsOpen&&!gate.transform.GetChild(0).gameObject.activeSelf,"Recruitment gate kept a closed visual after the flag changed.");
            yield return Walk(-34,-44);
            yield return Input.Delay(.8f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Channel camera collapsed into the player.");
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Channel"+size.x+".png",size.x,size.y);
            yield return CompareWater();
            foreach(float z in new[]{-46f,-43f,-36f})
            {
                yield return Walk(-34,z);yield return Push(new Vector3(-31.25f,0,z),.8f);
                Require(Player.transform.position.x < -32.3f,"West bank barrier leaked at "+z);
            }
            yield return Walk(-34,-47);yield return Push(new Vector3(-34,0,-54),.8f);
            Require(Player.transform.position.z > -48.5f,"Player passed the upstream closure.");
            yield return Input.Delay(.8f);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ChannelInlet1920.png",1920,1080,beforeRead:()=>
            {
                var foot=Camera.main.WorldToViewportPoint(Player.transform.position);var head=Camera.main.WorldToViewportPoint(Player.transform.position+Vector3.up*1.9f);
                Require(foot.z>0&&foot.y>.02f&&head.y<.98f&&Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Inlet framing clips or magnifies the characters.");
            });
            yield return Walk(-34,-39);yield return Walk(-29,-39);
            float followerDeadline=Time.unscaledTime+5;
            while(Object.FindFirstObjectByType<CompanionFollower>().transform.position.x <= -30f && Time.unscaledTime<followerDeadline)yield return null;
            var follower=Object.FindFirstObjectByType<CompanionFollower>();
            if(follower.transform.position.x<=-30)DiagnoseFollower(follower);
            Require(follower.transform.position.x > -30,"Jonah did not complete the wooden bridge crossing.");
            Debug.Log("VEINS FOLLOWER CROSSING: player="+Player.transform.position+"; Jonah="+Object.FindFirstObjectByType<CompanionFollower>().transform.position);
            yield return Input.Delay(.6f);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ChannelCrossing1920.png",1920,1080);
            foreach(float z in new[]{-46f,-43f,-36f})
            {
                yield return Walk(-29,z);yield return Push(new Vector3(-31.25f,0,z),.8f);
                Require(Player.transform.position.x > -30.2f,"East bank barrier leaked at "+z);
            }
            yield return Walk(-32,-39);
            yield return Push(new Vector3(-31.5f,0,-35),.8f);
            Require(Player.transform.position.z < -37.7f,"North bridge edge leaked.");
            yield return Walk(-32,-40);yield return Push(new Vector3(-31.5f,0,-44),.8f);
            Require(Player.transform.position.z > -40.3f,"South bridge edge leaked.");
            yield return Reload(false);
            yield return VerifyBend();
            yield return Walk(-34,-39);yield return Walk(-34,-31);yield return Walk(-25,-28);
            yield return Input.Delay(.5f);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ChannelOutlet1920.png",1920,1080);
            yield return Walk(-34,-31);yield return Walk(-34,-39);yield return Walk(-29,-39);
            yield return Walk(-34,-39);yield return Walk(-42,-44);
            Require(Vector3.Distance(Object.FindFirstObjectByType<CompanionFollower>().transform.position,Player.transform.position)<4,
                "Jonah was stranded after the return.");
            yield return Reload(true);
            Debug.Log("VEINS CHANNEL VERIFIED: both banks, bridge in both directions, six anti-fall pushes, upstream closure, rear camera, retained route, follower and save/load including retired-floor recovery.");
        }
        private static IEnumerator Walk(float x,float z)=>VeinsDungeonPlayModeChecks.Walk(new Vector2(x,z));
        private static IEnumerator CompareWater()
        {
            var water=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(r=>r.name=="Acqua del primo canale");
            var original=water.sharedMaterial;var comparison=new Material(original);
            var surfaces=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.sharedMaterial==original).ToArray();
            try
            {
                foreach(var r in surfaces)r.sharedMaterial=comparison;
                comparison.SetFloat("_SurfaceScale",2.22f);comparison.SetFloat("_NormalStrength",.04f);comparison.SetFloat("_WaterSpeed",.13f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("WaterBefore1920.png",1920,1080);
                comparison.CopyPropertiesFromMaterial(original);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("WaterAfter1920.png",1920,1080);
            }
            finally{foreach(var r in surfaces)if(r!=null)r.sharedMaterial=original;Object.Destroy(comparison);}
        }
        private static IEnumerator VerifyBend()
        {
            yield return Walk(-29,-36);yield return Walk(-29,-34);yield return Walk(-28.5f,-33);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Inner bend camera collapsed.");
            yield return Push(new Vector3(-31,0,-31),.8f);
            Require(VeinsBendBuilder.GroundAt(Player.transform.position.x,Player.transform.position.z,out _),"Inner bend barrier leaked.");
            yield return Walk(-29,-39);yield return Walk(-34,-39);yield return Walk(-34,-34);
            yield return Walk(-33,-31);yield return Input.Delay(1);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("BendApproach1920.png",1920,1080);
            yield return Walk(-31,-28.5f);yield return Walk(-28.5f,-28);
            yield return Input.Delay(1);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Bend"+size.x+".png",size.x,size.y);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"East-facing bend camera collapsed.");
            yield return Walk(-25,-28);Require(Player.transform.position.y>0,"New east gallery entrance is unsupported.");yield return Walk(-29,-28);
            foreach(float angle in new[]{15f,45f,75f})
            {
                float a=angle*Mathf.Deg2Rad;
                yield return Walk(-27.5f-6.3f*Mathf.Cos(a),-34.5f+6.3f*Mathf.Sin(a));
                yield return Push(new Vector3(-27.5f-3.7f*Mathf.Cos(a),0,-34.5f+3.7f*Mathf.Sin(a)),.9f);
                Require(VeinsBendBuilder.GroundAt(Player.transform.position.x,Player.transform.position.z,out _),"Outer curve barrier leaked at "+angle);
            }
            yield return Walk(-31,-28.5f);yield return Reload(false);
            yield return Walk(-25,-28);yield return Walk(-29,-28);
            yield return Walk(-31,-28.5f);yield return Walk(-33,-31);yield return Walk(-34,-34);yield return Walk(-34,-39);
            float until=Time.unscaledTime+4;
            while(Vector3.Distance(Object.FindFirstObjectByType<CompanionFollower>().transform.position,Player.transform.position)>3.5f&&Time.unscaledTime<until)yield return null;
            Require(Vector3.Distance(Object.FindFirstObjectByType<CompanionFollower>().transform.position,Player.transform.position)<3.5f,"Jonah was stranded at the bend.");
            yield return Reload(true,new Vector3(-29,0,-30));
            Debug.Log("VEINS BEND VERIFIED: both banks, curved water barriers, east closure, native camera turn, follower return, retained B access and save/load on the curve.");
        }
        private static void DiagnoseFollower(CompanionFollower follower)
        {
            var trail=(List<Vector3>)typeof(CompanionFollower).GetField("trail",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(follower);
            var p=follower.transform.position;var next=trail.Count>1?Vector3.MoveTowards(p,trail[1],.12f):p;
            bool Ignore(Collider c)=>c.transform.IsChildOf(follower.transform)||c.transform.IsChildOf(Player.transform);
            var ground=Physics.RaycastAll(next+Vector3.up,Vector3.down,2.5f,~0,QueryTriggerInteraction.Ignore).Where(h=>!Ignore(h.collider)&&h.normal.y>.65f).OrderBy(h=>h.distance).ToArray();
            if(ground.Length>0)next.y=ground[0].point.y+.015f;
            var overlap=Physics.OverlapCapsule(next+Vector3.up*.35f,next+Vector3.up*1.25f,.24f,~0,QueryTriggerInteraction.Ignore).Where(c=>!Ignore(c));
            var direction=Vector3.ProjectOnPlane(next-p,Vector3.up);
            var hits=Physics.CapsuleCastAll(p+Vector3.up*.35f,p+Vector3.up*1.25f,.24f,direction.normalized,direction.magnitude+.025f,~0,QueryTriggerInteraction.Ignore).Where(h=>!Ignore(h.collider)&&h.normal.y<.65f);
            Debug.Log("FOLLOWER DIAGNOSTIC: available="+follower.IsAvailable+" following="+follower.IsFollowing+" action="+follower.IsPerformingAction+" input="+PlayerInputReader.CanReadGameplayInput+
                " p="+p+" next="+next+" trail="+string.Join(";",trail.Take(5))+" ground="+string.Join(";",ground.Select(h=>h.collider.name+" "+h.point))+
                " overlaps="+string.Join(";",overlap.Select(c=>c.name))+" casts="+string.Join(";",hits.Select(h=>h.collider.name+" normal="+h.normal+" distance="+h.distance)));
        }
        private static IEnumerator Push(Vector3 destination,float seconds)
        {
            float until=Time.unscaledTime+seconds;
            while(Time.unscaledTime<until)
            {Input.MoveTowards(Player,destination,true);Require(Player.transform.position.y>-.05f,"Player fell into the water.");yield return null;}
            Input.StopMovement();yield return null;
        }
        private static IEnumerator Reload(bool legacy,Vector3? retiredPosition=null)
        {
            Require(Save.SaveNow(),"Channel save failed.");var saved=GameSaveManager.Load(Save.ActiveSlotIndex);
            if(legacy){saved.player.position=new SerializableVector3(retiredPosition??new Vector3(-38,0,-33));Require(GameSaveManager.Save(saved),"Legacy fixture failed.");}
            var before=Save;LoadingScreen.LoadScene(saved.sceneName);
            yield return Input.Wait(()=>Save!=before&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Channel reload failed.",30);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Vector3.Distance(Player.transform.position,legacy?VeinsArrivalRoomBuilder.Arrival:saved.player.position.ToVector3())<.4f,
                "Reload lost valid bridge placement or failed to recover removed ground.");
            var restored=Save.CaptureCurrentStateSnapshot();
            Require(JsonUtility.ToJson(restored.party)==JsonUtility.ToJson(saved.party)&&restored.bronze==saved.bronze&&
                restored.inventory.Select(v=>JsonUtility.ToJson(v)).SequenceEqual(saved.inventory.Select(v=>JsonUtility.ToJson(v)))&&
                restored.quests.Select(v=>JsonUtility.ToJson(v)).SequenceEqual(saved.quests.Select(v=>JsonUtility.ToJson(v))),
                "Channel reload changed party, inventory, quests or currency.");
            Require(new HashSet<string>(restored.unlockedFlags).SetEquals(saved.unlockedFlags)&&saved.customData.All(e=>ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e,restored.customData.Find(v=>v.key==e.key))),
                "Channel reload changed story flags or persistent progression.");
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
