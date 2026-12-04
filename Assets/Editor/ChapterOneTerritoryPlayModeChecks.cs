using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneTerritoryPlayModeChecks
    {
        private const string Key = "divinium.territory.story.review";
        private static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private static double deadline;
        private static bool started, indexPause;
        private static string Evidence => ChapterOneTerritoryBuilder.Evidence;
        private const int Slot = 2;
        [Serializable] private sealed class Report
        {
            public bool shoreLocked, interruptedDialogueResumed, failedLogoRolledBack, cinematicEllipsis,
                villageReloadSafe, followerUnique, houseAndReturn, unchangedPartyAndInventory, legacySaveTransferred, rendered;
            public string scope = "Diagnostic post-Veins fixture; real dialogue, durable scene transfers, movement, shelter entry/return. Not a fresh full-chapter run or audio audition.";
        }
        private static Report report;

        static ChapterOneTerritoryPlayModeChecks()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (!SessionState.GetBool(Key, false) || type != LogType.Exception) return;
                if (trace.Contains("UnityEditor.Search.SearchDatabase")) indexPause = true;
                else SessionState.SetString(Key + "error", message + "\n" + trace);
            };
        }

        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Evidence + "/Images");
                SessionState.SetInt(Key + "active", GameSaveManager.ActiveSlotIndex);
                SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
                foreach (string path in new[] { GameSaveManager.GetSaveSlotPath(Slot), GameSaveManager.GetCheckpointSlotPath(Slot) })
                    foreach (string suffix in new[] { "", ".bak", ".tmp" })
                    {
                        string id = Path.GetFileName(path + suffix), backup = Evidence + "/backup-" + id;
                        if (File.Exists(backup)) File.Delete(backup);
                        if (File.Exists(path + suffix)) File.Copy(path + suffix, backup);
                    }
                var scene = EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
                var fixture = GameSaveManager.CreateNewGame(Slot, ChapterOneTerritoryBuilder.SceneName, "Fuori dalle Bocche", ChapterOneVeinsContentBuilder.ExteriorArrivalId);
                Require(fixture != null, "Cannot create isolated diagnostic save.");
                var roster = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PartyRosterComponent>(true)).Single();
                roster.Recruit("kaelo",4); roster.Recruit("jonah",4); roster.CaptureSave(fixture);
                foreach (var member in fixture.party.members) { member.currentHealth = 17; member.experience = 7; }
                fixture.bronze = 37;
                fixture.unlockedFlags.Add(GameProgressFlags.VeinsCleared.ToLowerInvariant()); fixture.unlockedFlags.Add(GameProgressFlags.JonahJoined.ToLowerInvariant());
                fixture.customData.Add(new SaveKeyValue { key = "world.environment.day_id", value = "gf01_escape_day" });
                fixture.customData.Add(new SaveKeyValue { key = "world.environment.phase", value = "Dawn" });
                File.WriteAllText(Evidence + "/ShoreFixture.json", JsonUtility.ToJson(fixture,true));
                Require(GameSaveManager.Save(fixture), "Cannot save diagnostic fixture.");
                var settings = GameSettingsStore.Load(); settings.autoAdvanceDialogues = false; settings.autoAdvanceNarrativeSequences = false;
                settings.reduceMotion = false; GameSettingsStore.Save(settings);
                SessionState.SetBool(Key,true); SessionState.EraseString(Key+"error");
                ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); Cleanup(); EditorApplication.Exit(1); }
        }

        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            { started=false; deadline=EditorApplication.timeSinceStartup+900; EditorApplication.update+=Tick; }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            string error = SessionState.GetString(Key+"error", ""); Cleanup(); SessionState.SetBool(Key,false);
            Debug.Log(error.Length==0?"C1 TERRITORY STORY PLAY MODE PASSED":"C1 TERRITORY STORY PLAY MODE FAILED: "+error);
            EditorApplication.Exit(error.Length==0?0:1);
        }

        private static void Cleanup()
        {
            foreach (string path in new[] { GameSaveManager.GetSaveSlotPath(Slot), GameSaveManager.GetCheckpointSlotPath(Slot) })
                foreach (string suffix in new[] { "", ".bak", ".tmp" })
                {
                    string target=path+suffix,backup=Evidence+"/backup-"+Path.GetFileName(target);
                    if (Directory.Exists(target)) Directory.Delete(target);
                    if (File.Exists(target)) File.Delete(target);
                    if (File.Exists(backup)) File.Copy(backup,target);
                }
            if (!string.IsNullOrEmpty(SessionState.GetString(Key+"settings","")))
                GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key+"settings","")));
            GameSaveManager.ActiveSlotIndex=SessionState.GetInt(Key+"active",-1);
        }

        private static void Tick()
        {
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                if(indexPause){indexPause=false;EditorApplication.isPaused=false;}
                Require(EditorApplication.timeSinceStartup<deadline,"Territory review timed out.");
                Require(SessionState.GetString(Key+"error","").Length==0,SessionState.GetString(Key+"error",""));
                if(!started){started=true;report=new Report();stack.Clear();stack.Push(Review());}
                if(stack.Count>0){var r=stack.Peek();if(!r.MoveNext())(stack.Pop() as IDisposable)?.Dispose();else if(r.Current is IEnumerator child)stack.Push(child);return;}
            }
            catch(Exception error){SessionState.SetString(Key+"error",error.ToString());while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();}
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        private static IEnumerator Wait(Func<bool> ready,string message,double seconds=45)
        { double until=EditorApplication.timeSinceStartup+seconds;while(!ready()){Require(EditorApplication.timeSinceStartup<until,message);yield return null;} }
        private static IEnumerator Delay(float seconds)
        { float until=Time.unscaledTime+seconds;while(Time.unscaledTime<until)yield return null; }
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static ChapterOneTerritoryStage Stage => Object.FindFirstObjectByType<ChapterOneTerritoryStage>();
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveData Snapshot() => Save.CaptureCurrentStateSnapshot();
        private static void WriteReport() => File.WriteAllText(Evidence+"/PlayMode.json",JsonUtility.ToJson(report,true));

        private static IEnumerator Review()
        {
            yield return Wait(()=>GameSaveSession.IsGameplayReady&&Stage!=null&&DialogueController.IsDialogueActive,"Initial shore did not start.");
            Require(Stage.IsShore&&Player.enabled&&!Player.GetComponent<CharacterController>().enabled,"Shore allowed exploration or disabled its save service.");
            Require(Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length==1,"Duplicate Jonah.");
            report.shoreLocked=true;
            var pending=Snapshot(); Require(Save.SaveNow(),"Cannot save interrupted shore.");
            DialogueController.Instance.AbortDialogue(); yield return Reload(pending);
            yield return Wait(()=>DialogueController.IsDialogueActive,"Interrupted shore did not resume.");
            Require(DialogueController.Instance.CurrentNode.nodeId=="TXT_ND_C1_016_DESC_01","Shore resumed at wrong line.");
            report.interruptedDialogueResumed=true;
            yield return CompleteDialogue();
            yield return Wait(()=>NarrativeSlideshowController.IsPlaying,"Logo did not start.");
            var title = Object.FindFirstObjectByType<NarrativeSlideshowController>();
            yield return Wait(()=>title.View.continueButton.interactable&&!title.IsTransitioning,"Logo did not unlock.");
            Require(Stage.WorldLogo.gameObject.activeSelf&&!title.View.overlayLogo.gameObject.activeSelf,"World title duplicated overlay.");
            string temp=GameSaveManager.GetSaveSlotPath(Slot)+".tmp";Directory.CreateDirectory(temp);
            title.View.continueButton.onClick.Invoke();yield return Delay(.2f);
            Require(NarrativeSlideshowController.IsPlaying&&!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown)&&StoryFlowController.Instance.LastCommitError!=null,"Failed logo write leaked progress.");
            Directory.Delete(temp);report.failedLogoRolledBack=true;
            var oldSession=Save;title.View.continueButton.onClick.Invoke();
            yield return Wait(()=>LoadingScreen.IsLoading,"Ellipsis did not fade.");
            Require(LoadingScreen.Instance.ActiveTransitionStyle==LoadingTransitionStyle.Cinematic&&!LoadingScreen.ShowsLoadingContent(LoadingScreen.Instance.ActiveTransitionStyle),"Ellipsis showed loading content.");
            yield return Wait(()=>Save!=null&&Save!=oldSession&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading&&Stage!=null&&!Stage.IsShore,"Village arrival failed.",90);
            report.cinematicEllipsis=true;
            yield return Wait(()=>DialogueController.IsDialogueActive,"Village sighting did not start.");yield return CompleteDialogue();
            Require(Player.transform.position.magnitude<40&&!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SaDomuFound),"House was selected before its narrative.");
            var village=Snapshot(); yield return Reload(village);yield return Delay(1.5f);
            Require(!Stage.IsShore&&!DialogueController.IsDialogueActive&&!NarrativeSlideshowController.IsPlaying&&Player.enabled,"Completed panorama replayed after reload.");
            report.villageReloadSafe=true;
            yield return Walk(new Vector3(23,Player.transform.position.y,3));
            yield return Walk(new Vector3(18.52f,Player.transform.position.y,-14.86f));
            var follower=Object.FindFirstObjectByType<CompanionFollower>();
            Require(follower.IsFollowing&&Vector3.Distance(follower.transform.position,Player.transform.position)<4,"Jonah did not follow.");report.followerUnique=true;
            var entry=Object.FindFirstObjectByType<StorySceneExitInteractable>();Require(entry.IsUnlocked,"House entry locked.");
            entry.Interact(Player.gameObject);yield return Wait(()=>SceneManager.GetActiveScene().name=="Chapter01_SaDomu"&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"House transfer failed.",90);
            yield return Walk(new Vector3(3,0,-1));yield return Wait(()=>DialogueController.IsDialogueActive,"House discovery did not start.");yield return CompleteDialogue();
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SaDomuFound),"House discovery did not commit.");
            Object.FindFirstObjectByType<StorySceneExitInteractable>().Interact(Player.gameObject);
            yield return Wait(()=>Stage!=null&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading&&!Stage.IsShore,"Return to village failed.",90);
            Require(Player.transform.position.x>15&&Player.transform.position.x<25&&Player.transform.position.z<-10,"House returned to wrong arrival.");report.houseAndReturn=true;
            yield return Delay(1);
            Require(Vector3.Distance(Camera.main.transform.position,Player.transform.position)>4,"House return camera collapsed into the actors.");
            var after=Snapshot();
            Require(after.bronze==pending.bronze&&JsonUtility.ToJson(after.party)==JsonUtility.ToJson(pending.party)&&
                string.Join("|",after.inventory.Select(i=>JsonUtility.ToJson(i)))==string.Join("|",pending.inventory.Select(i=>JsonUtility.ToJson(i))),"Exterior granted health, XP or inventory.");
            report.unchangedPartyAndInventory=true;
            var legacy=GameSaveManager.Clone(pending);legacy.sceneName="Chapter01_Veins";
            SceneArrivalCoordinator.SetPendingArrival(legacy,ChapterOneVeinsContentBuilder.ExteriorArrivalId);
            yield return Reload(legacy);
            yield return Wait(()=>Stage!=null&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading&&Stage.IsShore,"Legacy exterior did not transfer to shore.",120);
            report.legacySaveTransferred=true;WriteReport();
            yield return Wait(()=>DialogueController.IsDialogueActive,"Legacy shore dialogue missing.");
            foreach(int width in new[]{1920,640,3440})yield return TerritoryScaleStudyChecks.CaptureCampaign("Riva_Dialogo_"+width,width,width==640?360:width==3440?1440:1080);
            yield return CompleteDialogue();yield return Wait(()=>NarrativeSlideshowController.IsPlaying,"Capture title missing.");yield return Delay(4.5f);
            foreach(int width in new[]{1920,640,3440})yield return TerritoryScaleStudyChecks.CaptureCampaign("Riva_Titolo_"+width,width,width==640?360:width==3440?1440:1080);
            DialogueController.Instance?.AbortDialogue();
            yield return Reload(after);yield return Delay(1.5f);
            foreach(int width in new[]{1920,640,3440})yield return TerritoryScaleStudyChecks.CaptureCampaign("Mari_Ermi_Campagna_"+width,width,width==640?360:width==3440?1440:1080);
            report.rendered=true;WriteReport();
        }

        private static IEnumerator CompleteDialogue()
        {
            double until=EditorApplication.timeSinceStartup+45;
            while(DialogueController.IsDialogueActive)
            {
                Require(EditorApplication.timeSinceStartup<until,"Dialogue did not finish.");
                var controller=DialogueController.Instance;
                if(!controller.IsCurrentLineComplete){controller.View.AdvanceButton.onClick.Invoke();yield return null;}
                yield return Delay(.8f);controller.View.AdvanceButton.onClick.Invoke();yield return null;
            }
        }
        private static IEnumerator Reload(GameSaveData data)
        {
            var previous=Save;Require(GameSaveManager.Save(data)&&GameSaveSession.QueueRestoreForNextScene(data),"Cannot queue diagnostic reload.");
            LoadingScreen.LoadScene(data.sceneName);yield return null;
            yield return Wait(()=>Save!=null&&Save!=previous&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Reload failed.",90);
        }
        private static IEnumerator Walk(Vector3 target)
        {
            // Exercise the real motor and collisions; the diagnostic input is removed at each waypoint.
            var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            var inputSettings=UnityEngine.InputSystem.InputSystem.settings;
            var previous=inputSettings.backgroundBehavior;var editor=inputSettings.editorInputBehaviorInPlayMode;
            inputSettings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            inputSettings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            double until=EditorApplication.timeSinceStartup+40;
            try
            {
                while(Vector2.Distance(new Vector2(Player.transform.position.x,Player.transform.position.z),new Vector2(target.x,target.z))>.6f)
                {
                    if(DialogueController.IsDialogueActive)yield break;
                    Require(EditorApplication.timeSinceStartup<until,"Walking blocked at "+Player.transform.position+" toward "+target);
                    Vector3 delta=target-Player.transform.position;delta.y=0;
                    Vector3 right=Vector3.ProjectOnPlane(Camera.main.transform.right,Vector3.up).normalized;
                    Vector3 forward=Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized;
                    float x=Vector3.Dot(delta.normalized,right),y=Vector3.Dot(delta.normalized,forward);
                    var keys=new List<UnityEngine.InputSystem.Key>();
                    if(x>.3f)keys.Add(UnityEngine.InputSystem.Key.D);if(x<-.3f)keys.Add(UnityEngine.InputSystem.Key.A);
                    if(y>.3f)keys.Add(UnityEngine.InputSystem.Key.W);if(y<-.3f)keys.Add(UnityEngine.InputSystem.Key.S);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(keys.ToArray()));yield return null;
                }
            }
            finally
            {
                UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);inputSettings.backgroundBehavior=previous;inputSettings.editorInputBehaviorInPlayMode=editor;
                Player?.StopMotion();
            }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static IEnumerator CaptureCampaign(string name,int width,int height) => Shot(name,width,height);
    }
}
