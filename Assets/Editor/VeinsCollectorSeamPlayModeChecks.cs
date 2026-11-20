using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsCollectorSeamPlayModeChecks
    {
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static IEnumerator Move(float x,float z)=>VeinsDungeonPlayModeChecks.Walk(new Vector2(x,z));
        public static IEnumerator Verify()
        {
            Directory.CreateDirectory("Library/CollectorSeams/Gameplay");
            var world=Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            Require(world.IsEncounterDefeated("gf01_veins_patrol")&&Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted("gf01_veins_collector_view"),"Use the earned post-patrol/D06 snapshot.");
            var initial=Save.CaptureCurrentStateSnapshot();string resources=Resources(initial);
            yield return Move(-3,-6);yield return Capture("Collector");
            yield return Move(-8,-5.25f);yield return Capture("Patrol");yield return Move(-3,-5.25f);
            yield return Move(-3,4);yield return Move(-8,4);yield return Capture("ColonyRamp");yield return Move(-3,4);
            yield return Move(-3,11);yield return Move(0,11);yield return Move(0,16);yield return Capture("NorthReturn");yield return Move(0,11);
            yield return Move(16,11);yield return Move(16,16);yield return Move(11.5f,16);yield return Capture("Observation");yield return Move(16,16);yield return Move(16,11);
            yield return Move(19,8);yield return Move(24,8);yield return Capture("Gallery");yield return Move(19,8);
            yield return Move(19,13);yield return Capture("SealedShortcut");
            try
            {
                float until=Time.unscaledTime+1;
                while(Time.unscaledTime<until){Input.MoveTowards(Player,new Vector3(24,0,13),true);yield return null;}
            }
            finally{Input.StopMovement();}
            Require(Player.transform.position.x<22,"The retired east doorway still leads outside the Collector.");
            yield return Move(19,13);yield return Move(19,-6);yield return Move(24,-6);yield return Capture("Store");yield return Move(19,-6);
            yield return Move(8,-8);yield return Move(8,-13);yield return Capture("Reserve");yield return Move(8,-8);yield return Move(1,-8);yield return Move(-3,-6);
            Require(Resources(Save.CaptureCurrentStateSnapshot())==resources,"Inspecting the seams changed Party/resources.");
            Require(Save.SaveNow(),"Collector seam save failed.");var data=GameSaveManager.Load(Save.ActiveSlotIndex);var previous=Save;
            LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(()=>Save!=previous&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Collector seam reload failed.",30);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Resources(Save.CaptureCurrentStateSnapshot())==resources&&Vector3.Distance(Player.transform.position,data.player.position.ToVector3())<.4f,"Reload changed resources or the valid Collector position.");
        }
        private static IEnumerator Capture(string name)
        {
            yield return Input.Delay(1);
            Require(!DialogueController.IsDialogueActive&&!CombatController.IsCombatActive,"A repaired passage unexpectedly triggered an encounter/dialogue.");
            Require(Player.transform.position.y> -3.3f,"A repaired passage lost its floor.");
            Require(Vector3.Distance(Player.transform.position,Object.FindFirstObjectByType<CompanionFollower>().transform.position)<5,"Jonah was stranded at "+name);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/CollectorSeams/Gameplay/"+name+size.x+".png",size.x,size.y,beforeRead:()=>
                {
                    var foot=Camera.main.WorldToViewportPoint(Player.transform.position);
                    Require(foot.z>0&&foot.x>0&&foot.x<1&&foot.y>0&&foot.y<1,"Framing lost Kaelo at "+name+" "+size);
                });
        }
        private static string Resources(GameSaveData d)=>d.bronze+"|"+JsonUtility.ToJson(d.party)+"|"+string.Join("|",d.inventory.Select(i=>JsonUtility.ToJson(i)));
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
