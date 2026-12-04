using System.Linq;
using UnityEngine;

namespace DiviniumShardana.World
{
    [ExecuteAlways]
    public sealed class TerritoryGroundBindings : MonoBehaviour
    {
        [SerializeField] private Renderer[] surfaces;
        [SerializeField] private Vector4[] paths;
        public void Configure(Renderer[] targets, Vector4[] segments) { surfaces = targets; paths = segments; Apply(); }
        private void OnEnable() => Apply();
        private void Apply()
        {
            if (surfaces == null || paths == null || paths.Length > 32) return;
            var properties = new MaterialPropertyBlock();
            properties.SetInt("_PathCount", paths.Length);
            properties.SetVectorArray("_PathSegments", paths.Concat(Enumerable.Repeat(Vector4.zero, 32 - paths.Length)).ToArray());
            properties.SetVector("_DetailBounds", new Vector4(-256, -384, 896, 384));
            foreach (var surface in surfaces) if (surface != null) surface.SetPropertyBlock(properties);
        }
    }
}
