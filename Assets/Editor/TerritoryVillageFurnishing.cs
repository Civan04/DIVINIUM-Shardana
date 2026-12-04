using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string FurnishingPath = Art + "/VillageFurnishing.json";
        public const string FurnishingName = "Mari Ermi - palizzata, lampioni spenti e cespugli approvati";
        public const string FurnishingPrefabs = "Assets/Prefabs/Environment/Chapter01/MariErmi/Furnishing";
        public static readonly string[] DamageNames = { "MariErmiPalisadeBroken", "MariErmiPalisadeFallen", "MariErmiOilLanternPostMissing", "MariErmiOilLanternPostFallen" };
        [Serializable] public sealed class FurnishingObject { public string id, group, model, variant; public float x, z, yaw; public bool collision; }
        [Serializable] public sealed class VillageFurnishing
        { public string schema, sourcePlanSha256; public bool approved, studyOnly; public FurnishingObject[] objects; }
        public static VillageFurnishing ReadFurnishing() => JsonUtility.FromJson<VillageFurnishing>(File.ReadAllText(FurnishingPath));

        public static void InstallFurnishingInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.OpenScene(ScenePath);
                root = scene.GetRootGameObjects().Single(r => r.GetComponent<DiviniumShardana.World.TerritoryScaleStudy>() != null).transform;
                layout = Read(); dressing = ReadDressing();
                BuildVillageFurnishing(); AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Furnishing save failed.");
                Debug.Log("MARI ERMI FURNISHING BUILT: approved r18 positions, four native damage models, lamps unlit; other scenery preserved.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void BuildVillageFurnishing()
        {
            var data = ReadFurnishing();
            if (data.schema != "mari-ermi-village-furnishing-r18" || !data.approved || !data.studyOnly || data.objects.Length != 188)
                throw new InvalidDataException("Missing approved furnishing layout.");
            Directory.CreateDirectory(FurnishingPrefabs); AssetDatabase.Refresh();
            var sources = new Dictionary<string, GameObject>(); var collisions = new Dictionary<string, Mesh>();
            foreach (string model in data.objects.Select(o => o.model).Distinct())
            {
                string prefabPath = model == MariErmiFoliageShrubStudy.Name ? MariErmiFoliageShrubStudy.PrefabPath :
                    (DamageNames.Contains(model) ? FurnishingPrefabs : MariErmiVillagePropsStudy.Prefabs) + "/" + model + ".prefab";
                if (DamageNames.Contains(model))
                {
                    string path = LifeArt + "/Exports/" + model + ".obj";
                    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                    var carrier = new GameObject(model);
                    try
                    {
                        var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                        visual.transform.SetParent(carrier.transform, false); visual.transform.localScale = new Vector3(-1, 1, 1);
                        foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
                        {
                            int slots = renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount;
                            if (slots < 1 || slots > 2) throw new InvalidDataException("Unexpected damage material slots: " + model);
                            renderer.sharedMaterials = slots == 1 ? new[] { MariErmiVillagePropsStudy.Structure } :
                                new[] { MariErmiVillagePropsStudy.Structure, MariErmiVillagePropsStudy.Glass };
                        }
                        MariErmiPublicBuildingsStudy.Audit(carrier, model);
                        PrefabUtility.SaveAsPrefabAsset(carrier, prefabPath);
                    }
                    finally { Object.DestroyImmediate(carrier); }
                }
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (source == null) throw new InvalidDataException("Missing approved furnishing model: " + prefabPath);
                sources.Add(model, source);
                if (data.objects.Any(o => o.model == model && o.collision))
                    collisions.Add(model, BakeVillageCollision(source, "VillageFurnishingCollision_" + model));
            }
            var old = root.Find(FurnishingName); if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = Group(FurnishingName);
            foreach (var area in data.objects.GroupBy(o => o.group))
            {
                var parent = Group(area.Key, group);
                foreach (var item in area)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(sources[item.model]);
                    instance.name = item.id + " - " + item.model; instance.transform.SetParent(parent, false);
                    instance.transform.SetPositionAndRotation(new Vector3(item.x, GroundHeight(item.x, item.z), item.z), Quaternion.Euler(0, item.yaw, 0));
                    if (item.collision) instance.AddComponent<MeshCollider>().sharedMesh = collisions[item.model];
                }
            }
        }
    }
}
