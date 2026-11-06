using System.Collections;
using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Combat;
using DiviniumShardana.Settings;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    // A short authored corridor approach, not a replacement for world navigation.
    public sealed class StoryActorApproach : MonoBehaviour
    {
        [SerializeField] private Transform actor;
        [SerializeField] private Transform destination;
        [SerializeField, Min(.1f)] private float speed = 1.3f;
        [SerializeField] private bool faceCameraOnArrival;
        [SerializeField] private Transform[] waypoints = new Transform[0];
        [Header("Encounter Prelude")]
        [SerializeField] private bool presentEncounterApproach = true;
        [SerializeField, Range(0, 8)] private float cameraPushInDegrees = 5;
        [SerializeField, Min(.1f)] private float cameraResponse = 1.5f;
        private CombatController combat;
        private Camera preludeCamera;
        private ZoneCameraController preludeFollow;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private float cameraFov;
        private bool followWasEnabled;
        private bool startedMusic;
        private PauseMenuController preludePause;
        public bool HasPreludeCamera => preludeCamera != null;
        private Coroutine routine;
        private GameSaveSession session;
        private Vector3 restingPosition;
        public bool IsApproaching => routine != null;
        public Transform Actor => actor;
        public Transform Destination => destination;

        public void Configure(Transform character, Transform target, bool faceFront = false, Transform[] route = null)
        { actor = character; destination = target; faceCameraOnArrival = faceFront; waypoints = route ?? new Transform[0]; }

        public bool TryBegin(StoryFlowController flow, StorySequenceDefinition sequence, GameObject interactor)
        {
            if (routine != null || actor == null || destination == null || !flow.CanBeginSequence(sequence.SequenceId)) return false;
            restingPosition = actor.position;
            session = FindFirstObjectByType<GameSaveSession>();
            session?.SuspendSaving(this);
            GameplayTimeCoordinator.Pause(this);
            interactor?.GetComponent<PlayerMotor>()?.StopMotion();
            routine = StartCoroutine(Approach(() => flow.TryBeginSequence(sequence.SequenceId), interactor, false));
            return true;
        }

        public bool TryBeginEncounter(WorldEncounterActor encounter, GameObject interactor)
        {
            if (routine != null || actor == null || destination == null || encounter == null || !encounter.CanBeginEncounter) return false;
            restingPosition = actor.position;
            session = FindFirstObjectByType<GameSaveSession>();
            session?.SuspendSaving(this); GameplayTimeCoordinator.Pause(this);
            interactor?.GetComponent<PlayerMotor>()?.StopMotion();
            BeginEncounterPrelude(encounter);
            routine = StartCoroutine(Approach(encounter.TryBeginEncounter, interactor, true));
            return true;
        }

        private IEnumerator Approach(Func<bool> begin, GameObject interactor, bool releaseBeforeBegin)
        {
            // Yield once so even a zero-distance approach has a well-defined running handle.
            yield return null;
            var pauseMenu = FindFirstObjectByType<PauseMenuController>();
            foreach (var waypoint in waypoints)
                if (waypoint != null) yield return WalkTo(waypoint, pauseMenu);
            yield return WalkTo(destination, pauseMenu);
            // Let the presenter consume the final walking displacement before setting its idle facing.
            yield return null;
            if (interactor != null)
            {
                var camera = Camera.main;
                Vector3 lookAt = faceCameraOnArrival && camera != null
                    ? actor.position - Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized
                    : interactor.transform.position;
                actor.GetComponentInChildren<PlayerSpritePresenter>()?.FaceTowards(lookAt);
                Vector3 facing = Vector3.ProjectOnPlane(actor.position - interactor.transform.position, Vector3.up);
                if (facing.sqrMagnitude > .001f) interactor.transform.rotation = Quaternion.LookRotation(facing);
            }
            if (releaseBeforeBegin) Release();
            if (!begin())
            {
                actor.position = restingPosition;
                EndEncounterPrelude(true);
            }
            routine = null;
            Release();
        }

        private IEnumerator WalkTo(Transform target, PauseMenuController pauseMenu)
        {
            while (Vector3.Distance(actor.position, target.position) > .01f || (pauseMenu != null && pauseMenu.IsPaused))
            {
                if (pauseMenu != null && pauseMenu.IsPaused) { yield return null; continue; }
                actor.position = Vector3.MoveTowards(actor.position, target.position, speed * Time.unscaledDeltaTime);
                yield return null;
            }
            actor.position = target.position;
        }

        private void Release()
        {
            session?.ResumeSaving(this);
            GameplayTimeCoordinator.Resume(this);
        }

        private void BeginEncounterPrelude(WorldEncounterActor encounter)
        {
            if (!presentEncounterApproach) return;
            combat = FindFirstObjectByType<CombatController>();
            if (combat == null) return;
            preludePause = FindFirstObjectByType<PauseMenuController>();
            combat.MusicPlayer?.PlayEncounter(encounter.Encounter);
            startedMusic = true;
            combat.EncounterCovered += OnEncounterCovered;
            if (GameSettingsStore.ReduceMotion) return;
            preludeCamera = Camera.main;
            if (preludeCamera == null) return;
            preludeFollow = preludeCamera.GetComponent<ZoneCameraController>();
            followWasEnabled = preludeFollow != null && preludeFollow.enabled;
            cameraPosition = preludeCamera.transform.position;
            cameraRotation = preludeCamera.transform.rotation;
            cameraFov = preludeCamera.fieldOfView;
            if (preludeFollow != null) preludeFollow.enabled = false;
        }

        private void LateUpdate()
        {
            if (combat != null && routine == null && !CombatController.IsCombatActive)
                EndEncounterPrelude(true);
            if (preludeCamera == null || GameSettingsStore.ReduceMotion || LoadingScreen.IsLoading || CheatConsole.IsOpen) return;
            if (preludePause != null && preludePause.IsPaused) return;
            preludeCamera.fieldOfView = Mathf.Lerp(preludeCamera.fieldOfView,
                Mathf.Max(20, cameraFov - cameraPushInDegrees), 1 - Mathf.Exp(-cameraResponse * Time.unscaledDeltaTime));
        }

        private void OnEncounterCovered() => EndEncounterPrelude(false);

        private void EndEncounterPrelude(bool cancelled)
        {
            if (combat != null)
            {
                combat.EncounterCovered -= OnEncounterCovered;
                if (cancelled && startedMusic && !CombatController.IsCombatActive) combat.MusicPlayer?.Stop();
            }
            if (preludeCamera != null)
            {
                preludeCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                preludeCamera.fieldOfView = cameraFov;
                if (preludeFollow != null) preludeFollow.enabled = followWasEnabled;
            }
            preludeCamera = null; preludeFollow = null; preludePause = null; combat = null; startedMusic = false;
        }

        private void OnDisable()
        {
            EndEncounterPrelude(true);
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
                if (actor != null) actor.position = restingPosition;
            }
            Release();
        }
    }
}
