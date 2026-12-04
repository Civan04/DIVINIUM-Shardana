using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [CreateAssetMenu(menuName = "DIVINIUM/Camera Profile", fileName = "CameraProfile")]
    public sealed class CameraProfile : ScriptableObject
    {
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 5.5f, -8.5f);
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.1f, 0f);
        [SerializeField, Range(20f, 90f)] private float fieldOfView = 52f;
        [SerializeField, Min(0.01f)] private float positionSharpness = 8f;
        [SerializeField, Min(0.01f)] private float rotationSharpness = 10f;
        [SerializeField, Min(0f)] private float nearPlaneCutawayMargin;

        public Vector3 WorldOffset => worldOffset;
        public Vector3 LookOffset => lookOffset;
        public float FieldOfView => fieldOfView;
        public float PositionSharpness => positionSharpness;
        public float RotationSharpness => rotationSharpness;
        public float NearPlaneCutawayMargin => nearPlaneCutawayMargin;

        public void ConfigureNearPlaneCutaway(float visibleRearMargin) => nearPlaneCutawayMargin = Mathf.Max(0f, visibleRearMargin);

        public void Configure(Vector3 positionOffset, Vector3 targetLookOffset, float fov, float positionResponse = 8f, float rotationResponse = 10f)
        {
            worldOffset = positionOffset;
            lookOffset = targetLookOffset;
            fieldOfView = Mathf.Clamp(fov, 20f, 90f);
            positionSharpness = Mathf.Max(0.01f, positionResponse);
            rotationSharpness = Mathf.Max(0.01f, rotationResponse);
        }
    }
}
