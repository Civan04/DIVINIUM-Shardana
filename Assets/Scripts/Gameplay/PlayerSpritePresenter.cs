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
        [SerializeField] private PlayerSpriteAnimationProfile animationProfile;
        [SerializeField, Min(0f)] private float idleBobAmount = 0.025f;
        [SerializeField, Min(0f)] private float movementBobAmount = 0.055f;

        private readonly HashSet<int> animatorParameters = new HashSet<int>();
        private Vector3 baseLocalPosition;
        private Vector3 facingDirection;
        private float animationCycle;
        private PlayerSpritePose activePose;
        private float poseTimeRemaining;
        private Vector3 poseFacing;

        public PlayerSpriteAnimationProfile AnimationProfile => animationProfile;
        public PlayerSpritePose ActivePose => activePose;

        public bool PlayPose(PlayerSpritePose pose, float duration, Vector3 worldFacing)
        {
            if (animationProfile == null || pose == PlayerSpritePose.None || duration <= 0f)
            {
                ClearPose();
                return false;
            }
            activePose = pose;
            poseTimeRemaining = duration;
            poseFacing = Vector3.ProjectOnPlane(worldFacing, Vector3.up);
            if (poseFacing.sqrMagnitude < 0.001f)
            {
                poseFacing = motor != null ? motor.FacingDirection : facingDirection;
            }
            return true;
        }

        public void ClearPose()
        {
            activePose = PlayerSpritePose.None;
            poseTimeRemaining = 0f;
        }

        public static void PlayInteractionPose(GameObject interactor, PlayerSpritePose pose, Vector3 targetPosition)
        {
            if (interactor == null)
            {
                return;
            }
            interactor.GetComponentInChildren<PlayerSpritePresenter>()?.PlayPose(
                pose, 0.65f, targetPosition - interactor.transform.position);
        }

        private void OnDisable()
        {
            ClearPose();
        }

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
            facingDirection = motor != null ? motor.FacingDirection : Vector3.forward;
            CacheAnimatorParameters();
        }

        private void Update()
        {
            if (animationProfile != null)
            {
                return;
            }
            UpdateAnimator();
            UpdateProceduralPlaceholderMotion();
        }

        private void LateUpdate()
        {
            Transform cameraTransform = targetCamera != null ? targetCamera : Camera.main?.transform;
            if (billboardRoot == null)
            {
                return;
            }

            if (cameraTransform != null)
            {
                billboardRoot.rotation = cameraTransform.rotation;
            }
            if (animationProfile != null)
            {
                UpdateDirectionalSprite(cameraTransform, Time.deltaTime);
            }
            else if (cameraTransform != null && spriteRenderer != null && motor != null && motor.IsMoving)
            {
                spriteRenderer.flipX = Vector3.Dot(motor.PlanarVelocity, cameraTransform.right) < -0.05f;
            }
        }

        private void UpdateDirectionalSprite(Transform cameraTransform, float deltaTime)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            bool moving = motor != null && motor.IsMoving;
            bool running = moving && motor.IsRunning;
            if (activePose != PlayerSpritePose.None)
            {
                if (moving || poseTimeRemaining <= 0f)
                {
                    ClearPose();
                }
                else
                {
                    PlayerSpriteDirection poseDirection = ResolveDirection(poseFacing,
                        cameraTransform != null ? cameraTransform.rotation : Quaternion.identity);
                    Sprite poseSprite = animationProfile.SamplePose(poseDirection, activePose);
                    if (poseSprite != null)
                    {
                        spriteRenderer.sprite = poseSprite;
                        spriteRenderer.flipX = false;
                        billboardRoot.localPosition = baseLocalPosition;
                        poseTimeRemaining = Mathf.Max(0f, poseTimeRemaining - deltaTime);
                        return;
                    }
                    ClearPose();
                }
            }
            if (moving)
            {
                facingDirection = motor.PlanarVelocity.normalized;
                animationCycle = Mathf.Repeat(animationCycle + deltaTime / animationProfile.CycleDuration(running), 1f);
            }
            else
            {
                animationCycle = 0f;
                if (motor != null)
                {
                    facingDirection = motor.FacingDirection;
                }
            }

            PlayerSpriteDirection direction = ResolveDirection(facingDirection,
                cameraTransform != null ? cameraTransform.rotation : Quaternion.identity);
            Sprite sprite = animationProfile.Sample(direction, moving, running, animationCycle);
            if (sprite != null)
            {
                spriteRenderer.sprite = sprite;
            }
            spriteRenderer.flipX = false;
            billboardRoot.localPosition = baseLocalPosition;
        }

        public static PlayerSpriteDirection ResolveDirection(Vector3 worldDirection, Quaternion cameraRotation)
        {
            Vector3 right = Vector3.ProjectOnPlane(cameraRotation * Vector3.right, Vector3.up).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(cameraRotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.Cross(right, Vector3.up);
            }
            forward.Normalize();
            float horizontal = Vector3.Dot(worldDirection, right);
            float vertical = Vector3.Dot(worldDirection, forward);
            // Eight equal 45-degree sectors; tan(22.5 degrees) marks their boundaries.
            const float diagonalThreshold = 0.41421356f;
            float horizontalMagnitude = Mathf.Abs(horizontal);
            float verticalMagnitude = Mathf.Abs(vertical);
            if (horizontalMagnitude > verticalMagnitude * diagonalThreshold &&
                verticalMagnitude > horizontalMagnitude * diagonalThreshold)
            {
                if (vertical < 0f)
                {
                    return horizontal < 0f ? PlayerSpriteDirection.FrontLeft : PlayerSpriteDirection.FrontRight;
                }
                return horizontal < 0f ? PlayerSpriteDirection.BackLeft : PlayerSpriteDirection.BackRight;
            }
            if (Mathf.Abs(horizontal) > Mathf.Abs(vertical))
            {
                return horizontal < 0f ? PlayerSpriteDirection.Left : PlayerSpriteDirection.Right;
            }
            return vertical < 0f ? PlayerSpriteDirection.Front : PlayerSpriteDirection.Back;
        }

        public void Configure(PlayerMotor playerMotor, SpriteRenderer renderer, Transform visualRoot)
        {
            motor = playerMotor;
            spriteRenderer = renderer;
            billboardRoot = visualRoot;
            baseLocalPosition = visualRoot != null ? visualRoot.localPosition : Vector3.zero;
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
