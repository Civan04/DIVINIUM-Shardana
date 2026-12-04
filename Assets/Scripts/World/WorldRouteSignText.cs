using UnityEngine;

namespace DiviniumShardana.World
{
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class WorldRouteSignText : MonoBehaviour
    {
        [SerializeField] private Shader depthTestedShader;
        private TextMesh text;
        private MeshRenderer mesh;
        private Material material;
        public void Configure(Shader shader) => depthTestedShader = shader;
        private void LateUpdate()
        { Refresh(); }
        public void Refresh()
        {
            text ??= GetComponent<TextMesh>(); mesh ??= GetComponent<MeshRenderer>();
            if (text.font == null || depthTestedShader == null) return;
            // The default legacy font shader ignores depth and exposes the reverse inscription through the plank.
            material ??= new Material(depthTestedShader) { name = "Route sign lettering" };
            material.mainTexture = text.font.material.mainTexture;
            material.color = text.color;
            mesh.sharedMaterial = material;
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
