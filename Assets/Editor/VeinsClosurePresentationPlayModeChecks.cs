using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutChecks
    {
        private static IEnumerator ReviewClosurePresentation()
        {
            if(DialogueController.IsDialogueActive)yield return FinishDialogue();
            var initial=Save.CaptureCurrentStateSnapshot();
            var settings=GameSettingsStore.Load();settings.reduceMotion=settings.reduceFlashes=false;GameSettingsStore.Save(settings);
            yield return Frame(3.5f,178);yield return Settle();yield return PolishShot("Closure_A");
            var shelf=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="a_shelf");
            Require(shelf.lossyScale==Vector3.one*VeinsApprovedLayoutBuilder.ShelfWorldScale,"A shelf has a different scale from the kit.");
            foreach(var item in new[]{("gf01_veins_checkpoint",112f,103f),("gf01_veins_colony",58f,119.7f),("gf01_veins_blob",98f,119f),("gf01_veins_maintenance_elite",112f,115.6f)})
            {
                yield return Input.Restore(initial);yield return Settle();DisableEntranceReviewTriggers();
                yield return Frame(item.Item2,item.Item3);yield return Input.Delay(.25f);
                var actor=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(a=>a.WorldEncounterId==item.Item1);
                var entrance=actor.GetComponent<CombatEncounterEntrance>();var combat=Object.FindFirstObjectByType<CombatController>();
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();var view=combat.View;var presentation=view.presentationPlayer;
                var data=new SerializedObject(entrance).FindProperty("bodies");
                var bodies=Enumerable.Range(0,data.arraySize).Select(i=>(Transform)data.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                var poses=bodies.Select(b=>(b.localPosition,b.localRotation,b.localScale)).ToArray();
                bool covered=false,preludeShot=false,maskShot=false;
                void Covered()
                {
                    Require(presentation.OpeningCurtainAlpha==1&&presentation.OpeningMask.Coverage==1,"Encounter switched before full black: "+entrance.Style);
                    Require(!stage.IsActive,"World stage began before the covered callback.");covered=true;
                }
                combat.EncounterCovered+=Covered;
                try
                {
                    Require(combat.StartEncounter(actor.Encounter,actor.gameObject),"Cannot start native "+entrance.Style+" entrance.");
                    double end=EditorApplication.timeSinceStartup+15;
                    while(presentation.IsOpening)
                    {
                        Require(EditorApplication.timeSinceStartup<end,"Entrance timed out: "+entrance.Style);
                        Require(!PlayerInputReader.CanReadGameplayInput&&!presentation.CombatCanvasGroup.interactable,"Input leaked during entrance.");
                        if(!covered)Require(!stage.IsActive&&presentation.CombatCanvasAlpha==0,"Battle appeared before black.");
                        if(!preludeShot&&entrance.IsPlaying&&entrance.Progress>.4f)
                        {preludeShot=true;yield return EntranceShot("Closure_"+entrance.Style+"_Prelude");}
                        if(!maskShot&&presentation.OpeningMask.Coverage>.25f&&presentation.OpeningMask.Coverage<.85f)
                        {maskShot=true;yield return EntranceShot("Closure_"+entrance.Style+"_Transition");}
                        yield return null;
                    }
                    Require(covered&&stage.IsActive&&preludeShot&&maskShot,"Missing prelude, distinctive mask or covered handoff.");
                    Require(!entrance.IsPlaying&&!presentation.OpeningMask.gameObject.activeSelf,"Entrance retained a pose/curtain.");
                    foreach(var slot in stage.PartySlots.Concat(stage.EnemySlots).Where(s=>s.gameObject.activeSelf))
                        Require(slot.worldPresenter.Renderer.enabled&&!slot.worldPresenter.Renderer.forceRenderingOff&&
                            slot.worldPresenter.Renderer.gameObject.activeInHierarchy,"Battle fighter was hidden with exploration art: "+slot.name);
                    for(int i=0;i<bodies.Length;i++)Require(Vector3.Distance(bodies[i].localPosition,poses[i].Item1)<.001f&&Quaternion.Angle(bodies[i].localRotation,poses[i].Item2)<.001f&&Vector3.Distance(bodies[i].localScale,poses[i].Item3)<.001f,"Entrance changed the exploration actor permanently.");
                    yield return EntranceShot("Closure_"+entrance.Style+"_Battle");
                    Debug.Log("VEINS ENTRANCE PLAY MODE PASS: "+entrance.Style+"; source="+item.Item1+"; full-black handoff, blocked input, restored visuals, native backdrop.");
                }
                finally{combat.EncounterCovered-=Covered;}
            }
            yield return Input.Restore(initial);yield return Settle();DisableEntranceReviewTriggers();
            foreach(int mode in new[]{0,1,2})
            {
                settings.reduceMotion=mode==1;settings.reduceFlashes=mode==2;GameSettingsStore.Save(settings);
                var actor=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(a=>a.WorldEncounterId=="gf01_veins_blob");
                var entrance=actor.GetComponent<CombatEncounterEntrance>();var combat=Object.FindFirstObjectByType<CombatController>();var presentation=combat.View.presentationPlayer;
                Require(combat.StartEncounter(actor.Encounter,actor.gameObject),"Cannot start cancellation/accessibility fixture.");
                yield return Input.Delay(.2f);
                Require(entrance.IsPlaying==(mode==0),"Accessibility failed to suppress world animation.");
                if(mode==0)
                {
                    presentation.ResetImmediate(Array.Empty<CombatantCardView>());
                    Require(!entrance.IsPlaying&&!presentation.IsOpening,"Cancelled prelude kept actor/camera ownership.");
                }
                else
                {
                    while(presentation.IsOpening){Require(!entrance.IsPlaying,"Accessible fade began an actor prelude.");yield return null;}
                    Require(!presentation.OpeningMask.gameObject.activeSelf,"Accessible fade did not release curtain.");
                }
                yield return Input.Restore(initial);yield return Settle();DisableEntranceReviewTriggers();
            }
            settings.reduceMotion=settings.reduceFlashes=false;GameSettingsStore.Save(settings);
            Require(PlayerInputReader.CanReadGameplayInput&&!CombatController.IsCombatActive,"Restored exploration retained the combat lock.");
            yield return ReviewFinalPolish();
            Debug.Log("VEINS CLOSURE PRESENTATION PASSED: A dressing, four real entrances, interruption/reload, both accessibility modes, G local/global/save-load matrix and residual network water.");
        }

        private static void DisableEntranceReviewTriggers()
        {
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
            foreach(var actor in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                foreach(var collider in actor.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        }

        private static IEnumerator EntranceShot(string name)
        {
            if(Application.isBatchMode){yield return PolishShot(name);yield break;}
            string path=Path.GetFullPath("Library/ApprovedVeinsChecks/"+name+"Real1920.png");if(File.Exists(path))File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);yield return Input.Wait(()=>File.Exists(path),"Cannot capture entrance frame.",10);
        }
    }
}
