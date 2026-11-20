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
    public static class VeinsCollectorBuilder
    {
        public const string RootName = "Grande Collettore - vasca e ponte diagonale";
        public static readonly string[] Models = { "VeinsCollectorBasin", "VeinsCollectorShell", "VeinsCollectorBridge" };
        public static readonly Rect Footprint = Rect.MinMaxRect(-6, -10, 22, 14);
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
                var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == VeinsDungeonBuilder.RootName);
                if (world.Find(RootName) != null) throw new InvalidOperationException("Preserve the existing Collector Inspector layout.");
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
                        if (!(c is Transform || c is Renderer || c is MeshFilter || c is Collider || c is Light || c is CameraZone || c is MapSightSurface))
                            throw new InvalidOperationException("Functional deletion refused: " + t.name);
                    Touch(t.parent); report.removedGeometry.Add(t.name + " " + t.position);
                    Object.DestroyImmediate(t.gameObject);
                }
                foreach (string model in Models)
                    VeinsArrivalRoomBuilder.Import(model, AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath));
                Touch(world);
                var root = Group(world, RootName, CollectorLayoutSaveMigration.Origin);
                root.gameObject.AddComponent<CollectorLayoutSaveMigration>();
                foreach (string model in Models) Place(root, model, Vector3.zero);

                foreach (Transform t in world.Find("01 - Pareti, sponde e archi").Cast<Transform>().ToArray())
                    if (Inside(t.position.x, t.position.z)) Remove(t);
                foreach (string name in new[] { "Acqua Collettore", "Fondo 2 -4" })
                {
                    var old = world.Find(name);
                    if (old == null) throw new InvalidOperationException("Missing retired Collector surface: " + name);
                    Remove(old);
                }
                Remove(world.Find("Inquadratura D"));
                var previousFloor = AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset");
                VeinsArrivalRoomCleanup.TrimFloor(previousFloor, new[] { Footprint, Rect.MinMaxRect(22, 12, 24, 16) });
                FixReturnRamp(previousFloor);
                var functional = world.Find("3 - Grande Collettore e rami laterali");
                var arrival = functional.Find("Primo affaccio sul Collettore");
                Touch(arrival); Touch(arrival.GetComponent<BoxCollider>());
                arrival.position = CollectorLayoutSaveMigration.Entry;
                arrival.GetComponent<BoxCollider>().size = new Vector3(2, 3, 3.5f);

                var water = Water(root);
                var flow = world.Find(VeinsFirstGalleryBuilder.RootName).GetComponent<WorldWaterFlowPresentation>();
                Touch(flow); var flowData = new SerializedObject(flow); var surfaces = flowData.FindProperty("surfaces");
                int index = surfaces.arraySize++; surfaces.GetArrayElementAtIndex(index).objectReferenceValue = water;
                flowData.ApplyModifiedPropertiesWithoutUndo();
                Edges(root);
                var camera = Object.FindFirstObjectByType<ZoneCameraController>();
                Zone(root, "Camera ingresso Collettore", new Vector3(3, 2, 5), new Vector3(6, 7, 9), "CollectorEntryCamera", new Vector3(-1.4f, 3.2f, -3.8f), camera, 68);
                Zone(root, "Camera banchina meridionale", new Vector3(14, 2, 2.5f), new Vector3(28, 7, 5), "CollectorSouthCamera", new Vector3(-4.7f, 3, -1.1f), camera, 61);
                Zone(root, "Camera banchina orientale", new Vector3(25.5f, 2, 13), new Vector3(5, 7, 22), "CollectorEastCamera", new Vector3(1.1f, 3.2f, -4.7f), camera, 62);
                Zone(root, "Camera banchina settentrionale", new Vector3(14, 2, 21.5f), new Vector3(28, 7, 5), "CollectorNorthCamera", new Vector3(4.7f, 3, 1.1f), camera, 63);
                Zone(root, "Camera banchina occidentale", new Vector3(2.5f, 2, 13), new Vector3(5, 7, 18), "CollectorWestCamera", new Vector3(-1.1f, 3.2f, 4.7f), camera, 64);
                var bridgeZone = Zone(root, "Camera ponte diagonale", new Vector3(14, 2, 12), new Vector3(3.4f, 7, 26), "CollectorBridgeCamera", new Vector3(-3.8f, 3.2f, -4.5f), camera, 66);
                bridgeZone.localRotation = Quaternion.Euler(0, Mathf.Atan2(20, 16) * Mathf.Rad2Deg, 0);
                foreach (var p in new[] { new Vector3(1.4f, 0, 8), new Vector3(9, 0, 1.3f), new Vector3(26.6f, 0, 11), new Vector3(19, 0, 22.7f), new Vector3(1.4f, 0, 20) })
                    Lamp(root, p);
                var fill = Group(root, "Riflesso della vasca", new Vector3(14, 2.8f, 12)).gameObject.AddComponent<Light>();
                fill.type = LightType.Point; fill.color = new Color(.55f, .74f, .66f); fill.intensity = 13; fill.range = 22; fill.shadows = LightShadows.None;

                var stage = Object.FindFirstObjectByType<CombatWorldStage>(); Touch(stage);
                var stageData = new SerializedObject(stage); var visuals = stageData.FindProperty("explorationVisuals");
                var renderers = Enumerable.Range(0, visuals.arraySize).Select(i => visuals.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(o => o != null).Concat(root.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                visuals.arraySize = renderers.Length;
                for (int i = 0; i < renderers.Length; i++) visuals.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                stageData.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Collector scene save failed.");
                var remaining = new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                report.removedOriginalIds = Ids(before).Where(id => !remaining.Contains(id)).ToList();
                File.WriteAllText("VeinsCollectorPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("COLLECTOR BUILT: supported diagonal bridge, continuous perimeter, native D06 and all retained branch connections.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void TuneInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification") throw new InvalidOperationException("Use isolated project.");
            foreach (var entry in new[] {
                ("CollectorEntryCamera", new Vector3(-1.4f, 3.2f, -3.8f)), ("CollectorSouthCamera", new Vector3(-4.7f, 3, -1.1f)),
                ("CollectorEastCamera", new Vector3(1.1f, 3.2f, -4.7f)), ("CollectorNorthCamera", new Vector3(4.7f, 3, 1.1f)),
                ("CollectorWestCamera", new Vector3(-1.1f, 3.2f, 4.7f)) })
            {
                var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data + "/" + entry.Item1 + ".asset");
                profile.Configure(entry.Item2, new Vector3(0, 1, .2f), 58, 7, 9); EditorUtility.SetDirty(profile);
            }
            FixReturnRamp(AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data + "/DryWalkways.asset"));
            var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var entryZone = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CameraZone>(true))
                .Single(z => z.name == "Camera ingresso Collettore");
            entryZone.Configure(AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data + "/CollectorEntryCamera.asset"),
                Object.FindFirstObjectByType<ZoneCameraController>(), 68);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
        }

        private static bool Inside(float x, float z) => x >= -6.01f && x <= 22.01f && z >= -10.01f && z <= 14.01f;
        private static void FixReturnRamp(Mesh mesh)
        {
            // The retained flat approach ended half a metre below the old ramp at z16.
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                if (CollectorLayoutSaveMigration.IsReturnRamp(vertices[i].x, vertices[i].z))
                    vertices[i].y = Mathf.Lerp(-1.5f, 0, (vertices[i].z - 16) / 4);
            mesh.vertices = vertices; mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
        }
        private static IEnumerable<string> Ids(string text) => Regex.Matches(text, @"^--- !u!\d+ &(-?\d+)", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value);
        private static Transform Group(Transform parent, string name, Vector3 local)
        { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; return t; }
        private static Transform Place(Transform parent, string model, Vector3 local)
        {
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + model + ".prefab"))).transform;
            t.SetParent(parent, false); t.localPosition = local; return t;
        }
        private static void Barrier(Transform root, string name, Vector3 p, Vector3 size, float yaw = 0)
        {
            var t = Group(root, name, p); t.localRotation = Quaternion.Euler(0, yaw, 0); t.gameObject.layer = 2;
            t.gameObject.AddComponent<BoxCollider>().size = size; t.gameObject.AddComponent<MapSightSurface>();
        }
        private static void Edges(Transform root)
        {
            // Bridge joins remain open; its two long edges cover the small curb gaps.
            Barrier(root, "Limite vasca ovest", new Vector3(5, 1.1f, 12.9f), new Vector3(.12f, 3, 12.2f));
            Barrier(root, "Limite vasca est", new Vector3(23, 1.1f, 11.1f), new Vector3(.12f, 3, 12.2f));
            Barrier(root, "Limite vasca sud", new Vector3(15.35f, 1.1f, 5), new Vector3(15.3f, 3, .12f));
            Barrier(root, "Limite vasca nord", new Vector3(12.65f, 1.1f, 19), new Vector3(15.3f, 3, .12f));
            var a = CollectorLayoutSaveMigration.BridgeStart - new Vector2(-6, -10);
            var b = CollectorLayoutSaveMigration.BridgeEnd - new Vector2(-6, -10);
            Vector2 direction = (b - a).normalized, normal = new Vector2(direction.y, -direction.x);
            float yaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            foreach (float side in new[] { -1, 1 })
            {
                var offset = normal * (side * 1.5f);
                float start = side < 0 ? (5 - a.x - offset.x) / direction.x : (5 - a.y - offset.y) / direction.y;
                float end = side < 0 ? (19 - a.y - offset.y) / direction.y : (23 - a.x - offset.x) / direction.x;
                Vector2 middle = a + direction * ((start + end) * .5f) + offset;
                Barrier(root, "Limite ponte " + side, new Vector3(middle.x, 1.1f, middle.y), new Vector3(.12f, 3, end - start), yaw);
            }
        }
        private static Renderer Water(Transform root)
        {
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for (int x = 0; x < 18; x++) for (int z = 0; z < 14; z++)
            {
                int k = vertices.Count;
                foreach (var p in new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right })
                { vertices.Add(new Vector3(5 + x + p.x, -.7f, 5 + z + p.y)); uv.Add(new Vector2((x + p.x) / 2, (z + p.y) / 2)); }
                triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var mesh = new Mesh { name = "CollectorWater" }; mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, VeinsDungeonBuilder.Data + "/CollectorWater.asset");
            var t = Group(root, "Acqua continua del Collettore", Vector3.zero); t.gameObject.layer = 4;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data + "/ChannelWater.mat");
            r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }
        private static Transform Zone(Transform root, string name, Vector3 p, Vector3 size, string file, Vector3 offset, ZoneCameraController camera, int priority)
        {
            var profile = ScriptableObject.CreateInstance<CameraProfile>(); profile.Configure(offset, new Vector3(0, 1, .2f), 58, 7, 9);
            AssetDatabase.CreateAsset(profile, VeinsDungeonBuilder.Data + "/" + file + ".asset");
            var t = Group(root, name, p); t.gameObject.AddComponent<BoxCollider>().size = size;
            t.gameObject.AddComponent<CameraZone>().Configure(profile, camera, priority); return t;
        }
        private static void Lamp(Transform root, Vector3 p)
        {
            Place(root, "VeinsLamp", p);
            var light = Group(root, "Luce calda del Collettore", p + Vector3.up * 1.9f).gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(.92f, .81f, .63f); light.intensity = 12; light.range = 13; light.shadows = LightShadows.None;
        }
    }
}
