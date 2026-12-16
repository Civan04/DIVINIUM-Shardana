using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.World
{
    // Explicit index ranges keep instanced LODs compatible with the project's renderer.
    public static class TerritoryMeshLods
    {
        private static readonly Dictionary<Mesh, Mesh[]> Cache = new Dictionary<Mesh, Mesh[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            Clear();
            SceneManager.sceneUnloaded -= SceneUnloaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
        }

        private static void SceneUnloaded(Scene scene) => Clear();

        public static Mesh Get(Mesh source, int level)
        {
            if (source.lodCount <= 1) return source;
            level = Mathf.Clamp(level, 0, source.lodCount - 1);
            if (!Cache.TryGetValue(source, out var meshes)) Cache[source] = meshes = new Mesh[source.lodCount];
            if (meshes[level] != null) return meshes[level];
            var mesh = new Mesh {
                name = source.name + " shared LOD " + level, hideFlags = HideFlags.DontSave,
                indexFormat = source.indexFormat, vertices = source.vertices, normals = source.normals,
                tangents = source.tangents, colors = source.colors, subMeshCount = source.subMeshCount
            };
            var coordinates = new List<Vector4>();
            for (int channel = 0; channel < 8; channel++)
            {
                source.GetUVs(channel, coordinates);
                if (coordinates.Count > 0) mesh.SetUVs(channel, coordinates);
            }
            for (int sub = 0; sub < mesh.subMeshCount; sub++) mesh.SetIndices(source.GetIndices(sub, level), source.GetTopology(sub), sub, false);
            mesh.bounds = source.bounds;
            return meshes[level] = mesh;
        }

        private static void Clear()
        {
            foreach (var meshes in Cache.Values)
                foreach (var mesh in meshes)
                    if (mesh != null)
                    {
                        if (Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh);
                    }
            Cache.Clear();
        }
    }
}
