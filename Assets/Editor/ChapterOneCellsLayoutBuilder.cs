using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneCellsLayoutBuilder
    {
        public const string LayoutName = "Cells Three Room Layout";
        public const string CameraPath = "Assets/GameData/Story/Chapter01/CellsCamera.asset";
        public const string MusicPath = "Assets/Audio/Music/Cells/Cells_Loop.wav";
        public static readonly string[] Props = { "CellsBed", "CellsBowl", "CellsChains", "CellsDeposit",
            "CellsWeight", "CellsWallLamp", "CellsInscriptions", "CellsCorridorDoor" };

        [MenuItem("DIVINIUM/Art/Arrange Cells And Shared Corridor")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
            AssetDatabase.Refresh();
            if (File.Exists(MusicPath)) PrologueMusicBuilder.Import(MusicPath);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                string before = File.ReadAllText(ChapterOneCellsArtBuilder.ScenePath);
                var scene = EditorSceneManager.OpenScene(ChapterOneCellsArtBuilder.ScenePath);
                var installed = Nodes(scene).SingleOrDefault(t => t.name == LayoutName);
                if (installed != null)
                {
                    if (!Nodes(scene).Any(t => t.GetComponent<SceneMusicController>() != null) && File.Exists(MusicPath))
                    {
                        AddMusic(scene, installed);
                        EditorSceneManager.MarkSceneDirty(scene);
                        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Cells music.");
                        PreserveUntouchedLogic(before);
                        AssetDatabase.SaveAssets();
                    }
                    Debug.Log("Cells layout already installed; preserving Inspector edits.");
                    return;
                }
                var world = Nodes(scene).Single(t => t.name == "Cells Greybox");
                var player = Nodes(scene).Select(t => t.GetComponent<PlayerMotor>()).First(p => p != null);
                var arrival = Nodes(scene).Select(t => t.GetComponent<SceneArrivalPoint>())
                    .Single(p => p != null && p.ArrivalId == "cells_start");
                var material = PropsMaterial();
                foreach (string name in Props) ImportProp(name, material);
                FitGateCollision();

                // Replace only the known previous greybox and generated dressing, not custom children.
                foreach (string name in new[] { "Floor", "West Wall", "East Wall", "Rear Wall", "Front Wall Left",
                    "Front Wall Right", "Adjacent Cell Divider", "Luminous Floor Channel", "Door Bar 1", "Door Bar 2",
                    "Door Bar 3", "Door Bar 4", "Door Bar 5" }) Remove(world.Find(name));
                var art = world.Find(ChapterOneCellsArtBuilder.DressingName);
                if (art == null) art = Child(world, ChapterOneCellsArtBuilder.DressingName);
                foreach (Transform node in art.Cast<Transform>().ToArray())
                    if (ChapterOneCellsArtBuilder.Names.Any(n => node.name.StartsWith(n, StringComparison.Ordinal)) ||
                        new[] { "Warm controlled light", "Water reflected light", "Door controlled light" }.Contains(node.name)) Remove(node);
                var layout = Child(art, LayoutName);
                for (int cell = 0; cell < 3; cell++)
                {
                    var room = Child(layout, "Cell " + (cell + 1));
                    float x = cell * 4;
                    Place("CellsFloor4", room, new Vector3(x, 0, -5));
                    Place("CellsFloor4x2", room, new Vector3(x, 0, -2));
                    Place("CellsWall4", room, new Vector3(x, 0, -7));
                    Place("CellsPortal4", room, new Vector3(x, 0, -1));
                    Place("CellsGate2", room, new Vector3(x, 0, -1));
                }
                foreach (float x in new[] { -2f, 2f, 6f, 10f })
                {
                    Place("CellsWall4", layout, new Vector3(x, 0, -5), 90);
                    Place("CellsWall2", layout, new Vector3(x, 0, -2), 90);
                }
                var corridor = Child(layout, "Shared Corridor");
                foreach (float x in new[] { 0f, 4f, 8f })
                {
                    Place("CellsFloor4", corridor, new Vector3(x, 0, 1));
                    Place("CellsWall4", corridor, new Vector3(x, 0, 3));
                    Guard(corridor, (int)(x / 4) + 1, new Vector3(x, 0, .5f));
                    Lamp(corridor, new Vector3(x, 2.05f, 2.76f), 0, 1.5f, new Color(1, .70f, .40f), false);
                }
                Place("CellsWall4", corridor, new Vector3(-2, 0, 1), 90);
                Place("CellsPortal4", corridor, new Vector3(10, 0, 1), 90);
                Place("CellsCorridorDoor", corridor, new Vector3(10, 0, 1), 90);
                Place("CellsBed", layout, new Vector3(-1.15f, 0, -5.5f));
                Lamp(layout, new Vector3(-1.76f, 2.05f, -3), -90, 3, new Color(1, .70f, .40f));

                Point(world, "Interrupted Names", "CellsInscriptions", new Vector3(-1.79f, 0, -1.9f), new Vector3(0, 1.05f, 0), -90);
                Point(world, "Worn Bowl", "CellsBowl", new Vector3(-.7f, 0, -4.1f), Vector3.zero);
                Point(world, "Floor Chains", "CellsChains", new Vector3(1.1f, 0, -5.8f), Vector3.zero);
                var neighbour = world.Find("Neighboring Cell");
                neighbour.localPosition = new Vector3(1.78f, 0, -3.2f);
                Remove(neighbour.Find("Evidence"));
                var door = world.Find("Door to the Arena");
                door.localPosition = new Vector3(0, 0, -.95f);
                Remove(door.Find("Sequence Focus"));
                var deposit = world.Find("Confiscated Objects Deposit");
                deposit.localPosition = new Vector3(-1.15f, 0, -3.2f);
                Remove(deposit.Find("Deposit")); Remove(deposit.Find("Inscribed Weight"));
                Place("CellsDeposit", deposit, Vector3.zero);
                var weight = Place("CellsWeight", deposit, new Vector3(.12f, .53125f, -.06f), collision: false);
                SetReference(deposit.GetComponent<StoryObjectInspectionInteractable>(), "objectVisual", weight.gameObject);
                arrival.transform.position = new Vector3(0, 0, -6);
                player.transform.SetPositionAndRotation(arrival.ArrivalPosition, arrival.ArrivalRotation);
                var placement = world.gameObject.AddComponent<ScenePlayerPlacementBounds>();
                placement.Configure(player, arrival.transform, new Bounds(new Vector3(0, 1, -4), new Vector3(3.1f, 4, 5.2f)));

                FrameCamera(scene, layout);
                UpdateMap();
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.14f, .10f, .07f);
                RenderSettings.fog = false;
                foreach (var light in Nodes(scene).Select(t => t.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Directional))
                { light.intensity = 0; light.shadows = LightShadows.None; }
                foreach (var renderer in Nodes(scene).Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null))
                    CellsRenderingOptimizer.ConfigureUnlitSprite(renderer);
                CellsRenderingOptimizer.EnsureIndirectFill(layout);
                AddMusic(scene, layout);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Cells layout.");
                PreserveUntouchedLogic(before);
                AssetDatabase.SaveAssets();
                Debug.Log("CELLS LAYOUT READY: three cells, guarded corridor, matching gate/collision, stable interaction IDs and safe old-save placement.");
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static void RunFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static Transform[] Nodes(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        private static Transform Child(Transform parent, string name)
        { var node = new GameObject(name).transform; node.SetParent(parent, false); return node; }
        private static void Remove(Transform node) { if (node != null) Object.DestroyImmediate(node.gameObject); }

        private static void PreserveUntouchedLogic(string before)
        {
            // Match the existing art importers: do not persist incidental quest OnValidate changes.
            var documents = new Regex(@"^--- !u!(?<type>\d+) &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var original = documents.Matches(before).Cast<Match>().Where(m => m.Groups["type"].Value == "114")
                .ToDictionary(m => m.Groups["id"].Value, m => m.Value);
            string saved = documents.Replace(File.ReadAllText(ChapterOneCellsArtBuilder.ScenePath), match =>
            {
                if (!original.TryGetValue(match.Groups["id"].Value, out string old)) return match.Value;
                return old.Contains("DiviniumShardana.Gameplay.ZoneCameraController") ||
                    old.Contains("DiviniumShardana.Story.StoryObjectInspectionInteractable") ||
                    old.Contains("DiviniumShardana.Story.StorySequenceInteractable") ? match.Value : old;
            });
            File.WriteAllText(ChapterOneCellsArtBuilder.ScenePath, saved, new UTF8Encoding(false));
        }

        private static Transform Place(string name, Transform parent, Vector3 position, float yaw = 0, bool collision = true)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneCellsArtBuilder.Prefabs + "/" + name + ".prefab");
            if (asset == null) throw new FileNotFoundException("Missing Cells prefab: " + name);
            var node = ((GameObject)PrefabUtility.InstantiatePrefab(asset)).transform;
            node.SetParent(parent, false); node.localPosition = position; node.localRotation = Quaternion.Euler(0, yaw, 0);
            foreach (var collider in node.GetComponentsInChildren<Collider>()) collider.enabled = collision;
            return node;
        }
        private static void Point(Transform world, string name, string model, Vector3 position, Vector3 offset, float yaw = 0)
        {
            var point = world.Find(name); point.localPosition = position; Remove(point.Find("Evidence"));
            Place(model, point, offset, yaw, false);
        }
        private static void Guard(Transform corridor, int index, Vector3 position)
        {
            var actor = Child(corridor, "Corridor Guard " + index); actor.localPosition = position;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/MannequinOverworld.prefab"));
            visual.name = CharacterPlaceholderBuilder.VisualPrefix + "Guardia " + index; visual.transform.SetParent(actor, false);
            var body = actor.gameObject.AddComponent<CapsuleCollider>(); body.center = Vector3.up * .75f; body.height = 1.5f; body.radius = .3f;
        }
        private static void Lamp(Transform parent, Vector3 position, float yaw, float intensity, Color color, bool castShadows = true)
        {
            var fixture = Place("CellsWallLamp", parent, position, yaw, false);
            var node = Child(fixture, "Fixture Light"); node.localPosition = new Vector3(0, .49f, -.17f);
            var light = node.gameObject.AddComponent<Light>(); light.type = LightType.Point;
            light.color = color; light.intensity = intensity; light.range = 5; light.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
            CellsRenderingOptimizer.ConfigureFixture(light);
        }
        private static void FrameCamera(Scene scene, Transform layout)
        {
            var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>(CameraPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CameraProfile>();
                profile.Configure(new Vector3(0, 2.4f, -3), new Vector3(0, .05f, .35f), 90);
                AssetDatabase.CreateAsset(profile, CameraPath);
            }
            var frame = Child(layout, "Cells Camera Framing"); frame.localPosition = new Vector3(0, 0, -4);
            var camera = Nodes(scene).Select(t => t.GetComponent<ZoneCameraController>()).Single(c => c != null);
            camera.Configure(frame, profile);
            // A fixed wall-mounted camera is not a following camera; its mount is inside the rear wall.
            camera.ConfigureOcclusionAvoidance(false, Physics.DefaultRaycastLayers);
            camera.transform.SetPositionAndRotation(frame.position + profile.WorldOffset,
                Quaternion.LookRotation(profile.LookOffset - profile.WorldOffset, Vector3.up));
            camera.GetComponent<Camera>().fieldOfView = profile.FieldOfView;
        }
        private static void UpdateMap()
        {
            var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Cells.asset");
            area.Configure(area.AreaId, new Bounds(new Vector3(4, 0, -2), new Vector3(14, 8, 12)),
                7, area.MapCameraHeight, area.RevealRadius, area.FogResolution, area.CameraBackground);
            var data = new SerializedObject(area); var markers = data.FindProperty("markers");
            for (int i = 0; i < markers.arraySize; i++)
                if (markers.GetArrayElementAtIndex(i).FindPropertyRelative("markerId").stringValue == "cells_exit")
                    markers.GetArrayElementAtIndex(i).FindPropertyRelative("worldPosition").vector3Value = new Vector3(0, 0, -.95f);
            data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(area);
        }
        private static void AddMusic(Scene scene, Transform parent)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (clip == null) return; // A candidate is not assigned before the author's audition.
            var root = Child(parent, "Cells Music").gameObject;
            var player = root.AddComponent<NarrativeMusicPlayer>();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");
            player.Configure(root.AddComponent<AudioSource>(), root.AddComponent<AudioSource>(),
                mixer.FindMatchingGroups("Music").Single());
            root.AddComponent<SceneMusicController>().Configure(player, clip,
                Nodes(scene).Select(t => t.GetComponent<StoryFlowStateSaveComponent>()).Single(s => s != null),
                ChapterOneContentBuilder.PrologueSequenceId);
        }
        private static void SetReference(Object owner, string field, Object value)
        {
            var data = new SerializedObject(owner); data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(owner);
        }
        private static Material PropsMaterial()
        {
            const string folder = ChapterOneCellsArtBuilder.Folder;
            string path = folder + "/CellsProps.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing != null) return existing;
            string texturePath = folder + "/Textures/CellsPropsPalette.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 256; importer.SaveAndReimport();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "CellsProps" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_Smoothness", .08f); AssetDatabase.CreateAsset(material, path); return material;
        }
        private static void FitGateCollision()
        {
            string path = ChapterOneCellsArtBuilder.Prefabs + "/CellsGate2.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                foreach (var collider in root.GetComponentsInChildren<BoxCollider>())
                    if (collider.gameObject.name == "Module collision") Object.DestroyImmediate(collider.gameObject);
                var gate = Child(root.transform, "Module collision").gameObject.AddComponent<BoxCollider>();
                gate.center = new Vector3(0, 1.35f, 0); gate.size = new Vector3(3.2f, 2.7f, .16f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static void ImportProp(string name, Material material)
        {
            string prefab = ChapterOneCellsArtBuilder.Prefabs + "/" + name + ".prefab";
            if (File.Exists(prefab)) return;
            string path = ChapterOneCellsArtBuilder.Folder + "/Exports/" + name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false; importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Off; importer.isReadable = true; importer.SaveAndReimport();
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                model.transform.SetParent(root.transform, false);
                var renderers = model.GetComponentsInChildren<MeshRenderer>();
                foreach (var renderer in renderers) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                if (name == "CellsBed" || name == "CellsDeposit" || name == "CellsCorridorDoor")
                {
                    var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    var collider = root.AddComponent<BoxCollider>(); collider.center = bounds.center; collider.size = bounds.size;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefab);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
