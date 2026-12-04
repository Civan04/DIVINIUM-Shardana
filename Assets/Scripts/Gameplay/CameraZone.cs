using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    public sealed class CameraZone : MonoBehaviour
    {
        [SerializeField] private CameraProfile profile;
        [SerializeField] private ZoneCameraController cameraController;
        [SerializeField] private int priority;
        [SerializeField, Min(0f)] private float boundaryHysteresis;
        [SerializeField] private Vector2[] footprint = Array.Empty<Vector2>();
        [SerializeField] private Vector2[] retentionFootprint = Array.Empty<Vector2>();

        private BoxCollider zoneCollider;
        private PlayerMotor trackedPlayer;
        private bool playerInside;

        public CameraProfile Profile => profile;
        public int Priority => priority;
        public ZoneCameraController CameraController => cameraController;
        public IReadOnlyList<Vector2> Footprint => footprint;
        public IReadOnlyList<Vector2> RetentionFootprint => retentionFootprint;
        public bool UsesFootprint => footprint != null && footprint.Length >= 3;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<BoxCollider>();
            zoneCollider.isTrigger = true;
            if (cameraController == null && Camera.main != null)
            {
                cameraController = Camera.main.GetComponent<ZoneCameraController>();
            }
        }

        private void Update()
        {
            if (trackedPlayer == null)
            {
                trackedPlayer = FindFirstObjectByType<PlayerMotor>();
            }

            bool containsPlayer = trackedPlayer != null && ContainsPlayer(trackedPlayer);
            SetPlayerInside(containsPlayer);
        }

        private void OnDisable()
        {
            SetPlayerInside(false);
            trackedPlayer = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() != null)
            {
                trackedPlayer = other.GetComponentInParent<PlayerMotor>();
                SetPlayerInside(boundaryHysteresis > 0f || UsesFootprint ? ContainsPlayer(trackedPlayer) : true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() != null)
            {
                SetPlayerInside(boundaryHysteresis > 0f ? ContainsPlayer(trackedPlayer) : false);
            }
        }

        public void Configure(CameraProfile cameraProfile, ZoneCameraController controller, int zonePriority)
        {
            profile = cameraProfile;
            cameraController = controller;
            priority = zonePriority;
            zoneCollider = GetComponent<BoxCollider>();
            zoneCollider.isTrigger = true;
        }

        public void ConfigureBoundaryStability(float margin) => boundaryHysteresis = Mathf.Max(0f, margin);

        public void ConfigureFootprint(params Vector2[] vertices) => footprint = ValidateFootprint(vertices);
        public void ConfigureRetentionFootprint(params Vector2[] vertices) => retentionFootprint = ValidateFootprint(vertices);

        private static Vector2[] ValidateFootprint(Vector2[] vertices)
        {
            if (vertices == null || vertices.Length == 0)
            {
                return Array.Empty<Vector2>();
            }
            if (vertices.Length < 3) throw new ArgumentException("A camera footprint needs at least three vertices.", nameof(vertices));
            float area = SignedArea(vertices);
            if (Mathf.Abs(area) < .0001f) throw new ArgumentException("A camera footprint must have nonzero area.", nameof(vertices));
            float winding = Mathf.Sign(area);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 edge = vertices[(i + 1) % vertices.Length] - vertices[i];
                if (edge.sqrMagnitude < .000001f) throw new ArgumentException("Duplicate camera footprint vertices.", nameof(vertices));
                foreach (Vector2 vertex in vertices)
                    if (Cross(edge, vertex - vertices[i]) * winding < -.0001f)
                        throw new ArgumentException("Camera footprints must be convex and ordered.", nameof(vertices));
            }
            return (Vector2[])vertices.Clone();
        }

        public void SynchronizePlayerState(PlayerMotor player)
        {
            trackedPlayer = player;
            bool containsPlayer = trackedPlayer != null && ContainsPlayer(trackedPlayer);
            playerInside = containsPlayer;
            if (containsPlayer)
            {
                cameraController?.EnterZone(this);
            }
            else
            {
                cameraController?.ExitZone(this);
            }
        }

        private bool ContainsPlayer(PlayerMotor player)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            Vector3 samplePoint = controller != null
                ? player.transform.TransformPoint(controller.center)
                : player.transform.position + Vector3.up;
            return ContainsWorldPoint(samplePoint, playerInside);
        }

        public bool ContainsWorldPoint(Vector3 samplePoint, bool retain = false)
        {
            zoneCollider ??= GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(samplePoint);
            Vector3 localPoint = local - zoneCollider.center;
            Vector3 halfSize = zoneCollider.size * 0.5f;
            float margin = retain ? boundaryHysteresis : 0f;
            halfSize.x += margin;
            halfSize.z += margin;
            if (Mathf.Abs(localPoint.x) > halfSize.x || Mathf.Abs(localPoint.y) > halfSize.y || Mathf.Abs(localPoint.z) > halfSize.z)
                return false;
            var polygon = retain && retentionFootprint != null && retentionFootprint.Length >= 3 ? retentionFootprint : footprint;
            if (polygon == null || polygon.Length < 3) return true;
            float winding = Mathf.Sign(SignedArea(polygon));
            Vector2 point = new Vector2(local.x, local.z);
            // Edge distance keeps the retention margin uniform along diagonal boundaries.
            for (int i = 0; i < polygon.Length; i++)
            {
                Vector2 edge = polygon[(i + 1) % polygon.Length] - polygon[i];
                if (Cross(edge, point - polygon[i]) * winding < -margin * edge.magnitude - .0001f)
                    return false;
            }
            return true;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static float SignedArea(Vector2[] vertices)
        {
            float area = 0f;
            for (int i = 0; i < vertices.Length; i++) area += Cross(vertices[i], vertices[(i + 1) % vertices.Length]);
            return area * .5f;
        }

        private void SetPlayerInside(bool inside)
        {
            if (playerInside == inside)
            {
                return;
            }

            playerInside = inside;
            if (inside)
            {
                cameraController?.EnterZone(this);
            }
            else
            {
                cameraController?.ExitZone(this);
            }
        }
    }
}
