using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutChecks
    {
        private static IEnumerator ReviewFinalPolish()
        {
            if(DiviniumShardana.Dialogue.DialogueController.IsDialogueActive)yield return FinishDialogue();
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
            var initial=Save.CaptureCurrentStateSnapshot();
            var fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            Require(!fall.IsFlowVisible,"Full G must not show a waterfall.");
            foreach(var pose in new[]{("Polish_PortaAlta",11.5f,104f),("Polish_C",55f,141f),("Polish_ScaleBC",36f,135.5f),
                ("Polish_RamoEF",78f,111.5f),("Polish_F",98f,110.5f),("Polish_PortaSud",78f,164.5f),("Polish_G_Piena",92.5f,157f)})
            {yield return Frame(pose.Item2,pose.Item3);yield return Settle();yield return PolishShot(pose.Item1);}
            yield return InspectClosedDoor(11.4f,104,7.5f,104,"Polish_PortaAlta_Dettaglio");
            yield return InspectClosedDoor(78,164.6f,78,167,"Polish_PortaSud_Dettaglio");
            yield return Frame(92.5f,157);yield return Ability(0);yield return Action(ChapterOneVeinsContentBuilder.DrainId);yield return Input.Delay(4);
            Require(fall.IsFlowVisible,"Local G drain must expose the approved short waterfall.");
            Require(Mathf.Abs(fall.UpstreamSurfaceHeight+2.15f)<.001f&&Mathf.Abs(fall.DownstreamSurfaceHeight+2.92f)<.001f,"G fall does not meet the actual water levels.");
            yield return Frame(92.5f,162);yield return PolishShot("Polish_G_Cascata");
            var rig=Camera.main.GetComponent<ZoneCameraController>();rig.enabled=false;
            try
            {
                Camera.main.transform.position=VeinsApprovedLayoutBuilder.At(98,156.8f)+Vector3.up*1.8f;
                Camera.main.transform.LookAt(VeinsApprovedLayoutBuilder.At(94,162,-2.5f));
                yield return Input.Delay(.3f);yield return PolishShot("Polish_G_Cascata_Dettaglio",image=>{
                    int white=0,magenta=0;foreach(var pixel in image.GetPixels32())
                    {if(pixel.r>245&&pixel.g>245&&pixel.b>245)white++;if(pixel.r>220&&pixel.b>220&&pixel.g<60)magenta++;}
                    Require(white<image.width*image.height*.02f&&magenta<20,"The vertical current produced a bloom flare or shader error pixels.");
                });
            }
            finally{rig.enabled=true;rig.RefreshActiveZones(Player);rig.SnapToActiveProfile();}
            yield return Frame(92.5f,157);yield return Walk(95,156.5f);yield return Walk(95,162.5f);yield return Walk(98,163);
            yield return Pickup(ChapterOneVeinsContentBuilder.CorePickupId);yield return Walk(95,162.5f);yield return Walk(95,156.5f);
            Require(Save.SaveNow(),"Cannot persist local G drain.");var local=GameSaveManager.Load(Save.ActiveSlotIndex);
            yield return Input.Restore(local);yield return Input.Delay(.5f);yield return Settle();
            fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            Require(fall.IsFlowVisible,"G fall lost after restoring the local drain.");
            var ready=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json"));
            Require(ready.saveId==initial.saveId,"Water review requires an AfterDam fixture earned by this campaign.");
            // Rewind only the water command for this visual matrix; retain the earned campaign identity.
            ready.customData.RemoveAll(e=>e.key=="world.exploration.interaction."+ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant());
            yield return Input.Restore(ready);yield return Settle();fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            yield return Frame(114.5f,62);yield return Walk(114.5f,50);yield return Walk(114.5f,43);
            ready=Save.CaptureCurrentStateSnapshot();yield return Frame(112,41);yield return Settle();
            yield return Action(ChapterOneVeinsContentBuilder.DamId);yield return Input.Delay(.5f);
            Require(!fall.IsFlowVisible,"Global drain must equalize the feeder and G pool.");
            AssertResidualWater();yield return PolishShot("Polish_Q_AcquaBassa");
            var after=Save.CaptureCurrentStateSnapshot();yield return Input.Restore(after);yield return Input.Delay(.5f);AssertResidualWater();
            foreach(var pose in new[]{("Polish_D_AcquaBassa",89.5f,138f),("Polish_E_AcquaBassa",52.5f,114.5f),("Polish_G_AcquaBassa",92.5f,162f),("Polish_I_AcquaBassa",112f,133.5f)})
            {yield return Frame(pose.Item2,pose.Item3);yield return PolishShot(pose.Item1);}
            yield return Input.Restore(initial);yield return Input.Delay(.5f);
            fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            Require(!fall.IsFlowVisible&&Mathf.Abs(fall.DownstreamSurfaceHeight+1.55f)<.001f,"Restoring the initial full network retained stale drain visuals.");
            ready.customData.RemoveAll(e=>e.key=="world.exploration.interaction."+ChapterOneVeinsContentBuilder.DrainId.ToLowerInvariant());
            yield return Input.Restore(ready);yield return Settle();
            fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            Require(!World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId)&&Mathf.Abs(fall.DownstreamSurfaceHeight+1.55f)<.001f,"Dam-first fixture retained the local drain.");
            yield return Frame(112,41);yield return Settle();yield return Action(ChapterOneVeinsContentBuilder.DamId);yield return Input.Delay(.5f);AssertResidualWater();
            Require(!World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId)&&!fall.IsFlowVisible,"Dam-first path must not invent a local interaction or retain its fall.");
            Debug.Log("VEINS FINAL POLISH PLAY PASS: normal G radar/drain interaction, short waterfall, actual Q console, residual water in all eight zones, local/global/full save restore and diagnostic room captures; not a fresh C1 route.");
        }
        private static IEnumerator PolishShot(string name,System.Action<Texture2D> inspect=null)
        {
            if(Application.isBatchMode)yield return Shot(name);
            else yield return CaptureAbility(name+"Real1920.png",inspect);
        }
        private static IEnumerator InspectClosedDoor(float x,float y,float doorX,float doorY,string name)
        {
            yield return Frame(x,y);
            var rig=Camera.main.GetComponent<ZoneCameraController>();rig.enabled=false;
            try
            {
                Camera.main.transform.position=VeinsApprovedLayoutBuilder.At(x,y)+Vector3.up*1.8f;
                Camera.main.transform.LookAt(VeinsApprovedLayoutBuilder.At(doorX,doorY)+Vector3.up*1.3f);
                yield return Input.Delay(.3f);yield return PolishShot(name);
            }
            finally{rig.enabled=true;rig.RefreshActiveZones(Player);rig.SnapToActiveProfile();}
        }
        private static void AssertResidualWater()
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();
            var art=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.LayoutName);
            foreach(var zone in layout.water)
            {
                var surface=art.Find("Acqua - "+zone.id);
                foreach(var tile in zone.tiles)Require(Mathf.Abs(tile.yLevel+surface.localPosition.y-tile.bed-.08f)<.002f,"Incorrect residual depth in "+zone.id);
            }
            foreach(var sound in Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None))
                Require(sound.TargetVolume>=0&&sound.TargetVolume<.011f,"Drainage ambience did not become quiet.");
        }
    }
}
