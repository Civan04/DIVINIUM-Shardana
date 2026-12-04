using System.Collections.Generic;
using DiviniumShardana.Settings;
using DiviniumShardana.Party;
using DiviniumShardana.Mapping;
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

        [Header("Stable Zone Framing")]
        [SerializeField, Min(0f)] private float zoneSwitchDelay;
        [SerializeField, Min(0f)] private float maximumAngularSpeed;
        [SerializeField, Min(0f)] private float obstructionReleaseDelay;
        private CameraProfile settledProfile, pendingProfile;
        private float pendingSince;
        private float lastObstructionTime = float.NegativeInfinity;
        private float lastObstructionDistance;
        [SerializeField, Min(0f)] private float closeFramingDistance;
        [SerializeField, Range(20f, 90f)] private float closeFramingMaximumFieldOfView = 80f;

        [Header("Occlusion Avoidance")]
        [SerializeField] private bool avoidObstructions = true;
        [SerializeField] private bool includeCameraVolumes;
        [SerializeField] private LayerMask obstructionLayers =
            Physics.DefaultRaycastLayers;
        [SerializeField, Min(0.01f)] private float obstructionProbeRadius =
            0.32f;
        [SerializeField, Min(0f)] private float obstructionPadding = 0.16f;
        [SerializeField, Min(0.05f)] private float minimumCameraDistance =
            0.45f;
        [SerializeField, Min(0.01f)] private float obstructionSharpness =
            32f;
        [SerializeField, Min(0.01f)] private float recoverySharpness = 5f;

        [Header("Camera Shake")]
        [SerializeField, Min(0.01f)] private float defaultShakeDuration =
            0.14f;
        [SerializeField, Min(0f)] private float defaultShakeAmplitude =
            0.1f;
        [SerializeField, Min(1f)] private float defaultShakeFrequency = 28f;

        private readonly List<CameraZone> activeZones = new List<CameraZone>();
        private readonly RaycastHit[] obstructionHits = new RaycastHit[32];
        private Camera controlledCamera;
        private bool usesCutawayProjection;
        private bool isViewObstructed;
        private bool recoveringFromObstruction;
        private float currentCameraDistance;
        private Vector3 lastLookPosition;
        private Vector3 lastUnobstructedPosition;
        private Vector3 lastResolvedPosition;
        private Vector3 lastShakeOffset;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeAmplitude;
        private float shakeFrequency;
        private float shakeSeed;
        private OpenZoneCameraOrbit orbitController;

        public CameraProfile ActiveProfile => GetActiveProfile();
        public Transform Target => target;
        public bool AvoidObstructions => avoidObstructions;
        public bool IsViewObstructed => isViewObstructed;
        public float CurrentCameraDistance => currentCameraDistance;
        public float EffectiveObstructionProbeRadius =>
            ResolveEffectiveProbeRadius();
        public Vector3 UnobstructedPosition => lastUnobstructedPosition;
        public Vector3 ResolvedPosition => lastResolvedPosition;

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            shakeSeed = Mathf.Abs(GetInstanceID() * 0.0137f);
        }

        private void OnDisable()
        {
            if (controlledCamera != null && usesCutawayProjection) controlledCamera.ResetProjectionMatrix();
            usesCutawayProjection = false;
            RemoveShakeOffset();
            shakeRemaining = 0f;
            isViewObstructed = false;
            recoveringFromObstruction = false;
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
            settledProfile = pendingProfile = null;
        }

        public void ConfigureStability(float switchDelay, float angularSpeed, float releaseDelay)
        {
            zoneSwitchDelay = Mathf.Max(0f, switchDelay);
            maximumAngularSpeed = Mathf.Max(0f, angularSpeed);
            obstructionReleaseDelay = Mathf.Max(0f, releaseDelay);
            settledProfile = pendingProfile = null;
        }

        public void ConfigureCloseFraming(float distance, float maximumFieldOfView = 80f)
        {
            closeFramingDistance = Mathf.Max(0f, distance);
            closeFramingMaximumFieldOfView = Mathf.Clamp(maximumFieldOfView, 20f, 90f);
        }

        public void ConfigureCameraVolumes(bool enabled) => includeCameraVolumes = enabled;

        public void ConfigureOcclusionAvoidance(
            bool enabled,
            LayerMask collisionLayers,
            float probeRadius = 0.32f,
            float surfacePadding = 0.16f,
            float minimumDistance = 0.45f,
            float enterSharpness = 32f,
            float exitSharpness = 5f)
        {
            avoidObstructions = enabled;
            obstructionLayers = collisionLayers;
            obstructionProbeRadius = Mathf.Max(0.01f, probeRadius);
            obstructionPadding = Mathf.Max(0f, surfacePadding);
            minimumCameraDistance = Mathf.Max(0.05f, minimumDistance);
            obstructionSharpness = Mathf.Max(0.01f, enterSharpness);
            recoverySharpness = Mathf.Max(0.01f, exitSharpness);
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        internal void SetOrbitController(OpenZoneCameraOrbit controller) => orbitController = controller;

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
            settledProfile = pendingProfile = null;
            lastObstructionTime = float.NegativeInfinity;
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
            CameraProfile candidate = selected != null ? selected.Profile : defaultProfile;
            if (zoneSwitchDelay <= 0f || settledProfile == null)
            {
                settledProfile = candidate;
                pendingProfile = null;
                return candidate;
            }
            if (candidate == settledProfile) pendingProfile = null;
            else if (candidate != pendingProfile) { pendingProfile = candidate; pendingSince = Time.unscaledTime; }
            else if (Time.unscaledTime - pendingSince >= zoneSwitchDelay) { settledProfile = candidate; pendingProfile = null; }
            return settledProfile;
        }

        private void ApplyCamera(float deltaTime, bool immediate)
        {
            RemoveShakeOffset();
            CameraProfile profile = GetActiveProfile();
            if (target == null || profile == null)
            {
                return;
            }
            controlledCamera ??= GetComponent<Camera>();
            if (usesCutawayProjection) { controlledCamera.ResetProjectionMatrix(); usesCutawayProjection = false; }
            bool cutaway = profile.NearPlaneCutawayMargin > 0f;

            Vector3 worldOffset = orbitController != null ? orbitController.ResolveOffset(profile) : profile.WorldOffset;
            Vector3 desiredPosition = target.position + worldOffset;
            Vector3 lookPosition = target.position + profile.LookOffset;
            Quaternion stableRotation = transform.rotation;
            if (maximumAngularSpeed > 0f)
            {
                Quaternion bearing = Quaternion.LookRotation(profile.LookOffset - worldOffset, Vector3.up);
                Quaternion rotationTarget = bearing;
                if (!immediate && closeFramingDistance > 0f && avoidObstructions &&
                    Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y,bearing.eulerAngles.y)) > 179f)
                {
                    float distance = Vector3.Distance(desiredPosition,lookPosition);
                    float positive = HalfTurnClearance(lookPosition,bearing,distance,1f);
                    float negative = HalfTurnClearance(lookPosition,bearing,distance,-1f);
                    float sign = positive >= negative ? 1f : -1f;
                    rotationTarget = Quaternion.AngleAxis(sign*90f,Vector3.up)*transform.rotation;
                }
                stableRotation = immediate ? bearing : Quaternion.RotateTowards(transform.rotation, rotationTarget,
                    maximumAngularSpeed * Mathf.Min(deltaTime, .05f));
                // Follow position, not the character's facing; blend the rig and its bearing together.
                desiredPosition = lookPosition - stableRotation * Vector3.forward * Vector3.Distance(desiredPosition, lookPosition);
            }
            Vector3 resolvedPosition;
            if (cutaway)
            {
                // A cramped authored interior can clip the rear wall optically without changing its mesh or collision.
                SetObstructionState(false); lastObstructionTime = float.NegativeInfinity;
                lastLookPosition = lookPosition; lastUnobstructedPosition = lastResolvedPosition = desiredPosition;
                currentCameraDistance = Vector3.Distance(lookPosition, desiredPosition);
                resolvedPosition = desiredPosition;
            }
            else resolvedPosition = ResolveCameraPosition(lookPosition,desiredPosition);
            Quaternion desiredRotation = Quaternion.LookRotation(
                lookPosition - resolvedPosition,
                Vector3.up);
            float positionSharpness = ResolvePositionSharpness(profile);
            float positionT = immediate
                ? 1f
                : 1f - Mathf.Exp(-positionSharpness * deltaTime);
            float rotationT = immediate ? 1f : 1f - Mathf.Exp(-profile.RotationSharpness * deltaTime);

            Vector3 smoothedPosition = Vector3.Lerp(
                transform.position,
                resolvedPosition,
                positionT);
            if (closeFramingDistance > 0f)
            {
                // Distance may ease, but lateral follow lag must not push the sprite out of a tight fixed-bearing view.
                if (maximumAngularSpeed > 0f)
                {
                    Vector3 backward = -(stableRotation * Vector3.forward);
                    float distance = cutaway ? Vector3.Distance(desiredPosition,lookPosition) :
                        Mathf.Max(minimumCameraDistance, Vector3.Dot(smoothedPosition - lookPosition, backward));
                    smoothedPosition = lookPosition + backward * distance;
                }
                Vector3 delta = smoothedPosition - lookPosition;
                if (!cutaway && avoidObstructions && delta.sqrMagnitude > .0001f &&
                    TryGetClosestObstruction(lookPosition, delta.normalized, delta.magnitude, out var hit))
                {
                    float safe = Mathf.Clamp(hit.distance - obstructionPadding, minimumCameraDistance, delta.magnitude);
                    smoothedPosition = lookPosition + delta.normalized * safe;
                    SetObstructionState(true); lastObstructionTime = Time.unscaledTime; lastObstructionDistance = safe;
                }
                currentCameraDistance = Vector3.Distance(lookPosition, smoothedPosition);
                lastResolvedPosition = smoothedPosition;
            }
            transform.position = smoothedPosition;
            transform.rotation = maximumAngularSpeed > 0f ? stableRotation : Quaternion.Slerp(transform.rotation, desiredRotation, rotationT);
            if (controlledCamera != null)
            {
                float targetFov = profile.FieldOfView;
                if (closeFramingDistance > 0f && currentCameraDistance < closeFramingDistance)
                    targetFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(profile.FieldOfView * .5f * Mathf.Deg2Rad) *
                        closeFramingDistance / Mathf.Max(.01f, currentCameraDistance)) * Mathf.Rad2Deg,
                        profile.FieldOfView, Mathf.Max(profile.FieldOfView, closeFramingMaximumFieldOfView));
                float framingT = immediate ? 1f : 1f - Mathf.Exp(-(targetFov > controlledCamera.fieldOfView ? obstructionSharpness : recoverySharpness) * deltaTime);
                controlledCamera.fieldOfView = Mathf.Lerp(controlledCamera.fieldOfView, targetFov, closeFramingDistance > 0f ? framingT : positionT);
            }

            if (immediate)
            {
                recoveringFromObstruction = false;
            }
            else if (!isViewObstructed &&
                recoveringFromObstruction &&
                Vector3.SqrMagnitude(
                    transform.position - desiredPosition) < 0.0025f)
            {
                recoveringFromObstruction = false;
            }

            ApplyShake(deltaTime, immediate);
            if (cutaway)
            {
                Vector3 normal = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                float margin = profile.NearPlaneCutawayMargin;
                Vector3 backward = transform.position-lookPosition;
                if (TryGetClosestObstruction(lookPosition,backward.normalized,backward.magnitude,out var rearWall))
                {
                    float clearance = -Vector3.Dot(rearWall.point-target.position,normal);
                    margin = Mathf.Min(margin,Mathf.Max(.05f,clearance-.05f));
                }
                Vector3 point = target.position - normal * margin;
                // Keep the lower view ray above the floor where it enters the optical cutaway.
                float horizontalDistance = Vector3.Dot(point-transform.position,normal);
                float floorAngle = Mathf.Atan2(transform.position.y-target.position.y,horizontalDistance)*Mathf.Rad2Deg;
                float downwardPitch = -Mathf.Asin(Mathf.Clamp(transform.forward.y,-1f,1f))*Mathf.Rad2Deg;
                float floorSafeFov = Mathf.Clamp(2f*(floorAngle-downwardPitch)-.5f,20f,profile.FieldOfView);
                controlledCamera.fieldOfView = Mathf.Min(controlledCamera.fieldOfView,floorSafeFov);
                Vector4 worldPlane = new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,point));
                Vector4 cameraPlane = controlledCamera.cameraToWorldMatrix.transpose * worldPlane;
                controlledCamera.projectionMatrix = controlledCamera.CalculateObliqueMatrix(cameraPlane);
                usesCutawayProjection = true;
            }
        }

        private Vector3 ResolveCameraPosition(
            Vector3 lookPosition,
            Vector3 desiredPosition)
        {
            lastLookPosition = lookPosition;
            lastUnobstructedPosition = desiredPosition;
            Vector3 offset = desiredPosition - lookPosition;
            float desiredDistance = offset.magnitude;
            if (!avoidObstructions ||
                obstructionLayers.value == 0 ||
                desiredDistance <= 0.001f)
            {
                SetObstructionState(false);
                currentCameraDistance = desiredDistance;
                lastResolvedPosition = desiredPosition;
                return desiredPosition;
            }

            Vector3 direction = offset / desiredDistance;
            if (!TryGetClosestObstruction(
                    lookPosition,
                    direction,
                    desiredDistance,
                    out RaycastHit closestHit))
            {
                if (obstructionReleaseDelay > 0f && Time.unscaledTime - lastObstructionTime < obstructionReleaseDelay)
                {
                    SetObstructionState(true);
                    currentCameraDistance = Mathf.Min(lastObstructionDistance, desiredDistance);
                    lastResolvedPosition = lookPosition + direction * currentCameraDistance;
                    return lastResolvedPosition;
                }
                SetObstructionState(false);
                currentCameraDistance = desiredDistance;
                lastResolvedPosition = desiredPosition;
                return desiredPosition;
            }

            SetObstructionState(true);
            float safeDistance = Mathf.Clamp(
                closestHit.distance - obstructionPadding,
                minimumCameraDistance,
                desiredDistance);
            currentCameraDistance = safeDistance;
            lastObstructionTime = Time.unscaledTime;
            lastObstructionDistance = safeDistance;
            lastResolvedPosition = lookPosition + direction * safeDistance;
            return lastResolvedPosition;
        }

        private float HalfTurnClearance(Vector3 look,Quaternion destination,float distance,float sign)
        {
            float clearance=distance;
            for(int sample=1;sample<=5;sample++)
            {
                float t=sample/6f;
                Quaternion rotation=Quaternion.Euler(Mathf.LerpAngle(transform.eulerAngles.x,destination.eulerAngles.x,t),
                    transform.eulerAngles.y+sign*180f*t,0);
                Vector3 direction=-(rotation*Vector3.forward);
                if(TryGetClosestObstruction(look,direction,distance,out var hit))
                    clearance=Mathf.Min(clearance,Mathf.Max(0,hit.distance-obstructionPadding));
            }
            return clearance;
        }

        private bool TryGetClosestObstruction(
            Vector3 origin,
            Vector3 direction,
            float maximumDistance,
            out RaycastHit closestHit)
        {
            int count = Physics.SphereCastNonAlloc(
                origin,
                ResolveEffectiveProbeRadius(),
                direction,
                obstructionHits,
                maximumDistance,
                obstructionLayers,
                includeCameraVolumes ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore);
            float closestDistance = float.PositiveInfinity;
            int closestIndex = -1;
            for (int i = 0; i < count; i++)
            {
                Collider collider = obstructionHits[i].collider;
                if (collider == null || IsIgnoredObstruction(collider.transform))
                {
                    continue;
                }
                if (collider.isTrigger && (!includeCameraVolumes ||
                    !collider.TryGetComponent<CameraOcclusionVolume>(out _)))
                    continue;

                float distance = obstructionHits[i].distance;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex = i;
                }
            }

            closestHit = closestIndex >= 0
                ? obstructionHits[closestIndex]
                : default;
            return closestIndex >= 0;
        }

        private float ResolveEffectiveProbeRadius()
        {
            if (controlledCamera == null)
            {
                controlledCamera = GetComponent<Camera>();
            }
            if (controlledCamera == null)
            {
                return obstructionProbeRadius;
            }

            float halfHeight = Mathf.Tan(
                    controlledCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) *
                controlledCamera.nearClipPlane;
            float halfWidth = halfHeight * controlledCamera.aspect;
            float nearPlaneRadius = Mathf.Sqrt(
                halfWidth * halfWidth + halfHeight * halfHeight);
            return Mathf.Max(obstructionProbeRadius, nearPlaneRadius);
        }

        private bool IsIgnoredObstruction(Transform candidate)
        {
            if (candidate == null)
            {
                return true;
            }
            if (target != null &&
                (candidate == target || candidate.IsChildOf(target)))
            {
                return true;
            }
            if (candidate.GetComponentInParent<CompanionFollower>() != null)
            {
                return true;
            }
            // Sprite NPCs remain solid for movement, but are not architectural occluders.
            if (candidate.GetComponentInParent<NpcMapMarker>() != null)
            {
                return true;
            }
            return candidate == transform || candidate.IsChildOf(transform);
        }

        private void SetObstructionState(bool obstructed)
        {
            if (isViewObstructed && !obstructed)
            {
                recoveringFromObstruction = true;
            }
            if (obstructed)
            {
                recoveringFromObstruction = false;
            }
            isViewObstructed = obstructed;
        }

        private float ResolvePositionSharpness(CameraProfile profile)
        {
            if (isViewObstructed)
            {
                return Mathf.Max(
                    profile.PositionSharpness,
                    obstructionSharpness);
            }
            return recoveringFromObstruction
                ? recoverySharpness
                : profile.PositionSharpness;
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

        private void OnValidate()
        {
            obstructionProbeRadius = Mathf.Max(
                0.01f,
                obstructionProbeRadius);
            obstructionPadding = Mathf.Max(0f, obstructionPadding);
            minimumCameraDistance = Mathf.Max(
                0.05f,
                minimumCameraDistance);
            obstructionSharpness = Mathf.Max(0.01f, obstructionSharpness);
            recoverySharpness = Mathf.Max(0.01f, recoverySharpness);
            defaultShakeDuration = Mathf.Max(0.01f, defaultShakeDuration);
            defaultShakeAmplitude = Mathf.Max(0f, defaultShakeAmplitude);
            defaultShakeFrequency = Mathf.Max(1f, defaultShakeFrequency);
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !avoidObstructions)
            {
                return;
            }

            Gizmos.color = isViewObstructed ? Color.red : Color.green;
            Gizmos.DrawLine(lastLookPosition, lastUnobstructedPosition);
            Gizmos.DrawWireSphere(
                lastResolvedPosition,
                ResolveEffectiveProbeRadius());
        }
    }
}
