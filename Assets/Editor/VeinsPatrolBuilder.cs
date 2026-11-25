using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Puzzles;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsPatrolBuilder
    {
        public const string RootName = "Presidio delle Vene e stanza laterale B1";
        public static readonly string[] Models = {"VeinsPatrolGallery", "VeinsPatrolCacheRoom", "VeinsPatrolConnector", "VeinsPatrolGrate"};
        public static readonly Rect[] Replaced = PatrolLayoutSaveMigration.Retired.Concat(new[] {
            Rect.MinMaxRect(-18.6f,-23,-5.4f,-7), Rect.MinMaxRect(-25.6f,-21.1f,-18,-14.9f),
            Rect.MinMaxRect(-14.8f,-7.3f,-4,-3.2f), Rect.MinMaxRect(-6.1f,-10,-5.4f,0)
        }).ToArray();
        [Serializable] private sealed class Report
        { public List<string> allowedOriginalIds = new List<string>(), removedOriginalIds = new List<string>(), removedGeometry = new List<string>(); }

        public static void BuildInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification") throw new InvalidOperationException("Use isolated project.");
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before = File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world = all.Single(t => t.name == VeinsDungeonBuilder.RootName);
                if (world.Find(RootName) != null) throw new InvalidOperationException("Preserve the existing patrol Inspector layout.");
                var report = new Report();
                void Touch(Object o)
                {
                    if (o == null) return;
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(o).targetObjectId.ToString();
                    if (id != "0" && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                void Move(Transform t, Transform parent, Vector3 local)
                { Touch(t); Touch(t.parent); t.SetParent(parent, false); t.localPosition = local; }
                void Remove(Transform t)
                {
                    foreach (var c in t.GetComponentsInChildren<Component>(true))
                        if (!(c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is Light || c is CameraZone || c is MapSightSurface))
                            throw new InvalidOperationException("Functional deletion refused: " + t.name);
                    Touch(t.parent); report.removedGeometry.Add(t.name + " " + t.position); Object.DestroyImmediate(t.gameObject);
                }
                foreach (var name in Models) VeinsArrivalRoomBuilder.Import(name, AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath));
                ConfigureGrate();
                Touch(world);
                var root = Group(world, RootName, PatrolLayoutSaveMigration.Origin);
                root.gameObject.AddComponent<PatrolLayoutSaveMigration>();
                foreach (var model in Models.Take(3)) Place(root, model, Vector3.zero);
                var edges = world.Find("01 - Pareti, sponde e archi");
                foreach (Transform t in edges.Cast<Transform>().ToArray())
                    if (Replaced.Any(r => t.position.x >= r.xMin-.01f && t.position.x <= r.xMax+.01f && t.position.z >= r.yMin-.01f && t.position.z <= r.yMax+.01f)) Remove(t);
                VeinsArrivalRoomCleanup.TrimFloor(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"), Replaced);

                var old = world.Find("2 - Primo Battito e pattuglia");
                Move(old.Find("B1 - Fasce di lino"), root, PatrolLayoutSaveMigration.ChestPosition - PatrolLayoutSaveMigration.Origin);
                var patrol = old.Find("Veins Patrol");
                Move(patrol, root, PatrolLayoutSaveMigration.PatrolPosition - PatrolLayoutSaveMigration.Origin);
                var contact = patrol.GetComponent<BoxCollider>(); Touch(contact);
                contact.center = new Vector3(.75f, 1, 0); contact.size = new Vector3(7.2f, 3, 2.5f);
                Move(old.Find("Posizione sicura gf01_veins_patrol"), root, new Vector3(5.25f, .025f, 9));
                var gateRoot = old.Find("Passaggio della Pattuglia"); Move(gateRoot, root, new Vector3(5.25f, 0, 15.8f)); gateRoot.localRotation = Quaternion.identity;
                foreach (Transform part in gateRoot.Cast<Transform>().ToArray()) Remove(part);
                var grate = Place(gateRoot, "VeinsPatrolGrate", Vector3.zero);
                var won = new StoryCondition(); won.Configure(StoryConditionKind.EncounterDefeated, "gf01_veins_patrol");
                var conditions = new StoryConditionSet(); conditions.Configure(StoryConditionMatchMode.All, new[] {won});
                Touch(gateRoot.GetComponent<StoryRouteGateInteractable>()); Touch(gateRoot.GetComponent<WorldMechanismPresentation>());
                gateRoot.GetComponent<StoryRouteGateInteractable>().Configure("Passaggio della Pattuglia", Text("Passaggio della Pattuglia"), Text("Il passaggio \u00e8 chiuso."),
                    conditions, gateRoot, null, null, Array.Empty<Collider>(), Array.Empty<Collider>());
                gateRoot.GetComponent<WorldMechanismPresentation>().Configure(conditions, Object.FindFirstObjectByType<ExplorationStateSaveComponent>(),
                    new[] {new MovingMechanismPart {transform=grate, closedPosition=Vector3.zero, openPosition=Vector3.up*3.3f, blocker=grate.GetComponent<BoxCollider>()}},
                    .8f, legacyOwner:Object.FindFirstObjectByType<PuzzleStateSaveComponent>(), blockDuringAnimation:true);
                if (old.childCount == 0) Remove(old);

                Barrier(root, "Limite banchina del presidio", new Vector3(7.125f,1.2f,8), new Vector3(.12f,3,16));
                Barrier(root, "Limite banchina di servizio", new Vector3(9.375f,1.2f,8), new Vector3(.12f,3,16));
                Barrier(root, "Chiusura della banchina opposta", new Vector3(10.75f,1.2f,15.7f), new Vector3(2.5f,3,.15f));
                var water = Water(root);
                var flow = world.Find(VeinsFirstGalleryBuilder.RootName).GetComponent<WorldWaterFlowPresentation>(); Touch(flow);
                var flowData = new SerializedObject(flow); var surfaces = flowData.FindProperty("surfaces");
                int index = surfaces.arraySize; surfaces.arraySize++; surfaces.GetArrayElementAtIndex(index).objectReferenceValue = water;
                flowData.ApplyModifiedPropertiesWithoutUndo();
                var camera = Object.FindFirstObjectByType<ZoneCameraController>();
                Zone(root, "Camera arrivo e banchina", new Vector3(6,2,3.5f), new Vector3(13,7,7), "PatrolApproachCamera", new Vector3(1.5f,2.8f,-5), camera,54);
                Zone(root, "Camera presidio", new Vector3(6,2,11.5f), new Vector3(13,7,9), "PatrolHallCamera", new Vector3(2.4f,3,-5.5f), camera,55);
                Zone(root, "Camera stanza B1", new Vector3(-4.5f,2,5), new Vector3(5.4f,6,5.4f), "PatrolCacheCamera", new Vector3(1.8f,2.5f,-3.2f), camera,59);
                Zone(root, "Camera raccordo B1", new Vector3(-.9f,2,5), new Vector3(2.5f,6,2.8f), "PatrolCacheAccessCamera", new Vector3(3,2.5f,-.7f), camera,58);
                Zone(root, "Camera raccordo al Collettore", new Vector3(8.75f,2,17.75f), new Vector3(11,7,3.7f), "PatrolExitCamera", new Vector3(-4.5f,2.6f,-1.3f), camera,56);
                Lamp(root, "Luce del baule", new Vector3(-2.8f,0,3.1f), new Color(.95f,.81f,.62f), 7,8);
                Lamp(root, "Luce del raccordo laterale", new Vector3(.8f,0,4.3f), new Color(.84f,.82f,.68f), 7,9);
                Lamp(root, "Luce del presidio", new Vector3(1,0,12), new Color(.91f,.81f,.64f), 10,12);
                Lamp(root, "Luce del Collettore", new Vector3(10.5f,0,18.8f), new Color(.66f,.79f,.72f), 7,10);

                var stage = Object.FindFirstObjectByType<CombatWorldStage>(); Touch(stage);
                var stageData = new SerializedObject(stage); var visuals = stageData.FindProperty("explorationVisuals");
                var renderers = Enumerable.Range(0,visuals.arraySize).Select(i=>visuals.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o!=null)
                    .Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                visuals.arraySize=renderers.Length;
                for(int i=0;i<renderers.Length;i++)visuals.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];
                stageData.ApplyModifiedPropertiesWithoutUndo();
                CalibrateWorldRoute();
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Patrol scene save failed.");
                var remaining = new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                report.removedOriginalIds = Ids(before).Where(id=>!remaining.Contains(id)).ToList();
                File.WriteAllText("VeinsPatrolPatch.json", JsonUtility.ToJson(report,true));
                Debug.Log("PATROL BUILT: lateral 5x5 cache, continuous channel, screened native encounter, grate and roofed link to retained Collector.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void TuneInIsolatedProject()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
            foreach(var entry in new[]{("PatrolApproachCamera",new Vector3(1.5f,2.8f,-5)),("PatrolHallCamera",new Vector3(2.4f,3,-5.5f)),("PatrolExitCamera",new Vector3(-4.5f,2.6f,-1.3f))})
            {
                var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/"+entry.Item1+".asset");
                profile.Configure(entry.Item2,new Vector3(0,1,.2f),58,7,9);EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssets();EditorApplication.Exit(0);
        }
        private static IEnumerable<string> Ids(string text) => Regex.Matches(text,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static LocalizedGameText Text(string line) {var t=new LocalizedGameText();t.Configure("",line,line);return t;}
        private static Transform Group(Transform parent,string name,Vector3 p) {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        private static Transform Place(Transform parent,string model,Vector3 p)
        {var t=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+model+".prefab"))).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        private static void ConfigureGrate()
        {
            string path=VeinsDungeonBuilder.Prefabs+"/VeinsPatrolGrate.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach(var c in root.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
                var blocker=root.AddComponent<BoxCollider>();blocker.center=Vector3.up*1.55f;blocker.size=new Vector3(3.5f,3.1f,.32f);
                root.AddComponent<MapSightSurface>();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }
        private static void Barrier(Transform root,string name,Vector3 p,Vector3 size)
        {var t=Group(root,name,p);t.gameObject.layer=2;t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<MapSightSurface>();}
        private static Renderer Water(Transform root)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<=23;i++)
            {
                float z=-3+i;
                vertices.Add(new Vector3(7.25f,-.7f,z));vertices.Add(new Vector3(9.25f,-.7f,z));
                uv.Add(new Vector2(0,i/2f));uv.Add(new Vector2(1,i/2f));
                if(i<23){int k=i*2;triangles.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}
            }
            var mesh=new Mesh{name="PatrolWater"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/PatrolWater.asset");
            var t=Group(root,"Acqua continua del presidio",Vector3.zero);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");r.shadowCastingMode=ShadowCastingMode.Off;return r;
        }
        private static void Zone(Transform root,string name,Vector3 p,Vector3 size,string file,Vector3 offset,ZoneCameraController camera,int priority)
        {var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.Configure(offset,new Vector3(0,1,.2f),58,7,9);AssetDatabase.CreateAsset(profile,VeinsDungeonBuilder.Data+"/"+file+".asset");var t=Group(root,name,p);t.gameObject.AddComponent<BoxCollider>().size=size;t.gameObject.AddComponent<CameraZone>().Configure(profile,camera,priority);}
        private static void Lamp(Transform root,string name,Vector3 p,Color color,float intensity,float range)
        {Place(root,"VeinsLamp",p);var light=Group(root,name,p+Vector3.up*1.9f).gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
        private static void CalibrateWorldRoute()
        {
            var world=AssetDatabase.LoadAssetAtPath<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");
            var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(VeinsDungeonBuilder.Data+"/VeinsMap.asset");
            var data=new SerializedObject(world);var entries=data.FindProperty("areaPlacements");
            for(int i=0;i<entries.arraySize;i++)
            {
                var entry=entries.GetArrayElementAtIndex(i);if(entry.FindPropertyRelative("area").objectReferenceValue!=area)continue;
                var paths=entry.FindPropertyRelative("routeSegments");
                for(int j=0;j<paths.arraySize;j++)foreach(string field in new[]{"worldStart","worldEnd"})
                {
                    var point=paths.GetArrayElementAtIndex(j).FindPropertyRelative(field);
                    if(Vector2.Distance(point.vector2Value,new Vector2(-17,-18))<.01f)
                        point.vector2Value=new Vector2(PatrolLayoutSaveMigration.PatrolPosition.x,PatrolLayoutSaveMigration.PatrolPosition.z);
                }
                data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(world);return;
            }
        }
    }
}
