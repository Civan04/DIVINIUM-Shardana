using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsArrivalRoomBuilder
    {
        public const string RootName = "Camera asciutta - pianta approvata";
        public const string MaterialPath = VeinsDungeonBuilder.Art + "/VeinsArrivalStone.mat";
        public static readonly Vector3 Origin = new Vector3(-42, 0, -44.5f);
        public static readonly Vector3 Arrival = new Vector3(-42, .03f, -44.9f);
        public static readonly Vector3 DoorInteraction = Origin + new Vector3(-3.95f, 0, 0);
        public static readonly string[] Models = { "VeinsArrivalRoom", "VeinsDryConnector", "VeinsServiceDoor" };
        private static readonly List<Object> touched = new List<Object>();
        [Serializable] private sealed class Report { public List<long> allowedOriginalIds = new List<long>(); }

        public static void BuildInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                AssetDatabase.Refresh();
                var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world = nodes.Single(t => t.name == VeinsDungeonBuilder.RootName);
                var intro = world.Find("1 - Sotto l'Arena");
                if (intro.Find(RootName) != null)
                {
                    Debug.Log("VEINS ARRIVAL: existing Inspector arrangement preserved.");
                    EditorApplication.Exit(0); return;
                }
                touched.Clear();
                var material = CreateMaterial();
                foreach (string model in Models) Import(model, material);
                Touch(intro);
                var root = Group(intro, RootName, Origin);
                Place(root, Models[0], Vector3.zero);
                Place(root, Models[1], new Vector3(3, 0, 0));
                Place(root, Models[2], new Vector3(-4.2f, 0, 0));

                // Retire only the old geometry overlapping this room, not other sectors.
                foreach (Transform part in world.Find("01 - Pareti, sponde e archi"))
                {
                    Vector3 p = part.position;
                    if (p.x < -44.8f && p.x > -45.2f && p.z > -40.8f && p.z < -39.9f)
                        foreach (var renderer in part.GetComponentsInChildren<Renderer>()) { Touch(renderer); renderer.enabled = false; }
                    bool overlaps = p.x >= -45.6f && p.x <= -38.9f && p.z >= -48.6f && p.z <= -40.8f;
                    bool oldArch = part.name == "VeinsArch4" && Vector3.Distance(p, new Vector3(-38, 0, -40)) < .1f;
                    if (!overlaps && !oldArch) continue;
                    Touch(part.gameObject); part.gameObject.SetActive(false);
                }
                foreach (Transform child in intro.Cast<Transform>().ToArray())
                {
                    if (child.name != "VeinsParatia4" && child.name != "VeinsDebris" && child.name != "VeinsArch4") continue;
                    Touch(child.gameObject); child.gameObject.SetActive(false);
                }
                var doorAction = intro.Find("Porta di servizio");
                Touch(doorAction); doorAction.position = DoorInteraction;
                var oldConsole = doorAction.Find("VeinsConsole");
                if (oldConsole != null) { Touch(oldConsole.gameObject); oldConsole.gameObject.SetActive(false); }
                var actor = intro.GetComponentInChildren<CompanionFollower>(true);
                Touch(actor.transform); actor.transform.position = Origin + new Vector3(1.2f, .03f, .3f);
                var player = nodes.Select(t => t.GetComponent<PlayerMotor>()).Single(t => t != null);
                Touch(player.transform); player.transform.SetPositionAndRotation(Arrival, Quaternion.Euler(0, 90, 0));
                var arrival = nodes.Select(t => t.GetComponent<SceneArrivalPoint>()).Single(p => p != null && p.ArrivalId == "veins_entry");
                Touch(arrival.transform); arrival.transform.SetPositionAndRotation(Arrival, Quaternion.Euler(0, 90, 0));
                var trigger = intro.Find("Incontro con Jonah");
                Touch(trigger); trigger.position = Origin + Vector3.right * .6f;
                var triggerBox = trigger.GetComponent<BoxCollider>();
                Touch(triggerBox); triggerBox.size = new Vector3(10, 3, 8);

                // Reuse the existing restore guard, including legacy positions inside new walls.
                root.gameObject.AddComponent<ScenePlayerPlacementBounds>().Configure(player, arrival.transform,
                    new Bounds(new Vector3(0, 0, 40), new Vector3(240, 60, 280)));
                var camera = nodes.Select(t => t.GetComponent<ZoneCameraController>()).Single(c => c != null);
                Zone(root, "Camera asciutta", new Vector3(-.2f, 2, 0), new Vector3(10.4f, 7, 9),
                    "ArrivalCamera", new Vector3(-3.4f, 2.9f, -4.8f), camera, 30);
                Zone(root, "Raccordo alla banchina", new Vector3(4.5f, 2, 0), new Vector3(4.5f, 7, 3),
                    "ArrivalConnectorCamera", new Vector3(-5.5f, 3.5f, -.25f), camera, 31);
                Zone(root, "Approccio al canale", new Vector3(4.5f, 2, 5), new Vector3(4.5f, 7, 7),
                    "ArrivalLandingCamera", new Vector3(0, 3.4f, -6.2f), camera, 32);
                Zone(root, "Camera porta di servizio", new Vector3(-2.7f, 2, 0), new Vector3(3.2f, 7, 2.8f),
                    "ArrivalDoorCamera", new Vector3(4, 2.8f, -1.6f), camera, 33);
                Light(root, "Luce della camera", new Vector3(-1.8f, 2.7f, 2), new Color(.95f, .81f, .61f), 8, 10, true);
                Light(root, "Riflesso verso la banchina", new Vector3(2.2f, 2.2f, .2f), new Color(.55f, .76f, .70f), 8, 8, false);
                Light(root, "Luce dalla breccia", new Vector3(-.6f, 4.65f, -1.2f), new Color(.67f, .75f, .80f), 5, 8, false);

                foreach (var obj in touched.Where(o => o is Component || o is GameObject))
                    if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the isolated arrival room.");
                var report = new Report();
                foreach (var obj in touched.Where(o => o != null))
                {
                    long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId;
                    if (id != 0 && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
                }
                File.WriteAllText("VeinsArrivalPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("VEINS ARRIVAL BUILT: native room, recessed door, dry connector, local cameras; remaining dungeon preserved.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void Touch(Object obj)
        {
            touched.Add(obj);
            var go = obj as GameObject ?? (obj as Component)?.gameObject;
            if (go == null) return;
            var handle = PrefabUtility.GetPrefabInstanceHandle(go);
            if (handle != null) touched.Add(handle);
        }

        private static Material CreateMaterial()
        {
            string path = VeinsDungeonBuilder.Art + "/Textures/VeinsArrivalPalette.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(ChapterOneCellsArtBuilder.Folder + "/VeinsMossStone.mat");
                material = new Material(source) { name = "VeinsArrivalStone" };
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                material.SetTexture("_BaseMap", texture); material.SetTexture("_MainTex", texture);
                material.SetFloat("_Smoothness", .06f); AssetDatabase.CreateAsset(material, MaterialPath);
            }
            return material;
        }

        internal static void Import(string name, Material material)
        {
            string prefabPath = VeinsDungeonBuilder.Prefabs + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null) return;
            string path = VeinsDungeonBuilder.Art + "/Exports/" + name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1; importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                model.transform.SetParent(root.transform, false);
                // Unity's OBJ import mirrors X; retain the canonical room/door orientation.
                model.transform.localScale = new Vector3(-1, 1, 1);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                foreach (var mesh in model.GetComponentsInChildren<MeshFilter>())
                    mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static void RefreshNativePresentationInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            foreach (string name in Models)
            {
                string path = VeinsDungeonBuilder.Prefabs + "/" + name + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    root.transform.GetChild(0).localScale = new Vector3(-1, 1, 1);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var scene = EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var rootRoom = nodes.Single(t => t.name == RootName);
            var intro = rootRoom.parent;
            var console = intro.Find("Porta di servizio/VeinsConsole");
            var report = JsonUtility.FromJson<Report>(File.ReadAllText("VeinsArrivalPatch.json"));
            touched.Clear();
            foreach (Transform part in intro.parent.Find("01 - Pareti, sponde e archi"))
                if (part.position.x < -44.8f && part.position.x > -45.2f && part.position.z > -40.8f && part.position.z < -39.9f)
                    foreach (var renderer in part.GetComponentsInChildren<Renderer>()) { Touch(renderer); renderer.enabled = false; }
            if (console != null) { Touch(console.gameObject); console.gameObject.SetActive(false); }
            var player = nodes.Select(t => t.GetComponent<PlayerMotor>()).Single(t => t != null);
            player.transform.SetPositionAndRotation(Arrival, Quaternion.Euler(0, 90, 0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            nodes.Single(t => t.name == "Arrival - veins_entry").position = Arrival;
            intro.GetComponentInChildren<CompanionFollower>().transform.position = Origin + new Vector3(1.2f, .03f, .3f);
            var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data + "/ArrivalConnectorCamera.asset");
            profile.Configure(new Vector3(-5.5f, 3.5f, -.25f), new Vector3(.2f, 1.1f, .1f), 55, 7, 9); EditorUtility.SetDirty(profile);
            var zone = rootRoom.Find("Raccordo alla banchina"); zone.localPosition = new Vector3(4.5f, 2, 0);
            zone.GetComponent<BoxCollider>().size = new Vector3(4.5f, 7, 3);
            var camera = nodes.Select(t => t.GetComponent<ZoneCameraController>()).Single(c => c != null);
            if (rootRoom.Find("Approccio al canale") == null)
                Zone(rootRoom, "Approccio al canale", new Vector3(4.5f, 2, 5), new Vector3(4.5f, 7, 7), "ArrivalLandingCamera",
                    new Vector3(0, 3.4f, -6.2f), camera, 32);
            if (rootRoom.Find("Camera porta di servizio") == null)
                Zone(rootRoom, "Camera porta di servizio", new Vector3(-2.7f, 2, 0), new Vector3(3.2f, 7, 2.8f),
                    "ArrivalDoorCamera", new Vector3(4, 2.8f, -1.6f), camera, 33);
            rootRoom.Find("Luce della camera").GetComponent<Light>().intensity = 8;
            rootRoom.Find("Riflesso verso la banchina").GetComponent<Light>().intensity = 8;
            rootRoom.Find("Luce dalla breccia").GetComponent<Light>().intensity = 5;
            foreach (var obj in touched.Where(o => o != null))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                long id = (long)GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId;
                if (id != 0 && !report.allowedOriginalIds.Contains(id)) report.allowedOriginalIds.Add(id);
            }
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
            File.WriteAllText("VeinsArrivalPatch.json", JsonUtility.ToJson(report, true)); EditorApplication.Exit(0);
        }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform; node.SetParent(parent, false); node.localPosition = position; return node;
        }

        private static void Place(Transform parent, string name, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + name + ".prefab");
            var node = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            node.SetParent(parent, false); node.localPosition = position;
        }

        private static void Zone(Transform parent, string name, Vector3 position, Vector3 size,
            string filename, Vector3 offset, ZoneCameraController camera, int priority)
        {
            string path = VeinsDungeonBuilder.Data + "/" + filename + ".asset";
            var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CameraProfile>();
                profile.Configure(offset, new Vector3(.2f, 1.1f, .1f), 55, 7, 9);
                AssetDatabase.CreateAsset(profile, path);
            }
            var node = Group(parent, name, position);
            var box = node.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = size;
            node.gameObject.AddComponent<CameraZone>().Configure(profile, camera, priority);
        }

        private static void Light(Transform parent, string name, Vector3 position, Color color, float intensity, float range, bool shadows)
        {
            var light = Group(parent, name, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }
    }
}
