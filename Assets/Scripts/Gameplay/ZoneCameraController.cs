using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class ZoneCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private CameraProfile defaultProfile;
        [SerializeField] private bool snapOnStart = true;

        private readonly List<CameraZone> activeZones = new List<CameraZone>();
        private Camera controlledCamera;

        public CameraProfile ActiveProfile => GetActiveProfile();
        public Transform Target => target;

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
        }

        private void Start()
        {
            if (target == null)
            {
                PlayerMotor player = FindFirstObjectByType<PlayerMotor>();
                target = player != null ? player.transform : null;
            }

            if (snapOnStart)
            {
                ApplyCamera(1f, true);
            }
        }

        private void LateUpdate()
        {
            ApplyCamera(Time.unscaledDeltaTime, false);
        }

        public void Configure(Transform followTarget, CameraProfile fallbackProfile, bool snapImmediately = true)
        {
            target = followTarget;
            defaultProfile = fallbackProfile;
            snapOnStart = snapImmediately;
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        public void EnterZone(CameraZone zone)
        {
            if (zone != null && zone.Profile != null)
            {
                activeZones.Remove(zone);
                activeZones.Add(zone);
            }
        }

        public void ExitZone(CameraZone zone)
        {
            activeZones.Remove(zone);
        }

        public void SnapToActiveProfile()
        {
            ApplyCamera(1f, true);
        }

        private CameraProfile GetActiveProfile()
        {
            CameraZone selected = null;
            for (int i = activeZones.Count - 1; i >= 0; i--)
            {
                CameraZone zone = activeZones[i];
                if (zone == null || !zone.isActiveAndEnabled || zone.Profile == null)
                {
                    activeZones.RemoveAt(i);
                    continue;
                }

                if (selected == null || zone.Priority > selected.Priority)
                {
                    selected = zone;
                }
            }
            return selected != null ? selected.Profile : defaultProfile;
        }

        private void ApplyCamera(float deltaTime, bool immediate)
        {
            CameraProfile profile = GetActiveProfile();
            if (target == null || profile == null)
            {
                return;
            }

            Vector3 desiredPosition = target.position + profile.WorldOffset;
            Vector3 lookPosition = target.position + profile.LookOffset;
            Quaternion desiredRotation = Quaternion.LookRotation(lookPosition - desiredPosition, Vector3.up);
            float positionT = immediate ? 1f : 1f - Mathf.Exp(-profile.PositionSharpness * deltaTime);
            float rotationT = immediate ? 1f : 1f - Mathf.Exp(-profile.RotationSharpness * deltaTime);

            transform.position = Vector3.Lerp(transform.position, desiredPosition, positionT);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationT);
            if (controlledCamera != null)
            {
                controlledCamera.fieldOfView = Mathf.Lerp(controlledCamera.fieldOfView, profile.FieldOfView, positionT);
            }
        }
    }
}
