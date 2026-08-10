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

        private BoxCollider zoneCollider;
        private PlayerMotor trackedPlayer;
        private bool playerInside;

        public CameraProfile Profile => profile;
        public int Priority => priority;
        public ZoneCameraController CameraController => cameraController;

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
                SetPlayerInside(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() != null)
            {
                SetPlayerInside(false);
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
            Vector3 localPoint = transform.InverseTransformPoint(samplePoint) - zoneCollider.center;
            Vector3 halfSize = zoneCollider.size * 0.5f;
            return Mathf.Abs(localPoint.x) <= halfSize.x &&
                Mathf.Abs(localPoint.y) <= halfSize.y &&
                Mathf.Abs(localPoint.z) <= halfSize.z;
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
