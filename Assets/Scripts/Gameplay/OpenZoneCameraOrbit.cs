using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(ZoneCameraController))]
    public sealed class OpenZoneCameraOrbit : MonoBehaviour
    {
        [SerializeField] private CameraProfile freeProfile;
        [SerializeField] private InputActionAsset controls;
        [SerializeField, Min(.01f)] private float mouseSensitivity = .14f;
        [SerializeField, Min(1f)] private float stickDegreesPerSecond = 125f;
        [SerializeField] private Vector2 pitchLimits = new Vector2(14f, 48f);
        private ZoneCameraController rig;
        private InputAction look, drag, recenter;
        private float yaw, pitch, distance;
        private bool initialized, ownsLook, ownsDrag, ownsRecenter;

        public float Yaw => yaw;
        public float Pitch => pitch;
        public CameraProfile FreeProfile => freeProfile;
        public bool CanOrbit => rig != null && rig.isActiveAndEnabled && rig.ActiveProfile == freeProfile &&
            PlayerInputReader.CanReadGameplayInput && !GameSaveSession.IsRestoring &&
            !DialogueController.IsDialogueActive && !CombatController.IsCombatActive;

        public void Configure(CameraProfile profile, InputActionAsset input)
        {
            ReleaseActions();freeProfile = profile;controls = input;initialized = false;
            if (isActiveAndEnabled) { rig = GetComponent<ZoneCameraController>();rig.SetOrbitController(this);Bind(); }
        }

        private void OnEnable()
        {
            rig = GetComponent<ZoneCameraController>();rig.SetOrbitController(this);Bind();
        }
        private void OnDisable()
        {
            if (rig != null) rig.SetOrbitController(null);
            ReleaseActions();
        }
        private void Bind()
        {
            look = controls?.FindAction("Player/CameraLook");
            drag = controls?.FindAction("Player/CameraDrag");
            recenter = controls?.FindAction("Player/CameraRecenter");
            ownsLook = look != null && !look.enabled;ownsDrag = drag != null && !drag.enabled;
            ownsRecenter = recenter != null && !recenter.enabled;
            if (ownsLook) look.Enable();if (ownsDrag) drag.Enable();if (ownsRecenter) recenter.Enable();
        }
        private void ReleaseActions()
        {
            if (ownsLook) look?.Disable();if (ownsDrag) drag?.Disable();if (ownsRecenter) recenter?.Disable();
            ownsLook = ownsDrag = ownsRecenter = false;look = drag = recenter = null;
        }
        private void Update()
        {
            if (!CanOrbit) return;
            if (recenter != null && recenter.WasPressedThisFrame()) Recenter();
            if (look == null) return;
            bool mouse = look.activeControl?.device is Mouse;
            if (mouse && (drag == null || !drag.IsPressed())) return;
            Rotate(look.ReadValue<Vector2>(), mouse, Time.unscaledDeltaTime);
        }
        public void Rotate(Vector2 input, bool mouseDelta, float deltaTime)
        {
            Initialize();if (!initialized || !CanOrbit || !float.IsFinite(input.x) || !float.IsFinite(input.y)) return;
            float amount = mouseDelta ? mouseSensitivity : stickDegreesPerSecond * Mathf.Clamp(deltaTime, 0f, .05f);
            yaw = Mathf.Repeat(yaw + input.x * amount, 360f);
            pitch = Mathf.Clamp(pitch - input.y * amount, pitchLimits.x, pitchLimits.y);
        }
        public void Recenter()
        {
            Initialize();if (!initialized || !CanOrbit || rig.Target == null) return;
            yaw = rig.Target.eulerAngles.y;pitch = DefaultPitch();
        }
        public void ResetOrientation(float heading)
        {
            if (!float.IsFinite(heading)) return;
            Initialize(); if (!initialized) return;
            yaw = Mathf.Repeat(heading, 360f); pitch = DefaultPitch();
        }
        internal Vector3 ResolveOffset(CameraProfile profile)
        {
            if (profile != freeProfile || !isActiveAndEnabled) return profile.WorldOffset;
            Initialize();
            return initialized ? profile.LookOffset + Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * distance : profile.WorldOffset;
        }
        private float DefaultPitch()
        {
            Vector3 delta = freeProfile.WorldOffset - freeProfile.LookOffset;
            return Mathf.Clamp(Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg, pitchLimits.x, pitchLimits.y);
        }
        private void Initialize()
        {
            if (initialized || freeProfile == null) return;
            Vector3 delta = freeProfile.WorldOffset - freeProfile.LookOffset;
            distance = Mathf.Max(.5f, delta.magnitude);
            yaw = Quaternion.LookRotation(-delta, Vector3.up).eulerAngles.y;pitch = DefaultPitch();initialized = true;
        }
    }
}
