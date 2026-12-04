using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.World
{
    // Shared source meshes avoid baking thousands of copies into scene assets.
    public sealed class TerritoryGrassRenderer : MonoBehaviour
    {
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material material;
        [SerializeField] private Matrix4x4[] matrices;
        [SerializeField] private Transform interactor;
        [SerializeField] private Vector3 centre;
        private MaterialPropertyBlock properties;
        private Matrix4x4[] visible;
        public int Count => matrices?.Length ?? 0;
        public int SubmittedCount { get; private set; }
        public void Configure(Mesh source, Material shared, Matrix4x4[] transforms, Vector3 chunkCentre, Transform actor)
        { mesh = source; material = shared; matrices = transforms; centre = chunkCentre; interactor = actor; }
        private void LateUpdate()
        {
            var camera = Camera.main;
            SubmittedCount = 0;
            if (camera == null || mesh == null || material == null || Count == 0 ||
                (camera.transform.position - centre).sqrMagnitude > 125 * 125) return;
            properties ??= new MaterialPropertyBlock();
            properties.SetVector("_InteractorPosition", interactor != null ? interactor.position : Vector3.one * 10000);
            properties.SetFloat("_Wind_Strength", GameSettingsStore.ReduceMotion ? 0 : .055f);
            visible ??= new Matrix4x4[matrices.Length];
            for (int i = 0; i < matrices.Length; i++)
            {
                var at = matrices[i].GetColumn(3);
                float distance = Vector3.Distance(camera.transform.position, at);
                float density = Mathf.Lerp(1, .18f, Mathf.InverseLerp(30, 125, distance));
                float seed = Mathf.Repeat(Mathf.Sin(at.x * 12.9898f + at.z * 78.233f) * 43758.5453f, 1);
                if (distance < 135 && seed <= density) visible[SubmittedCount++] = matrices[i];
            }
            if (SubmittedCount == 0) return;
            Graphics.DrawMeshInstanced(mesh, 0, material, visible, SubmittedCount, properties,
                ShadowCastingMode.Off, true, 0, null);
        }
    }
}
