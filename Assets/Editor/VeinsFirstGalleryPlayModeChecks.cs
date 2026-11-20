using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsFirstGalleryPlayModeChecks
    {
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static CompanionSupportInteractable Support=>Object.FindObjectsByType<CompanionSupportInteractable>(FindObjectsSortMode.None).Single(s=>s.InteractionId==FirstBattitoLayoutMigration.SupportId);
        private static ContextualWorldInteractable Command=>Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(s=>s.InteractionId==ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant());
        private static WorldMechanismPresentation Seal=>Object.FindObjectsByType<WorldMechanismPresentation>(FindObjectsSortMode.None).Single(s=>s.name=="Sigillo del Primo Battito");
        private static WorldWaterFlowPresentation Flow=>Object.FindFirstObjectByType<WorldWaterFlowPresentation>();
        private static IEnumerator Walk(float x,float z)=>VeinsDungeonPlayModeChecks.Walk(new Vector2(x,z));
        private static IEnumerator Finish()=>VeinsDungeonPlayModeChecks.FinishActivity();
        public static IEnumerator OpenFirstSeal()
        {
            if(!World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId))
            {yield return Walk(-22,-27.5f);yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.FirstDiscoveryId);}
            if(!Support.IsCompleted)
            {yield return Walk(-26,-26.5f);yield return VeinsDungeonPlayModeChecks.Activate(Support);yield return Input.Wait(()=>!Support.IsBusy,"Initial support did not finish.",15);yield return Finish();}
            if(!Command.IsCompleted)
            {
                yield return Walk(-26,-23);yield return Walk(-22,-23);yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.FirstBattitoId);
                yield return Finish();
                var contact=Seal.GetComponentInChildren<DiviniumShardana.Audio.WorldMechanismContactAudio>();
                if(contact!=null)Require(contact.ContactsPlayed==1,"The first seal must produce exactly one completion contact.");
            }
            yield return Finish();Require(Support.IsCompleted&&Command.IsCompleted,"First seal incomplete.");
            var footsteps=Player.GetComponent<DiviniumShardana.Audio.WorldFootstepAudio>();
            if(footsteps!=null)Require(footsteps.StepsPlayed>0,"Actual traversal generated no player footsteps.");
        }
        public static IEnumerator Verify()
        {
            yield return Walk(-22,-27.5f);yield return Input.Delay(.8f);
            Require(!Support.CanInteract(Player.gameObject)&&!Command.CanInteract(Player.gameObject),"Discovery can be skipped.");
            var initial=Save.CaptureCurrentStateSnapshot();
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("FirstGallery"+size.x+".png",size.x,size.y);
            yield return Walk(-18,-28);yield return Push(new Vector3(-14,0,-28),1);Require(Player.transform.position.x < -16.6f,"Closed seal bypassed on north bank.");
            yield return Walk(-19,-28);yield return Walk(-19,-33);yield return Walk(-18,-33);yield return Push(new Vector3(-14,0,-33),1);
            Require(Player.transform.position.x < -16.6f,"Closed seal bypassed on south bank.");
            yield return Walk(-19,-33);yield return Walk(-19,-28);yield return Walk(-22,-27.5f);
            yield return Reload("before discovery");
            var discovery=Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.FirstDiscoveryId);
            yield return VeinsDungeonPlayModeChecks.Activate(discovery);
            Require(DialogueController.IsDialogueActive&&discovery.IsPerceptionPreviewVisible,"The discovery dialogue or preview did not start.");
            yield return Input.Delay(4.3f);
            Require(discovery.IsPerceptionPreviewVisible,"Dialogue consumed the Perception preview before exploration resumed.");
            yield return Finish();
            Require(!Support.IsCompleted&&!Command.IsCompleted,"Perception opened the doors.");
            Require(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Contorni del vano di servizio").gameObject.activeSelf,"Perception outlines are hidden.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("FirstPerception1920.png",1920,1080);
            yield return Input.Delay(4.3f);Require(!discovery.IsPerceptionPreviewVisible&&discovery.IsCompleted,"The first blue preview stayed on permanently.");
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.FirstDiscoveryId);
            Require(discovery.IsPerceptionPreviewVisible,"The completed first discovery cannot be inspected again.");
            yield return Reload("after discovery");Require(!Support.IsCompleted&&!Command.IsCompleted,"Reload merged the three stages.");
            Require(!Support.CanInteract(Player.gameObject),"Sostenere is usable before its introduction at the edge of the trigger.");
            Require(!Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.FirstDiscoveryId).IsPerceptionPreviewVisible,"Loading replayed the first preview.");
            yield return Walk(-26,-26.5f);
            Require(Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(VeinsStabilityBuilder.IntroId)&&!Support.IsCompleted,"Sostenere was not introduced before its first use.");
            string temp=GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex)+".tmp";
            Directory.CreateDirectory(temp);
            try
            {
                yield return VeinsDungeonPlayModeChecks.Activate(Support);
                yield return Input.Wait(()=>Support.IsBusy,"Support did not take control.",3);
                Require(!Save.SaveNow(),"Support allowed saving during movement.");
                yield return Input.Wait(()=>!Support.IsBusy,"Jonah did not lift the service gate.",15);
                Require(Support.IsCompleted&&Support.LastSaveError!=null,"Failed support write lost the in-memory opening.");
            }
            finally{Directory.Delete(temp,true);}
            yield return Finish();
            yield return VeinsDungeonPlayModeChecks.Activate(Support);yield return Finish();
            Require(Support.LastSaveError==null&&!Command.IsCompleted&&!World.IsInteractionCompleted(VeinsLayoutSaveMigration.SupportId),"Support retry changed another mechanism.");
            yield return Reload("after support");
            yield return Walk(-22,-27.5f);Require(!Command.CanInteract(Player.gameObject),"Command can be used through the opaque front wall.");
            yield return Walk(-26,-23);yield return Walk(-22,-23);yield return Input.Delay(.6f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.5f,"Service-room camera is pressed into the player.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("FirstServiceRoom1920.png",1920,1080);
            Directory.CreateDirectory(temp);
            try
            {
                yield return VeinsDungeonPlayModeChecks.Activate(Command);yield return Input.Delay(.3f);
                Require(!Command.IsCompleted&&!Seal.IsAnimating&&Flow.CurrentSpeed<.001f,"Failed rearm committed a door or water state.");
            }
            finally{Directory.Delete(temp,true);}
            yield return VeinsDungeonPlayModeChecks.Activate(Command);
            yield return Input.Wait(()=>Seal.IsAnimating,"Seal did not animate after successful rearm.",3);
            Require(!DialogueController.IsDialogueActive&&Flow.CurrentSpeed<.001f&&!Save.SaveNow(),"Rearm reaction/water/save started before the doors cleared.");
            yield return Input.Wait(()=>!Seal.IsAnimating,"Full-width seal stayed closed.",5);
            yield return Input.Wait(()=>DialogueController.Instance.ActiveDialogue?.ConversationId=="gf01_first_battito_rearm","Rearm reaction did not start after opening.",5);
            yield return Finish();yield return Input.Wait(()=>Flow.CurrentSpeed>.034f,"Current did not resume.",5);
            Require(World.IsInteractionCompleted(FirstBattitoLayoutMigration.SupportId)&&!World.IsInteractionCompleted(VeinsLayoutSaveMigration.SupportId),"First support completed the later beam.");
            yield return Reload("after rearm");Require(Flow.CurrentSpeed>.034f&&!Seal.IsAnimating,"Reload replayed or lost the opened water state.");
            Require(!Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Segnale del collegamento").gameObject.activeSelf,"Reload replayed the transient network signal.");
            var after=Save.CaptureCurrentStateSnapshot();Require(after.bronze==initial.bronze&&JsonUtility.ToJson(after.party)==JsonUtility.ToJson(initial.party)&&
                after.inventory.Select(v=>JsonUtility.ToJson(v)).SequenceEqual(initial.inventory.Select(v=>JsonUtility.ToJson(v))),"Discovery/support/rearm granted resources or changed party health/formation.");
            yield return Walk(-19,-28);yield return Walk(-19,-33);yield return Walk(-15,-33);yield return Walk(-19,-33);yield return Walk(-19,-28);yield return Walk(-15,-28);
            yield return Input.Delay(.8f);yield return ChapterOnePanoramaPlayModeChecks.Capture("FirstSealOpen1920.png",1920,1080);
            yield return Walk(PatrolLayoutSaveMigration.ChestPosition.x,PatrolLayoutSaveMigration.ChestPosition.z-1);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("PatrolCache1920.png",1920,1080);
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BandageReserveId,true);
            yield return Walk(PatrolLayoutSaveMigration.PatrolPosition.x,PatrolLayoutSaveMigration.PatrolPosition.z);yield return Finish();Require(World.IsEncounterDefeated("gf01_veins_patrol"),"Descent did not lead into the native patrol.");
            yield return Walk(-15,-5.5f);yield return Walk(-3,-6);yield return Finish();
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CollectorEntry1920.png",1920,1080);
            yield return Walk(-15,-5.5f);
            yield return Reload("after native patrol");
            File.WriteAllText("Library/FirstGalleryAfterPatrol.json",JsonUtility.ToJson(Save.CaptureCurrentStateSnapshot(),true));
            yield return VerifyReturn();
            var legacy=Save.CaptureCurrentStateSnapshot();legacy.customData.RemoveAll(e=>e.key==FirstBattitoLayoutMigration.VersionKey||e.key=="world.exploration.interaction."+FirstBattitoLayoutMigration.SupportId);
            legacy.player.position=new SerializableVector3(new Vector3(-45,0,-22));yield return Load(legacy);
            Require(Support.IsCompleted&&Command.IsCompleted&&Vector3.Distance(Player.transform.position,new Vector3(-15,.03f,-27.5f))<.4f,"Legacy rearmed save did not retain its return route.");
            initial.customData.RemoveAll(e=>e.key==FirstBattitoLayoutMigration.VersionKey);initial.player.position=new SerializableVector3(new Vector3(-45,0,-22));yield return Load(initial);
            Require(!Support.IsCompleted&&!Command.IsCompleted,"Legacy pre-rearm save received progress.");
            var settings=GameSettingsStore.Load();settings.reduceMotion=true;GameSettingsStore.Save(settings);
            yield return OpenFirstSeal();Require(PlayerInputReader.CanReadGameplayInput&&!Support.IsBusy&&!Seal.IsAnimating,"Reduced motion left a stale action or pause.");
            Debug.Log("FIRST GALLERY VERIFIED: opaque room and blue reveal; separate discovery/support/rearm; real write failure/retry; both bank seals; delayed dialogue/current; save/load at four stages; native chest/patrol; return and legacy/reduced-motion paths.");
        }
        public static IEnumerator VerifyReturn()
        {
            yield return Walk(-15,-22);yield return Walk(-15,-28);yield return Walk(-23,-28);yield return Walk(-31,-28.5f);yield return Walk(-34,-39);yield return Walk(-42,-44);
            Require(Vector3.Distance(Player.transform.position,Object.FindFirstObjectByType<CompanionFollower>().transform.position)<4,"Jonah was stranded on the gallery return.");
        }
        private static IEnumerator Push(Vector3 p,float seconds)
        {float until=Time.unscaledTime+seconds;while(Time.unscaledTime<until){Input.MoveTowards(Player,p,true);Require(Player.transform.position.y>-.1f,"Fell into gallery water.");yield return null;}Input.StopMovement();yield return null;}
        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(),"Save failed "+label);var saved=GameSaveManager.Load(Save.ActiveSlotIndex);yield return Load(saved);
            var current=Save.CaptureCurrentStateSnapshot();Require(Vector3.Distance(Player.transform.position,saved.player.position.ToVector3())<.4f,"Reload displaced player "+label);
            Require(saved.bronze==current.bronze&&JsonUtility.ToJson(saved.party)==JsonUtility.ToJson(current.party)&&
                saved.inventory.Select(v=>JsonUtility.ToJson(v)).SequenceEqual(current.inventory.Select(v=>JsonUtility.ToJson(v)))&&
                saved.quests.Select(v=>JsonUtility.ToJson(v)).SequenceEqual(current.quests.Select(v=>JsonUtility.ToJson(v)))&&
                saved.customData.All(e=>ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e,current.customData.Find(v=>v.key==e.key))),"Reload changed resources/progression "+label);
            Debug.Log("FIRST GALLERY SAVE/LOAD: "+label);
        }
        private static IEnumerator Load(GameSaveData data)
        {Require(GameSaveManager.Save(data),"Fixture save failed.");var before=Save;LoadingScreen.LoadScene(data.sceneName);yield return Input.Wait(()=>Save!=before&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Gallery reload failed.",30);yield return Finish();yield return Input.Delay(.15f);}
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
