using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using Object=UnityEngine.Object;
using InputChecks=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class VeinsDungeonPlayModeChecks
    {
        private const string Key="divinium.veins_dungeon.test.";
        private static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        private static readonly FieldInfo Storage=typeof(GameSaveManager).GetField("storageOverride",BindingFlags.Static|BindingFlags.NonPublic);
        private static bool started,capturedBattle;private static double deadline;
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static bool ColonyRegression=>Environment.GetCommandLineArgs().Contains("--veins-colony-regression");
        private static bool InteractionRegression=>ColonyRegression||Environment.GetCommandLineArgs().Contains("--veins-interaction-regression");
        static VeinsDungeonPlayModeChecks(){EditorApplication.playModeStateChanged+=StateChanged;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestorePrivateStorageBeforeStart()
        {
            if(!SessionState.GetBool(Key+"running",false))return;
            Storage.SetValue(null,new GameSaveStorage(SessionState.GetString(Key+"directory","")));
            GameSaveManager.ActiveSlotIndex=0;
        }
        public static void Run()
        {
            if(!CombatBalanceValidation.IsIsolatedProfile(Application.isBatchMode,Application.companyName,Application.productName)&&
                !(Application.isBatchMode&&InteractionRegression))throw new InvalidOperationException("Use isolated profile.");
            SessionState.SetBool(Key+"running",true);SessionState.EraseString(Key+"error");
            SessionState.SetInt(Key+"old_slot",GameSaveManager.ActiveSlotIndex);
            string directory=Path.Combine(Path.GetTempPath(),"divinium-veins-dungeon-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);SessionState.SetString(Key+"directory",directory);
            Storage.SetValue(null,new GameSaveStorage(directory));
            GameSaveData data;
            if(Environment.GetCommandLineArgs().Contains("--veins-resume-tail"))
                data=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/VeinsDungeon/Progress.save.json"));
            else
            {
                data=GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene di Atlantide");
                data.unlockedFlags.Add(GameProgressFlags.PactActive);data.player.position=new SerializableVector3(new Vector3(-38,0,-44));
                data.customData.Add(new SaveKeyValue {key=VeinsLayoutSaveMigration.VersionKey,value="2"});
                if(InteractionRegression)
                {
                    foreach(string id in new[]{"kaelo","jonah"})
                    {
                        data.party.members.Add(new PartyMemberSaveData{characterId=id,level=5,currentHealth=999,isAvailable=true});
                        data.party.activeCharacterIds.Add(id);
                    }
                    foreach(string id in new[]{ChapterOneContentBuilder.JonahIntroductionDialogueId,"gf01_veins_jonah_follow"})
                        data.customData.Add(new SaveKeyValue{key="dialogue.completed."+id,value="1"});
                }
            }
            Require(GameSaveManager.Save(data),"Could not prepare private post-Ordalia fixture.");
            EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            if(!InteractionRegression){var session=new SerializedObject(Save);foreach(string field in new[]{"autoSaveOnQuit","autoSaveOnPause"})session.FindProperty(field).boolValue=false;session.ApplyModifiedPropertiesWithoutUndo();}
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsSortMode.None))trigger.enabled=false;
            EditorApplication.EnterPlaymode();
        }
        private static void StateChanged(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key+"running",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {Storage.SetValue(null,new GameSaveStorage(SessionState.GetString(Key+"directory","")));GameSaveManager.ActiveSlotIndex=0;started=false;deadline=EditorApplication.timeSinceStartup+(InteractionRegression?120:1200);stack.Clear();EditorApplication.update+=Tick;if(InteractionRegression)Debug.Log("VEINS REGRESSION: entered Play Mode.");}
            else if(state==PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update-=Tick;Storage.SetValue(null,null);GameSaveManager.ActiveSlotIndex=SessionState.GetInt(Key+"old_slot",-1);
                string directory=SessionState.GetString(Key+"directory","");if(directory.Contains("divinium-veins-dungeon-")&&Directory.Exists(directory))Directory.Delete(directory,true);
                SessionState.SetBool(Key+"running",false);string error=SessionState.GetString(Key+"error","");
                if(InteractionRegression)Debug.Log(string.IsNullOrEmpty(error)?ColonyRegression?"VEINS COLONY REGRESSION PASSED: stationary/front-facing creatures, two shared healing targets, blackout/recovery/reload. Seeded state; not a full playthrough.":"VEINS INTERACTION REGRESSION PASSED: drain, gallery and shortcut dialogues, world-targeted mimic refusal/acceptance, combat startup and reload. Seeded state; not a full playthrough.":"VEINS INTERACTION REGRESSION FAILED: "+error);
                if(!InteractionRegression)
                Debug.Log(string.IsNullOrEmpty(error)?"VEINS DUNGEON PLAY MODE PASSED: requested route verified with actual movement, native interactions/battles and save/load. Post-Ordalia fixture; no forced victories or hardware input test.":"VEINS DUNGEON PLAY MODE FAILED: "+error);
                EditorApplication.Exit(string.IsNullOrEmpty(error)?0:1);
            }
        }
        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"Dungeon test timed out.");
                if(!started)
                {
                    if(Save==null||!Save.IsReady)return;Require(Save.LoadActiveSlot(),Save.InitializationError);started=true;
                    if(InteractionRegression)Debug.Log("VEINS REGRESSION: private save restored.");
                    LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("it");
                    foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsSortMode.None))trigger.enabled=true;
                    bool complete=Environment.GetCommandLineArgs().Contains("--veins-complete");
                    bool blobFirst=Environment.GetCommandLineArgs().Contains("--veins-blob-first");
                    stack.Push(ColonyRegression?VerifyColonyRegression():InteractionRegression?VerifyInteractionRegression():InputChecks.WithInput(Environment.GetCommandLineArgs().Contains("--veins-resume-tail")?ReturnTail(true):Flow(complete,blobFirst)));
                }
                if(stack.Count>0)
                {var current=stack.Peek();if(!current.MoveNext()){(current as IDisposable)?.Dispose();stack.Pop();}else if(current.Current is IEnumerator nested)stack.Push(nested);return;}
            }
            catch(Exception e)
            {
                Directory.CreateDirectory("Library/VeinsDungeon");
                var snapshot=Save?.CaptureCurrentStateSnapshot();
                if(snapshot!=null)File.WriteAllText("Library/VeinsDungeon/LastFailure.save.json",JsonUtility.ToJson(snapshot,true));
                var companion=Object.FindFirstObjectByType<CompanionFollower>();
                SessionState.SetString(Key+"error",e+"; player="+Player?.transform.position+"; Jonah="+companion?.transform.position);
                while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
            }
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static IEnumerator VerifyInteractionRegression()
        {
            yield return null;
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsSortMode.None))trigger.enabled=false;
            Require(Object.FindFirstObjectByType<PartyRosterComponent>().ActiveCharacterIds.Contains("jonah"),"Native introduction did not recruit Jonah.");
            World.MarkEncounterDefeated("gf01_veins_patrol");
            World.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            var drain=Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None)
                .Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.DrainId.ToLowerInvariant());
            var sight=(Transform)typeof(ContextualWorldInteractable).GetField("sightPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(drain);
            PlaceForRegression(sight.position+Vector3.back*1.2f-Vector3.up);
            Require(drain.CanInteract(Player.gameObject),"Drain cannot be targeted: "+Player.transform.position);
            Require(Save.SaveNow(),"Cannot prepare the private drain snapshot.");
            Debug.Log("VEINS REGRESSION: activating the actual drain.");
            drain.Interact(Player.gameObject);
            Require(drain.IsCompleted,"Drain commit failed: "+drain.LastCommitError);
            yield return InputChecks.Wait(()=>DialogueController.IsDialogueActive,"Drain reaction did not start.",12);
            yield return FinishRegressionDialogue(0);
            var drainDialogue=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/BuriedReservePanel.asset");
            Require(Object.FindFirstObjectByType<DialogueSaveComponent>().HasReadLine(drainDialogue.ConversationId,drainDialogue.StartNodeId),"Deferred drain dialogue skipped its first line.");
            Require(Save.SaveNow()&&Save.LoadActiveSlot()&&drain.IsCompleted,"Drain state did not survive a disk round trip.");
            foreach(string id in new[]{ChapterOneVeinsContentBuilder.GalleryId,ChapterOneVeinsContentBuilder.ReturnShortcutId})
            {
                var command=Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None)
                    .Single(a=>a.InteractionId==id.ToLowerInvariant());
                sight=(Transform)typeof(ContextualWorldInteractable).GetField("sightPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(command);
                PlaceForRegression(sight.position+Vector3.back*1.2f-Vector3.up);
                yield return InputChecks.Wait(()=>command.CanInteract(Player.gameObject),"Command is unavailable: "+id,5);
                Debug.Log("VEINS REGRESSION: activating "+id);
                command.Interact(Player.gameObject);
                Require(command.IsCompleted,"Command failed: "+command.LastCommitError);
                Require(DialogueController.IsDialogueActive,"Command reaction did not start: "+id);
                yield return FinishRegressionDialogue(0);
            }
            Require(!World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.CheckpointId),"Mimic fixture must represent the first visit, before the guards in L.");
            var mimic=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None)
                .Single(a=>a.WorldEncounterId==VeinsBestiaryContentBuilder.LegacySlotId);
            PlaceForRegression(mimic.InteractionTransform.position-mimic.transform.forward);
            Player.transform.rotation=Quaternion.LookRotation(mimic.transform.forward);
            Physics.SyncTransforms();
            yield return InputChecks.Wait(()=>mimic.CanInteract(Player.gameObject),"Mimic is unavailable before confirmation.",5);
            var interaction=Player.GetComponent<PlayerInteraction>();
            Require(interaction.RefreshTarget()==mimic,"Normal world interaction does not target the mimic.");
            Require(mimic.CanInteract(Player.gameObject),"Mimic is unavailable before confirmation.");
            Debug.Log("VEINS REGRESSION: declining the actual mimic confirmation.");
            Require(interaction.TryInteract(),"Mimic interaction failed.");
            yield return FinishRegressionDialogue(1);
            yield return null;yield return null;
            Require(!CombatController.IsCombatActive&&!mimic.IsEngaged&&!mimic.IsDefeated,"Declining the mimic started an encounter.");
            yield return InputChecks.Wait(()=>mimic.CanInteract(Player.gameObject),"Mimic cannot be retried after refusal.",5);
            Debug.Log("VEINS REGRESSION: accepting the actual mimic confirmation.");
            Require(interaction.RefreshTarget()==mimic&&interaction.TryInteract(),"Mimic retry interaction failed.");
            yield return FinishRegressionDialogue(0);
            yield return InputChecks.Wait(()=>CombatController.IsCombatActive,"Mimic battle did not start after accepting.",12);
            Require(mimic.IsEngaged&&!mimic.IsDefeated,"Mimic startup altered its victory state.");
            var saved=GameSaveManager.Load(Save.ActiveSlotIndex);
            Require(saved?.checkpoint?.checkpointId=="encounter."+mimic.WorldEncounterId,"Mimic retry checkpoint was not persisted.");
        }

        private static IEnumerator VerifyColonyRegression()
        {
            yield return null;
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsSortMode.None))trigger.enabled=false;
            World.MarkEncounterDefeated("gf01_veins_patrol");
            PlaceForRegression(VeinsApprovedLayoutBuilder.At(58,108.5f));
            var creatures=Object.FindObjectsByType<PlayerSpritePresenter>(FindObjectsSortMode.None)
                .Where(p=>p.GetComponentInParent<WorldEncounterActor>()!=null).ToArray();
            var positions=creatures.Select(p=>p.transform.position).ToArray();
            yield return InputChecks.Delay(.8f);
            for(int i=0;i<creatures.Length;i++)Require(Vector3.Distance(positions[i],creatures[i].transform.position)<.001f,"An idle encounter is drifting.");
            foreach(var p in creatures.Where(p=>p.AnimationProfile.FrontFacing))
                Require(p.Renderer.sprite==p.AnimationProfile.Sample(PlayerSpriteDirection.Front,false,false,0),"Creature does not show its front sprite.");
            CaptureCreatureOverview("Logs/VeinsSlimesInitial.png",VeinsApprovedLayoutBuilder.At(58,114));
            CaptureCreatureOverview("Logs/VeinsBlobBridge.png",VeinsApprovedLayoutBuilder.At(98,114));
            var mimic=Object.FindFirstObjectByType<InfestedChestSpritePresentation>();
            Require(!mimic.GetComponentInChildren<PlayerSpritePresenter>(true).Renderer.enabled,"Mimic is already exposed in exploration.");
            CaptureCreatureOverview("Logs/VeinsMimicChest.png",mimic.transform.position,5);
            World.MarkEncounterDefeated("gf01_veins_blob");
            yield return null;
            var party=Object.FindFirstObjectByType<PartyRosterComponent>();
            var service=Object.FindFirstObjectByType<VeinsColonyService>();
            var targets=Object.FindObjectsByType<VeinsColonyInteractable>(FindObjectsSortMode.None).OrderBy(t=>t.transform.position.z).ToArray();
            Require(targets.Length==2&&targets.All(t=>t.Service==service),"Slimes do not share one healing service.");
            var controller=Object.FindFirstObjectByType<DialogueController>();
            foreach(var target in targets)
            {
                foreach(var member in party.Members)party.SetCurrentHealth(member.characterId,party.GetMaximumHealth(member)-10);
                PlaceForRegression(target.transform.position+Vector3.right*1.1f);
                Player.transform.rotation=Quaternion.LookRotation(Vector3.left);Physics.SyncTransforms();
                yield return InputChecks.Wait(()=>target.CanInteract(Player.gameObject),"Slime healing target is unavailable.",5);
                var input=Player.GetComponent<PlayerInteraction>();
                Require(input.RefreshTarget()==target&&input.TryInteract(),"Healing is not targeted on the chosen slime.");
                double limit=EditorApplication.timeSinceStartup+30;
                RestTransition fade=null;
                while((fade=service.GetComponentInChildren<RestTransition>())==null||!fade.IsPlaying)
                {
                    Require(EditorApplication.timeSinceStartup<limit,"Slime healing did not reach its fade.");
                    Require(controller.LastCommitError==null,"Slime dialogue failed to save: "+controller.LastCommitError);
                    if(controller.IsWaitingForChoice)controller.SelectChoice(0);else if(controller.ActiveDialogue!=null)controller.AdvanceDialogue();
                    yield return null;
                }
                Require(Save.IsSavingSuspended&&GameplayTimeCoordinator.IsPaused,"Rest fade does not block partial saves and movement.");
                yield return InputChecks.Wait(()=>fade.Opacity==1f,"Rest did not fade to black.",5);
                if(target==targets[0])
                {
                    var canvas=fade.GetComponentInChildren<Canvas>();
                    var mode=canvas.renderMode; var previousCamera=canvas.worldCamera; float distance=canvas.planeDistance;
                    try
                    {
                        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=Camera.main.nearClipPlane+.1f;
                        Canvas.ForceUpdateCanvases();ChapterOneArenaArtVisualChecks.Capture(Camera.main,"Logs/VeinsHealBlack.png",1280,720,1);
                    }
                    finally {canvas.renderMode=mode;canvas.worldCamera=previousCamera;canvas.planeDistance=distance;}
                }
                yield return InputChecks.Wait(()=>!fade.IsPlaying,"Rest did not fade back from black.",5);
                Require(party.Members.All(m=>m.currentHealth==party.GetMaximumHealth(m)),"Slime did not restore HP.");
                Require(Save.SaveNow()&&Save.LoadActiveSlot(),"Healing did not persist/reload.");
                Require(party.Members.All(m=>m.currentHealth==party.GetMaximumHealth(m)),"Reload lost healing.");
            }
            PlaceForRegression(VeinsApprovedLayoutBuilder.At(58,108.5f));
            yield return InputChecks.Delay(1.2f);
            CaptureCreatureOverview("Logs/VeinsSlimesHealing.png",service.transform.position,6);
            yield return VerifyInteractionRegression();
        }

        private static void CaptureCreatureOverview(string file,Vector3 centre,float range=5.5f)
        {
            var camera=Camera.main;var position=camera.transform.position;var rotation=camera.transform.rotation;
            float fieldOfView=camera.fieldOfView;
            var tick=typeof(PlayerSpritePresenter).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
            var presenters=Object.FindObjectsByType<PlayerSpritePresenter>(FindObjectsSortMode.None);
            try
            {
                camera.fieldOfView=85;
                var offset=file.Contains("Healing")?new Vector3(range,2.3f,0):new Vector3(0,2.3f,Mathf.Min(range,5.5f));
                camera.transform.position=centre+offset;camera.transform.LookAt(centre+Vector3.up*.4f);
                foreach(var p in presenters)tick.Invoke(p,null);
                ChapterOneArenaArtVisualChecks.Capture(camera,file,1280,720);
            }
            finally {camera.transform.SetPositionAndRotation(position,rotation);camera.fieldOfView=fieldOfView;foreach(var p in presenters)tick.Invoke(p,null);}
        }

        private static IEnumerator FinishRegressionDialogue(int choice)
        {
            var controller=Object.FindFirstObjectByType<DialogueController>();
            double limit=EditorApplication.timeSinceStartup+30;
            while(controller.ActiveDialogue!=null)
            {
                Require(EditorApplication.timeSinceStartup<limit,"Dialogue did not finish: "+controller.ActiveDialogue.ConversationId);
                var blockers=(System.Collections.IEnumerable)typeof(GameSaveSession).GetField("saveBlockers",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Save);
                string owners=string.Join(",",blockers.Cast<Object>().Select(o=>o==null?"destroyed":o.name+":"+o.GetType().Name));
                Require(controller.LastCommitError==null,"Dialogue commit failed: "+controller.LastCommitError+"; blockers="+owners);
                if(controller.IsWaitingForChoice)controller.SelectChoice(choice);else controller.AdvanceDialogue();
                yield return null;
            }
        }

        private static void PlaceForRegression(Vector3 point)
        {
            var body=Player.GetComponent<CharacterController>();
            body.enabled=false;Player.transform.position=point;body.enabled=true;
            Player.StopMotion();Physics.SyncTransforms();
        }

        internal static IEnumerator Flow(bool complete,bool blobFirst=false)
        {
            yield return InputChecks.Delay(.5f);yield return FinishActivity();
            Require(Object.FindFirstObjectByType<PartyRosterComponent>().ActiveCharacterIds.SequenceEqual(new[]{"kaelo","jonah"}),"Jonah did not join through the dialogue.");
            var companionVisual=Object.FindFirstObjectByType<CompanionFollower>();
            Require(companionVisual.Presenter?.AnimationProfile!=null&&companionVisual.GetComponentsInChildren<SpriteRenderer>()
                .Any(r=>r.sprite!=null&&r.sprite.name.StartsWith("jonah_")),"Jonah lost his real overworld animation profile.");
            yield return VeinsFirstGalleryPlayModeChecks.OpenFirstSeal();
            if(complete){yield return Walk(new Vector2(PatrolLayoutSaveMigration.ChestPosition.x,PatrolLayoutSaveMigration.ChestPosition.z-1));yield return Interact(ChapterOneVeinsContentBuilder.BandageReserveId,true);}
            yield return Walk(new Vector2(PatrolLayoutSaveMigration.PatrolPosition.x,PatrolLayoutSaveMigration.PatrolPosition.z));yield return FinishActivity();Require(World.IsEncounterDefeated("gf01_veins_patrol"),"Patrol bypassed.");
            yield return Walk(new Vector2(-2,-6));
            yield return SaveReload("dopo pattuglia");
            if(complete||blobFirst)
            {
                if(!blobFirst){yield return Walk(new Vector2(-19,3));yield return FinishActivity();Require(World.IsEncounterDefeated("gf01_veins_colony"),"Colony battle missing.");}
                else yield return Walk(new Vector2(0,18));
                yield return Walk(new Vector2(-24,23));yield return FinishActivity();Require(World.IsEncounterDefeated("gf01_veins_blob"),"Blob battle missing.");
                yield return Walk(new Vector2(-19,5));
                var colony=Object.FindFirstObjectByType<VeinsColonyService>();yield return Activate(colony);yield return FinishActivity();
                Require(Object.FindFirstObjectByType<QuestLogSaveComponent>().FindQuest(VeinsDungeonDialogueBuilder.QuestId)?.state==QuestSaveState.Completed,"Colony mission did not finish.");
                Require(Object.FindFirstObjectByType<PartyRosterComponent>().Members.All(m=>m.currentHealth==Object.FindFirstObjectByType<PartyRosterComponent>().GetMaximumHealth(m)),"Accepted colony recovery did not heal the actual party.");
                if(blobFirst)Require(!World.IsEncounterDefeated("gf01_veins_colony"),"Blob-first path fought slimes.");
                yield return SaveReload("colonia pacifica");
                if(blobFirst)
                {
                    Debug.Log("VEINS BLOB-FIRST VERIFIED: no slime battle, peaceful dialogue, completed quest, native healing and durable save/load.");
                    yield break;
                }
            }
            if(complete)
            {
                yield return Walk(new Vector2(12,-22));yield return Interact(ChapterOneVeinsContentBuilder.DrainId);
                yield return Walk(new Vector2(10,-22.5f));yield return Walk(new Vector2(10,-27.6f));
                yield return Walk(new Vector2(8,-27.6f));yield return Interact(ChapterOneVeinsContentBuilder.CorePickupId,true);
                yield return Walk(new Vector2(8,-27.6f));yield return Walk(new Vector2(10,-27.6f));yield return Walk(new Vector2(10,-22.5f));
                yield return Walk(new Vector2(8,-22));yield return Walk(new Vector2(8,-8));
                yield return Walk(new Vector2(19,-7));yield return Walk(new Vector2(33,-6));yield return Interact("gf01_veins_dry_chest",true);
            }
            yield return Walk(new Vector2(29.5f,8));yield return Walk(new Vector2(29.5f,12));yield return Walk(new Vector2(36.5f,12));yield return FinishActivity();
            yield return Walk(new Vector2(46,12.7f));yield return Interact(ChapterOneVeinsContentBuilder.GalleryId);
            yield return Walk(new Vector2(54,12));yield return Walk(new Vector2(54,26));yield return SaveReload("galleria quota zero");
            if(complete)
            {
                yield return Walk(new Vector2(36,26));var shortcut=Object.FindFirstObjectByType<WorldShortcutInteractable>();yield return Activate(shortcut);yield return FinishActivity();yield return Walk(new Vector2(54,26));
                Require(World.IsShortcutUnlocked(ChapterOneVeinsContentBuilder.ReturnShortcutId),"Internal shortcut did not open.");
            }
            yield return Walk(new Vector2(54,41));yield return FinishActivity();Require(World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.CheckpointId),"Checkpoint bypassed.");
            yield return Walk(new Vector2(54,48));
            yield return VeinsFinalSectorPlayModeChecks.Verify(complete);
            Debug.Log("VEINS ROUTE VERIFIED: "+(complete?"complete":blobFirst?"blob-first":"direct")+"; all mandatory commands and battles, no teleports or progress mutation.");
        }
        private static IEnumerator ReturnTail(bool complete)
        {
            if(complete)
            {
                yield return Walk(new Vector2(-19,5));Require(World.IsEncounterDefeated("gf01_veins_blob"),"Return reset colony.");
                yield return Walk(new Vector2(-38,-44));yield return Walk(new Vector2(8,-22.2f));
                yield return Walk(new Vector2(10,-22.2f));yield return Walk(new Vector2(10,-27.6f));yield return Walk(new Vector2(8,-27.6f));
                yield return Walk(new Vector2(10,-27.6f));yield return Walk(new Vector2(10,-22.2f));
                yield return Walk(new Vector2(33,-6));yield return Walk(new Vector2(73.5f,48));
            }
            yield return Walk(new Vector2(-30,92));yield return Walk(new Vector2(-38,92));yield return Walk(new Vector2(-38,104));
            Require(!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared),"Exit triggered before the threshold.");
            yield return CrossThreshold();
            Debug.Log("VEINS RETURN/EXIT VERIFIED: unlocked branches and entry remain reachable; final threshold, panorama, logo and unique reward saved.");
        }
        internal static IEnumerator CrossThreshold()
        {
            var previous=Save;
            double limit=EditorApplication.timeSinceStartup+15;
            while(!LoadingScreen.IsLoading&&Save==previous)
            {
                Require(EditorApplication.timeSinceStartup<limit,"The physical exit threshold did not start travel.");
                InputChecks.MoveTowards(Player,new Vector3(-38,-3,107));yield return null;
            }
            InputChecks.StopMovement();
            yield return InputChecks.Wait(()=>!LoadingScreen.IsLoading&&Save!=previous&&GameSaveSession.IsGameplayReady,"Exit did not restore the exterior arrival.",30);
            yield return FinishActivity();
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared),"Exit flag missing.");
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown),"Panorama/logo did not complete.");
            Require(Save.HasCommittedEffect("story.complete."+ChapterOneContentBuilder.VeinsExitSequenceId),"Exit reward has no durable receipt.");
            Require(Player.transform.position.y>-3.4f&&Player.transform.position.z>87,"Exterior arrival is not on the translated ground.");
            yield return SaveReload("soglia esterna, panorama e premio unico");
        }
        internal static IEnumerator Interact(string id,bool pickup=false)
        {
            yield return FinishActivity();
            IInteractable action=pickup?(IInteractable)Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None).Single(p=>p.PickupId==id):
                Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==id.ToLowerInvariant());
            Require(Vector3.Distance(Player.transform.position,action.InteractionTransform.position)<2.7f,"Too far from actual interaction: "+id);
            yield return Activate(action);yield return FinishActivity();
            if(pickup&&!((WorldPickupInteractable)action).IsCollected){yield return Activate(action);yield return FinishActivity();}
            if(pickup)Require(((WorldPickupInteractable)action).IsCollected,"Chest did not record collection: "+id);
            if(!pickup)Require(((ContextualWorldInteractable)action).IsCompleted,"Interaction did not complete: "+id);
        }
        internal static IEnumerator Activate(IInteractable action)
        {
            var interaction=Player.GetComponent<PlayerInteraction>();
            double limit=EditorApplication.timeSinceStartup+4;
            while(true)
            {
                InputChecks.StopMovement();yield return InputChecks.Delay(.2f);
                if(ReferenceEquals(interaction.RefreshTarget(),action))break;
                Require(EditorApplication.timeSinceStartup<limit,"Actual interaction cannot target "+((Component)action).name+
                    "; selected="+(interaction.CurrentTarget as Component)?.name+"; available="+action.CanInteract(Player.gameObject)+
                    "; player="+Player.transform.position+"; facing="+Player.transform.forward+"; target="+action.InteractionTransform.position+
                    "; input="+PlayerInputReader.CanReadGameplayInput);
                InputChecks.MoveTowards(Player,action.InteractionTransform.position);yield return InputChecks.Delay(.06f);
            }
            InputChecks.StopMovement();yield return null;
            yield return InputChecks.Interact(((Component)action).name);
        }
        internal static IEnumerator FinishActivity()
        {
            double limit=EditorApplication.timeSinceStartup+300;
            int idle=0;
            while(idle<5)
            {
                Require(EditorApplication.timeSinceStartup<limit,"Activity never returned control.");
                var dialogue=Object.FindFirstObjectByType<DialogueController>();
                if(dialogue.ActiveDialogue!=null)
                {
                    idle=0;
                    if(dialogue.IsWaitingForChoice)dialogue.SelectChoice(0);else dialogue.AdvanceDialogue();
                    yield return InputChecks.Delay(.08f);continue;
                }
                if(CombatController.IsCombatActive)
                {
                    idle=0;
                    yield return VeinsClosurePlayModeChecks.AssertCombatMusic();
                    if(!capturedBattle)
                    {
                        var combat=Object.FindFirstObjectByType<CombatController>();
                        yield return InputChecks.Wait(()=>combat.CurrentSelectionMode=="Commands"&&!combat.View.presentationPlayer.IsOpening,"Battle did not open for visual capture.",15);
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/VeinsDungeon/Screenshots/CombattimentoHUD.png",1920,1080);
                        capturedBattle=true;
                    }
                    yield return ChapterOneIntegralPlayModeChecks.Battle(false);continue;
                }
                if(NarrativeSlideshowController.IsPlaying)
                {idle=0;Object.FindFirstObjectByType<NarrativeSlideshowController>().Advance();yield return InputChecks.Delay(.1f);continue;}
                if(PlayerInputReader.CanReadGameplayInput&&DialogueController.CanStartFromInteraction)idle++;else idle=0;
                yield return InputChecks.Delay(.06f);
            }
            yield return VeinsClosurePlayModeChecks.AssertExplorationMusic();
        }
        internal static IEnumerator Walk(Vector2 destination)
        {
            yield return FinishActivity();var goal=new Vector2Int(Mathf.FloorToInt(destination.x),Mathf.FloorToInt(destination.y));
            var from=new Vector2Int(Mathf.FloorToInt(Player.transform.position.x),Mathf.FloorToInt(Player.transform.position.z));
            Debug.Log("VEINS WALK: "+from+" -> "+goal);
            var path=FindPath(from,goal);if(path==null)DiagnoseFirstDescent();Require(path!=null,"No collision-safe path to "+goal+" from "+from);
            foreach(var p in path.Skip(1))
            {
                Vector3 target=new Vector3(p.x+.5f,0,p.y+.5f);double limit=EditorApplication.timeSinceStartup+8;
                while(Vector2.Distance(new Vector2(Player.transform.position.x,Player.transform.position.z),new Vector2(target.x,target.z))>.32f)
                {
                    if(EditorApplication.timeSinceStartup>=limit)
                    {
                        var near=Physics.OverlapCapsule(Player.transform.position+Vector3.up*.4f,Player.transform.position+Vector3.up*1.55f,.5f,~0,QueryTriggerInteraction.Ignore);
                        throw new InvalidOperationException("Movement blocked at "+Player.transform.position+" toward "+target+
                            "; input="+Player.GetComponent<PlayerInputReader>().Move+"; ready="+PlayerInputReader.CanReadGameplayInput+
                            "; scale="+Time.timeScale+"; camera="+Camera.main.transform.position+"; contacts="+string.Join(",",near.Select(c=>c.name)));
                    }
                    if(DialogueController.IsDialogueActive||CombatController.IsCombatActive)
                    {InputChecks.StopMovement();yield return FinishActivity();limit=EditorApplication.timeSinceStartup+8;}
                    VeinsCameraMotionProbe.SampleFrame(Player);InputChecks.MoveTowards(Player,target,true);yield return null;
                    Require(Player.transform.position.y>-5,"Player fell below the dungeon.");
                }
            }
            InputChecks.StopMovement();yield return null;
        }
        private static List<Vector2Int> FindPath(Vector2Int start,Vector2Int goal)
        {
            if(Clear(goal))return FindExactPath(start,goal);
            for(int radius=1;radius<=2;radius++)
                foreach(var candidate in Enumerable.Range(-radius,radius*2+1).SelectMany(x=>Enumerable.Range(-radius,radius*2+1)
                    .Select(z=>goal+new Vector2Int(x,z))).Where(Clear).OrderBy(p=>(p-goal).sqrMagnitude))
                {var path=FindExactPath(start,candidate);if(path!=null)return path;}
            return null;
        }
        private static bool Clear(Vector2Int p)
        {
            if(!VeinsChannelBuilder.GroundAt(p.x+.5f,p.y+.5f,out float h))return false;
            var foot=new Vector3(p.x+.5f,h,p.y+.5f);
            return !Physics.OverlapCapsule(foot+Vector3.up*.4f,foot+Vector3.up*1.55f,.27f,~0,QueryTriggerInteraction.Ignore)
                .Any(c=>!c.transform.IsChildOf(Player.transform)&&c.GetComponentInParent<CompanionFollower>()==null&&c.GetComponentInParent<WorldEncounterActor>()==null);
        }
        private static void DiagnoseFirstDescent()
        {
            bool Ignore(Collider c)=>c.transform.IsChildOf(Player.transform)||c.GetComponentInParent<CompanionFollower>()!=null||c.GetComponentInParent<WorldEncounterActor>()!=null;
            string Name(Collider c)=>c.name+"/"+c.transform.parent?.name+"/"+c.transform.parent?.parent?.name;
            for(int x=-17;x<=-14;x++)for(int z=-28;z<=-22;z++)
            {
                if(!VeinsChannelBuilder.GroundAt(x+.5f,z+.5f,out float h))continue;
                var p=new Vector3(x+.5f,h,z+.5f);
                var overlaps=Physics.OverlapCapsule(p+Vector3.up*.4f,p+Vector3.up*1.55f,.27f,~0,QueryTriggerInteraction.Ignore).Where(c=>!Ignore(c)).Select(Name);
                var casts=Physics.CapsuleCastAll(p+Vector3.up*.4f,p+Vector3.up*1.55f,.29f,Vector3.back,1,~0,QueryTriggerInteraction.Ignore).Where(v=>!Ignore(v.collider)&&v.normal.y<.65f).Select(v=>Name(v.collider)+" n="+v.normal+" d="+v.distance);
                var floor=Physics.RaycastAll(p+Vector3.up*.5f,Vector3.down,1,~0,QueryTriggerInteraction.Ignore).Where(v=>!Ignore(v.collider)).Select(v=>Name(v.collider)+" y="+v.point.y+" n="+v.normal);
                Debug.Log("DESCENT CELL: "+p+" overlap="+string.Join(";",overlaps)+" south="+string.Join(";",casts)+" ground="+string.Join(";",floor));
            }
        }
        private static List<Vector2Int> FindExactPath(Vector2Int start,Vector2Int goal)
        {
            Physics.SyncTransforms();var parents=new Dictionary<Vector2Int,Vector2Int>{{start,start}};var queue=new Queue<Vector2Int>();queue.Enqueue(start);
            while(queue.Count>0)
            {
                var p=queue.Dequeue();if(p==goal){var path=new List<Vector2Int>{p};while(p!=start){p=parents[p];path.Add(p);}path.Reverse();return path;}
                VeinsChannelBuilder.GroundAt(p.x+.5f,p.y+.5f,out float y);
                foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
                {
                    var q=p+d;if(parents.ContainsKey(q)||!VeinsChannelBuilder.GroundAt(q.x+.5f,q.y+.5f,out float h)||Mathf.Abs(h-y)>.51f)continue;
                    Vector3 foot=new Vector3(q.x+.5f,h,q.y+.5f);
                    bool blocked=Physics.OverlapCapsule(foot+Vector3.up*.4f,foot+Vector3.up*1.55f,.27f,~0,QueryTriggerInteraction.Ignore)
                        .Any(c=>!c.transform.IsChildOf(Player.transform)&&c.GetComponentInParent<CompanionFollower>()==null&&c.GetComponentInParent<WorldEncounterActor>()==null);
                    if(blocked)continue;
                    // At a pushed edge, the occupied grid cell's centre may lie inside the blocker.
                    var origin=p==start?Player.transform.position:new Vector3(p.x+.5f,y,p.y+.5f);
                    var direction=foot-origin;
                    if(Physics.CapsuleCastAll(origin+Vector3.up*.4f,origin+Vector3.up*1.55f,.29f,direction.normalized,direction.magnitude,
                        ~0,QueryTriggerInteraction.Ignore).Any(hit=>hit.normal.y<.65f&&!hit.collider.transform.IsChildOf(Player.transform)&&
                            hit.collider.GetComponentInParent<CompanionFollower>()==null&&hit.collider.GetComponentInParent<WorldEncounterActor>()==null))continue;
                    parents.Add(q,p);queue.Enqueue(q);
                }
            }
            return null;
        }
        private static IEnumerator SaveReload(string label)
        {
            yield return FinishActivity();Require(Save.SaveNow(),"Save failed: "+label);var before=GameSaveManager.Load(Save.ActiveSlotIndex);var old=Save;
            Directory.CreateDirectory("Library/VeinsDungeon");File.WriteAllText("Library/VeinsDungeon/Progress.save.json",JsonUtility.ToJson(before,true));
            LoadingScreen.LoadScene(before.sceneName);yield return null;
            yield return InputChecks.Wait(()=>!LoadingScreen.IsLoading&&Save!=old&&GameSaveSession.IsGameplayReady,"Reload failed: "+label,30);
            yield return FinishActivity();var after=Save.CaptureCurrentStateSnapshot();
            Require(JsonUtility.ToJson(after.party)==JsonUtility.ToJson(before.party)&&after.bronze==before.bronze,"Reload changed party/currency: "+label+
                "; before="+JsonUtility.ToJson(before.party)+"/"+before.bronze+"; after="+JsonUtility.ToJson(after.party)+"/"+after.bronze);
            Require(after.inventory.Select(e=>JsonUtility.ToJson(e)).SequenceEqual(before.inventory.Select(e=>JsonUtility.ToJson(e)))&&
                after.quests.Select(e=>JsonUtility.ToJson(e)).SequenceEqual(before.quests.Select(e=>JsonUtility.ToJson(e))),"Reload changed inventory/quests: "+label);
            Require(before.customData.All(e=>ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e,after.customData.Find(v=>v.key==e.key))),"Reload changed progression: "+label);
            Require(Vector3.Distance(before.player.position.ToVector3(),Player.transform.position)<.4f,"Reload displaced player: "+label);Debug.Log("VEINS SAVE/LOAD VERIFIED: "+label);
        }
        private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
