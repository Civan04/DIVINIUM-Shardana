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
    [Serializable] public sealed class AtlantisUrbanData
    {
        public AtlantisUrbanModel[] prototypes;
        public AtlantisUrbanModel city;
        public AtlantisUrbanPlacement[] outer, inner;
        public int originalHousingLots;
    }
    [Serializable] public sealed class AtlantisUrbanModel { public string name; public int triangles; public AtlantisUrbanBounds bounds; }
    [Serializable] public sealed class AtlantisUrbanBounds { public float[] min, max; }
    [Serializable] public sealed class AtlantisUrbanPlacement { public string id, model; public float x, z, y, height, width, depth; public int[] sourceHomes; }

    public static class AtlantisUrbanBuilder
    {
        public const string Art = "Assets/Art/Environment/Atlantis/UrbanStudy";
        public const string Prefabs = "Assets/Prefabs/Environment/Atlantis/";
        public const string ScenePath = "Assets/Scenes/Studies/AtlantisUrbanReview.unity";
        public static AtlantisUrbanData Read() => JsonUtility.FromJson<AtlantisUrbanData>(File.ReadAllText(Art + "/Urban.json"));

        [MenuItem("DIVINIUM/Studies/Open Atlantis Urban Review")]
        public static void OpenReview() => EditorSceneManager.OpenScene(ScenePath);

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh(); var data = Read();
                string palettePath = Art + "/Textures/AtlantisUrbanPalette.png";
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(palettePath);
                textureImporter.mipmapEnabled = false; textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp; textureImporter.filterMode = FilterMode.Bilinear; textureImporter.SaveAndReimport();
                var material = new Material(Shader.Find("DIVINIUM/Atlantis City")) { name = "AtlantisUrbanStudy" };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath));
                material.SetFloat("_Smoothness", .12f); material.SetFloat("_FogLimit", .2f); material = Save(material, "AtlantisUrbanStudy.mat");
                foreach (var model in data.prototypes.Concat(new[] { data.city })) BuildModel(model, material);
                var scene = EditorSceneManager.OpenScene(AtlantisMassingBuilder.ScenePath);
                foreach (var root in scene.GetRootGameObjects().Where(r => r.name == "R25 reference")) Object.DestroyImmediate(root);
                var previous = scene.GetRootGameObjects().Single(r => r.name == "R26 candidate"); previous.name = "R26 reference"; previous.SetActive(false);
                var candidate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + data.city.name + ".prefab")); candidate.name = "R27 candidate";
                var stage = new GameObject("Prototype stage");
                for (int i = 0; i < data.prototypes.Length; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + data.prototypes[i].name + ".prefab"));
                    go.name = data.prototypes[i].name; go.transform.SetParent(stage.transform, false); go.transform.localPosition = new Vector3((i - 1) * 340, 0, 0);
                }
                stage.SetActive(false);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save urban review.");
                AssetDatabase.SaveAssets(); Debug.Log("ATLANTIS URBAN BUILT: three native prototypes, grouped outer quarter and five inner pavilions; campaign unchanged."); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void BuildModel(AtlantisUrbanModel model, Material material)
        {
            string path = Art + "/Exports/" + model.name + ".obj";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path); importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
            var imported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); var root = new GameObject(model.name);
            try
            {
                var mesh = new Mesh { name = model.name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(imported.GetComponentsInChildren<MeshFilter>().Select(f => new CombineInstance { mesh = f.sharedMesh,
                    transform = imported.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
                mesh.RecalculateBounds(); if (mesh.triangles.Length / 3 != model.triangles) throw new InvalidDataException("Triangle mismatch: " + model.name);
                mesh = Save(mesh, model.name + ".asset");
                var geo = new GameObject("Native Blockbench geometry", typeof(MeshFilter), typeof(MeshRenderer));
                geo.transform.SetParent(root.transform, false); geo.transform.localScale = new Vector3(-1, 1, 1);
                geo.GetComponent<MeshFilter>().sharedMesh = mesh; geo.GetComponent<MeshRenderer>().sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + model.name + ".prefab");
            }
            finally { Object.DestroyImmediate(imported); Object.DestroyImmediate(root); }
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + "/Unity/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
    }
}
