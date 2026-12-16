using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.World
{
    // Deliberately confined to the standalone study scene, never a campaign teleport.
    [DefaultExecutionOrder(100)]
    public sealed class TerritoryScaleStudy : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private CompanionFollower companion;
        [SerializeField] private Camera studyCamera;
        [SerializeField] private Camera distantCamera;
        [SerializeField] private Vector3 shoreCamera, shorePlayer, shoreCompanion, villageArrival, cityCentre;
        [SerializeField] private float shoreYaw, horizontalFov = 108f;
        [SerializeField] private Transform[] spires;
        [SerializeField] private float[] spireHeights;
        [SerializeField] private int initialView = 1;
        public int ActiveView { get; private set; }
        public PlayerMotor Player => player;
        public Camera StudyCamera => studyCamera;
        public Camera DistantCamera => distantCamera;

        public void Configure(PlayerMotor motor, CompanionFollower follower, Camera camera, Vector3 cameraAt,
            Vector3 actorAt, Vector3 friendAt, Vector3 arrival, Vector3 centre, float yaw, float fov,
            Transform[] towers, float[] heights, Camera distant)
        {
            player = motor; companion = follower; studyCamera = camera; shoreCamera = cameraAt;
            shorePlayer = actorAt; shoreCompanion = friendAt; villageArrival = arrival;
            cityCentre = centre; shoreYaw = yaw; horizontalFov = fov; spires = towers; spireHeights = heights;
            distantCamera = distant;
        }

        private void Start() => ShowView(initialView);
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) ShowView(0);
            if (keyboard.f2Key.wasPressedThisFrame) ShowView(1);
            if (keyboard.f3Key.wasPressedThisFrame) ShowView(2);
            if (ActiveView == 1) ApplyShoreLens();
            SyncDistantCamera();
        }

        [ContextMenu("View/Regional terrain")]
        public void ShowRegion() => ShowView(0);
        [ContextMenu("View/Shore and Atlantis")]
        public void ShowShore() => ShowView(1);
        [ContextMenu("View/Mari Ermi player scale")]
        public void ShowVillage() => ShowView(2);

        public void ShowView(int view)
        {
            ActiveView = Mathf.Clamp(view, 0, 2);
            GetComponent<TerritoryLandscapeAtmosphere>()?.ApplyView(ActiveView);
            var rig = studyCamera.GetComponent<ZoneCameraController>();
            var orbit = studyCamera.GetComponent<OpenZoneCameraOrbit>();
            rig.enabled = false; orbit.enabled = false; player.enabled = false; player.StopMotion();
            companion.enabled = false;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = ActiveView == 2 ? villageArrival : shorePlayer;
            player.transform.rotation = Quaternion.Euler(0, ActiveView == 2 ? -90 : shoreYaw, 0);
            companion.transform.position = ActiveView == 2 ? villageArrival + Vector3.right * 1.4f : shoreCompanion;
            companion.transform.rotation = player.transform.rotation;
            if (ActiveView == 0)
            {
                studyCamera.nearClipPlane = .15f; studyCamera.farClipPlane = 120;
                studyCamera.fieldOfView = 55;
                studyCamera.transform.position = new Vector3(10000, 38000, -36000);
                studyCamera.transform.LookAt(new Vector3(16000, 0, 2000));
            }
            else if (ActiveView == 1)
            {
                studyCamera.nearClipPlane = .15f; studyCamera.farClipPlane = 120;
                studyCamera.transform.SetPositionAndRotation(shoreCamera, Quaternion.Euler(-7, shoreYaw, 0));
                ApplyShoreLens();
            }
            else
            {
                body.enabled = true; player.enabled = true; companion.enabled = true;
                studyCamera.nearClipPlane = .15f; studyCamera.farClipPlane = 120;
                rig.enabled = true; orbit.enabled = true; rig.SnapToActiveProfile();
            }
            Physics.SyncTransforms();
            SyncDistantCamera();
        }

        private void LateUpdate() => SyncDistantCamera();
        private void SyncDistantCamera()
        {
            if (distantCamera == null) return;
            distantCamera.transform.SetPositionAndRotation(studyCamera.transform.position, studyCamera.transform.rotation);
            distantCamera.fieldOfView = studyCamera.fieldOfView; distantCamera.aspect = studyCamera.aspect;
            distantCamera.nearClipPlane = ActiveView == 0 ? 1000 : Mathf.Max(studyCamera.nearClipPlane,studyCamera.farClipPlane-2);
            distantCamera.farClipPlane = 150000;
        }

        private void ApplyShoreLens()
        {
            studyCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov,
                Mathf.Max(.1f, studyCamera.aspect));
        }

        public void SetMainSpireHeight(float height)
        {
            if (spires == null || spireHeights == null) return;
            for (int i = 0; i < spires.Length; i++)
                spires[i].localScale = new Vector3(1, height / Mathf.Max(1, Mathf.Max(spireHeights)), 1);
        }
    }
}
