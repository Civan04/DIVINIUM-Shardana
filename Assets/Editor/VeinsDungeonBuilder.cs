using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsDungeonBuilder
    {
        private static ExplorationStateSaveComponent state;
        private static PuzzleStateSaveComponent puzzles;
        private static CombatController combat;
        private static InventorySaveComponent inventory;
        private static QuestLogSaveComponent quests;
        private static Dictionary<string,DialogueAsset> dialogs;
        private static CombatContentCatalog catalog;
        private static Material waterMaterial;
        public static void BuildInIsolatedProject()
        {
            try
            {
                if(!CombatBalanceValidation.IsIsolatedProfile(Application.isBatchMode,Application.companyName,Application.productName))
                    throw new InvalidOperationException("Use the isolated verification project.");
                var scene=EditorSceneManager.OpenScene(ScenePath);
                if(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Any(t=>t.name==RootName))
                {Debug.Log("VEINS DUNGEON: existing Inspector layout preserved.");EditorApplication.Exit(0);return;}
                AssetDatabase.Refresh();ImportModels();waterMaterial=CreateWater();
                dialogs=VeinsDungeonDialogueBuilder.Build();
                state=Object.FindFirstObjectByType<ExplorationStateSaveComponent>();puzzles=Object.FindFirstObjectByType<PuzzleStateSaveComponent>();
                combat=Object.FindFirstObjectByType<CombatController>();inventory=Object.FindFirstObjectByType<InventorySaveComponent>();quests=Object.FindFirstObjectByType<QuestLogSaveComponent>();
                catalog=Require<CombatContentCatalog>(VeinsBestiaryContentBuilder.CatalogPath);
                Set(combat,"contentCatalog",catalog);Object.FindFirstObjectByType<PartyRosterComponent>().ConfigureCombatContentCatalog(catalog);
                var quest=VeinsDungeonDialogueBuilder.BuildQuest();var questCatalog=quests.Catalog;
                questCatalog.Configure(questCatalog.Quests.Concat(new[]{quest}).Distinct().ToArray());EditorUtility.SetDirty(questCatalog);
                var old=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Veins Greybox");
                var root=Group(old.parent,RootName);
                root.gameObject.AddComponent<StylizedWaterEnvironment>();
                var jonah=old.GetComponentsInChildren<CompanionFollower>(true).Single();jonah.transform.SetParent(root,true);
                var threshold=old.GetComponentInChildren<WorldStoryThreshold>();threshold.transform.SetParent(root,true);
                var exterior=Group(root.parent,"Esterno delle Bocche - raccordo conservato");
                foreach(var child in old.Cast<Transform>().ToArray())
                    if(child.name=="Suolo esterno delle Bocche"||child.name.Contains("della soglia")||child.name=="Confine definitivo delle Vene"||
                        child.name=="Arrivo esterno delle Bocche"||child.name.StartsWith("Panorama delle Bocche")||child.name.StartsWith("Crocevia e Sentiero"))
                        child.SetParent(exterior,true);
                exterior.position=VeinsLayoutSaveMigration.ExteriorOffset;
                Object.DestroyImmediate(old.gameObject);
                Geometry(root,waterMaterial);
                var player=Object.FindFirstObjectByType<PlayerMotor>();player.transform.position=new Vector3(-38,0,-44);
                foreach(var arrival in Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(arrival.ArrivalId=="veins_entry")arrival.transform.position=player.transform.position;
                state.gameObject.AddComponent<VeinsLayoutSaveMigration>();
                Intro(root,jonah,player);First(root);Collector(root);Gallery(root,jonah);NodeAndDam(root,threshold);
                ConfigureMapAndCamera(root,player);ConfigureLight(root);BattleStage(scene,root,player,jonah);
                foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    if(c.CompareTag("MainCamera")) {var urp=c.GetUniversalAdditionalCameraData();urp.requiresColorTexture=true;urp.requiresDepthTexture=true;}
                AddCredits();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the reconstructed dungeon.");
                Debug.Log("VEINS DUNGEON BUILT: new six-sector loop, three elevations, six encounters, four chests, native dialogues, preserved exterior and battle stage.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Intro(Transform parent,CompanionFollower follower,PlayerMotor player)
        {
            var root=Group(parent,"1 - Sotto l'Arena");
            follower.transform.SetParent(root,true);follower.transform.position=new Vector3(-35,0,-40);
            var npc=follower.GetComponent<NpcDialogueInteractable>();npc.Configure(dialogs["intro"]);
            var repeat=new ConditionalDialogueVariant();repeat.Configure(dialogs["follow"],Flag(GameProgressFlags.JonahJoined));npc.ConfigureVariants(new[]{repeat});
            Trigger(root,"Incontro con Jonah",new Vector3(-38,0,-44),new Vector3(10,3,8),dialogs["intro"],NotFlag(GameProgressFlags.JonahJoined));
            var door=Place(root,"VeinsParatia4",new Vector3(-44.5f,0,-40),90);
            var blocker=door.gameObject.AddComponent<BoxCollider>();blocker.center=Vector3.up*1.5f;blocker.size=new Vector3(4,3,.6f);
            Action(root,"Porta di servizio",new Vector3(-43,0,-40),"gf01_veins_service_door_inspection",false,Flag(GameProgressFlags.JonahJoined),"Esamina la porta",dialogs["door"],once:true);
            Gate(root,"Passaggio dopo il reclutamento",new Vector3(-38,0,-34),4,0,Flag(GameProgressFlags.JonahJoined));
            Place(root,"VeinsDebris",new Vector3(-42,0,-46));
            var hole=Place(root,"VeinsArch4",new Vector3(-38,3.4f,-47));hole.localScale=new Vector3(.9f,.65f,1);
        }
        private static void First(Transform parent)
        {
            var root=Group(parent,"2 - Primo Battito e pattuglia");
            var partition=Place(root,"VeinsWall4",new Vector3(-42,0,-23),90,new Vector3(1.5f,1,1));
            var solid=partition.gameObject.AddComponent<BoxCollider>();solid.center=Vector3.up*1.6f;solid.size=new Vector3(4,3.2f,.6f);
            var outline=Group(root,"Contorni del vano di servizio");
            Place(outline,"VeinsConsole",new Vector3(-45,0,-22));
            Action(root,"Punto di Percezione",new Vector3(-40,0,-24),ChapterOneVeinsContentBuilder.FirstDiscoveryId,true,
                Flag(GameProgressFlags.JonahJoined),"Percezione abissale - esamina la parete",dialogs["first_seen"],outline.gameObject);
            Action(root,"Comando di riarmo",new Vector3(-45,0,-22),ChapterOneVeinsContentBuilder.FirstBattitoId,false,
                Done(ChapterOneVeinsContentBuilder.FirstDiscoveryId),"Riarma il collegamento",dialogs["first_ready"],flag:GameProgressFlags.VeinsPatrolActive);
            Gate(root,"Sigillo del Primo Battito",new Vector3(-29,0,-22),4,90,Done(ChapterOneVeinsContentBuilder.FirstBattitoId));
            Chest(root,"B1 - Fasce di lino",new Vector3(-21,-1.5f,-15),ChapterOneVeinsContentBuilder.BandageReserveId,"linen_bandage",2,
                Done(ChapterOneVeinsContentBuilder.FirstBattitoId),dialogs["bandages"]);
            Encounter(root,"Veins Patrol","gf01_veins_patrol",new Vector3(-16,-1.5f,-18),new Vector3(-22,-1.5f,-20),
                Done(ChapterOneVeinsContentBuilder.FirstBattitoId),dialogs["patrol"],new Vector3(8,3,3));
            Gate(root,"Passaggio della Pattuglia",new Vector3(-10,-1.5f,-18),4,90,Won("gf01_veins_patrol"));
        }
        private static void Collector(Transform parent)
        {
            var root=Group(parent,"3 - Grande Collettore e rami laterali");
            Trigger(root,"Primo affaccio sul Collettore",new Vector3(-2,-1.5f,-8),new Vector3(4,3,2),dialogs["collector"],Won("gf01_veins_patrol"));
            var hostile=Encounter(root,"Difesa della colonia","gf01_veins_colony",new Vector3(-20,-3,3),new Vector3(-14,-2.5f,4),
                All(Won("gf01_veins_patrol"),NotWon("gf01_veins_blob")),dialogs["colony_defense"],new Vector3(3,3,6),dialogs["colony_retreat"]);
            var peaceful=Group(root,"Colonia viva - nessun respawn",new Vector3(-19,-3,7));
            var profile=Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
            for(int i=0;i<2;i++)
            {
                var actor=Group(peaceful,"Slime pacifico "+i,new Vector3(i*1.1f,0,0));
                var body=actor.gameObject.AddComponent<CapsuleCollider>();body.center=Vector3.up*.8f;body.height=1.6f;body.radius=.25f;
                var slimeVisual=JonahSpriteBuilder.CreateVisual(CharacterPlaceholderBuilder.VisualPrefix+"Slime",profile,actor,Vector3.back,true);
                slimeVisual.transform.SetParent(actor,false);
            }
            peaceful.gameObject.AddComponent<WorldMechanismPresentation>().Configure(Any(Won("gf01_veins_colony"),Won("gf01_veins_blob")),state,Array.Empty<MovingMechanismPart>(),visibleWhenOpen:new[]{peaceful.GetChild(0).gameObject,peaceful.GetChild(1).gameObject});
            var service=Group(root,"Cure della colonia",new Vector3(-19,-3,7));
            var trigger=service.gameObject.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=.6f;
            var restRoot=Group(service,"Servizio recupero - nessun trigger diretto");var rest=restRoot.gameObject.AddComponent<WorldRestSiteInteractable>();
            rest.Configure("gf01_veins_colony_rest",WorldText("colony.name","la vasca dei Limarra"),Object.FindFirstObjectByType<PartyRosterComponent>(),Object.FindFirstObjectByType<GameSaveSession>(),true);
            rest.ConfigureCompletion(All(Won("gf01_veins_blob"),QuestComplete()),state,"");
            service.gameObject.AddComponent<VeinsColonyService>().Configure(state,dialogs["peace_defended"],dialogs["peace_first"],dialogs["heal"],rest);
            Encounter(root,"Blob nel canale","gf01_veins_blob",new Vector3(-24,-3,23),new Vector3(-24,-3,17),
                Won("gf01_veins_patrol"),dialogs["blob"],new Vector3(4,3,2),dialogs["blob_won"]);
            Trigger(root,"Ritorno alla vasca suggerito",new Vector3(-24,-3,23),new Vector3(10,3,8),dialogs["blob_return"],
                All(Won("gf01_veins_blob"),QuestActive()));
            var sfogo=Group(root,"Sfogo Sepolto");
            var water=Water(sfogo,"Acqua Sfogo",new Vector3(8,-2.5f,-26.5f),new Vector2(8,5),waterMaterial);
            var waterBlock=Box(water,"Vasca non attraversabile prima dello scarico",Vector3.up*.4f,new Vector3(8,.8f,5));
            var visual=Group(sfogo,"Riserva percepita");Place(visual,"VeinsChestLid",new Vector3(8,-2.9f,-26));
            Action(sfogo,"Percezione della riserva",new Vector3(3,-3,-26),ChapterOneVeinsContentBuilder.BuriedDiscoveryId,true,
                All(Won("gf01_veins_patrol"),NotDone(ChapterOneVeinsContentBuilder.DrainId)),"Percezione abissale - osserva la vasca",dialogs["buried_seen"],visual.gameObject);
            Action(sfogo,"Scarico di manutenzione",new Vector3(12,-3,-22),ChapterOneVeinsContentBuilder.DrainId,false,
                Won("gf01_veins_patrol"),"Apri lo scarico",dialogs["drain"]);
            sfogo.gameObject.AddComponent<WorldMechanismPresentation>().Configure(Done(ChapterOneVeinsContentBuilder.DrainId),state,Array.Empty<MovingMechanismPart>(),visibleWhenClosed:new[]{water.gameObject});
            Chest(sfogo,"B2 - Nucleo delle Vene",new Vector3(8,-3.8f,-26),ChapterOneVeinsContentBuilder.CorePickupId,"vein_core",1,Done(ChapterOneVeinsContentBuilder.DrainId));
            Chest(root,"B3 - Deposito asciutto",new Vector3(31,-1.5f,-15),"gf01_veins_dry_chest","linen_bandage",1,Won("gf01_veins_patrol"));
            Place(root,"VeinsArch4",new Vector3(16,0,23));
        }
        private static void Gallery(Transform parent,CompanionFollower follower)
        {
            var root=Group(parent,"4 - Galleria delle Pressioni e ritorno");
            Trigger(root,"Esame della trave",new Vector3(35,-1.5f,8),new Vector3(2,3,4),dialogs["support_seen"],
                All(Won("gf01_veins_patrol"),NotDone(VeinsLayoutSaveMigration.SupportId)));
            var obstacle=Group(root,"Sostenere - appoggi stabili",new Vector3(39,-1.5f,8));obstacle.localRotation=Quaternion.Euler(0,90,0);
            var beam=Place(obstacle,"VeinsSupportBeam",new Vector3(0,.9f,0));
            foreach(float x in new[]{-1.88f,1.88f})Place(obstacle,"VeinsBeamCradle",new Vector3(x,0,0));
            var blocker=Box(obstacle,"Blocco della trave",new Vector3(0,1.25f,0),new Vector3(4,2.5f,.65f));
            var motion=obstacle.gameObject.AddComponent<WorldMechanismPresentation>();
            motion.Configure(Done(VeinsLayoutSaveMigration.SupportId),state,new[]{new MovingMechanismPart {transform=beam,closedPosition=beam.localPosition,
                openPosition=new Vector3(0,2.7f,0),blocker=blocker}},.9f,blockDuringAnimation:true);
            var point=Group(root,"Posizione Sostenere Jonah",new Vector3(37.9f,-1.5f,7));
            var action=Group(root,"Sostenere la trave",new Vector3(37.8f,-1.5f,8));
            var trigger=action.gameObject.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=.5f;
            var support=action.gameObject.AddComponent<CompanionSupportInteractable>();support.Configure(follower,state,motion,point,
                WorldText("support.prompt","Sostenere"),WorldText("support.complete","Trave sostenuta."),WorldText("support.unavailable","Serve Jonah accanto alla trave."),WorldText("support.failed","Impossibile salvare. La trave resta sugli appoggi: interagisci per riprovare."));support.ConfigureLayoutMigration(false);
            Trigger(root,"Reazione a Sostenere",new Vector3(40,-1.5f,8),new Vector3(2,3,4),dialogs["support_done"],Done(VeinsLayoutSaveMigration.SupportId));
            Action(root,"Comando delle paratie",new Vector3(48,-1.5f,8),ChapterOneVeinsContentBuilder.GalleryId,false,
                All(Won("gf01_veins_patrol"),Done(VeinsLayoutSaveMigration.SupportId)),"Ripristina le paratie",dialogs["gallery"]);
            Gate(root,"Galleria delle Pressioni",new Vector3(50,-1.5f,10),4,0,Done(ChapterOneVeinsContentBuilder.GalleryId));
            Trigger(root,"Ingresso interno del ritorno",new Vector3(32,0,24),new Vector3(3,3,4),dialogs["shortcut_seen"],Done(ChapterOneVeinsContentBuilder.GalleryId));
            var returnRoot=Group(root,"Ingranaggio di Ritorno",new Vector3(30,0,20));
            var closed=Place(returnRoot,"VeinsParatia4",Vector3.zero);var collision=closed.gameObject.AddComponent<BoxCollider>();collision.center=Vector3.up*1.5f;collision.size=new Vector3(4,3,.6f);
            var lever=Place(returnRoot,"VeinsConsole",new Vector3(0,0,2));var leverTrigger=lever.gameObject.AddComponent<SphereCollider>();leverTrigger.isTrigger=true;leverTrigger.radius=.6f;
            var shortcut=returnRoot.gameObject.AddComponent<WorldShortcutInteractable>();shortcut.Configure(ChapterOneVeinsContentBuilder.ReturnShortcutId,
                WorldText("shortcut.name","Ingranaggio di Ritorno"),state,lever,closed.gameObject,null,new Collider[]{collision},new Collider[]{leverTrigger});
            shortcut.ConfigureAccess(Done(ChapterOneVeinsContentBuilder.GalleryId),WorldText("shortcut.open","Aziona il verricello"),
                WorldText("shortcut.done","Il passaggio torna al Collettore."),WorldText("shortcut.repeat","La paratia \u00e8 gi\u00e0 aperta."),dialogs["shortcut"],innerSideOnly:true);
            Encounter(root,"Posto di blocco",ChapterOneVeinsContentBuilder.CheckpointId,new Vector3(50,0,35),new Vector3(50,0,30),
                Done(ChapterOneVeinsContentBuilder.GalleryId),dialogs["checkpoint"],new Vector3(12,3,2));
            Gate(root,"Passaggio del Posto di blocco",new Vector3(50,0,40),12,0,Won(ChapterOneVeinsContentBuilder.CheckpointId));
            var chest=ChestVisual(root,"B4 - Baule infestato",new Vector3(65,0,45),out Transform lid);
            var actor=chest.gameObject.AddComponent<WorldEncounterActor>();actor.Configure(VeinsBestiaryContentBuilder.LegacySlotId,catalog.FindEncounter(VeinsBestiaryContentBuilder.LegacySlotId),WorldEncounterTriggerMode.Interaction,true,state,combat,chest,Group(chest,"Contenuto infestato"));
            actor.ConfigureAccess(Won(ChapterOneVeinsContentBuilder.CheckpointId),returnPoint:Group(root,"Ritorno sicuro B4",new Vector3(60,0,44)));
            actor.ConfigureConfirmation(dialogs["chest"]);
            chest.gameObject.AddComponent<WorldChestPresentation>().Configure(state,VeinsBestiaryContentBuilder.LegacySlotId,lid,true);
            var chestCollision=chest.Find("Collisione del contenitore");
            chestCollision.SetParent(root,true);chestCollision.name="Collisione permanente del baule B4";
        }
        private static void NodeAndDam(Transform parent,WorldStoryThreshold threshold)
        {
            var root=Group(parent,"5 - Nodo delle Tre Correnti");
            var outline=Group(root,"Corridoio percepito");
            Place(outline,"VeinsLamp",new Vector3(26,-1.5f,52));Place(outline,"VeinsLamp",new Vector3(26,-1.5f,64));
            Action(root,"Percezione del corridoio",new Vector3(48,-1.5f,51),ChapterOneVeinsContentBuilder.NodeDiscoveryId,true,
                Won(ChapterOneVeinsContentBuilder.CheckpointId),"Percezione abissale - osserva il tratto crollato",dialogs["node_seen"],outline.gameObject);
            var command=Action(root,"Comando del collettore",new Vector3(40,-1.5f,67),ChapterOneVeinsContentBuilder.NodeId,false,
                Done(ChapterOneVeinsContentBuilder.NodeDiscoveryId),"Riapri il collettore",dialogs["node"]);
            command.ConfigureLegacyPuzzleCompletion(ChapterOneVeinsContentBuilder.NodeId,puzzles);
            Gate(root,"Accesso alla Galleria dei Sigilli",new Vector3(36,-1.5f,70),4,0,Solved(ChapterOneVeinsContentBuilder.NodeId));
            var final=Group(parent,"6 - Bocche, Diga e soglia esterna");
            Encounter(final,"Presidio delle Bocche",ChapterOneVeinsContentBuilder.OutletGuardId,new Vector3(0,-1.5f,61),new Vector3(0,-1.5f,70),
                Solved(ChapterOneVeinsContentBuilder.NodeId),dialogs["outlet"],new Vector3(14,3,2));
            Gate(final,"Accesso al Presidio delle Bocche",new Vector3(-10,-1.5f,60),4,90,Won(ChapterOneVeinsContentBuilder.OutletGuardId));
            Trigger(final,"Avvicinamento alla Diga",new Vector3(-18,-3,60),new Vector3(3,3,4),dialogs["dam_seen"],Won(ChapterOneVeinsContentBuilder.OutletGuardId));
            var requirements=All(Flag(GameProgressFlags.JonahJoined),Done(ChapterOneVeinsContentBuilder.FirstBattitoId),Won("gf01_veins_patrol"),
                Done(ChapterOneVeinsContentBuilder.GalleryId),Won(ChapterOneVeinsContentBuilder.CheckpointId),Solved(ChapterOneVeinsContentBuilder.NodeId),Won(ChapterOneVeinsContentBuilder.OutletGuardId));
            var opening=Gate(final,"Diga delle Bocche",new Vector3(-32,-3,71),4,0,Done(ChapterOneVeinsContentBuilder.DamId));
            var dam=Action(final,"Final Dam Controls",new Vector3(-29,-3,66),ChapterOneVeinsContentBuilder.DamId,false,requirements,"Apri le Bocche",dialogs["dam"]);
            dam.ConfigureRetainedCompletion(opening,WorldText("dam.failed","Impossibile salvare. L'apertura resta stabile: interagisci per riprovare."),
                requirements.Conditions.Select(c=>WorldText("dam.missing."+c.Key,"Ripristina gli impianti e supera i presidi prima di aprire le Bocche.")).ToArray());
            threshold.transform.position=new Vector3(-32,-3,84);threshold.GetComponent<BoxCollider>().size=new Vector3(4,3,1);
            threshold.transform.SetParent(final,true);
        }
        internal static StoryConditionSet One(StoryConditionKind kind,string id,bool negate=false)
        {var c=new StoryCondition();c.Configure(kind,id,configuredNegate:negate);var set=new StoryConditionSet();set.Configure(StoryConditionMatchMode.All,new[]{c});return set;}
        private static StoryConditionSet Done(string id)=>One(StoryConditionKind.EnvironmentalInteractionCompleted,id);
        private static StoryConditionSet NotDone(string id)=>One(StoryConditionKind.EnvironmentalInteractionCompleted,id,true);
        private static StoryConditionSet Won(string id)=>One(StoryConditionKind.EncounterDefeated,id);
        private static StoryConditionSet NotWon(string id)=>One(StoryConditionKind.EncounterDefeated,id,true);
        private static StoryConditionSet Flag(string id)=>One(StoryConditionKind.ProgressFlag,id);
        private static StoryConditionSet NotFlag(string id)=>One(StoryConditionKind.ProgressFlag,id,true);
        private static StoryConditionSet Solved(string id)=>One(StoryConditionKind.PuzzleSolved,id);
        private static StoryConditionSet QuestComplete()=>One(StoryConditionKind.QuestState,VeinsDungeonDialogueBuilder.QuestId);
        private static StoryConditionSet QuestActive()
        {var c=new StoryCondition();c.Configure(StoryConditionKind.QuestState,VeinsDungeonDialogueBuilder.QuestId,configuredQuestState:QuestSaveState.Active);var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,new[]{c});return s;}
        private static StoryConditionSet All(params StoryConditionSet[] sets)=>Combine(StoryConditionMatchMode.All,sets);
        private static StoryConditionSet Any(params StoryConditionSet[] sets)=>Combine(StoryConditionMatchMode.Any,sets);
        private static StoryConditionSet Combine(StoryConditionMatchMode mode,StoryConditionSet[] sets)
        {var c=new StoryConditionSet();c.Configure(mode,sets.SelectMany(s=>s.Conditions).ToArray());return c;}
        private static LocalizedWorldText WorldText(string id,string line)
        {ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ven26."+id,line,line);var t=new LocalizedWorldText();t.Configure("ven26."+id,line,line,"UI_Exploration");return t;}
        private static LocalizedGameText GameText(string line)
        {var t=new LocalizedGameText();t.Configure("",line,line);return t;}
        private static ContextualWorldInteractable Action(Transform parent,string name,Vector3 position,string id,bool perception,
            StoryConditionSet conditions,string prompt,DialogueAsset dialogue=null,GameObject outline=null,string flag=null,bool once=false)
        {
            var node=Group(parent,name,position);var collider=node.gameObject.AddComponent<SphereCollider>();collider.isTrigger=true;collider.radius=.55f;
            var action=node.gameObject.AddComponent<ContextualWorldInteractable>();action.Configure(id,perception,WorldText(id+".prompt",prompt),
                WorldText(id+".repeat",perception?"Il passaggio percepito resta riconoscibile.":"Il comando \u00e8 gi\u00e0 stato azionato."),conditions,state,flag,outline,dialogue,once);
            if(!perception)Place(node,"VeinsConsole",Vector3.zero);return action;
        }
        private static void Trigger(Transform parent,string name,Vector3 position,Vector3 size,DialogueAsset dialogue,StoryConditionSet conditions)
        {var collider=Box(parent,name,position+Vector3.up,size,true);collider.gameObject.AddComponent<WorldDialogueTrigger>().Configure(dialogue,conditions);}
        private static WorldMechanismPresentation Gate(Transform parent,string name,Vector3 position,float width,float yaw,StoryConditionSet conditions)
        {
            var root=Group(parent,name,position);root.localRotation=Quaternion.Euler(0,yaw,0);
            var part=Place(root,"VeinsParatia4",Vector3.zero,scale:new Vector3(width/4,1,1));
            var blocker=part.gameObject.AddComponent<BoxCollider>();blocker.center=Vector3.up*1.5f;blocker.size=new Vector3(4,3,.6f);
            var parts=new List<MovingMechanismPart>{new MovingMechanismPart {transform=part,closedPosition=Vector3.zero,openPosition=Vector3.up*3.3f,blocker=blocker}};
            if(name=="Galleria delle Pressioni")
            {
                var other=Place(root,"VeinsParatia4",new Vector3(0,1,4));var otherCollider=other.gameObject.AddComponent<BoxCollider>();
                otherCollider.center=Vector3.up*1.5f;otherCollider.size=new Vector3(4,3,.6f);
                parts.Add(new MovingMechanismPart {transform=other,closedPosition=other.localPosition,openPosition=other.localPosition+Vector3.up*3.3f,delay=.35f,blocker=otherCollider});
            }
            var motion=root.gameObject.AddComponent<WorldMechanismPresentation>();motion.Configure(conditions,state,parts.ToArray(),.8f,legacyOwner:puzzles,blockDuringAnimation:true);
            var gate=root.gameObject.AddComponent<StoryRouteGateInteractable>();gate.Configure(name,GameText(name),GameText("Il passaggio \u00e8 chiuso."),conditions,root,null,null,new Collider[]{blocker},Array.Empty<Collider>());
            return motion;
        }
        private static Transform ChestVisual(Transform parent,string name,Vector3 position,out Transform lid)
        {
            var root=Group(parent,name,position);Place(root,"VeinsChestBase",Vector3.zero);
            Box(root,"Collisione del contenitore",new Vector3(0,.275f,0),new Vector3(1.2f,.55f,.8f));
            var pivot=Group(root,"Cardine del coperchio",new Vector3(0,.55f,.4f));
            Place(pivot,"VeinsChestLid",new Vector3(0,0,-.4f));lid=pivot;
            var trigger=root.gameObject.AddComponent<SphereCollider>();trigger.radius=.65f;trigger.isTrigger=true;
            return root;
        }
        private static void Chest(Transform parent,string name,Vector3 position,string id,string item,int amount,StoryConditionSet conditions,DialogueAsset inspection=null)
        {
            var root=ChestVisual(parent,name,position,out Transform lid);var pickup=root.gameObject.AddComponent<WorldPickupInteractable>();
            pickup.Configure(id,item,amount,0,state,inventory,quests,configuredVisualRoot:root,configuredCriticalPickup:true);
            pickup.ConfigureAccess(conditions,WorldText("chest.capacity","Il contenuto non ricevuto resta da consegnare."));
            pickup.ConfigurePresentation(inspection,null,WorldText("chest.empty","Il baule \u00e8 vuoto."));
            var data=new SerializedObject(pickup);data.FindProperty("bobAmplitude").floatValue=0;data.FindProperty("rotationSpeed").floatValue=0;data.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.AddComponent<WorldChestPresentation>().Configure(state,id,lid);
        }
        private static WorldEncounterActor Encounter(Transform parent,string name,string id,Vector3 position,Vector3 safe,
            StoryConditionSet conditions,DialogueAsset approach,Vector3 triggerSize,DialogueAsset victory=null)
        {
            var root=Group(parent,name,position);var collider=root.gameObject.AddComponent<BoxCollider>();collider.isTrigger=true;collider.center=Vector3.up;collider.size=triggerSize;
            var visuals=Group(root,"Presenza visibile");var definition=catalog.FindEncounter(id);
            var mannequin=Require<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
            for(int i=0;i<definition.TotalEnemyCount;i++)
            {
                var bodyRoot=Group(visuals,"Corpo avversario "+i,new Vector3(i*1.1f,0,0));
                var body=bodyRoot.gameObject.AddComponent<CapsuleCollider>();body.center=Vector3.up*.8f;body.height=1.6f;body.radius=.25f;
                var visual=JonahSpriteBuilder.CreateVisual(CharacterPlaceholderBuilder.VisualPrefix+"Avversario",mannequin,bodyRoot,Vector3.back,true);
                visual.transform.SetParent(bodyRoot,false);
            }
            var actor=root.gameObject.AddComponent<WorldEncounterActor>();actor.Configure(id,definition,WorldEncounterTriggerMode.Contact,true,state,combat,root,visuals);
            actor.ConfigureAccess(conditions,approach,Group(parent,"Posizione sicura "+id,safe),victory);return actor;
        }
        private static void ConfigureMapAndCamera(Transform root,PlayerMotor player)
        {
            var map=Object.FindFirstObjectByType<MapSystemController>();
            var area=Get<MapAreaDefinition>(Data+"/VeinsMap.asset");
            area.Configure("gf01_veins_layout2",new Bounds(new Vector3(-4,0,36),new Vector3(160,24,176)),13,40,6,256,new Color(.035f,.055f,.045f));
            area.ConfigureIndoorCutaway(true);
            area.ConfigurePresentation("map.veins.name","Vene di Atlantide","Vene di Atlantide","map.veins.description","Canali sotto Atlantide.","Canali sotto Atlantide.");
            area.SetMarkers(Array.Empty<MapMarkerDefinition>());EditorUtility.SetDirty(area);Set(map,"areaDefinition",area);
            CalibrateWorldMap(area);
            var profile=Get<CameraProfile>(Data+"/ExplorationCamera.asset");profile.Configure(new Vector3(0,14,-8),new Vector3(0,1,0),50);EditorUtility.SetDirty(profile);
            var camera=Object.FindFirstObjectByType<ZoneCameraController>();camera.Configure(player.transform,profile);
            foreach(string id in new[]{"D","Q"})
            {
                var r=Regions.First(v=>v.id==id);var wide=Get<CameraProfile>(Data+"/Camera_"+id+".asset");wide.Configure(new Vector3(0,14,-16),Vector3.up,52);EditorUtility.SetDirty(wide);
                var zone=Box(root,"Inquadratura "+id,new Vector3(r.rect.center.x,r.y+1,r.rect.center.y),new Vector3(r.rect.width,6,r.rect.height),true);
                zone.gameObject.AddComponent<CameraZone>().Configure(wide,camera,10);
            }
        }
        public static void ApplyMapCalibrationInIsolatedProject()
        {
            if(Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
            CalibrateWorldMap(Require<MapAreaDefinition>(Data+"/VeinsMap.asset"));AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        private static void CalibrateWorldMap(MapAreaDefinition area)
        {
            var world=Require<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");
            var legacy=Require<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Veins.asset");
            var old=world.AreaPlacements.Single(p=>p.Area==legacy);
            if(!old.TryProject(new Vector3(0,0,-21),out Vector2 from)||!old.TryProject(new Vector3(0,0,35),out Vector2 to))
                throw new InvalidOperationException("Legacy world-map calibration missing.");
            var points=new[]{new Vector2(-38,-44),new Vector2(-38,-24),new Vector2(-17,-18),new Vector2(-2,-18),new Vector2(-2,2),
                new Vector2(40,8),new Vector2(50,24),new Vector2(50,42),new Vector2(50,51),new Vector2(26,51),new Vector2(26,67),
                new Vector2(36,67),new Vector2(36,74),new Vector2(0,74),new Vector2(0,60),new Vector2(-26,60),new Vector2(-32,84)};
            var segments=new List<WorldMapPositionSegment>();
            for(int i=1;i<points.Length;i++)segments.Add(new WorldMapPositionSegment(points[i-1],points[i],
                Vector2.Lerp(from,to,(i-1f)/(points.Length-1)),Vector2.Lerp(from,to,i/(points.Length-1f))));
            var serialized=new SerializedObject(world);var entries=serialized.FindProperty("areaPlacements");
            for(int i=0;i<entries.arraySize;i++)
            {
                var entry=entries.GetArrayElementAtIndex(i);if(entry.FindPropertyRelative("area").objectReferenceValue!=legacy)continue;
                var paths=entry.FindPropertyRelative("routeSegments");
                for(int j=0;j<paths.arraySize;j++)
                {
                    var path=paths.GetArrayElementAtIndex(j);var a=path.FindPropertyRelative("worldStart").vector2Value;
                    var b=path.FindPropertyRelative("worldEnd").vector2Value;if(a.y<37)continue;
                    var offset=new Vector2(VeinsLayoutSaveMigration.ExteriorOffset.x,VeinsLayoutSaveMigration.ExteriorOffset.z);
                    segments.Add(new WorldMapPositionSegment(a+offset,b+offset,path.FindPropertyRelative("mapStart").vector2Value,path.FindPropertyRelative("mapEnd").vector2Value));
                }
            }
            old.TryProject(new Vector3(0,0,37),out Vector2 exterior);
            segments.Add(new WorldMapPositionSegment(points.Last(),new Vector2(-32,88.6f),to,exterior));
            world.ConfigureAreaPlacements(world.AreaPlacements.Where(p=>p.Area!=area).Concat(new[]{new WorldMapAreaPlacement(area,segments)}));EditorUtility.SetDirty(world);
        }
        private static void ConfigureLight(Transform root)
        {
            var environment=Object.FindFirstObjectByType<WorldEnvironmentController>();
            var profile=Get<TimeOfDayProfile>(Data+"/VeinsNight.asset");
            profile.Configure("veins_night",TimeOfDayPhase.Night,WorldText("night","Notte"),.9f,new Vector3(55,-25,0),new Color(.62f,.76f,.67f),.45f,.6f,
                new Color(.40f,.47f,.43f),new Color(.27f,.34f,.29f),new Color(.16f,.21f,.18f),1,true,new Color(.035f,.06f,.045f),.006f,new Color(.018f,.028f,.023f));
            EditorUtility.SetDirty(profile);
            var data=new SerializedObject(environment);var profiles=data.FindProperty("timeOfDayProfiles");
            for(int i=0;i<profiles.arraySize;i++)if(profiles.GetArrayElementAtIndex(i).objectReferenceValue is TimeOfDayProfile old && old.Phase==TimeOfDayPhase.Night)profiles.GetArrayElementAtIndex(i).objectReferenceValue=profile;
            data.ApplyModifiedPropertiesWithoutUndo();
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=profile.AmbientSkyColor;RenderSettings.ambientEquatorColor=profile.AmbientEquatorColor;
            RenderSettings.ambientGroundColor=profile.AmbientGroundColor;RenderSettings.fog=true;RenderSettings.fogColor=profile.FogColor;RenderSettings.fogDensity=profile.FogDensity;
            var sun=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);
            sun.transform.rotation=Quaternion.Euler(profile.SunEulerAngles);sun.color=profile.SunColor;sun.intensity=profile.SunIntensity;sun.shadows=LightShadows.Soft;
        }
        private static void BattleStage(Scene scene,Transform root,PlayerMotor player,CompanionFollower follower)
        {
            var arena=EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            GameObject stageObject;
            try
            {
                var original=arena.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single();
                stageObject=Object.Instantiate(original.gameObject);SceneManager.MoveGameObjectToScene(stageObject,scene);
            }
            finally {EditorSceneManager.ClosePreviewScene(arena);}
            stageObject.name="Combat Stage - Vene (editable)";stageObject.transform.position=new Vector3(240,0,0);
            var stage=stageObject.GetComponent<CombatWorldStage>();var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ZoneCameraController>(true)).Single();
            var data=new SerializedObject(stage);data.FindProperty("sceneCamera").objectReferenceValue=camera.GetComponent<Camera>();data.FindProperty("explorationCamera").objectReferenceValue=camera;
            var visuals=root.GetComponentsInChildren<Renderer>(true).Concat(player.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
            var refs=data.FindProperty("explorationVisuals");refs.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];data.ApplyModifiedPropertiesWithoutUndo();Set(combat,"worldStage",stage);
            var set=Group(stageObject.transform,"Fondale - banchina del Collettore");
            BattleSurroundings(set);
            Place(set,"VeinsBridge4",new Vector3(0,0,2),scale:new Vector3(4,1,2));
            for(int x=-12;x<=12;x+=4){Place(set,"VeinsWall4",new Vector3(x,-1,11));Place(set,"VeinsPier",new Vector3(x,0,9));Place(set,"VeinsArch4",new Vector3(x,0,9));}
            Water(set,"Acqua Fondale",new Vector3(0,-.7f,7),new Vector2(28,8),waterMaterial);
            Water(set,"Fondo del canale di battaglia",new Vector3(0,-1.5f,7),new Vector2(28,8),Require<Material>(ChapterOneCellsArtBuilder.Folder+"/VeinsMossStone.mat"));
            var banks=Group(set,"Argini del canale di battaglia");
            foreach(float x in new[]{-14f,14f})foreach(float z in new[]{5f,9f})Place(banks,"VeinsBank4",new Vector3(x,0,z),90);
            foreach(float x in new[]{-12f,-8f,-4f,0f,4f,8f,12f})Place(banks,"VeinsBank4",new Vector3(x,0,11));
            foreach(float x in new[]{-12f,12f})Place(banks,"VeinsBank4",new Vector3(x,0,3));
            foreach(float x in new[]{-9f,9f})Place(banks,"VeinsBank4",new Vector3(x,0,3),scale:new Vector3(.5f,1,1));
            Lamp(set,new Vector3(-7,0,7),new Color(.95f,.72f,.44f),12,15);Lamp(set,new Vector3(7,0,7),new Color(.53f,.76f,.62f),10,15);
            var floor=Box(set,"Suolo dello scenario",new Vector3(0,-.2f,2),new Vector3(16,.4f,8));
        }
        private static void AddCredits()
        {
            foreach(string locale in new[]{"it","en"})
            {
                var table=Require<UnityEngine.Localization.Tables.StringTable>("Assets/Localization/Tables/UI_Credits/UI_Credits_"+locale+".asset");
                var entry=table.GetEntry("credits.body");const string line="Interactive Stylized Water - Mert Ozan Katipoglu - MIT";
                if(entry!=null&&!entry.Value.Contains(line)){entry.Value+="\n"+line;EditorUtility.SetDirty(table);}
            }
        }
    }
}
