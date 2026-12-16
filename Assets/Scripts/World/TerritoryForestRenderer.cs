using System;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(500)]
    public sealed class TerritoryForestRenderer : MonoBehaviour
    {
        [Serializable] public sealed class Part { public Mesh mesh; public Material material; public Matrix4x4 local; }
        [SerializeField] private Part[] parts;
        [SerializeField] private Matrix4x4[] trees;
        [SerializeField] private Vector3 centre;
        private Matrix4x4[][] matrices;
        private MaterialPropertyBlock properties;
        private Bounds bounds;
        public int TreeCount => trees?.Length ?? 0;
        public int PartCount => parts?.Length ?? 0;
        public int SubmittedCount { get; private set; }
        public void Configure(Part[] geometry, Matrix4x4[] transforms, Vector3 chunkCentre)
        { parts = geometry; trees = transforms; centre = chunkCentre; matrices = null; }
        private void LateUpdate()
        {
            SubmittedCount = 0;
            if (TreeCount == 0 || PartCount == 0) return;
            if (matrices == null)
            {
                matrices = new Matrix4x4[parts.Length][];
                for (int p = 0; p < parts.Length; p++)
                {
                    matrices[p] = new Matrix4x4[TreeCount];
                    for (int i = 0; i < TreeCount; i++)
                    {
                        matrices[p][i] = trees[i] * parts[p].local;
                        var box = TerritoryRenderViews.TransformBounds(parts[p].mesh.bounds,matrices[p][i]);
                        if (p == 0 && i == 0) bounds = box; else bounds.Encapsulate(box);
                    }
                }
            }
            properties ??= new MaterialPropertyBlock();
            for (int pass = 0; pass < 2; pass++)
            {
                bool map = pass == 1;
                float distance = float.PositiveInfinity;
                for (int v = 0; v < TerritoryRenderViews.Count; v++)
                {
                    var view = TerritoryRenderViews.Get(v);
                    if (view.camera.orthographic != map) continue;
                    float nearest = Mathf.Sqrt(bounds.SqrDistance(view.camera.transform.position));
                    if (nearest <= 1500 && TerritoryRenderViews.Visible(view, bounds, gameObject.layer, !map && nearest < 85 ? 50 : 3))
                        distance = Mathf.Min(distance, nearest);
                }
                if (float.IsPositiveInfinity(distance)) continue;
                bool shadows = !map && distance < 85;
                int layer = map ? TerritoryRenderViews.MapDetailLayer : TerritoryRenderViews.WorldDetailLayer;
                properties.SetFloat("_Wind_Strength", map || distance > 180 || GameSettingsStore.ReduceMotion || Time.timeScale == 0 ? 0 : .035f);
                SubmittedCount += TreeCount;
                for (int p = 0; p < parts.Length; p++)
                {
                    var mesh = TerritoryMeshLods.Get(parts[p].mesh, map ? 3 : distance < 70 ? 0 : distance < 240 ? 1 : 3);
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                        Graphics.DrawMeshInstanced(mesh, sub, parts[p].material, matrices[p], TreeCount, properties,
                            shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, shadows, layer, null, LightProbeUsage.Off);
                }
            }
        }
    }
}
