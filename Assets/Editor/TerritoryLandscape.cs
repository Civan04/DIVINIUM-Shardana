using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string LandscapePath = Art + "/Landscape.json";
        [Serializable] public sealed class SandPatch { public string id; public float[] values; }
        [Serializable] public sealed class LandscapeSource { public string path, sha256; }
        [Serializable] public sealed class Landscape
        { public string schema; public bool studyOnly; public LandscapeSource[] sources; public Decoration[] grass; public Wood[] woods; public SandPatch[] sand; }
        public static Landscape ReadLandscape() => JsonUtility.FromJson<Landscape>(File.ReadAllText(LandscapePath));
        private static Dressing ApplyLandscape(Dressing value)
        {
            var data = ReadLandscape();
            if (!data.studyOnly || data.schema != "mari-ermi-landscape-r17") throw new InvalidDataException("Invalid landscape source.");
            value.grass = value.grass.Concat(data.grass).ToArray();
            foreach (var patch in value.patches) patch.sand = data.sand.Single(s => s.id == patch.id).values;
            return value;
        }
        private static void BuildDenseForest()
            => BuildForest(ReadLandscape().woods, "Boschi infittiti - istanze condivise, nessun alberello in miniatura");
        private static void BuildForest(Wood[] woods, string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx");
            var prototype = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                var filters = prototype.GetComponentsInChildren<MeshFilter>();
                var trunk = AssetDatabase.LoadAssetAtPath<Material>(Generated + "/DressingTrunk.mat");
                var leaves = AssetDatabase.LoadAssetAtPath<Material>(Generated + "/DressingLeaves.mat");
                trunk.enableInstancing = leaves.enableInstancing = true;
                var parts = filters.Select(f => new TerritoryForestRenderer.Part { mesh = f.sharedMesh,
                    material = f.name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0 ? trunk : leaves,
                    local = prototype.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
                bool first = true; var bounds = new Bounds();
                foreach (var part in parts) foreach (var vertex in part.mesh.vertices)
                {
                    var p = part.local.MultiplyPoint3x4(vertex);
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; } else bounds.Encapsulate(p);
                }
                if (first || bounds.size.y <= 0) throw new InvalidDataException("Missing shared forest geometry.");
                var group = Group(name);
                foreach (var wood in woods)
                {
                    var parent = Group(wood.id, group);
                    foreach (var batch in wood.trees.GroupBy(t => new Vector2Int(Mathf.FloorToInt(t.position.x / 64), Mathf.FloorToInt(t.position.z / 64))))
                    {
                        var matrices = batch.Select(t => {
                            float s = t.height / bounds.size.y;
                            return Matrix4x4.TRS(t.position - Vector3.up * bounds.min.y * s, Quaternion.Euler(0, t.yaw, 0),
                                new Vector3(s * (1.05f + Mathf.Sin(t.yaw) * .13f), s, s * (1.1f + Mathf.Cos(t.yaw) * .12f)));
                        }).ToArray();
                        if (matrices.Length > 1023) throw new InvalidDataException("Forest batch too large.");
                        var centre = new Vector3(batch.Average(t => t.position.x), batch.Average(t => t.position.y), batch.Average(t => t.position.z));
                        Group("Chiome condivise " + batch.Key, parent).gameObject.AddComponent<TerritoryForestRenderer>().Configure(parts, matrices, centre);
                        foreach (var t in batch.Where(t => InsideBoundary(t.position))) AddTreeCollision(parent, t.position, t.height);
                    }
                }
                EditorUtility.SetDirty(trunk); EditorUtility.SetDirty(leaves);
            }
            finally { Object.DestroyImmediate(prototype); }
        }
        private static Material LandmarkMaterial(string name, Color color)
        {
            var material = Lit(name, color);
            material.shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "/TerritoryLandmark.shader");
            material.SetFloat("_FogLimit", .45f); material.SetFloat("_Smoothness", .12f);
            EditorUtility.SetDirty(material); return material;
        }
    }
}
