using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsColonyBuilder
    {
        public const string RootName = "Anello della colonia - vasca e dispensa";
        public static readonly string[] Models = { "VeinsColonyRoom", "VeinsColonyChannel", "VeinsBlobPantry", "VeinsColonyWestRamp", "VeinsColonyReturn" };
        public static readonly Rect[] Replaced = ColonyLayoutSaveMigration.Footprints.Concat(new[] { Rect.MinMaxRect(-18,2,-17,6) }).ToArray();
        [Serializable] private sealed class Report
        {
            public List<string> allowedOriginalIds = new List<string>();
            public List<string> removedOriginalIds = new List<string>();
            public List<string> removedGeometry = new List<string>();
        }
        public static void BuildInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification") throw new InvalidOperationException("Use isolated project.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before = File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == VeinsDungeonBuilder.RootName);
                if (world.Find(RootName) != null) throw new InvalidOperationException("Preserve the existing Colony Inspector layout.");
                var report = new Report();
                void Touch(Object obj)
                {
                    if (obj == null) return;
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if (id != "0" && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                void Remove(Transform t)
                {
                    foreach (var c in t.GetComponentsInChildren<Component>(true))
                        if (!(c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is Light || c is MapSightSurface))
                            throw new InvalidOperationException("Functional deletion refused: " + t.name);
                    Touch(t.parent); report.removedGeometry.Add(t.name + " " + t.position); Object.DestroyImmediate(t.gameObject);
                }
                foreach (string model in Models) VeinsArrivalRoomBuilder.Import(model, AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath));
                Touch(world); var root = Group(world, RootName, ColonyLayoutSaveMigration.Origin);
                root.gameObject.AddComponent<ColonyLayoutSaveMigration>();
                foreach (string model in Models) Place(root, model, ColonyLayoutSaveMigration.Origin);
                foreach (Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                    if (Inside(t.position.x, t.position.z)) Remove(t);
                foreach (string name in new[] { "Acqua Colonia", "Fondo -29 4" }) Remove(world.Find(name));
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"), Replaced);
                var old = world.Find("3 - Grande Collettore e rami laterali");
                void Reparent(Transform t, Vector3 point)
                { Touch(t); Touch(t.parent); t.SetParent(root, true); t.position = point; }
                var hostile = old.Find("Difesa della colonia"); Reparent(hostile, new Vector3(-29.4f,-2.975f,5.5f));
                Touch(hostile.GetComponent<WorldEncounterActor>()); Touch(hostile.Find("Presenza visibile").gameObject);
                hostile.GetComponent<WorldEncounterActor>().ConfigureActivationVisibility(true);
                var colonyContact = hostile.GetComponent<BoxCollider>(); Touch(colonyContact); colonyContact.size = new Vector3(2.8f,3,5.7f);
                var bodies = hostile.Find("Presenza visibile").Cast<Transform>().ToArray();
                for(int i=0;i<bodies.Length;i++){Touch(bodies[i]);bodies[i].localPosition=new Vector3(0,0,i==0?-.5f:1);}
                Reparent(old.Find("Posizione sicura gf01_veins_colony"),ColonyLayoutSaveMigration.SafeColony);
                var peaceful=old.Find("Colonia viva - nessun respawn");Reparent(peaceful,hostile.position);
                for(int i=0;i<peaceful.childCount;i++){Touch(peaceful.GetChild(i));peaceful.GetChild(i).localPosition=new Vector3(0,0,i==0?-.5f:1);}
                Reparent(old.Find("Cure della colonia"),hostile.position);
                var blob=old.Find("Blob nel canale");Reparent(blob,new Vector3(-23.9f,-2.975f,24.2f));
                var blobContact=blob.GetComponent<BoxCollider>();Touch(blobContact);blobContact.size=new Vector3(2.6f,3,2);
                var blobVisual=blob.Find("Presenza visibile");Touch(blobVisual);blobVisual.localPosition=new Vector3(-1.25f,0,0);
                Reparent(old.Find("Posizione sicura gf01_veins_blob"),new Vector3(-20,-2.975f,21.5f));
                var returnTrigger=old.Find("Ritorno alla vasca suggerito");Reparent(returnTrigger,new Vector3(-23.9f,-2.975f,24.2f));
                var returnContact=returnTrigger.GetComponent<BoxCollider>();Touch(returnContact);returnContact.size=new Vector3(5,3,5);

                Water(root,"Acqua della colonia","ColonyPoolWater",new[]{Rect.MinMaxRect(-28,3.5f,-23,7.5f)},-3.35f);
                var feeder=Water(root,"Alimentazione della colonia","ColonyFeederWater",new[]{Rect.MinMaxRect(-27.5f,7.5f,-25.75f,29)},-3.35f);
                root.gameObject.AddComponent<WorldWaterFlowPresentation>().ConfigureEncounterFlow(Object.FindFirstObjectByType<ExplorationStateSaveComponent>(),"gf01_veins_blob",new[]{feeder});
                Edges(root);
                var camera=Object.FindFirstObjectByType<ZoneCameraController>();
                Zone(root,"Camera colonia",new Vector3(-24,-1,6),new Vector3(14.5f,8,10.5f),"ColonyRoomCamera",new Vector3(2.4f,2.7f,-2.4f),camera,75);
                Zone(root,"Camera rampa ovest",new Vector3(-11.5f,-.5f,4),new Vector3(11,8,4.5f),"ColonyWestRampCamera",new Vector3(3.7f,2.4f,.3f),camera,73);
                Zone(root,"Camera canale della colonia",new Vector3(-24.75f,-1,15),new Vector3(5.5f,8,8),"ColonyChannelCamera",new Vector3(.7f,2.6f,-4),camera,76);
                Zone(root,"Camera dispensa",new Vector3(-24,-1,24),new Vector3(12.5f,8,10),"ColonyPantryCamera",new Vector3(1.1f,2.9f,-3.8f),camera,75);
                Zone(root,"Camera ritorno nord",new Vector3(-8,-1,22),new Vector3(20,8,4),"ColonyReturnCamera",new Vector3(-4,2.5f,.4f),camera,73);
                Zone(root,"Camera rampa nord",new Vector3(0,-.5f,17),new Vector3(4,8,6),"ColonyNorthRampCamera",new Vector3(.3f,2.5f,-3.8f),camera,77);
                foreach(var p in new[]{new Vector3(-30,-2.975f,8.5f),new Vector3(-18.5f,-2.975f,9),new Vector3(-22.7f,-2.975f,16),new Vector3(-19.5f,-2.975f,27.4f),new Vector3(-20,-2.975f,20),new Vector3(-10,-2.975f,23)})Lamp(root,p);
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);
                var data=new SerializedObject(stage);var visuals=data.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,visuals.arraySize).Select(i=>visuals.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o!=null).Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                visuals.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)visuals.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Colony scene save failed.");
                var ids=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));report.removedOriginalIds=Ids(before).Where(id=>!ids.Contains(id)).ToList();
                File.WriteAllText("VeinsColonyPatch.json",JsonUtility.ToJson(report,true));Debug.Log("COLONY BUILT: separate optional encounter bays, two native entrances, retained service and encounter-driven local water.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static bool Inside(float x,float z)=>Replaced.Any(r=>x>=r.xMin-.01f&&x<=r.xMax+.01f&&z>=r.yMin-.01f&&z<=r.yMax+.01f);
        public static void TuneInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
            var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ColonyRoomCamera.asset");
            profile.Configure(new Vector3(2.4f,2.7f,-2.4f),new Vector3(0,1,.2f),58,7,9);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        private static IEnumerable<string> Ids(string text)=>Regex.Matches(text,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static Transform Group(Transform parent,string name,Vector3 world){var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=world;return t;}
        private static Transform Place(Transform parent,string name,Vector3 world){var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+name+".prefab"))).transform;t.SetParent(parent,false);t.position=world;return t;}
        private static void Barrier(Transform root,string name,Vector3 p,Vector3 size){var t=Group(root,name,p);t.gameObject.layer=2;t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<MapSightSurface>();}
        private static void Edges(Transform root)
        {
            Barrier(root,"Limite vasca ovest",new Vector3(-28.1f,-1.8f,5.5f),new Vector3(.12f,3,4));
            Barrier(root,"Limite vasca est",new Vector3(-22.9f,-1.8f,5.5f),new Vector3(.12f,3,4));
            Barrier(root,"Limite vasca sud",new Vector3(-25.5f,-1.8f,3.4f),new Vector3(5,3,.12f));
            Barrier(root,"Limite vasca nord",new Vector3(-25.5f,-1.8f,7.6f),new Vector3(5,3,.12f));
            foreach(var span in new[]{new Vector2(11,20.5f),new Vector2(23,29)})
                Barrier(root,"Limite alimentazione est",new Vector3(-25.6f,-1.8f,(span.x+span.y)*.5f),new Vector3(.12f,3,span.y-span.x));
            foreach(var span in new[]{new Vector2(19,20.5f),new Vector2(23,29)})
                Barrier(root,"Limite alimentazione ovest",new Vector3(-27.6f,-1.8f,(span.x+span.y)*.5f),new Vector3(.12f,3,span.y-span.x));
            foreach(float z in new[]{20.42f,23.08f})Barrier(root,"Limite passerella",new Vector3(-26.5f,-1.8f,z),new Vector3(2.7f,3,.12f));
        }
        private static Renderer Water(Transform root,string name,string file,Rect[] rectangles,float level)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            foreach(var r in rectangles)
            {
                int nx=Mathf.CeilToInt(r.width),nz=Mathf.CeilToInt(r.height);
                for(int ix=0;ix<nx;ix++)for(int iz=0;iz<nz;iz++)
                {
                    int k=vertices.Count;float x0=Mathf.Lerp(r.xMin,r.xMax,(float)ix/nx),x1=Mathf.Lerp(r.xMin,r.xMax,(ix+1f)/nx),z0=Mathf.Lerp(r.yMin,r.yMax,(float)iz/nz),z1=Mathf.Lerp(r.yMin,r.yMax,(iz+1f)/nz);
                    foreach(var p in new[]{new Vector2(x0,z0),new Vector2(x0,z1),new Vector2(x1,z1),new Vector2(x1,z0)}){vertices.Add(new Vector3(p.x,level,p.y)-ColonyLayoutSaveMigration.Origin);uv.Add(p/2);}
                    triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            var mesh=new Mesh{name=file};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/"+file+".asset");
            var t=Group(root,name,ColonyLayoutSaveMigration.Origin);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;return renderer;
        }
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string file,Vector3 offset,ZoneCameraController camera,int priority)
        {var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1,.2f),58,7,9);AssetDatabase.CreateAsset(profile,VeinsDungeonBuilder.Data+"/"+file+".asset");var t=Group(root,name,p);t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);}
        private static void Lamp(Transform root,Vector3 p)
        {Place(root,"VeinsLamp",p);var light=Group(root,"Luce dell'anello",p+Vector3.up*1.9f).gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(.88f,.81f,.65f);light.intensity=9;light.range=10;light.shadows=LightShadows.None;}
    }
}
