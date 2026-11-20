using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class FirePaletteBuilder
    {
        public const string Fire = "Assets/Art/Environment/Shared/Fire";
        public const string FlamePrefab = "Assets/Prefabs/Environment/Shared/LowPolyFlame.prefab";
        public const string CellsLamp = "Assets/Prefabs/Environment/Chapter01/Cells/CellsWallLamp.prefab";
        public const string VeinsLamp = "Assets/Prefabs/Environment/Chapter01/Veins/VeinsLamp.prefab";
        public const string ChestMaterial = "Assets/Art/Environment/Chapter01/Veins/VeinsChestWood.mat";
        [Serializable] private sealed class Patch { public string path; public List<string> allowedOriginalIds = new List<string>(); public int flames; }
        [Serializable] private sealed class Patches { public List<Patch> files = new List<Patch>(); }
        public static void RegisterSceneFlamesInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); var patches = new Patches();
                foreach (string scenePath in ChapterOneWorldAudioBuilder.Scenes)
                {
                    var scene = EditorSceneManager.OpenScene(scenePath);
                    var roots = scene.GetRootGameObjects();
                    var stage = roots.SelectMany(r => r.GetComponentsInChildren<CombatWorldStage>(true)).SingleOrDefault();
                    if (stage == null) continue;
                    var patch = new Patch { path = scenePath }; patches.files.Add(patch);
                    patch.allowedOriginalIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(stage).targetObjectId.ToString());
                    var data = new SerializedObject(stage); var list = data.FindProperty("explorationVisuals");
                    var values = Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(v=>v!=null).ToList();
                    foreach (var flame in roots.SelectMany(r=>r.GetComponentsInChildren<WorldFlamePresentation>(true)))
                    {
                        if (flame.GetComponentInParent<CombatWorldStage>() != null) continue;
                        var renderer = flame.GetComponent<MeshRenderer>();
                        if (!values.Contains(renderer)) values.Add(renderer);
                        patch.flames++;
                    }
                    list.arraySize=values.Count; for(int i=0;i<values.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
                    data.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException(scenePath);
                }
                File.WriteAllText("FirePaletteScenePatch.json",JsonUtility.ToJson(patches,true));
                Debug.Log("FIRE SCENE REGISTRATION: inherited flames share the existing combat visibility owner; no routes or lights changed.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); AssetDatabase.Refresh();
                Directory.CreateDirectory(Path.GetDirectoryName(FlamePrefab)); AssetDatabase.Refresh();
                foreach (string texture in new[] { Fire + "/Textures/FirePalette.png", "Assets/Art/Environment/Chapter01/Veins/Textures/VeinsChestPalette.png" })
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(texture);
                    importer.textureType = TextureImporterType.Default; importer.filterMode = FilterMode.Point;
                    importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.wrapMode = TextureWrapMode.Clamp; importer.isReadable = true; importer.SaveAndReimport();
                }
                string modelPath = Fire + "/Exports/LowPolyFlame.obj";
                var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                modelImporter.globalScale = 1; modelImporter.importAnimation = false; modelImporter.isReadable = true;
                modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
                modelImporter.importNormals = ModelImporterNormals.Import; modelImporter.SaveAndReimport();
                var shader = Shader.Find("DIVINIUM/Low Poly Flame");
                if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Flame shader compilation failed.");
                var material = AssetDatabase.LoadAssetAtPath<Material>(Fire + "/Flame.mat");
                if (material == null) { material = new Material(shader) { name = "Flame" }; AssetDatabase.CreateAsset(material, Fire + "/Flame.mat"); }
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Fire + "/Textures/FirePalette.png"));
                var root = new GameObject("LowPolyFlame");
                try
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
                    model.transform.SetParent(root.transform, false); model.transform.localScale = new Vector3(-1, 1, 1);
                    foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    {
                        renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                        renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                        renderer.gameObject.AddComponent<WorldFlamePresentation>();
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, FlamePrefab);
                }
                finally { Object.DestroyImmediate(root); }
                AddFlame(CellsLamp, new Vector3(0, .35f, -.17f), .28f, null);
                AddFlame(VeinsLamp, new Vector3(0, .47f, 0), .42f,
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Chapter01/Cells/CellsProps.mat"));
                var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Chapter01/Cells/VeinsMossStone.mat");
                var chest = AssetDatabase.LoadAssetAtPath<Material>(ChestMaterial);
                if (chest == null) { chest = new Material(source) { name = "VeinsChestWood" }; AssetDatabase.CreateAsset(chest, ChestMaterial); }
                var chestTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Chapter01/Veins/Textures/VeinsChestPalette.png");
                chest.SetTexture("_BaseMap", chestTexture); chest.SetTexture("_MainTex", chestTexture);
                chest.SetColor("_BaseColor", Color.white); chest.SetFloat("_Smoothness", .08f);
                foreach (string name in new[] { "VeinsChestBase", "VeinsChestLid" })
                {
                    string path = "Assets/Prefabs/Environment/Chapter01/Veins/" + name + ".prefab";
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    try { foreach (var renderer in contents.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterials = Enumerable.Repeat(chest, renderer.sharedMaterials.Length).ToArray(); PrefabUtility.SaveAsPrefabAsset(contents, path); }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }
                EditorUtility.SetDirty(material); EditorUtility.SetDirty(chest); AssetDatabase.SaveAssets();
                Debug.Log("FIRE PALETTE BUILT: canonical flame and two lamp prefabs, separate wood chests, no scene/layout/collider/light additions.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static void AddFlame(string path, Vector3 position, float scale, Material support)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find("Flame") != null) throw new InvalidOperationException("Preserve the existing customized flame: " + path);
                if (support != null) foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = Enumerable.Repeat(support, r.sharedMaterials.Length).ToArray();
                var flame = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FlamePrefab));
                flame.name = "Flame"; flame.transform.SetParent(root.transform, false); flame.transform.localPosition = position; flame.transform.localScale = Vector3.one * scale;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
