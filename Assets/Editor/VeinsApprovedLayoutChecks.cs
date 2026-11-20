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
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;
using InputKey=UnityEngine.InputSystem.Key;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class VeinsApprovedLayoutChecks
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
        static VeinsApprovedLayoutChecks()=>EditorApplication.playModeStateChanged+=Changed;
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
        private static void RunStage(int stage)
        {try{StartRun(stage);}catch(Exception error){SessionState.SetBool(Key,false);Debug.LogException(error);EditorApplication.Exit(1);}}
        private static void StartRun(int stage)
        {
            Require(Application.isBatchMode&&Application.companyName=="Divinium Save Verification","Use the isolated verification project.");
            SessionState.SetBool(Key,true);SessionState.EraseString(Key+"error");
            SessionState.SetInt(Key+"stage",stage);
            string directory=Path.Combine(Path.GetTempPath(),"divinium-approved-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);SessionState.SetString(Key+"directory",directory);
            Storage.SetValue(null,new GameSaveStorage(directory));GameSaveManager.ActiveSlotIndex=0;
            var names=new[]{"","AfterPatrol","AfterCheckpoint","AfterNode","AfterDam"};
            var data=stage==0||stage==28?GameSaveManager.CreateNewGame(0,"Chapter01_Veins","Vene di Atlantide"):JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/"+(stage==11?"AfterColony":stage==12?"AfterBranches":stage==21||stage==24?"AfterCheckpoint":stage==25?"AfterDam":stage==22||stage==23||stage==26||stage==27?"AfterPatrol":names[stage])+".json"));
            if(stage==0||stage==28){data.unlockedFlags.Add(GameProgressFlags.PactActive);SceneArrivalCoordinator.SetPendingArrival(data,"veins_entry");}
            Require(GameSaveManager.Save(data),"Cannot create isolated post-Ordalia fixture.");
            EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);AuditGeometry();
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
            if(requestedStage==22){
                yield return Walk(68,126);yield return Walk(80.5f,126);yield return Walk(80.5f,116.5f);yield return Walk(98,116.5f);yield return Walk(98,119);
                Require(World.IsEncounterDefeated("gf01_veins_blob")&&!World.IsEncounterDefeated("gf01_veins_colony"),"Blob-first path incorrectly forced the colony battle.");
                yield return Walk(98,111.5f);yield return Walk(63.5f,111.5f);yield return Walk(63.5f,108.5f);yield return Walk(52.5f,108.5f);yield return Walk(52.5f,114.5f);
                var healer=Object.FindFirstObjectByType<VeinsColonyService>();Require(healer.CanInteract(Player.gameObject),"Blob-first recovery is unavailable.");healer.Interact(Player.gameObject);yield return Settle();yield return Shot("E_Blob_Prima");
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
            yield return Walk(23,135.5f);yield return Walk(28.5f,135.5f);
            yield return Ability(0);Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId),"Vista did not reveal B.");
            yield return Ability(1);yield return Walk(28.5f,129);yield return Walk(28.5f,128.5f);yield return Action(ChapterOneVeinsContentBuilder.FirstBattitoId);
            Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId),"First gate did not open.");
            if(requestedStage==28){
                Require(Save.SaveNow(),"Cannot persist the centered B console.");var data=GameSaveManager.Load(Save.ActiveSlotIndex);yield return Input.Restore(data);yield return Input.Delay(.5f);yield return Settle();
                Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId),"B console completion was lost on reload.");yield return Shot("Centered_B");
                yield return Walk(28.5f,135.5f);Debug.Log("CENTERED B ROUTE PASS: natural recruitment, Vista/Sostenere, normal console targeting/interaction, gate and save/load, unobstructed return.");yield break;
            }
            yield return Walk(28.5f,135.5f);yield return Walk(40,135.5f);yield return Shot("02_C");
            yield return Walk(49,135.5f);yield return Walk(49,141);yield return Walk(49,149);yield return Pickup(ChapterOneVeinsContentBuilder.BandageReserveId);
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
            yield return Walk(95,156.5f);yield return Walk(95,162.5f);yield return Walk(98,163);yield return Pickup(ChapterOneVeinsContentBuilder.CorePickupId);yield return Walk(95,162.5f);yield return Walk(95,156.5f);yield return Walk(103.5f,156.5f);yield return Walk(103.5f,167.5f);yield return Walk(92.5f,167.5f);yield return Walk(92.5f,164.5f);yield return Walk(68,164.5f);yield return Walk(55,162);yield return Shot("H_Deposito");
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
            yield return Walk(114.5f,62);yield return Walk(114.5f,50);yield return Walk(114.5f,43);yield return Shot("09_Q");yield return Walk(112,41.5f);yield return Action(ChapterOneVeinsContentBuilder.DamId);
            Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId),"Q did not drain the network.");
            yield return Shot("10_Q_Scala");
            Snapshot("AfterDam");}
            Require(Save.SaveNow(),"Cannot persist approved layout.");var snapshot=GameSaveManager.Load(Save.ActiveSlotIndex);Require(snapshot.customData.Any(v=>v.key==ApprovedVeinsLayoutSaveMigration.VersionKey&&v.value=="9"),"Missing layout version.");
            string expectedParty=null;
            foreach(float outlet in new[]{104f,112,120}){
                yield return Input.Restore(snapshot);yield return Input.Delay(1);Require(World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId),"Drain lost on restore.");
                yield return Walk(109.5f,38);yield return Walk(109.5f,36);yield return Walk(110.6f,36);yield return Walk(114.5f,36);yield return Walk(114.5f,32);yield return Walk(109.5f,32);yield return Walk(109.5f,28);yield return Walk(114.5f,28);
                yield return Walk(114.5f,24);yield return Walk(outlet,24);yield return Exit(outlet);yield return FinishExterior();
                var result=GameSaveManager.Load(Save.ActiveSlotIndex);string party=JsonUtility.ToJson(result.party);
                if(expectedParty==null)expectedParty=party;else Require(party==expectedParty,"The R outlets did not converge to identical party/reward state.");
            }
            Debug.Log("APPROVED ROUTE PASS: post-Ordalia fixture, natural recruitment, explicit abilities, native shared fights, B1, K loop, O route, Q drain and stair/exit, persisted reload.");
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
            while(NarrativeSlideshowController.IsPlaying){Require(EditorApplication.timeSinceStartup<end,"Logo sequence did not close.");var slides=Object.FindFirstObjectByType<NarrativeSlideshowController>();if(!slides.IsTransitioning&&slides.View.continueButton.interactable)Input.Submit(slides.View.continueButton);yield return Input.Delay(.15f);}
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Shore did not release gameplay.");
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
        private static IEnumerator FinishDialogue()
        {
            var d=DialogueController.Instance;double end=EditorApplication.timeSinceStartup+60;
            while(DialogueController.IsDialogueActive){Require(EditorApplication.timeSinceStartup<end,"Dialogue stuck "+d.ActiveDialogue?.ConversationId);if(d.IsWaitingForChoice)d.SelectChoice(0);else if(d.View.AdvanceButton.isActiveAndEnabled)Input.Submit(d.View.AdvanceButton);yield return Input.Delay(.15f);}
            yield return Input.Delay(.25f);
        }
        private static IEnumerator VerifyWheelInputs()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();var gamepad=InputSystem.AddDevice<Gamepad>();
            var action=Player.GetComponent<PlayerInputReader>().WorldAbilityAction;
            int binding=Enumerable.Range(0,action.bindings.Count).Single(i=>action.bindings[i].groups.Contains("Keyboard"));
            string previous=action.bindings[binding].overridePath;
            try{
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Q));yield return Input.Delay(.15f);
                Require(WorldAbilityWheel.IsOpen&&!PlayerInputReader.CanReadGameplayInput&&Save.IsSavingSuspended,"Q must pause and suspend saving while the wheel is open.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Wheel640.png",640,360);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Wheel3440.png",3440,1440);
                yield return Input.Delay(.15f);
                var sector=Object.FindObjectsByType<AbilityWheelSector>(FindObjectsSortMode.None).First();
                var point=RectTransformUtility.WorldToScreenPoint(null,sector.rectTransform.TransformPoint(new Vector3(sector.RightSide?112:-112,0,0)));
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                Require(hits.Count>0&&hits[0].gameObject==sector.gameObject,"Mouse cannot select the radial sector.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Escape));yield return Input.Delay(.15f);
                Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput&&!Object.FindFirstObjectByType<PauseMenuController>().IsPaused&&!Save.IsSavingSuspended,"Cancel leaked into Pause or left a save blocker.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Input.Delay(.1f);
                action.ApplyBindingOverride(binding,"<Keyboard>/r");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.Q));yield return Input.Delay(.15f);Require(!WorldAbilityWheel.IsOpen,"Old Q binding is still active.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(InputKey.R));yield return Input.Delay(.15f);Require(WorldAbilityWheel.IsOpen,"Rebound R did not open the wheel.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());Player.GetComponent<WorldAbilityWheel>().Close();yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(GamepadButton.LeftShoulder));yield return Input.Delay(.15f);Require(WorldAbilityWheel.IsOpen,"Controller LB did not open the wheel.");
                InputSystem.QueueStateEvent(gamepad,new GamepadState());yield return Input.Delay(.1f);
                InputSystem.QueueStateEvent(gamepad,new GamepadState().WithButton(GamepadButton.East));yield return Input.Delay(.15f);Require(!WorldAbilityWheel.IsOpen&&PlayerInputReader.CanReadGameplayInput,"Controller cancel did not restore gameplay.");
                Debug.Log("APPROVED WHEEL INPUT PASS: keyboard, mouse radial raycast, virtual controller, rebound key, pause/save ownership.");
            }finally{Player.GetComponent<WorldAbilityWheel>().Close();if(previous==null)action.RemoveBindingOverride(binding);else action.ApplyBindingOverride(binding,previous);InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(gamepad);}
        }
        private static IEnumerator Action(string id)
        {
            var action=Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a=>a.InteractionId==id.ToLowerInvariant());
            Require(Vector3.Distance(Player.transform.position,action.transform.position)<3,"Command too far: "+id);Require(action.CanInteract(Player.gameObject),"Command unavailable: "+id);
            if(id==ChapterOneVeinsContentBuilder.FirstBattitoId||id==ChapterOneVeinsContentBuilder.DamId){
                Player.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(action.transform.position-Player.transform.position,Vector3.up));
                var interaction=Player.GetComponent<PlayerInteraction>();Require(interaction.RefreshTarget()==action,"The console cannot be selected through the normal interaction search: "+id);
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
            wheel.Activate(index);yield return Settle();
            if(index==0&&Player.GetComponent<AbyssalVisionEffect>().IsActive)yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/ApprovedVeinsChecks/Radar1920.png",1920,1080,afterRead:texture=>{
                var pixels=texture.GetPixels32();int grey=0,total=0,blue=0;
                for(int y=180;y<380;y++)for(int x=260;x<1200;x++){var c=pixels[y*texture.width+x];if(Mathf.Abs(c.r-c.g)<5&&Mathf.Abs(c.g-c.b)<5)grey++;total++;}
                foreach(var c in pixels)if(c.b>c.r+50&&c.g>c.r+30)blue++;
                bool visibleOutline=Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Where(l=>l.gameObject.layer==AbyssalVisionEffect.OutlineLayer).Any(l=>Enumerable.Range(0,l.positionCount).Any(i=>{var p=Camera.main.WorldToViewportPoint(l.GetPosition(i));return p.z>0&&p.x>0&&p.x<1&&p.y>0&&p.y<1;}));
                Require(grey>total*.85f&&(!visibleOutline||blue>20),"Radar must desaturate the world while retaining visible blue outlines; grey="+grey+"/"+total+", blue="+blue);
            });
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
