using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsChannelBuilder
    {
        public const string RootName = "Canale di collegamento - primo rettilineo";
        public static readonly Vector3 Origin = new Vector3(-35.5f, 0, -48.5f);
        public const float CrossingZ = -39f;
        public static readonly string[] Models = { "VeinsChannelStraight", "VeinsChannelInlet", "VeinsWoodCrossing", "VeinsChannelOutlet" };
        public static readonly Rect[] DrySurfaces = VeinsArrivalRoomCleanup.ReplacedFloors.Concat(new[] {
            Rect.MinMaxRect(-35.5f,-48.5f,-32.5f,-34.5f), Rect.MinMaxRect(-30,-48.5f,-27.5f,-34.5f),
            Rect.MinMaxRect(-32.75f,-40.25f,-29.75f,-37.75f), Rect.MinMaxRect(-35.5f,-34.5f,-32.5f,-30)
        }).ToArray();
        public static readonly Rect[] RetiredFloor = {
            Rect.MinMaxRect(-45,-48,-31,-36), Rect.MinMaxRect(-40,-36,-36,-30),
            Rect.MinMaxRect(-36.1f,-48.5f,-26.9f,-34.1f), Rect.MinMaxRect(-35.8f,-34.5f,-32.2f,-30)
        };
        public static bool GroundAt(float x,float z,out float height)
        {
            height=.025f;
            if(FinalVeinsLayoutSaveMigration.Owns(x,z))return FinalVeinsLayoutSaveMigration.GroundAt(x,z,out height);
            bool first=VeinsFirstGalleryBuilder.Owns(x,z);
            if(first&&VeinsFirstGalleryBuilder.GroundAt(x,z,out height))return true;
            if(BranchesLayoutSaveMigration.Owns(x,z))return BranchesLayoutSaveMigration.GroundAt(x,z,
                UnityEngine.Object.FindFirstObjectByType<ExplorationStateSaveComponent>()?.IsInteractionCompleted(BranchesLayoutSaveMigration.DrainId)==true,out height);
            if(ColonyLayoutSaveMigration.Owns(x,z))return ColonyLayoutSaveMigration.GroundAt(x,z,out height);
            if(PressureGalleryLayoutSaveMigration.Owns(x,z))return PressureGalleryLayoutSaveMigration.GroundAt(x,z,out height);
            if(CollectorLayoutSaveMigration.Owns(x,z))return CollectorLayoutSaveMigration.GroundAt(x,z,out height);
            if(PatrolLayoutSaveMigration.Owns(x,z))return PatrolLayoutSaveMigration.GroundAt(x,z,out height);
            if(first)return false;
            if(VeinsBendBuilder.Footprint.Contains(new Vector2(x,z)))return VeinsBendBuilder.GroundAt(x,z,out height);
            if(z < -30 && x >= -46.4f && x <= -26.9f && z >= -51.8f)
            {height=.025f;return DrySurfaces.Any(r=>r.Contains(new Vector2(x,z)));}
            return VeinsDungeonBuilder.GroundAt(x,z,out height);
        }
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
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before = File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world = nodes.Single(t => t.name == VeinsDungeonBuilder.RootName);
                if (world.Find(RootName) != null) throw new InvalidOperationException("Preserve the existing channel Inspector arrangement.");
                var report = new Report();
                void Touch(Object obj)
                {
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if (id != "0" && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                void Remove(Transform part)
                {
                    foreach (var c in part.GetComponentsInChildren<Component>(true))
                        if (!(c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is Light) &&
                            c.GetType().FullName != "UnityEngine.Rendering.Universal.UniversalAdditionalLightData")
                            throw new InvalidOperationException("Refusing to remove functional object " + part.name);
                    Touch(part.parent); report.removedGeometry.Add(part.name + " " + part.position);
                    Object.DestroyImmediate(part.gameObject);
                }
                var stone = AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach (string model in Models) VeinsArrivalRoomBuilder.Import(model, stone);
                ConfigureCrossing(); ConfigureGrate();
                Touch(world);
                var root = Group(world, RootName, Origin);
                Place(root, Models[0], Vector3.zero); Place(root, Models[1], Vector3.zero);
                Place(root, Models[2], new Vector3(4.25f,0,CrossingZ-Origin.z));
                Place(root, Models[3], Vector3.zero).name = "Raccordo al blockout del Primo Battito";
                foreach (Transform part in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                {
                    var p = part.position;
                    bool oldA = p.x >= -45.6f && p.x <= -30.4f && p.z >= -48.6f && p.z <= -35.4f;
                    bool oldAB = p.x >= -40.6f && p.x <= -35.4f && p.z >= -36 && p.z < -30.05f;
                    bool southB = Mathf.Abs(p.z+30) < .01f && p.x > -40 && p.x < -29;
                    if (oldA || oldAB || southB) Remove(part);
                }
                var room = nodes.Single(t => t != null && t.name == VeinsArrivalRoomBuilder.RootName);
                var obsoleteBoundary = room.Find("Limite raccordo esterno");
                if (obsoleteBoundary != null) Remove(obsoleteBoundary);
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"), RetiredFloor);
                var gate = world.Find("1 - Sotto l'Arena/Passaggio dopo il reclutamento");
                Touch(gate); gate.position = new Vector3(-34,0,-32); gate.localScale = new Vector3(.75f,1,1);
                Touch(gate.gameObject);Touch(gate.GetComponent<StoryRouteGateInteractable>());ConfigureRecruitmentGate(gate);

                // Movement-only edges: physics is solid; sight and the camera must ignore them.
                foreach (float x in new[] { 3.125f, 5.375f })
                {
                    Barrier(root, "Bordo acqua monte", new Vector3(x,1.2f,4.125f), new Vector3(.12f,3,8.25f));
                    Barrier(root, "Bordo acqua valle", new Vector3(x,1.2f,12.375f), new Vector3(.12f,3,3.25f));
                }
                foreach (float z in new[] { 8.25f,10.75f })
                    Barrier(root, "Lato lungo passerella", new Vector3(4.25f,1.2f,z), new Vector3(2.5f,3,.12f));
                Water(root);
                var camera = nodes.Where(t=>t!=null).Select(t=>t.GetComponent<ZoneCameraController>()).Single(c=>c!=null);
                Zone(root, "Camera del rettilineo", new Vector3(4,2,7), new Vector3(9,7,14),
                    "ChannelCamera", new Vector3(0,3.15f,-5.8f), camera,40);
                Zone(root, "Camera della grata a monte", new Vector3(4,2,1.2f), new Vector3(9,7,3.6f),
                    "ChannelInletCamera", new Vector3(0,2.7f,4.8f), camera,41);
                Zone(root, "Camera raccordo conservato", new Vector3(1.5f,2,17), new Vector3(3.5f,7,7),
                    "ChannelOutletCamera", new Vector3(0,2.6f,-4.4f), camera,42);
                AddLight(root,"Luce ingresso",new Vector3(1.5f,2.7f,4),new Color(.94f,.82f,.65f),9,10);
                AddLight(root,"Riflesso canale",new Vector3(6.5f,2.7f,10),new Color(.57f,.77f,.72f),10,11);
                AddLight(root,"Luce grata",new Vector3(4.25f,2,-1.5f),new Color(.52f,.67f,.64f),2,6);
                AddLight(root,"Luce raccordo",new Vector3(1.5f,2.6f,16.5f),new Color(.85f,.79f,.63f),4,7);
                var bounds = room.GetComponent<ScenePlayerPlacementBounds>(); Touch(bounds);
                bounds.Configure(nodes.Where(t=>t!=null).Select(t=>t.GetComponent<PlayerMotor>()).Single(p=>p!=null),
                    nodes.Single(t=>t!=null&&t.name=="Arrival - veins_entry"),bounds.PlayableBounds,true);
                var stage = nodes.Where(t=>t!=null).Select(t=>t.GetComponent<CombatWorldStage>()).Single(c=>c!=null); Touch(stage);
                var data = new SerializedObject(stage); var list = data.FindProperty("explorationVisuals");
                var renderers = Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(r=>r!=null).Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                list.arraySize=renderers.Length;
                for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the channel.");
                var remaining = new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                report.removedOriginalIds = Ids(before).Where(id=>!remaining.Contains(id)).ToList();
                File.WriteAllText("VeinsChannelPatch.json",JsonUtility.ToJson(report,true));
                Debug.Log("VEINS CHANNEL BUILT: native channel/inlet/crossing; retired "+report.removedGeometry.Count+" old modules; solid movement-only water edges.");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }

        private static IEnumerable<string> Ids(string text) => Regex.Matches(text,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline)
            .Cast<Match>().Select(m=>m.Groups[1].Value);
        private static void ConfigureRecruitmentGate(Transform gate)
        {
            // The normal route gate already observes this flag and owns collider visibility.
            // Retire its old exploration-only animation instead of keeping two competing presenters.
            var motion=gate.GetComponent<DiviniumShardana.World.WorldMechanismPresentation>();
            if(motion!=null)Object.DestroyImmediate(motion);
            var data=new SerializedObject(gate.GetComponent<StoryRouteGateInteractable>());
            data.FindProperty("lockedVisual").objectReferenceValue=gate.GetChild(0).gameObject;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void RefreshGateInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
            var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var gate=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                .Single(t=>t.name=="Passaggio dopo il reclutamento");
            var report=JsonUtility.FromJson<Report>(File.ReadAllText("VeinsChannelPatch.json"));
            var old=gate.GetComponent<DiviniumShardana.World.WorldMechanismPresentation>();
            if(old!=null)report.removedOriginalIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(old).targetObjectId.ToString());
            report.allowedOriginalIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(gate.gameObject).targetObjectId.ToString());
            report.allowedOriginalIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(gate.GetComponent<StoryRouteGateInteractable>()).targetObjectId.ToString());
            ConfigureRecruitmentGate(gate);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText("VeinsChannelPatch.json",JsonUtility.ToJson(report,true));EditorApplication.Exit(0);
        }
        private static Transform Group(Transform parent,string name,Vector3 p)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        private static Transform Place(Transform parent,string model,Vector3 p)
        {
            var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab"))).transform;
            t.SetParent(parent,false);t.localPosition=p;return t;
        }
        private static void Barrier(Transform parent,string name,Vector3 p,Vector3 size)
        {var t=Group(parent,name,p);t.gameObject.layer=2;t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<MapSightSurface>();}
        private static void ConfigureCrossing()
        {
            string path=VeinsDungeonBuilder.Prefabs+"/VeinsWoodCrossing.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(var c in root.GetComponentsInChildren<MeshCollider>())Object.DestroyImmediate(c);
                var box=root.GetComponent<BoxCollider>();if(box==null)box=root.AddComponent<BoxCollider>();
                box.center=new Vector3(0,-.055f,0);box.size=new Vector3(3,.16f,2.5f);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void ConfigureGrate()
        {
            string path=VeinsDungeonBuilder.Prefabs+"/VeinsChannelInlet.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Unity merges OBJ objects: give the bars their own sight policy without
                // accidentally making the masonry and recessed back wall transparent.
                foreach(var c in root.GetComponentsInChildren<MeshCollider>())Object.DestroyImmediate(c);
                var previous=root.transform.Find("Collisioni imbocco");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
                var physics=Group(root.transform,"Collisioni imbocco",Vector3.zero);
                var model=JsonUtility.FromJson<NativeBoxes>(File.ReadAllText(VeinsDungeonBuilder.Art+"/Sources/VeinsChannelInlet.bbmodel"));
                foreach(var cube in model.elements)
                {
                    if(cube.type!="cube"||cube.from?.Length!=3||cube.to?.Length!=3)throw new InvalidOperationException("Unexpected inlet geometry.");
                    var a=new Vector3(cube.from[0],cube.from[1],cube.from[2])/16;
                    var b=new Vector3(cube.to[0],cube.to[1],cube.to[2])/16;
                    var child=Group(physics,cube.name,(a+b)/2);child.gameObject.AddComponent<BoxCollider>().size=b-a;
                    if(cube.name.StartsWith("Inlet bar")||cube.name.StartsWith("Inlet tie"))child.gameObject.AddComponent<MapSightSurface>();
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        [Serializable] private sealed class NativeBoxes { public NativeCube[] elements; }
        [Serializable] private sealed class NativeCube { public string name,type;public float[] from,to; }
        public static void RefreshInletPhysicsInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
            ConfigureGrate();AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        private static void Water(Transform root)
        {
            string path=VeinsDungeonBuilder.Data+"/ChannelWater.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null)
            {
                material=new Material(AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/VeinsStylizedWater.mat"));
                material.SetColor("_ShallowWater",new Color(.12f,.34f,.31f,.9f));
                material.SetColor("_DeepWater",new Color(.045f,.17f,.15f,.95f));
                material.SetFloat("_WaterSpeed",.13f);AssetDatabase.CreateAsset(material,path);
            }
            var mesh=new Mesh {name="ChannelWater"};
            mesh.vertices=new[]{new Vector3(3.25f,-.7f,-3),new Vector3(3.25f,-.7f,14),new Vector3(5.25f,-.7f,14),new Vector3(5.25f,-.7f,-3)};
            mesh.uv=new[]{Vector2.zero,new Vector2(0,8.5f),new Vector2(1,8.5f),Vector2.right};mesh.triangles=new[]{0,1,2,0,2,3};
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            string meshPath=VeinsDungeonBuilder.Data+"/ChannelWater.asset";
            if(AssetDatabase.LoadAssetAtPath<Mesh>(meshPath)!=null)throw new InvalidOperationException("Preserve the existing water surface.");
            AssetDatabase.CreateAsset(mesh,meshPath);
            var water=Group(root,"Acqua del primo canale",Vector3.zero);water.gameObject.layer=4;
            water.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=water.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string filename,Vector3 offset,ZoneCameraController camera,int priority)
        {
            string path=VeinsDungeonBuilder.Data+"/"+filename+".asset";
            var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
            if(profile==null){profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1,.2f),58,7,9);AssetDatabase.CreateAsset(profile,path);}
            var t=Group(root,name,p);var box=t.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=size;
            t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);
        }
        private static void AddLight(Transform root,string name,Vector3 p,Color color,float intensity,float range)
        {var light=Group(root,name,p).gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
    }
}
