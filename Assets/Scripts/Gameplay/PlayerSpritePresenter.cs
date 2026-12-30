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
        [SerializeField, Tooltip("Enable only when this view needs sprites to lean with the camera, e.g. an overhead shot.")]
        private bool alignToCameraPitch;
        [SerializeField] private PlayerSpriteAnimationProfile animationProfile;
        [SerializeField] private bool forceFrontFacing;
        [SerializeField] private Transform sceneMotionSource;
        [SerializeField] private Vector3 sceneFacing = Vector3.back;
        [SerializeField] private bool useUnscaledSceneTime;
        [SerializeField, Min(0f)] private float idleBobAmount = 0.025f;
        [SerializeField, Min(0f)] private float movementBobAmount = 0.055f;

        private readonly HashSet<int> animatorParameters = new HashSet<int>();
        private Vector3 baseLocalPosition;
        private Vector3 facingDirection;
        private float animationCycle;
        private PlayerSpritePose activePose;
        private float poseTimeRemaining;
        private Vector3 poseFacing;
        private float poseCycle;
        private Vector3 poseWorldOffset;
        private Vector3 initialPoseOffset;
        private bool manualPoseProgress;
        private Vector3 previousScenePosition;
        private bool cardinalFacing;
        private bool useProfileFrontFacing = true;
        private Object narrativeMotionOwner;
        private Vector3 narrativeVelocity;

        public bool BeginNarrativeMotion(Object owner)
        {
            if (owner == null || narrativeMotionOwner != null) return false;
            narrativeMotionOwner = owner;
            narrativeVelocity = Vector3.zero;
            ClearPose();
            return true;
        }

        public void SetNarrativeVelocity(Object owner, Vector3 velocity)
        {
            if (narrativeMotionOwner == owner) narrativeVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        }

        public void EndNarrativeMotion(Object owner)
        {
            if (narrativeMotionOwner != owner) return;
            narrativeMotionOwner = null;
            narrativeVelocity = Vector3.zero;
        }

        public PlayerSpriteAnimationProfile AnimationProfile => animationProfile;
        public PlayerSpritePose ActivePose => activePose;
        public Transform MotionRoot => motor != null ? motor.transform : sceneMotionSource != null ? sceneMotionSource : transform;
        public SpriteRenderer Renderer => spriteRenderer;
        public bool ForceFrontFacing => forceFrontFacing;

        public void ConfigureFrontFacing(bool enabled)
        {
            forceFrontFacing = enabled;
            if (enabled && animationProfile != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = animationProfile.Sample(PlayerSpriteDirection.Front, false, false, 0);
                spriteRenderer.flipX = false;
            }
        }

        public void FaceTowards(Vector3 position)
        {
            Vector3 offset = Vector3.ProjectOnPlane(position - MotionRoot.position, Vector3.up);
            if (offset.sqrMagnitude < .0001f || motor != null) return;
            facingDirection = offset.normalized;
            cardinalFacing = true;
            ClearPose();
        }

        public bool PlayPose(PlayerSpritePose pose, float duration, Vector3 worldFacing, Vector3 worldOffset = default)
        {
            if (animationProfile == null || pose == PlayerSpritePose.None || duration <= 0f)
            {
                ClearPose();
                return false;
            }
            activePose = pose;
            poseWorldOffset = worldOffset;
            initialPoseOffset = worldOffset;
            manualPoseProgress = false;
            poseCycle = 0f;
            poseTimeRemaining = duration;
            poseFacing = Vector3.ProjectOnPlane(worldFacing, Vector3.up);
            if (poseFacing.sqrMagnitude < 0.001f)
            {
                poseFacing = motor != null ? motor.FacingDirection : facingDirection;
            }
            return true;
        }

        public void SetPoseProgress(float progress)
        {
            if (activePose != PlayerSpritePose.StandUp) return;
            manualPoseProgress = true;
            poseCycle = Mathf.Clamp01(progress);
            poseWorldOffset = Vector3.Lerp(initialPoseOffset, Vector3.zero, poseCycle);
        }

        public void SetNarrativeOffset(Vector3 worldOffset) => poseWorldOffset = worldOffset;

        public void ClearPose()
        {
            activePose = PlayerSpritePose.None;
            poseWorldOffset = Vector3.zero;
            poseTimeRemaining = 0f;
            manualPoseProgress = false;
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
            narrativeMotionOwner = null;
            ClearPose();
        }

        private void OnEnable()
        {
            if (sceneMotionSource != null) previousScenePosition = sceneMotionSource.position;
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
            facingDirection = motor != null ? motor.FacingDirection : sceneMotionSource != null ? sceneFacing : Vector3.forward;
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
                Quaternion rotation = cameraTransform.rotation;
                if (!alignToCameraPitch)
                {
                    Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
                    if (forward.sqrMagnitude < .0001f) forward = Vector3.Cross(cameraTransform.right, Vector3.up);
                    if (forward.sqrMagnitude > .0001f) rotation = Quaternion.LookRotation(forward, Vector3.up);
                }
                if (billboardRoot.rotation != rotation) billboardRoot.rotation = rotation;
            }
            if (animationProfile != null)
            {
                UpdateDirectionalSprite(cameraTransform,
                    narrativeMotionOwner != null || motor == null && useUnscaledSceneTime ? Time.unscaledDeltaTime : Time.deltaTime);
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
            Vector3 velocity = motor != null ? motor.PlanarVelocity : Vector3.zero;
            if (narrativeMotionOwner != null)
            {
                velocity = narrativeVelocity;
                moving = velocity.sqrMagnitude > .0001f;
                running = false;
            }
            else if (motor == null && sceneMotionSource != null)
            {
                Vector3 displacement = Vector3.ProjectOnPlane(sceneMotionSource.position - previousScenePosition, Vector3.up);
                previousScenePosition = sceneMotionSource.position;
                // Scene cuts and restored arrivals are not walking animation.
                moving = deltaTime > 0f && displacement.sqrMagnitude > 0.000001f && displacement.sqrMagnitude < 4f;
                velocity = displacement;
            }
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
                    float poseDelta = activePose == PlayerSpritePose.Seated || manualPoseProgress ? 0f : deltaTime;
                    if (!manualPoseProgress) poseCycle = Mathf.Clamp01(poseCycle + poseDelta / 1.2f);
                    Sprite poseSprite = animationProfile.SamplePose(poseDirection, activePose, poseCycle);
                    if (poseSprite != null)
                    {
                        ApplySprite(poseSprite);
                        poseTimeRemaining = Mathf.Max(0f, poseTimeRemaining - poseDelta);
                        return;
                    }
                    ClearPose();
                }
            }
            if (moving)
            {
                cardinalFacing = false;
                facingDirection = velocity.normalized;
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

            Quaternion cameraRotation = cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
            PlayerSpriteDirection direction = forceFrontFacing || useProfileFrontFacing && animationProfile.FrontFacing ? PlayerSpriteDirection.Front : cardinalFacing
                ? ResolveCardinalDirection(facingDirection, cameraRotation)
                : ResolveDirection(facingDirection, cameraRotation);
            Sprite sprite = animationProfile.Sample(direction, moving, running, animationCycle);
            if (sprite != null)
            {
                ApplySprite(sprite);
            }
            else ResetSpriteTransform();
        }

        private void ApplySprite(Sprite sprite)
        {
            if (spriteRenderer.sprite != sprite) spriteRenderer.sprite = sprite;
            ResetSpriteTransform();
        }

        private void ResetSpriteTransform()
        {
            if (spriteRenderer.flipX) spriteRenderer.flipX = false;
            Vector3 offset = billboardRoot.parent != null ? billboardRoot.parent.InverseTransformVector(poseWorldOffset) : poseWorldOffset;
            Vector3 position = baseLocalPosition + offset;
            if (billboardRoot.localPosition != position) billboardRoot.localPosition = position;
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

        public static PlayerSpriteDirection ResolveCardinalDirection(Vector3 worldDirection, Quaternion cameraRotation)
        {
            Vector3 right = Vector3.ProjectOnPlane(cameraRotation * Vector3.right, Vector3.up).normalized;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            float horizontal = Vector3.Dot(worldDirection, right);
            float vertical = Vector3.Dot(worldDirection, forward);
            if (Mathf.Abs(horizontal) > Mathf.Abs(vertical))
                return horizontal < 0 ? PlayerSpriteDirection.Left : PlayerSpriteDirection.Right;
            return vertical < 0 ? PlayerSpriteDirection.Front : PlayerSpriteDirection.Back;
        }

        public void Configure(PlayerMotor playerMotor, SpriteRenderer renderer, Transform visualRoot)
        {
            motor = playerMotor;
            spriteRenderer = renderer;
            billboardRoot = visualRoot;
            baseLocalPosition = visualRoot != null ? visualRoot.localPosition : Vector3.zero;
        }

        public void ConfigureSceneActor(PlayerSpriteAnimationProfile profile, Transform motionSource,
            SpriteRenderer renderer, Transform visualRoot, Vector3 initialFacing, bool unscaledTime = false,
            bool useProfileFrontFacing = true)
        {
            Configure(null, renderer, visualRoot);
            animationProfile = profile;
            this.useProfileFrontFacing = useProfileFrontFacing;
            sceneMotionSource = motionSource;
            sceneFacing = Vector3.ProjectOnPlane(initialFacing, Vector3.up).normalized;
            if (sceneFacing.sqrMagnitude < 0.001f) sceneFacing = Vector3.back;
            facingDirection = sceneFacing;
            cardinalFacing = false;
            useUnscaledSceneTime = unscaledTime;
            previousScenePosition = motionSource != null ? motionSource.position : Vector3.zero;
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
