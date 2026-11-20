using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object=UnityEngine.Object;
using Input=DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsBranchesPlayModeChecks
    {
        private const string Core=ChapterOneVeinsContentBuilder.CorePickupId;
        private const string Chest="gf01_veins_dry_chest";
        private static PlayerMotor Player=>Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save=>Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World=>Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static InventorySaveComponent Inventory=>Object.FindFirstObjectByType<InventorySaveComponent>();
        private static DialogueSaveComponent History=>Object.FindFirstObjectByType<DialogueSaveComponent>();
        private static Transform Root=>Object.FindFirstObjectByType<BranchesLayoutSaveMigration>().transform;
        private static WorldMechanismPresentation DrainMotion=>Root.Find("Sfogo Sepolto").GetComponent<WorldMechanismPresentation>();
        private static ContextualWorldInteractable Action(string id)=>Root.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(a=>a.InteractionId==id.ToLowerInvariant());
        private static WorldPickupInteractable Pickup(string id)=>Root.GetComponentsInChildren<WorldPickupInteractable>(true).Single(p=>p.PickupId==id);
        private static Renderer Water=>Root.Find("Sfogo Sepolto/Acqua mobile dello Sfogo").GetComponent<Renderer>();
        private static bool Drained=>World.IsInteractionCompleted(BranchesLayoutSaveMigration.DrainId);
        private static bool GateBlocked=>Root.GetComponentsInChildren<BoxCollider>(true).Single(c=>c.name==VeinsBranchesBuilder.WaterBarrierName).enabled;
        private static IEnumerator Finish()=>VeinsDungeonPlayModeChecks.FinishActivity();
        public static IEnumerator Verify()
        {
            Directory.CreateDirectory("Library/BranchesChecks");yield return Input.Delay(.5f);
            Require(World.IsEncounterDefeated("gf01_veins_patrol")&&History.HasCompleted("gf01_veins_collector_view"),"The branch fixture was not earned after patrol/D06.");
            Require(!Drained&&!Pickup(Core).IsCollected&&!Pickup(Chest).IsCollected,"The baseline already contains branch rewards.");
            Require(Save.SaveNow(),"Could not save the earned branch baseline.");var baseline=GameSaveManager.Load(Save.ActiveSlotIndex);
            yield return Move(-3,11);yield return Move(16,11);yield return Move(16,16);yield return Move(11.5f,16);yield return Move(6,16);
            Require(Player.transform.position.y>-.1f,"The native steps did not reach the observation alcove.");
            var hits=Physics.RaycastAll(new Vector3(6,1.7f,16),Vector3.back,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Where(h=>h.collider.GetComponentInParent<PlayerMotor>()==null&&h.collider.GetComponentInParent<CompanionFollower>()==null);
            Require(!hits.Any(),"The new observation window remains blocked by old wall geometry.");
            yield return Capture("Observation");yield return Reload("observation alcove");
            yield return Push(new Vector3(6,0,12));Require(Player.transform.position.z>14.9f,"Player crossed the observation parapet.");
            yield return Move(6,16);yield return Move(16,16);yield return Move(16,11);yield return Move(19,11);yield return Move(19,2);yield return Move(19,-6);
            yield return Move(25,-6);yield return Move(33,-6);yield return Capture("DryStore");yield return Reload("before B3");
            int bandages=Inventory.GetQuantity("linen_bandage");string party=JsonUtility.ToJson(Snapshot().party);int bronze=Snapshot().bronze;
            yield return VeinsDungeonPlayModeChecks.Interact(Chest,true);Require(Inventory.GetQuantity("linen_bandage")==bandages+1,"B3 did not grant exactly one bandage.");
            yield return Input.Delay(.6f);
            Require(Pickup(Chest).GetComponent<WorldChestPresentation>().OpeningSoundsPlayed==1,"Native B3 opening did not produce exactly one sound.");
            Require(Snapshot().bronze==bronze&&JsonUtility.ToJson(Snapshot().party)==party,"B3 granted currency or changed the Party.");
            yield return Reload("B3 collected");yield return VeinsDungeonPlayModeChecks.Activate(Pickup(Chest));yield return Finish();
            Require(Pickup(Chest).GetComponent<WorldChestPresentation>().OpeningSoundsPlayed==0,"Reloading or repeating the collected B3 replayed its sound.");
            Require(Inventory.GetQuantity("linen_bandage")==bandages+1,"Repeated B3 granted another bandage.");
            yield return Move(25,-6);yield return Move(19,-6);yield return Move(8,-8);yield return Move(8,-22.2f);
            yield return Capture("ReserveClosed");yield return Reload("closed reserve");
            yield return Move(8.8f,-22.2f);yield return Capture("ReserveRampFlooded");
            var drainSound=Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None).Single(a=>a.name=="Sfogo - draining water SFX");
            Debug.Log("DRAIN AUDIO PROBE: target="+drainSound.TargetVolume+"; playing="+drainSound.Source.isPlaying+
                "; active="+drainSound.isActiveAndEnabled+"; renderer="+Water.enabled+"/"+Water.gameObject.activeInHierarchy+
                "; bounds="+Water.bounds+"; player="+Player.transform.position+"; ready="+GameSaveSession.IsGameplayReady+
                "; restoring="+GameSaveSession.IsRestoring+"; drained="+Drained+"; cleared="+Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared)+
                "; listener="+AudioListener.pause+"/"+AudioListener.volume);
            yield return Input.Wait(()=>drainSound.TargetVolume>0&&drainSound.Source.isPlaying,"Flooded reserve water is inaudible.",3);
            Require(GateBlocked&&!Pickup(Core).CanInteract(Player.gameObject),"The submerged chest or descent is available before the drain.");
            yield return Move(10,-22.2f);yield return Push(new Vector3(10,-4,-26));Require(Player.transform.position.z> -23,"Closed basin descent allowed entering water.");
            yield return Move(10,-22.2f);yield return Move(12,-22.2f);
            yield return FailedWrite(Action(BranchesLayoutSaveMigration.DrainId),()=>!Drained&&GateBlocked,"drain");
            yield return VeinsDungeonPlayModeChecks.Activate(Action(BranchesLayoutSaveMigration.DrainId));
            Require(Drained&&DrainMotion.IsAnimating&&GateBlocked,"Drain did not animate while keeping descent blocked.");
            var gate=Root.Find("Sfogo Sepolto/"+VeinsBranchesBuilder.WaterBarrierName);var gatePosition=gate.position;
            Require(gate.GetComponentsInChildren<Renderer>(true).Length==0&&Root.Find("Sfogo Sepolto/VeinsReserveGate")==null,"The removed grate remains visible or duplicated.");
            yield return Input.Delay(.6f);
            Require(GateBlocked&&Vector3.Distance(gate.position,gatePosition)<.001f&&gate.GetComponent<BoxCollider>().bounds.max.y> -1.7f,"The safety blocker sank with the grate before draining finished.");
            Require(!History.HasCompleted("gf01_buried_reserve_discovery"),"Drain-first invented Perception dialogue completion.");
            yield return Input.Wait(()=>DialogueController.IsDialogueActive,"D10 did not start after draining.",5);
            yield return Input.Wait(()=>drainSound.TargetVolume==0&&!drainSound.Source.isPlaying,"The drained Sfogo kept emitting water below the floor.",3);
            Require(!DrainMotion.IsAnimating&&!GateBlocked,"D10 announced access before opening finished.");
            Require(Vector3.Distance(gate.position,gatePosition)<.001f,"The water barrier moved instead of only deactivating.");
            DialogueController.Instance.AbortDialogue();yield return Load(GameSaveManager.Load(Save.ActiveSlotIndex));
            drainSound=Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None).Single(a=>a.name=="Sfogo - draining water SFX");
            Require(drainSound.TargetVolume==0&&!drainSound.Source.isPlaying,"Loading the drained reserve restarted its water loop.");
            Require(History.HasCompleted("gf01_buried_reserve_panel"),"Interrupted D10 did not resume and complete.");
            Require(Water.transform.position.y< -4.4f,"Drain did not lower its water below the basin bed.");
            Require(!Action(ChapterOneVeinsContentBuilder.BuriedDiscoveryId).CanInteract(Player.gameObject),"Drain-first can still announce a submerged chest.");
            yield return Finish();yield return Move(8.8f,-22.2f);yield return Capture("ReserveRampDry");
            yield return Move(12,-22.2f);
            yield return Capture("ReserveDrained");CheckOtherWater();yield return BasinEdges();
            yield return Move(10,-22.2f);yield return Move(10,-27.6f);yield return Move(8,-27.6f);
            Require(Player.transform.position.y< -3.9f,"Player did not descend natively to the basin floor.");
            yield return FailedWrite(Pickup(Core),()=>!Pickup(Core).IsCollected,"B2");
            int cores=Inventory.GetQuantity("vein_core");yield return VeinsDungeonPlayModeChecks.Interact(Core,true);
            Require(Inventory.GetQuantity("vein_core")==cores+1,"B2 did not grant exactly one core.");
            yield return Capture("ReserveBed");yield return Reload("B2 on the drained bed");yield return VeinsDungeonPlayModeChecks.Activate(Pickup(Core));yield return Finish();
            Require(Inventory.GetQuantity("vein_core")==cores+1,"Repeated B2 granted another core.");
            yield return Move(8,-27.6f);yield return Move(10,-27.6f);yield return Move(10,-22.2f);yield return Move(8,-22.2f);yield return Move(8,-8);
            var completed=Snapshot();

            // Independent native order from the same earned baseline, not forged victories or completion flags.
            yield return Load(Clone(baseline));yield return Move(8,-8);yield return Move(8,-22.2f);yield return Move(3.8f,-22.2f);yield return Move(3.8f,-25.3f);
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            Require(History.HasCompleted("gf01_buried_reserve_discovery")&&!Drained,"Perception incorrectly drains or skips its dialogue.");
            Require(Root.Find("Sfogo Sepolto/Riserva percepita").GetComponentsInChildren<LineRenderer>().Any(l=>l.gameObject.activeInHierarchy),"Perception did not reveal the chest outline.");
            yield return Capture("ReservePerceived");yield return Reload("Perception without drain");
            var discovery=Action(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            Require(!discovery.IsPerceptionPreviewVisible&&discovery.IsCompleted,"Loading replayed the preview or lost discovery.");
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            Require(discovery.IsPerceptionPreviewVisible,"Completed Perception cannot be shown again.");
            Require(Save.LoadActiveSlot(),"In-place restore failed during the preview.");yield return null;
            Require(!discovery.IsPerceptionPreviewVisible&&discovery.IsCompleted&&!Drained,"In-place restore retained the transient preview or lost discovery.");
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            yield return Input.Delay(4.3f);
            Require(!discovery.IsPerceptionPreviewVisible&&discovery.IsCompleted&&!Drained,"The preview did not expire independently of progress.");
            yield return VeinsDungeonPlayModeChecks.Interact(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            discovery.enabled=false;yield return null;Require(!discovery.IsPerceptionPreviewVisible,"Disabled Perception left its outline visible.");
            discovery.enabled=true;yield return null;Require(!discovery.IsPerceptionPreviewVisible&&discovery.IsCompleted,"Re-enabling Perception replayed or lost discovery.");
            yield return Move(3.8f,-22.2f);yield return Move(12,-22.2f);yield return VeinsDungeonPlayModeChecks.Interact(BranchesLayoutSaveMigration.DrainId);
            yield return Input.Wait(()=>!DrainMotion.IsAnimating,"Drain after Perception never finished.",5);yield return Finish();
            Require(!GateBlocked&&Root.Find("Sfogo Sepolto/Riserva percepita").GetComponentsInChildren<LineRenderer>(true).All(l=>!l.gameObject.activeInHierarchy),"Draining left the temporary outline or safety gate active.");
            yield return Move(10,-22.2f);yield return Move(10,-27.6f);yield return Move(8,-27.6f);yield return VeinsDungeonPlayModeChecks.Interact(Core,true);
            yield return Move(8,-27.6f);yield return Move(10,-27.6f);yield return Move(10,-22.2f);yield return Move(8,-22.2f);yield return Move(8,-8);CheckOtherWater();

            // Capacity fixture only: the actual B3 interaction and pending reward delivery remain native.
            var full=Clone(baseline);full.inventory.RemoveAll(i=>i.itemId=="linen_bandage");
            int max=Inventory.FindDefinition("linen_bandage").MaximumQuantity;full.inventory.Add(new InventoryItemSaveData{itemId="linen_bandage",quantity=max});
            yield return Load(full);yield return Move(19,-7);yield return Move(25,-6);yield return Move(33,-6);
            yield return VeinsDungeonPlayModeChecks.Interact(Chest,true);
            Require(Inventory.GetQuantity("linen_bandage")==max&&Inventory.PendingRewards.Any(i=>i.itemId=="linen_bandage"&&i.quantity==1),"Full B3 reward was lost instead of queued.");
            yield return Reload("B3 pending at full capacity");Require(Inventory.RemoveItem("linen_bandage",1),"Could not free the private capacity fixture slot.");
            yield return Input.Wait(()=>Inventory.PendingRewards.All(i=>i.itemId!="linen_bandage"),"Pending bandage was not delivered after freeing space.",5);
            Require(Inventory.GetQuantity("linen_bandage")==max,"Pending delivery paid the wrong quantity.");yield return Reload("B3 pending delivered once");
            yield return Load(completed);
            foreach(var p in new[]{new Vector3(8,-3,-26),new Vector3(30,-1.5f,-14),new Vector3(16,0,23)})
            {
                var legacy=Clone(completed);legacy.customData.RemoveAll(e=>e.key==BranchesLayoutSaveMigration.VersionKey);legacy.player.position=new SerializableVector3(p);
                legacy.checkpoint=new CheckpointSaveData{valid=true,checkpointId="branch_legacy",sceneName=legacy.sceneName,position=legacy.player.position};
                if(p.x==8)legacy.customData.RemoveAll(e=>e.key=="world.exploration.interaction."+BranchesLayoutSaveMigration.DrainId);
                yield return Load(legacy,false);
                var safe=p.z>=14?BranchesLayoutSaveMigration.SafeObservation:p.x>=22?BranchesLayoutSaveMigration.SafeStore:BranchesLayoutSaveMigration.SafeReserve;
                Require(Vector3.Distance(Player.transform.position,safe)<.4f&&Vector3.Distance(Snapshot().checkpoint.position.ToVector3(),safe)<.01f,"Legacy branch position/checkpoint was not recovered.");
            }
            yield return Load(completed);
            Debug.Log("BRANCHES VERIFIED: earned patrol/D06 snapshot; native G/H/S traversal and follower; supported window/parapet; drain-first and Perception-first, delayed/interrupted D10; gate and local water; actual failed drain/B2 writes and UI retry; unique B2/B3, private full-capacity pending/release, native/legacy save/load and three picture widths. No new integral C1, post-Dam route or physical controller test.");
        }
        private static IEnumerator Move(float x,float z)
        {
            float limit=Time.unscaledTime+25;try{while(Vector2.Distance(new Vector2(Player.transform.position.x,Player.transform.position.z),new Vector2(x,z))>.22f){Require(Time.unscaledTime<limit,"Branch movement blocked at "+Player.transform.position+" toward "+x+","+z);Require(!CombatController.IsCombatActive&&!DialogueController.IsDialogueActive,"Free branch movement triggered an activity.");VeinsCameraMotionProbe.SampleFrame(Player);Input.MoveTowards(Player,new Vector3(x,0,z),true);Require(Player.transform.position.y> -4.5f,"Player fell below the branch floor.");yield return null;}}finally{Input.StopMovement();}
            yield return Input.Delay(.35f);var follower=Object.FindFirstObjectByType<CompanionFollower>();Require(follower!=null&&Vector3.Distance(Player.transform.position,follower.transform.position)<4.5f,"Jonah was stranded in a branch at "+follower?.transform.position+"; leader="+Player.transform.position);
        }
        private static IEnumerator Push(Vector3 target){float end=Time.unscaledTime+.8f;try{while(Time.unscaledTime<end){Input.MoveTowards(Player,target,true);yield return null;}}finally{Input.StopMovement();}yield return Input.Delay(.2f);}
        private static IEnumerator BasinEdges()
        {
            yield return Move(12,-26.25f);yield return Push(new Vector3(8,-3,-26.25f));Require(Player.transform.position.x>11,"East reserve curb can be crossed.");CheckRim();
            yield return Move(12,-29.5f);yield return Move(8,-29.5f);yield return Push(new Vector3(8,-3,-26.25f));Require(Player.transform.position.z< -28.25f,"South reserve curb can be crossed.");CheckRim();
            yield return Move(3.8f,-29.5f);yield return Move(3.8f,-26.25f);yield return Push(new Vector3(8,-3,-26.25f));Require(Player.transform.position.x<5,"West reserve curb can be crossed.");CheckRim();
            yield return Move(3.8f,-22.2f);yield return Move(8,-22.2f);yield return Push(new Vector3(8,-3,-26.25f));Require(Player.transform.position.z> -24.25f,"North reserve curb can be crossed outside the descent.");CheckRim();yield return Move(8,-22.2f);
        }
        private static void CheckRim(){Require(Player.transform.position.y> -3.3f,"Player fell from a reserve bank.");Require(!ReferenceEquals(Player.GetComponent<PlayerInteraction>().RefreshTarget(),Pickup(Core)),"B2 can be opened remotely from a reserve bank.");}
        private static IEnumerator FailedWrite(IInteractable action,Func<bool> rolledBack,string label)
        {
            Require(Save.SaveNow(),"Could not persist before failure probe "+label);string file=GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex),temp=file+".tmp",disk=File.ReadAllText(file),before=Resources(Snapshot());
            Directory.CreateDirectory(temp);try{yield return VeinsDungeonPlayModeChecks.Activate(action);yield return Input.Delay(.2f);Require(rolledBack()&&File.ReadAllText(file)==disk&&Resources(Snapshot())==before,"Failed "+label+" leaked progress/rewards.");}finally{Directory.Delete(temp);}
        }
        private static IEnumerator Capture(string name)
        {
            yield return Input.Delay(.6f);
            var camera=Camera.main.GetComponent<ZoneCameraController>();float distance=camera.CurrentCameraDistance;
            foreach(var s in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/BranchesChecks/"+name+s.x+".png",s.x,s.y,beforeRead:()=>
                {
                    if(name!="Observation"&&!name.StartsWith("ReserveRamp",StringComparison.Ordinal))return;
                    var foot=Camera.main.WorldToViewportPoint(Player.transform.position);
                    Require(foot.z>0&&foot.x>.02f&&foot.x<.98f&&foot.y>.02f&&foot.y<.9f,"Observation framing clips Kaelo's feet at "+s+": "+foot);
                });
            Require(distance>1.5f,"Branch camera too close at "+name+": "+distance+", profile="+camera.ActiveProfile.name);
        }
        private static void CheckOtherWater(){var pool=Object.FindFirstObjectByType<ColonyLayoutSaveMigration>().transform.Find("Acqua della colonia");Require(pool.gameObject.activeInHierarchy&&Mathf.Abs(pool.position.y+3)<.01f,"Sfogo drained the independent colony reserve.");}
        private static IEnumerator Reload(string label){Require(Save.SaveNow(),"Branch save failed: "+label);yield return Load(GameSaveManager.Load(Save.ActiveSlotIndex));Debug.Log("BRANCH SAVE/LOAD VERIFIED: "+label);}
        private static IEnumerator Load(GameSaveData data,bool valid=true)
        {
            Require(data!=null&&GameSaveManager.Save(data),"Could not stage private branch save.");var before=Clone(data);var old=Save;LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(()=>Save!=old&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Branch load timed out.",30);yield return Finish();yield return Input.Delay(.3f);
            var after=Snapshot();Require(Resources(before)==Resources(after),"Branch load altered Party/resources.");
            Require(before.quests.Select(q=>JsonUtility.ToJson(q)).SequenceEqual(after.quests.Select(q=>JsonUtility.ToJson(q)))&&before.unlockedFlags.SequenceEqual(after.unlockedFlags),"Branch load changed quests or flags.");
            if(valid)Require(Vector3.Distance(Player.transform.position,before.player.position.ToVector3())<.4f,"Valid branch position moved on load.");
        }
        private static GameSaveData Snapshot()=>Save.CaptureCurrentStateSnapshot()??throw new InvalidOperationException("No stable branch snapshot.");
        private static GameSaveData Clone(GameSaveData data)=>JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
        private static string Resources(GameSaveData d)=>d.bronze+"|"+JsonUtility.ToJson(d.party)+"|"+string.Join("|",d.inventory.Select(i=>JsonUtility.ToJson(i)))+"|"+string.Join("|",d.customData.Where(e=>e.key.StartsWith("inventory.pending_reward.")).Select(e=>e.key+"="+e.value));
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
