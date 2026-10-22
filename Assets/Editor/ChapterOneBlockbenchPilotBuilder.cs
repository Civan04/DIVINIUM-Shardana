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
    public static class ChapterOneBlockbenchPilotBuilder
    {
        public const string ArtFolder = ChapterOneEnvironmentKitBuilder.ArtFolder + "/BlockbenchPilot";
        public const string PrefabFolder = ChapterOneEnvironmentKitBuilder.PrefabFolder + "/BlockbenchPilot";
        public const string PreviewPath = "Assets/Scenes/Art/Chapter01_BlockbenchPreview.unity";
        public static readonly string[] Names = { "CellsWall4", "CellsPortal4" };

        [MenuItem("DIVINIUM/Art/Import Blockbench Cells Pilot")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before importing the Blockbench pilot.");
            foreach (string name in Names)
                if (!File.Exists(ArtFolder + "/Exports/" + name + ".obj"))
                    throw new FileNotFoundException("Export the Blockbench source first: " + name);
            EnsureFolder(PrefabFolder);
            var material = CreateMaterial();
            foreach (string name in Names) CreatePrefab(name, material);
            if (!File.Exists(PreviewPath)) CreatePreview();
            AssetDatabase.SaveAssets();
            Debug.Log("BLOCKBENCH PILOT READY: two imported modules and isolated art scene; existing chapter/kit untouched.");
        }

        private static Material CreateMaterial()
        {
            string path = ArtFolder + "/CellsStoneBronze.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            string texturePath = ArtFolder + "/Textures/CellsPalette.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None; importer.sRGBTexture = true;
            importer.maxTextureSize = 256; importer.SaveAndReimport();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Cells stone and bronze - pixel atlas" };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(material, path); return material;
        }

        private static void CreatePrefab(string name, Material material)
        {
            string path = PrefabFolder + "/" + name + ".prefab";
            if (File.Exists(path)) return;
            string modelPath = ArtFolder + "/Exports/" + name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.globalScale = 1; importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import; importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = true; importer.SaveAndReimport();
            var root = new GameObject(name);
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
                visual.name = "Blockbench mesh"; visual.transform.SetParent(root.transform, false);
                foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                if (name == "CellsWall4") AddCollider(root.transform, "Wall collision", new Vector3(0, 1.5f, 0), new Vector3(4, 3, 0.4f));
                else
                {
                    // Keep the doorway free; a single bounds collider would seal it.
                    AddCollider(root.transform, "Left pier collision", new Vector3(-1.5f, 1.5f, 0), new Vector3(1, 3, 0.5f));
                    AddCollider(root.transform, "Right pier collision", new Vector3(1.5f, 1.5f, 0), new Vector3(1, 3, 0.5f));
                    AddCollider(root.transform, "Lintel collision", new Vector3(0, 2.7f, 0), new Vector3(2, 0.6f, 0.5f));
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void AddCollider(Transform root, string name, Vector3 position, Vector3 size)
        {
            var node = new GameObject(name); node.transform.SetParent(root, false); node.transform.localPosition = position;
            node.AddComponent<BoxCollider>().size = size;
        }

        private static void CreatePreview()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.63f);
                var light = new GameObject("Art preview daylight").AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.2f;
                light.transform.rotation = Quaternion.Euler(45, -30, 0);
                var camera = new GameObject("Preview Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
                camera.orthographic = true; camera.orthographicSize = 3.3f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.16f, 0.21f, 0.20f);
                camera.transform.position = new Vector3(-2, 4, -10); camera.transform.LookAt(new Vector3(0, 1.2f, 1.2f));
                for (int x = -1; x <= 1; x++) for (int z = 0; z < 3; z++)
                    Place(ChapterOneEnvironmentKitBuilder.PrefabFolder + "/StoneFloor4.prefab", new Vector3(x * 4, 0, -2 + z * 4));
                Place(PrefabFolder + "/CellsPortal4.prefab", new Vector3(0, 0, 2));
                Place(PrefabFolder + "/CellsWall4.prefab", new Vector3(-4, 0, 2));
                Place(PrefabFolder + "/CellsWall4.prefab", new Vector3(4, 0, 2));
                var kaelo = JonahSpriteBuilder.CreateVisual("Kaelo - scale reference",
                    AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath), null, Vector3.back, false);
                kaelo.transform.position = new Vector3(-0.65f, 0, -0.4f);
                var jonah = Place(JonahSpriteBuilder.PrefabPath, new Vector3(0.65f, 0, -0.4f));
                jonah.name = "Jonah - scale reference";
                EditorSceneManager.SaveScene(scene, PreviewPath);
            }
            finally
            {
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static GameObject Place(string path, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new FileNotFoundException("Missing art prerequisite: " + path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position; return instance;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/'); EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
