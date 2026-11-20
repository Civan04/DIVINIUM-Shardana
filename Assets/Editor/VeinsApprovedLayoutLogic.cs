using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        private static ExplorationStateSaveComponent exploration;
        private static PuzzleStateSaveComponent puzzleState;
        private static CompanionFollower follower;
        private static Transform peacefulColony;
        private static readonly Dictionary<string,WorldMechanismPresentation> motions=new Dictionary<string,WorldMechanismPresentation>();
        private static StoryCondition C(StoryConditionKind kind,string id,bool negate=false){var c=new StoryCondition();c.Configure(kind,id,configuredNegate:negate);return c;}
        private static StoryConditionSet All(params StoryCondition[] c){var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,c);return s;}
        private static StoryCondition Done(string id)=>C(StoryConditionKind.EnvironmentalInteractionCompleted,id);
        private static LocalizedWorldText Text(string key,string value){key="veins.approved."+key;ChapterOneOpeningContentBuilder.AddText("UI_World",key,value,value);var t=new LocalizedWorldText();t.Configure(key,value,value);return t;}
        private static DialogueAsset Dialogue(string name)=>AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/"+name+".asset");
        private static BoxCollider TriggerBox(Transform parent,Vector3 size){var b=parent.gameObject.AddComponent<BoxCollider>();b.isTrigger=true;b.size=size;return b;}
        private static void Trigger(string name,DialogueAsset dialogue,float x,float y,StoryConditionSet condition,WorldMechanismPresentation wait=null,bool opening=false)
        {var t=Group(logicRoot,name,At(x,y)+Vector3.up);TriggerBox(t,new Vector3(4,3,4));var action=t.gameObject.AddComponent<WorldDialogueTrigger>();action.Configure(dialogue,condition);action.ConfigureMechanismWait(wait);action.ConfigureSceneOpening(opening);}
        public static void BuildInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                layout=ReadLayout();if(layout.revision!=9)throw new InvalidOperationException("Unexpected approved plan revision.");
                var scene=EditorSceneManager.OpenScene(ScenePath);
                var old=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                if(old.Find(LayoutName)!=null)throw new InvalidOperationException("Preserve the authored approved layout; an explicit new rebuild is required.");
                exploration=Object.FindFirstObjectByType<ExplorationStateSaveComponent>();puzzleState=Object.FindFirstObjectByType<PuzzleStateSaveComponent>();
                var retained=Group(old.parent,"Contenuti delle Vene conservati",Vector3.zero);
                follower=old.GetComponentInChildren<CompanionFollower>(true);follower.transform.SetParent(retained,true);
                var actors=old.GetComponentsInChildren<WorldEncounterActor>(true);foreach(var a in actors){a.transform.SetParent(retained,true);var s=new SerializedObject(a);var safe=s.FindProperty("safeReturnPoint").objectReferenceValue as Transform;if(safe!=null&&!safe.IsChildOf(a.transform))safe.SetParent(a.transform,true);}
                var pickups=old.GetComponentsInChildren<WorldPickupInteractable>(true);foreach(var v in pickups)v.transform.SetParent(retained,true);
                var colony=old.GetComponentInChildren<VeinsColonyService>(true);colony.transform.SetParent(retained,true);
                peacefulColony=old.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Colonia viva - nessun respawn");peacefulColony.SetParent(retained,true);
                var threshold=old.GetComponentInChildren<WorldStoryThreshold>(true);threshold.transform.SetParent(retained,true);
                var intro=old.GetComponentsInChildren<WorldDialogueTrigger>(true).Single(t=>t.name=="Incontro con Jonah");intro.transform.SetParent(retained,true);
                var service=old.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(t=>t.name=="Porta di servizio");service.transform.SetParent(retained,true);
                foreach(var legacy in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(v=>v is IGameSaveParticipant&&v.GetType().Name.Contains("Layout")&&v.GetType().Name.EndsWith("Migration",StringComparison.Ordinal)).ToArray())Object.DestroyImmediate(legacy);
                Object.DestroyImmediate(old.gameObject);
                var world=Group(retained.parent,RootName,Vector3.zero);retained.SetParent(world,true);
                logicRoot=Group(world,"Meccanismi e progressione conservata",Vector3.zero);
                ImportModels();Geometry(world);world.gameObject.AddComponent<StylizedWaterEnvironment>();motions.Clear();
                follower.transform.position=At(4.7f,177.7f)+Vector3.up*.03f;
                intro.transform.position=At(3.5f,178)+Vector3.up;intro.GetComponent<BoxCollider>().size=new Vector3(8,3,8);intro.ConfigureSceneOpening(true);
                service.transform.position=At(-.8f,178)+Vector3.up*.5f;foreach(Transform t in service.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
                Native(artRoot,"VeinsServiceDoor",At(-1.3f,178));
                var player=Object.FindFirstObjectByType<PlayerMotor>();var arrival=Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(v=>v.ArrivalId=="veins_entry");
                arrival.transform.position=At(3.5f,178)+Vector3.up*.03f;player.transform.SetPositionAndRotation(arrival.transform.position,Quaternion.Euler(0,90,0));
                exploration.gameObject.AddComponent<ApprovedVeinsLayoutSaveMigration>();
                Mechanisms();RelocateActors(actors,pickups,colony);ScenicClosures();Exits(threshold);Cameras(world,player);Lighting(world);AmbientDetails(world);Map(world,player);Audio(world,player);
                var theme=player.GetComponent<DiviniumUiThemeContext>()??player.gameObject.AddComponent<DiviniumUiThemeContext>();theme.Configure(AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset"));
                player.gameObject.AddComponent<WorldAbilityWheel>().ConfigureTutorial(ChapterOneVeinsContentBuilder.FirstDiscoveryId);InputBindingSettingsBuilder.Build();
                ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ability.title","Abilities","Abilita");
                ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ability.confirm","Confirm","Conferma");
                ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ability.back","Back","Indietro");
                ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ability.support.missing","No nearby obstacle needs support.","Nessun ostacolo vicino richiede Sostenere.");
                var supportHelp="Apri la ruota delle abilita e scegli Sostenere vicino alla lastra. Non serve tenere premuto.";
                ChapterOneOpeningContentBuilder.AddText("Dialogue","ven26.first_support.wheel_help",supportHelp,supportHelp);
                var message=new LocalizedDialogueText();message.Configure("ven26.first_support.wheel_help",supportHelp,supportHelp,"Dialogue");Dialogue("FirstSupportApproach").ConfigureCompletionMessages(new[]{message});EditorUtility.SetDirty(Dialogue("FirstSupportApproach"));
                AdjustLine("FirstBattitoDiscovery","Credo di si'. L'accesso comincia sul fianco.","Credo di si'. La lastra ne chiude l'accesso.");
                AdjustLine("VeinsCollectorView","Qui confluiscono piu canali. La passerella a destra continua.","Qui confluiscono piu canali. La banchina continua tutt'intorno.");
                AdjustLine("DamApproach","Oltre queste paratie c'e' l'esterno.","Le Bocche sono oltre questa vasca. Dobbiamo abbassare l'acqua.");
                AdjustLine("DamApproach","Apriamole.","Proviamo il comando.");
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();var sd=new SerializedObject(stage);var renderers=sd.FindProperty("explorationVisuals");
                var all=world.GetComponentsInChildren<Renderer>(true).Concat(scene.GetRootGameObjects().Where(v=>v.name=="Chapter 01 - Generated Content").SelectMany(v=>v.GetComponentsInChildren<Renderer>(true))).Distinct().ToArray();
                renderers.arraySize=all.Length;for(int i=0;i<all.Length;i++)renderers.GetArrayElementAtIndex(i).objectReferenceValue=all[i];sd.ApplyModifiedPropertiesWithoutUndo();
                world.gameObject.AddComponent<ScenePlayerPlacementBounds>().Configure(player,arrival.transform,new Bounds(new Vector3(0,-3,34),new Vector3(200,40,220)),true);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Failed to save approved Veins layout.");
                Debug.Log("APPROVED VEINS BUILT: canonical geometry, retained encounters/pickups, two alternative O routes, three R exits.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void AdjustLine(string name,string oldText,string value)
        {
            var dialogue=Dialogue(name);var node=dialogue.Nodes.Single(n=>n.text!=null&&(n.text.ItalianFallback==oldText||n.text.ItalianFallback==value));
            string key="ven26.approved."+name+"."+node.nodeId;ChapterOneOpeningContentBuilder.AddText("Dialogue",key,value,value);node.text.Configure(key,value,value);EditorUtility.SetDirty(dialogue);
        }
        private static WorldMechanismPresentation Gate(string name,StoryConditionSet condition,bool support=false)
        {
            var g=layout.plan.gates.Single(v=>v.id==name);Vector3 a=At(g.a[0],g.a[1]),b=At(g.b[0],g.b[1]);var center=(a+b)/2;float width=Vector3.Distance(a,b),depth=support?0:1.5f;
            var t=Group(logicRoot,name,center);float yaw=Mathf.Abs(a.x-b.x)>Mathf.Abs(a.z-b.z)?90:0;
            var leaf=Native(t,"VeinsFinalGateLeaf",center-Vector3.up*depth,yaw);leaf.localScale=new Vector3(1,(3.2f+depth)/2.8f,width/4);
            foreach(var c in leaf.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            var blocker=t.gameObject.AddComponent<BoxCollider>();blocker.center=Vector3.up*(1.6f-depth/2);blocker.size=yaw==90?new Vector3(width,3.2f+depth,.28f):new Vector3(.28f,3.2f+depth,width);
            var motion=t.gameObject.AddComponent<WorldMechanismPresentation>();motion.Configure(condition,exploration,new[]{new MovingMechanismPart{transform=leaf,closedPosition=leaf.localPosition,openPosition=leaf.localPosition+Vector3.up*(support?3.25f:-(3.8f+depth)),blocker=blocker}},1.3f,legacyOwner:puzzleState,blockDuringAnimation:true);
            motions[name]=motion;return motion;
        }
        private static ContextualWorldInteractable Command(string planId,string id,string caption,StoryConditionSet conditions,DialogueAsset dialogue=null,bool perception=false,GameObject preview=null,string flag=null)
        {
            var c=layout.plan.commands.Single(v=>v.id==planId);Vector3 inward=c.wall=="east"?Vector3.left:c.wall=="west"?Vector3.right:Vector3.back;
            float floor=Height(c.at[0]+inward.x*.03f,c.at[1]-inward.z*.03f);var t=Group(logicRoot,caption,At(c.at[0],c.at[1],floor)+Vector3.up*1.15f);
            var trigger=t.gameObject.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=.5f;
            var action=t.gameObject.AddComponent<ContextualWorldInteractable>();action.Configure(id,perception,Text(id,caption),Text(id+".ready","Il meccanismo e gia in posizione."),conditions,exploration,flag,visual:preview,presentation:dialogue);
            float yaw=c.wall=="east"?90:c.wall=="west"?-90:0;if(planId=="K")yaw+=180;
            if(UsesConsole(c))MountConsole(c,t,action);
            else{
                var visual=Native(t,planId=="K"?"VeinsWallWinch":"VeinsWallCommand",t.position,yaw);
                foreach(var collider in visual.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);
                var sight=Group(t,"Superficie del comando",t.position+inward*.25f);action.ConfigureLineOfSight(sight);
            }
            return action;
        }
        private static ContextualWorldInteractable Perception(string name,string id,float x,float y,StoryConditionSet conditions,DialogueAsset dialogue,params Bounds[] hidden)
        {
            var t=Group(logicRoot,name,At(x,y)+Vector3.up*.2f);var c=t.gameObject.AddComponent<SphereCollider>();c.isTrigger=true;c.radius=.5f;
            var visual=Group(logicRoot,name+" - contorni temporanei",Vector3.zero);var material=AssetDatabase.LoadAssetAtPath<Material>(Data+"/FirstPerceptionOutline.mat");
            foreach(var bounds in hidden){var min=bounds.min;var max=bounds.max;var p=new[]{new Vector3(min.x,min.y,min.z),new Vector3(max.x,min.y,min.z),new Vector3(max.x,min.y,max.z),new Vector3(min.x,min.y,max.z)};for(int i=0;i<4;i++){Line(p[i],p[(i+1)%4]);Line(p[i]+Vector3.up*bounds.size.y,p[(i+1)%4]+Vector3.up*bounds.size.y);Line(p[i],p[i]+Vector3.up*bounds.size.y);}}
            var action=t.gameObject.AddComponent<ContextualWorldInteractable>();action.Configure(id,true,Text(id,"Vista Abissale"),Text(id+".known","Le tracce restano riconoscibili."),conditions,exploration,visual:visual.gameObject,presentation:dialogue);action.ConfigurePerceptionPreview(visual.gameObject,4);action.ConfigureAbilitySelection(true);return action;
            void Line(Vector3 a,Vector3 b){var l=Group(visual,"Contorno blu",Vector3.zero).gameObject.AddComponent<LineRenderer>();l.gameObject.layer=AbyssalVisionEffect.OutlineLayer;l.positionCount=2;l.SetPositions(new[]{a,b});l.startWidth=l.endWidth=.035f;l.sharedMaterial=material;}
        }
        private static void Support(string gate,string id,float x,float y,float actorX,float actorY,StoryConditionSet requires)
        {
            var motion=Gate(gate,All(Done(id)),true);var t=Group(logicRoot,"Sostenere - "+gate,At(x,y)+Vector3.up*.2f);var col=t.gameObject.AddComponent<SphereCollider>();col.isTrigger=true;col.radius=.5f;
            var support=t.gameObject.AddComponent<CompanionSupportInteractable>();support.Configure(follower,exploration,motion,Group(logicRoot,"Jonah - "+gate,At(actorX,actorY)),Text(id,"Sostenere"),Text(id+".done","La lastra e sui fermi. Il passaggio resta aperto."),Text(id+".missing","Serve Jonah e spazio per raggiungere la lastra."),Text(id+".retry","Impossibile salvare. Interagisci di nuovo per riprovare."));support.ConfigureRequirements(id,requires);support.ConfigureLayoutMigration(false);support.ConfigureAbilitySelection(true);support.ConfigureLineOfSight(Group(t,"Lato raggiungibile",t.position+Vector3.up*.8f));
        }
        private static void Mechanisms()
        {
            var joined=All(C(StoryConditionKind.ProgressFlag,GameProgressFlags.JonahJoined));
            Perception("Vista del Primo Battito",ChapterOneVeinsContentBuilder.FirstDiscoveryId,28.5f,134.5f,joined,Dialogue("FirstBattitoDiscovery"),new Bounds(At(28.5f,127)+Vector3.up*1.5f,new Vector3(7,3,7)));
            Support("Sostenere B",FirstBattitoLayoutMigration.SupportId,28.5f,134,27.5f,134.5f,All(Done(ChapterOneVeinsContentBuilder.FirstDiscoveryId)));
            Command("B",ChapterOneVeinsContentBuilder.FirstBattitoId,"Riarma il Primo Battito",All(Done(FirstBattitoLayoutMigration.SupportId)),flag:GameProgressFlags.VeinsPatrolActive);
            var first=Gate("Primo Battito",All(Done(ChapterOneVeinsContentBuilder.FirstBattitoId)));
            Trigger("Primo Battito riarmato",Dialogue("FirstBattitoRearm"),28.5f,126,All(Done(ChapterOneVeinsContentBuilder.FirstBattitoId)),first);
            foreach(var surfaces in waterByZone.Where(v=>v.Key=="arrival"||v.Key=="collector"||v.Key=="gallery"))logicRoot.gameObject.AddComponent<WorldWaterFlowPresentation>().Configure(exploration,ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant(),first,surfaces.Value.ToArray());
            Trigger("Introduzione a Sostenere",Dialogue("FirstSupportApproach"),28.5f,135.5f,All(Done(ChapterOneVeinsContentBuilder.FirstDiscoveryId),C(StoryConditionKind.EnvironmentalInteractionCompleted,FirstBattitoLayoutMigration.SupportId,true)));
            Command("Paratia L",ChapterOneVeinsContentBuilder.GalleryId,"Apri la paratia verso L",All(C(StoryConditionKind.EncounterDefeated,"gf01_veins_patrol")),Dialogue("PressureGalleryRestored"));
            var upper=Gate("Verso L",All(Done(ChapterOneVeinsContentBuilder.GalleryId)));
            logicRoot.gameObject.AddComponent<WorldWaterFlowPresentation>().Configure(exploration,ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant(),upper,waterByZone["lower"].ToArray());
            logicRoot.gameObject.AddComponent<WorldWaterFlowPresentation>().ConfigureEncounterFlow(exploration,"gf01_veins_blob",waterByZone["E"].ToArray());
            Command("Paratia bloccata","gf01_veins_lower_gate_inspection","Prova il comando della paratia",joined).Configure("gf01_veins_lower_gate_inspection",false,Text("lower.try","Prova il comando della paratia"),Text("lower.blocked","Il comando non risponde. La paratia rimane bloccata."),joined,exploration);
            Gate("Inferiore bloccata",All(C(StoryConditionKind.ProgressFlag,"gf01_never_open_lower_gate")));
            Command("K",ChapterOneVeinsContentBuilder.ReturnShortcutId,"Aziona il verricello",All(Done(ChapterOneVeinsContentBuilder.GalleryId)),Dialogue("ReturnGearOpened"));
            Gate("K",All(Done(ChapterOneVeinsContentBuilder.ReturnShortcutId)));
            Perception("Vista dello Sfogo",ChapterOneVeinsContentBuilder.BuriedDiscoveryId,94,157,All(C(StoryConditionKind.EncounterDefeated,"gf01_veins_patrol")),Dialogue("BuriedReserveDiscovery"),new Bounds(At(98,162,-2.8f),new Vector3(2,2,2)));
            Command("Scarico G",ChapterOneVeinsContentBuilder.DrainId,"Apri lo scarico locale",All(Done(ChapterOneVeinsContentBuilder.BuriedDiscoveryId)),Dialogue("BuriedReservePanel"));
            Perception("Vista del Nodo",ChapterOneVeinsContentBuilder.NodeDiscoveryId,112,89,All(C(StoryConditionKind.EncounterDefeated,ChapterOneVeinsContentBuilder.CheckpointId)),Dialogue("ThreeCurrentsDiscovery"),new Bounds(At(94,76)+Vector3.up*1.5f,new Vector3(3,3,30)),new Bounds(At(130,76)+Vector3.up*1.5f,new Vector3(3,3,30)));
            string leftIn=FinalVeinsLayoutSaveMigration.EntrySupportId,leftOut=FinalVeinsLayoutSaveMigration.ExitSupportId,rightIn="gf01_veins_node_right_entry_support",rightOut="gf01_veins_node_right_exit_support";
            Support("O sinistro ingresso",leftIn,99.2f,90,99,89,All(Done(ChapterOneVeinsContentBuilder.NodeDiscoveryId)));
            Support("O sinistro uscita",leftOut,96.8f,62,95.5f,62,All(Done(leftIn)));
            Support("O destro ingresso",rightIn,124.8f,90,125,89,All(Done(ChapterOneVeinsContentBuilder.NodeDiscoveryId)));
            Support("O destro uscita",rightOut,127.2f,62,128.5f,62,All(Done(rightIn)));
            var node=Command("Nodo",ChapterOneVeinsContentBuilder.NodeId,"Riapri il collettore",All(Done(ChapterOneVeinsContentBuilder.NodeDiscoveryId)));node.ConfigureLegacyPuzzleCompletion(ChapterOneVeinsContentBuilder.NodeId,puzzleState);
            var nodeMotion=Gate("Uscita Nodo",All(C(StoryConditionKind.PuzzleSolved,ChapterOneVeinsContentBuilder.NodeId)));
            logicRoot.gameObject.AddComponent<WorldWaterFlowPresentation>().ConfigurePuzzleFlow(exploration,puzzleState,ChapterOneVeinsContentBuilder.NodeId,nodeMotion,waterByZone["P"].Concat(waterByZone["Q"]).ToArray());
            Trigger("Correnti stabilizzate",Dialogue("ThreeCurrentsRestored"),118,62,All(C(StoryConditionKind.PuzzleSolved,ChapterOneVeinsContentBuilder.NodeId)),nodeMotion);
            var ready=All(Done(ChapterOneVeinsContentBuilder.FirstBattitoId),C(StoryConditionKind.EncounterDefeated,"gf01_veins_patrol"),Done(ChapterOneVeinsContentBuilder.GalleryId),C(StoryConditionKind.EncounterDefeated,ChapterOneVeinsContentBuilder.CheckpointId),C(StoryConditionKind.PuzzleSolved,ChapterOneVeinsContentBuilder.NodeId),C(StoryConditionKind.EncounterDefeated,ChapterOneVeinsContentBuilder.OutletGuardId));
            Command("Q",ChapterOneVeinsContentBuilder.DamId,"Apri le Bocche",ready);
            Drain("Drenaggio della rete",All(Done(ChapterOneVeinsContentBuilder.DamId)),waterByZone.Where(v=>v.Key!="E_pozze"&&v.Key!="G").SelectMany(v=>v.Value),"Q");
            var either=new StoryConditionSet();either.Configure(StoryConditionMatchMode.Any,new[]{Done(ChapterOneVeinsContentBuilder.DrainId),Done(ChapterOneVeinsContentBuilder.DamId)});Drain("Scarico locale G",either,waterByZone["G"],"G");
            Trigger("Avvicinamento Diga",Dialogue("DamApproach"),112,42,ready);
            Trigger("Scala delle Bocche",Dialogue("DamOpened"),112,40,All(Done(ChapterOneVeinsContentBuilder.DamId)),motions["Drenaggio della rete"]);
            Trigger("Primo affaccio Collettore",Dialogue("VeinsCollectorView"),66,138,All(C(StoryConditionKind.EncounterDefeated,"gf01_veins_patrol")));
            Trigger("Verricello della scorciatoia",Dialogue("ReturnGearApproach"),83,100,All(Done(ChapterOneVeinsContentBuilder.GalleryId)));
            Trigger("Ritorno alla colonia",Dialogue("VeinsBlobReturn"),98,117,All(C(StoryConditionKind.EncounterDefeated,"gf01_veins_blob")));
        }
        private static void Drain(string name,StoryConditionSet condition,IEnumerable<Renderer> renderers,string zone)
        {
            var t=Group(logicRoot,name,Vector3.zero);var motion=t.gameObject.AddComponent<WorldMechanismPresentation>();var parts=renderers.Select(r=>new MovingMechanismPart{transform=r.transform,closedPosition=r.transform.localPosition,openPosition=r.transform.localPosition+Vector3.down*6}).ToList();
            if(entryBarriers.TryGetValue(zone,out var blockers))foreach(var b in blockers){var target=Group(t,"Fermo invisibile del bordo",b.transform.position);parts.Add(new MovingMechanismPart{transform=target,closedPosition=target.localPosition,openPosition=target.localPosition,blocker=b});}
            var stairs=zone=="Q"?new[]{artRoot.Find("VeinsDamDescent").gameObject}:Array.Empty<GameObject>();
            motion.Configure(condition,exploration,parts.ToArray(),3,visibleWhenOpen:stairs,legacyOwner:puzzleState,blockDuringAnimation:true);motions[name]=motion;
        }
        private static void RelocateActors(WorldEncounterActor[] actors,WorldPickupInteractable[] pickups,VeinsColonyService colony)
        {
            foreach(var actor in actors){Vector2 p;Vector2 safe;
                switch(actor.WorldEncounterId){case "gf01_veins_patrol":p=new Vector2(54,138);safe=new Vector2(43,135);break;case "gf01_veins_checkpoint":p=new Vector2(112,97);safe=new Vector2(112,103);break;case "gf01_veins_outlet_guard":p=new Vector2(112,55);safe=new Vector2(109.5f,62);break;case "gf01_veins_maintenance_elite":p=new Vector2(112,116);safe=new Vector2(112,108);break;default:p=actor.name.Contains("Blob")?new Vector2(98,117):new Vector2(58,119);safe=p+Vector2.down*2;break;}
                actor.transform.SetPositionAndRotation(At(p.x,p.y)+Vector3.up*.025f,Quaternion.identity);var s=new SerializedObject(actor);var point=s.FindProperty("safeReturnPoint").objectReferenceValue as Transform;if(point!=null)point.position=At(safe.x,safe.y)+Vector3.up*.03f;
                var sprites=actor.GetComponentsInChildren<PlayerSpritePresenter>(true).Select(v=>v.transform.parent).Distinct().ToArray();
                if(actor.WorldEncounterId=="gf01_veins_patrol")for(int i=0;i<sprites.Length;i++)sprites[i].position=At(54,i==0?135.2f:140.8f);
                if(actor.WorldEncounterId=="gf01_veins_checkpoint"||actor.WorldEncounterId=="gf01_veins_outlet_guard")for(int i=0;i<sprites.Length;i++)sprites[i].position=At(i==0?109.4f:114.6f,p.y);
                var b=actor.GetComponent<BoxCollider>();if(b!=null&&actor.WorldEncounterId!="gf01_veins_maintenance_elite"){b.center=Vector3.up;b.isTrigger=true;b.size=actor.WorldEncounterId=="gf01_veins_patrol"?new Vector3(2,3,12):actor.WorldEncounterId=="gf01_veins_checkpoint"?new Vector3(20,3,2):new Vector3(8,3,2);}
            }
            var pos=new[]{At(49,152),At(98,164.2f,-3),At(53,162)};
            foreach(var pickup in pickups){int i=pickup.PickupId==ChapterOneVeinsContentBuilder.BandageReserveId?0:pickup.PickupId==ChapterOneVeinsContentBuilder.CorePickupId?1:2;pickup.transform.position=pos[i]+Vector3.up*.025f;if(i==2)pickup.transform.rotation=Quaternion.Euler(0,-90,0);if(i==1){var drained=new StoryConditionSet();drained.Configure(StoryConditionMatchMode.Any,new[]{Done(ChapterOneVeinsContentBuilder.DrainId),Done(ChapterOneVeinsContentBuilder.DamId)});pickup.ConfigureAccess(drained);}}
            colony.transform.position=At(53,116);peacefulColony.position=colony.transform.position;
            // The retained colony service owns healing and its quest state; no shop or extra reward is introduced.
            foreach(var c in colony.GetComponentsInChildren<Collider>())if(c is SphereCollider sphere)sphere.radius=1;
        }
        private static void ScenicClosures()
        {
            var upper=Native(artRoot,"VeinsServiceDoor",At(7.5f,104),180);upper.name="Porta chiusa - stanza di servizio settentrionale";
            var south=Native(artRoot,"VeinsServiceDoor",At(78,169),90);south.name="Porta scenografica opposta alla scorciatoia K";
            foreach(var point in new[]{new Vector3(14,94,0),new Vector3(14,188,0),new Vector3(105,114,90)}){
                var grate=Native(artRoot,"VeinsPatrolGrate",At(point.x,point.y)-Vector3.up*1.5f,point.z);grate.name="Grata - condotto idraulico non percorribile";grate.localScale=new Vector3(2f/3.5f,1.6f,1);
            }
        }
        private static void Exits(WorldStoryThreshold original)
        {
            for(int i=0;i<3;i++){var t=i==0?original:Object.Instantiate(original,logicRoot);t.name="Bocca R"+(i+1);t.transform.SetPositionAndRotation(At(104+i*8,15.5f,-9.3f),Quaternion.identity);var b=t.GetComponent<BoxCollider>();b.isTrigger=true;b.center=Vector3.up;b.size=new Vector3(2.6f,3,1.5f);}
        }
    }
}
