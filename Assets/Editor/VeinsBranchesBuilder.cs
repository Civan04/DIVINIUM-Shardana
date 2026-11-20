using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsBranchesBuilder
    {
        public const string RootName="Rami laterali - Sfogo deposito e affaccio";
        public const string WaterBarrierName="Limite acqua della rampa";
        public static readonly string[] Models={"VeinsReserveRoom","VeinsReserveRamp","VeinsDryStore","VeinsDryStoreHall","VeinsObservation"};
        public static readonly Rect[] Replaced=BranchesLayoutSaveMigration.NewFootprints.Concat(BranchesLayoutSaveMigration.Retired).ToArray();
        [Serializable]private sealed class Report{public List<string> allowedOriginalIds=new List<string>();public List<string> removedOriginalIds=new List<string>();public List<string> removedGeometry=new List<string>();}
        public static void BuildInIsolatedProject()
        {
            try
            {
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsDungeonBuilder.RootName);
                if(world.Find(RootName)!=null)throw new InvalidOperationException("Preserve the existing branch Inspector layout.");
                var report=new Report();
                void Touch(Object o){if(o==null)return;string id=GlobalObjectId.GetGlobalObjectIdSlow(o).targetObjectId.ToString();if(id!="0"&&!report.allowedOriginalIds.Contains(id))report.allowedOriginalIds.Add(id);}
                void Remove(Transform t)
                {
                    if(t==null)throw new InvalidOperationException("Missing retired branch geometry.");
                    foreach(var c in t.GetComponentsInChildren<Component>(true))if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light||c is MapSightSurface))throw new InvalidOperationException("Functional deletion refused: "+t.name);
                    Touch(t.parent);report.removedGeometry.Add(t.name+" "+t.position);Object.DestroyImmediate(t.gameObject);
                }
                var stone=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach(string model in Models.Concat(new[]{"VeinsCollectorShell"}))VeinsArrivalRoomBuilder.Import(model,stone);
                foreach(string model in Models.Concat(new[]{"VeinsCollectorShell"}))RefreshNativePrefab(model,stone);
                Touch(world);var root=Group(world,RootName,BranchesLayoutSaveMigration.Origin);root.gameObject.AddComponent<BranchesLayoutSaveMigration>();
                foreach(string model in Models.Take(5))Place(root,model,BranchesLayoutSaveMigration.Origin);
                ObservationRamp(root);
                foreach(Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                    if(Replaced.Any(r=>t.position.x>=r.xMin-.01f&&t.position.x<=r.xMax+.01f&&t.position.z>=r.yMin-.01f&&t.position.z<=r.yMax+.01f))Remove(t);
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/DryWalkways.asset"),Replaced);
                var old=world.Find("3 - Grande Collettore e rami laterali");
                foreach(Transform t in old.Cast<Transform>().Where(t=>t.name=="VeinsArch4"&&Vector3.Distance(t.position,new Vector3(16,0,23))<.1f).ToArray())Remove(t);
                void Move(Transform t,Transform parent,Vector3 point){Touch(t);Touch(t.parent);t.SetParent(parent,true);t.position=point;}
                var sfogo=old.Find("Sfogo Sepolto");Move(sfogo,root,Vector3.zero);
                Remove(sfogo.Find("Acqua Sfogo"));
                var b2=sfogo.Find("B2 - Nucleo delle Vene");Move(b2,sfogo,new Vector3(8,-4.075f,-26.25f));
                Move(old.Find("B3 - Deposito asciutto"),root,new Vector3(34.5f,-1.475f,-6));
                root.Find("B3 - Deposito asciutto").rotation=Quaternion.Euler(0,90,0);
                var perception=sfogo.Find("Percezione della riserva").GetComponent<ContextualWorldInteractable>();
                Move(perception.transform,sfogo,new Vector3(3.8f,-2.975f,-26.25f));Touch(perception);
                var perceptionData=new SerializedObject(perception);perceptionData.FindProperty("discoveredVisual").objectReferenceValue=null;perceptionData.ApplyModifiedPropertiesWithoutUndo();
                var outline=sfogo.Find("Riserva percepita");Touch(outline.gameObject);foreach(Transform t in outline.Cast<Transform>().ToArray())Remove(t);
                Move(outline,sfogo,b2.position);MakeOutline(outline);outline.gameObject.SetActive(true);
                perception.ConfigurePerceptionPreview(outline.gameObject);
                var command=sfogo.Find("Scarico di manutenzione").GetComponent<ContextualWorldInteractable>();Touch(command);
                Move(command.transform,sfogo,new Vector3(12,-1.85f,-21.2f));
                foreach(Transform t in command.transform.Cast<Transform>().ToArray())Remove(t);
                Place(command.transform,"VeinsWallCommand",command.transform.position);
                var sight=Group(command.transform,"Punto visibile dello scarico",new Vector3(12,-1.85f,-21.4f));command.ConfigureLineOfSight(sight);
                var commandData=new SerializedObject(command);var dialogue=(DialogueAsset)commandData.FindProperty("dialogue").objectReferenceValue;
                commandData.FindProperty("dialogue").objectReferenceValue=null;commandData.ApplyModifiedPropertiesWithoutUndo();
                var water=Water(sfogo);var limit=Group(sfogo,WaterBarrierName,new Vector3(10,-2.975f,-23));
                limit.gameObject.layer=2;var blocker=limit.gameObject.AddComponent<BoxCollider>();blocker.center=Vector3.up*.65f;blocker.size=new Vector3(2.2f,1.5f,.15f);
                var motion=sfogo.GetComponent<WorldMechanismPresentation>();Touch(motion);
                motion.Configure(Conditions(Condition(StoryConditionKind.EnvironmentalInteractionCompleted,BranchesLayoutSaveMigration.DrainId)),Object.FindFirstObjectByType<ExplorationStateSaveComponent>(),new[]{
                    new MovingMechanismPart{transform=water.transform,closedPosition=water.transform.localPosition,openPosition=water.transform.localPosition+Vector3.down*1.5f,blocker=blocker}},1.2f);
                var reaction=Group(sfogo,"Reazione dopo lo scarico",new Vector3(8,-1.5f,-26));var contact=reaction.gameObject.AddComponent<BoxCollider>();contact.isTrigger=true;contact.size=new Vector3(13,7,11);
                var trigger=reaction.gameObject.AddComponent<WorldDialogueTrigger>();trigger.Configure(dialogue,Conditions(
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,BranchesLayoutSaveMigration.DrainId),
                    Condition(StoryConditionKind.PickupCollected,ChapterOneVeinsContentBuilder.CorePickupId,true)));trigger.ConfigureMechanismWait(motion);
                Edges(root);var camera=Object.FindFirstObjectByType<ZoneCameraController>();
                Zone(root,"Camera discesa Sfogo",new Vector3(8,-.5f,-15.5f),new Vector3(4,8,11),"ReserveRampCamera",new Vector3(.7f,2.7f,3.8f),camera,81);
                Zone(root,"Camera Sfogo",new Vector3(8,-1.5f,-26),new Vector3(12,8,10),"ReserveRoomCamera",new Vector3(.4f,3,3),camera,82,new Vector3(0,1,0));
                Zone(root,"Camera comando scarico",new Vector3(12,-1.5f,-22.2f),new Vector3(4,8,2.2f),"ReserveCommandCamera",new Vector3(-3.4f,2.6f,-.3f),camera,84,new Vector3(0,1,0),64);
                Zone(root,"Camera fondo vasca",new Vector3(8,-3.5f,-26.25f),new Vector3(6,2,4),"ReserveBasinCamera",new Vector3(1.3f,3.5f,2.4f),camera,83);
                Zone(root,"Camera raccordo deposito",new Vector3(25,0,-6),new Vector3(6,8,4),"StoreHallCamera",new Vector3(-3.7f,2.6f,.7f),camera,81);
                Zone(root,"Camera deposito",new Vector3(32,0,-6),new Vector3(8,8,7),"StoreRoomCamera",new Vector3(-3.2f,2.8f,-2.5f),camera,82);
                Zone(root,"Camera vestibolo affaccio",new Vector3(16,0,16),new Vector3(4,8,4),"ObservationVestibuleCamera",new Vector3(.6f,2.5f,-3.8f),camera,81);
                Zone(root,"Camera scala affaccio",new Vector3(11.5f,1,16),new Vector3(5,8,4),"ObservationStairsCamera",new Vector3(3.4f,2.4f,.6f),camera,82);
                Zone(root,"Camera alcova",new Vector3(6,1,16),new Vector3(6,8,4),"ObservationAlcoveCamera",new Vector3(2,2.2f,1.4f),camera,83,new Vector3(0,1,0),70);
                foreach(var p in new[]{new Vector3(6.8f,-1.475f,-11.5f),new Vector3(13,-2.975f,-22),new Vector3(3,-2.975f,-29),new Vector3(29,-1.475f,-8.4f),new Vector3(35,-1.475f,-3.5f),new Vector3(17,-1.475f,17),new Vector3(3.6f,.025f,17.3f)})Lamp(root,p);
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);var data=new SerializedObject(stage);var list=data.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o!=null).Concat(root.GetComponentsInChildren<Renderer>(true)).Concat(world.Find(VeinsCollectorBuilder.RootName).GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                list.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Branch scene save failed.");
                var ids=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));report.removedOriginalIds=Ids(before).Where(id=>!ids.Contains(id)).ToList();File.WriteAllText("VeinsBranchesPatch.json",JsonUtility.ToJson(report,true));
                Debug.Log("BRANCHES BUILT: independent reserve/drain/chest, dry store, supported observation alcove and retained encounter/reward identities.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void TuneInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
            foreach(var p in new[]{("ObservationAlcoveCamera",new Vector3(2,2.2f,1.4f),new Vector3(0,1,0)),
                ("ReserveRoomCamera",new Vector3(.4f,3,3),new Vector3(0,1,0)),("ReserveBasinCamera",new Vector3(1.3f,3.5f,2.4f),new Vector3(0,1,.2f))})
            {var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/"+p.Item1+".asset");profile.Configure(p.Item2,p.Item3,p.Item1=="ObservationAlcoveCamera"?70:58,7,9);EditorUtility.SetDirty(profile);}
            var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
            if(root.Find("Camera comando scarico")==null)
            {
                Zone(root,"Camera comando scarico",new Vector3(12,-1.5f,-22.2f),new Vector3(4,8,2.2f),"ReserveCommandCamera",new Vector3(-3.4f,2.6f,-.3f),Object.FindFirstObjectByType<ZoneCameraController>(),84,new Vector3(0,1,0),64);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Command camera scene save failed.");
            }
            ObservationRamp(root);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Observation collision scene save failed.");
            AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        private static IEnumerable<string> Ids(string text)=>Regex.Matches(text,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static void RefreshNativePrefab(string model,Material stone)
        {
            string path=VeinsDungeonBuilder.Prefabs+"/"+model+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var c=f.GetComponent<MeshCollider>();
                    if(c==null){c=f.gameObject.AddComponent<MeshCollider>();f.GetComponent<Renderer>().sharedMaterial=stone;}
                    c.sharedMesh=f.sharedMesh;
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        internal static void RefreshObservationCollision(Transform root)=>ObservationRamp(root,true);
        private static void ObservationRamp(Transform root,bool refreshCollision=false)
        {
            var visual=root.Find("VeinsObservation").GetComponentsInChildren<MeshFilter>(true).Single();
            string path=VeinsDungeonBuilder.Data+"/ObservationCollision.asset";
            var collision=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(collision==null||refreshCollision)
            {
                // Unity merges OBJ objects: filter only stair triangles from the combined collision mesh.
                var vertices=visual.sharedMesh.vertices;var source=visual.sharedMesh.triangles;var kept=new List<int>();
                bool Stair(int index)
                {
                    Vector3 p=visual.transform.TransformPoint(vertices[index]);
                    return p.x>=8.999f&&p.x<=14.001f&&p.z>=14.599f&&p.z<=18.001f&&p.y<=.026f;
                }
                for(int i=0;i<source.Length;i+=3)
                    if(!(Stair(source[i])&&Stair(source[i+1])&&Stair(source[i+2])))kept.AddRange(new[]{source[i],source[i+1],source[i+2]});
                if(kept.Count>=source.Length)throw new InvalidOperationException("The observation stair collision was not identified.");
                var updated=Object.Instantiate(visual.sharedMesh);updated.name="ObservationCollision";updated.triangles=kept.ToArray();updated.RecalculateBounds();
                if(collision==null){collision=updated;AssetDatabase.CreateAsset(collision,path);}
                else{EditorUtility.CopySerialized(updated,collision);Object.DestroyImmediate(updated);EditorUtility.SetDirty(collision);}
            }
            visual.GetComponent<MeshCollider>().sharedMesh=collision;
            PrefabUtility.RecordPrefabInstancePropertyModifications(visual.GetComponent<MeshCollider>());
            if(root.Find("Collisione continua della scala")!=null)return;
            // A continuous collision plane avoids riser catches without replacing the rendered stair model.
            var mesh=new Mesh{name="ObservationWalkRamp"};mesh.vertices=new[]{new Vector3(9,.025f,14.6f),new Vector3(9,.025f,18),new Vector3(14,-1.475f,18),new Vector3(14,-1.475f,14.6f)}.Select(p=>p-BranchesLayoutSaveMigration.Origin).ToArray();
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/ObservationWalkRamp.asset");
            var ramp=Group(root,"Collisione continua della scala",BranchesLayoutSaveMigration.Origin);ramp.gameObject.layer=2;ramp.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;ramp.gameObject.AddComponent<MapSightSurface>();
        }
        private static Transform Group(Transform parent,string name,Vector3 world){var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=world;return t;}
        private static Transform Place(Transform parent,string name,Vector3 world){var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab"))).transform;t.SetParent(parent,false);t.position=world;return t;}
        private static StoryCondition Condition(StoryConditionKind kind,string key,bool negate=false){var c=new StoryCondition();c.Configure(kind,key,configuredNegate:negate);return c;}
        private static StoryConditionSet Conditions(params StoryCondition[] values){var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,values);return s;}
        private static void Barrier(Transform root,string name,Vector3 p,Vector3 size){var t=Group(root,name,p);t.gameObject.layer=2;t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<MapSightSurface>();}
        private static void Edges(Transform root)
        {
            Barrier(root,"Limite Sfogo ovest",new Vector3(4.9f,-1.8f,-26.25f),new Vector3(.12f,3,4.2f));
            Barrier(root,"Limite Sfogo est",new Vector3(11.1f,-1.8f,-26.25f),new Vector3(.12f,3,4.2f));
            Barrier(root,"Limite Sfogo sud",new Vector3(8,-1.8f,-28.35f),new Vector3(6.2f,3,.12f));
            Barrier(root,"Limite Sfogo nord",new Vector3(6.9f,-1.8f,-24.15f),new Vector3(4,3,.12f));
            Barrier(root,"Limite affaccio",new Vector3(6,1.2f,14.75f),new Vector3(4.1f,3,.12f));
        }
        internal static Mesh CreateReserveWaterMesh()
        {
            // Include the ramp mouth; the solid slope itself clips the surface at the waterline.
            var points=new[]{new Vector3(5,-3.15f,-28.25f),new Vector3(5,-3.15f,-24.25f),new Vector3(9,-3.15f,-24.25f),
                new Vector3(9,-3.15f,-23),new Vector3(11,-3.15f,-23),new Vector3(11,-3.15f,-28.25f)};
            var mesh=new Mesh{name="ReserveWater"};mesh.vertices=points.Select(p=>p-BranchesLayoutSaveMigration.Origin).ToArray();
            mesh.uv=points.Select(p=>new Vector2((p.x-5)*.5f,(p.z+28.25f)*.5f)).ToArray();
            mesh.triangles=new[]{0,1,2,0,2,5,2,4,5,2,3,4};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static Renderer Water(Transform root)
        {
            var mesh=CreateReserveWaterMesh();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/ReserveWater.asset");
            var t=Group(root,"Acqua mobile dello Sfogo",BranchesLayoutSaveMigration.Origin);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");r.shadowCastingMode=ShadowCastingMode.Off;return r;
        }
        private static void MakeOutline(Transform root)
        {
            var points=new[]{new Vector3(-.6f,.1f,-.4f),new Vector3(.6f,.1f,-.4f),new Vector3(.6f,.1f,.4f),new Vector3(-.6f,.1f,.4f)};
            for(int i=0;i<4;i++){Line(points[i],points[(i+1)%4]);Line(points[i]+Vector3.up*.75f,points[(i+1)%4]+Vector3.up*.75f);Line(points[i],points[i]+Vector3.up*.75f);}
            void Line(Vector3 a,Vector3 b){var t=Group(root,"Contorno del baule",root.position);var l=t.gameObject.AddComponent<LineRenderer>();l.useWorldSpace=false;l.positionCount=2;l.SetPositions(new[]{a,b});l.startWidth=l.endWidth=.025f;l.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/FirstPerceptionOutline.mat");l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;}
        }
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string file,Vector3 offset,ZoneCameraController camera,int priority,Vector3? look=null,float fov=58)
        {var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,look??new Vector3(0,1,.2f),fov,7,9);AssetDatabase.CreateAsset(profile,VeinsDungeonBuilder.Data+"/"+file+".asset");var t=Group(root,name,p);t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);}
        private static void Lamp(Transform root,Vector3 p){Place(root,"VeinsLamp",p);var l=Group(root,"Luce calda dei rami",p+Vector3.up*1.9f).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(.88f,.81f,.65f);l.intensity=8;l.range=9;l.shadows=LightShadows.None;}
    }
}
