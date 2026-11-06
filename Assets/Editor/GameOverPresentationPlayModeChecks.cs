using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameOverPresentationPlayModeChecks
    {
        private const string Prefix="divinium.gameover.presentation.";
        private static readonly Stack<IEnumerator> Work=new Stack<IEnumerator>();
        private static double deadline;
        private static int lastFrame;
        static GameOverPresentationPlayModeChecks(){EditorApplication.playModeStateChanged+=State;}

        public static void RunFromCommandLine()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification"||Application.productName!="Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Prefix+"run",true);SessionState.EraseString(Prefix+"error");
            SessionState.SetInt(Prefix+"slot",GameSaveManager.ActiveSlotIndex);GameSaveManager.ActiveSlotIndex=-1;
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            ConfigureSession(Object.FindFirstObjectByType<GameSaveSession>(),true);
            EditorApplication.EnterPlaymode();
        }
        private static void ConfigureSession(GameSaveSession session,bool load)
        {
            var data=new SerializedObject(session);
            data.FindProperty("loadActiveSlotOnStart").boolValue=load;
            data.FindProperty("autoSaveOnPause").boolValue=data.FindProperty("autoSaveOnQuit").boolValue=false;
            data.FindProperty("autoSaveIntervalSeconds").floatValue=0;data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void State(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Prefix+"run",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            { deadline=EditorApplication.timeSinceStartup+200;lastFrame=-1;Work.Clear();Work.Push(Verify());EditorApplication.update+=Tick; }
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.update-=Tick;SessionState.SetBool(Prefix+"run",false);
            string error=SessionState.GetString(Prefix+"error","");
            Debug.Log(string.IsNullOrEmpty(error)?"Game Over presentation and real recovery Play Mode passed.":error);
            EditorApplication.Exit(string.IsNullOrEmpty(error)?0:1);
        }
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Game Over verification timed out.");
                while(Work.Count>0)
                {
                    var routine=Work.Peek();if(!routine.MoveNext()){(Work.Pop() as IDisposable)?.Dispose();continue;}
                    if(routine.Current is IEnumerator nested){Work.Push(nested);continue;}return;
                }
            }
            catch(Exception error)
            { Debug.LogException(error);SessionState.SetString(Prefix+"error",error.ToString());while(Work.Count>0)(Work.Pop() as IDisposable)?.Dispose(); }
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(()=>GameSaveSession.IsGameplayReady&&LocalizationSettings.InitializationOperation.IsDone,"CheatRoom not ready.");
            var session=Object.FindFirstObjectByType<GameSaveSession>();
            var over=Object.FindFirstObjectByType<GameOverController>();var view=over.View;
            var checkpoint=Object.FindFirstObjectByType<CheckpointService>();
            var party=Object.FindFirstObjectByType<PartyRosterComponent>();
            var inventory=Object.FindFirstObjectByType<InventorySaveComponent>();
            var storageField=typeof(GameSaveManager).GetField("storageOverride",BindingFlags.NonPublic|BindingFlags.Static);
            object oldStorage=storageField.GetValue(null);int oldSlot=SessionState.GetInt(Prefix+"slot",-1);
            string directory=Path.Combine(Path.GetTempPath(),"divinium-gameover-"+Guid.NewGuid().ToString("N"));
            var storage=new GameSaveStorage(directory);Directory.CreateDirectory(directory);
            var devices=InputSystem.devices.Where(d=>d.enabled).ToArray();
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;var background=InputSystem.settings.backgroundBehavior;
            var settings=GameSettingsStore.Load();var locale=LocalizationSettings.SelectedLocale;bool inBackground=Application.runInBackground;
            Mouse mouse=null;Keyboard keyboard=null;Gamepad pad=null;
            try
            {
                storageField.SetValue(null,storage);GameSaveManager.ActiveSlotIndex=-1;
                Application.runInBackground=true;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach(var device in devices)InputSystem.DisableDevice(device);
                mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();pad=InputSystem.AddDevice<Gamepad>();
                var animated=settings.Clone();animated.reduceMotion=false;GameSettingsStore.Save(animated);
                checkpoint.RestoreSave(new GameSaveData());
                over.PrepareForDefeat();over.ShowPrepared();
                Require(view.root.activeSelf&&!view.rootGroup.interactable,"Entry fade permits input before the window is visible.");
                yield return Settle(over);
                Require(!view.retryCheckpointButton.interactable&&!view.loadLastSaveButton.interactable&&view.mainMenuButton.interactable,"Missing recovery options are not disabled.");
                Require(EventSystem.current.currentSelectedGameObject==view.mainMenuButton.gameObject,"Unavailable actions capture initial focus.");
                yield return Capture(view,"Unavailable");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape);
                Require(GameOverController.IsOpen&&view.root.activeSelf,"Cancel dismisses defeat into the KO world.");
                var sceneField=new SerializedObject(over);sceneField.FindProperty("mainMenuSceneName").stringValue="Missing_GameOver_Test_Scene";sceneField.ApplyModifiedPropertiesWithoutUndo();
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.mainMenuButton.transform);
                Require(!LoadingScreen.IsLoading&&!over.IsLoading&&view.mainMenuButton.interactable&&view.bodyText.gameObject.activeSelf,"Missing scene traps the recovery UI.");
                Require(typeof(GameSaveSession).GetField("pendingSceneRestore",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null)==null,"Invalid scene queues an unusable snapshot.");
                sceneField.Update();sceneField.FindProperty("mainMenuSceneName").stringValue="MainMenu";sceneField.ApplyModifiedPropertiesWithoutUndo();
                yield return ChapterOnePanoramaPlayModeChecks.Capture("GameOver_Error_640.png",640,480,()=>Layout(view));

                // A fresh controller starts a separate defeat, without weakening the first run's save protection.
                Object.Destroy(over.gameObject); yield return null;
                over=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPresentationBuilder.PrefabPath)).GetComponent<GameOverController>();view=over.View;
                var fixture=session.CaptureCurrentStateSnapshot();fixture.slotIndex=0;fixture.saveId=Guid.NewGuid().ToString("N");fixture.sceneName="CheatRoom";fixture.location="CheatRoom";
                Require(GameSaveManager.Save(fixture),"Could not create isolated primary fixture.");
                GameSaveManager.SetActiveSlot(0);Require(session.LoadActiveSlot(),"Could not restore isolated fixture.");
                party.SetCurrentHealth("kaelo",40);inventory.SetBronze(50);
                var cp=Object.FindFirstObjectByType<CheckpointInteractable>().BuildSaveData();
                Require(checkpoint.ActivateCheckpoint(cp)&&checkpoint.LastActivationPersisted,"Could not create independent checkpoint fixture.");
                var expectedCheckpoint=GameSaveManager.LoadCheckpointSnapshot(0);
                Require(expectedCheckpoint.party.members.Single(m=>m.characterId=="kaelo").currentHealth==40&&expectedCheckpoint.bronze==50,"Checkpoint fixture does not contain the intended state.");
                party.SetCurrentHealth("kaelo",20);inventory.SetBronze(70);Require(session.SaveNow(),"Could not create newer normal save.");
                var expectedSave=GameSaveManager.Load(0);
                byte[] primary=File.ReadAllBytes(storage.GetPath(0)),recovery=File.ReadAllBytes(storage.GetPath(0,true));
                over.PrepareForDefeat();over.ShowPrepared();
                // ShowPrepared is idempotent: refresh through the normal locale subscription.
                foreach(string language in new[]{"it","en"})
                {
                    LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code==language);
                    yield return WorldMapPlayModeChecks.Delay(.1f);
                    Require(view.retryCheckpointButton.interactable&&view.loadLastSaveButton.interactable,"Available recovery actions remain disabled.");
                    Require(view.lastSaveNameText.text.Contains("CheatRoom")&&!string.IsNullOrEmpty(view.checkpointNameText.text),"Recovery summaries are missing.");
                    yield return Capture(view,language);
                }
                Require(!session.SaveNow(),"Defeat can overwrite the healthy save.");
                EventSystem.current.SetSelectedGameObject(view.retryCheckpointButton.gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject==view.loadLastSaveButton.gameObject,"Controller navigation skips the normal save.");
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.DpadUp);
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.South);
                Require(over.IsLoading,"Controller Submit did not begin checkpoint recovery.");
                LocalizationSettings.SelectedLocale=locale;
                over.ShowPrepared();
                Require(!view.mainMenuButton.interactable&&!view.retryCheckpointButton.interactable&&!view.loadLastSaveButton.interactable,"Locale refresh or repeated ShowPrepared re-enables actions during loading.");
                yield return WorldMapPlayModeChecks.Wait(()=>session==null&&!LoadingScreen.IsLoading&&GameSaveSession.IsGameplayReady,"Checkpoint scene did not reload.");
                session=Object.FindFirstObjectByType<GameSaveSession>();ConfigureSession(session,true);
                party=Object.FindFirstObjectByType<PartyRosterComponent>();inventory=Object.FindFirstObjectByType<InventorySaveComponent>();
                Require(party.FindMember("kaelo").currentHealth==40&&inventory.Bronze==50,"Checkpoint retry restores wrong HP/Bronze: "+party.FindMember("kaelo").currentHealth+"/"+inventory.Bronze);
                Require(Vector3.Distance(Object.FindFirstObjectByType<PlayerSaveComponent>().transform.position,expectedCheckpoint.player.position.ToVector3())<.1f,"Checkpoint arrival position is wrong.");
                Require(primary.SequenceEqual(File.ReadAllBytes(storage.GetPath(0)))&&recovery.SequenceEqual(File.ReadAllBytes(storage.GetPath(0,true))),"Checkpoint recovery rewrites stored snapshots.");
                over=Object.FindFirstObjectByType<GameOverController>();view=over.View;
                var reduced=settings.Clone();reduced.reduceMotion=true;GameSettingsStore.Save(reduced);
                File.Move(storage.GetPath(0,true),storage.GetPath(0,true)+".held");
                over.PrepareForDefeat();over.ShowPrepared();Require(!over.IsTransitioning&&view.rootGroup.interactable,"Reduce Motion retains an entry fade.");
                Require(!view.retryCheckpointButton.interactable&&view.loadLastSaveButton.interactable&&
                    EventSystem.current.currentSelectedGameObject==view.loadLastSaveButton.gameObject,"Save-only recovery has an unavailable checkpoint or incorrect focus.");
                EventSystem.current.SetSelectedGameObject(view.loadLastSaveButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Enter);
                yield return WorldMapPlayModeChecks.Wait(()=>session==null&&!LoadingScreen.IsLoading&&GameSaveSession.IsGameplayReady,"Normal save scene did not reload.");
                session=Object.FindFirstObjectByType<GameSaveSession>();ConfigureSession(session,true);
                party=Object.FindFirstObjectByType<PartyRosterComponent>();inventory=Object.FindFirstObjectByType<InventorySaveComponent>();
                Require(party.FindMember("kaelo").currentHealth==20&&inventory.Bronze==70,"Load last save restored the checkpoint or healed the party.");
                Require(Vector3.Distance(Object.FindFirstObjectByType<PlayerSaveComponent>().transform.position,expectedSave.player.position.ToVector3())<.1f,"Normal save position is wrong.");
                File.Move(storage.GetPath(0,true)+".held",storage.GetPath(0,true));
                Require(!session.IsSavingSuspended&&!GameOverController.IsOpen,"Recovery leaks defeat save/pause ownership.");
                over=Object.FindFirstObjectByType<GameOverController>();view=over.View;over.PrepareForDefeat();over.ShowPrepared();
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.mainMenuButton.transform);
                yield return WorldMapPlayModeChecks.Wait(()=>SceneManager.GetActiveScene().name=="MainMenu"&&!LoadingScreen.IsLoading,"Main Menu action did not load MainMenu.");
                Require(!GameOverController.IsOpen&&Object.FindFirstObjectByType<GameOverController>()==null,"Main Menu retains the defeat controller.");
                Require(primary.SequenceEqual(File.ReadAllBytes(storage.GetPath(0)))&&recovery.SequenceEqual(File.ReadAllBytes(storage.GetPath(0,true))),"Recovery or Main Menu exit changes saved data.");
                Debug.Log("GAME OVER PRESENTATION PASS: native mouse/keyboard/gamepad, missing/available recovery states, sequential entry fade and Reduce Motion, IT/EN three viewports, invalid scene recovery, locale/loading guard, real checkpoint/normal-save/MainMenu scene loads and independent HP/Bronze/position snapshots preserved on disk.");
            }
            finally
            {
                storageField.SetValue(null,oldStorage);GameSaveManager.ActiveSlotIndex=oldSlot;Directory.Delete(directory,true);
                GameSettingsStore.Save(settings);LocalizationSettings.SelectedLocale=locale;
                if(mouse!=null)InputSystem.RemoveDevice(mouse);if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(pad!=null)InputSystem.RemoveDevice(pad);
                foreach(var device in devices)if(device.added)InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;InputSystem.settings.backgroundBehavior=background;Application.runInBackground=inBackground;
            }
        }
        private static IEnumerator Settle(GameOverController over)
        { yield return WorldMapPlayModeChecks.Wait(()=>!over.IsTransitioning,"Game Over entry fade stalled.");yield return null; }
        private static IEnumerator Capture(GameOverView view,string tag)
        {
            foreach(var size in new[]{new Vector2Int(640,480),new Vector2Int(1920,1080),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("GameOver_"+tag+"_"+size.x+".png",size.x,size.y,()=>Layout(view));
        }
        private static void Layout(GameOverView view)
        {
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.root.transform,"Game Over");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view.root.transform,"Game Over");
            var panel=(RectTransform)view.root.transform.Find("Recovery Panel");
            Rect? previous=null;
            foreach(RectTransform child in panel)
            {
                if(!child.gameObject.activeSelf||child.GetComponent<LayoutElement>()?.ignoreLayout==true)continue;
                var local=panel.InverseTransformPoint(child.position);
                var bounds=new Rect((Vector2)local-child.rect.size*child.pivot,child.rect.size);
                Require(panel.rect.Contains(bounds.min)&&panel.rect.Contains(bounds.max),"Recovery content leaves its framed panel.");
                if(previous.HasValue)Require(!previous.Value.Overlaps(bounds),"Recovery sections overlap.");previous=bounds;
            }
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
