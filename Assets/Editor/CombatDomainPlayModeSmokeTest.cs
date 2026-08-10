using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatDomainPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.combat_domain_smoke.running";
        private const string ErrorKey = "divinium.combat_domain_smoke.error";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static Locale originalLocale;
        private static int frame;

        static CombatDomainPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Game Data/Run Combat Domain Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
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
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Combat domain Play Mode smoke test passed."
                        : "Combat domain Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                LocalizationSettings.InitializationOperation.WaitForCompletion();
                originalLocale = LocalizationSettings.SelectedLocale;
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
                if (++frame < 4)
                {
                    return;
                }

                RunAssertions();
                Cleanup();
                EditorApplication.update -= Tick;
                EditorApplication.ExitPlaymode();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void RunAssertions()
        {
            InventorySaveComponent inventory = UnityEngine.Object.FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
            QuestLogSaveComponent questLog = UnityEngine.Object.FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
            PartyRosterComponent party = UnityEngine.Object.FindFirstObjectByType<PartyRosterComponent>(
                FindObjectsInactive.Include);
            QuestRewardCoordinator rewardCoordinator =
                UnityEngine.Object.FindFirstObjectByType<QuestRewardCoordinator>(
                    FindObjectsInactive.Include);

            Require(inventory != null && inventory.Catalog != null, "Gameplay inventory or ItemCatalog is missing.");
            Require(questLog != null && questLog.Catalog != null, "Gameplay quest log or QuestCatalog is missing.");
            Require(party != null && party.CharacterCatalog != null, "Gameplay party or CharacterCatalog is missing.");
            Require(rewardCoordinator != null, "Quest reward coordinator is missing.");
            Require(inventory.Catalog.Items.Count == 31, "ItemCatalog should contain 14 consumables and 17 Talismans.");
            Require(party.CharacterCatalog.Characters.Count == 5, "CharacterCatalog should contain five controllable characters.");
            Require(inventory.Catalog.IsValid(out string itemCatalogError), itemCatalogError);
            Require(party.CharacterCatalog.IsValid(out string characterCatalogError), characterCatalogError);

            CharacterDefinition kaelo = party.CharacterCatalog.Find("kaelo");
            CharacterDefinition jonah = party.CharacterCatalog.Find("jonah");
            Require(kaelo != null && jonah != null, "Starting party definitions are missing.");
            Require(kaelo.CalculateStats(1).maxHealth == 118 && kaelo.CalculateStats(30).attack == 91,
                "Kaelo's canonical stat curve was not generated correctly.");
            Require(kaelo.Techniques.Count == 4, "Kaelo should have four permanent Techniques.");
            TechniqueDefinition hunt = FindTechnique(kaelo, "kaelo.hunt_in_the_dark");
            Require(hunt != null && hunt.Hits.Count == 2, "Hunt in the Dark should contain two typed hits.");
            Require(hunt.Hits[0].DamageType == DamageType.Physical &&
                    hunt.Hits[1].DamageType == DamageType.Demonic,
                "Hunt in the Dark lost its Physical/Demonic split.");

            SetLocale("en");
            Require(kaelo.RoleName.Resolve() == "Tactical Attacker", "English GameData localization is unavailable.");
            SetLocale("it");
            Require(kaelo.RoleName.Resolve() == "Attaccante tattico", "Italian GameData localization is unavailable.");

            inventory.RestoreSave(new GameSaveData());
            party.RestoreSave(new GameSaveData { party = new PartySaveData() });
            questLog.RestoreSave(new GameSaveData());
            var preCombatQuestSave = new GameSaveData
            {
                schemaVersion = 2,
                trackedQuestId = "prototype_orientation",
                quests = new List<QuestSaveData>
                {
                    new QuestSaveData
                    {
                        questId = "prototype_orientation",
                        state = QuestSaveState.Active
                    },
                    new QuestSaveData
                    {
                        questId = "prototype_weather_trials",
                        state = QuestSaveState.Active
                    }
                }
            };
            questLog.RestoreSave(preCombatQuestSave);
            Require(
                questLog.FindQuest("prototype_combat_trials") != null &&
                questLog.TrackedQuestId == "prototype_orientation",
                "Existing saves did not receive the new starting mission safely.");
            questLog.RestoreSave(new GameSaveData());
            Require(party.ActiveCharacterIds.Count == 2 &&
                    party.ActiveCharacterIds[0] == "kaelo" &&
                    party.ActiveCharacterIds[1] == "jonah",
                "New-game party should begin with Kaelo and Jonah.");

            Require(inventory.TryAddItem("linen_bandage", 25, out int acceptedBandages, out int bandageOverflow),
                "Could not add a canonical consumable.");
            Require(acceptedBandages == 20 && bandageOverflow == 5 && inventory.GetQuantity("linen_bandage") == 20,
                "Common item stack limit was not enforced.");
            Require(!inventory.TryAddItem("linen_bandage", 1, out _, out int fullStackOverflow) &&
                    fullStackOverflow == 1,
                "A full stack accepted another item.");
            Require(!inventory.TryAddItem("unknown_item", 1, out _, out _),
                "Catalog-backed inventory accepted an unknown item.");

            inventory.AddBronze(500);
            Require(inventory.TrySpendBronze(110) && inventory.Bronze == 390,
                "Bronze spending did not produce the expected balance.");
            Require(!inventory.TrySpendBronze(500), "Inventory allowed overspending Bronze.");

            Require(inventory.TryAddItem("salt_crystal", 1, out int acceptedTalisman, out _) &&
                    acceptedTalisman == 1,
                "Could not add the canonical test Talisman.");
            Require(party.TryEquipTalisman("kaelo", "salt_crystal", inventory),
                "Kaelo could not equip an owned Talisman.");
            Require(!party.TryEquipTalisman("jonah", "salt_crystal", inventory),
                "The same Talisman copy was assigned to two party members.");
            Require(party.SetCurrentHealth("kaelo", 50), "Could not set persistent party HP.");

            QuestCatalog runtimeQuestCatalog = BuildRuntimeQuestCatalog();
            questLog.Configure(runtimeQuestCatalog);
            QuestSaveData quest = questLog.GetOrCreateQuest("prototype.main_path");
            Require(quest != null && quest.objectives.Count == 1, "Quest did not initialize its objective state.");
            Require(questLog.TrackQuest(quest.questId), "Active quest could not be tracked.");
            IReadOnlyList<QuestObjectiveProgressChange> progressChanges =
                questLog.ApplyObjectiveEvent(
                    QuestObjectiveKind.DefeatEnemy,
                    "training_sentinel",
                    2);
            Require(progressChanges.Count == 1 &&
                    quest.progressPercent == 67,
                "Typed quest objective progress was not calculated correctly.");

            var captured = new GameSaveData();
            inventory.CaptureSave(captured);
            party.CaptureSave(captured);
            questLog.CaptureSave(captured);
            captured.EnsureDefaults();
            Require(captured.schemaVersion == GameSaveData.CurrentSchemaVersion,
                "Captured save did not use the current schema.");
            Require(captured.bronze == 390 && captured.trackedQuestId == quest.questId,
                "Economy or tracked quest was not captured.");
            Require(captured.party.members.Count == 2 &&
                    captured.party.members.Find(member => member.characterId == "kaelo").currentHealth == 50,
                "Party HP was not captured.");

            inventory.SetBronze(0);
            inventory.RemoveItem("linen_bandage", 20);
            party.SetCurrentHealth("kaelo", 1);
            party.TryEquipTalisman("kaelo", string.Empty, inventory);
            questLog.SetQuestState(quest.questId, QuestSaveState.Completed);

            inventory.RestoreSave(captured);
            party.RestoreSave(captured);
            questLog.RestoreSave(captured);
            Require(inventory.Bronze == 390 && inventory.GetQuantity("linen_bandage") == 20,
                "Inventory save round trip failed.");
            Require(party.FindMember("kaelo").currentHealth == 50 &&
                    party.FindMember("kaelo").equippedTalismanId == "salt_crystal",
                "Party save round trip failed.");
            Require(questLog.TrackedQuestId == quest.questId &&
                    questLog.FindQuest(quest.questId).progressPercent == 67,
                "Quest save round trip failed.");

            string serialized = JsonUtility.ToJson(captured);
            GameSaveData deserialized = JsonUtility.FromJson<GameSaveData>(serialized);
            deserialized.EnsureDefaults();
            Require(deserialized.schemaVersion == GameSaveData.CurrentSchemaVersion &&
                    deserialized.party.members.Count == 2 &&
                    deserialized.bronze == 390,
                "The current save schema did not survive JSON serialization.");

            var legacy = new GameSaveData
            {
                schemaVersion = 1,
                party = null,
                player = new PlayerSaveData
                {
                    playerId = "player",
                    level = 4,
                    experience = 123,
                    currentHealth = 42,
                    maxHealth = 140
                }
            };
            legacy.EnsureDefaults();
            Require(legacy.schemaVersion == GameSaveData.CurrentSchemaVersion &&
                    legacy.party.members.Count == 1,
                "Legacy save did not migrate to the current schema.");
            PartyMemberSaveData migratedKaelo = legacy.party.members[0];
            Require(migratedKaelo.characterId == "kaelo" && migratedKaelo.level == 4 &&
                    migratedKaelo.currentHealth == 42,
                "Legacy player data was not migrated to Kaelo.");

            IReadOnlyList<QuestObjectiveProgressChange> completionChanges =
                questLog.ApplyObjectiveEvent(
                    QuestObjectiveKind.DefeatEnemy,
                    "training_sentinel");
            Require(completionChanges.Count == 1 &&
                    completionChanges[0].QuestCompleted,
                "The typed event did not complete the mission.");
            IReadOnlyList<QuestRewardGrantResult> granted =
                rewardCoordinator.ClaimPendingRewards(false);
            Require(granted.Count == 1 &&
                    granted[0].Bronze == 40 &&
                    granted[0].ExperiencePerMember > 0 &&
                    inventory.Bronze == 430,
                "Mission rewards were not granted through the shared coordinator.");
            Require(
                questLog.FindQuest(quest.questId).rewardsClaimed &&
                rewardCoordinator.ClaimPendingRewards(false).Count == 0 &&
                inventory.Bronze == 430,
                "Mission rewards could be claimed more than once.");

            UnityEngine.Object.DestroyImmediate(runtimeQuestCatalog);
        }

        private static QuestCatalog BuildRuntimeQuestCatalog()
        {
            var objective = new QuestObjectiveDefinition();
            objective.Configure(
                "reach_gate",
                "Reach the gate.",
                "Raggiungi la porta.",
                3,
                "prototype.gate",
                QuestObjectiveKind.DefeatEnemy,
                "training_sentinel");
            var rewards = new QuestRewardDefinition();
            rewards.Configure(0, 0.2f, 40, Array.Empty<QuestItemReward>());
            QuestDefinition definition = ScriptableObject.CreateInstance<QuestDefinition>();
            definition.Configure(
                "prototype.main_path",
                QuestCategory.Main,
                "The Main Path",
                "Il cammino principale",
                "Reach the gate and inspect it.",
                "Raggiungi la porta e ispezionala.",
                "Prototype Room",
                "Stanza prototipo",
                1,
                new[] { objective },
                rewards);
            QuestCatalog catalog = ScriptableObject.CreateInstance<QuestCatalog>();
            catalog.Configure(new[] { definition });
            return catalog;
        }

        private static TechniqueDefinition FindTechnique(CharacterDefinition character, string techniqueId)
        {
            for (int i = 0; i < character.Techniques.Count; i++)
            {
                TechniqueDefinition technique = character.Techniques[i];
                if (technique != null && technique.TechniqueId == techniqueId)
                {
                    return technique;
                }
            }
            return null;
        }

        private static void SetLocale(string code)
        {
            IReadOnlyList<Locale> locales = LocalizationSettings.AvailableLocales.Locales;
            for (int i = 0; i < locales.Count; i++)
            {
                if (locales[i].Identifier.Code.StartsWith(code, StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locales[i];
                    return;
                }
            }
            throw new InvalidOperationException("Missing locale: " + code);
        }

        private static void Fail(Exception exception)
        {
            Cleanup();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Cleanup()
        {
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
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
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
