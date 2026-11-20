using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Gameplay
{
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class CellsCameraFraming : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector3 center = new Vector3(0, 0, -4.45f);
        [SerializeField] private Vector3 playerReference = new Vector3(0, 0, -4);
        [SerializeField] private Vector2 followScale = new Vector2(.6f, .25f);
        [SerializeField] private Vector2 horizontalLimits = new Vector2(-.9f, .9f);
        [SerializeField] private Vector2 depthLimits = new Vector2(-4.8f, -4f);
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Renderer[] rearWall = System.Array.Empty<Renderer>();
        private bool[] previousRendering;
        private bool wallHidden;
        public Transform Player => player;
        public Vector3 Resolve(Vector3 position) => new Vector3(
            Mathf.Clamp(center.x + (position.x - playerReference.x) * followScale.x, horizontalLimits.x, horizontalLimits.y),
            center.y,
            Mathf.Clamp(center.z + (position.z - playerReference.z) * followScale.y, depthLimits.x, depthLimits.y));
        public void Configure(Transform target) { player = target; Refresh(); }
        public void ConfigureWallCutaway(Camera camera, Renderer[] wall)
        { RestoreWall(); viewCamera = camera; rearWall = wall ?? System.Array.Empty<Renderer>(); }
        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
            if (Application.isPlaying) Refresh();
        }
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            RestoreWall();
        }
        private void LateUpdate() { if (Application.isPlaying) Refresh(); }
        public void Refresh() { if (player != null) transform.position = Resolve(player.position); }
        private void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != viewCamera) return;
            RestoreWall();
            if (previousRendering == null || previousRendering.Length != rearWall.Length) previousRendering = new bool[rearWall.Length];
            for (int i = 0; i < rearWall.Length; i++)
                if (rearWall[i] != null) { previousRendering[i] = rearWall[i].forceRenderingOff; rearWall[i].forceRenderingOff = true; }
            wallHidden = true;
        }
        private void AfterCamera(ScriptableRenderContext context, Camera camera)
        { if (camera == viewCamera) RestoreWall(); }
        private void RestoreWall()
        {
            if (!wallHidden) return;
            for (int i = 0; i < rearWall.Length; i++) if (rearWall[i] != null) rearWall[i].forceRenderingOff = previousRendering[i];
            wallHidden = false;
        }
    }
}
