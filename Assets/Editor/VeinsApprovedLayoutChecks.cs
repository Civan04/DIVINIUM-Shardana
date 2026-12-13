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
using DiviniumShardana.Settings;
using DiviniumShardana.Audio;
using DiviniumShardana.Mapping;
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
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;
using InputKey=UnityEngine.InputSystem.Key;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static partial class VeinsApprovedLayoutChecks
    {
        private const string Key="divinium.approved.veins.check";
        private static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();
        private static readonly FieldInfo Storage=typeof(GameSaveManager).GetField("storageOverride",BindingFlags.Static|BindingFlags.NonPublic);
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static bool started;
        private static double deadline;
        private static int groundSamples;
        static VeinsApprovedLayoutChecks()
        {
            EditorApplication.playModeStateChanged+=Changed;
            Application.logMessageReceived+=(message,trace,type)=>{
                if(type==LogType.Exception&&trace.Contains("UnityEditor.Search.SearchDatabase")&&SessionState.GetBool(Key,false))
                    SessionState.SetBool(Key+"indexingError",true);
            };
        }
        private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        private static Vector3 At(float x,float y)=>VeinsApprovedLayoutBuilder.At(x,y);

        public static void Run()
        {
            RunStage(0);
        }
        public static void RunFromPatrol()=>RunStage(1);
        public static void RunFromCheckpoint()=>RunStage(2);
        public static void RunFromNode()=>RunStage(3);
        public static void RunFromDam()=>RunStage(4);
        public static void RunFromColony()=>RunStage(11);
        public static void RunFromBranches()=>RunStage(12);
        public static void RunRightAlternative()=>RunStage(21);
        public static void RunBlobFirst()=>RunStage(22);
        public static void CaptureRefinedRooms()=>RunStage(23);
        public static void RunLegacyCorners()=>RunStage(24);
        public static void CaptureDawnAndCollectors()=>RunStage(25);
        public static void CaptureAmbientDetails()=>RunStage(26);
        public static void CaptureConsoleRefinement()=>RunStage(27);
        public static void RunOpeningConsoleCheck()=>RunStage(28);
        public static void RunAbilityLifecycleCheck()=>RunStage(29);
        public static void RunArenaMapReview()=>RunStage(31);
        public static void CapturePlaythroughReviewViews()=>RunStage(32);
        public static void RunTextMapReview()=>RunStage(34);
        public static void RunUvEnglishReview()=>RunStage(35);
        public static void RunFinalPolishReview()=>RunStage(36);
        public static void RunClosurePresentationReview()=>RunStage(37);
        public static void RunWaterFinishingReview()=>RunStage(38);
        public static void RunFunctionalCheckpointDefeat()=>RunStage(39);
        public static void RunFunctionalSaveDefeat()=>RunStage(40);
        public static void RunFunctionalLegacyCheckpoint()=>RunStage(42);
        private static void RunStage(int stage)
        {try{StartRun(stage);}catch(Exception error){SessionState.SetBool(Key,false);Debug.LogException(error);EditorApplication.Exit(1);}}
        private static void StartRun(int stage)
        {
            Require((Application.isBatchMode||Environment.GetCommandLineArgs().Contains("-ability-real-frame"))&&Application.companyName=="Divinium Save Verification","Use the isolated verification project.");
            SessionState.SetBool(Key,true);SessionState.EraseString(Key+"error");
            SessionState.SetBool(Key+"indexingError",false);
            SessionState.SetInt(Key+"stage",stage);
            string directory=Path.Combine(Path.GetTempPath(),"divinium-approved-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);SessionState.SetString(Key+"directory",directory);
            Storage.SetValue(null,new GameSaveStorage(directory));GameSaveManager.ActiveSlotIndex=0;
            var names=new[]{"","AfterPatrol","AfterCheckpoint","AfterNode","AfterDam"};
            var data=stage==31?GameSaveManager.CreateNewGame(0,"Chapter01_Arena","Arena della Concordia"):stage==0||stage==28?GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene di Atlantide"):JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/"+(stage==42?"AfterMimic.checkpoint":stage==39||stage==40?"BeforeMimic":stage==11?"AfterColony":stage==12?"AfterBranches":stage==21||stage==24||stage==29?"AfterCheckpoint":stage==25?"AfterDam":stage==22||stage==23||stage==26||stage==27||stage==32||stage>=34?"AfterPatrol":names[stage])+".json"));
            if(stage==0||stage==28){data.unlockedFlags.Add(GameProgressFlags.PactActive);SceneArrivalCoordinator.SetPendingArrival(data,"veins_entry");}
            if(stage==42){
                // Reproduce only the old coordinate bug using this run's actual pre-battle checkpoint.
                data.player.position=data.checkpoint.position=new SerializableVector3(new Vector3(66.5f,-4.47f,8.1f));
            }
            Require(GameSaveManager.Save(data),"Cannot create isolated post-Ordalia fixture.");
            if(stage==39||stage==40)
                File.Copy("Library/ApprovedVeinsChecks/BeforeMimic.checkpoint.json",GameSaveManager.GetCheckpointSlotPath(0),true);
            EditorSceneManager.OpenScene(stage==31?ChapterOneArenaArtBuilder.ScenePath:VeinsDungeonBuilder.ScenePath);if(stage!=31)AuditGeometry();
            var settings=new SerializedObject(Save);settings.FindProperty("autoSaveOnPause").boolValue=false;settings.FindProperty("autoSaveOnQuit").boolValue=false;settings.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetStorage(){if(SessionState.GetBool(Key,false)){Storage.SetValue(null,new GameSaveStorage(SessionState.GetString(Key+"directory","")));GameSaveManager.ActiveSlotIndex=0;}}

        internal static void AuditGeometry()
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();Physics.SyncTransforms();groundSamples=0;
            var errors=new List<string>();
            foreach(var tile in layout.ground.Where((t,i)=>string.IsNullOrEmpty(t.water)&&i%12==0)){
                var p=At(tile.x+tile.width/2,tile.y+tile.height/2);
                bool found=Physics.RaycastAll(p+Vector3.up*.45f,Vector3.down,1.1f,~0,QueryTriggerInteraction.Ignore)
                    .Any(h=>h.collider is MeshCollider&&h.normal.y>.4f&&Mathf.Abs(h.point.y-p.y)<.35f);
                if(!found&&errors.Count<20)errors.Add(tile.x+","+tile.y+" at "+p);groundSamples++;
            }
            Require(errors.Count==0,"Missing/uneven native dry ground: "+string.Join("; ",errors));
            int roofs=0,walls=0;errors.Clear();
            var indexed=new HashSet<string>(layout.ground.Select(t=>Mathf.RoundToInt(t.x*4)+","+Mathf.RoundToInt(t.y*4)));
            foreach(var tile in layout.ground.Where((t,i)=>i%16==0)){
                var point=At(tile.x+tile.width/2,tile.y+tile.height/2)+Vector3.up*1.65f;
                if(!Physics.RaycastAll(point,Vector3.up,12,~0,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&Vector3.Dot(h.normal,Vector3.down)>.001f)&&errors.Count<12)errors.Add("Roof "+tile.x+","+tile.y);roofs++;
                var above=At(tile.x+tile.width/2,tile.y+tile.height/2)+Vector3.up*16;
                float ground=string.IsNullOrEmpty(tile.water)?tile.floor:tile.bed;
                if(!Physics.RaycastAll(above,Vector3.down,16,~0,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&h.normal.y>.001f&&h.point.y>ground+3.3f)&&errors.Count<12)errors.Add("Outer roof "+tile.x+","+tile.y);
            }
            foreach(var tile in layout.ground){int i=Mathf.RoundToInt(tile.x*4),j=Mathf.RoundToInt(tile.y*4);foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left}){
                if(indexed.Contains((i+step.x)+","+(j+step.y)))continue;if(tile.y<14.1f&&step.y<0)continue;
                var direction=new Vector3(step.x,0,-step.y);var point=At(tile.x+.125f,tile.y+.125f)+Vector3.up*1.65f;
                if(!Physics.RaycastAll(point,direction,.22f,~0,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&Vector3.Dot(h.normal,-direction)>.7f)&&errors.Count<12)errors.Add("Wall "+tile.x+","+tile.y+" "+step);walls++;
            }}
            Require(errors.Count==0,"Open/reversed native envelope: "+string.Join("; ",errors));
            var art=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.LayoutName);
            foreach(var edge in art.GetComponentsInChildren<Collider>(true).Where(c=>c.name.StartsWith("Bordo sicuro")))Require(edge.gameObject.layer==LayerMask.NameToLayer("Ignore Raycast"),"Invisible safety edge obstructs the camera: "+edge.name);
            foreach(var renderer in art.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.name.StartsWith("Acqua")&&r.GetComponentInParent<WorldFlamePresentation>()==null))foreach(var material in renderer.sharedMaterials)
                Require(material!=null&&material.shader!=null&&material.renderQueue<3000&&(!material.HasProperty("_Surface")||material.GetFloat("_Surface")==0),"Unexpected transparent architectural material: "+renderer.name);
            Require(layout.plan.rooms.Where(r=>new[]{"A","B","B1","M"}.Contains(r.id)).All(r=>r.box[2]==8&&r.box[3]==8),"Small rooms must be square.");
            Require(layout.plan.rooms.Where(r=>new[]{"E","F","G","H"}.Contains(r.id)).All(r=>r.box[2]==14&&r.box[3]==14),"Branch rooms differ in size.");
            Require(Object.FindObjectsByType<WorldStoryThreshold>(FindObjectsInactive.Include,FindObjectsSortMode.None).Count(t=>t.name.StartsWith("Bocca R"))==3,"Three R exits required.");
            Require(Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).GroupBy(a=>a.WorldEncounterId).All(g=>g.Count()==1),"Duplicate encounter owner.");
            Require(Object.FindObjectsByType<CompanionSupportInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==5,"Expected independent B and four O supports.");
            Require(Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None).All(t=>t.Dialogue!=null),"Missing dialogue reference.");
            Debug.Log("APPROVED GEOMETRY PASS: "+groundSamples+" ground, "+roofs+" interior/exterior roof pairs and "+walls+" wall rays; inward/outward normals, opaque architectural materials, square families, unique encounters, 5 support states and 3 exits.");
            VeinsSurfaceLightingChecks.AuditCurrentScene();
        }

        private static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){started=false;deadline=EditorApplication.timeSinceStartup+2400;stack.Clear();EditorApplication.update+=Tick;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.update-=Tick;Storage.SetValue(null,null);
            string directory=SessionState.GetString(Key+"directory","");if(directory.Contains("divinium-approved-")&&Directory.Exists(directory))Directory.Delete(directory,true);
            string error=SessionState.GetString(Key+"error","");SessionState.SetBool(Key,false);
            Debug.Log(error==""?"APPROVED VEINS PLAY MODE PASSED":"APPROVED VEINS PLAY MODE FAILED: "+error);EditorApplication.Exit(error==""?0:1);
        }

        private static void Tick()
        {
            try{
                if(SessionState.GetBool(Key+"indexingError",false))
                {
                    SessionState.SetBool(Key+"indexingError",false);
                    if(EditorApplication.isPaused){Debug.Log("Resuming isolated Play Mode after Unity's SearchDatabase indexing exception.");EditorApplication.isPaused=false;}
                }
                Require(EditorApplication.timeSinceStartup<deadline,"Approved route timed out.");
                if(!started){if(Save?.IsReady!=true)return;started=true;VeinsApprovedLayoutBuilder.ReadLayout();LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("it");stack.Push(Input.WithInput(Flow()));}
                if(stack.Count>0){var t=stack.Peek();if(!t.MoveNext()){(stack.Pop() as IDisposable)?.Dispose();}else if(t.Current is IEnumerator nested)stack.Push(nested);return;}
            }catch(Exception e){SessionState.SetString(Key+"error",e+"; player="+Player?.transform.position);while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();}
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Flow()
        {
            var runtimeSettings=GameSettingsStore.Load();runtimeSettings.muteAudioWhenUnfocused=false;runtimeSettings.masterVolume=0;GameSettingsStore.Save(runtimeSettings);
            Directory.CreateDirectory("Library/ApprovedVeinsChecks");
            int requestedStage=SessionState.GetInt(Key+"stage",0);bool skipColony=requestedStage==11||requestedStage==12;int stage=skipColony?1:requestedStage==21?2:requestedStage==28?0:requestedStage;
            if(requestedStage==23){yield return CaptureRooms();yield break;}
            if(requestedStage==24){yield return LegacyCorners();yield break;}
            if(requestedStage==25){yield return CaptureLighting();yield break;}
            if(requestedStage==26){yield return CaptureRooms();yield return Frame(28.5f,127.5f);yield return Shot("Details_B");yield return Frame(49,150);yield return Shot("Details_B1");yield break;}
            if(requestedStage==27){yield return CaptureConsoleRefinementViews();yield break;}
            if(requestedStage==29){yield return VerifyAbilityLifecycle();yield break;}
            if(requestedStage==31){yield return ReviewArenaMap();yield break;}
            if(requestedStage==32){yield return CapturePlaythroughViews();yield break;}
            if(requestedStage==34){yield return ReviewTextAndMouths();yield break;}
            if(requestedStage==35){yield return ReviewUvAndEnglish();yield break;}
            if(requestedStage==36){yield return ReviewFinalPolish();yield break;}
            if(requestedStage==37){yield return ReviewClosurePresentation();yield break;}
            if(requestedStage==38){yield return ReviewWaterFinishing();yield break;}
            if(requestedStage==39||requestedStage==40){yield return FunctionalDefeat(requestedStage==39);yield break;}
            if(requestedStage==42){yield return FunctionalLegacyCheckpoint();yield break;}
            if(requestedStage==22){
                yield return Walk(68,126);yield return Walk(80.5f,126);yield return Walk(80.5f,116.5f);yield return Walk(98,116.5f);yield return Walk(98,119);
                Require(World.IsEncounterDefeated("gf01_veins_blob")&&!World.IsEncounterDefeated("gf01_veins_colony"),"Blob-first path incorrectly forced the colony battle.");
                yield return Walk(98,111.5f);yield return Walk(63.5f,111.5f);yield return Walk(63.5f,108.5f);yield return Walk(52.5f,108.5f);yield return Walk(52.5f,114.5f);
                var healer=Object.FindFirstObjectByType<VeinsColonyService>();Require(healer.CanInteract(Player.gameObject),"Blob-first recovery is unavailable.");yield return FunctionalColonyService(healer);yield return Shot("E_Blob_Prima");
                Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance>3,"A peaceful NPC still compresses the colony camera.");
                Require(!World.IsEncounterDefeated("gf01_veins_colony"),"Peaceful recovery incorrectly granted the colony battle.");
                Debug.Log("APPROVED BLOB FIRST PASS: F before E, no forced slime battle, peaceful recovery and camera unobstructed by NPC colliders.");yield break;
            }
            if(stage==0){
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"Missing Jonah arrival",30);yield return FinishDialogue();
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Arrival did not release gameplay.");
            Require(Object.FindFirstObjectByType<CompanionFollower>().IsAvailable,"Jonah was not recruited.");
            yield return VerifyWheelInputs();
            yield return Shot("01_Arrivo");
            yield return Walk(9,178);yield return Walk(11.2f,178);yield return Walk(11.2f,104);yield return Walk(16.5f,104);yield return Walk(16.5f,135.5f);
            var footsteps=Object.FindObjectsByType<WorldFootstepAudio>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            Require(footsteps.Where(f=>f.GetComponentInParent<CompanionFollower>()!=null).All(f=>f.StepsPlayed==0),"Following companions must remain silent.");
            Require(Player.GetComponentInChildren<WorldFootstepAudio>().StepsPlayed>0,"Kaelo did not produce footsteps while walking.");
            Debug.Log("VEINS FOOTSTEPS PASS: Kaelo steps played; following companions silent.");
            yield return Walk(23,135.5f);yield return Walk(28.5f,135.5f);
            yield return Ability(0);Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId),"Vista did not reveal B.");
            yield return Ability(1);yield return Walk(28.5f,126);yield return Walk(28.5f,125);yield return Action(ChapterOneVeinsContentBuilder.FirstBattitoId);
            Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId),"First gate did not open.");
            if(requestedStage==28){
                Require(Save.SaveNow(),"Cannot persist the centered B console.");var data=GameSaveManager.Load(Save.ActiveSlotIndex);yield return Input.Restore(data);yield return Input.Delay(.5f);yield return Settle();
                Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId),"B console completion was lost on reload.");yield return Shot("Centered_B");
                yield return Walk(28.5f,135.5f);Debug.Log("CENTERED B ROUTE PASS: natural recruitment, Vista/Sostenere, normal console targeting/interaction, gate and save/load, unobstructed return.");yield break;
            }
            yield return Walk(28.5f,135.5f);yield return Walk(40,135.5f);yield return Shot("02_C");
            yield return Walk(49,135.5f);yield return Walk(49,141);yield return Walk(49,151.8f);yield return Pickup(ChapterOneVeinsContentBuilder.BandageReserveId);
            yield return Walk(49,141);yield return Walk(55,141);yield return Walk(60,141);yield return Walk(68,141);yield return Shot("03_D");
            Require(World.IsEncounterDefeated("gf01_veins_patrol"),"Shared C patrol was not completed.");
            Snapshot("AfterPatrol");}
            if(stage<2){
            if(!skipColony){
            yield return Walk(68,126);yield return Walk(75.5f,126);yield return Walk(75.5f,116.5f);yield return Walk(63.5f,116.5f);yield return Walk(63.5f,119.5f);yield return Walk(52.5f,119.5f);yield return Walk(52.5f,114.5f);yield return Shot("04_E");
            yield return Walk(52.5f,108.5f);yield return Walk(63.5f,108.5f);yield return Walk(63.5f,111.5f);yield return Walk(88,111.5f);yield return Walk(98,111.5f);yield return Walk(98,116.5f);yield return Walk(98,119);yield return Shot("05_F");
            yield return Walk(98,111.5f);yield return Walk(63.5f,111.5f);yield return Walk(63.5f,108.5f);yield return Walk(52.5f,108.5f);yield return Walk(52.5f,114.5f);
            var colony=Object.FindFirstObjectByType<VeinsColonyService>();Require(colony.CanInteract(Player.gameObject),"Colony recovery did not unlock after the blob.");colony.Interact(Player.gameObject);yield return Settle();
            yield return Walk(52.5f,119.5f);yield return Walk(63.5f,119.5f);yield return Walk(63.5f,116.5f);yield return Walk(75.5f,116.5f);yield return Walk(75.5f,126);Snapshot("AfterColony");}
            if(requestedStage!=12){yield return Walk(89,126);yield return Walk(89,149.5f);yield return Walk(80.5f,149.5f);yield return Walk(80.5f,159.5f);yield return Walk(92.5f,159.5f);yield return Walk(92.5f,157);
            yield return Ability(0);yield return Action(ChapterOneVeinsContentBuilder.DrainId);yield return Shot("G_Drenato");
            yield return Walk(95,156.5f);yield return Walk(95,162.5f);yield return Walk(98,163);yield return Pickup(ChapterOneVeinsContentBuilder.CorePickupId);yield return Walk(95,162.5f);yield return Walk(95,156.5f);yield return Walk(103.5f,156.5f);yield return Walk(103.5f,167.5f);yield return Walk(92.5f,167.5f);yield return Walk(92.5f,164.5f);yield return Walk(68,164.5f);yield return Walk(53,162);yield return Shot("H_Deposito");
            var chest=Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None).Single(p=>p.PickupId!=ChapterOneVeinsContentBuilder.BandageReserveId&&p.PickupId!=ChapterOneVeinsContentBuilder.CorePickupId);yield return Pickup(chest.PickupId);
            yield return Walk(63.5f,159.5f);yield return Walk(75.5f,159.5f);yield return Walk(75.5f,149.5f);yield return Walk(89,149.5f);yield return Walk(89,135.5f);Snapshot("AfterBranches");}
            yield return Walk(102,135.5f);yield return Shot("06_I");yield return Walk(102,133.5f);yield return Walk(122.5f,133.5f);yield return Walk(122.5f,135.5f);yield return Walk(129.5f,135.5f);yield return Walk(129.5f,132);yield return Action(ChapterOneVeinsContentBuilder.GalleryId);
            yield return Walk(129.5f,102.5f);yield return Walk(119,102.5f);yield return Walk(112,103);yield return Shot("07_L");
            yield return Walk(103,100);yield return Walk(81,100);yield return Walk(78,106);yield return Action(ChapterOneVeinsContentBuilder.ReturnShortcutId);yield return Walk(78,112);yield return Walk(78,106);yield return Walk(78,100);yield return Walk(103,100);
            yield return Walk(109.5f,100);yield return Walk(109.5f,90);yield return Walk(112,90);yield return Shot("08_N");
            Snapshot("AfterCheckpoint");}
            if(stage<=2&&requestedStage!=21&&!World.IsEncounterDefeated("gf01_veins_maintenance_elite")){
            yield return Walk(109.5f,90);yield return Walk(109.5f,103);yield return Walk(112,103);yield return Walk(112,108);yield return Walk(112,114.5f);yield return Shot("M_Baule");
            var mimic=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a=>a.WorldEncounterId=="gf01_veins_maintenance_elite");Require(mimic.CanInteract(Player.gameObject),"Mimic unavailable after the checkpoint.");mimic.Interact(Player.gameObject);yield return Settle();
            Require(World.IsEncounterDefeated("gf01_veins_maintenance_elite"),"Mimic encounter did not complete.");yield return Walk(112,108);yield return Walk(112,103);yield return Walk(109.5f,103);yield return Walk(109.5f,90);yield return Walk(112,90);
            Snapshot("AfterCheckpoint");}
            if(stage<3){
            yield return Shot("N_Ingresso");
            yield return Ability(0);
            if(requestedStage==21){yield return Walk(124.8f,90);yield return Ability(1);yield return Walk(130,90);yield return Walk(130,62);yield return Walk(127.2f,62);yield return Ability(1);yield return Walk(120,62);}
            else{yield return Walk(99.2f,90);yield return Ability(1);yield return Walk(94,90);yield return Walk(94,62);yield return Walk(96.8f,62);yield return Ability(1);yield return Walk(104,62);}
            yield return Walk(118,62);yield return Action(ChapterOneVeinsContentBuilder.NodeId);
            if(requestedStage==21){Require(!World.IsInteractionCompleted(FinalVeinsLayoutSaveMigration.EntrySupportId)&&!World.IsInteractionCompleted(FinalVeinsLayoutSaveMigration.ExitSupportId),"The right alternative incorrectly completed the left supports.");Debug.Log("APPROVED RIGHT O PASS: independent support pair, shared wall command, left route untouched.");yield break;}
            Snapshot("AfterNode");}
            if(stage<4){
            yield return Walk(114.5f,62);yield return Walk(114.5f,50);yield return Walk(114.5f,43);yield return Shot("09_Q");yield return Walk(112,41);yield return Action(ChapterOneVeinsContentBuilder.DamId);
            Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId),"Q did not drain the network.");
            yield return Shot("10_Q_Scala");
            Snapshot("AfterDam");}
            Require(Save.SaveNow(),"Cannot persist approved layout.");var snapshot=GameSaveManager.Load(Save.ActiveSlotIndex);Require(snapshot.customData.Any(v=>v.key==ApprovedVeinsLayoutSaveMigration.VersionKey&&v.value=="9"),"Missing layout version.");
            string expectedParty=null;
            foreach(float outlet in new[]{104f,112,120}){
                yield return Input.Restore(snapshot);yield return Input.Delay(1);Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId),"Drain lost on restore.");
                yield return WalkStair(114.5f,41);yield return WalkStair(114.5f,38.6f);yield return WalkStair(112,38.6f);yield return WalkStair(112,37.5f);yield return WalkStair(111.1f,37.4f);
                yield return WalkStair(111.1f,33.95f);yield return WalkStair(112.9f,33.95f);yield return WalkStair(112.9f,37.45f);yield return WalkStair(111.1f,37.45f);
                yield return WalkStair(111.1f,33.95f);yield return WalkStair(112.9f,33.95f);
                Require(Player.transform.position.y< -7.9f&&Player.transform.position.y> -8.3f,"The compact switchback skipped a flight.");
                if(outlet==104){Require(Save.SaveNow(),"Cannot save on the compact stair.");var mid=GameSaveManager.Load(Save.ActiveSlotIndex);var position=Player.transform.position;yield return Input.Restore(mid);yield return Settle();Require(Vector3.Distance(Player.transform.position,position)<.3f,"Restore placed the player on an overlapping upper flight.");}
                yield return WalkStair(112.9f,37.45f);yield return WalkStair(114,37.45f);yield return Walk(114.5f,24);yield return Walk(outlet,24);yield return Exit(outlet);yield return FinishExterior();
                var result=GameSaveManager.Load(Save.ActiveSlotIndex);string party=JsonUtility.ToJson(result.party);
                if(expectedParty==null)expectedParty=party;else Require(party==expectedParty,"The R outlets did not converge to identical party/reward state.");
            }
            Debug.Log("APPROVED ROUTE PASS: post-Ordalia fixture, natural recruitment, explicit abilities, native shared fights, B1, K loop, O route, Q drain and stair/exit, persisted reload.");
        }
        public static IEnumerator VerifyContinuousMinimum(bool includeOptional=false)
        {
            // Current approved plan, reached from a genuine New Game; no fixtures or progress writes.
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"Jonah arrival missing.",30);yield return FinishDialogue();
            foreach(var p in new[]{new Vector2(9,178),new Vector2(11.2f,178),new Vector2(11.2f,104),new Vector2(16.5f,104),new Vector2(16.5f,135.5f),new Vector2(23,135.5f),new Vector2(28.5f,135.5f)})yield return Walk(p.x,p.y);
            yield return CampaignAbility(0);yield return CampaignAbility(1);yield return Walk(28.5f,126);yield return Walk(28.5f,125);yield return Action(ChapterOneVeinsContentBuilder.FirstBattitoId);
            foreach(var p in new[]{new Vector2(28.5f,135.5f),new Vector2(40,135.5f),new Vector2(49,135.5f),new Vector2(49,141)})yield return Walk(p.x,p.y);
            if(includeOptional){yield return Walk(49,151.8f);yield return FunctionalPickup(ChapterOneVeinsContentBuilder.BandageReserveId);yield return Walk(49,141);}
            yield return Walk(60,141);yield return Walk(68,141);
            if(includeOptional){yield return ChapterOneFunctionalChecks.Record("AfterPatrol",true);yield return FunctionalColony();yield return FunctionalReservoir();}
            else{yield return Walk(68,126);yield return Walk(89,126);yield return Walk(89,135.5f);}
            foreach(var p in new[]{new Vector2(102,135.5f),new Vector2(102,133.5f),new Vector2(122.5f,133.5f),new Vector2(122.5f,135.5f),new Vector2(129.5f,135.5f),new Vector2(129.5f,132)})yield return Walk(p.x,p.y);
            yield return Action(ChapterOneVeinsContentBuilder.GalleryId);
            foreach(var p in new[]{new Vector2(129.5f,102.5f),new Vector2(119,102.5f),new Vector2(112,103),new Vector2(109.5f,103),new Vector2(109.5f,90),new Vector2(112,90)})yield return Walk(p.x,p.y);
            if(includeOptional){
                yield return ChapterOneFunctionalChecks.Record("AfterCheckpoint",true);
                yield return Walk(109.5f,90);yield return Walk(109.5f,103);yield return Walk(112,103);
                yield return FunctionalMimic();
                yield return Walk(109.5f,90);yield return Walk(109.5f,103);yield return Walk(112,103);yield return Walk(103,100);yield return Walk(81,100);yield return Walk(78,106);
                yield return Action(ChapterOneVeinsContentBuilder.ReturnShortcutId);yield return Walk(78,112);yield return Walk(78,106);yield return Walk(78,100);
                yield return Walk(103,100);yield return Walk(109.5f,100);yield return Walk(109.5f,90);yield return Walk(112,90);
            }
            yield return CampaignAbility(0);yield return Walk(99.2f,90);yield return CampaignAbility(1);yield return Walk(94,90);yield return Walk(94,62);yield return Walk(96.8f,62);yield return CampaignAbility(1);yield return Walk(104,62);yield return Walk(118,62);yield return Action(ChapterOneVeinsContentBuilder.NodeId);
            yield return Walk(114.5f,62);yield return Walk(114.5f,50);yield return Walk(114.5f,43);yield return Walk(112,41);yield return Action(ChapterOneVeinsContentBuilder.DamId);
            if(includeOptional)yield return ChapterOneFunctionalChecks.Record("AfterDam",true);
            foreach(var p in new[]{new Vector2(114.5f,41),new Vector2(114.5f,38.6f),new Vector2(112,38.6f),new Vector2(112,37.5f),new Vector2(111.1f,37.4f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(111.1f,37.45f),new Vector2(111.1f,33.95f),new Vector2(112.9f,33.95f),new Vector2(112.9f,37.45f),new Vector2(114,37.45f)})yield return WalkStair(p.x,p.y);
            yield return Walk(114.5f,24);yield return Walk(112,24);yield return Exit(112);
            Debug.Log("CURRENT VEINS CONTINUOUS MINIMUM PASSED: actual approved route, wheel, commands, shared encounters, dam and switchback; no fixture restore or synthetic outcome.");
        }
        private static IEnumerator CampaignAbility(int index)
        {
            var wheel=Player.GetComponent<WorldAbilityWheel>();Require(wheel.TryOpen(),"Wheel did not open on continuous route.");wheel.Activate(index);yield return Settle();
        }
        private static void Snapshot(string name)
        {Require(Save.SaveNow(),"Cannot persist "+name);File.WriteAllText("Library/ApprovedVeinsChecks/"+name+".json",JsonUtility.ToJson(GameSaveManager.Load(Save.ActiveSlotIndex),true));}
        private static IEnumerator CaptureConsoleRefinementViews()
        {
            foreach(var d in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))d.GetComponent<Collider>().enabled=false;
            foreach(var a in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var c in a.GetComponentsInChildren<Collider>())c.enabled=false;
            int quality=QualitySettings.GetQualityLevel();var shadows=QualitySettings.shadows;
            yield return Frame(3.5f,178);yield return Shot("Refined_A_Shadow_On");
            var light=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Single(l=>l.type==LightType.Point&&l.shadows!=LightShadows.None);
            var mode=light.shadows;light.shadows=LightShadows.None;yield return Input.Delay(.2f);yield return Shot("Refined_A_Projected_Off");light.shadows=mode;
            foreach(var data in new[]{("B",28.5f,129.5f),("B1",49f,150f),("H",55f,162f),("M",112f,114.5f),("Q",112f,42.5f)}){
                yield return Frame(data.Item2,data.Item3);yield return Shot("Refined_"+data.Item1);
                if(data.Item1=="B"||data.Item1=="Q")yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Refined_"+data.Item1+"640.png",640,360);
                if(data.Item1=="B"){yield return Frame(28.5f,127);yield return Walk(26,126);yield return Walk(26,129.5f);yield return Walk(28.5f,129.5f);Debug.Log("CENTERED B OVERLAP RECOVERY PASS: a legacy central position can leave the new static console normally via its free side.");}
            }
            Require(QualitySettings.GetQualityLevel()==quality&&QualitySettings.shadows==shadows,"Diagnostic views changed the quality settings.");
            var contacts=Player.GetComponentsInChildren<CharacterGroundShadow>();Require(contacts.Length>0&&contacts.All(c=>c.ShadowRenderer.enabled),"The ground contact shadow disappeared outside A.");
            yield return Input.Restore(JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json")));yield return Input.Delay(.5f);
            if(DialogueController.IsDialogueActive)yield return FinishDialogue();yield return Frame(112,42.5f);yield return Shot("Piers_Q_Drained");
            Debug.Log("VEINS CONSOLE VIEWS PASS: B/Q terminals and three scaled shelves; unchanged quality="+QualitySettings.names[quality]+", shadows="+shadows+"; A alone has projected torch shadows, ground contact shadows retained. Diagnostic placement, not route proof.");
        }
        private static IEnumerator CapturePlaythroughViews()
        {
            void SilenceTriggers(){foreach(var d in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))d.GetComponent<Collider>().enabled=false;foreach(var a in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var c in a.GetComponentsInChildren<Collider>())c.enabled=false;}
            SilenceTriggers();
            foreach(var p in new[]{("Mouth_A_Upper",11.2f,95.5f),("Mouth_A_Lower",16.5f,186.5f),("Wall_Console_B",28.5f,125.5f),("Chest_B1",49f,151f),("Chest_H",53f,162f),("Chest_M",112f,115.6f),("Mouth_F",103f,116.5f)}){yield return Frame(p.Item2,p.Item3);yield return Shot("Review_"+p.Item1);}
            foreach(var state in new[]{("AfterNode","Wet"),("AfterDam","Drained")}){
                yield return Input.Restore(JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/"+state.Item1+".json")));yield return Settle();SilenceTriggers();
                yield return Frame(112,38.6f);yield return Shot("Review_Stairs_"+state.Item2);
                yield return CaptureStairStructure(state.Item2);
                var stairs=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(t=>t.name=="VeinsDamDescent"&&t.parent.name==VeinsApprovedLayoutBuilder.LayoutName);
                Require(stairs.gameObject.activeInHierarchy,"Drainage must not spawn the stair structure.");
            }
            var legacy=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json"));
            legacy.customData.RemoveAll(v=>v.key==ApprovedVeinsLayoutSaveMigration.StairsVersionKey);
            legacy.player.position=new SerializableVector3(VeinsApprovedLayoutBuilder.At(114.5f,32,-6));
            yield return Input.Restore(legacy);yield return Settle();
            Require(Vector3.Distance(Player.transform.position,new Vector3(69,-4.47f,91.5f))<.2f,"Old stair save was not restored to the dry bank.");
            Require(Save.SaveNow(),"Cannot save the protected old stair position.");var protectedSave=GameSaveManager.Load(Save.ActiveSlotIndex);
            Require(protectedSave.bronze==legacy.bronze&&protectedSave.customData.Any(v=>v.key==ApprovedVeinsLayoutSaveMigration.StairsVersionKey&&v.value=="1"),"Old stair recovery lost rewards or its marker.");
            yield return Walk(114.5f,43);
            Debug.Log("VEINS OLD STAIR SAVE PASS: restore to the dry bank, ordinary movement, Bronze and idempotent marker retained.");
            Debug.Log("VEINS PLAYTHROUGH VIEWS PASS: low mouths, wall console, chest fronts and permanent wet/drained stairs; diagnostic placement, not route proof.");
        }
        private static IEnumerator CaptureStairStructure(string state)
        {
            var root=new GameObject("Temporary stair inspection camera");var camera=root.AddComponent<Camera>();camera.CopyFrom(Camera.main);
            var target=new RenderTexture(1920,1080,24);target.Create();var texture=new Texture2D(1920,1080,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            var actors=Player.GetComponentsInChildren<Renderer>(true).Concat(Object.FindFirstObjectByType<CompanionFollower>().GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();var hidden=actors.Select(r=>r.forceRenderingOff).ToArray();
            try{
                foreach(var actor in actors)actor.forceRenderingOff=true;
                camera.targetTexture=target;camera.aspect=16f/9;camera.fieldOfView=45;camera.depth=Camera.main.depth+1;camera.nearClipPlane=.1f;
                camera.transform.SetPositionAndRotation(new Vector3(71.5f,-.8f,93.5f),Quaternion.LookRotation(new Vector3(66.5f,-6.5f,97.8f)-new Vector3(71.5f,-.8f,93.5f)));
                camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;yield return Input.Delay(.4f);
                RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1920,1080),0,0);texture.Apply();
                Require(texture.GetPixels32().Select(c=>((int)c.r<<16)|((int)c.g<<8)|c.b).Distinct().Take(40).Count()==40,"Blank technical stair view.");
                File.WriteAllBytes("Library/ApprovedVeinsChecks/Review_Stairs_Structure_"+state+"1920.png",texture.EncodeToPNG());
            }finally{
                for(int i=0;i<actors.Length;i++)if(actors[i]!=null)actors[i].forceRenderingOff=hidden[i];
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();Object.Destroy(root);Object.Destroy(target);Object.Destroy(texture);
            }
        }
        private static IEnumerator ReviewTextAndMouths(bool realFrames=false)
        {
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
            foreach(var actor in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var collider in actor.GetComponentsInChildren<Collider>())collider.enabled=false;
            foreach(var p in new[]{("Wall_Mouth_Upper",11.5f,96.5f),("Wall_Mouth_Lower",16.5f,186.5f),("Wall_Mouth_F",103f,116.5f)}){
                yield return Frame(p.Item2,p.Item3);
                if(realFrames)yield return CaptureAbility("TextReview_"+p.Item1+"Real1920.png");else yield return Shot("TextReview_"+p.Item1);
            }
            var detail=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.DetailRootName);
            foreach(var p in new[]{("channel/channel_pottery",11.15f,11.85f),("F/f_pottery",92.15f,92.85f)}){
                var bounds=detail.Find(p.Item1).GetComponentsInChildren<Renderer>().First().bounds;
                Require(bounds.max.x+45.5f<p.Item2||bounds.min.x+45.5f>p.Item3,"Floor detail intrudes on the central walking strip: "+p.Item1);
            }
            yield return Frame(28.5f,125.5f);
            Require(DialogueController.TryStartDialogue(AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/VeinsServiceDoor.asset")),"Cannot replay the diagnostic text sample.");
            var dialogue=DialogueController.Instance;double end=EditorApplication.timeSinceStartup+10;
            while(!dialogue.View.LineText.text.Contains("richiusa")){Require(EditorApplication.timeSinceStartup<end,"Accented dialogue sample did not appear.");dialogue.AdvanceDialogue();yield return Input.Delay(.1f);}
            Require(dialogue.View.LineText.text.Contains("S\u00ec. Si \u00e8 richiusa"),"The active dialogue retained an ASCII apostrophe substitution.");
            var font=dialogue.View.LineText.font;if(font.dynamic)font.RequestCharactersInTexture("\u00e0\u00e8\u00e9\u00ec\u00f2\u00f9\u00c8",dialogue.View.LineText.fontSize);foreach(char c in "\u00e0\u00e8\u00e9\u00ec\u00f2\u00f9\u00c8")Require(font.HasCharacter(c),"The actual dialogue font lacks accented glyph "+c);
            if(realFrames)yield return CaptureAbility("TextReview_AccentsReal1920.png");
            else yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/TextReview_Accents1920.png",1920,1080);
            yield return FinishDialogue();Debug.Log("TEXT MAP PLAY MODE PASS: accented dialogue and font glyphs, three wall-matched mouths, two clear central walking strips; diagnostic replay, cameras unchanged.");
        }
        private static IEnumerator ReviewUvAndEnglish()
        {
            bool realFrames=!Application.isBatchMode;
            if(realFrames)yield return CaptureAbility("UvEnglish_StartReal1920.png");
            yield return ReviewTextAndMouths(realFrames);
            LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("en");yield return Input.Delay(.3f);
            Require(DialogueController.TryStartDialogue(AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/VeinsServiceDoor.asset")),"Cannot replay English dialogue.");
            var dialogue=DialogueController.Instance;double end=EditorApplication.timeSinceStartup+10;
            while(!dialogue.View.LineText.text.Contains("It won't open from this side.")){Require(EditorApplication.timeSinceStartup<end,"English dialogue did not resolve.");dialogue.AdvanceDialogue();yield return Input.Delay(.1f);}
            if(realFrames)yield return CaptureAbility("English_ServiceDoorReal1920.png");
            else yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/English_ServiceDoor1920.png",1920,1080);
            yield return FinishDialogue();
            Require(DialogueController.TryStartDialogue(AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/JonahIntroduction.asset")),"Cannot replay English choices.");
            end=EditorApplication.timeSinceStartup+10;
            while(!dialogue.IsWaitingForChoice){Require(EditorApplication.timeSinceStartup<end,"Recruitment choices did not appear.");dialogue.AdvanceDialogue();yield return Input.Delay(.1f);}
            Require(dialogue.VisibleChoiceCount==3&&dialogue.CurrentNode.choices[2].text.Resolve()=="Why should I trust you?","English choice text changed or is missing.");
            if(realFrames){
                yield return CaptureAbility("English_RecruitmentReal1920.png",_=>CheckChoiceLayout(dialogue.View));
                yield return CaptureAbility("English_RecruitmentReal640.png",_=>CheckChoiceLayout(dialogue.View),640,360);
                LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("it");yield return Input.Delay(.3f);
                yield return CaptureAbility("Italian_RecruitmentReal640.png",_=>CheckChoiceLayout(dialogue.View),640,360);
                yield return CaptureAbility("Italian_RecruitmentReal3440.png",_=>CheckChoiceLayout(dialogue.View),3440,1440);
            }else{
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/English_Recruitment1920.png",1920,1080);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/English_Recruitment640.png",640,360);
            }
            yield return FinishDialogue();LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale("it");
            Debug.Log("UV ENGLISH REVIEW PASS: Italian accents, three hydraulic mouths, English dialogue and all three recruitment options; diagnostic replay only, no narrative outcomes or game cameras changed.");
        }
        private static void CheckChoiceLayout(DialogueView view)
        {
            var corners=new Vector3[4];view.SubtitleBackground.rectTransform.GetWorldCorners(corners);float top=corners.Max(v=>v.y);
            foreach(var choice in view.Choices.Where(c=>c.gameObject.activeSelf)){
                choice.GetComponent<RectTransform>().GetWorldCorners(corners);Require(corners.Min(v=>v.y)>top,"Choice overlaps the dialogue frame.");
                Require(choice.Label.fontSize*view.Canvas.scaleFactor>=13.99f,"Choice font is too small.");
                Require(choice.Label.preferredHeight<=choice.Label.rectTransform.rect.height+1,"Choice text overflows its button.");
            }
            Debug.Log("ACTUAL CHOICE LAYOUT PASS: "+Screen.width+"x"+Screen.height+", "+LocalizationSettings.SelectedLocale.Identifier.Code+"; choices clear of dialogue frame, text fits at >=14px.");
        }
        private static IEnumerator CaptureRooms()
        {
            // Diagnostic framing only; route completion is verified separately with ordinary movement.
            void SilenceTriggers(){foreach(var d in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))d.GetComponent<Collider>().enabled=false;foreach(var a in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var c in a.GetComponentsInChildren<Collider>())c.enabled=false;}
            SilenceTriggers();
            foreach(var p in new[]{new Vector3(3.5f,178,0),new Vector3(49,135.5f,1),new Vector3(68,141,2),new Vector3(52.5f,114.5f,3),new Vector3(98,111.5f,4),new Vector3(92.5f,157,5),new Vector3(55,162,6),new Vector3(102,135.5f,7),new Vector3(112,103,8),new Vector3(112,114.5f,9),new Vector3(112,90,10),new Vector3(114.5f,43,11)}){
                yield return Frame(p.x,p.y);yield return Shot("Surface_"+new[]{"A","C","D","E","F","G","H","I","L","M","N","Q"}[(int)p.z]);
            }
            var drained=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterDam.json"));yield return Input.Restore(drained);yield return Input.Delay(.5f);if(DialogueController.IsDialogueActive)yield return FinishDialogue();SilenceTriggers();
            foreach(float x in new[]{104f,112,120}){yield return Frame(x,18.5f);yield return Input.Delay(.5f);yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Surface_R"+x+"1920.png",1920,1080,afterRead:texture=>{
                var pixels=texture.GetPixels32();float r=0,g=0,b=0;int count=0;for(int y=700;y<980;y++)for(int px=860;px<1060;px++){var c=pixels[y*texture.width+px];r+=c.r;g+=c.g;b+=c.b;count++;}r/=count;g/=count;b/=count;
                Require((r+g+b)/3>65&&(r+g+b)/3<235,"The dawn opening is dark or clipped to a white panel: "+r+","+g+","+b);
            });}
            yield return Frame(114.5f,36);yield return Shot("Surface_Q_Drained");
            Debug.Log("VEINS DIAGNOSTIC CAPTURES PASS: 12 wet rooms, three dawn mouths and drained stairs. Not a route-completion test.");
        }
        private static IEnumerator Frame(float x,float y)
        {
            var body=Player.GetComponent<CharacterController>();body.enabled=false;Player.transform.position=At(x,y)+Vector3.up*.05f;body.enabled=true;
            Physics.SyncTransforms();var camera=Camera.main.GetComponent<ZoneCameraController>();camera.RefreshActiveZones(Player);camera.SnapToActiveProfile();yield return Input.Delay(.5f);
        }
        private static IEnumerator CaptureLighting()
        {
            // Diagnostic positions only; the ordinary three-exit route is tested separately.
            if(DialogueController.IsDialogueActive)yield return FinishDialogue();
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
            foreach(var encounter in Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var collider in encounter.GetComponentsInChildren<Collider>())collider.enabled=false;
            foreach(float x in new[]{104f,112,120}){
                yield return Frame(x,18.5f);Object.FindFirstObjectByType<InteractionPromptView>()?.HideMessage();yield return Input.Delay(.1f);yield return Shot("Dawn_R"+x);
                if(x==112){
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Dawn_R112_640.png",640,360);
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Dawn_R112_3440.png",3440,1440);
                    yield return Frame(x,17.3f);yield return Shot("Dawn_R112_Near");
                }
            }
            var wet=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterCheckpoint.json"));yield return Input.Restore(wet);yield return Input.Delay(.5f);
            if(DialogueController.IsDialogueActive)yield return FinishDialogue();
            foreach(var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))trigger.GetComponent<Collider>().enabled=false;
            yield return Frame(112,90);yield return Shot("Collectors_N_Wet");
            yield return Frame(102,135.5f);yield return Shot("Collectors_I_Wet");
            var before=JsonUtility.ToJson(GameSaveManager.Load(Save.ActiveSlotIndex));
            var lighting=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName).Find("Luci artificiali coerenti");
            var inlays=lighting.Cast<Transform>().Where(t=>t.name.StartsWith("Incisioni luminose")).ToArray();
            foreach(var inlay in inlays)inlay.gameObject.SetActive(false);yield return Shot("Collectors_I_Off");
            foreach(var inlay in inlays)inlay.gameObject.SetActive(true);
            Require(JsonUtility.ToJson(GameSaveManager.Load(Save.ActiveSlotIndex))==before,"Lighting changed saved progression.");
            Debug.Log("VEINS LIGHTING CAPTURES PASS: three original mouths, near/low/ultrawide framing, wet I/N collectors and isolated before/after; no save-state changes.");
        }
        private static IEnumerator LegacyCorners()
        {
            var snapshot=GameSaveManager.Load(Save.ActiveSlotIndex);
            foreach(var corner in new[]{new Vector3(132.5f,99.5f,-4.47f),new Vector3(77.5f,162.5f,-1.47f)}){
                var legacy=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(snapshot));legacy.customData.RemoveAll(v=>v.key==ApprovedVeinsLayoutSaveMigration.SurfaceVersionKey);
                legacy.player.position=new SerializableVector3(VeinsApprovedLayoutBuilder.At(corner.x,corner.y,corner.z));
                yield return Input.Restore(legacy);yield return Input.Delay(.5f);
                Vector3 expected=corner.x>100?VeinsApprovedLayoutBuilder.At(133.75f,99.5f,-4.47f):VeinsApprovedLayoutBuilder.At(76.25f,162.5f,-1.47f);
                Require(Vector3.Distance(Player.transform.position,expected)<.15f,"Legacy corner restore did not place the player on the adjacent bank: "+Player.transform.position);
                Require(Save.SaveNow(),"Cannot persist corner relocation.");var saved=GameSaveManager.Load(Save.ActiveSlotIndex);
                Require(saved.bronze==legacy.bronze&&saved.customData.Any(v=>v.key==ApprovedVeinsLayoutSaveMigration.SurfaceVersionKey&&v.value=="1"),"Corner relocation lost rewards or its idempotent marker.");
                yield return Walk(corner.x>100?134.5f:75.5f,corner.y);
            }
            Debug.Log("VEINS LEGACY CORNERS PASS: both former dry corners restore to adjacent dry banks, save their marker, preserve Bronze and allow ordinary movement.");
        }
        private static IEnumerator Exit(float x)
        {
            var before=Save;double end=EditorApplication.timeSinceStartup+25;
            while(!LoadingScreen.IsLoading&&!Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared)){
                Require(EditorApplication.timeSinceStartup<end,"Outlet R failed to start exit.");Input.MoveTowards(Player,At(x,16));yield return null;
            }
            Input.StopMovement();yield return Input.Wait(()=>Save!=before&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Outlet did not reach the shore.",30);
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared),"Exit grant was not restored on shore.");
        }
        private static IEnumerator FinishExterior()
        {
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"Missing shore dialogue.",20);
            Require(DialogueController.Instance.ActiveDialogue.ConversationId==ChapterOnePanoramaContentBuilder.DialogueId,"Wrong shore dialogue.");yield return FinishDialogue();
            yield return Input.Wait(()=>NarrativeSlideshowController.IsPlaying,"Missing existing logo sequence.",20);
            double end=EditorApplication.timeSinceStartup+40;
            while(NarrativeSlideshowController.IsPlaying){Require(EditorApplication.timeSinceStartup<end,"Logo sequence did not close.");yield return Input.Delay(.15f);}
            end=EditorApplication.timeSinceStartup+60;
            while(!PlayerInputReader.CanReadGameplayInput||LoadingScreen.IsLoading){
                Require(EditorApplication.timeSinceStartup<end,"Village arrival did not release gameplay.");
                if(DialogueController.IsDialogueActive)yield return FinishDialogue();else yield return null;
            }
            Require(Object.FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsShore==false,"R outlet did not converge to the village after the isolated shore scene.");
            Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown)&&Save.SaveNow(),"Shore completion was not saved.");
        }

        private static IEnumerator Walk(float x,float y)
        {
            Debug.Log("APPROVED WALK "+x+","+y+" from "+Player.transform.position);
            var target=At(x,y);double end=EditorApplication.timeSinceStartup+70;
            while(Vector3.ProjectOnPlane(Player.transform.position-target,Vector3.up).magnitude>.22f){
                Require(EditorApplication.timeSinceStartup<end,"Blocked to plan "+x+","+y+"; actual "+Player.transform.position);
                if(DialogueController.IsDialogueActive){Input.StopMovement();yield return FinishDialogue();continue;}
                if(CombatController.IsCombatActive){Input.StopMovement();yield return NamedBattle();continue;}
                if(PlayerInputReader.CanReadGameplayInput)Input.MoveTowards(Player,target,true);else Input.StopMovement();yield return null;
            }
            Input.StopMovement();yield return Input.Delay(.12f);if(DialogueController.IsDialogueActive)yield return FinishDialogue();if(CombatController.IsCombatActive)yield return NamedBattle();
        }
        private static IEnumerator WalkStair(float x,float y)
        {
            // Analog walking keeps the normal motor/collisions while avoiding digital corner overshoot.
            Input.StopMovement();var pad=InputSystem.AddDevice<Gamepad>();var target=At(x,y);double end=EditorApplication.timeSinceStartup+30;
            try{
                Debug.Log("COMPACT STAIR WALK "+x+","+y+" from "+Player.transform.position);
                while(Vector3.ProjectOnPlane(Player.transform.position-target,Vector3.up).magnitude>.06f){
                    Require(EditorApplication.timeSinceStartup<end,"Blocked on compact stairs at "+Player.transform.position+" to "+x+","+y);
                    if(DialogueController.IsDialogueActive){InputSystem.QueueStateEvent(pad,new GamepadState());yield return FinishDialogue();continue;}
                    var delta=Vector3.ProjectOnPlane(target-Player.transform.position,Vector3.up);
                    float minimum=Mathf.Clamp(InputSystem.settings.defaultDeadzoneMin+.08f,.2f,.95f);
                    var stick=new Vector2(Vector3.Dot(delta.normalized,Player.MovementInputRight),Vector3.Dot(delta.normalized,Player.MovementInputForward))*Mathf.Lerp(minimum,1,Mathf.Clamp01(delta.magnitude*1.25f));
                    InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=PlayerInputReader.CanReadGameplayInput?stick:Vector2.zero});yield return null;
                }
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return Input.Delay(.2f);
            }finally{InputSystem.RemoveDevice(pad);}
        }
        private static IEnumerator NamedBattle()
        {
            var combat=Object.FindFirstObjectByType<CombatController>();
            var creature=VeinsBestiaryContentBuilder.ReadContract().creatures.FirstOrDefault(c=>combat.Session.Enemies.Any(e=>e.DefinitionId==c.id));
            if(creature!=null){
                yield return Input.Wait(()=>combat.View.root.activeInHierarchy&&combat.CurrentSelectionMode=="Commands"&&combat.Session.Phase==CombatPhase.PlayerSelection&&!combat.View.presentationPlayer.IsOpening&&!combat.View.panels.IsTransitioning,"Named creature UI did not open.",25);
                yield return Input.Delay(.2f);
                foreach(var enemy in combat.Session.Enemies.Where(e=>e.DefinitionId==creature.id))Require(enemy.DisplayName.StartsWith(creature.nameIt,StringComparison.Ordinal),"The runtime creature name is stale: "+enemy.DisplayName);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Creature_"+creature.id+"1920.png",1920,1080);
                Debug.Log("VEINS CREATURE HUD TEXT: "+string.Join(" | ",combat.View.enemyContent.GetComponentsInChildren<Text>().Where(t=>t.isActiveAndEnabled).Select(t=>t.text)));
                Require(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.isActiveAndEnabled&&t.text.Contains(creature.nameIt)),"Creature name is not visible in the battle HUD.");
                var details=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.DetailRootName);
                Require(details.GetComponentsInChildren<Renderer>(true).All(r=>r.forceRenderingOff),"Ambient detail leaked into the battle background.");
                Debug.Log("VEINS CREATURE UI PASS: "+creature.id+" = "+creature.nameIt+"; ambient details hidden.");
            }
            yield return ChapterOneIntegralPlayModeChecks.Battle(false);
        }
        internal static IEnumerator FinishDialogue()
        {
            var d=DialogueController.Instance;double end=EditorApplication.timeSinceStartup+60;
            while(DialogueController.IsDialogueActive){Require(EditorApplication.timeSinceStartup<end,"Dialogue stuck "+d.ActiveDialogue?.ConversationId+"; node="+d.CurrentNode?.nodeId+", editorPaused="+EditorApplication.isPaused+", frame="+Time.frameCount+", visible="+d.View.IsPresentationContentVisible+", transition="+d.View.TransitionOpacity+", loading="+LoadingScreen.IsLoading);if(d.IsWaitingForChoice)d.SelectChoice(0);else yield return Input.AdvanceDialogueInput();yield return Input.Delay(.15f);}
            yield return Input.Delay(.25f);
        }
        private static IEnumerator VerifyWheelInputs()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();var gamepad=InputSystem.AddDevice<Gamepad>();var mouse=InputSystem.AddDevice<Mouse>();
            var action=Player.GetComponent<PlayerInputReader>().WorldAbilityAction;
            int binding=Enumerable.Range(0,action.bindings.Count).Single(i=>action.bindings[i].groups.Contains("Keyboard"));
            string previous=action.bindings[binding].overridePath;
            try{
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Q));yield return Input.Delay(.15f);
                Require(WorldAbilityWheel.IsOpen&&!PlayerInputReader.CanReadGameplayInput&&Save.IsSavingSuspended,"Q must pause and suspend saving while the wheel is open.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                var view=Object.FindFirstObjectByType<WorldAbilityWheelView>();
                view.Select(0);InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.RightArrow));yield return Input.Delay(.15f);
                Require(view.SelectedIndex==1,"Keyboard navigation cannot reach Jonah without a diagonal chord.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Wheel640.png",640,360);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Wheel3440.png",3440,1440);
                yield return Input.Delay(.15f);
                var sectors=Object.FindObjectsByType<AbilityWheelSector>(FindObjectsSortMode.None).Where(s=>!s.BorderOnly).ToArray();
                Require(sectors.Length==8,"Wheel must retain eight inspectable sectors.");
                Require(view.IsAvailable(0)&&view.IsAvailable(1)&&Enumerable.Range(2,6).All(i=>!view.IsAvailable(i)),"Wheel unlocks or spoils future abilities.");
                foreach(var sector in sectors){
                var point=RectTransformUtility.WorldToScreenPoint(null,sector.rectTransform.TransformPoint(AbilityWheelSector.Direction(sector.Index)*172));
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                Require(hits.Count>0&&hits[0].gameObject==sector.gameObject,"Mouse cannot select radial sector "+sector.Index);
                }
                view.Select(5);Player.GetComponent<WorldAbilityWheel>().Activate(5);Require(WorldAbilityWheel.IsOpen&&view.SelectedIndex==5,"A locked slot invoked an ability.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Enter));yield return Input.Delay(.15f);
                Require(WorldAbilityWheel.IsOpen,"Confirm invoked a locked sector.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Escape));yield return Input.Delay(.15f);
                Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput&&!Object.FindFirstObjectByType<PauseMenuController>().IsPaused&&!Save.IsSavingSuspended,"Cancel leaked into Pause or left a save blocker.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                action.ApplyBindingOverride(binding,"<Keyboard>/r");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Q));yield return Input.Delay(.15f);Require(!WorldAbilityWheel.IsOpen,"Old Q binding is still active.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.R));yield return Input.Delay(.15f);Require(WorldAbilityWheel.IsOpen,"Rebound R did not open the wheel.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());Player.GetComponent<WorldAbilityWheel>().Close();yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(GamepadButton.LeftShoulder));yield return Input.Delay(.15f);Require(WorldAbilityWheel.IsOpen,"Controller LB did not open the wheel.");
                InputSystem.QueueStateEvent(gamepad,new GamepadState());yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(gamepad,new GamepadState{leftStick=new Vector2(.8f,.8f)});yield return Input.Delay(.15f);
                Require(view.SelectedIndex==1,"Controller diagonal did not select Jonah.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/WheelController1920.png",1920,1080);
                InputSystem.QueueStateEvent(gamepad,new GamepadState());yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(GamepadButton.East));yield return Input.Delay(.15f);Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput,"Controller cancel did not restore gameplay.");
                InputSystem.QueueStateEvent(gamepad,new GamepadState());yield return Input.Delay(.1f);
                Require(Player.GetComponent<WorldAbilityWheel>().TryOpen(),"Cannot reopen wheel for controller confirm.");view.Select(1);
                InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(GamepadButton.South));yield return Input.Delay(.15f);
                Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput,"Controller confirm did not invoke support and close.");
                InputSystem.QueueStateEvent(gamepad,new GamepadState());yield return Input.Delay(.1f);
                Require(Player.GetComponent<WorldAbilityWheel>().TryOpen(),"Cannot reopen wheel for keyboard confirm.");view.Select(0);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Enter));yield return Input.Delay(.15f);
                Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput,"Keyboard confirm did not invoke vision and close.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(4.2f);
                Require(!Player.GetComponent<AbyssalVisionEffect>().IsActive,"An empty ability scan did not expire.");
                Require(Player.GetComponent<WorldAbilityWheel>().TryOpen(),"Cannot reopen wheel for mouse click.");
                var targetSector=sectors.Single(s=>s.Index==1);var pointer=RectTransformUtility.WorldToScreenPoint(null,targetSector.rectTransform.TransformPoint(AbilityWheelSector.Direction(1)*172));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer}.WithButton(MouseButton.Left));yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer});yield return Input.Delay(.15f);
                Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput,"Mouse click did not invoke the radial sector.");
                yield return Input.Delay(4.2f);
                Debug.Log("APPROVED WHEEL INPUT PASS: keyboard, mouse radial raycast, virtual controller, rebound key, pause/save ownership.");
            }finally{Player.GetComponent<WorldAbilityWheel>().Close();if(previous==null)action.RemoveBindingOverride(binding);else action.ApplyBindingOverride(binding,previous);InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(gamepad);InputSystem.RemoveDevice(mouse);}
        }
        private static IEnumerator Action(string id)
        {
            var action=Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==id.ToLowerInvariant());
            Require(Vector3.Distance(Player.transform.position,action.transform.position)<3,"Command too far: "+id);Require(action.CanInteract(Player.gameObject),"Command unavailable: "+id);
            if(id==ChapterOneVeinsContentBuilder.FirstBattitoId||id==ChapterOneVeinsContentBuilder.DamId){
                Player.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(action.transform.position-Player.transform.position,Vector3.up));
                var interaction=Player.GetComponent<PlayerInteraction>();var selected=interaction.RefreshTarget();Require(selected==action,"The console cannot be selected through the normal interaction search: "+id+"; selected="+(selected as Component)?.name);
                Require(interaction.TryInteract(),"The console interaction was rejected: "+id);
            }else action.Interact(Player.gameObject);
            yield return Settle();
        }
        private static IEnumerator Pickup(string id)
        {var p=Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None).Single(a=>a.PickupId==id);p.Interact(Player.gameObject);yield return Settle();}
        private static IEnumerator Ability(int index)
        {
            var wheel=Player.GetComponent<WorldAbilityWheel>();Require(wheel.TryOpen(),"Ability wheel did not open.");
            if(index==0)yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Wheel1920.png",1920,1080);
            wheel.Activate(index);
            if(index==1&&Player.GetComponent<AbyssalVisionEffect>().IsActive)
                yield return CaptureAbility("SupportMoving1920.png");
            yield return Settle();
            if(index==1&&Player.GetComponent<AbyssalVisionEffect>().IsActive)
                yield return CaptureAbility("Support1920.png");
            if(index==0&&Player.GetComponent<AbyssalVisionEffect>().IsActive)yield return CaptureAbility("Radar1920.png",texture=>{
                var pixels=texture.GetPixels32();int grey=0,total=0,blue=0;
                for(int y=180;y<380;y++)for(int x=260;x<1200;x++){var c=pixels[y*texture.width+x];if(Mathf.Abs(c.r-c.g)<5&&Mathf.Abs(c.g-c.b)<5)grey++;total++;}
                foreach(var c in pixels)if(c.b>c.r+50&&c.g>c.r+30)blue++;
                var effect=Player.GetComponent<AbyssalVisionEffect>();
                Require(grey>total*.75f&&effect.HighlightCount>0&&blue>20,"Radar must desaturate the world with filled blue reveals; grey="+grey+"/"+total+", blue="+blue);
                int coloredHud=0;for(int y=730;y<1060;y++)for(int x=1460;x<1880;x++){var c=pixels[y*texture.width+x];if(Mathf.Max(c.r,c.g,c.b)-Mathf.Min(c.r,c.g,c.b)>30)coloredHud++;}
                Require(coloredHud>100,"World saturation affected the minimap/HUD: "+coloredHud);
            });
        }
        private static IEnumerator CaptureAbility(string name,Action<Texture2D> inspect=null,int width=1920,int height=1080)
        {
            Require(!Application.isBatchMode,"Ability/HUD screenshots require a real Game View, not the camera-canvas offscreen helper.");
            var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);
            type.GetMethod("SetCustomResolution",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
                .Invoke(window,new object[]{new Vector2(width,height),"DIVINIUM Presentation Verification"});window.Repaint();
            yield return Input.Wait(()=>Screen.width==width&&Screen.height==height,"Game View resolution did not update.",15);
            yield return Input.Delay(.2f);
            Require(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas).All(c=>c.renderMode==RenderMode.ScreenSpaceOverlay),"A runtime root HUD canvas is not isolated from world post-processing.");
            string path=Path.GetFullPath("Library/ApprovedVeinsChecks/"+name);if(File.Exists(path))File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);yield return Input.Wait(()=>File.Exists(path),"Game View screenshot was not written.",15);
            var texture=new Texture2D(2,2,TextureFormat.RGB24,false);
            try{Require(texture.LoadImage(File.ReadAllBytes(path))&&texture.width==width&&texture.height==height,"Invalid actual Game View screenshot.");inspect?.Invoke(texture);}
            finally{Object.Destroy(texture);}
        }
        private static IEnumerator VerifyAbilityLifecycle()
        {
            yield return Frame(112,89);yield return Ability(0);
            var effect=Player.GetComponent<AbyssalVisionEffect>();Require(effect.IsActive&&effect.HighlightCount>0,"Node vision has no real highlighted surfaces.");
            yield return Input.Delay(4.3f);Require(!effect.IsActive&&effect.HighlightCount==0,"Blue highlights did not expire.");
            yield return Frame(99.2f,90);yield return Ability(1);
            Require(effect.IsActive&&effect.HighlightCount>0,"Jonah has no gold target surfaces.");
            var worldData=new GameSaveData();World.CaptureSave(worldData);World.RestoreSave(worldData);yield return null;
            Require(!effect.IsActive&&effect.HighlightCount==0,"In-place restore kept a transient ability effect.");
            Require(Save.SaveNow(),"Cannot save after support.");var snapshot=GameSaveManager.Load(Save.ActiveSlotIndex);
            effect.Pulse();Require(effect.IsActive,"Pulse did not restart.");effect.enabled=false;yield return null;
            Require(!effect.IsActive&&effect.HighlightCount==0,"Disable left vision active.");effect.enabled=true;
            effect.Pulse();yield return Input.Restore(snapshot);yield return Settle();
            effect=Player.GetComponent<AbyssalVisionEffect>();Require(!effect.IsActive&&effect.HighlightCount==0,"Reload replayed a transient effect.");
            var camera=Camera.main;int originalMask=camera.cullingMask;
            effect.Pulse();camera.cullingMask&=~(1<<27);Object.Destroy(effect);yield return null;
            Require((camera.cullingMask&(1<<27))==0,"Effect cleanup overwrote another camera-mask change.");camera.cullingMask=originalMask;
            Require(camera.GetUniversalAdditionalCameraData().cameraStack.All(c=>c!=null),"Destroyed effect left a broken camera stack.");
            Require(PlayerInputReader.CanReadGameplayInput&&!Save.IsSavingSuspended,"Ability lifecycle left input/save ownership behind.");
            effect=Player.gameObject.AddComponent<AbyssalVisionEffect>();effect.Pulse();
            var combat=Object.FindFirstObjectByType<CombatController>();var encounter=Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(a=>a.WorldEncounterId=="gf01_veins_patrol").Encounter;
            Require(combat.StartEncounter(encounter),"Diagnostic battle entry was rejected.");
            yield return Input.Wait(()=>CombatController.IsCombatActive,"Diagnostic battle did not start.",15);yield return Input.Delay(.2f);
            Require(!effect.IsActive&&effect.HighlightCount==0,"World ability effect leaked into battle.");
            Debug.Log("ABILITY LIFECYCLE PASS: N real blue surfaces, gold O support, expiration, in-place restore, disable, full reload, camera ownership cleanup and diagnostic combat entry; not an integral route or battle-outcome test.");
        }
        private static IEnumerator ReviewArenaMap()
        {
            yield return Input.Delay(1);
            var map=Object.FindFirstObjectByType<MapSystemController>();Require(map?.MapCamera!=null&&map.MapTexture!=null,"Arena minimap did not initialize.");
            Require(map.MapCamera.nearClipPlane>10,"Arena map still renders the dome.");
            var ray=map.MapCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));
            Require(ray.origin.y<8,"Map slice remains above the vaulted roof.");
            var hit=Physics.RaycastAll(ray,60,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider).OrderBy(h=>h.distance).First();
            Require(hit.point.y<5.5f,"Map ray hit the roof rather than the interior.");
            var previous=RenderTexture.active;var texture=new Texture2D(map.MapTexture.width,map.MapTexture.height,TextureFormat.RGB24,false);
            try{RenderTexture.active=map.MapTexture;texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);texture.Apply();File.WriteAllBytes("Library/ApprovedVeinsChecks/ArenaMapInterior.png",texture.EncodeToPNG());}
            finally{RenderTexture.active=previous;Object.Destroy(texture);}
            yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/ArenaMapHud1920.png",1920,1080);
            var body=Player.GetComponent<CharacterController>();body.enabled=false;Player.transform.position=new Vector3(0,3.8f,26.5f);body.enabled=true;Player.StopMotion();Physics.SyncTransforms();map.RefreshAfterRestore();yield return Input.Delay(.4f);
            var visible=NpcMapMarker.Active.Where(m=>m.IsAvailable&&map.IsMarkerVisible(m.Definition,MapPresentationMode.Minimap)).ToArray();
            Require(visible.Length>=3&&visible.Any(m=>m.name.StartsWith("Cleito")),"Court NPC markers do not appear inside the expanded map.");
            Require(Mathf.Abs(map.MapCamera.transform.position.y-map.MapCamera.nearClipPlane-5.5f)<.01f,"The raised royal platform reintroduced the roof into the map.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/ArenaMapCourtMarkers1920.png",1920,1080);
            Debug.Log("ARENA COURT MARKERS PASS: "+string.Join(", ",visible.Select(m=>m.name))+"; top-down slice unchanged.");
            Debug.Log("ARENA MAP REVIEW PASS: runtime minimap slice below the vault, native interior ray and GPU texture/HUD captured; scene-entry fixture, not an Ordalia route test.");
        }
        private static IEnumerator Settle()
        {yield return Input.Delay(.2f);double end=EditorApplication.timeSinceStartup+40;while(!PlayerInputReader.CanReadGameplayInput||DialogueController.IsDialogueActive){Require(EditorApplication.timeSinceStartup<end,"Action did not release control.");if(DialogueController.IsDialogueActive)yield return FinishDialogue();else if(CombatController.IsCombatActive){yield return NamedBattle();end=EditorApplication.timeSinceStartup+40;}else yield return null;}yield return Input.Delay(.2f);}
        private static IEnumerator Shot(string name)
        {
            yield return Input.Delay(.6f);
            var camera=Camera.main.GetComponent<ZoneCameraController>();
            Debug.Log("APPROVED CAMERA "+name+": profile="+camera.ActiveProfile.name+", distance="+camera.CurrentCameraDistance+", obstructed="+camera.IsViewObstructed+", player="+Player.transform.position+", camera="+camera.transform.position);
            if(camera.IsViewObstructed){var origin=Player.transform.position+camera.ActiveProfile.LookOffset;var delta=camera.UnobstructedPosition-origin;foreach(var hit in Physics.SphereCastAll(origin,camera.EffectiveObstructionProbeRadius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))Debug.Log("APPROVED CAMERA HIT "+name+": "+hit.collider.name+", at="+hit.point+", distance="+hit.distance);}
            yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/"+name+"1920.png",1920,1080);
        }
    }
}
