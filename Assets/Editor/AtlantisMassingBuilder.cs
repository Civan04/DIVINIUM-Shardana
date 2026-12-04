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
    [Serializable] public sealed class AtlantisMassingData
    {
        public int triangles;
        public AtlantisMassingRings rings;
        public AtlantisLowTower[] lowTowers;
    }
    [Serializable] public sealed class AtlantisMassingRings { public AtlantisMassingRing outer, inner; }
    [Serializable] public sealed class AtlantisMassingRing { public float baseY, topY, outerBase, outerTop, innerBase, innerTop, capY; }
    [Serializable] public sealed class AtlantisLowTower { public string id; public float x, z, height, footprintRadius; }

    public static class AtlantisMassingBuilder
    {
        public const string Art = "Assets/Art/Environment/Atlantis/MassingStudy";
        public const string PrefabPath = "Assets/Prefabs/Environment/Atlantis/AtlantisMassingStudy.prefab";
        public const string ScenePath = "Assets/Scenes/Studies/AtlantisMassingReview.unity";
        public static AtlantisMassingData Read() => JsonUtility.FromJson<AtlantisMassingData>(File.ReadAllText(Art + "/Massing.json"));

        [MenuItem("DIVINIUM/Studies/Open Atlantis Massing Review")]
        public static void OpenReview() => EditorSceneManager.OpenScene(ScenePath);

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh();
                string palettePath = Art + "/Textures/AtlantisMassingPalette.png";
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(palettePath);
                textureImporter.mipmapEnabled = false; textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                textureImporter.wrapMode = TextureWrapMode.Clamp; textureImporter.filterMode = FilterMode.Bilinear; textureImporter.SaveAndReimport();
                var material = new Material(Shader.Find("DIVINIUM/Atlantis City")) { name = "AtlantisMassingStudy" };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath));
                material.SetFloat("_Smoothness", .12f); material.SetFloat("_FogLimit", .2f); material = Save(material, "AtlantisMassingStudy.mat");
                string path = Art + "/Exports/AtlantisMassingStudy.obj";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                var imported = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                var root = new GameObject("AtlantisMassingStudy - 1 unit per metre");
                try
                {
                    var filters = imported.GetComponentsInChildren<MeshFilter>();
                    var mesh = new Mesh { name = "AtlantisMassingStudy", indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(filters.Select(f => new CombineInstance { mesh = f.sharedMesh,
                        transform = imported.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray(), true, true);
                    mesh.RecalculateBounds(); if (mesh.triangles.Length / 3 != Read().triangles) throw new InvalidDataException("Triangle mismatch.");
                    mesh = Save(mesh, "AtlantisMassingStudy.asset");
                    var geo = new GameObject("Native Blockbench geometry", typeof(MeshFilter), typeof(MeshRenderer));
                    geo.transform.SetParent(root.transform, false); geo.transform.localScale = new Vector3(-1, 1, 1);
                    geo.GetComponent<MeshFilter>().sharedMesh = mesh; geo.GetComponent<MeshRenderer>().sharedMaterial = material;
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                }
                finally { Object.DestroyImmediate(imported); Object.DestroyImmediate(root); }
                var scene = EditorSceneManager.OpenScene(AtlantisSpireKitBuilder.ScenePath);
                var reference = new GameObject("R25 reference");
                foreach (var go in scene.GetRootGameObjects().Where(r => r.name == "Candidate court" || r.name == "Existing city without old towers"))
                    go.transform.SetParent(reference.transform, true);
                reference.SetActive(false);
                var candidate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)); candidate.name = "R26 candidate";
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Cannot save massing review.");
                AssetDatabase.SaveAssets(); Debug.Log("ATLANTIS MASSING BUILT: wider towers, inward-thickened rings, ten low outer towers; isolated before/after scene.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static T Save<T>(T value, string name) where T : Object
        {
            string path = Art + "/Unity/" + name; var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) { AssetDatabase.CreateAsset(value, path); return value; }
            EditorUtility.CopySerialized(value, old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
    }
}
