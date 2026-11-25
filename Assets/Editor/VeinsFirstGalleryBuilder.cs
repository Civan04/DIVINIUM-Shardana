using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsFirstGalleryBuilder
    {
        public const string RootName="Galleria e vano del Primo Battito";
        public static readonly Vector3 Origin=new Vector3(-27.5f,0,-34.5f);
        public static readonly string[] Models={"VeinsFirstGallery","VeinsFirstServiceRoom","VeinsSluiceLeaf","VeinsWallCommand","VeinsFirstDescent"};
        public static readonly Rect[] Replaced={
            Rect.MinMaxRect(-47,-30,-29,-18),Rect.MinMaxRect(-29,-24,-23,-20),
            Rect.MinMaxRect(-28.1f,-26.5f,-18.9f,-21.3f),Rect.MinMaxRect(-27.5f,-35.1f,-13.1f,-25.9f),
            Rect.MinMaxRect(-16.3f,-26.5f,-13.2f,-23),Rect.MinMaxRect(-13.5f,-32,-10.2f,-29.5f)};
        public static bool Owns(float x,float z)=>!(x<Origin.x&&VeinsBendBuilder.Footprint.Contains(new Vector2(x,z)))&&Replaced.Any(r=>r.Contains(new Vector2(x,z)));
        public static bool GroundAt(float x,float z,out float y)
        {
            float a=x-Origin.x,b=z-Origin.z;y=.025f;
            if(a>=11.5f&&a<14&&b>=8&&b<=11.5f){y=.025f-(b-8)*1.5f/3.5f;return true;}
            if(a>=0&&a<2.5f&&b>=8&&b<12.6f)return true;
            if(a>=2.5f&&a<=3.001f&&b>10.1f&&b<12.6f)return true;
            if(a>3.001f&&a<8&&b>8.6f&&b<12.6f)return true;
            if(a>=0&&a<14&&b>.001f&&b<8)
                return b<=2.5f||b>=5||(a>=6.75f&&a<=9.25f&&b>=2.25f&&b<=5.25f);
            return false;
        }
        [Serializable] private sealed class Report
        {public List<string> allowedOriginalIds=new List<string>(),removedOriginalIds=new List<string>(),removedGeometry=new List<string>();}
        public static void BuildInIsolatedProject()
        {
            try
            {
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated project.");
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world=all.Single(t=>t.name==VeinsDungeonBuilder.RootName);
                if(world.Find(RootName)!=null)throw new InvalidOperationException("Preserve the existing gallery Inspector layout.");
                var report=new Report();
                void Touch(Object o){if(o==null)return;string id=GlobalObjectId.GetGlobalObjectIdSlow(o).targetObjectId.ToString();if(id!="0"&&!report.allowedOriginalIds.Contains(id))report.allowedOriginalIds.Add(id);}
                void Remove(Transform t)
                {
                    foreach(var c in t.GetComponentsInChildren<Component>(true))
                        if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light||c is CameraZone||c is MapSightSurface))throw new InvalidOperationException("Functional deletion refused: "+t.name);
                    Touch(t.parent);report.removedGeometry.Add(t.name+" "+t.position);Object.DestroyImmediate(t.gameObject);
                }
                void Move(Transform t,Transform parent,Vector3 local)
                {Touch(t);Touch(t.parent);t.SetParent(parent,false);t.localPosition=local;}
                var stone=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach(var name in Models)VeinsArrivalRoomBuilder.Import(name,stone);
                ConfigureLeaf();ConfigureCommand();
                Touch(world);var root=Group(world,RootName,Origin);root.gameObject.AddComponent<FirstBattitoLayoutMigration>();
                Place(root,Models[0],Vector3.zero);Place(root,Models[1],Vector3.zero);Place(root,Models[4],Vector3.zero);
                var bridge=Place(root,"VeinsWoodCrossing",new Vector3(8,0,3.75f));bridge.localRotation=Quaternion.Euler(0,90,0);
                foreach(Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                {
                    var p=t.position;
                    bool bounds=RetiredGeometry(p)||Mathf.Abs(p.z+23)<.01f&&p.x>-16.5f&&p.x<-13;
                    if(bounds)Remove(t);
                }
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset"),Replaced);
                var old=world.Find("2 - Primo Battito e pattuglia");
                foreach(Transform t in old.Cast<Transform>().Where(t=>t.name=="VeinsWall4").ToArray())Remove(t);
                var bend=world.Find(VeinsBendBuilder.RootName);Remove(bend.Find("Camera accesso B conservato"));
                var recruitment=world.Find("1 - Sotto l'Arena/Passaggio dopo il reclutamento");Touch(recruitment);
                recruitment.position=Origin+new Vector3(0,0,4);recruitment.rotation=Quaternion.Euler(0,90,0);recruitment.localScale=new Vector3(2,1,1);
                var state=all.Select(t=>t!=null?t.GetComponent<ExplorationStateSaveComponent>():null).Single(s=>s!=null);
                var follower=all.Select(t=>t!=null?t.GetComponent<CompanionFollower>():null).Single(s=>s!=null);
                var perception=old.Find("Punto di Percezione").GetComponent<ContextualWorldInteractable>();
                var command=old.Find("Comando di riarmo").GetComponent<ContextualWorldInteractable>();
                var outline=old.Find("Contorni del vano di servizio");Touch(outline.gameObject);
                foreach(Transform child in outline.Cast<Transform>().ToArray())Remove(child);
                Move(outline,root,Vector3.zero);MakeOutline(outline);
                Move(perception.transform,root,new Vector3(5.5f,.25f,7.6f));Touch(perception);
                perception.Configure(ChapterOneVeinsContentBuilder.FirstDiscoveryId,true,
                    Text("perception","Percezione abissale - rivela strutture nascoste"),Text("perceived","Il vano resta riconoscibile."),
                    Condition(StoryConditionKind.ProgressFlag,GameProgressFlags.JonahJoined),state,visual:outline.gameObject,
                    presentation:AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/FirstBattitoDiscovery.asset"));
                Move(command.transform,root,new Vector3(6,1.15f,12.4f));Touch(command);
                foreach(Transform child in command.transform.Cast<Transform>().ToArray())Remove(child);
                Place(command.transform,"VeinsWallCommand",new Vector3(0,0,.13f));
                var sight=Group(command.transform,"Punto visibile del comando",new Vector3(0,0,-.08f));
                command.Configure(ChapterOneVeinsContentBuilder.FirstBattitoId,false,Text("rearm","Riarma il collegamento"),Text("rearmed","Il collegamento \u00e8 riarmato."),
                    Conditions(ChapterOneVeinsContentBuilder.FirstDiscoveryId,FirstBattitoLayoutMigration.SupportId),state,GameProgressFlags.VeinsPatrolActive);
                command.ConfigureLineOfSight(sight);
                var seal=old.Find("Sigillo del Primo Battito");Move(seal,root,new Vector3(11,0,4));seal.localRotation=Quaternion.identity;
                foreach(Transform child in seal.Cast<Transform>().ToArray())Remove(child);
                Touch(seal.GetComponent<WorldMechanismPresentation>());Touch(seal.GetComponent<StoryRouteGateInteractable>());
                var parts=new List<MovingMechanismPart>();
                foreach(var lane in new[]{new Vector4(-2.75f,2.5f,0,3.1f),new Vector4(-.25f,2.5f,-1.7f,4.8f),new Vector4(2.5f,3,0,3.1f)})
                {
                    var leaf=Place(seal,"VeinsSluiceLeaf",new Vector3(0,lane.z,lane.x));leaf.localRotation=Quaternion.Euler(0,90,0);leaf.localScale=new Vector3(lane.y/3,lane.w/3.1f,1);
                    parts.Add(new MovingMechanismPart{transform=leaf,closedPosition=leaf.localPosition,openPosition=leaf.localPosition+Vector3.up*3.3f,
                        delay=lane.z<0?.15f:0,blocker=leaf.GetComponent<BoxCollider>()});
                }
                var motion=seal.GetComponent<WorldMechanismPresentation>();motion.Configure(Conditions(ChapterOneVeinsContentBuilder.FirstBattitoId),state,parts.ToArray(),1.05f,blockDuringAnimation:true);
                seal.GetComponent<StoryRouteGateInteractable>().Configure("Sigillo del Primo Battito",GameText("Sigillo del Primo Battito"),GameText("Il sigillo \u00e8 chiuso."),
                    Conditions(ChapterOneVeinsContentBuilder.FirstBattitoId),seal,null,null,Array.Empty<Collider>(),Array.Empty<Collider>());
                var supportRoot=Group(root,"Paratia da sostenere",new Vector3(1.25f,0,9.25f));
                var supportLeaf=Place(supportRoot,"VeinsSluiceLeaf",Vector3.zero);supportLeaf.localScale=new Vector3(2.5f/3,1,1);
                var supportMotion=supportRoot.gameObject.AddComponent<WorldMechanismPresentation>();supportMotion.Configure(Conditions(FirstBattitoLayoutMigration.SupportId),state,
                    new[]{new MovingMechanismPart{transform=supportLeaf,closedPosition=Vector3.zero,openPosition=Vector3.up*3.3f,blocker=supportLeaf.GetComponent<BoxCollider>()}},.9f,blockDuringAnimation:true);
                var actor=Group(root,"Punto per Sostenere la paratia",new Vector3(1.9f,.025f,8.6f));
                var supportAction=Group(root,"Sostenere la paratia",new Vector3(1.25f,.2f,8.1f));var sphere=supportAction.gameObject.AddComponent<SphereCollider>();sphere.isTrigger=true;sphere.radius=.45f;
                var support=supportAction.gameObject.AddComponent<CompanionSupportInteractable>();
                support.Configure(follower,state,supportMotion,actor,Text("support","Sostenere la paratia"),Text("supported","La paratia \u00e8 fissata sui fermi. Il passaggio resta aperto."),
                    Text("unavailable","Serve Jonah vicino alla paratia."),Text("failure","Impossibile salvare. La paratia resta sui fermi: interagisci per riprovare."));
                support.ConfigureRequirements(FirstBattitoLayoutMigration.SupportId,Conditions(ChapterOneVeinsContentBuilder.FirstDiscoveryId));support.ConfigureLayoutMigration(false);
                var reaction=Group(root,"Reazione dopo il riarmo",new Vector3(7,1.5f,6));var reactionBox=reaction.gameObject.AddComponent<BoxCollider>();reactionBox.isTrigger=true;reactionBox.size=new Vector3(15,5,14);
                var trigger=reaction.gameObject.AddComponent<WorldDialogueTrigger>();trigger.Configure(AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/FirstBattitoRearm.asset"),Conditions(ChapterOneVeinsContentBuilder.FirstBattitoId));trigger.ConfigureMechanismWait(motion);
                foreach(float z in new[]{2.625f,4.875f})
                {Barrier(root,"Bordo galleria a monte",new Vector3(3.375f,1.2f,z),new Vector3(6.75f,3,.12f));Barrier(root,"Bordo galleria a valle",new Vector3(11.625f,1.2f,z),new Vector3(4.75f,3,.12f));}
                foreach(float x in new[]{6.75f,9.25f})Barrier(root,"Lato seconda passerella",new Vector3(x,1.2f,3.75f),new Vector3(.12f,3,2.5f));
                var water=Water(root);var surfaces=new[]{water,world.Find(VeinsChannelBuilder.RootName+"/Acqua del primo canale").GetComponent<Renderer>(),bend.Find("Acqua continua del gomito").GetComponent<Renderer>()};
                root.gameObject.AddComponent<WorldWaterFlowPresentation>().Configure(state,ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant(),motion,surfaces);
                AddNetworkSignal(root,state);
                var chest=old.Find("B1 - Fasce di lino");Touch(chest);chest.position=new Vector3(-14.5f,-1.5f,-21.5f);
                var patrol=old.Find("Veins Patrol");Touch(patrol);patrol.position=new Vector3(-17,-1.5f,-18.5f);
                var contact=patrol.GetComponent<BoxCollider>();Touch(contact);contact.size=new Vector3(12,3,2);
                var safe=old.Find("Posizione sicura gf01_veins_patrol");Touch(safe);safe.position=new Vector3(-16,-1.5f,-21);
                var camera=all.Where(t=>t!=null).Select(t=>t.GetComponent<ZoneCameraController>()).Single(c=>c!=null);
                Zone(root,"Camera galleria",new Vector3(7,2,4),new Vector3(14.5f,7,8.5f),"FirstGalleryCamera",new Vector3(-5.5f,2.9f,0),camera,46);
                Zone(root,"Camera accesso laterale",new Vector3(1.25f,2,9.6f),new Vector3(3,6,4),"FirstAccessCamera",new Vector3(0,2.6f,-4),camera,47);
                Zone(root,"Camera vano di servizio",new Vector3(5.5f,2,10.6f),new Vector3(6,6,5),"FirstRoomCamera",new Vector3(-2,2.6f,-3.5f),camera,48);
                Zone(root,"Camera discesa",new Vector3(12.75f,.5f,10),new Vector3(3,7,5),"FirstDescentCamera",new Vector3(0,2.8f,-5),camera,49);
                AddLight(root,"Luce servizio sul canale",new Vector3(3,2.7f,6.4f),new Color(.94f,.82f,.65f),9,10);
                AddLight(root,"Riflesso del sigillo",new Vector3(10,2.7f,1.5f),new Color(.58f,.77f,.72f),9,10);
                AddLight(root,"Luce del vano",new Vector3(5.5f,2.7f,10.7f),new Color(.9f,.81f,.65f),7,8);
                AddLight(root,"Luce della discesa",new Vector3(12.75f,1.4f,10),new Color(.71f,.77f,.68f),5,7);
                var stage=all.Where(t=>t!=null).Select(t=>t.GetComponent<CombatWorldStage>()).Single(c=>c!=null);Touch(stage);
                var stageData=new SerializedObject(stage);var list=stageData.FindProperty("explorationVisuals");
                var visuals=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o!=null).Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                list.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];stageData.ApplyModifiedPropertiesWithoutUndo();
                CalibrateWorldRoute();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Gallery save failed.");
                var after=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));report.removedOriginalIds=Ids(before).Where(id=>!after.Contains(id)).ToList();
                File.WriteAllText("VeinsFirstGalleryPatch.json",JsonUtility.ToJson(report,true));Debug.Log("FIRST GALLERY BUILT: independent discovery/support/rearm, opaque service room, full-width seal, second crossing and descent to retained patrol.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static IEnumerable<string> Ids(string s)=>Regex.Matches(s,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static bool RetiredGeometry(Vector3 p)=>Replaced.Any(r=>p.x>=r.xMin-.01f&&p.x<=r.xMax+.01f&&p.z>=r.yMin-.01f&&p.z<=r.yMax+.01f);
        public static void RefreshInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
            var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);var report=JsonUtility.FromJson<Report>(File.ReadAllText("VeinsFirstGalleryPatch.json"));
            var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            all.Single(t=>t.name=="Passaggio dopo il reclutamento").position=Origin+new Vector3(0,0,4);
            var anchor=all.SingleOrDefault(t=>t.name=="Jonah - punto Sostenere paratia");if(anchor!=null)anchor.name="Punto per Sostenere la paratia";
            all.Single(t=>t.name=="Punto per Sostenere la paratia").localPosition=new Vector3(1.9f,.025f,8.6f);
            var edges=all.Single(t=>t.name=="01 - Pareti, sponde e archi");
            foreach(Transform part in edges.Cast<Transform>().Where(t=>RetiredGeometry(t.position)).ToArray())
            {
                foreach(var c in part.GetComponentsInChildren<Component>(true))
                    if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light)||c==null)throw new InvalidOperationException("Refusing functional geometry cleanup.");
                report.removedGeometry.Add(part.name+" "+part.position);Object.DestroyImmediate(part.gameObject);
            }
            ConfigureCommand();
            var gallery=all.Single(t=>t.name==RootName);var state=all.Where(t=>t!=null).Select(t=>t.GetComponent<ExplorationStateSaveComponent>()).Single(s=>s!=null);AddNetworkSignal(gallery,state);
            var stage=all.Where(t=>t!=null).Select(t=>t.GetComponent<CombatWorldStage>()).Single(s=>s!=null);var data=new SerializedObject(stage);var list=data.FindProperty("explorationVisuals");
            for(int i=list.arraySize-1;i>=0;i--)if(list.GetArrayElementAtIndex(i).objectReferenceValue==null){list.GetArrayElementAtIndex(i).objectReferenceValue=null;list.DeleteArrayElementAtIndex(i);}
            var present=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();
            foreach(var renderer in gallery.GetComponentsInChildren<Renderer>(true))if(present.Add(renderer)){int i=list.arraySize;list.arraySize++;list.GetArrayElementAtIndex(i).objectReferenceValue=renderer;}
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            var after=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));report.removedOriginalIds.AddRange(Ids(before).Where(id=>!after.Contains(id)&&!report.removedOriginalIds.Contains(id)));
            File.WriteAllText("VeinsFirstGalleryPatch.json",JsonUtility.ToJson(report,true));EditorApplication.Exit(0);
        }
        private static Transform Group(Transform parent,string name,Vector3 position){var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;}
        private static Transform Place(Transform parent,string model,Vector3 p){var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab"))).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        private static StoryConditionSet Conditions(params string[] ids){var set=new StoryConditionSet();set.Configure(StoryConditionMatchMode.All,ids.Select(id=>{var c=new StoryCondition();c.Configure(StoryConditionKind.EnvironmentalInteractionCompleted,id);return c;}).ToArray());return set;}
        private static StoryConditionSet Condition(StoryConditionKind kind,string id){var c=new StoryCondition();c.Configure(kind,id);var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,new[]{c});return s;}
        private static LocalizedWorldText Text(string id,string line){string key="ven26.first_gallery."+id;ChapterOneOpeningContentBuilder.AddText("UI_Exploration",key,line,line);var t=new LocalizedWorldText();t.Configure(key,line,line,"UI_Exploration");return t;}
        private static LocalizedGameText GameText(string line){var t=new LocalizedGameText();t.Configure("",line,line);return t;}
        private static void Barrier(Transform root,string name,Vector3 p,Vector3 size){var t=Group(root,name,p);t.gameObject.layer=2;t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<MapSightSurface>();}
        private static void ConfigureLeaf()
        {
            string path=VeinsDungeonBuilder.Prefabs+"/VeinsSluiceLeaf.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{foreach(var c in root.GetComponentsInChildren<MeshCollider>())Object.DestroyImmediate(c);var box=root.GetComponent<BoxCollider>();if(box==null)box=root.AddComponent<BoxCollider>();box.center=Vector3.up*1.55f;box.size=new Vector3(3,3.1f,.32f);PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void ConfigureCommand()
        {
            string path=VeinsDungeonBuilder.Prefabs+"/VeinsWallCommand.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{foreach(var c in root.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void AddNetworkSignal(Transform root,ExplorationStateSaveComponent state)
        {
            var existing=root.Find("Impulso verso la rete");
            if(existing!=null){var data=new SerializedObject(existing.GetComponent<WorldMechanismPresentation>());data.FindProperty("hideOpenVisualsWhenIdle").boolValue=true;data.ApplyModifiedPropertiesWithoutUndo();return;}
            string path=VeinsDungeonBuilder.Data+"/FirstNetworkSignal.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/WorldPerceptionOutline.shader"));material.SetColor("_Color",new Color(.95f,.68f,.25f,.85f));AssetDatabase.CreateAsset(material,path);}
            var signal=Group(root,"Impulso verso la rete",Vector3.zero);var body=Group(signal,"Segnale del collegamento",new Vector3(6,1.4f,12.4f));
            var line=body.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.SetPositions(new[]{Vector3.left*.15f,Vector3.right*.15f});line.startWidth=line.endWidth=.07f;line.sharedMaterial=material;line.shadowCastingMode=ShadowCastingMode.Off;
            signal.gameObject.AddComponent<WorldMechanismPresentation>().Configure(Conditions(ChapterOneVeinsContentBuilder.FirstBattitoId),state,
                new[]{new MovingMechanismPart{transform=body,closedPosition=body.localPosition,openPosition=new Vector3(16,1.4f,3.75f),delay=1.2f}},1.05f,visibleWhenOpen:new[]{body.gameObject},transientOpenVisuals:true);
        }
        private static void MakeOutline(Transform root)
        {
            string path=VeinsDungeonBuilder.Data+"/FirstPerceptionOutline.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/WorldPerceptionOutline.shader"));AssetDatabase.CreateAsset(m,path);}
            var p=new[]{new Vector3(3,.08f,8.65f),new Vector3(8,.08f,8.65f),new Vector3(8,.08f,12.55f),new Vector3(3,.08f,12.55f)};
            for(int i=0;i<4;i++)
            {Line(p[i],p[(i+1)%4]);Line(p[i]+Vector3.up*2.7f,p[(i+1)%4]+Vector3.up*2.7f);Line(p[i],p[i]+Vector3.up*2.7f);}
            void Line(Vector3 a,Vector3 b){var line=Group(root,"Contorno percepito",Vector3.zero).gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.SetPositions(new[]{a,b});line.startWidth=line.endWidth=.025f;line.sharedMaterial=m;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;}
        }
        private static Renderer Water(Transform root)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();float start=8.5f+Mathf.PI*3.75f/4;
            for(int i=0;i<=17;i++)
            {vertices.Add(new Vector3(i,-.7f,4.75f));vertices.Add(new Vector3(i,-.7f,2.75f));uv.Add(new Vector2(0,start+i/2f));uv.Add(new Vector2(1,start+i/2f));if(i<17){int k=i*2;indices.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}
            var mesh=new Mesh{name="FirstGalleryWater"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/FirstGalleryWater.asset");
            var t=Group(root,"Acqua del Primo Battito",Vector3.zero);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");r.shadowCastingMode=ShadowCastingMode.Off;return r;
        }
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string file,Vector3 offset,ZoneCameraController camera,int priority)
        {var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1,.2f),58,7,9);AssetDatabase.CreateAsset(profile,VeinsDungeonBuilder.Data+"/"+file+".asset");var t=Group(root,name,p);t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);}
        private static void AddLight(Transform root,string name,Vector3 p,Color color,float intensity,float range){var l=Group(root,name,p).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        private static void CalibrateWorldRoute()
        {
            var world=AssetDatabase.LoadAssetAtPath<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");
            var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(VeinsDungeonBuilder.Data+"/VeinsMap.asset");
            var data=new SerializedObject(world);var entries=data.FindProperty("areaPlacements");
            for(int i=0;i<entries.arraySize;i++)
            {
                var entry=entries.GetArrayElementAtIndex(i);if(entry.FindPropertyRelative("area").objectReferenceValue!=area)continue;
                var paths=entry.FindPropertyRelative("routeSegments");
                var old=new List<Vector2[]>();for(int j=0;j<paths.arraySize;j++)
                {var p=paths.GetArrayElementAtIndex(j);old.Add(new[]{p.FindPropertyRelative("worldStart").vector2Value,p.FindPropertyRelative("worldEnd").vector2Value,p.FindPropertyRelative("mapStart").vector2Value,p.FindPropertyRelative("mapEnd").vector2Value});}
                if(old.Count<3)throw new InvalidOperationException("Missing original world-route calibration.");
                var points=new[]{new Vector2(-42,-44.5f),new Vector2(-37,-44.5f),new Vector2(-34,-44),new Vector2(-34,-35),new Vector2(-33,-31),new Vector2(-31,-28.5f),new Vector2(-22,-28),new Vector2(-15,-28),new Vector2(-15,-22),new Vector2(-17,-18)};
                var lengths=new float[points.Length];for(int j=1;j<points.Length;j++)lengths[j]=lengths[j-1]+Vector2.Distance(points[j-1],points[j]);
                var updated=new List<Vector2[]>();for(int j=1;j<points.Length;j++)updated.Add(new[]{points[j-1],points[j],Vector2.Lerp(old[0][2],old[1][3],lengths[j-1]/lengths.Last()),Vector2.Lerp(old[0][2],old[1][3],lengths[j]/lengths.Last())});
                updated.AddRange(old.Skip(2));paths.arraySize=updated.Count;
                for(int j=0;j<updated.Count;j++){var p=paths.GetArrayElementAtIndex(j);p.FindPropertyRelative("worldStart").vector2Value=updated[j][0];p.FindPropertyRelative("worldEnd").vector2Value=updated[j][1];p.FindPropertyRelative("mapStart").vector2Value=updated[j][2];p.FindPropertyRelative("mapEnd").vector2Value=updated[j][3];}
                data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(world);return;
            }
            throw new InvalidOperationException("Veins placement is missing from the world map.");
        }
    }
}
