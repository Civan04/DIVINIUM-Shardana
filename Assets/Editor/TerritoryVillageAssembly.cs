using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using DiviniumShardana.Gameplay;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string AssemblyPath = Art + "/VillageAssembly.json";
        public const string VillageName = "Mari Ermi - pianta approvata, dodici abitazioni e tre edifici pubblici";
        [Serializable] public sealed class VillagePlot
        { public string id, model, kind; public Vector3 position; public float bearing, width, depth; }
        [Serializable] public sealed class VillageEntrance { public string id; public Point[] points; }
        [Serializable] public sealed class VillageAssembly
        {
            public string schema, sourceScaleSha256, sourceDressingSha256, sourcePlanSha256, sourceModelsSha256;
            public bool studyOnly; public GroundPatch patch; public VillagePlot[] buildings;
            public VillageEntrance[] entrances; public Vector4[] pathSegments;
            public Decoration[] grass, rocks, timber, camps; public Wood[] woods;
        }
        public static VillageAssembly ReadVillage() => JsonUtility.FromJson<VillageAssembly>(File.ReadAllText(AssemblyPath));

        private static Dressing ApplyVillage(Dressing value)
        {
            var village = ReadVillage();
            if (!village.studyOnly || village.schema != "mari-ermi-assembly-r15" || village.buildings.Length != 15)
                throw new InvalidDataException("Invalid approved village assembly.");
            value.patches = new[] { village.patch }.Concat(value.patches).ToArray();
            value.pathSegments = village.pathSegments;
            value.grass = village.grass; value.rocks = village.rocks; value.timber = village.timber;
            value.camps = village.camps; value.woods = village.woods;
            var hiddenGrass = new System.Collections.Generic.HashSet<int>(ReadVillageLife().hiddenGrassIndices);
            value.grass = value.grass.Where((g, i) => !hiddenGrass.Contains(i)).ToArray();
            // The old multi-stem shrub was rejected; its replacement is a separate design pass.
            value.shrubs = Array.Empty<Decoration>();
            return value;
        }

        private static void BuildApprovedVillage()
        {
            var group = Group(VillageName);
            var collisionMeshes = new System.Collections.Generic.Dictionary<string, Mesh>();
            foreach (var plot in ReadVillage().buildings)
            {
                string path = "Assets/Prefabs/Environment/Chapter01/MariErmi/Abandoned/" + plot.model + ".prefab";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (source == null) throw new InvalidDataException("Missing approved building: " + path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                instance.name = plot.id + " - " + plot.model;
                instance.transform.SetParent(group, false);
                instance.transform.SetPositionAndRotation(plot.position, Quaternion.Euler(0, plot.bearing - 180, 0));
                var geometry = MariErmiPublicBuildingsStudy.Audit(instance, plot.id);
                if (!geometry.closed) throw new InvalidDataException("Open imported building mesh: " + plot.id);

                string meshName = "VillageCollision_" + plot.model;
                if (!collisionMeshes.TryGetValue(plot.model, out var collisionMesh))
                {
                    collisionMesh = BakeVillageCollision(instance, meshName);
                    collisionMeshes.Add(plot.model, collisionMesh);
                }
                // Positive-scale, static collision follows the actual posts, walls and debris.
                instance.AddComponent<MeshCollider>().sharedMesh = collisionMesh;
                if (!plot.model.EndsWith("Ruin", StringComparison.Ordinal))
                {
                    var roof = Group("Copertura - ingombro solo camera", instance.transform);
                    var bounds = new Bounds(); bool first = true;
                    foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
                        foreach (var vertex in filter.sharedMesh.vertices)
                        {
                            var v = instance.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                            if (first) { bounds = new Bounds(v, Vector3.zero); first = false; } else bounds.Encapsulate(v);
                        }
                    var volume = roof.gameObject.AddComponent<BoxCollider>(); volume.isTrigger = true;
                    volume.center = new Vector3(bounds.center.x, bounds.max.y - .75f, bounds.center.z);
                    volume.size = new Vector3(bounds.size.x, 1.5f, bounds.size.z);
                    roof.gameObject.AddComponent<CameraOcclusionVolume>();
                }
            }
            foreach (var path in layout.paths) AssetDatabase.DeleteAsset(Generated + "/" + path.id + ".asset");
        }

        private static Mesh BakeVillageCollision(GameObject instance, string name)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                var matrix = instance.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                int offset = vertices.Count; var mesh = filter.sharedMesh;
                vertices.AddRange(mesh.vertices.Select(v => matrix.MultiplyPoint3x4(v)));
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    triangles.AddRange(matrix.determinant < 0
                        ? new[] { offset + indices[i], offset + indices[i + 2], offset + indices[i + 1] }
                        : new[] { offset + indices[i], offset + indices[i + 1], offset + indices[i + 2] });
            }
            return Mesh(vertices.ToArray(), triangles.ToArray(), name);
        }
    }
}
