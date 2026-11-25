using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsFinalSectorBuilder
    {
        public const string RootName="Tratto finale delle Vene - M N O P Q R";
        public const int CameraCount=13,TotalCameraCount=60;
        public static readonly string[] Models={"VeinsFinalFork","VeinsInfestedStore","VeinsNodeDescent","VeinsThreeCurrents","VeinsHiddenService","VeinsSealGallery","VeinsOutletPresidio","VeinsDamDescent","VeinsBoccheHall","VeinsBoccheVestibule","VeinsNodeSupportLeaf","VeinsFinalGateLeaf"};
        private const float F=-1.475f,U=.025f,D=-2.975f;
        [Serializable] private sealed class Report {public List<string> allowedOriginalIds=new List<string>(),removedOriginalIds=new List<string>(),removedGeometry=new List<string>();}
        private static Report report;
        public static void BuildInIsolatedProject()
        {
            try
            {
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated verification project.");
                AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);report=new Report();
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsDungeonBuilder.RootName);
                if(world.Find(RootName)!=null)throw new InvalidOperationException("Preserve the already authored final sectors.");
                var state=Object.FindFirstObjectByType<ExplorationStateSaveComponent>();var puzzles=Object.FindFirstObjectByType<PuzzleStateSaveComponent>();var follower=Object.FindFirstObjectByType<CompanionFollower>();
                var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach(string m in Models)VeinsArrivalRoomBuilder.Import(m,material);
                foreach(string m in Models.Skip(10))WithoutColliders(m);
                Touch(world);var root=Group(world,RootName,Vector3.zero);root.gameObject.AddComponent<FinalVeinsLayoutSaveMigration>();
                foreach(string m in Models.Take(10))Place(root,m,Vector3.zero);
                var old4=world.Find("4 - Galleria delle Pressioni e ritorno");var old5=world.Find("5 - Nodo delle Tre Correnti");var old6=world.Find("6 - Bocche, Diga e soglia esterna");
                Remove(world.Find(VeinsPressureGalleryBuilder.RootName+"/VeinsGalleryLegacyLink"));
                foreach(Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())if(FinalVeinsLayoutSaveMigration.Owns(t.position.x,t.position.z))Remove(t);
                foreach(string n in new[]{"Acqua Nodo","Fondo 28 53","Inquadratura Q"})Remove(world.Find(n));
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset"),FinalVeinsLayoutSaveMigration.Footprints.Concat(FinalVeinsLayoutSaveMigration.Retired).ToArray());
                var b4=old4.Find("B4 - Baule infestato");Move(b4,new Vector3(75,U,48));Touch(b4);b4.rotation=Quaternion.Euler(0,90,0);
                Move(old4.Find("Ritorno sicuro B4"),new Vector3(66,U,48));var collision=old4.Find("Collisione permanente del baule B4");Move(collision,new Vector3(75,U+.275f,48));collision.rotation=Quaternion.Euler(0,90,0);
                var outline=old5.Find("Corridoio percepito");Touch(outline);foreach(Transform c in outline.Cast<Transform>().ToArray())Remove(c);Move(outline,Vector3.zero);Outline(outline);
                var seen=old5.Find("Percezione del corridoio").GetComponent<ContextualWorldInteractable>();Touch(seen);Move(seen.transform,new Vector3(46.6f,F+.2f,64.5f));
                var discovery=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/ThreeCurrentsDiscovery.asset");UpdateNodeDialogue(discovery);
                seen.Configure(ChapterOneVeinsContentBuilder.NodeDiscoveryId,true,Text("node.see","Vista Abissale - esamina la parete"),Text("node.known","Il corridoio dietro la parete resta riconoscibile."),Conditions(C(StoryConditionKind.EncounterDefeated,ChapterOneVeinsContentBuilder.CheckpointId)),state,visual:outline.gameObject,presentation:discovery);
                Support(root,state,follower,FinalVeinsLayoutSaveMigration.EntrySupportId,new Vector3(47.25f,F+.2f,64.5f),new Vector3(46.8f,F,64.5f),new Vector3(48.3f,F,64.5f),new Vector3(47.8f,F+1,64.5f),Conditions(C(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.NodeDiscoveryId)),"ingresso");
                Support(root,state,follower,FinalVeinsLayoutSaveMigration.ExitSupportId,new Vector3(50,F+.2f,77.5f),new Vector3(50.3f,F,77.5f),new Vector3(48.3f,F,77.5f),new Vector3(49,F+1,77.5f),Conditions(C(StoryConditionKind.EnvironmentalInteractionCompleted,FinalVeinsLayoutSaveMigration.EntrySupportId)),"uscita");
                var command=old5.Find("Comando del collettore").GetComponent<ContextualWorldInteractable>();Touch(command);Move(command.transform,new Vector3(36,F+1.2f,79.88f));ClearChildren(command.transform);
                command.Configure(ChapterOneVeinsContentBuilder.NodeId,false,Text("node.rearm","Riapri il collettore"),Text("node.ready","Le tre correnti sono stabili."),Conditions(C(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.NodeDiscoveryId),C(StoryConditionKind.EnvironmentalInteractionCompleted,FinalVeinsLayoutSaveMigration.EntrySupportId),C(StoryConditionKind.EnvironmentalInteractionCompleted,FinalVeinsLayoutSaveMigration.ExitSupportId)),state);
                command.ConfigureLegacyPuzzleCompletion(ChapterOneVeinsContentBuilder.NodeId,puzzles);CommandVisual(command.transform,new Vector3(36,F+1.2f,79.99f));
                var nodeGate=RebuildGate(old5.Find("Accesso alla Galleria dei Sigilli"),new Vector3(24,F,78),false,Conditions(C(StoryConditionKind.PuzzleSolved,ChapterOneVeinsContentBuilder.NodeId)),state,puzzles);
                Reaction(root,"Correnti stabilizzate",new Vector3(36,F+1,78),new Vector3(24,4,4),AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/ThreeCurrentsRestored.asset"),nodeGate,Conditions(C(StoryConditionKind.PuzzleSolved,ChapterOneVeinsContentBuilder.NodeId)));
                var water=Water(root,"FinalNodeWater",new Rect(24,66,24,10),-2.2f);root.gameObject.AddComponent<WorldWaterFlowPresentation>().ConfigurePuzzleFlow(state,puzzles,ChapterOneVeinsContentBuilder.NodeId,nodeGate,new[]{water});
                AntiNode(root);
                var enemy=old6.Find("Presidio delle Bocche");Move(enemy,new Vector3(0,F,78));Touch(enemy.GetComponent<BoxCollider>());enemy.GetComponent<BoxCollider>().center=Vector3.up;enemy.GetComponent<BoxCollider>().size=new Vector3(5,3,12);
                Move(old6.Find("Posizione sicura "+ChapterOneVeinsContentBuilder.OutletGuardId),FinalVeinsLayoutSaveMigration.SafePresidio);
                var enemyVisuals=enemy.GetComponentsInChildren<PlayerSpritePresenter>(true).Select(p=>p.transform.parent).Distinct().ToArray();
                for(int i=0;i<enemyVisuals.Length;i++){Touch(enemyVisuals[i]);enemyVisuals[i].position=new Vector3(0,F,i==0?76.7f:79.3f);}
                RebuildGate(old6.Find("Accesso al Presidio delle Bocche"),new Vector3(-6,F,78),false,Conditions(C(StoryConditionKind.EncounterDefeated,ChapterOneVeinsContentBuilder.OutletGuardId)),state);
                var damTrigger=old6.Find("Avvicinamento alla Diga");Move(damTrigger,new Vector3(-19.5f,D+1,78));Touch(damTrigger.GetComponent<BoxCollider>());damTrigger.GetComponent<BoxCollider>().size=new Vector3(3,3,4);
                var dam=old6.Find("Final Dam Controls").GetComponent<ContextualWorldInteractable>();Touch(dam);Move(dam.transform,new Vector3(-24,D+1.2f,85.85f));ClearChildren(dam.transform);CommandVisual(dam.transform,new Vector3(-24,D+1.2f,85.99f));
                var damMotion=RebuildGate(old6.Find("Diga delle Bocche"),new Vector3(-30,D,86),true,Conditions(C(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.DamId)),state);
                AddDamOutlet(damMotion);
                var waterDam=Water(root,"FinalDamWater",new Rect(-37,74,16,6),-3.7f);var flow=Group(root,"Flusso delle Bocche",Vector3.zero).gameObject.AddComponent<WorldWaterFlowPresentation>();flow.Configure(state,ChapterOneVeinsContentBuilder.DamId,damMotion,new[]{waterDam});
                AntiDam(root);Move(old6.GetComponentInChildren<WorldStoryThreshold>().transform,new Vector3(-38,D,106));
                var exterior=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Esterno delle Bocche - raccordo conservato");Touch(exterior);exterior.position+=FinalVeinsLayoutSaveMigration.ExteriorDelta;
                foreach(var arrival in Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(arrival.ArrivalId=="veins_exterior"&&!arrival.transform.IsChildOf(exterior)){Touch(arrival.transform);arrival.transform.position+=FinalVeinsLayoutSaveMigration.ExteriorDelta;}
                Cameras(root);Lights(root);CalibrateMap();HideExitBoundaries();
                RegisterExplorationVisuals(root,old5,old6);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Final sectors save failed.");
                var after=Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)).ToHashSet();report.removedOriginalIds=Ids(before).Where(id=>!after.Contains(id)).ToList();File.WriteAllText("VeinsFinalPatch.json",JsonUtility.ToJson(report,true));
                Debug.Log("VEINS FINAL BUILT: canonical M-R, two independent support slabs, retained encounters/results, dry return and dawn threshold.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Touch(Object o)
        {
            if(o==null)return;void Add(Object v){if(v==null)return;string id=GlobalObjectId.GetGlobalObjectIdSlow(v).targetObjectId.ToString();if(id!="0"&&!report.allowedOriginalIds.Contains(id))report.allowedOriginalIds.Add(id);}
            Add(o);if(PrefabUtility.IsPartOfPrefabInstance(o)){PrefabUtility.RecordPrefabInstancePropertyModifications(o);Add(PrefabUtility.GetPrefabInstanceHandle(o));}
        }
        private static void Move(Transform t,Vector3 p){if(t==null)throw new InvalidOperationException("Missing functional object");Touch(t);t.position=p;}
        private static void Remove(Transform t)
        {
            if(t==null)return;foreach(var c in t.GetComponentsInChildren<Component>(true))if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light||c is MapSightSurface||c is CameraZone))throw new InvalidOperationException("Functional deletion refused "+t.name+" "+c.GetType());
            Touch(t.parent);report.removedGeometry.Add(t.name+" "+t.position);Object.DestroyImmediate(t.gameObject);
        }
        private static void ClearChildren(Transform t){foreach(Transform c in t.Cast<Transform>().ToArray())Remove(c);}
        private static Transform Group(Transform parent,string n,Vector3 p){var t=new GameObject(n).transform;t.SetParent(parent,false);t.position=p;return t;}
        private static Transform Place(Transform p,string n,Vector3 at){var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+n+".prefab"))).transform;t.SetParent(p,false);t.position=at;return t;}
        private static void WithoutColliders(string n){string path=VeinsDungeonBuilder.Prefabs+"/"+n+".prefab";var p=PrefabUtility.LoadPrefabContents(path);try{foreach(var c in p.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);PrefabUtility.SaveAsPrefabAsset(p,path);}finally{PrefabUtility.UnloadPrefabContents(p);}}
        private static BoxCollider Barrier(Transform p,string n,Vector3 at,Vector3 size){var t=Group(p,n,at);t.gameObject.layer=2;var b=t.gameObject.AddComponent<BoxCollider>();b.size=size;t.gameObject.AddComponent<MapSightSurface>();return b;}
        private static StoryCondition C(StoryConditionKind kind,string key){var c=new StoryCondition();c.Configure(kind,key);return c;}
        private static StoryConditionSet Conditions(params StoryCondition[] c){var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,c);return s;}
        private static LocalizedWorldText Text(string key,string it){ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ven26.final."+key,it,it);var t=new LocalizedWorldText();t.Configure("ven26.final."+key,it,it);return t;}
        private static void CommandVisual(Transform action,Vector3 p)
        {Place(action,"VeinsWallCommand",p);action.GetComponent<ContextualWorldInteractable>().ConfigureLineOfSight(Group(action,"Punto visibile del comando",p+Vector3.back*.2f));}
        private static WorldMechanismPresentation RebuildGate(Transform t,Vector3 p,bool north,StoryConditionSet conditions,ExplorationStateSaveComponent state,PuzzleStateSaveComponent legacy=null)
        {
            Move(t,p);t.rotation=Quaternion.identity;ClearChildren(t);var leaf=Place(t,"VeinsFinalGateLeaf",p);if(north)leaf.rotation=Quaternion.Euler(0,90,0);
            var block=Barrier(t,"Collisione ferma del portale",p+Vector3.up*1.45f,north?new Vector3(4,2.9f,.32f):new Vector3(.32f,2.9f,4));
            block.gameObject.layer=0;
            var motion=t.GetComponent<WorldMechanismPresentation>();Touch(motion);motion.Configure(conditions,state,new[]{new MovingMechanismPart{transform=leaf,closedPosition=leaf.localPosition,openPosition=leaf.localPosition+Vector3.down*3.1f,blocker=block}},1.3f,legacyOwner:legacy,blockDuringAnimation:true);
            var route=t.GetComponent<StoryRouteGateInteractable>();if(route!=null){Touch(route);var data=new SerializedObject(route);data.FindProperty("blockingColliders").arraySize=0;data.ApplyModifiedPropertiesWithoutUndo();}return motion;
        }
        private static void Support(Transform root,ExplorationStateSaveComponent state,CompanionFollower follower,string id,Vector3 prompt,Vector3 actor,Vector3 slab,Vector3 sight,StoryConditionSet requires,string label)
        {
            var t=Group(root,"Lastra "+label,slab);var leaf=Place(t,"VeinsNodeSupportLeaf",slab);var block=Barrier(t,"Collisione lastra "+label,slab+Vector3.up*1.4f,new Vector3(.34f,2.8f,3));
            block.gameObject.layer=0;
            var motion=t.gameObject.AddComponent<WorldMechanismPresentation>();motion.Configure(Conditions(C(StoryConditionKind.EnvironmentalInteractionCompleted,id)),state,new[]{new MovingMechanismPart{transform=leaf,closedPosition=Vector3.zero,openPosition=Vector3.up*3.2f,blocker=block}},1.2f,blockDuringAnimation:true);
            var handle=Group(root,"Sostenere lastra "+label,prompt);var trigger=handle.gameObject.AddComponent<SphereCollider>();trigger.isTrigger=true;trigger.radius=.45f;var action=handle.gameObject.AddComponent<CompanionSupportInteractable>();
            action.Configure(follower,state,motion,Group(root,"Posizione Jonah "+label,actor),Text("support."+label,"Sostenere la lastra"),Text("support.done","La lastra \u00e8 sui fermi. Il passaggio resta aperto."),Text("support.missing","Serve Jonah vicino alla lastra."),Text("support.retry","Impossibile salvare. La lastra resta sui fermi: interagisci per riprovare."));
            action.ConfigureRequirements(id,requires);action.ConfigureLayoutMigration(false);action.ConfigureLineOfSight(Group(handle,"Punto visibile della lastra",sight));
        }
        private static void Reaction(Transform root,string n,Vector3 p,Vector3 size,DialogueAsset dialogue,WorldMechanismPresentation wait,StoryConditionSet requires)
        {var t=Group(root,n,p);var b=t.gameObject.AddComponent<BoxCollider>();b.isTrigger=true;b.size=size;var trigger=t.gameObject.AddComponent<WorldDialogueTrigger>();trigger.Configure(dialogue,requires);trigger.ConfigureMechanismWait(wait);}
        private static void AddDamOutlet(WorldMechanismPresentation motion)
        {
            if(motion.transform.Find("Paratia idraulica delle Bocche")!=null)return;
            Touch(motion.transform);var outlet=Place(motion.transform,"VeinsFinalGateLeaf",new Vector3(-36.98f,-4.6f,77));outlet.name="Paratia idraulica delle Bocche";outlet.localScale=new Vector3(1,.55f,.5f);
            Touch(motion);var data=new SerializedObject(motion);var parts=data.FindProperty("parts");int index=parts.arraySize;parts.arraySize++;
            var part=parts.GetArrayElementAtIndex(index);part.FindPropertyRelative("transform").objectReferenceValue=outlet;part.FindPropertyRelative("closedPosition").vector3Value=outlet.localPosition;part.FindPropertyRelative("openPosition").vector3Value=outlet.localPosition+Vector3.down*1.8f;part.FindPropertyRelative("delay").floatValue=0;part.FindPropertyRelative("blocker").objectReferenceValue=null;data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void RegisterExplorationVisuals(params Transform[] roots)
        {
            var stage=Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);var data=new SerializedObject(stage);var list=data.FindProperty("explorationVisuals");
            var renderers=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(v=>v!=null).Concat(roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true))).Distinct().ToArray();list.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void HideExitBoundaries()
        {
            foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="Confine definitivo delle Vene"||t.name=="Limite del primo spazio esterno"||t.name=="Passaggio dopo il titolo"))
            {var renderer=t.GetComponent<Renderer>();if(renderer!=null){Touch(renderer);renderer.enabled=false;}Touch(t.gameObject);t.gameObject.layer=2;}
            var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/BocchePanoramaCamera.asset");profile.Configure(profile.WorldOffset,new Vector3(profile.LookOffset.x,1.2f,profile.LookOffset.z),profile.FieldOfView,profile.PositionSharpness,profile.RotationSharpness);EditorUtility.SetDirty(profile);
        }
        private static void UpdateNodeDialogue(DialogueAsset dialogue)
        {
            var nodes=dialogue.Nodes.ToList();string[] lines={"Dietro la parete c'\u00e8 un corridoio. Gira intorno al tratto crollato.","I vecchi accessi sono ostruiti. Posso sollevare le lastre e fissarle sui fermi."};int i=0;
            foreach(var n in nodes.Where(n=>n.type==DialogueNodeType.Line)){string key="ven26.final.discovery."+i;ChapterOneOpeningContentBuilder.AddText("Dialogue",key,lines[i],lines[i]);n.text=new LocalizedDialogueText();n.text.Configure(key,lines[i],lines[i]);i++;}
            dialogue.Configure(dialogue.ConversationId,dialogue.PresentationMode,dialogue.ProtagonistProfile,dialogue.VisualNovelBackground,dialogue.StartNodeId,nodes);EditorUtility.SetDirty(dialogue);
        }
        private static void Outline(Transform root)
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/FirstPerceptionOutline.mat");var p=new[]{new Vector3(48.65f,F+.08f,63),new Vector3(52.55f,F+.08f,63),new Vector3(52.55f,F+.08f,79.9f),new Vector3(48.65f,F+.08f,79.9f)};
            for(int i=0;i<4;i++){Line(p[i],p[(i+1)%4]);Line(p[i]+Vector3.up*2.7f,p[(i+1)%4]+Vector3.up*2.7f);Line(p[i],p[i]+Vector3.up*2.7f);}
            void Line(Vector3 a,Vector3 b){var l=Group(root,"Contorno temporaneo del servizio",Vector3.zero).gameObject.AddComponent<LineRenderer>();l.positionCount=2;l.SetPositions(new[]{a,b});l.startWidth=l.endWidth=.025f;l.sharedMaterial=m;l.shadowCastingMode=ShadowCastingMode.Off;}
        }
        private static void AntiNode(Transform root)
        {
            foreach(var b in new[]{new Vector4(24,42,66,0),new Vector4(46,48,66,0),new Vector4(24,42,76,0),new Vector4(46,48,76,0)})Barrier(root,"Limite banchina Nodo",new Vector3((b.x+b.y)/2,F+1,b.z),new Vector3(b.y-b.x,3,.12f));
            foreach(float x in new[]{42f,46f})foreach(var z in new[]{new Vector2(66,68),new Vector2(73,76)})Barrier(root,"Bordo passerella spezzata",new Vector3(x,F+1,(z.x+z.y)/2),new Vector3(.12f,3,z.y-z.x));
            foreach(float z in new[]{68f,73f})Barrier(root,"Anticaduta tratto mancante",new Vector3(44,F+1,z),new Vector3(4,3,.12f));
        }
        private static void AntiDam(Transform root)
        {
            Barrier(root,"Bordo nord bacino Diga",new Vector3(-29,D+1,80),new Vector3(16,3,.12f));Barrier(root,"Bordo sud bacino Diga",new Vector3(-29,D+1,74),new Vector3(16,3,.12f));
            foreach(float x in new[]{-37f,-21f})Barrier(root,"Bordo laterale Diga",new Vector3(x,D+1,77),new Vector3(.12f,3,6));
        }
        private static Renderer Water(Transform root,string name,Rect r,float y)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();for(int x=0;x<r.width;x++)for(int z=0;z<r.height;z++){int k=v.Count;foreach(var p in new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}){v.Add(new Vector3(r.xMin+x+p.x,y,r.yMin+z+p.y));uv.Add(new Vector2((x+p.x)/2,(z+p.y)/2));}tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/"+name+".asset");var t=Group(root,name,Vector3.zero);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;return renderer;
        }
        private static void Cameras(Transform root)
        {
            Zone("FinalFork",new Vector3(53,1,48),new Vector3(24,8,4),new Vector3(0,2.8f,-4));
            Zone("FinalStore",new Vector3(73,1,48),new Vector3(10,8,8),new Vector3(-4,2.8f,.2f));
            Zone("FinalNodeDescent",new Vector3(44,1,56),new Vector3(4,9,12),new Vector3(0,2.7f,-4));
            Zone("FinalNodeSouth",new Vector3(36,0,64),new Vector3(24,8,4),new Vector3(0,2.8f,-4));
            Zone("FinalServiceEntry",new Vector3(50.3f,0,64.8f),new Vector3(5.8f,8,3.6f),new Vector3(-3,2.7f,0));
            Zone("FinalService",new Vector3(50.6f,0,73),new Vector3(5.2f,8,13),new Vector3(0,2.5f,-3));
            Zone("FinalNodeNorth",new Vector3(36,0,78),new Vector3(24,8,4),new Vector3(0,2.8f,-4));
            Zone("FinalSealGallery",new Vector3(16,0,78),new Vector3(16,8,4),new Vector3(4,2.7f,0));
            Zone("FinalPresidio",new Vector3(1,0,78),new Vector3(14,8,12),new Vector3(4.2f,2.9f,.2f));
            Zone("FinalDamDescent",new Vector3(-12,-1,78),new Vector3(12,9,4),new Vector3(4,2.7f,0));
            Zone("FinalDam",new Vector3(-29,-1,79),new Vector3(22,9,14),new Vector3(0,3,-4));
            Zone("FinalVestibule",new Vector3(-34,-1,94),new Vector3(12,8,16),new Vector3(0,2.6f,-3.3f));
            Zone("FinalThreshold",new Vector3(-38,-1,105),new Vector3(8,8,6),new Vector3(0,2.6f,-3.3f));
            void Zone(string name,Vector3 p,Vector3 size,Vector3 offset)=>AddCamera(root,name,p,size,offset);
        }
        private static void AddCamera(Transform root,string name,Vector3 p,Vector3 size,Vector3 offset)
        {var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1.2f,0),62,7,9);AssetDatabase.CreateAsset(profile,VeinsDungeonBuilder.Data+"/"+name+"Camera.asset");var t=Group(root,"Camera "+name,p);t.gameObject.AddComponent<BoxCollider>().size=size;var zone=t.gameObject.AddComponent<CameraZone>();zone.Configure(profile,Object.FindFirstObjectByType<ZoneCameraController>(),name=="FinalServiceEntry"?96:95);zone.ConfigureBoundaryStability(.25f);}
        public static void TuneInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated verification project.");
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);report=JsonUtility.FromJson<Report>(File.ReadAllText("VeinsFinalPatch.json"));var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();var root=all.Single(t=>t.name==RootName);
                foreach(var t in all.Where(t=>t.name=="Collisione lastra ingresso"||t.name=="Collisione lastra uscita"||t.name=="Collisione ferma del portale")){Touch(t.gameObject);t.gameObject.layer=0;}
                if(root.Find("Camera FinalServiceEntry")==null){Touch(root);AddCamera(root,"FinalServiceEntry",new Vector3(50.3f,0,64.8f),new Vector3(5.8f,8,3.6f),new Vector3(-3,2.7f,0));}
                var service=root.Find("Camera FinalService");Touch(service);Touch(service.GetComponent<BoxCollider>());service.position=new Vector3(50.6f,0,73);service.GetComponent<BoxCollider>().size=new Vector3(5.2f,8,13);
                var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/FinalDamCamera.asset");profile.Configure(new Vector3(0,3,-4),profile.LookOffset,profile.FieldOfView,7,9);EditorUtility.SetDirty(profile);
                var old5=all.Single(t=>t.name=="5 - Nodo delle Tre Correnti");var old6=all.Single(t=>t.name=="6 - Bocche, Diga e soglia esterna");AddDamOutlet(old6.Find("Diga delle Bocche").GetComponent<WorldMechanismPresentation>());RegisterExplorationVisuals(root,old5,old6);HideExitBoundaries();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText("VeinsFinalPatch.json",JsonUtility.ToJson(report,true));EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void InspectExteriorCameraInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated verification project.");
            EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);Physics.SyncTransforms();var arrival=Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(a=>a.ArrivalId=="veins_exterior");var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/BocchePanoramaCamera.asset");var p=arrival.transform.position+Vector3.up*.075f;var origin=p+profile.LookOffset;var delta=profile.WorldOffset-profile.LookOffset;
            foreach(var hit in Physics.SphereCastAll(origin,.4f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))Debug.Log("FINAL EXTERIOR CAMERA HIT: "+hit.collider.name+" distance="+hit.distance+" at="+hit.point+" origin="+origin+" desired="+(p+profile.WorldOffset));EditorApplication.Exit(0);
        }
        private static void Lights(Transform root)
        {
            foreach(var p in new[]{new Vector3(54,U,49.5f),new Vector3(71,U,51.5f),new Vector3(44,-.8f,55),new Vector3(30,F,62.5f),new Vector3(46,F,79.5f),new Vector3(52.1f,F,66),new Vector3(52.1f,F,76),new Vector3(18,F,79.5f),new Vector3(3,F,83.5f),new Vector3(-12,-2,79.5f),new Vector3(-19,D,83),new Vector3(-38,D,82),new Vector3(-30,D,92),new Vector3(-38,D,98)})
            {Place(root,"VeinsLamp",p);Light(root,"Luce di servizio",p+Vector3.up*2.2f,new Color(.89f,.82f,.66f),9,10);}
            Light(root,"Riflesso acqua Nodo",new Vector3(36,.5f,71),new Color(.55f,.74f,.69f),8,17);Light(root,"Riflesso acqua Diga",new Vector3(-29,-.4f,77),new Color(.57f,.74f,.72f),8,16);
            Light(root,"Alba dalla soglia",new Vector3(-38,.2f,107.2f),new Color(1,.74f,.52f),18,15);Light(root,"Alba diffusa nel vestibolo",new Vector3(-38,-.1f,102.5f),new Color(.95f,.82f,.73f),7,10);
        }
        private static void Light(Transform root,string n,Vector3 p,Color color,float intensity,float range){var l=Group(root,n,p).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        private static void CalibrateMap()
        {
            var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(VeinsDungeonBuilder.Data+"/VeinsMap.asset");area.Configure(area.AreaId,new Bounds(new Vector3(0,0,48),new Vector3(168,24,200)),area.MinimapOrthographicSize,area.MapCameraHeight,area.RevealRadius,area.FogResolution,area.CameraBackground);EditorUtility.SetDirty(area);
            var map=AssetDatabase.LoadAssetAtPath<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");var data=new SerializedObject(map);var entries=data.FindProperty("areaPlacements");
            for(int i=0;i<entries.arraySize;i++)
            {
                var e=entries.GetArrayElementAtIndex(i);if(e.FindPropertyRelative("area").objectReferenceValue!=area)continue;var paths=e.FindPropertyRelative("routeSegments");var old=new List<Vector2[]>();
                for(int j=0;j<paths.arraySize;j++){var p=paths.GetArrayElementAtIndex(j);old.Add(new[]{p.FindPropertyRelative("worldStart").vector2Value,p.FindPropertyRelative("worldEnd").vector2Value,p.FindPropertyRelative("mapStart").vector2Value,p.FindPropertyRelative("mapEnd").vector2Value});}
                var tail=old.Where(p=>Mathf.Max(p[0].y,p[1].y)>36&&Mathf.Min(p[0].y,p[1].y)<84).ToArray();if(tail.Length==0)throw new InvalidOperationException("Missing tail map calibration");
                var points=new[]{new Vector2(54,34),new Vector2(54,48),new Vector2(44,48),new Vector2(44,64.5f),new Vector2(50.6f,64.5f),new Vector2(50.6f,77.5f),new Vector2(36,78),new Vector2(14,78),new Vector2(0,78),new Vector2(-19.5f,78),new Vector2(-19.5f,82.5f),new Vector2(-30,82.5f),new Vector2(-30,92),new Vector2(-38,92),new Vector2(-38,106)};
                var kept=old.Where(p=>Mathf.Max(p[0].y,p[1].y)<=36).ToList();var length=new float[points.Length];for(int j=1;j<length.Length;j++)length[j]=length[j-1]+Vector2.Distance(points[j-1],points[j]);
                for(int j=1;j<points.Length;j++)kept.Add(new[]{points[j-1],points[j],Vector2.Lerp(tail.First()[2],tail.Last()[3],length[j-1]/length.Last()),Vector2.Lerp(tail.First()[2],tail.Last()[3],length[j]/length.Last())});
                foreach(var p in old.Where(p=>Mathf.Min(p[0].y,p[1].y)>=84)){p[0]+=new Vector2(-6,22);p[1]+=new Vector2(-6,22);kept.Add(p);}
                paths.arraySize=kept.Count;for(int j=0;j<kept.Count;j++){var p=paths.GetArrayElementAtIndex(j);p.FindPropertyRelative("worldStart").vector2Value=kept[j][0];p.FindPropertyRelative("worldEnd").vector2Value=kept[j][1];p.FindPropertyRelative("mapStart").vector2Value=kept[j][2];p.FindPropertyRelative("mapEnd").vector2Value=kept[j][3];}
            }data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static IEnumerable<string> Ids(string t)=>Regex.Matches(t,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
    }
}
