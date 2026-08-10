using System;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class WorldEnemyAdvancedPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.world_enemy_advanced_smoke.running";
        private const string ErrorKey =
            "divinium.world_enemy_advanced_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.world_enemy_advanced_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static ExplorationStateSaveComponent explorationState;
        private static CombatController combat;
        private static WorldEncounterActor persistentEnemy;
        private static WorldEncounterActor respawningEnemy;
        private static WorldEnemyController persistentController;
        private static WorldEnemyController respawningController;
        private static GameObject target;
        private static GameObject obstacle;
        private static Vector3 patrolStart;
        private static float chaseStartDistance;
        private static float phaseDeadline;
        private static int frame;
        private static bool respawnEventReceived;
        private static TestPhase phase;

        static WorldEnemyAdvancedPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Gameplay/Run Advanced World Enemy Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Advanced world enemy smoke test passed."
                        : "Advanced world enemy smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                saveSession = UnityEngine.Object.FindFirstObjectByType<
                    GameSaveSession>(FindObjectsInactive.Include);
                explorationState =
                    UnityEngine.Object.FindFirstObjectByType<
                        ExplorationStateSaveComponent>(
                            FindObjectsInactive.Include);
                combat = UnityEngine.Object.FindFirstObjectByType<
                    CombatController>(FindObjectsInactive.Include);
                persistentEnemy = FindEnemy(
                    "cheat_room_mixed_resonance");
                respawningEnemy = FindEnemy(
                    "cheat_room_respawning_enemy");
                persistentController =
                    persistentEnemy?.GetComponent<WorldEnemyController>();
                respawningController =
                    respawningEnemy?.GetComponent<WorldEnemyController>();

                Require(saveSession != null, "GameSaveSession is missing.");
                Require(
                    explorationState != null &&
                    combat != null &&
                    persistentEnemy != null &&
                    respawningEnemy != null &&
                    persistentController != null &&
                    respawningController != null,
                    "The advanced world enemy prototype is incomplete.");
                ValidateSceneConfiguration();

                saveGuard = new GameObject(
                    "Advanced World Enemy Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                explorationState.RestoreSave(new GameSaveData());
                respawnEventReceived = false;

                respawningController.enabled = false;
                target = new GameObject("World Enemy Smoke Target");
                CapsuleCollider targetCollider =
                    target.AddComponent<CapsuleCollider>();
                targetCollider.height = 1.8f;
                targetCollider.radius = 0.35f;
                target.transform.position = new Vector3(0f, 0f, -30f);

                persistentController.Configure(
                    persistentEnemy,
                    persistentController.PatrolRoute,
                    5f,
                    7f,
                    8f,
                    180f,
                    0.05f,
                    10f,
                    0.18f,
                    0.35f,
                    0f,
                    false);
                persistentController.SetPlayerTarget(target.transform);
                patrolStart = persistentEnemy.transform.position;
                frame = 0;
                phaseDeadline = Time.unscaledTime + 2f;
                phase = TestPhase.WaitPatrolMovement;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                switch (phase)
                {
                    case TestPhase.WaitPatrolMovement:
                        if (++frame < 4)
                        {
                            return;
                        }
                        if (PlanarDistance(
                                persistentEnemy.transform.position,
                                patrolStart) > 0.2f)
                        {
                            ValidateDetectionAndObstacle();
                            phaseDeadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitChase;
                            return;
                        }
                        RequireBeforeDeadline(
                            "The enemy did not move along its patrol route.");
                        break;

                    case TestPhase.WaitChase:
                        if (persistentController.State ==
                            WorldEnemyState.Chasing)
                        {
                            chaseStartDistance = PlanarDistance(
                                persistentEnemy.transform.position,
                                target.transform.position);
                            phaseDeadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitChaseMovement;
                            return;
                        }
                        RequireBeforeDeadline(
                            "The enemy did not detect the visible target.");
                        break;

                    case TestPhase.WaitChaseMovement:
                        float chaseDistance = PlanarDistance(
                            persistentEnemy.transform.position,
                            target.transform.position);
                        if (chaseDistance < chaseStartDistance - 0.25f)
                        {
                            target.transform.position =
                                persistentController.HomePosition +
                                Vector3.forward * 30f;
                            Physics.SyncTransforms();
                            phaseDeadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitReturnState;
                            return;
                        }
                        RequireBeforeDeadline(
                            "The detected enemy did not chase the target.");
                        break;

                    case TestPhase.WaitReturnState:
                        if (persistentController.State ==
                            WorldEnemyState.Returning)
                        {
                            phaseDeadline = Time.unscaledTime + 3f;
                            phase = TestPhase.WaitReturnHome;
                            return;
                        }
                        RequireBeforeDeadline(
                            "The enemy did not abandon a lost target.");
                        break;

                    case TestPhase.WaitReturnHome:
                        if (PlanarDistance(
                                persistentEnemy.transform.position,
                                persistentController.HomePosition) <= 0.35f)
                        {
                            persistentController.enabled = false;
                            BeginRespawnValidation();
                            return;
                        }
                        RequireBeforeDeadline(
                            "The enemy did not return to its initial position.");
                        break;

                    case TestPhase.WaitRespawn:
                        if (!respawningEnemy.IsDefeated &&
                            respawnEventReceived)
                        {
                            ValidateRespawnCompleted();
                            Complete();
                            return;
                        }
                        RequireBeforeDeadline(
                            "The timed enemy did not respawn.");
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void ValidateSceneConfiguration()
        {
            Require(
                persistentEnemy.PersistVictory &&
                persistentEnemy.RespawnMode ==
                    WorldEncounterRespawnMode.None &&
                persistentController.PatrolRoute != null &&
                persistentController.PatrolRoute.PatrolMode ==
                    WorldEnemyPatrolMode.Loop &&
                persistentController.PatrolRoute.Count == 4,
                "The persistent patrol enemy is configured incorrectly.");
            Require(
                !respawningEnemy.PersistVictory &&
                respawningEnemy.RespawnMode ==
                    WorldEncounterRespawnMode.Timed &&
                respawningController.PatrolRoute != null &&
                respawningController.PatrolRoute.PatrolMode ==
                    WorldEnemyPatrolMode.PingPong &&
                respawningController.PatrolRoute.Count == 4,
                "The timed patrol enemy is configured incorrectly.");
        }

        private static void ValidateDetectionAndObstacle()
        {
            Vector3 forward = Vector3.ProjectOnPlane(
                persistentEnemy.transform.forward,
                Vector3.up).normalized;
            if (forward.sqrMagnitude <= 0.001f)
            {
                forward = Vector3.forward;
            }
            persistentEnemy.transform.rotation =
                Quaternion.LookRotation(forward, Vector3.up);
            target.transform.position =
                persistentEnemy.transform.position + forward * 3f;

            obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.name = "World Enemy Smoke Sight Obstacle";
            obstacle.transform.position = Vector3.Lerp(
                persistentEnemy.transform.position,
                target.transform.position,
                0.5f) + Vector3.up;
            obstacle.transform.localScale = new Vector3(1f, 2f, 1f);
            Physics.SyncTransforms();
            Require(
                !persistentController.CanDetectTarget(target.transform),
                "Line of sight ignored a solid obstacle.");

            obstacle.GetComponent<Collider>().enabled = false;
            Physics.SyncTransforms();
            Require(
                persistentController.CanDetectTarget(target.transform),
                "A visible target inside the detection cone was missed.");
            persistentController.SetPlayerTarget(target.transform);
        }

        private static void BeginRespawnValidation()
        {
            Transform visual = respawningEnemy.transform.Find(
                "Enemy Visual");
            respawningEnemy.Configure(
                respawningEnemy.WorldEncounterId,
                respawningEnemy.Encounter,
                respawningEnemy.TriggerMode,
                false,
                explorationState,
                combat,
                respawningEnemy.transform,
                visual,
                WorldEncounterRespawnMode.Timed,
                0.25f);
            respawningEnemy.Respawned += HandleRespawned;

            Require(
                respawningEnemy.TryBeginEncounter() &&
                CombatController.IsCombatActive,
                "The timed enemy could not begin combat.");
            ForceCombatOutcome(CombatOutcome.Victory);
            Require(
                respawningEnemy.IsDefeated &&
                visual != null &&
                !visual.gameObject.activeSelf,
                "Victory did not temporarily remove the timed enemy.");

            var captured = new GameSaveData();
            explorationState.CaptureSave(captured);
            Require(
                !explorationState.IsEncounterDefeated(
                    respawningEnemy.WorldEncounterId),
                "A timed enemy was written as a permanent defeat.");
            combat.ContinueAfterResultImmediate();
            Require(
                !CombatController.IsCombatActive &&
                Time.timeScale > 0f,
                "Combat did not return control before the respawn timer.");
            phaseDeadline = Time.unscaledTime + 2f;
            phase = TestPhase.WaitRespawn;
        }

        private static void ValidateRespawnCompleted()
        {
            Transform visual = respawningEnemy.transform.Find(
                "Enemy Visual");
            Collider collider = respawningEnemy.GetComponent<Collider>();
            Require(
                visual != null &&
                visual.gameObject.activeSelf &&
                collider != null &&
                collider.enabled &&
                respawningEnemy.CanBeginEncounter,
                "The respawned enemy did not become available again.");
        }

        private static void HandleRespawned()
        {
            respawnEventReceived = true;
        }

        private static WorldEncounterActor FindEnemy(string id)
        {
            WorldEncounterActor[] enemies =
                UnityEngine.Object.FindObjectsByType<WorldEncounterActor>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (string.Equals(
                        enemies[i].WorldEncounterId,
                        id,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return enemies[i];
                }
            }
            return null;
        }

        private static void ForceCombatOutcome(CombatOutcome outcome)
        {
            PropertyInfo outcomeProperty =
                typeof(CombatSession).GetProperty(
                    nameof(CombatSession.Outcome),
                    BindingFlags.Instance | BindingFlags.Public);
            MethodInfo outcomeSetter =
                outcomeProperty?.GetSetMethod(true);
            MethodInfo showResult =
                typeof(CombatController).GetMethod(
                    "ShowResult",
                    BindingFlags.Instance | BindingFlags.NonPublic);
            Require(
                combat.Session != null &&
                outcomeSetter != null &&
                showResult != null,
                "Combat outcome test hooks are unavailable.");
            outcomeSetter.Invoke(combat.Session, new object[] { outcome });
            showResult.Invoke(combat, null);
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            Vector3 difference = a - b;
            difference.y = 0f;
            return difference.magnitude;
        }

        private static void RequireBeforeDeadline(string message)
        {
            Require(Time.unscaledTime < phaseDeadline, message);
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            Cleanup();
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            Cleanup();
            SessionState.SetString(
                ErrorKey,
                exception.GetBaseException().Message);
            Debug.LogException(exception);
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(
                    1,
                    "Advanced world enemy test failed: " +
                    exception.GetBaseException().Message);
            }
        }

        private static void Cleanup()
        {
            if (respawningEnemy != null)
            {
                respawningEnemy.Respawned -= HandleRespawned;
            }
            if (CombatController.IsCombatActive && combat != null)
            {
                MethodInfo closeCombat =
                    typeof(CombatController).GetMethod(
                        "CloseCombat",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                closeCombat?.Invoke(combat, new object[] { false });
            }
            if (target != null)
            {
                UnityEngine.Object.Destroy(target);
                target = null;
            }
            if (obstacle != null)
            {
                UnityEngine.Object.Destroy(obstacle);
                obstacle = null;
            }
            if (saveGuard != null)
            {
                UnityEngine.Object.Destroy(saveGuard);
                saveGuard = null;
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished = SessionState.GetBool(
                ExitWhenFinishedKey,
                false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            WaitPatrolMovement,
            WaitChase,
            WaitChaseMovement,
            WaitReturnState,
            WaitReturnHome,
            WaitRespawn
        }
    }
}
