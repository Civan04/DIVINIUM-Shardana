using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsClosurePlayModeChecks
    {
        private static SceneMusicController Music=>Object.FindObjectsByType<SceneMusicController>(FindObjectsSortMode.None).SingleOrDefault(m=>m.name==VeinsClosureBuilder.MusicRoot);
        public static IEnumerator AssertExplorationMusic()
        {
            var music=Music;if(music==null)yield break;
            bool cleared=Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared);
            yield return Input.Wait(()=>cleared?music.Player.LoopSource.clip==null:music.Player.LoopSource.clip==music.Loop,"Veins music did not resume/stop at the correct world state.",4);
            Require(Object.FindObjectsByType<SceneMusicController>(FindObjectsSortMode.None).Count(m=>m.name==VeinsClosureBuilder.MusicRoot)==1,"Duplicate exploration music after reload.");
        }
        public static IEnumerator AssertCombatMusic()
        {
            var music=Music;if(music==null)yield break;
            yield return Input.Wait(()=>music.Player.LoopSource.clip==null,"Exploration loop overlaps combat music.",4);
            Require(Object.FindFirstObjectByType<CombatController>().View.GetComponent<CombatMusicPlayer>().IsPlaying,"Generic battle music did not take ownership.");
        }
        public static IEnumerator VerifyMatrix()
        {
            Directory.CreateDirectory("Library/VeinsClosureChecks");yield return AssertExplorationMusic();
            var stage=Object.FindFirstObjectByType<CombatWorldStage>();var view=Object.FindFirstObjectByType<CombatController>().View;
            var owner=view;GameplayTimeCoordinator.Pause(owner);
            var canvases=Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None).ToDictionary(c=>c,c=>c.enabled);
            bool viewActive=view.gameObject.activeSelf;
            try{
                yield return Input.Delay(.6f);Require(Music.Player.LoopSource.clip==Music.Loop,"Pause stopped exploration music.");
                view.gameObject.SetActive(true);view.SetVisibleImmediate(true);Canvas.ForceUpdateCanvases();foreach(var c in canvases.Keys)c.enabled=false;
                using(var fixture=new VeinsBestiaryValidation.Fixture()){
                    for(int allies=1;allies<=4;allies++)for(int enemies=1;enemies<=4;enemies++){
                        fixture.Start("gf01_veins_patrol");var party=Enumerable.Range(0,allies).Select(i=>{var a=fixture.Allies[i%fixture.Allies.Length];return CombatantState.CreatePartyMember("visual.party."+i,i,a.CharacterDefinition,a.Level,a.BaseStats,a.MaximumHealth,30,100,"");}).ToArray();
                        var opponents=Enumerable.Range(0,enemies).Select(i=>CombatantState.CreateEnemy("visual.enemy."+i,"Guardia",i,fixture.Enemies[i%fixture.Enemies.Length].EnemyDefinition,30,100)).ToArray();fixture.Session.Start(fixture.Session.Encounter,party,opponents);
                        var beforeCamera=stage.Camera.transform.position;Require(stage.Begin(fixture.Session,view),"Stage references are incomplete.");
                        try{
                            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)}){
                                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/VeinsClosureChecks/Battle"+allies+"v"+enemies+"_"+size.x+".png",size.x,size.y,
                                    beforeRead:()=>{foreach(var slot in stage.PartySlots.Concat(stage.EnemySlots).Where(s=>s.gameObject.activeSelf)){var feet=stage.Camera.WorldToViewportPoint(slot.transform.position);Require(feet.z>0&&feet.x>.02f&&feet.x<.98f&&feet.y>.02f&&feet.y<.98f,"Fighter clipped in "+allies+"v"+enemies+" "+size+": "+slot.name+" "+feet);}},
                                    afterRead:ValidatePixels);
                            }
                        }finally{stage.End();}
                        Require(Vector3.Distance(stage.Camera.transform.position,beforeCamera)<.01f,"Stage did not restore exploration camera.");
                    }
                }
            }finally{stage.End();foreach(var pair in canvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;view.gameObject.SetActive(viewActive);GameplayTimeCoordinator.Resume(owner);}
            yield return AssertExplorationMusic();Debug.Log("VEINS CLOSURE MATRIX PASSED: 16 formations x 3 viewports, founded native background, no blank/magenta frames, restored world camera and pause music.");
        }
        public static IEnumerator VerifyOptionalBattleAudio()
        {
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Object.FindObjectsByType<WorldMechanismContactAudio>(FindObjectsSortMode.None).All(c=>c.ContactsPlayed==0),"Loading the earned fixture replayed mechanism contacts.");
            Require(Object.FindObjectsByType<WorldFootstepAudio>(FindObjectsSortMode.None).All(s=>s.StepsPlayed==0),"Restoring stationary characters generated footsteps.");
            yield return VeinsFinalSectorPlayModeChecks.VerifyOptionalStore();
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(66,48));
            yield return Input.Delay(.7f);
            var steps=Object.FindObjectsByType<WorldFootstepAudio>(FindObjectsSortMode.None);
            Require(steps.Length==2&&steps.All(s=>s.StepsPlayed>0),"Native traversal did not produce both actors' footsteps.");
            var counts=steps.Select(s=>s.StepsPlayed).ToArray();
            yield return Input.Delay(.8f);
            Require(steps.Select(s=>s.StepsPlayed).SequenceEqual(counts),"Stationary actors continued to generate footsteps.");
            yield return AssertExplorationMusic();
            Debug.Log("VEINS WORLD AUDIO PASSED: silent restored mechanisms, native movement for both walkers, stationary silence, B4 refusal/escape/victory/reloads and ambient/combat handoff.");
        }
        private static void ValidatePixels(Texture2D image)
        {
            var pixels=image.GetPixels32();int magenta=pixels.Count(c=>c.r>210&&c.b>210&&c.g<60);Require(magenta<pixels.Length/1000,"Missing shader/material in the battle backdrop.");
            int foreground=0;for(int y=image.height/10;y<image.height/3;y+=8)for(int x=image.width/6;x<image.width*5/6;x+=8){var c=image.GetPixel(x,y);if(c.maxColorComponent>.06f)foreground++;}Require(foreground>20,"Unsealed or blank combat floor.");
        }
        private static void Require(bool valid,string error){if(!valid)throw new InvalidOperationException(error);}
    }
}
