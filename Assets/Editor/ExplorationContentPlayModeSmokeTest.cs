using System;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ExplorationContentPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.exploration_content_smoke.running";
        private const string ErrorKey =
            "divinium.exploration_content_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.exploration_content_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static ExplorationStateSaveComponent state;
        private static InventorySaveComponent inventory;
        private static WorldPickupInteractable pickup;
        private static WorldEncounterActor enemy;
        private static CombatController combat;
        private static Locale originalLocale;
        private static int frame;

        static ExplorationContentPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Gameplay/Run Exploration Content Smoke Test")]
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
            PlayModeStateChange playModeState)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (playModeState == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (playModeState == PlayModeStateChange.EnteredEditMode)
            {
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Exploration content smoke test passed."
                        : "Exploration content smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale =
                    LocalizationSettings.SelectedLocale;
                saveSession =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameSaveSession>(FindObjectsInactive.Include);
                state =
                    UnityEngine.Object.FindFirstObjectByType<
                        ExplorationStateSaveComponent>(
                            FindObjectsInactive.Include);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                            FindObjectsInactive.Include);
                pickup =
                    UnityEngine.Object.FindFirstObjectByType<
                        WorldPickupInteractable>(
                            FindObjectsInactive.Include);
                enemy =
                    UnityEngine.Object.FindFirstObjectByType<
                        WorldEncounterActor>(
                            FindObjectsInactive.Include);
                combat =
                    UnityEngine.Object.FindFirstObjectByType<
                        CombatController>(FindObjectsInactive.Include);

                Require(saveSession != null,
                    "GameSaveSession is missing.");
                saveGuard = new GameObject(
                    "Exploration Content Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                Require(
                    state != null &&
                    inventory != null &&
                    pickup != null &&
                    enemy != null &&
                    enemy.Encounter != null &&
                    combat != null,
                    "Gameplay is missing an exploration test dependency.");

                state.RestoreSave(new GameSaveData());
                inventory.RestoreSave(new GameSaveData());
                frame = 0;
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
                if (++frame < 5)
                {
                    return;
                }

                RunAssertions();
                Complete();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void RunAssertions()
        {
            ValidateSceneConfiguration();
            ValidateExplorationSaveRoundTrip();
            ValidatePickup();
            ValidateWorldEncounter();
        }

        private static void ValidateSceneConfiguration()
        {
            Require(
                pickup.PickupId == "cheat_room_clear_infusion" &&
                pickup.ItemId == "clear_infusion" &&
                pickup.ItemQuantity == 1 &&
                pickup.Bronze == 25,
                "The prototype pickup configuration is incorrect.");
            Require(
                enemy.WorldEncounterId ==
                    "cheat_room_mixed_resonance" &&
                enemy.TriggerMode ==
                    WorldEncounterTriggerMode.Interaction &&
                enemy.PersistVictory,
                "The visible enemy configuration is incorrect.");
            Require(
                pickup.transform.Find("Pickup Visual") != null &&
                enemy.transform.Find("Enemy Visual") != null,
                "Exploration prototype visuals are missing.");
        }

        private static void ValidateExplorationSaveRoundTrip()
        {
            state.RestoreSave(new GameSaveData());
            Require(
                state.MarkPickupCollected("ROUND_TRIP_PICKUP") &&
                state.MarkEncounterDefeated(
                    "ROUND_TRIP_ENCOUNTER"),
                "Exploration state rejected valid identifiers.");

            var captured = new GameSaveData();
            captured.customData.Add(new SaveKeyValue
            {
                key = "test.unrelated",
                value = "kept"
            });
            state.CaptureSave(captured);
            GameSaveData cloned = GameSaveManager.Clone(captured);
            Require(
                HasCustomValue(
                    cloned,
                    "world.exploration.pickup.round_trip_pickup",
                    "1") &&
                HasCustomValue(
                    cloned,
                    "world.exploration.encounter.round_trip_encounter",
                    "1") &&
                HasCustomValue(cloned, "test.unrelated", "kept"),
                "Exploration custom data did not survive cloning.");

            state.RestoreSave(cloned);
            Require(
                state.IsPickupCollected("round_trip_pickup") &&
                state.IsEncounterDefeated("round_trip_encounter"),
                "Exploration state was not restored.");
            state.RestoreSave(new GameSaveData());
        }

        private static void ValidatePickup()
        {
            PlayerMotor player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            PlayerSpritePresenter presenter = player.GetComponentInChildren<PlayerSpritePresenter>();
            Require(presenter != null, "Player sprite presenter is missing.");
            presenter.ClearPose();
            SetLocale("en");
            Require(
                pickup.CanInteract(null) &&
                pickup.GetPrompt().StartsWith(
                    "Collect",
                    StringComparison.Ordinal),
                "The English pickup prompt is incorrect.");
            SetLocale("it");
            Require(
                pickup.GetPrompt().StartsWith(
                    "Raccogli",
                    StringComparison.Ordinal),
                "The Italian pickup prompt is incorrect.");
            SetLocale("en");

            int itemBefore =
                inventory.GetQuantity(pickup.ItemId);
            int bronzeBefore = inventory.Bronze;
            string collectedMessage = pickup.Interact(player.gameObject);
            Require(presenter.ActivePose == PlayerSpritePose.Pickup,
                "Successful pickup did not activate the pickup pose.");
            Require(
                pickup.IsCollected &&
                inventory.GetQuantity(pickup.ItemId) ==
                    itemBefore + pickup.ItemQuantity &&
                inventory.Bronze == bronzeBefore + pickup.Bronze &&
                collectedMessage.Contains(
                    "Collected",
                    StringComparison.Ordinal) &&
                !pickup.transform.Find("Pickup Visual")
                    .gameObject.activeSelf,
                "The pickup did not grant and persist its rewards.");

            int quantityAfter =
                inventory.GetQuantity(pickup.ItemId);
            int bronzeAfter = inventory.Bronze;
            presenter.ClearPose();
            pickup.Interact(player.gameObject);
            Require(presenter.ActivePose == PlayerSpritePose.None,
                "An already collected pickup activated a collection pose.");
            Require(
                inventory.GetQuantity(pickup.ItemId) == quantityAfter &&
                inventory.Bronze == bronzeAfter,
                "A collected pickup granted its rewards twice.");

            state.RestoreSave(new GameSaveData());
            inventory.RestoreSave(new GameSaveData());
            ItemDefinition definition =
                inventory.FindDefinition(pickup.ItemId);
            Require(definition != null,
                "The pickup item definition is missing.");
            inventory.AddItem(
                pickup.ItemId,
                definition.MaximumQuantity);
            int fullBronze = inventory.Bronze;
            string fullMessage = pickup.Interact(player.gameObject);
            Require(presenter.ActivePose == PlayerSpritePose.None,
                "A full inventory activated a collection pose.");
            Require(
                !pickup.IsCollected &&
                inventory.GetQuantity(pickup.ItemId) ==
                    definition.MaximumQuantity &&
                inventory.Bronze == fullBronze &&
                fullMessage.Contains(
                    "inventory space",
                    StringComparison.Ordinal),
                "A full inventory consumed or rewarded the pickup.");

            state.RestoreSave(new GameSaveData());
            inventory.RestoreSave(new GameSaveData());
        }

        private static void ValidateWorldEncounter()
        {
            Transform visual = enemy.transform.Find("Enemy Visual");
            Collider collider = enemy.GetComponent<Collider>();
            Require(
                visual != null &&
                visual.gameObject.activeSelf &&
                collider != null &&
                collider.enabled &&
                !enemy.IsDefeated,
                "The visible enemy did not begin available.");

            SetLocale("it");
            Require(
                enemy.GetPrompt().StartsWith(
                    "Affronta",
                    StringComparison.Ordinal),
                "The Italian encounter prompt is incorrect.");
            SetLocale("en");

            Require(
                string.IsNullOrEmpty(enemy.Interact(null)) &&
                CombatController.IsCombatActive,
                "The visible enemy did not start its encounter.");
            ForceCombatOutcome(CombatOutcome.Escaped);
            Require(
                combat.LastOutcomeResult?.Outcome ==
                    CombatOutcome.Escaped &&
                !enemy.IsDefeated &&
                visual.gameObject.activeSelf &&
                collider.enabled,
                "Escaping incorrectly removed the world enemy.");
            combat.ContinueAfterResultImmediate();

            Require(
                string.IsNullOrEmpty(enemy.Interact(null)) &&
                CombatController.IsCombatActive,
                "The enemy could not be engaged after escaping.");
            ForceCombatOutcome(CombatOutcome.Victory);
            Require(
                combat.LastOutcomeResult?.Outcome ==
                    CombatOutcome.Victory &&
                enemy.IsDefeated &&
                state.IsEncounterDefeated(enemy.WorldEncounterId) &&
                !visual.gameObject.activeSelf &&
                !collider.enabled,
                "Victory did not persistently remove the world enemy.");
            combat.ContinueAfterResultImmediate();

            var captured = new GameSaveData();
            state.CaptureSave(captured);
            state.RestoreSave(GameSaveManager.Clone(captured));
            Require(
                enemy.IsDefeated &&
                !visual.gameObject.activeSelf,
                "The defeated enemy returned after save restoration.");
            Require(
                state.ClearEncounterDefeated(
                    enemy.WorldEncounterId) &&
                !enemy.IsDefeated &&
                visual.gameObject.activeSelf &&
                collider.enabled,
                "Clearing the encounter state did not restore the enemy.");
        }

        private static void ForceCombatOutcome(
            CombatOutcome outcome)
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
            outcomeSetter.Invoke(
                combat.Session,
                new object[] { outcome });
            showResult.Invoke(combat, null);
        }

        private static bool HasCustomValue(
            GameSaveData save,
            string key,
            string value)
        {
            if (save?.customData == null)
            {
                return false;
            }
            for (int i = 0; i < save.customData.Count; i++)
            {
                SaveKeyValue entry = save.customData[i];
                if (entry != null &&
                    entry.key == key &&
                    entry.value == value)
                {
                    return true;
                }
            }
            return false;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0;
                 i < LocalizationSettings.AvailableLocales.Locales.Count;
                 i++)
            {
                Locale locale =
                    LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(
                        code,
                        StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException(
                "Missing locale: " + code);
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
                    "Exploration content test failed: " +
                    exception.GetBaseException().Message);
            }
        }

        private static void Cleanup()
        {
            if (CombatController.IsCombatActive && combat != null)
            {
                MethodInfo closeCombat =
                    typeof(CombatController).GetMethod(
                        "CloseCombat",
                        BindingFlags.Instance |
                        BindingFlags.NonPublic);
                closeCombat?.Invoke(combat, new object[] { false });
            }
            if (originalLocale != null &&
                LocalizationSettings.SelectedLocale != originalLocale)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            if (saveGuard != null)
            {
                UnityEngine.Object.Destroy(saveGuard);
                saveGuard = null;
            }
        }

        private static void Require(
            bool condition,
            string message)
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
            bool exitWhenFinished =
                SessionState.GetBool(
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
    }
}
