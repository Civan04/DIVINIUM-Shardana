using UnityEngine;
using DiviniumShardana.SaveSystem;

namespace DiviniumShardana.Gameplay
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
    [DisallowMultipleComponent]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(0f)] private float runSpeed = 5.4f;
        [SerializeField, Min(0f)] private float acceleration = 18f;
        [SerializeField, Min(0f)] private float deceleration = 24f;
        [SerializeField, Min(0f)] private float rotationSpeed = 14f;
        [SerializeField] private float gravity = -25f;

        [Header("References")]
        [SerializeField] private Transform movementCamera;
        [SerializeField] private bool preserveHeadingAcrossCameraChanges;

        private CharacterController characterController;
        private PlayerInputReader input;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private bool hasInputBasis;
        private Vector2 basisInputDirection;
        private Vector3 heldInputRight, heldInputForward;

        public Vector3 PlanarVelocity => planarVelocity;
        public Vector3 FacingDirection => transform.forward;
        public float CurrentSpeed => planarVelocity.magnitude;
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;
        public bool IsMoving => planarVelocity.sqrMagnitude > 0.01f;
        public bool IsRunning => CurrentSpeed > walkSpeed + 0.1f;
        public Vector3 MovementInputRight
        {
            get { if (preserveHeadingAcrossCameraChanges && hasInputBasis) return heldInputRight; GetMovementAxes(out var right, out _); return right; }
        }
        public Vector3 MovementInputForward
        {
            get { if (preserveHeadingAcrossCameraChanges && hasInputBasis) return heldInputForward; GetMovementAxes(out _, out var forward); return forward; }
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
        }

        private void Update()
        {
            SimulateMovement(input != null ? input.Move : Vector2.zero, input != null && input.SprintHeld, Time.deltaTime);
        }

        public void SetMovementCamera(Transform cameraTransform)
        {
            movementCamera = cameraTransform;
            hasInputBasis = false;
        }

        public void ConfigureCameraInputContinuity(bool enabled)
        {
            preserveHeadingAcrossCameraChanges = enabled;
            hasInputBasis = false;
        }

        public void StopMotion()
        {
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            hasInputBasis = false;
        }

        public void SimulateMovement(Vector2 moveInput, bool sprinting, float deltaTime)
        {
            if (!GameSaveSession.IsGameplayReady || characterController == null || !characterController.enabled || deltaTime <= 0f)
            {
                return;
            }

            Vector3 desiredDirection = GetCameraRelativeDirection(Vector2.ClampMagnitude(moveInput, 1f));
            float targetSpeed = desiredDirection.sqrMagnitude > 0.001f ? (sprinting ? runSpeed : walkSpeed) : 0f;
            Vector3 targetVelocity = desiredDirection * targetSpeed;
            float velocityChange = (targetSpeed > 0f ? acceleration : deceleration) * deltaTime;
            planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, velocityChange);

            if (desiredDirection.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, 1f - Mathf.Exp(-rotationSpeed * deltaTime));
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * deltaTime;
            }

            characterController.Move((planarVelocity + Vector3.up * verticalVelocity) * deltaTime);
        }

        private Vector3 GetCameraRelativeDirection(Vector2 moveInput)
        {
            GetMovementAxes(out var right, out var forward);
            if (preserveHeadingAcrossCameraChanges)
            {
                if (moveInput.sqrMagnitude < .0001f) { hasInputBasis = false; return Vector3.zero; }
                if (!hasInputBasis || Vector2.Angle(basisInputDirection, moveInput) > 15f)
                {
                    heldInputRight = right; heldInputForward = forward;
                    basisInputDirection = moveInput.normalized; hasInputBasis = true;
                }
                right = heldInputRight; forward = heldInputForward;
            }
            Vector3 direction = right * moveInput.x + forward * moveInput.y;
            return direction.sqrMagnitude > 1f ? direction.normalized : direction;
        }

        private void GetMovementAxes(out Vector3 right, out Vector3 forward)
        {
            Transform cameraTransform = movementCamera != null ? movementCamera : Camera.main?.transform;
            if (cameraTransform == null)
            {
                right = Vector3.right; forward = Vector3.forward; return;
            }

            right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.Cross(right, Vector3.up);
            }
            forward.Normalize();
        }
    }
}
