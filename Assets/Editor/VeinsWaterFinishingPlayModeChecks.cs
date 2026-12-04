using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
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
        private static Renderer OutletFilm()=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Single(t=>t.name==VeinsApprovedLayoutBuilder.OutletWaterName).GetComponent<Renderer>();

        private static IEnumerator ReviewWaterFinishing()
        {
            if(DialogueController.IsDialogueActive)yield return FinishDialogue();
            QuietWaterReview();var initial=Save.CaptureCurrentStateSnapshot();
            var fall=Object.FindFirstObjectByType<WorldWaterfallLink>();
            Require(!fall.IsFlowVisible,"Full G must not show a fall.");
            yield return Frame(92.5f,162);yield return PolishShot("Water_G_Piena");
            yield return Frame(92.5f,157);yield return Ability(0);yield return Action(ChapterOneVeinsContentBuilder.DrainId);yield return Input.Delay(4);
            Require(fall.IsFlowVisible,"Local G drain did not reveal the recessed current.");
            var mesh=fall.GetComponent<MeshFilter>().sharedMesh;
            Require(mesh.bounds.min.x<-.5f&&mesh.bounds.max.x<=.021f,"G flow is not recessed below the original bank.");
            Require(fall.GetComponent<Renderer>().sharedMaterial.shader==OutletFilm().sharedMaterial.shader,"G and R must use the same existing water asset.");
            yield return Frame(92.5f,162);yield return PolishShot("Water_G_SottoBanchina");
            var rig=Camera.main.GetComponent<ZoneCameraController>();rig.enabled=false;
            try
            {
                Camera.main.transform.position=VeinsApprovedLayoutBuilder.At(98,156.8f)+Vector3.up*1.8f;
                Camera.main.transform.LookAt(VeinsApprovedLayoutBuilder.At(93.8f,162,-2.5f));
                yield return Input.Delay(.3f);yield return PolishShot("Water_G_Dettaglio",image=>
                {
                    int white=0,magenta=0;
                    foreach(var pixel in image.GetPixels32())
                    {if(pixel.r>245&&pixel.g>245&&pixel.b>245)white++;if(pixel.r>220&&pixel.b>220&&pixel.g<60)magenta++;}
                    Require(white<image.width*image.height*.02f&&magenta<20,"Existing water asset produced an excessive flare or shader error.");
                });
            }
            finally{rig.enabled=true;rig.RefreshActiveZones(Player);rig.SnapToActiveProfile();}
            yield return Frame(92.5f,157);yield return Walk(95,156.5f);yield return Walk(95,162.5f);yield return Walk(98,163);
            yield return Pickup(ChapterOneVeinsContentBuilder.CorePickupId);yield return Walk(95,162.5f);yield return Walk(95,156.5f);
            Require(Save.SaveNow(),"Cannot persist the local drain.");var local=GameSaveManager.Load(Save.ActiveSlotIndex);
            yield return Input.Restore(local);yield return Settle();QuietWaterReview();
            Require(Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible,"Recessed G flow was lost on reload.");
            var combat=Object.FindFirstObjectByType<CombatController>();combat.ActionPresentationDelay=.01f;
            var encounter=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).First();
            Require(combat.StartEncounter(encounter.Encounter),"Cannot verify the battle visibility of the water.");yield return Input.Delay(.3f);
            Require(OutletFilm().forceRenderingOff&&!Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible,"Water leaked into the combat backdrop.");
            yield return Input.Restore(local);yield return Settle();
            Require(!OutletFilm().forceRenderingOff&&Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible,"Water did not return after restoring exploration.");
            var after=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json"));
            foreach(float x in new[]{104f,112,120})
            {
                yield return Input.Restore(after);yield return Settle();QuietWaterReview();
                Require(!Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible,"Global drainage must equalize the G surfaces.");
                AssertResidualWater();yield return Frame(x,18.5f);yield return Input.Delay(.5f);
                var floor=Physics.RaycastAll(Player.transform.position+Vector3.up*.25f,Vector3.down,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Any(h=>h.collider is MeshCollider&&h.normal.y>.9f&&Mathf.Abs(h.point.y+9.3f)<.025f);
                Require(floor,"Water film has no real supported floor in outlet "+x);
                Require(Player.transform.position.y< -9.1f&&Player.transform.position.y> -9.35f,"Water changed the player's traversable height.");
                yield return PolishShot("Water_R"+x+"_Film");
                Require(Save.SaveNow(),"Cannot save the shallow outlet.");var atMouth=GameSaveManager.Load(Save.ActiveSlotIndex);
                yield return Input.Restore(atMouth);yield return Settle();
                Require(OutletFilm().enabled&&Mathf.Abs(OutletFilm().GetComponent<MeshFilter>().sharedMesh.bounds.min.y+9.265f)<.002f,"Water film changed on reload.");
                yield return Exit(x);yield return FinishExterior();
                Debug.Log("VEINS OUTLET WATER PLAY PASS: R at "+x+"; thin water, supported walking, save/load and native shore handoff.");
            }
            after.customData.RemoveAll(v=>v.key=="world.exploration.interaction."+ChapterOneVeinsContentBuilder.DrainId.ToLowerInvariant());
            yield return Input.Restore(after);yield return Settle();
            Require(!Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible&&OutletFilm().enabled,"Dam-first state retained a fall or removed the outlet film.");
            yield return Input.Restore(initial);yield return Settle();
            Require(!Object.FindFirstObjectByType<WorldWaterfallLink>().IsFlowVisible,"Full-state restore retained the local fall.");
            Debug.Log("VEINS WATER FINISHING PASSED: original water shader, recessed G, local/global/full restores, chest access, battle visibility, three walkable wet outlets and native exits. Not a new full chapter route.");
        }

        private static void QuietWaterReview()
        {
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
        }
    }
}
