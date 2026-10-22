using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneCellsArtBuilder
    {
        public const string Folder = "Assets/Art/Environment/Chapter01/Cells";
        public const string Prefabs = "Assets/Prefabs/Environment/Chapter01/Cells";
        public const string ScenePath = "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity";
        public const string DressingName = "Cells Visual Dressing";
        public const string PreviewPath = "Assets/Scenes/Art/Chapter01_DarkStonePreview.unity";
        public static readonly string[] Names = { "CellsWall4", "CellsWall2", "CellsPortal4", "CellsCorner4", "CellsFloor4", "CellsFloor4x2", "CellsGate2" };

        [MenuItem("DIVINIUM/Art/Dress First Cells Room")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before dressing the Cells.");
            EnsureFolder(Prefabs);
            var stone = CreateMaterial("CellsDarkStone", "CellsPalette", Color.white);
            var floor = CreateMaterial("CellsDarkFloor", "CellsPalette", new Color(1.2f, 1.2f, 1.2f));
            CreateMaterial("VeinsMossStone", "VeinsMossPalette", Color.white);
            foreach (string name in Names) Import(name, name.StartsWith("CellsFloor") ? floor : stone);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if (!File.Exists(PreviewPath)) CreatePreview();
                var scene = EditorSceneManager.OpenScene(ScenePath);
                var world = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(node => node.name == "Cells Greybox");
                if (world.Find(DressingName) != null)
                {
                    Debug.Log("Cells already dressed; keeping existing art/Inspector edits."); return;
                }
                string before = FunctionalSnapshot(scene);
                var art = new GameObject(DressingName).transform; art.SetParent(world, false);
                foreach (string name in new[] { "Floor", "West Wall", "East Wall", "Rear Wall", "Front Wall Left", "Front Wall Right" })
                    world.Find(name).GetComponent<MeshRenderer>().enabled = false;
                for (int i = 1; i <= 5; i++) world.Find("Door Bar " + i).GetComponent<MeshRenderer>().enabled = false;
                for (int x = -4; x <= 4; x += 4)
                {
                    foreach (float z in new[] { -7f, -3f, 1f, 5f }) Place("CellsFloor4", art, new Vector3(x, 0, z));
                    Place("CellsFloor4x2", art, new Vector3(x, 0, 8));
                    Place("CellsWall4", art, new Vector3(x, 0, -9));
                }
                foreach (float x in new[] { -6f, 6f })
                {
                    foreach (float z in new[] { -7f, -3f, 1f, 5f }) Place("CellsWall4", art, new Vector3(x, 0, z), 90);
                    Place("CellsWall2", art, new Vector3(x, 0, 8), 90);
                }
                Place("CellsWall4", art, new Vector3(-4, 0, 9)); Place("CellsWall4", art, new Vector3(4, 0, 9));
                Place("CellsPortal4", art, new Vector3(0, 0, 9)); Place("CellsGate2", art, new Vector3(0, 0, 8.82f));
                AddLight(art, "Warm controlled light", new Vector3(-4, 2.6f, -4), new Color(1, .81f, .56f), 20, 12);
                AddLight(art, "Water reflected light", new Vector3(3, 2.3f, 3), new Color(.47f, .76f, .72f), 16, 13);
                AddLight(art, "Door controlled light", new Vector3(0, 2.6f, 7), new Color(1, .86f, .64f), 14, 8);
                if (before != FunctionalSnapshot(scene)) throw new InvalidOperationException("Art changed existing gameplay state; scene was not saved.");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the dressed Cells scene.");
                Debug.Log("CELLS ART READY: dark room, original gameplay/colliders unchanged, seven Blockbench modules; moss reserved for Veins.");
            }
            finally
            {
                AssetDatabase.SaveAssets();
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static string FunctionalSnapshot(Scene scene)
        {
            return string.Join("\n", scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Component>(true))
                .Where(component => component != null && !(component is Renderer) && !(component is MeshFilter)
                    && !HasArtAncestor(component.transform))
                .Select(component => component is Transform t
                    ? t.GetInstanceID() + ":" + t.parent?.GetInstanceID() + ":" + t.gameObject.name + ":" + t.gameObject.activeSelf
                        + ":" + JsonUtility.ToJson(new PoseData { position = t.localPosition, rotation = t.localRotation, scale = t.localScale })
                    : component.GetType().FullName + ":" + EditorJsonUtility.ToJson(component)));
        }

        [Serializable] private sealed class PoseData { public Vector3 position, scale; public Quaternion rotation; }

        public static void ApplyLightingPreset()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before applying the lighting preset.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(ScenePath);
                var art = scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true))
                    .Single(node=>node.name == DressingName);
                art.Find("Warm controlled light").GetComponent<Light>().intensity=20;
                art.Find("Warm controlled light").GetComponent<Light>().range=12;
                art.Find("Water reflected light").GetComponent<Light>().intensity=16;
                art.Find("Water reflected light").GetComponent<Light>().range=13;
                if(art.Find("Door controlled light")==null)
                    AddLight(art,"Door controlled light",new Vector3(0,2.6f,7),new Color(1,.86f,.64f),14,8);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the Cells lighting preset.");
            }
            finally
            {
                if(setup.Any(value=>value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static bool HasArtAncestor(Transform node)
        {
            for (; node != null; node = node.parent) if (node.name == DressingName) return true;
            return false;
        }

        private static void Import(string name, Material material)
        {
            string prefabPath = Prefabs + "/" + name + ".prefab";
            if (File.Exists(prefabPath)) return;
            string path = Folder + "/Exports/" + name + ".obj";
            if (!File.Exists(path)) throw new FileNotFoundException("Export the Cells Blockbench kit first.", path);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale = 1; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false; importer.importNormals = ModelImporterNormals.Import;
            importer.meshCompression = ModelImporterMeshCompression.Off; importer.isReadable = true; importer.SaveAndReimport();
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                model.transform.SetParent(root.transform, false);
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                if (name == "CellsPortal4")
                {
                    Box(root.transform, new Vector3(-1.8f, 1.625f, 0), new Vector3(.4f, 3.25f, .4f));
                    Box(root.transform, new Vector3(1.8f, 1.625f, 0), new Vector3(.4f, 3.25f, .4f));
                    Box(root.transform, new Vector3(0, 2.975f, 0), new Vector3(3.2f, .55f, .4f));
                }
                else if (name == "CellsCorner4")
                {
                    Box(root.transform, new Vector3(0, 1.625f, 1.8f), new Vector3(4, 3.25f, .4f));
                    Box(root.transform, new Vector3(-1.8f, 1.625f, 0), new Vector3(.4f, 3.25f, 4));
                }
                else if (name == "CellsGate2")
                {
                    for (int i = -2; i <= 2; i++) Box(root.transform, new Vector3(i*.42f, 1.35f, 0), new Vector3(.12f, 2.7f, .12f));
                }
                else
                {
                    var bounds = root.GetComponentsInChildren<MeshRenderer>()[0].bounds;
                    foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(renderer.bounds);
                    Box(root.transform, bounds.center, bounds.size);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Box(Transform parent, Vector3 center, Vector3 size)
        {
            var node = new GameObject("Module collision"); node.transform.SetParent(parent, false);
            var collider = node.AddComponent<BoxCollider>(); collider.center = center; collider.size = size;
        }

        private static void Place(string name, Transform parent, Vector3 position, float yaw = 0)
        {
            var node = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab"));
            node.transform.SetParent(parent, false); node.transform.localPosition = position; node.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            // The validated greybox remains the collision owner in this first dressing.
            foreach (var collider in node.GetComponentsInChildren<Collider>()) collider.enabled = false;
        }

        private static Material CreateMaterial(string name, string textureName, Color tint)
        {
            string path = Folder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing != null) return existing;
            string texturePath = Folder + "/Textures/" + textureName + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 256; importer.SaveAndReimport();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)); material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", .06f); AssetDatabase.CreateAsset(material, path); return material;
        }

        private static void AddLight(Transform root, string name, Vector3 position, Color color, float intensity, float range)
        {
            var node = new GameObject(name); node.transform.SetParent(root, false); node.transform.localPosition = position;
            var light = node.AddComponent<Light>(); light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range;
        }

        private static void CreatePreview()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(.6f,.65f,.63f);
            var light = new GameObject("Preview daylight").AddComponent<Light>(); light.type=LightType.Directional;
            light.intensity=1.2f; light.transform.rotation=Quaternion.Euler(45,-30,0);
            var camera = new GameObject("Preview Camera").AddComponent<Camera>(); camera.tag="MainCamera";
            camera.orthographic=true; camera.orthographicSize=3.3f;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.16f,.21f,.20f);
            camera.transform.position=new Vector3(-2,4,-10); camera.transform.LookAt(new Vector3(0,1.2f,1.2f));
            var modules = new GameObject("Cells and Veins material comparison").transform;
            foreach(float x in new[]{-4f,0f,4f}) foreach(float z in new[]{-2f,2f,6f}) Place("CellsFloor4",modules,new Vector3(x,0,z));
            Place("CellsPortal4",modules,new Vector3(0,0,2)); Place("CellsWall4",modules,new Vector3(-4,0,2));
            Place("CellsWall4",modules,new Vector3(4,0,2));
            var mossWall = modules.GetChild(modules.childCount-1);
            var moss = AssetDatabase.LoadAssetAtPath<Material>(Folder+"/VeinsMossStone.mat");
            foreach(var renderer in mossWall.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterials=Enumerable.Repeat(moss,renderer.sharedMaterials.Length).ToArray();
            foreach(var collider in modules.GetComponentsInChildren<Collider>()) collider.enabled=true;
            var kaelo=JonahSpriteBuilder.CreateVisual("Kaelo - scale reference",
                AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath),null,Vector3.back,false);
            kaelo.transform.position=new Vector3(-.65f,0,-.4f);
            var jonah=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JonahSpriteBuilder.PrefabPath));
            jonah.name="Jonah - scale reference"; jonah.transform.position=new Vector3(.65f,0,-.4f);
            EditorSceneManager.SaveScene(scene,PreviewPath);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\','/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
