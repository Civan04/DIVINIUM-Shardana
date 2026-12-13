using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;
using MusicPhase=DiviniumShardana.Audio.ChapterOneFinalMusic.MusicPhase;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneAlphaClosurePlayModeChecks
    {
        private const string Key="divinium.alpha.closure.";
        private static readonly FieldInfo Storage=typeof(GameSaveManager).GetField("storageOverride",BindingFlags.Static|BindingFlags.NonPublic);
        private static readonly Stack<IEnumerator> work=new Stack<IEnumerator>();
        private static double deadline;private static int frame;
        private static string Evidence=>ChapterOneAlphaClosureBuilder.Evidence;
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ChapterOneEndingDirector Ending=>Object.FindFirstObjectByType<ChapterOneEndingDirector>();
        private static void Require(bool ok,string error){if(!ok)throw new InvalidOperationException(error);}
        static ChapterOneAlphaClosurePlayModeChecks()
        {
            EditorApplication.quitting+=()=>{if(SessionState.GetBool(Key+"running",false))File.WriteAllText(Evidence+"/UnexpectedQuit.txt","Unity quit before diagnostic completion; frame="+Time.frameCount+" scene="+SceneManager.GetActiveScene().name);};
            EditorApplication.playModeStateChanged+=Changed;
            Application.logMessageReceived+=(m,t,k)=>{if(SessionState.GetBool(Key+"running",false)&&k==LogType.Exception&&!t.Contains("UnityEditor.Search"))SessionState.SetString(Key+"error",m+"\n"+t);};
        }
        public static void Run()=>Run(false);
        internal static void RunWithNativeAudio()=>Run(true);
        private static void Run(bool nativeAudio)
        {
            try
            {
                if(nativeAudio)
                {
                    if(Application.isBatchMode||Application.companyName!="Divinium Save Verification"||Application.productName!="Isolated C1 Save Tests")
                        throw new InvalidOperationException("Native audio checks require the interactive isolated verification profile.");
                }
                else VeinsRefinementBuilder.Guard();
                Directory.CreateDirectory(Evidence+"/Saves");Directory.CreateDirectory(Evidence+"/Images");
                SessionState.SetString(Key+"settings",JsonUtility.ToJson(GameSettingsStore.Load()));SessionState.SetInt(Key+"slot",GameSaveManager.ActiveSlotIndex);
                var settings=GameSettingsStore.Load();settings.autoAdvanceDialogues=false;settings.autoAdvanceNarrativeSequences=false;settings.reduceMotion=false;settings.muteAudioWhenUnfocused=false;GameSettingsStore.Save(settings);
                if(nativeAudio){settings.masterVolume=1;settings.sfxVolume=1;settings.uiVolume=1;settings.musicVolume=1;GameSettingsStore.Save(settings);}
                Storage.SetValue(null,new GameSaveStorage(Evidence+"/Saves"));GameSaveManager.ActiveSlotIndex=0;
                var scene=EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
                var data=GameSaveManager.CreateNewGame(0,ChapterOneTerritoryBuilder.SceneName,"Fuori dalle Bocche",ChapterOneVeinsContentBuilder.ExteriorArrivalId);
                var party=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PartyRosterComponent>(true)).Single();
                party.Recruit("kaelo",4);party.Recruit("jonah",4);party.CaptureSave(data);
                foreach(var member in data.party.members)member.currentHealth=17;
                data.bronze=37;data.unlockedFlags.Add(GameProgressFlags.VeinsCleared.ToLowerInvariant());data.unlockedFlags.Add(GameProgressFlags.JonahJoined.ToLowerInvariant());
                data.customData.Add(new SaveKeyValue{key="world.environment.day_id",value="gf01_escape_day"});data.customData.Add(new SaveKeyValue{key="world.environment.phase",value="Dawn"});
                data.customData.Add(new SaveKeyValue{key="save.commit.story.complete.gf01_veins_exit",value="1"});
                Require(GameSaveManager.Save(data),"Cannot save isolated post-Veins fixture.");
                SessionState.SetBool(Key+"running",true);SessionState.EraseString(Key+"error");ShaderUtil.allowAsyncCompilation=false;EditorApplication.EnterPlaymode();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestoreStorage()
        {if(SessionState.GetBool(Key+"running",false)){Storage.SetValue(null,new GameSaveStorage(Evidence+"/Saves"));GameSaveManager.ActiveSlotIndex=0;}}
        private static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key+"running",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){deadline=EditorApplication.timeSinceStartup+1200;frame=-1;work.Clear();work.Push(Input.WithInput(ChapterOneAmbientPCMChecks.IsProbe?ChapterOneAmbientPCMChecks.Probe():VerifyTail(true)));EditorApplication.update+=Tick;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            SessionState.SetBool(Key+"running",false);Storage.SetValue(null,null);GameSaveManager.ActiveSlotIndex=SessionState.GetInt(Key+"slot",-1);
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key+"settings","")));
            bool probe=ChapterOneAmbientPCMChecks.IsProbe;
            string error=ChapterOneAmbientPCMChecks.Complete(SessionState.GetString(Key+"error",""));
            error=ChapterOneFinalMusicPCMChecks.Complete(error);File.WriteAllText(Evidence+"/PlayModeResult.txt",error.Length==0?(probe?"PASS: focused environmental audio probe.":"PASS: isolated post-Veins diagnostic, not fresh chapter run."):error);
            Debug.Log(error.Length==0?(probe?"C1 AMBIENT PROBE PASSED":"C1 ALPHA TAIL PLAY MODE PASSED"):"C1 ALPHA TAIL FAILED: "+error);EditorApplication.Exit(error.Length==0?0:1);
        }
        private static void Tick()
        {
            if(EditorApplication.isPlaying)EditorApplication.isPaused=false;
            if(!EditorApplication.isPlaying||frame==Time.frameCount)return;frame=Time.frameCount;
            try
            {
                ShaderUtil.allowAsyncCompilation=false;EditorApplication.isPaused=false;
                Require(EditorApplication.timeSinceStartup<deadline,"Alpha checks timed out.");Require(SessionState.GetString(Key+"error","").Length==0,SessionState.GetString(Key+"error",""));
                while(work.Count>0){var next=work.Peek();if(!next.MoveNext()){(work.Pop()as IDisposable)?.Dispose();continue;}if(next.Current is IEnumerator child){work.Push(child);continue;}return;}
            }
            catch(Exception e){SessionState.SetString(Key+"error",e.ToString());Debug.LogException(e);while(work.Count>0)(work.Pop()as IDisposable)?.Dispose();}
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Shot(string name,int width=1920,int height=1080)=>TerritoryScaleStudyChecks.CaptureCampaign(name,width,height);
        private static void CheckShelterCompanion(bool visible)
        {
            var presence=Object.FindFirstObjectByType<ShelterCompanionPresence>();
            Require(presence!=null&&presence.IsVisible==visible,"Wrong free-play Jonah visibility.");
            Require(Vector3.Distance(presence.transform.position,new Vector3(4.95f,.015f,1.25f))<.001f,"Stationary Jonah followed the player.");
            Require(Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length==0,"Shelter must not spawn a following companion.");
        }
        private static IEnumerator ShotNow(string name)
        {
            string path=Evidence+"/Images/"+name+".png";if(File.Exists(path))File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);yield return Input.Wait(()=>File.Exists(path),"Cinematic frame was not written.");
        }
        public static IEnumerator FinishDialogue(string expected=null)
        {
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"Missing dialogue "+expected,30);
            if(expected!=null)Require(DialogueController.Instance.ActiveDialogue.ConversationId==expected,"Wrong dialogue: "+DialogueController.Instance.ActiveDialogue.ConversationId);
            double until=EditorApplication.timeSinceStartup+90;
            while(DialogueController.IsDialogueActive){Require(EditorApplication.timeSinceStartup<until,"Dialogue stuck.");yield return Input.AdvanceDialogueInput();yield return Input.Delay(.12f);}
            yield return Input.Delay(.2f);
        }
        private static IEnumerator Slides(string id)
        {
            yield return Input.Wait(()=>NarrativeSlideshowController.IsPlaying,"Missing narrative cut "+id,30);
            while(NarrativeSlideshowController.IsPlaying)
            {
                var slides=Object.FindFirstObjectByType<NarrativeSlideshowController>();Require(slides.ActiveSlideshow.SlideshowId==id,"Wrong cut.");
                if(slides.View.continueButton.interactable&&!slides.IsTransitioning)Input.Submit(slides.View.continueButton);
                yield return Input.Delay(.15f);
            }
        }
        public static IEnumerator Walk(Vector3 at,bool dialogue=false)
        {
            var from=Player.transform.position;var direction=Vector3.ProjectOnPlane(at-from,Vector3.up).normalized;
            float length=Vector3.ProjectOnPlane(at-from,Vector3.up).magnitude;
            double until=EditorApplication.timeSinceStartup+Vector3.Distance(Player.transform.position,at)/2+30;
            while(Vector3.ProjectOnPlane(at-Player.transform.position,Vector3.up).magnitude>.3f)
            {
                Require(EditorApplication.timeSinceStartup<until,"Blocked at "+Player.transform.position+" to "+at);
                if(DialogueController.IsDialogueActive){Input.StopMovement();if(dialogue)yield break;yield return FinishDialogue();continue;}
                Require(Player.transform.position.y> -3,"Fell through the outdoor/house floor.");
                // Digital WASD needs short look-ahead points to follow a shallow diagonal road.
                float progress=Mathf.Clamp(Vector3.Dot(Player.transform.position-from,direction),0,length);
                Input.MoveTowards(Player,from+direction*Mathf.Min(length,progress+1.5f),true);yield return null;
            }
            Input.StopMovement();yield return Input.Delay(.15f);
        }
        public static IEnumerator VerifyTail(bool diagnostic)
        {
            Directory.CreateDirectory(Evidence+"/Images");
            yield return Input.Wait(()=>GameSaveSession.IsGameplayReady&&DialogueController.IsDialogueActive,"Shore did not start.",45);
            LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("it");
            var initial=GameSaveManager.Load(GameSaveManager.ActiveSlotIndex);int slot=initial.slotIndex;
            Require(Object.FindFirstObjectByType<ChapterOneTerritoryStage>().IsShore,"Wrong shore stage.");
            var shoreCamera=Camera.main;var shoreFriend=Object.FindFirstObjectByType<CompanionFollower>();
            Require(shoreCamera.WorldToViewportPoint(Player.GetComponentInChildren<PlayerSpritePresenter>().Renderer.bounds.center).y>.4f &&
                shoreCamera.WorldToViewportPoint(shoreFriend.Presenter.Renderer.bounds.center).y>.4f,"Shore actors are hidden behind the dialogue panel.");
            yield return Shot("Riva_Dialogo");
            yield return ChapterOneFinalMusicPCMChecks.Inspect("shore-dialogue",MusicPhase.ShoreDialogue,true);
            yield return FinishDialogue(ChapterOnePanoramaContentBuilder.DialogueId);
            yield return Input.Wait(()=>NarrativeSlideshowController.IsPlaying,"No title.");
            var stage=Object.FindFirstObjectByType<ChapterOneTerritoryStage>();
            string titleTmp=GameSaveManager.GetSaveSlotPath(slot)+".tmp";
            if(diagnostic)Directory.CreateDirectory(titleTmp);
            yield return Input.Wait(()=>stage.TitleElapsed>=6.5f,"Title did not emerge.");
            yield return ChapterOneFinalMusicPCMChecks.Inspect("shore-reveal",MusicPhase.ShoreReveal);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(3440,1440),new Vector2Int(640,360)})yield return Shot("Riva_Titolo_"+size.x,size.x,size.y);
            var slides=Object.FindFirstObjectByType<NarrativeSlideshowController>();
            yield return Input.Wait(()=>stage.TitleElapsed>=10.3f,"Title did not reach black.");
            yield return Shot("Logo_Su_Nero");
            Require(stage.CinematicTitle.color.a>.95f,"Title disappeared with the city instead of holding on black.");
            if(diagnostic)
            {
                yield return Input.Wait(()=>slides.HasCompletionError,"Failed automatic title save has no retry.",15);
                Require(!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown),"Failed title save leaked progress.");
                Directory.Delete(titleTmp);yield return Input.Delay(.2f);Input.Submit(slides.View.continueButton);
            }
            yield return Input.Wait(()=>Object.FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsVillageIntroRunning==true,"Village has no authored introduction.",60);
            yield return Input.Delay(.5f);yield return ShotNow("Mari_Ermi_Dettaglio_Arrivo");
            yield return Input.Delay(2.1f);yield return ShotNow("Mari_Ermi_Piazza_Arrivo");
            yield return Input.Wait(()=>DialogueController.IsDialogueActive&&Object.FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsShore==false,"Village did not start.",60);
            yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.SightId);
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Village input did not unlock.");
            Require(GameSaveManager.Load(slot).bronze==initial.bronze,"Exterior granted currency.");
            Require(Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length==1,"Duplicate follower.");
            yield return Shot("Mari_Ermi_Arrivo");
            yield return ChapterOneFinalMusicPCMChecks.Inspect("village",MusicPhase.Village,true);
            if(diagnostic)
            {
                Require(Save.SaveNow(),"Village acknowledgement did not save.");var acknowledged=GameSaveManager.Load(slot);
                Require(acknowledged.customData.Any(d=>d.key=="c1.presentation.veins_reward_notice"&&d.value=="1"),"Reward notice has no persistent acknowledgement.");
                yield return Input.Restore(acknowledged);yield return Input.Delay(.4f);
                Require(!Object.FindFirstObjectByType<ChapterOneTerritoryStage>().IsVillageIntroRunning&&!DialogueController.IsDialogueActive,"Completed village introduction replayed.");
            }
            yield return Walk(new Vector3(23,0,3));yield return Walk(new Vector3(18.52f,0,-14.86f));
            var entrance=Object.FindFirstObjectByType<StorySceneExitInteractable>();Require(entrance.IsUnlocked,"House entry locked.");entrance.Interact(Player.gameObject);
            yield return Input.Wait(()=>SceneManager.GetActiveScene().name=="Chapter01_SaDomu"&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"House transfer failed.",60);
            yield return Walk(new Vector3(3,0,-1.5f),true);yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.DiscoveryId);
            CheckShelterCompanion(true);
            Require(!Object.FindFirstObjectByType<WorldRestSiteInteractable>().CanInteract(Player.gameObject),"Discovery granted rest before preparation.");
            yield return Shot("Sa_Domu_Scoperta");
            yield return ChapterOneFinalMusicPCMChecks.Inspect("shelter-unprepared",MusicPhase.None);
            yield return Walk(new Vector3(2.4f,0,-.2f));
            var preparation=Object.FindFirstObjectByType<WorldPreparationInteractable>();Require(preparation.CanInteract(Player.gameObject),"Preparation unavailable.");
            var clutter=GameObject.Find("Disordine prima dell'allestimento");Require(clutter!=null&&clutter.activeSelf,"The unprepared house has no disorder.");
            var beds=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Giaciglio provvisorio ")).ToArray();
            var bedPositions=beds.Select(t=>t.position).ToArray();bool sawBlack=false;double preparationDeadline=EditorApplication.timeSinceStartup+20;
            preparation.Interact(Player.gameObject);
            while(preparation.IsPreparing)
            {
                Require(EditorApplication.timeSinceStartup<preparationDeadline,"Blackout preparation timed out.");
                sawBlack|=preparation.BlackoutOpacity>.999f;
                for(int i=0;i<beds.Length;i++)Require(Vector3.Distance(beds[i].position,bedPositions[i])<.001f,"A bed is still sliding through the room.");
                yield return null;
            }
            Require(sawBlack&&!clutter.activeSelf&&preparation.BlackoutOpacity<.001f,"Preparation failed to swap disorder under black.");
            yield return Shot("Sa_Domu_Allestita_Prima_Del_Dialogo");
            yield return FinishDialogue(ChapterOneShelterContentBuilder.PreparationId);
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Preparation did not unlock.");
            CheckShelterCompanion(true);
            yield return Walk(new Vector3(6,0,-.2f));yield return Walk(new Vector3(6,0,.8f));
            yield return ChapterOneFinalMusicPCMChecks.Inspect("shelter",MusicPhase.Shelter,true);
            var rest=Object.FindFirstObjectByType<WorldRestSiteInteractable>();Require(rest.CanInteract(Player.gameObject),"Rest unavailable.");rest.Interact(Player.gameObject);
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"Evening did not start.");yield return Shot("Sa_Domu_Sera");CheckShelterCompanion(false);
            yield return FinishDialogue(ChapterOneContentBuilder.SaDomuEveningDialogueId);
            yield return Slides(ChapterOneShelterContentBuilder.ClosureId);
            yield return FinishDialogue(ChapterOneMorningContentBuilder.HouseDialogueId);
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Morning did not unlock.");
            CheckShelterCompanion(true);
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SalinasRouteOpen),"Narrative morning did not open Salinas.");
            yield return Shot("Sa_Domu_Mattino");
            Require(Save.SaveNow(),"Cannot save morning.");var morning=GameSaveManager.Load(slot);
            if(diagnostic){yield return Input.Restore(morning);yield return Input.Delay(1);Require(!DialogueController.IsDialogueActive,"Morning replayed after reload.");CheckShelterCompanion(true);}
            yield return Walk(new Vector3(3,0,-.2f));yield return Walk(new Vector3(3,0,-5.6f));Object.FindFirstObjectByType<StorySceneExitInteractable>().Interact(Player.gameObject);
            Debug.Log("C1 alpha: leaving the shelter through its actual doorway.");
            yield return Input.Wait(()=>SceneManager.GetActiveScene().name==ChapterOneTerritoryBuilder.SceneName&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Return to village failed.",60);
            yield return Walk(new Vector3(18.52f,0,-14.86f));yield return Walk(new Vector3(23,0,3));
            foreach(var segment in TerritoryScaleStudyBuilder.ReadVillage().pathSegments.TakeWhile(s=>s.x>=8).Where(s=>s.x>=22))
                yield return Walk(new Vector3(segment.z,0,segment.w));
            yield return Walk(new Vector3(145.37f,0,-.97f));
            var layout=TerritoryScaleStudyBuilder.Read();var fork=layout.blocks.Single(b=>b.id=="C").position;var flock=layout.blocks.Single(b=>b.id=="E").position;
            yield return Walk(fork);yield return Shot("Crocevia_Due_Rami");
            var maimoni=layout.blocks.Single(b=>b.id=="F").position;var direction=(maimoni-fork).normalized;
            yield return Walk(maimoni-direction*4);yield return Shot("Percorso_Maimoni_Chiuso");
            var before=Player.transform.position;yield return Input.Push(Player,maimoni+direction*4,2);
            Require(Vector3.Dot(Player.transform.position-maimoni,direction)<1,"Maimoni closure was bypassed.");
            yield return Walk(fork);
            var gate=Object.FindFirstObjectByType<StoryRouteGateInteractable>();gate.RefreshState(true);Require(gate.IsOpen,"The flock returned after the narrative morning.");
            yield return Walk(flock-(flock-fork).normalized*10,true);
            if(diagnostic)Ending.enabled=false;
            yield return FinishDialogue(ChapterOneMorningContentBuilder.CrossroadsDialogueId);
            if(diagnostic)
            {
                string tmp=GameSaveManager.GetSaveSlotPath(slot)+".tmp";Directory.CreateDirectory(tmp);Ending.enabled=true;
                yield return Input.Wait(()=>Ending.IsWaitingForSave,"Initial ending save failure has no visible retry.");
                yield return Shot("Errore_Salvataggio_Finale");
                Require(ChapterOneEndingDirector.IsOpen,"Save error does not own its input/pause state.");
                Directory.Delete(tmp);Input.Submit(Ending.MenuButton);
            }
            yield return Input.Wait(()=>ChapterOneEndingDirector.IsOpen&&!Ending.IsShowing,"Departure did not start.");
            var playerFrom=Player.transform.position;var follower=Object.FindFirstObjectByType<CompanionFollower>();var friendFrom=follower.transform.position;
            var playerFrames=new HashSet<Sprite>();var friendFrames=new HashSet<Sprite>();
            double movingUntil=EditorApplication.timeSinceStartup+1.1;
            while(EditorApplication.timeSinceStartup<movingUntil)
            {
                playerFrames.Add(Player.GetComponentInChildren<PlayerSpritePresenter>().Renderer.sprite);
                friendFrames.Add(follower.GetComponentInChildren<PlayerSpritePresenter>().Renderer.sprite);yield return null;
            }
            Require(Vector3.Distance(Player.transform.position,playerFrom)>.2f&&Vector3.Distance(follower.transform.position,friendFrom)>.2f,"Both actors must depart together.");
            Require(playerFrames.Count>1&&friendFrames.Count>1,"Departure slides frozen sprites instead of walking.");
            yield return Shot("Partenza_Due_Protagonisti");
            yield return Input.Wait(()=>Ending!=null&&Ending.IsShowing,"Credits did not start.",30);yield return Input.Delay(2.2f);
            yield return ChapterOneFinalMusicPCMChecks.Inspect("credits",MusicPhase.Credits,true);
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(3440,1440),new Vector2Int(640,360)})
            {
                yield return Shot("Titoli_"+size.x,size.x,size.y);
                var body=Ending.GetComponentInChildren<ScrollRect>().content.GetComponent<Text>();
                Require(body.fontSize*body.GetComponentInParent<Canvas>().scaleFactor>=13.9f,"Credits are unreadable at "+size.x);
            }
            if(diagnostic)
            {
                string tmp=GameSaveManager.GetSaveSlotPath(slot)+".tmp";Directory.CreateDirectory(tmp);Ending.ReturnToMenu();yield return Input.Delay(.3f);
                Require(!LoadingScreen.IsLoading&&!Ending.IsCommitted,"Failed credits save leaked completion.");Directory.Delete(tmp);
            }
            if(diagnostic)yield return SubmitEndingWithGamepad();else Ending.ReturnToMenu();
            yield return Input.Wait(()=>SceneManager.GetActiveScene().name=="MainMenu"&&!LoadingScreen.IsLoading,"Credits did not return to menu.",60);
            var final=GameSaveManager.Load(slot);Require(final.customData.Any(d=>d.key=="story.flow.completed."+ChapterOneEndingDirector.CompletionId),"Completion receipt missing.");
            Require(final.sceneName==ChapterOneTerritoryBuilder.SceneName&&final.bronze==morning.bronze&&JsonUtility.ToJson(final.party)==JsonUtility.ToJson(morning.party),"Ending changed party, currency or destination.");
            File.WriteAllText(Evidence+"/CompletedChapter.json",JsonUtility.ToJson(final,true));
            if(diagnostic)
            {
                yield return Input.Restore(final);yield return Input.Wait(()=>Ending?.IsShowing==true,"Completed save has no safe end card.",30);
                Require(Ending.IsCommitted&&!DialogueController.IsDialogueActive,"Completed save replayed the narrative.");yield return Shot("Capitolo_Completato_Ricaricato");
                yield return ChapterOneFinalMusicPCMChecks.Inspect("completed-save",MusicPhase.None);
            }
            Debug.Log("C1 ALPHA TAIL VERIFIED: shore/title, village, native shelter, separate preparation/rest/night/morning, real Maimoni barrier, Salinas departure, credits, stable resume"+(diagnostic?", diagnostic fixture and write failures.":", continuous earned campaign state."));
        }
        private static IEnumerator SubmitEndingWithGamepad()
        {
            var pad=InputSystem.AddDevice<Gamepad>();
            try
            {
                var scroll=Ending.GetComponentInChildren<ScrollRect>(true);scroll.verticalNormalizedPosition=1;
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.down});
                yield return Input.Delay(.7f);InputSystem.QueueStateEvent(pad,new GamepadState());yield return Input.Delay(.1f);
                Require(scroll.verticalNormalizedPosition<.99f,"Gamepad did not scroll the credits.");
                EventSystem.current.SetSelectedGameObject(Ending.MenuButton.gameObject);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return Input.Delay(.15f);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return Input.Wait(()=>LoadingScreen.IsLoading||SceneManager.GetActiveScene().name=="MainMenu","Gamepad Submit did not activate Main Menu.");
            }
            finally{InputSystem.RemoveDevice(pad);}
        }
    }
}
