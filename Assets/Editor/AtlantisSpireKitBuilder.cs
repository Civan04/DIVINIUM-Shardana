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
    [Serializable] public sealed class AtlantisSpireKitData
    {
        public AtlantisSpireKitModel[] models;
        public AtlantisSpireKitModel reviewShell;
    }
    [Serializable] public sealed class AtlantisSpireKitModel
    {
        public string id, name, label;
        public float height;
        public int triangles, removedOldParts;
        public Vector3 position;
    }

    public static class AtlantisSpireKitBuilder
    {
        public const string Art = "Assets/Art/Environment/Atlantis/SpireKit";
        public const string Prefabs = "Assets/Prefabs/Environment/Atlantis/";
        public const string CourtPath = Prefabs + "AtlantisSpireCourt.prefab";
        public const string ScenePath = "Assets/Scenes/Studies/AtlantisSpireKitReview.unity";
        public static AtlantisSpireKitData Read() => JsonUtility.FromJson<AtlantisSpireKitData>(File.ReadAllText(Art + "/Kit.json"));

        [MenuItem("DIVINIUM/Studies/Open Atlantis Spire Kit")]
        public static void OpenReview() => EditorSceneManager.OpenScene(ScenePath);

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh();
                string palettePath = Art + "/Textures/AtlantisSpirePalette.png";
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(palettePath);
                textureImporter.mipmapEnabled = false; textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp; textureImporter.filterMode = FilterMode.Bilinear; textureImporter.SaveAndReimport();
                var material = new Material(Shader.Find("DIVINIUM/Atlantis City")) { name = "AtlantisSpireKit" };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath));
                material.SetFloat("_Smoothness", .12f); material.SetFloat("_FogLimit", .2f);
                material = Save(material, "AtlantisSpireKit.mat");
                var data = Read(); foreach (var model in data.models) BuildModel(model, material);
                var court = new GameObject("AtlantisSpireCourt");
                try
                {
                    var centre = TerritoryScaleStudyBuilder.Read().cityCentre;
                    foreach (var model in data.models)
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + model.name + ".prefab"));
                        go.name = model.id + " - " + model.label; go.transform.SetParent(court.transform, false);
                        go.transform.localPosition = model.position - centre;
                    }
                    PrefabUtility.SaveAsPrefabAsset(court, CourtPath);
                }
                finally { Object.DestroyImmediate(court); }
                var shell = BuildCityShell(); BuildScene(shell);
                AssetDatabase.SaveAssets(); Debug.Log("ATLANTIS SPIRE KIT BUILT: nine native variants, exact existing anchors, old 45 tower parts excluded from study shell; campaign unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void BuildModel(AtlantisSpireKitModel model, Material material)
        {
            string path = Art + "/Exports/" + model.name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var imported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var root = new GameObject(model.name);
            try
            {
                var mesh = Combine(imported, imported.GetComponentsInChildren<MeshFilter>(), model.name);
                AddGeometry(root, mesh, material);
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + model.name + ".prefab");
            }
            finally { Object.DestroyImmediate(imported); Object.DestroyImmediate(root); }
        }

        private static Mesh BuildCityShell()
        {
            var source = Read().reviewShell;
            if (source == null || source.removedOldParts != 45) throw new InvalidDataException("Missing isolated shell without the 45 old tower parts.");
            string path = Art + "/Exports/" + source.name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var imported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var filters = imported.GetComponentsInChildren<MeshFilter>();
                var mesh = Combine(imported, filters, "AtlantisStudyShellWithoutOldTowers");
                if (mesh.triangles.Length / 3 != source.triangles) throw new InvalidDataException("Study shell triangle mismatch.");
                return mesh;
            }
            finally { Object.DestroyImmediate(imported); }
        }

        private static Mesh Combine(GameObject imported, MeshFilter[] filters, string name)
        {
            if (filters.Length == 0) throw new InvalidDataException("Empty native model: " + name);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(filters.Select(f => new CombineInstance { mesh = f.sharedMesh,
                transform = imported.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
            mesh.RecalculateBounds(); return Save(mesh, name + ".asset");
        }

        private static void AddGeometry(GameObject root, Mesh mesh, Material material)
        {
            var go = new GameObject("Native Blockbench geometry", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = new Vector3(-1, 1, 1);
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void BuildScene(Mesh shell)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var court = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CourtPath)); court.name = "Candidate court";
            var shellRoot = new GameObject("Existing city without old towers");
            AddGeometry(shellRoot, shell, AssetDatabase.LoadAssetAtPath<Material>(AtlantisCityBuilder.Art + "/Unity/AtlantisCity.mat"));
            var water = new GameObject("Review water", typeof(MeshFilter), typeof(MeshRenderer));
            water.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(AtlantisCityBuilder.Art + "/Unity/ReviewWater.asset");
            water.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/StudyWater.mat");
            var sun = new GameObject("Study light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.5f; sun.color = new Color(1, .95f, .86f);
            sun.transform.rotation = Quaternion.Euler(20, 25, 0); sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.71f, .77f, .79f); RenderSettings.ambientEquatorColor = new Color(.52f, .57f, .54f);
            RenderSettings.ambientGroundColor = new Color(.31f, .34f, .3f); RenderSettings.fog = false;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/StudySky.mat");
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>(); camera.tag = "MainCamera";
            camera.nearClipPlane = 4; camera.farClipPlane = 150000; camera.clearFlags = CameraClearFlags.Skybox;
            SetCityView(camera, new Vector3(-6700, 5800, -7400), new Vector3(0, 600, 0), 52);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save spire kit scene.");
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + "/Unity/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }

        public static void SetCityView(Camera camera, Vector3 position, Vector3 target, float fov)
        {
            camera.orthographic = false; camera.clearFlags = CameraClearFlags.Skybox;
            camera.transform.position = position; camera.transform.LookAt(target); camera.fieldOfView = fov;
        }

        public static void SetModuleView(Camera camera, float height, float yaw = 0, float pitch = 5)
        {
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.72f, .78f, .8f);
            camera.orthographic = true; camera.orthographicSize = height * .571f;
            camera.nearClipPlane = 1; camera.farClipPlane = 16000;
            var target = new Vector3(0, height / 2, 0); camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            camera.transform.position = target - camera.transform.forward * 6000;
        }
    }
}
