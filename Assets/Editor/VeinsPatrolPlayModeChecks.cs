using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsPatrolPlayModeChecks
    {
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static StoryRouteGateInteractable Gate=>Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(g=>g.name=="Passaggio della Pattuglia");
        private static IEnumerator Walk(float x,float z)=>VeinsDungeonPlayModeChecks.Walk(new Vector2(x,z));
        private static IEnumerator Finish()=>VeinsDungeonPlayModeChecks.FinishActivity();
        private static int Bandages(GameSaveData data)=>data.inventory.Where(e=>e.itemId=="linen_bandage").Sum(e=>e.quantity);
        public static IEnumerator Verify(bool stopBeforeCollector = false)
        {
            Directory.CreateDirectory("Library/VeinsDungeon/Screenshots");
            yield return VeinsFirstGalleryPlayModeChecks.OpenFirstSeal();
            yield return Walk(-15.25f,-21.5f);
            Require(!World.IsEncounterDefeated("gf01_veins_patrol")&&!CombatController.IsCombatActive,"Patrol activated at the arrival.");
            var before=Save.CaptureCurrentStateSnapshot();
            Require(!Gate.IsOpen,"Patrol grate is initially open.");
            yield return Walk(-18.5f,-18);yield return Walk(-23.7f,-17.4f);yield return Input.Delay(.5f);
            Require(!CombatController.IsCombatActive&&!World.IsEncounterDefeated("gf01_veins_patrol"),"B1 room is not safe before engagement.");
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Cache camera is pressed into Kaelo.");
            Input.MoveTowards(Player,PatrolLayoutSaveMigration.ChestPosition);yield return Input.Delay(.08f);Input.StopMovement();yield return Input.Delay(.3f);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("PatrolCache"+size.x+".png",size.x,size.y);
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BandageReserveId,true);
            var collected=Save.CaptureCurrentStateSnapshot();
            Require(Bandages(collected)==Bandages(before)+2&&collected.bronze==before.bronze,"B1 did not grant exactly its original two bandages.");
            yield return Reload("inside B1");
            Require(Bandages(Save.CaptureCurrentStateSnapshot())==Bandages(collected),"B1 duplicated on reload.");
            yield return Walk(-24,-19);
            yield return Push(new Vector3(-24,-1.5f,-23),.7f);
            Require(Player.transform.position.z>-20.5f,"Cache has a second exit through its south wall.");
            yield return Walk(-23,-18);yield return Walk(-17,-18);yield return Walk(-11.7f,-18);
            yield return Push(new Vector3(-9,-1.5f,-18),.8f);
            Require(Player.transform.position.x < -11,"Player crossed into the patrol channel.");
            yield return Walk(-13,-17);yield return Walk(-13,-14);yield return Input.Delay(.5f);
            Require(!CombatController.IsCombatActive,"Patrol engagement starts before the screened approach.");
            var patrol=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a=>a.WorldEncounterId=="gf01_veins_patrol");
            var planes=GeometryUtility.CalculateFrustumPlanes(Camera.main);
            foreach(var sprite in patrol.GetComponentsInChildren<SpriteRenderer>())
            {
                Require(sprite.enabled&&sprite.gameObject.activeInHierarchy&&GeometryUtility.TestPlanesAABB(planes,sprite.bounds),"Patrol member is outside the approach camera.");
                var direction=sprite.bounds.center-Camera.main.transform.position;
                Require(!Physics.RaycastAll(Camera.main.transform.position,direction.normalized,direction.magnitude-.05f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider.GetComponentInParent<PlayerMotor>()==null&&
                    h.collider.GetComponentInParent<CompanionFollower>()==null&&h.collider.GetComponentInParent<WorldEncounterActor>()==null),
                    "Patrol member is hidden behind the approach geometry.");
            }
            yield return ChapterOnePanoramaPlayModeChecks.Capture("PatrolApproach1920.png",1920,1080);
            yield return Reload("before native patrol");
            var prePatrol=Save.CaptureCurrentStateSnapshot();
            yield return Walk(PatrolLayoutSaveMigration.PatrolPosition.x,PatrolLayoutSaveMigration.PatrolPosition.z);
            yield return Finish();
            Require(World.IsEncounterDefeated("gf01_veins_patrol"),"Native patrol was not defeated.");
            yield return Input.Wait(()=>Gate.IsOpen,"Grate did not open after victory.",5);
            yield return Reload("after native patrol");
            yield return Walk(-12.75f,-5.25f);yield return Walk(-4.7f,-5.25f);yield return Input.Delay(.5f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Connector camera is pressed into Kaelo.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("PatrolConnector1920.png",1920,1080);
            if (stopBeforeCollector) yield break;
            yield return Walk(-2,-6);yield return Reload("retained Collector connection");
            var postPatrol=Save.CaptureCurrentStateSnapshot();
            yield return Walk(-4.7f,-5.25f);yield return Walk(-12.75f,-5.25f);yield return Walk(-13,-14);
            yield return Walk(-13,-17);yield return Walk(-15,-21.5f);yield return Walk(-15,-28);
            yield return Walk(-23,-28);yield return Walk(-31,-28.5f);yield return Walk(-34,-39);yield return Walk(-42,-44);
            Require(Vector3.Distance(Player.transform.position,Object.FindFirstObjectByType<CompanionFollower>().transform.position)<4,"Jonah was stranded on the return.");
            foreach(var data in new[]{prePatrol,postPatrol})
            {
                bool won=data==postPatrol;
                data.customData.RemoveAll(e=>e.key==PatrolLayoutSaveMigration.VersionKey);
                data.player.position=new SerializableVector3(new Vector3(-9.75f,-1.5f,-18));
                yield return Load(data);
                Require(Vector3.Distance(Player.transform.position,won?PatrolLayoutSaveMigration.SafeAfter:PatrolLayoutSaveMigration.SafeBefore)<.4f,
                    "Legacy save on the retired floor was not recovered safely.");
                Require(World.IsEncounterDefeated("gf01_veins_patrol")==won,"Legacy migration changed patrol victory.");
            }
            Debug.Log("PATROL VERIFIED: lateral cache safety/two bandages once, native 2v2 and opening, water barriers, Collector connector and return; four save/load stages; legacy saves before/after victory without extra rewards.");
        }
        private static IEnumerator Push(Vector3 target,float seconds)
        {
            float end=Time.unscaledTime+seconds;
            while(Time.unscaledTime<end){Input.MoveTowards(Player,target,true);Require(Player.transform.position.y>-2,"Fell below the patrol banks.");yield return null;}
            Input.StopMovement();yield return null;
        }
        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(),"Save failed "+label);var saved=GameSaveManager.Load(Save.ActiveSlotIndex);yield return Load(saved);
            Require(Vector3.Distance(Player.transform.position,saved.player.position.ToVector3())<.4f,"Reload moved a valid position "+label);
        }
        private static IEnumerator Load(GameSaveData data)
        {
            Require(GameSaveManager.Save(data),"Private save failed.");var previous=Save;LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(()=>Save!=previous&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Patrol reload failed.",30);
            yield return Finish();yield return Input.Delay(.3f);var after=Save.CaptureCurrentStateSnapshot();
            Require(data.bronze==after.bronze&&JsonUtility.ToJson(data.party)==JsonUtility.ToJson(after.party)&&
                data.inventory.Select(e=>JsonUtility.ToJson(e)).SequenceEqual(after.inventory.Select(e=>JsonUtility.ToJson(e)))&&
                data.quests.Select(e=>JsonUtility.ToJson(e)).SequenceEqual(after.quests.Select(e=>JsonUtility.ToJson(e)))&&
                data.customData.All(e=>ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e,after.customData.Find(v=>v.key==e.key))),
                "Load changed saved resources, quests or progression.");
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
