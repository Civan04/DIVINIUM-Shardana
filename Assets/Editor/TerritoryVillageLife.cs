using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string VillageLifePath = Art + "/VillageLife.json";
        public const string VillageLifeName = "Mari Ermi - corti, orti e lavori abbandonati";
        public const string LifeArt = "Assets/Art/Environment/Chapter01/MariErmi";
        public const string LifePrefabs = "Assets/Prefabs/Environment/Chapter01/MariErmi/Life";
        [Serializable] public sealed class LifeModel { public string name, label; public bool collision; public float[] min, max; }
        [Serializable] public sealed class LifeKit { public LifeModel[] models; }
        [Serializable] public sealed class LifeObject { public string id, space, model; public Vector3 position; public float yaw; public bool collision; }
        [Serializable] public sealed class LifeSpace { public string id, kind; public float x, z, w, d; }
        [Serializable] public sealed class VillageLife
        {
            public string schema, sourcePlanSha256, sourceAssemblySha256, sourceKitSha256;
            public bool studyOnly, interactive; public LifeObject[] objects; public LifeSpace[] spaces; public int[] hiddenGrassIndices;
        }
        public static VillageLife ReadVillageLife() => JsonUtility.FromJson<VillageLife>(File.ReadAllText(VillageLifePath));
        public static LifeKit ReadLifeKit() => JsonUtility.FromJson<LifeKit>(File.ReadAllText(LifeArt + "/VillageLifeKit.json"));

        private static void ConfigureVillageUseMaterial(Material material)
        {
            string path = Art + "/MariErmiUseMask.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = false; importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear; importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            material.SetTexture("_UseMask", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetVector("_UseBounds", new Vector4(-80, -68, 80, 68));
        }

        private static void BuildVillageLife()
        {
            var life = ReadVillageLife();
            if (life.schema != "mari-ermi-village-life-r16" || !life.studyOnly || life.interactive)
                throw new InvalidDataException("Invalid non-interactive village dressing.");
            Directory.CreateDirectory(LifePrefabs); AssetDatabase.Refresh();
            var sources = new Dictionary<string, GameObject>(); var collisions = new Dictionary<string, Mesh>();
            var material = AssetDatabase.LoadAssetAtPath<Material>(LifeArt + "/MariErmiAbandoned.mat");
            foreach (var model in ReadLifeKit().models)
            {
                string path = LifeArt + "/Exports/" + model.name + ".obj";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importNormals = ModelImporterNormals.Import;
                importer.isReadable = true; importer.SaveAndReimport();
                var instance = new GameObject(model.name);
                try
                {
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    visual.name = model.label; visual.transform.SetParent(instance.transform, false); visual.transform.localScale = new Vector3(-1, 1, 1);
                    foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    MariErmiPublicBuildingsStudy.Audit(instance, model.name);
                    sources.Add(model.name, PrefabUtility.SaveAsPrefabAsset(instance, LifePrefabs + "/" + model.name + ".prefab"));
                    if (model.collision) collisions.Add(model.name, BakeVillageCollision(instance, "VillageLifeCollision_" + model.name));
                }
                finally { Object.DestroyImmediate(instance); }
            }
            var group = Group(VillageLifeName);
            foreach (var space in life.spaces)
            {
                var area = Group(space.id + " - " + space.kind, group);
                foreach (var item in life.objects.Where(o => o.space == space.id))
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(sources[item.model]);
                    instance.name = item.id + " - " + item.model; instance.transform.SetParent(area, false);
                    instance.transform.SetPositionAndRotation(item.position, Quaternion.Euler(0, item.yaw, 0));
                    if (item.collision) instance.AddComponent<MeshCollider>().sharedMesh = collisions[item.model];
                }
            }
            Debug.Log("MARI ERMI LIFE: " + life.objects.Length + " details in eight approved plots; no new interactions or services.");
        }
    }
}
