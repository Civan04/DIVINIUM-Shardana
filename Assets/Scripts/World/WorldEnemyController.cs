using System;
using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.AI;

namespace DiviniumShardana.World
{
    public enum WorldEnemyState
    {
        Idle,
        Patrolling,
        Chasing,
        Returning,
        Engaged,
        Defeated
    }

    [RequireComponent(typeof(WorldEncounterActor))]
    [DisallowMultipleComponent]
    public sealed class WorldEnemyController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorldEncounterActor encounterActor;
        [SerializeField] private WorldEnemyPatrolRoute patrolRoute;
        [SerializeField] private Transform playerTarget;

        [Header("Movement")]
        [SerializeField] private bool useNavMeshWhenAvailable = true;
        [SerializeField, Min(0f)] private float patrolSpeed = 1.6f;
        [SerializeField, Min(0f)] private float chaseSpeed = 3.8f;
        [SerializeField, Min(0f)] private float rotationSpeed = 12f;
        [SerializeField, Min(0.05f)] private float waypointTolerance = 0.22f;
        [SerializeField, Min(0f)] private float waypointWaitTime = 0.55f;

        [Header("Player Detection")]
        [SerializeField, Min(0.1f)] private float detectionRadius = 7f;
        [SerializeField, Range(1f, 360f)] private float detectionAngle = 110f;
        [SerializeField, Min(0f)] private float detectionDelay = 0.2f;
        [SerializeField, Min(0.1f)] private float losePlayerRadius = 11f;
        [SerializeField, Min(0f)] private float loseSightDelay = 1.4f;
        [SerializeField, Min(0.1f)] private float encounterDistance = 1.3f;
        [SerializeField] private bool requireLineOfSight = true;
        [SerializeField] private LayerMask lineOfSightMask =
            Physics.DefaultRaycastLayers;
        [SerializeField, Min(0f)] private float eyeHeight = 1.1f;
        [SerializeField, Min(0f)] private float targetEyeHeight = 0.9f;

        private NavMeshAgent navMeshAgent;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Vector3 lastSeenPosition;
        private int patrolIndex;
        private int patrolDirection = 1;
        private float waypointWaitRemaining;
        private float detectionProgress;
        private float lostSightTime;
        private bool initialized;

        public WorldEnemyState State { get; private set; } =
            WorldEnemyState.Idle;
        public WorldEncounterActor EncounterActor => encounterActor;
        public WorldEnemyPatrolRoute PatrolRoute => patrolRoute;
        public Transform PlayerTarget => playerTarget;
        public Vector3 HomePosition => homePosition;
        public Vector3 LastSeenPosition => lastSeenPosition;
        public float DetectionProgress => detectionProgress;
        public bool UsesNavMesh => CanUseNavMesh;
        public event Action<WorldEnemyState> StateChanged;

        public void Configure(
            WorldEncounterActor configuredActor,
            WorldEnemyPatrolRoute configuredRoute,
            float configuredPatrolSpeed = 1.6f,
            float configuredChaseSpeed = 3.8f,
            float configuredDetectionRadius = 7f,
            float configuredDetectionAngle = 110f,
            float configuredDetectionDelay = 0.2f,
            float configuredLosePlayerRadius = 11f,
            float configuredLoseSightDelay = 1.4f,
            float configuredEncounterDistance = 1.3f,
            float configuredWaypointWaitTime = 0.55f,
            bool configuredUseNavMesh = true)
        {
            encounterActor = configuredActor;
            patrolRoute = configuredRoute;
            patrolSpeed = Mathf.Max(0f, configuredPatrolSpeed);
            chaseSpeed = Mathf.Max(0f, configuredChaseSpeed);
            detectionRadius = Mathf.Max(0.1f, configuredDetectionRadius);
            detectionAngle = Mathf.Clamp(
                configuredDetectionAngle,
                1f,
                360f);
            detectionDelay = Mathf.Max(0f, configuredDetectionDelay);
            losePlayerRadius = Mathf.Max(
                detectionRadius,
                configuredLosePlayerRadius);
            loseSightDelay = Mathf.Max(0f, configuredLoseSightDelay);
            encounterDistance = Mathf.Max(
                0.1f,
                configuredEncounterDistance);
            waypointWaitTime = Mathf.Max(
                0f,
                configuredWaypointWaitTime);
            useNavMeshWhenAvailable = configuredUseNavMesh;
            if (initialized)
            {
                patrolIndex = patrolRoute != null
                    ? Mathf.Max(
                        0,
                        patrolRoute.FindClosestIndex(transform.position))
                    : 0;
                patrolDirection = 1;
                waypointWaitRemaining = 0f;
                if (encounterActor != null && encounterActor.IsDefeated)
                {
                    SetState(WorldEnemyState.Defeated);
                }
                else if (encounterActor != null && encounterActor.IsEngaged)
                {
                    SetState(WorldEnemyState.Engaged);
                }
                else
                {
                    BeginPatrolOrIdle();
                }
            }
        }

        public void SetPlayerTarget(Transform target)
        {
            playerTarget = target;
            detectionProgress = 0f;
            lostSightTime = 0f;
        }

        public bool CanDetectTarget(Transform target)
        {
            if (target == null)
            {
                return false;
            }

            Vector3 toTarget = Flatten(target.position - transform.position);
            float sqrDistance = toTarget.sqrMagnitude;
            if (sqrDistance > detectionRadius * detectionRadius)
            {
                return false;
            }

            if (sqrDistance > 0.001f && detectionAngle < 359.9f)
            {
                Vector3 forward = Flatten(transform.forward).normalized;
                if (Vector3.Angle(forward, toTarget.normalized) >
                    detectionAngle * 0.5f)
                {
                    return false;
                }
            }

            return HasLineOfSight(target);
        }

        public bool HasLineOfSight(Transform target)
        {
            if (target == null)
            {
                return false;
            }
            if (!requireLineOfSight)
            {
                return true;
            }

            Vector3 origin = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPosition =
                target.position + Vector3.up * targetEyeHeight;
            Vector3 direction = targetPosition - origin;
            float distance = direction.magnitude;
            if (distance <= 0.001f)
            {
                return true;
            }

            if (!Physics.Raycast(
                    origin,
                    direction / distance,
                    out RaycastHit hit,
                    distance,
                    lineOfSightMask,
                    QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            return hit.transform == target ||
                hit.transform.IsChildOf(target) ||
                target.IsChildOf(hit.transform);
        }

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
        }

        private void OnDisable()
        {
            StopMovement();
        }

        private void Update()
        {
            Initialize();
            if (encounterActor == null)
            {
                return;
            }

            if (encounterActor.IsDefeated)
            {
                StopMovement();
                SetState(WorldEnemyState.Defeated);
                return;
            }
            if (encounterActor.IsEngaged)
            {
                StopMovement();
                SetState(WorldEnemyState.Engaged);
                return;
            }

            if (State == WorldEnemyState.Defeated)
            {
                ResetAtHomeAfterRespawn();
            }
            else if (State == WorldEnemyState.Engaged)
            {
                BeginReturn();
            }

            if (GameplayTimeCoordinator.IsPaused || Time.deltaTime <= 0f)
            {
                StopMovement();
                return;
            }

            ResolvePlayerTarget();
            if (State != WorldEnemyState.Chasing)
            {
                UpdateDetection(Time.deltaTime);
            }

            switch (State)
            {
                case WorldEnemyState.Patrolling:
                    UpdatePatrol(Time.deltaTime);
                    break;
                case WorldEnemyState.Chasing:
                    UpdateChase(Time.deltaTime);
                    break;
                case WorldEnemyState.Returning:
                    UpdateReturn(Time.deltaTime);
                    break;
                case WorldEnemyState.Idle:
                    StopMovement();
                    break;
            }
        }

        private void Initialize()
        {
            if (initialized)
            {
                return;
            }

            encounterActor ??= GetComponent<WorldEncounterActor>();
            navMeshAgent = GetComponent<NavMeshAgent>();
            if (navMeshAgent != null)
            {
                navMeshAgent.updateRotation = false;
            }
            homePosition = transform.position;
            homeRotation = transform.rotation;
            patrolIndex = patrolRoute != null
                ? Mathf.Max(0, patrolRoute.FindClosestIndex(homePosition))
                : 0;
            initialized = true;
            BeginPatrolOrIdle();
        }

        private void ResolvePlayerTarget()
        {
            if (playerTarget != null)
            {
                return;
            }

            PlayerInputReader player = FindFirstObjectByType<
                PlayerInputReader>(FindObjectsInactive.Exclude);
            if (player != null)
            {
                playerTarget = player.transform;
            }
        }

        private void UpdateDetection(float deltaTime)
        {
            if (!encounterActor.CanBeginEncounter ||
                !CanDetectTarget(playerTarget))
            {
                detectionProgress = 0f;
                return;
            }

            detectionProgress += deltaTime;
            if (detectionProgress + 0.0001f < detectionDelay)
            {
                return;
            }

            detectionProgress = detectionDelay;
            lostSightTime = 0f;
            lastSeenPosition = playerTarget.position;
            SetState(WorldEnemyState.Chasing);
        }

        private void UpdatePatrol(float deltaTime)
        {
            if (!HasPatrol)
            {
                SetState(WorldEnemyState.Idle);
                return;
            }

            Vector3 destination = patrolRoute.GetPosition(patrolIndex);
            if (PlanarDistance(transform.position, destination) <=
                waypointTolerance)
            {
                StopMovement();
                waypointWaitRemaining -= deltaTime;
                if (waypointWaitRemaining <= 0f)
                {
                    AdvancePatrolIndex();
                    waypointWaitRemaining = waypointWaitTime;
                }
                return;
            }

            MoveTowards(destination, patrolSpeed, deltaTime);
        }

        private void UpdateChase(float deltaTime)
        {
            if (playerTarget == null ||
                !encounterActor.CanBeginEncounter)
            {
                BeginReturn();
                return;
            }

            float distance = PlanarDistance(
                transform.position,
                playerTarget.position);
            bool canSeeTarget =
                distance <= losePlayerRadius &&
                HasLineOfSight(playerTarget);
            if (canSeeTarget)
            {
                lastSeenPosition = playerTarget.position;
                lostSightTime = 0f;
            }
            else
            {
                lostSightTime += deltaTime;
            }

            if (distance > losePlayerRadius ||
                lostSightTime >= loseSightDelay)
            {
                BeginReturn();
                return;
            }

            if (canSeeTarget && distance <= encounterDistance)
            {
                StopMovement();
                if (encounterActor.TryBeginEncounter())
                {
                    SetState(WorldEnemyState.Engaged);
                }
                return;
            }

            MoveTowards(lastSeenPosition, chaseSpeed, deltaTime);
        }

        private void UpdateReturn(float deltaTime)
        {
            if (PlanarDistance(transform.position, homePosition) >
                waypointTolerance)
            {
                MoveTowards(homePosition, patrolSpeed, deltaTime);
                return;
            }

            StopMovement();
            transform.position = new Vector3(
                homePosition.x,
                transform.position.y,
                homePosition.z);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                homeRotation,
                1f - Mathf.Exp(-rotationSpeed * deltaTime));
            if (Quaternion.Angle(transform.rotation, homeRotation) <= 1f)
            {
                transform.rotation = homeRotation;
                patrolIndex = patrolRoute != null
                    ? Mathf.Max(
                        0,
                        patrolRoute.FindClosestIndex(homePosition))
                    : 0;
                waypointWaitRemaining = waypointWaitTime;
                BeginPatrolOrIdle();
            }
        }

        private void BeginReturn()
        {
            detectionProgress = 0f;
            lostSightTime = 0f;
            SetState(WorldEnemyState.Returning);
        }

        private void BeginPatrolOrIdle()
        {
            SetState(
                HasPatrol
                    ? WorldEnemyState.Patrolling
                    : WorldEnemyState.Idle);
        }

        private void ResetAtHomeAfterRespawn()
        {
            if (CanUseNavMesh)
            {
                navMeshAgent.Warp(homePosition);
            }
            else
            {
                transform.position = homePosition;
            }
            transform.rotation = homeRotation;
            patrolDirection = 1;
            patrolIndex = patrolRoute != null
                ? Mathf.Max(0, patrolRoute.FindClosestIndex(homePosition))
                : 0;
            waypointWaitRemaining = waypointWaitTime;
            detectionProgress = 0f;
            lostSightTime = 0f;
            BeginPatrolOrIdle();
        }

        private void AdvancePatrolIndex()
        {
            int count = patrolRoute != null ? patrolRoute.Count : 0;
            if (count <= 1)
            {
                patrolIndex = 0;
                return;
            }

            if (patrolRoute.PatrolMode == WorldEnemyPatrolMode.Loop)
            {
                patrolIndex = (patrolIndex + 1) % count;
                return;
            }

            if (patrolRoute.PatrolMode == WorldEnemyPatrolMode.PingPong)
            {
                int nextIndex = patrolIndex + patrolDirection;
                if (nextIndex >= count || nextIndex < 0)
                {
                    patrolDirection *= -1;
                    nextIndex = patrolIndex + patrolDirection;
                }
                patrolIndex = Mathf.Clamp(nextIndex, 0, count - 1);
            }
        }

        private void MoveTowards(
            Vector3 destination,
            float speed,
            float deltaTime)
        {
            Vector3 planarDirection = Flatten(
                destination - transform.position);
            RotateTowards(planarDirection, deltaTime);

            if (CanUseNavMesh)
            {
                navMeshAgent.speed = speed;
                navMeshAgent.isStopped = false;
                navMeshAgent.SetDestination(destination);
                return;
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                speed * deltaTime);
        }

        private void RotateTowards(Vector3 direction, float deltaTime)
        {
            if (direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(
                direction.normalized,
                Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                1f - Mathf.Exp(-rotationSpeed * deltaTime));
        }

        private void StopMovement()
        {
            if (CanUseNavMesh)
            {
                navMeshAgent.isStopped = true;
                navMeshAgent.ResetPath();
            }
        }

        private void SetState(WorldEnemyState state)
        {
            if (State == state)
            {
                return;
            }
            State = state;
            StateChanged?.Invoke(State);
        }

        private bool HasPatrol =>
            patrolRoute != null &&
            patrolRoute.PatrolMode != WorldEnemyPatrolMode.Stationary &&
            patrolRoute.Count > 0;

        private bool CanUseNavMesh =>
            useNavMeshWhenAvailable &&
            navMeshAgent != null &&
            navMeshAgent.enabled &&
            navMeshAgent.gameObject.activeInHierarchy &&
            navMeshAgent.isOnNavMesh;

        private static Vector3 Flatten(Vector3 value)
        {
            value.y = 0f;
            return value;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            return Flatten(a - b).magnitude;
        }

        private void OnValidate()
        {
            detectionRadius = Mathf.Max(0.1f, detectionRadius);
            losePlayerRadius = Mathf.Max(
                detectionRadius,
                losePlayerRadius);
            encounterDistance = Mathf.Min(
                Mathf.Max(0.1f, encounterDistance),
                losePlayerRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = transform.position + Vector3.up * 0.12f;
            Gizmos.color = new Color(0.82f, 0.56f, 0.12f, 0.75f);
            Gizmos.DrawWireSphere(center, detectionRadius);

            Vector3 forward = Flatten(transform.forward).normalized;
            Quaternion leftRotation = Quaternion.AngleAxis(
                -detectionAngle * 0.5f,
                Vector3.up);
            Quaternion rightRotation = Quaternion.AngleAxis(
                detectionAngle * 0.5f,
                Vector3.up);
            Gizmos.DrawLine(
                center,
                center + leftRotation * forward * detectionRadius);
            Gizmos.DrawLine(
                center,
                center + rightRotation * forward * detectionRadius);

            if (Application.isPlaying &&
                State == WorldEnemyState.Chasing)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(center, lastSeenPosition);
            }
        }
    }
}
