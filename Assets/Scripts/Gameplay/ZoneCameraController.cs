using System.Collections.Generic;
using DiviniumShardana.Settings;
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

        [Header("Camera Shake")]
        [SerializeField, Min(0.01f)] private float defaultShakeDuration =
            0.14f;
        [SerializeField, Min(0f)] private float defaultShakeAmplitude =
            0.1f;
        [SerializeField, Min(1f)] private float defaultShakeFrequency = 28f;

        private readonly List<CameraZone> activeZones = new List<CameraZone>();
        private Camera controlledCamera;
        private Vector3 lastShakeOffset;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeAmplitude;
        private float shakeFrequency;
        private float shakeSeed;

        public CameraProfile ActiveProfile => GetActiveProfile();
        public Transform Target => target;

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            shakeSeed = Mathf.Abs(GetInstanceID() * 0.0137f);
        }

        private void OnDisable()
        {
            RemoveShakeOffset();
            shakeRemaining = 0f;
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

        public static bool RequestMainCameraShake(
            float amplitude,
            float duration,
            float frequency = 28f)
        {
            ZoneCameraController controller = Camera.main != null
                ? Camera.main.GetComponent<ZoneCameraController>()
                : null;
            if (controller == null)
            {
                controller = FindFirstObjectByType<ZoneCameraController>();
            }
            if (controller == null)
            {
                return false;
            }

            controller.RequestShake(amplitude, duration, frequency);
            return true;
        }

        public void RequestShake()
        {
            RequestShake(
                defaultShakeAmplitude,
                defaultShakeDuration,
                defaultShakeFrequency);
        }

        public void RequestShake(
            float amplitude,
            float duration,
            float frequency = 28f)
        {
            if (amplitude <= 0f || duration <= 0f ||
                GameSettingsStore.CameraShakeIntensity <= 0f)
            {
                return;
            }

            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeDuration = Mathf.Max(duration, 0.01f);
            shakeRemaining = Mathf.Max(shakeRemaining, shakeDuration);
            shakeFrequency = Mathf.Max(1f, frequency);
        }

        public void RefreshActiveZones(PlayerMotor player = null)
        {
            PlayerMotor resolvedPlayer = player;
            if (resolvedPlayer == null && target != null)
            {
                resolvedPlayer = target.GetComponent<PlayerMotor>();
            }
            if (resolvedPlayer == null)
            {
                resolvedPlayer = FindFirstObjectByType<PlayerMotor>();
            }

            activeZones.Clear();
            CameraZone[] zones = FindObjectsByType<CameraZone>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < zones.Length; i++)
            {
                CameraZone zone = zones[i];
                if (zone != null && zone.CameraController == this)
                {
                    zone.SynchronizePlayerState(resolvedPlayer);
                }
            }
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
            RemoveShakeOffset();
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

            ApplyShake(deltaTime, immediate);
        }

        private void ApplyShake(float deltaTime, bool immediate)
        {
            if (immediate || shakeRemaining <= 0f)
            {
                shakeRemaining = 0f;
                shakeAmplitude = 0f;
                return;
            }

            shakeRemaining = Mathf.Max(0f, shakeRemaining - deltaTime);
            float intensity = GameSettingsStore.CameraShakeIntensity;
            if (intensity <= 0f)
            {
                shakeRemaining = 0f;
                shakeAmplitude = 0f;
                return;
            }

            float falloff = Mathf.Clamp01(
                shakeRemaining / Mathf.Max(0.01f, shakeDuration));
            float sample = Time.unscaledTime * shakeFrequency;
            float horizontal = Mathf.PerlinNoise(
                    shakeSeed,
                    sample) * 2f - 1f;
            float vertical = Mathf.PerlinNoise(
                    shakeSeed + 37.19f,
                    sample) * 2f - 1f;
            lastShakeOffset = (transform.right * horizontal +
                    transform.up * vertical) *
                shakeAmplitude * intensity * falloff;
            transform.position += lastShakeOffset;

            if (shakeRemaining <= 0f)
            {
                shakeAmplitude = 0f;
            }
        }

        private void RemoveShakeOffset()
        {
            if (lastShakeOffset == Vector3.zero)
            {
                return;
            }

            transform.position -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;
        }
    }
}
