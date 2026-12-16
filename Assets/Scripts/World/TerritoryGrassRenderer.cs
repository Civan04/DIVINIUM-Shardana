using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.World
{
    // Shared source meshes avoid baking thousands of copies into scene assets.
    [DefaultExecutionOrder(500)]
    public sealed class TerritoryGrassRenderer : MonoBehaviour
    {
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material material;
        [SerializeField] private Matrix4x4[] matrices;
        [SerializeField] private Transform interactor;
        [SerializeField] private Vector3 centre;
        private MaterialPropertyBlock properties;
        private Matrix4x4[] visible;
        private Vector3[] positions;
        private float[] seeds;
        private Bounds bounds;
        public int Count => matrices?.Length ?? 0;
        public int SubmittedCount { get; private set; }
        public void Configure(Mesh source, Material shared, Matrix4x4[] transforms, Vector3 chunkCentre, Transform actor)
        { mesh = source; material = shared; matrices = transforms; centre = chunkCentre; interactor = actor; visible = null; }
        private void LateUpdate()
        {
            SubmittedCount = 0;
            if (mesh == null || material == null || Count == 0) return;
            if (visible == null)
            {
                visible = new Matrix4x4[matrices.Length]; positions = new Vector3[matrices.Length]; seeds = new float[matrices.Length];
                for(int i=0;i<matrices.Length;i++)
                {
                    positions[i]=matrices[i].GetColumn(3);
                    seeds[i]=Mathf.Repeat(Mathf.Sin(positions[i].x*12.9898f+positions[i].z*78.233f)*43758.5453f,1);
                    var box=TerritoryRenderViews.TransformBounds(mesh.bounds,matrices[i]);
                    if(i==0)bounds=box;else bounds.Encapsulate(box);
                }
            }
            properties ??= new MaterialPropertyBlock();
            properties.SetVector("_InteractorPosition", interactor != null ? interactor.position : Vector3.one * 10000);
            for(int v=0;v<TerritoryRenderViews.Count;v++)
            {
                var view=TerritoryRenderViews.Get(v);var camera=view.camera;
                if(camera.orthographic||bounds.SqrDistance(camera.transform.position)>110*110||!TerritoryRenderViews.Visible(view,bounds,gameObject.layer,1))continue;
                int count=0;
                for (int i = 0; i < matrices.Length; i++)
                {
                    float distance=Vector3.Distance(camera.transform.position,positions[i]);
                    float density=Mathf.Lerp(1,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,110,distance)));
                    if(distance<110&&seeds[i]<=density)visible[count++]=matrices[i];
                }
                if(count==0)continue;SubmittedCount+=count;
                float nearest=Mathf.Sqrt(bounds.SqrDistance(camera.transform.position));
                properties.SetFloat("_Wind_Strength",nearest>55||GameSettingsStore.ReduceMotion||Time.timeScale==0?0:.055f);
                var detail = TerritoryMeshLods.Get(mesh, nearest < 22 ? 0 : nearest < 50 ? 1 : nearest < 80 ? 2 : 3);
                Graphics.DrawMeshInstanced(detail, 0, material, visible, count, properties,
                    ShadowCastingMode.Off, true, TerritoryRenderViews.WorldDetailLayer, null, LightProbeUsage.Off);
                break;
            }
        }
    }
}
