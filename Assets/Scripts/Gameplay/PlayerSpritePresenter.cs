using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerSpritePresenter : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform billboardRoot;
        [SerializeField] private Transform targetCamera;
        [SerializeField, Min(0f)] private float idleBobAmount = 0.025f;
        [SerializeField, Min(0f)] private float movementBobAmount = 0.055f;

        private readonly HashSet<int> animatorParameters = new HashSet<int>();
        private Vector3 baseLocalPosition;

        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int MovingParameter = Animator.StringToHash("IsMoving");
        private static readonly int RunningParameter = Animator.StringToHash("IsRunning");

        private void Awake()
        {
            if (motor == null)
            {
                motor = GetComponentInParent<PlayerMotor>();
            }
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            if (billboardRoot == null)
            {
                billboardRoot = transform;
            }

            baseLocalPosition = billboardRoot.localPosition;
            CacheAnimatorParameters();
        }

        private void Update()
        {
            UpdateAnimator();
            UpdateProceduralPlaceholderMotion();
        }

        private void LateUpdate()
        {
            Transform cameraTransform = targetCamera != null ? targetCamera : Camera.main?.transform;
            if (cameraTransform == null || billboardRoot == null)
            {
                return;
            }

            billboardRoot.rotation = cameraTransform.rotation;
            if (spriteRenderer != null && motor != null && motor.IsMoving)
            {
                spriteRenderer.flipX = Vector3.Dot(motor.PlanarVelocity, cameraTransform.right) < -0.05f;
            }
        }

        public void Configure(PlayerMotor playerMotor, SpriteRenderer renderer, Transform visualRoot)
        {
            motor = playerMotor;
            spriteRenderer = renderer;
            billboardRoot = visualRoot;
        }

        private void CacheAnimatorParameters()
        {
            animatorParameters.Clear();
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                animatorParameters.Add(parameter.nameHash);
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null || animator.runtimeAnimatorController == null || motor == null)
            {
                return;
            }

            if (animatorParameters.Contains(SpeedParameter))
            {
                animator.SetFloat(SpeedParameter, motor.CurrentSpeed);
            }
            if (animatorParameters.Contains(MovingParameter))
            {
                animator.SetBool(MovingParameter, motor.IsMoving);
            }
            if (animatorParameters.Contains(RunningParameter))
            {
                animator.SetBool(RunningParameter, motor.IsRunning);
            }
        }

        private void UpdateProceduralPlaceholderMotion()
        {
            if (billboardRoot == null || animator != null && animator.runtimeAnimatorController != null)
            {
                return;
            }

            bool moving = motor != null && motor.IsMoving;
            float frequency = moving ? (motor.IsRunning ? 12f : 8f) : 2f;
            float amount = moving ? movementBobAmount : idleBobAmount;
            billboardRoot.localPosition = baseLocalPosition + Vector3.up * (Mathf.Sin(Time.time * frequency) * amount);
        }
    }
}
