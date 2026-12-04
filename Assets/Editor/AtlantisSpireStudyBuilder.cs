using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisSpireStudyBuilder
    {
        public const string Art = "Assets/Art/Environment/Atlantis/SpireStudy";
        public const string Prefabs = "Assets/Prefabs/Environment/Atlantis/";
        public const string ScenePath = "Assets/Scenes/Studies/AtlantisSpireStudy.unity";
        public static readonly string[] Models = { "AtlantisMainSpire", "AtlantisPreviousSpire" };

        [MenuItem("DIVINIUM/Studies/Open Atlantis Spire Study")]
        public static void OpenReview() => EditorSceneManager.OpenScene(ScenePath);

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh();
                foreach (string name in Models) BuildModel(name);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                foreach (string name in Models)
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab"));
                    model.name = name; model.SetActive(name == Models[0]);
                }
                var sun = new GameObject("Study light", typeof(Light)).GetComponent<Light>();
                sun.type = LightType.Directional; sun.intensity = 1.5f; sun.color = new Color(1, .95f, .86f);
                sun.transform.rotation = Quaternion.Euler(20, 25, 0); sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.71f, .77f, .79f);
                RenderSettings.ambientEquatorColor = new Color(.52f, .57f, .54f);
                RenderSettings.ambientGroundColor = new Color(.31f, .34f, .3f);
                RenderSettings.fog = false; RenderSettings.skybox = null;
                var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.72f, .78f, .8f); camera.orthographic = true;
                camera.nearClipPlane = 1; camera.farClipPlane = 16000;
                SetView(camera, 0, 5);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save spire study scene.");
                AssetDatabase.SaveAssets();
                Debug.Log("ATLANTIS SPIRE STUDY BUILT: two native comparison prefabs; campaign and city unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void BuildModel(string name)
        {
            string texturePath = Art + "/Textures/" + name + "Palette.png";
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            textureImporter.mipmapEnabled = false; textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.wrapMode = TextureWrapMode.Clamp; textureImporter.filterMode = FilterMode.Bilinear;
            textureImporter.SaveAndReimport();
            var material = new Material(Shader.Find("DIVINIUM/Atlantis City")) { name = name };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetFloat("_Smoothness", .12f); material.SetFloat("_FogLimit", 0);
            material = Save(material, name + ".mat");
            string path = Art + "/Exports/" + name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var imported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var root = new GameObject(name + " - 1 unit per metre");
            try
            {
                var filters = imported.GetComponentsInChildren<MeshFilter>();
                if (filters.Length == 0) throw new InvalidDataException("Empty native model: " + name);
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(filters.Select(f => new CombineInstance { mesh = f.sharedMesh,
                    transform = imported.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
                mesh.RecalculateBounds(); mesh = Save(mesh, name + ".asset");
                var geo = new GameObject("Native Blockbench geometry", typeof(MeshFilter), typeof(MeshRenderer));
                geo.transform.SetParent(root.transform, false);
                // Unity's OBJ importer mirrors X; restore the native model coordinates.
                geo.transform.localScale = new Vector3(-1, 1, 1);
                geo.GetComponent<MeshFilter>().sharedMesh = mesh;
                geo.GetComponent<MeshRenderer>().sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
            }
            finally { Object.DestroyImmediate(imported); Object.DestroyImmediate(root); }
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + "/Unity/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }

        public static void SetView(Camera camera, float yaw, float pitch, float framing = 1370)
        {
            Vector3 target = new Vector3(40, 1200, 0);
            camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            camera.transform.position = target - camera.transform.forward * 6000;
            camera.orthographicSize = framing;
        }
    }
}
