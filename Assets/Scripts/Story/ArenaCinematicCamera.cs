using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaCinematicCamera : MonoBehaviour
    {
        [SerializeField] private StoryFlowController story;
        [SerializeField] private WorldEncounterActor warrior;
        [SerializeField] private ZoneCameraController followCamera;
        [SerializeField] private Transform wideShot;
        [SerializeField] private Transform courtShot;
        [SerializeField] private Transform courtSpeaker;
        [SerializeField, Range(20, 90)] private float wideFieldOfView = 58;
        [SerializeField, Range(20, 90)] private float courtFieldOfView = 45;
        [SerializeField, Min(.1f)] private float shotResponse = 1.5f;
        [SerializeField, Min(.1f)] private float handoffDuration = 2;
        private enum Phase { Waiting, Introduction, Handoff, Released }
        private Phase phase;
        private Camera view;
        private PauseMenuController pause;
        private bool previousFollowEnabled;
        private Vector3 handoffPosition;
        private Quaternion handoffRotation;
        private float handoffFov;
        private float elapsed;
        private Vector2Int previousViewport;
        private readonly Vector3[] panelCorners = new Vector3[4];
        public bool HandoffComplete => phase == Phase.Released;
        public bool IsPresenting => phase == Phase.Introduction || phase == Phase.Handoff;

        public void Configure(StoryFlowController flow, WorldEncounterActor actor,
            ZoneCameraController camera, Transform wide, Transform court, Transform speaker)
        { story = flow; warrior = actor; followCamera = camera; wideShot = wide; courtShot = court; courtSpeaker = speaker; }

        private void LateUpdate()
        {
            if (phase == Phase.Released) return;
            if (story == null || warrior == null || followCamera == null || wideShot == null || courtShot == null)
            {
                if (IsPresenting && followCamera != null) Release();
                else phase = Phase.Released;
                return;
            }
            if (!GameSaveSession.IsGameplayReady) return;
            if (phase == Phase.Waiting)
            {
                if (warrior == null || warrior.IsDefeated || story.State.IsSequenceCompleted(ArenaOpeningDirector.IntroductionId))
                { phase = Phase.Released; return; }
                view = followCamera.GetComponent<Camera>();
                previousFollowEnabled = followCamera.enabled;
                followCamera.enabled = false;
                view.transform.SetPositionAndRotation(wideShot.position, wideShot.rotation);
                view.fieldOfView = wideFieldOfView;
                phase = Phase.Introduction;
            }
            if (LoadingScreen.IsLoading || CheatConsole.IsOpen || IsPaused()) return;
            if (phase == Phase.Introduction)
            {
                if (story.State.IsSequenceCompleted(ArenaOpeningDirector.IntroductionId) && !DialogueController.IsDialogueActive)
                {
                    handoffPosition = view.transform.position; handoffRotation = view.transform.rotation;
                    handoffFov = view.fieldOfView; elapsed = 0; phase = Phase.Handoff;
                }
                else
                {
                    string node = DialogueController.Instance != null ? DialogueController.Instance.CurrentNode?.nodeId : null;
                    bool court = node == "line_2" || node == "line_3";
                    Transform shot = court ? courtShot : wideShot;
                    var viewport = new Vector2Int(view.pixelWidth, view.pixelHeight);
                    bool resized = viewport != previousViewport;
                    previousViewport = viewport;
                    float t = GameSettingsStore.ReduceMotion || resized ? 1 : 1 - Mathf.Exp(-shotResponse * Time.unscaledDeltaTime);
                    Quaternion shotRotation = court ? ResolveCourtRotation() : shot.rotation;
                    view.transform.SetPositionAndRotation(Vector3.Lerp(view.transform.position, shot.position, t),
                        Quaternion.Slerp(view.transform.rotation, shotRotation, t));
                    view.fieldOfView = Mathf.Lerp(view.fieldOfView, court ? courtFieldOfView : wideFieldOfView, t);
                    return;
                }
            }
            var profile = followCamera.ActiveProfile;
            if (profile == null || followCamera.Target == null) { Release(); return; }
            elapsed += Time.unscaledDeltaTime;
            float progress = GameSettingsStore.ReduceMotion ? 1 : Mathf.SmoothStep(0, 1, elapsed / handoffDuration);
            Vector3 position = followCamera.Target.position + profile.WorldOffset;
            Quaternion rotation = Quaternion.LookRotation(followCamera.Target.position + profile.LookOffset - position);
            view.transform.SetPositionAndRotation(Vector3.Lerp(handoffPosition, position, progress),
                Quaternion.Slerp(handoffRotation, rotation, progress));
            view.fieldOfView = Mathf.Lerp(handoffFov, profile.FieldOfView, progress);
            if (progress >= 1) Release();
        }

        private Quaternion ResolveCourtRotation()
        {
            var dialogueView = DialogueController.Instance != null ? DialogueController.Instance.View : null;
            if (courtSpeaker == null || dialogueView == null || dialogueView.BackgroundImage == null) return courtShot.rotation;
            var image = dialogueView.BackgroundImage;
            image.rectTransform.GetWorldCorners(panelCorners);
            var canvas = image.canvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            float panelTop = RectTransformUtility.WorldToScreenPoint(uiCamera, panelCorners[1]).y;
            float safeBottom = Mathf.Clamp((panelTop + 18) / Mathf.Max(1, view.pixelHeight), .2f, .75f);
            return FrameSpeakerAbovePanel(courtShot.position, courtShot.rotation, courtFieldOfView, courtSpeaker.position, safeBottom);
        }

        public static Quaternion FrameSpeakerAbovePanel(Vector3 cameraPosition, Quaternion rotation,
            float fov, Vector3 feet, float minimumViewportY)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (feet - cameraPosition);
            if (local.z <= 0) return rotation;
            float angle = Mathf.Atan2(local.y, local.z);
            float desired = Mathf.Atan((minimumViewportY * 2 - 1) * Mathf.Tan(fov * .5f * Mathf.Deg2Rad));
            return rotation * Quaternion.Euler(Mathf.Max(0, desired - angle) * Mathf.Rad2Deg, 0, 0);
        }

        private bool IsPaused()
        {
            if (pause == null) pause = FindFirstObjectByType<PauseMenuController>();
            return pause != null && pause.IsPaused;
        }

        private void Release()
        {
            phase = Phase.Released;
            followCamera.enabled = previousFollowEnabled;
            if (previousFollowEnabled) followCamera.SnapToActiveProfile();
        }

        private void OnDisable()
        {
            if (IsPresenting && followCamera != null) Release();
        }
    }
}
