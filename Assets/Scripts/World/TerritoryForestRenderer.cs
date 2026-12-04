using System;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.World
{
    public sealed class TerritoryForestRenderer : MonoBehaviour
    {
        [Serializable] public sealed class Part { public Mesh mesh; public Material material; public Matrix4x4 local; }
        [SerializeField] private Part[] parts;
        [SerializeField] private Matrix4x4[] trees;
        [SerializeField] private Vector3 centre;
        private Matrix4x4[][] matrices;
        private MaterialPropertyBlock properties;
        public int TreeCount => trees?.Length ?? 0;
        public int PartCount => parts?.Length ?? 0;
        public void Configure(Part[] geometry, Matrix4x4[] transforms, Vector3 chunkCentre)
        { parts = geometry; trees = transforms; centre = chunkCentre; matrices = null; }
        private void LateUpdate()
        {
            var camera = Camera.main;
            if (camera == null || TreeCount == 0 || PartCount == 0 || (camera.transform.position - centre).sqrMagnitude > 1500 * 1500) return;
            if (matrices == null)
            {
                matrices = new Matrix4x4[parts.Length][];
                for (int p = 0; p < parts.Length; p++)
                {
                    matrices[p] = new Matrix4x4[TreeCount];
                    for (int i = 0; i < TreeCount; i++) matrices[p][i] = trees[i] * parts[p].local;
                }
            }
            properties ??= new MaterialPropertyBlock();
            properties.SetFloat("_Wind_Strength", GameSettingsStore.ReduceMotion || Time.timeScale == 0 ? 0 : .035f);
            for (int p = 0; p < parts.Length; p++)
                for (int sub = 0; sub < parts[p].mesh.subMeshCount; sub++)
                    Graphics.DrawMeshInstanced(parts[p].mesh, sub, parts[p].material, matrices[p], matrices[p].Length,
                        properties, ShadowCastingMode.On, true, 0, null);
        }
    }
}
