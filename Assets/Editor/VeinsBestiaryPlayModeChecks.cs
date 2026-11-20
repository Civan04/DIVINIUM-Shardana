using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class VeinsBestiaryPlayModeChecks
    {
        private const string Key = "divinium.veins_bestiary.verification.";
        private static double deadline;
        private static bool running;
        private static readonly FieldInfo Storage = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);

        static VeinsBestiaryPlayModeChecks()
        {
            EditorApplication.playModeStateChanged -= StateChanged;
            EditorApplication.playModeStateChanged += StateChanged;
        }

        public static void RunInIsolatedProject()
        {
            if (!CombatBalanceValidation.IsIsolatedProfile(Application.isBatchMode, Application.companyName, Application.productName))
                throw new InvalidOperationException("Use the isolated verification profile.");
            SessionState.SetBool(Key + "running", true);
            SessionState.EraseString(Key + "error");
            SessionState.SetBool(Key + "had_slot", PlayerPrefs.HasKey(GameSaveManager.ActiveSlotPreferenceKey));
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            string directory = Path.Combine(Path.GetTempPath(), "divinium-veins-playmode-" + Guid.NewGuid().ToString("N"));
            SessionState.SetString(Key + "directory", directory);
            Directory.CreateDirectory(directory);
            Storage.SetValue(null, new GameSaveStorage(directory));
            Require(GameSaveManager.CreateNewGame(0, GameSaveData.CheatRoomSceneName, "Veins verification") != null,
                "Could not create the private verification save.");
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var session = new SerializedObject(Object.FindFirstObjectByType<GameSaveSession>());
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                session.FindProperty(field).boolValue = false;
            session.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.EnterPlaymode();
        }

        private static void StateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Storage.SetValue(null, new GameSaveStorage(SessionState.GetString(Key + "directory", "")));
                GameSaveManager.ActiveSlotIndex = 0;
                deadline = EditorApplication.timeSinceStartup + 90;
                running = false;
                EditorApplication.update -= Tick; EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                string error = SessionState.GetString(Key + "error", "");
                Storage.SetValue(null, null);
                if (SessionState.GetBool(Key + "had_slot", false)) GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
                else { PlayerPrefs.DeleteKey(GameSaveManager.ActiveSlotPreferenceKey); PlayerPrefs.Save(); }
                string directory = SessionState.GetString(Key + "directory", "");
                if (directory.Contains("divinium-veins-playmode-") && Directory.Exists(directory)) Directory.Delete(directory, true);
                SessionState.EraseBool(Key + "running");
                if (string.IsNullOrEmpty(error)) Debug.Log("VEINS BESTIARY PLAY MODE PASSED: 60 native routes and durable failure/retry/reload/legacy receipt probes. No new dungeon traversal or hardware input test.");
                else Debug.LogError("VEINS BESTIARY PLAY MODE FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            if (running || !EditorApplication.isPlaying) return;
            try
            {
                var save = Object.FindFirstObjectByType<GameSaveSession>();
                if (save == null || !save.IsReady)
                {
                    if (EditorApplication.timeSinceStartup > deadline)
                        throw new TimeoutException("CheatRoom save services were not ready: " +
                            (save == null ? "session missing" : save.InitializationState + ": " + save.InitializationError));
                    return;
                }
                if (save.CurrentSave == null) Require(save.LoadActiveSlot(), "Could not load the private verification slot.");
                running = true;
                var report = VeinsBestiaryValidation.BuildReport(4);
                Directory.CreateDirectory("Library/VeinsBestiary");
                File.WriteAllText("Library/VeinsBestiary/playmode.json", JsonUtility.ToJson(report, true));
                Require(report.passed, string.Join("\n", report.errors.Take(8)));
                VerifyDurableReplacement(save);
                EditorApplication.ExitPlaymode();
            }
            catch (Exception exception)
            {
                running = true;
                SessionState.SetString(Key + "error", exception.ToString());
                EditorApplication.ExitPlaymode();
            }
        }

        private static void VerifyDurableReplacement(GameSaveSession save)
        {
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var combat = Object.FindFirstObjectByType<CombatController>();
            var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>(VeinsBestiaryContentBuilder.CatalogPath);
            var encounter = content.FindEncounter(VeinsBestiaryContentBuilder.LegacySlotId);
            var baseline = new GameSaveData { party = new PartySaveData {
                activeCharacterIds = new List<string> { "kaelo", "jonah" }, members = new[] { "kaelo", "jonah" }.Select(id =>
                    new PartyMemberSaveData { characterId = id, isAvailable = true, level = 3,
                        currentHealth = party.FindDefinition(id).CalculateStats(3).maxHealth }).ToList() } };
            party.RestoreSave(baseline);
            inventory.RestoreSave(new GameSaveData { bronze = 100 });
            world.RestoreSave(new GameSaveData());
            // A deliberately full unique-item stack exercises the existing deferred-reward path.
            inventory.AddItem("white_fragment", 1);
            Require(save.SaveNow(), "Could not persist the pre-battle fixture.");
            string path = GameSaveManager.GetSaveSlotPath(save.ActiveSlotIndex);
            string original = File.ReadAllText(path);
            var sourceObject = new GameObject("Private Veins reward source");
            var source = sourceObject.AddComponent<WorldEncounterActor>();
            source.Configure(VeinsBestiaryContentBuilder.LegacySlotId, encounter, WorldEncounterTriggerMode.Interaction, true, world, combat);
            Require(source.TryBeginEncounter(), "The real world source could not start the new encounter.");
            var battle = combat.Session;
            Require(battle != null, "The combat session was not created.");
            foreach (var actor in battle.Party)
                Require(battle.TryQueuePlayerAction(new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend), out _), "Could not prepare the transaction fixture.");
            Require(battle.PrepareRound(), "Could not prepare the transaction round."); battle.BeginResolution();
            foreach (var enemy in battle.Enemies) enemy.ApplyDamage(enemy.MaximumHealth);
            battle.FinishRound();
            Require(battle.Outcome == CombatOutcome.Victory, "The transaction fixture has no victory.");
            string temporary = path + ".tmp";
            Directory.CreateDirectory(temporary);
            var failed = CombatOutcomeCommitter.Commit(battle, encounter, party, inventory, saveSession: save,
                encounterSource: source, savingOwner: combat);
            Require(!failed.CommitSucceeded && File.ReadAllText(path) == original && inventory.Bronze == 100 &&
                inventory.PendingRewards.Count == 0 && !world.IsEncounterDefeated(source.WorldEncounterId) &&
                party.Members.All(member => member.level == 3 && member.experience == 0), "The failed disk write left partial rewards.");
            Directory.Delete(temporary);
            var success = CombatOutcomeCommitter.Commit(battle, encounter, party, inventory, saveSession: save,
                encounterSource: source, savingOwner: combat);
            Require(success.CommitSucceeded && success.SaveSucceeded, success.CommitError ?? "Reward retry failed.");
            Require(inventory.Bronze == 136 && inventory.PendingRewards.Single().itemId == "white_fragment" &&
                inventory.PendingRewards.Single().quantity == 1 && world.IsEncounterDefeated(source.WorldEncounterId), "Retry did not persist the whole replacement reward.");
            Require(ReferenceEquals(success, CombatOutcomeCommitter.Commit(battle, encounter, party, inventory,
                saveSession: save, encounterSource: source, savingOwner: combat)), "An outcome committed twice.");
            var reloaded = GameSaveManager.Load(save.ActiveSlotIndex);
            Require(reloaded != null && reloaded.bronze == 136 &&
                reloaded.customData.Any(entry => entry.key == "save.commit.world_encounter." + source.WorldEncounterId && entry.value == "1") &&
                reloaded.customData.Any(entry => entry.key == "inventory.pending_reward.white_fragment" && entry.value == "1"), "The disk snapshot lost the receipt or pending reward.");
            reloaded.customData.RemoveAll(entry => entry.key == "world.exploration.encounter." + source.WorldEncounterId);
            world.RestoreSave(reloaded); inventory.RestoreSave(reloaded);
            Require(source.IsDefeated && inventory.PendingRewards.Single().quantity == 1 && inventory.Bronze == 136,
                "Receipt-only recovery recreated or lost the reward.");
            var old = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset")
                .FindEncounter(VeinsBestiaryContentBuilder.LegacySlotId);
            source.Configure(source.WorldEncounterId, old, WorldEncounterTriggerMode.Interaction, true, world, combat);
            Require(source.IsDefeated && !source.CanBeginEncounter, "The legacy source reopened the same reward slot.");
            Debug.Log("VEINS DURABLE REWARD VERIFIED: real world source and storage, intentionally forced transaction outcome, failed disk write rolled back, retry/receipt/deferred unique item preserved. Numeric routes use real actions separately.");
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
