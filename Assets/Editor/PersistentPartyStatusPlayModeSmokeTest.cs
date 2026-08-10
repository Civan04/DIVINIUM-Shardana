using System;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class PersistentPartyStatusPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.persistent_party_status_smoke.running";
        private const string ErrorKey =
            "divinium.persistent_party_status_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.persistent_party_status_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static PartyRosterComponent party;
        private static InventorySaveComponent inventory;
        private static GameProgressSaveComponent progress;
        private static InnService inn;
        private static InnInteractable innInteractable;
        private static CombatController combat;
        private static CombatEncounterInteractable encounter;
        private static GameMenuController gameMenu;
        private static Locale originalLocale;
        private static int frame;

        static PersistentPartyStatusPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Combat/Run Persistent Party Status Smoke Test")]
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
                        ? "Persistent Party status smoke test passed."
                        : "Persistent Party status smoke test failed: " +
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
                        GameSaveSession>(
                        FindObjectsInactive.Include);
                party =
                    UnityEngine.Object.FindFirstObjectByType<
                        PartyRosterComponent>(
                        FindObjectsInactive.Include);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                        FindObjectsInactive.Include);
                progress =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
                inn =
                    UnityEngine.Object.FindFirstObjectByType<InnService>(
                        FindObjectsInactive.Include);
                innInteractable =
                    UnityEngine.Object.FindFirstObjectByType<
                        InnInteractable>(
                        FindObjectsInactive.Include);
                combat =
                    UnityEngine.Object.FindFirstObjectByType<
                        CombatController>(
                        FindObjectsInactive.Include);
                encounter =
                    UnityEngine.Object.FindFirstObjectByType<
                        CombatEncounterInteractable>(
                        FindObjectsInactive.Include);
                gameMenu =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameMenuController>(
                        FindObjectsInactive.Include);

                Require(saveSession != null,
                    "GameSaveSession is missing.");
                saveGuard = new GameObject(
                    "Persistent Status Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;

                Require(
                    party != null &&
                    inventory != null &&
                    progress != null &&
                    inn != null &&
                    innInteractable?.City != null &&
                    combat != null &&
                    encounter?.Encounter != null &&
                    gameMenu != null,
                    "Gameplay is missing a persistent-status test dependency.");

                party.ConfigureCombatContentCatalog(
                    combat.ContentCatalog);
                party.RestoreSave(
                    new GameSaveData
                    {
                        party = new PartySaveData()
                    });
                inventory.RestoreSave(new GameSaveData());
                progress.RestoreSave(new GameSaveData());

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
            CombatContentCatalog catalog = combat.ContentCatalog;
            Require(catalog != null,
                "Combat content catalog is missing.");
            for (int i = 0; i < catalog.Statuses.Count; i++)
            {
                StatusDefinition status = catalog.Statuses[i];
                bool shouldPersist =
                    status.Category == StatusCategory.Negative &&
                    status.DispelGroup == StatusDispelGroup.Common;
                Require(
                    (status.Persistence ==
                     StatusPersistence.BetweenBattles) ==
                    shouldPersist,
                    "Status persistence is incorrect for " +
                    status.StatusId + ".");
            }

            StatusDefinition bleeding =
                catalog.FindStatus("bleeding");
            StatusDefinition exposed =
                catalog.FindStatus("exposed");
            Require(
                bleeding != null &&
                exposed != null &&
                bleeding.Persistence ==
                    StatusPersistence.BetweenBattles,
                "Persistent test statuses are unavailable.");

            PartyMemberSaveData kaelo = party.FindMember("kaelo");
            PartyMemberSaveData jonah = party.FindMember("jonah");
            Require(
                kaelo != null &&
                jonah != null &&
                party.ActiveCharacterIds.Count >= 2,
                "The starting Party is incomplete.");

            party.ReplacePersistentStatuses(
                kaelo.characterId,
                Statuses(("bleeding", 1f, 3)));
            var captured = new GameSaveData();
            party.CaptureSave(captured);
            captured.EnsureDefaults();
            Require(
                captured.schemaVersion ==
                    GameSaveData.CurrentSchemaVersion &&
                captured.schemaVersion == 6 &&
                FindSavedMember(captured, "kaelo")
                    ?.statuses.Count == 1,
                "Persistent status was not captured in schema 6.");

            GameSaveData cloned = GameSaveManager.Clone(captured);
            PartyMemberSaveData clonedKaelo =
                FindSavedMember(cloned, "kaelo");
            Require(
                clonedKaelo?.statuses.Count == 1 &&
                clonedKaelo.statuses[0].statusId == "bleeding",
                "Persistent status did not survive JSON cloning.");
            clonedKaelo.statuses[0].statusId = "changed";
            Require(
                FindSavedMember(captured, "kaelo")
                    .statuses[0].statusId == "bleeding",
                "Persistent status save data was shallow-cloned.");
            party.RestoreSave(captured);
            kaelo = party.FindMember("kaelo");
            jonah = party.FindMember("jonah");

            ValidateExplorationItems(kaelo);
            ValidateInnRecovery(kaelo);
            ValidateCombatRoundTrip(kaelo, jonah, bleeding);
            ValidateLocalizedConditionText(jonah);
        }

        private static void ValidateExplorationItems(
            PartyMemberSaveData member)
        {
            ConsumableItemDefinition clearInfusion =
                inventory.FindDefinition("clear_infusion")
                    as ConsumableItemDefinition;
            ConsumableItemDefinition purifiedSalt =
                inventory.FindDefinition("purified_salt")
                    as ConsumableItemDefinition;
            Require(
                clearInfusion != null &&
                purifiedSalt != null,
                "Status recovery items are missing.");

            inventory.AddItem(clearInfusion.ItemId, 2);
            int clearBefore =
                inventory.GetQuantity(clearInfusion.ItemId);
            Require(
                ExplorationItemUseService.TryUse(
                    clearInfusion,
                    member.characterId,
                    inventory,
                    party) == ExplorationItemUseResult.Success &&
                party.CountPersistentStatuses(
                    member.characterId,
                    StatusDispelGroup.Common) == 0 &&
                inventory.GetQuantity(clearInfusion.ItemId) ==
                    clearBefore - 1,
                "Clear Infusion did not remove one persistent status.");

            int unusedQuantity =
                inventory.GetQuantity(clearInfusion.ItemId);
            Require(
                ExplorationItemUseService.TryUse(
                    clearInfusion,
                    member.characterId,
                    inventory,
                    party) ==
                    ExplorationItemUseResult.NoRemovableStatus &&
                inventory.GetQuantity(clearInfusion.ItemId) ==
                    unusedQuantity,
                "An unusable Clear Infusion was consumed.");

            party.ReplacePersistentStatuses(
                member.characterId,
                Statuses(
                    ("bleeding", 1f, 2),
                    ("exposed", 1f, 2)));
            inventory.AddItem(purifiedSalt.ItemId, 1);
            Require(
                ExplorationItemUseService.TryUse(
                    purifiedSalt,
                    member.characterId,
                    inventory,
                    party) == ExplorationItemUseResult.Success &&
                party.CountPersistentStatuses(
                    member.characterId,
                    StatusDispelGroup.Common) == 0,
                "Purified Salt did not remove every common status.");
        }

        private static void ValidateInnRecovery(
            PartyMemberSaveData member)
        {
            party.SetCurrentHealth(member.characterId, 0);
            party.ReplacePersistentStatuses(
                member.characterId,
                Statuses(("bleeding", 1f, 2)));
            progress.UnlockFlag(
                innInteractable.City.AllianceProgressFlag);

            InnRestResult result =
                inn.TryRest(innInteractable.City);
            Require(
                result.Status == InnRestStatus.Rested &&
                result.WasFree &&
                result.RestoredHealth > 0 &&
                result.RemovedStatuses == 1 &&
                member.currentHealth ==
                    party.GetMaximumHealth(member) &&
                member.statuses.Count == 0,
                "The inn did not revive and fully recover the Party.");
            Require(
                inn.TryRest(innInteractable.City).Status ==
                    InnRestStatus.AlreadyRested,
                "A fully recovered Party was charged again.");
        }

        private static void ValidateCombatRoundTrip(
            PartyMemberSaveData kaelo,
            PartyMemberSaveData jonah,
            StatusDefinition bleeding)
        {
            party.ReplacePersistentStatuses(
                kaelo.characterId,
                Statuses(("bleeding", 1f, 3)));
            party.ReplacePersistentStatuses(
                jonah.characterId,
                Statuses(("bleeding", 1f, 2)));
            Require(
                combat.StartEncounter(
                    encounter.Encounter,
                    encounter.gameObject),
                "Combat could not start for the persistence test.");

            CombatantState kaeloCombatant =
                FindCombatant(combat.Session, "kaelo");
            CombatantState jonahCombatant =
                FindCombatant(combat.Session, "jonah");
            Require(
                kaeloCombatant?.FindStatus(bleeding.StatusId) != null &&
                jonahCombatant?.FindStatus(bleeding.StatusId) != null,
                "Saved statuses were not restored into combat.");

            kaeloCombatant.ApplyDamage(
                kaeloCombatant.MaximumHealth * 10);
            Require(
                kaeloCombatant.IsDefeated &&
                kaeloCombatant.FindStatus(bleeding.StatusId) == null,
                "KO did not clear common battle statuses.");

            PropertyInfo outcomeProperty =
                typeof(CombatSession).GetProperty(
                    nameof(CombatSession.Outcome),
                    BindingFlags.Instance |
                    BindingFlags.Public);
            MethodInfo outcomeSetter =
                outcomeProperty?.GetSetMethod(true);
            Require(outcomeSetter != null,
                "Combat outcome test hook is unavailable.");
            outcomeSetter.Invoke(
                combat.Session,
                new object[] { CombatOutcome.Escaped });

            CombatOutcomeCommitResult result =
                CombatOutcomeCommitter.Commit(
                    combat.Session,
                    encounter.Encounter,
                    party,
                    inventory);
            Require(
                result.Outcome == CombatOutcome.Escaped &&
                kaelo.currentHealth == 1 &&
                kaelo.statuses.Count == 0 &&
                jonah.statuses.Count == 1 &&
                jonah.statuses[0].statusId == "bleeding",
                "Escape did not apply the canonical KO/status rules.");

            MethodInfo closeCombat =
                typeof(CombatController).GetMethod(
                    "CloseCombat",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);
            Require(closeCombat != null,
                "Combat cleanup test hook is unavailable.");
            closeCombat.Invoke(combat, new object[] { false });
        }

        private static void ValidateLocalizedConditionText(
            PartyMemberSaveData member)
        {
            MethodInfo buildSuffix =
                typeof(GameMenuController).GetMethod(
                    "BuildConditionSuffix",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic);
            Require(buildSuffix != null,
                "Party condition UI formatter is unavailable.");

            SetLocale("en");
            string english = buildSuffix.Invoke(
                gameMenu,
                new object[] { member, true, 3 }) as string;
            Require(
                english != null &&
                english.Contains("Conditions", StringComparison.Ordinal) &&
                english.Contains("Bleeding", StringComparison.Ordinal),
                "English Party condition text is incorrect.");

            SetLocale("it");
            string italian = buildSuffix.Invoke(
                gameMenu,
                new object[] { member, true, 3 }) as string;
            Require(
                italian != null &&
                italian.Contains("Condizioni", StringComparison.Ordinal) &&
                italian.Contains("Sanguinamento", StringComparison.Ordinal),
                "Italian Party condition text is incorrect.");
            SetLocale("en");
        }

        private static List<PartyStatusSaveData> Statuses(
            params (string id, float strength, int rounds)[] values)
        {
            var statuses = new List<PartyStatusSaveData>();
            for (int i = 0; i < values.Length; i++)
            {
                statuses.Add(new PartyStatusSaveData
                {
                    statusId = values[i].id,
                    strength = values[i].strength,
                    remainingRounds = values[i].rounds
                });
            }
            return statuses;
        }

        private static PartyMemberSaveData FindSavedMember(
            GameSaveData save,
            string characterId)
        {
            if (save?.party?.members == null)
            {
                return null;
            }
            return save.party.members.Find(member =>
                member != null &&
                string.Equals(
                    member.characterId,
                    characterId,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static CombatantState FindCombatant(
            CombatSession session,
            string characterId)
        {
            if (session == null)
            {
                return null;
            }
            for (int i = 0; i < session.Party.Count; i++)
            {
                CombatantState combatant = session.Party[i];
                if (string.Equals(
                        combatant.DefinitionId,
                        characterId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return combatant;
                }
            }
            return null;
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
                    "Persistent Party status test failed: " +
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
