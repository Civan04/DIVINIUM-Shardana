using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsFinalSectorPlayModeChecks
    {
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static ContextualWorldInteractable Action(string id)=>Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==id.ToLowerInvariant());
        private static CompanionSupportInteractable Support(string id)=>Object.FindObjectsByType<CompanionSupportInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==id);
        private static IEnumerator Finish()=>VeinsDungeonPlayModeChecks.FinishActivity();
        public static IEnumerator VerifyThresholdOnly()
        {Directory.CreateDirectory("Library/FinalSectorsChecks");yield return Finish();yield return Capture("DawnThreshold");yield return Threshold();}
        public static IEnumerator VerifyFromArrival()
        {
            yield return VeinsFirstGalleryPlayModeChecks.OpenFirstSeal();
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(PatrolLayoutSaveMigration.PatrolPosition.x,PatrolLayoutSaveMigration.PatrolPosition.z));yield return Finish();
            Require(World.IsEncounterDefeated("gf01_veins_patrol"),"First patrol not won natively.");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(19,8));yield return Finish();
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(46,12.7f));yield return VeinsDungeonPlayModeChecks.Activate(Action(PressureGalleryLayoutSaveMigration.GalleryId));yield return Finish();
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(54,34));yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(54,41));yield return Finish();
            Require(World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.CheckpointId),"Checkpoint not won natively.");
            yield return Move(54,48);yield return Verify(false);
        }
        public static IEnumerator Verify(bool optional,bool resume=false)
        {
            Directory.CreateDirectory("Library/FinalSectorsChecks");yield return Finish();
            Require(World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.CheckpointId),"Need an earned post-checkpoint snapshot.");
            if(!resume){
            yield return Move(54,48);yield return Capture("Fork");yield return Reload("final fork");
            if(optional)yield return Chest();
            yield return Move(54,48);yield return Move(44,48);yield return Move(44,60);yield return Move(44,64);yield return Capture("NodeArrival");
            var before=Snapshot();var discovery=Action(ChapterOneVeinsContentBuilder.NodeDiscoveryId);
            Require(!Support(FinalVeinsLayoutSaveMigration.EntrySupportId).CanInteract(Player.gameObject),"Support available before discovery.");
            yield return Move(46,64.5f);yield return FailedWrite(discovery,()=>!Action(ChapterOneVeinsContentBuilder.NodeDiscoveryId).IsCompleted,false,"discovery");
            yield return VeinsDungeonPlayModeChecks.Activate(discovery);yield return Finish();Require(discovery.IsCompleted&&discovery.IsPerceptionPreviewVisible,"Node discovery/preview missing.");
            yield return Capture("NodePerception");yield return Input.Delay(4.3f);Require(!discovery.IsPerceptionPreviewVisible,"Node outline stayed on.");yield return Reload("discovery only");
            Require(!Support(FinalVeinsLayoutSaveMigration.EntrySupportId).IsCompleted&&!Support(FinalVeinsLayoutSaveMigration.ExitSupportId).IsCompleted,"Discovery opened a slab.");
            yield return Move(47,64.5f);yield return FailedWrite(Support(FinalVeinsLayoutSaveMigration.EntrySupportId),()=>Support(FinalVeinsLayoutSaveMigration.EntrySupportId).IsCompleted,true,"entry slab");
            yield return VeinsDungeonPlayModeChecks.Activate(Support(FinalVeinsLayoutSaveMigration.EntrySupportId));yield return Finish();yield return Reload("first slab");
            yield return Move(50.6f,64.5f);yield return Capture("ServiceEntry");yield return Move(50.6f,70);yield return Capture("ServiceCorridor");yield return Reload("inside service");
            yield return Move(50.6f,77.2f);yield return VeinsDungeonPlayModeChecks.Activate(Support(FinalVeinsLayoutSaveMigration.ExitSupportId));yield return Input.Wait(()=>!Support(FinalVeinsLayoutSaveMigration.ExitSupportId).IsBusy,"Second slab did not finish.",15);yield return Finish();
            yield return Move(46,77.5f);yield return Move(36,78.6f);yield return Reload("both slabs");
            Require(Resources(before)==Resources(Snapshot()),"Perception or support granted resources.");
            var command=Action(ChapterOneVeinsContentBuilder.NodeId);yield return FailedWrite(command,()=>!Action(ChapterOneVeinsContentBuilder.NodeId).IsCompleted,false,"node rearm");
            yield return VeinsDungeonPlayModeChecks.Activate(command);yield return Finish();Require(command.IsCompleted,"Node did not rearm.");yield return Capture("NodeRestored");yield return Reload("Node restored");
            yield return Move(44,77.5f);yield return Push(new Vector3(44,-3,70));Require(Player.transform.position.z>72.8f,"Broken bridge became passable.");
            }
            yield return Move(36,78);yield return Move(14,78);yield return Capture("PresidioApproach");yield return Reload("safe before final guard");
            Require(!CombatController.IsCombatActive&&!World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.OutletGuardId),"Safe approach triggered the battle.");
            yield return Move(0,78);yield return Finish();Require(World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.OutletGuardId),"Final guard not defeated with real commands.");yield return Capture("PresidioCleared");
            yield return Move(-4,78);yield return Move(-16,78);yield return Move(-19.5f,78);yield return Finish();yield return Capture("DamArrival");
            yield return Move(-19.5f,82.5f);yield return Move(-24,84.6f);yield return Reload("before dam");var preDam=Snapshot();
            var dam=Action(ChapterOneVeinsContentBuilder.DamId);yield return FailedWrite(dam,()=>Action(ChapterOneVeinsContentBuilder.DamId).IsCompleted,true,"dam opening");yield return Finish();
            Require(!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared),"Dam opening committed departure.");
            yield return VeinsDungeonPlayModeChecks.Activate(dam);yield return Finish();yield return Reload("dam opened");Require(Resources(preDam)==Resources(Snapshot()),"Dam changed resources or HP.");yield return Capture("DamOpen");
            // Native return through both slabs and the original gallery, without using a teleport.
            yield return Move(-19.5f,82.5f);yield return Move(-19.5f,78);yield return Move(14,78);yield return Move(46,77.5f);yield return Move(50.6f,77.5f);yield return Move(50.6f,64.5f);yield return Move(44,64.5f);yield return Move(44,48);yield return Move(54,48);
            Require(!CombatController.IsCombatActive,"Return regenerated guards.");yield return Reload("return after dam");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(19,8));yield return Capture("ReturnToCollector");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(54,48));yield return Move(44,48);yield return Move(44,64.5f);yield return Move(50.6f,64.5f);yield return Move(50.6f,77.5f);yield return Move(36,78);yield return Move(14,78);yield return Move(-19.5f,78);yield return Move(-19.5f,82.5f);yield return Move(-30,82.5f);
            yield return Move(-30,92);yield return Move(-38,92);yield return Move(-38,100);yield return Capture("DawnVestibule");yield return Move(-38,103.5f);yield return Reload("before definitive threshold");yield return Capture("DawnThreshold");
            yield return Threshold();
        }
        public static IEnumerator VerifyOptionalStore()=>Chest();
        private static IEnumerator Chest()
        {
            yield return Move(66,48);yield return Move(73.5f,48);yield return Capture("InfestedStore");var actor=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a=>a.WorldEncounterId==VeinsBestiaryContentBuilder.LegacySlotId);
            var before=Snapshot();yield return VeinsDungeonPlayModeChecks.Activate(actor);yield return Choice(1);yield return Finish();Require(!CombatController.IsCombatActive&&!actor.IsDefeated&&Resources(before)==Resources(Snapshot()),"Refusing B4 started battle or changed resources.");
            yield return VeinsDungeonPlayModeChecks.Activate(actor);yield return Choice(0);yield return Flee();yield return Finish();Require(!actor.IsDefeated&&Vector3.Distance(Player.transform.position,new Vector3(66,.025f,48))<.5f,"B4 escape did not use the safe corridor.");
            yield return Reload("B4 escaped");yield return Move(73.5f,48);actor=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a=>a.WorldEncounterId==VeinsBestiaryContentBuilder.LegacySlotId);
            yield return VeinsDungeonPlayModeChecks.Activate(actor);yield return Finish();Require(actor.IsDefeated,"B4 native victory not recorded.");yield return Reload("B4 won once");Require(World.IsEncounterDefeated(VeinsBestiaryContentBuilder.LegacySlotId),"B4 victory did not survive load.");
        }
        private static IEnumerator Choice(int index)
        {
            double end=EditorApplication.timeSinceStartup+15;while(!DialogueController.Instance.IsWaitingForChoice){Require(EditorApplication.timeSinceStartup<end,"B4 confirmation choice missing.");DialogueController.Instance.AdvanceDialogue();yield return Input.Delay(.08f);}DialogueController.Instance.SelectChoice(index);yield return Input.Delay(.2f);
        }
        private static IEnumerator Flee()
        {
            yield return Input.Wait(()=>CombatController.IsCombatActive,"B4 battle did not start.",10);var combat=Object.FindFirstObjectByType<CombatController>();double end=EditorApplication.timeSinceStartup+120;
            while(CombatController.IsCombatActive){Require(EditorApplication.timeSinceStartup<end,"Flee timed out.");if(combat.View.presentationPlayer.IsPresenting||combat.View.presentationPlayer.IsOpening||combat.View.presentationPlayer.IsClosing||combat.View.panels.IsTransitioning){yield return null;continue;}
                if(combat.CurrentSelectionMode=="Commands"){var options=combat.View.root.GetComponentsInChildren<CombatOptionButtonView>().Where(o=>o.isActiveAndEnabled&&o.Button.interactable).ToArray();var option=options.FirstOrDefault(o=>o.Title=="Fuga"||o.Title=="Flee")??options.FirstOrDefault(o=>o.Title==(combat.IsActionMenuOpen?"Difendi":"Azione"));Require(option!=null,"Flee/defend option missing: "+string.Join(",",options.Select(o=>o.Title)));Input.Submit(option.Button);}
                else if(combat.CurrentSelectionMode=="Result"){Require(combat.Session.Outcome==CombatOutcome.Escaped&&combat.LastOutcomeResult.CommitSucceeded,"Flee did not commit.");Input.Submit(combat.View.resultContinueButton);}yield return null;}
        }
        private static IEnumerator Threshold()
        {
            Require(Save.SaveNow(),"Cannot save before threshold.");var before=Snapshot();string path=GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex),tmp=path+".tmp",disk=File.ReadAllText(path);Directory.CreateDirectory(tmp);
            try{yield return Move(-38,106.4f);yield return Input.Delay(.4f);Require(!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared)&&File.ReadAllText(path)==disk&&Resources(before)==Resources(Snapshot()),"Failed threshold write leaked progress/reward.");}finally{Directory.Delete(tmp);}
            yield return Move(-38,104);Require(!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared)&&File.ReadAllText(path)==disk,"Retreat retried the failed threshold before deliberate re-entry.");
            var previous=Save;double end=EditorApplication.timeSinceStartup+8;
            while(!LoadingScreen.IsLoading&&Save==previous){Require(EditorApplication.timeSinceStartup<end,"Threshold retry did not begin.");Input.MoveTowards(Player,new Vector3(-38,0,107),true);yield return null;}Input.StopMovement();
            yield return Input.Wait(()=>Save!=previous&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Exterior arrival failed.",35);yield return Finish();yield return Input.Delay(.2f);
            var after=Snapshot();var balance=AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            long Experience(PartyMemberSaveData m){long total=m.experience;for(int l=1;l<m.level;l++)total+=balance.ExperienceToNextLevel(l);return total;}
            foreach(string id in new[]{"kaelo","jonah"}){var a=before.party.members.Single(m=>m.characterId==id);var b=after.party.members.Single(m=>m.characterId==id);Require(Experience(b)-Experience(a)==122&&b.currentHealth==a.currentHealth,"Exit grant or health incorrect for "+id);}
            Require(after.bronze==before.bronze&&after.inventory.Select(i=>JsonUtility.ToJson(i)).SequenceEqual(before.inventory.Select(i=>JsonUtility.ToJson(i))),"Exit changed items or bronze.");
            Require(Save.HasCommittedEffect("story.complete.gf01_veins_exit"),"Exit receipt missing.");yield return Capture("ExteriorDawn",false);yield return Finish();yield return Reload("exterior and logo");
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown),"Exterior logo flow lost.");
        }
        private static IEnumerator FailedWrite(IInteractable action,Func<bool> expected,bool retained,string label)
        {
            Require(Save.SaveNow(),"Save before "+label+" failed.");string path=GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex),tmp=path+".tmp",disk=File.ReadAllText(path);string resources=Resources(Snapshot());Directory.CreateDirectory(tmp);
            try{yield return VeinsDungeonPlayModeChecks.Activate(action);if(action is CompanionSupportInteractable s)yield return Input.Wait(()=>!s.IsBusy,"Support storage test timed out.",15);yield return Finish();Require(expected()&&File.ReadAllText(path)==disk&&Resources(Snapshot())==resources,"Storage failure leaked or lost "+label);if(action is CompanionSupportInteractable support)Require(support.LastSaveError!=null,"Support lost retry feedback.");if(retained&&action is ContextualWorldInteractable context)Require(context.LastCommitError!=null,"Retained action lost retry feedback.");}finally{Directory.Delete(tmp);}
        }
        private static IEnumerator Move(float x,float z)
        {
            double end=EditorApplication.timeSinceStartup+40;try{while(Vector2.Distance(new Vector2(Player.transform.position.x,Player.transform.position.z),new Vector2(x,z))>.2f){Require(EditorApplication.timeSinceStartup<end,"Blocked "+Player.transform.position+" toward "+x+","+z);if(DialogueController.IsDialogueActive||CombatController.IsCombatActive){Input.StopMovement();yield return Finish();end=EditorApplication.timeSinceStartup+40;}else{VeinsCameraMotionProbe.SampleFrame(Player);Input.MoveTowards(Player,new Vector3(x,0,z),true);yield return null;}Require(Player.transform.position.y>-4.1f,"Fell below final dry floor.");}}finally{Input.StopMovement();}yield return Input.Delay(.25f);
            var follower=Object.FindFirstObjectByType<CompanionFollower>();if(follower.IsAvailable)Require(Vector3.Distance(Player.transform.position,follower.transform.position)<5,"Jonah stranded at "+follower.transform.position);
        }
        private static IEnumerator Push(Vector3 p){double end=EditorApplication.timeSinceStartup+.7f;try{while(EditorApplication.timeSinceStartup<end){Input.MoveTowards(Player,p,true);yield return null;}}finally{Input.StopMovement();}}
        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(),"Save failed "+label);var prior=Snapshot();string resources=Resources(prior);var old=Save;LoadingScreen.LoadScene(prior.sceneName);yield return Input.Wait(()=>Save!=old&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Reload failed "+label,30);yield return Finish();
            Require(Resources(Snapshot())==resources&&Vector3.Distance(Player.transform.position,prior.player.position.ToVector3())<.45f,"Reload altered resources/position "+label);File.WriteAllText("Library/FinalSectorsChecks/LastVerified.save.json",JsonUtility.ToJson(Snapshot(),true));Debug.Log("FINAL VEINS SAVE/LOAD: "+label);
        }
        private static IEnumerator Capture(string n,bool frameFeet=true)
        {
            yield return Input.Delay(.7f);foreach(var s in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/FinalSectorsChecks/"+n+s.x+".png",s.x,s.y,beforeRead:()=>{if(!frameFeet)return;var p=Camera.main.WorldToViewportPoint(Player.transform.position);Require(p.z>0&&p.x>.02f&&p.x<.98f&&p.y>.02f&&p.y<.96f,"Feet clipped "+n+" "+s+" "+p);});
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>1.2f,"Camera squeezed "+n);
        }
        private static GameSaveData Snapshot()=>Save.CaptureCurrentStateSnapshot()??throw new InvalidOperationException("No stable final snapshot.");
        private static string Resources(GameSaveData d)=>d.bronze+"|"+JsonUtility.ToJson(d.party)+"|"+string.Join("|",d.inventory.Select(i=>JsonUtility.ToJson(i)));
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    }
}
