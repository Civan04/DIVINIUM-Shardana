using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ProgressionLevel100Tests
    {
        private readonly List<Object> temporary = new List<Object>();
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CharacterDefinition Character(string id) => Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
        private static CombatBalanceProfile Balance => Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
        private T Track<T>(T value) where T : Object { temporary.Add(value); return value; }

        [TearDown]
        public void Cleanup()
        {
            foreach (var value in temporary) Object.DestroyImmediate(value);
            temporary.Clear();
        }

        private static int[] Values(CombatStatBlock s) => new[] { s.maxHealth, s.attack, s.defense, s.technique, s.speed, s.accuracy, s.evasion };

        [TestCase("kaelo")]
        [TestCase("jonah")]
        [TestCase("arua")]
        [TestCase("silar")]
        [TestCase("tiria")]
        public void AllThirtyLegacyLevelsKeepTheirExactStats(string id)
        {
            var definition = Character(id);
            var start = Values(definition.LevelOneStats); var end = Values(definition.LevelThirtyStats);
            for (int level = 1; level <= 30; level++)
            {
                float t = (level - 1) / 29f;
                var expected = start.Select((value, axis) => Mathf.RoundToInt(Mathf.Lerp(value, end[axis], t))).ToArray();
                Assert.That(Values(definition.CalculateStats(level)), Is.EqualTo(expected), id + " level " + level);
            }
        }

        [TestCase("kaelo")]
        [TestCase("jonah")]
        [TestCase("arua")]
        [TestCase("silar")]
        [TestCase("tiria")]
        public void HighLevelGrowthIsMonotonicWithoutExtrapolatingHitProbabilities(string id)
        {
            var definition = Character(id); var anchor = Values(definition.CalculateStats(30)); var previous = anchor;
            for (int level = 31; level <= 100; level++)
            {
                var current = Values(definition.CalculateStats(level));
                for (int axis = 0; axis < current.Length; axis++) Assert.That(current[axis], Is.GreaterThanOrEqualTo(previous[axis]));
                Assert.That(current.Skip(5), Is.EqualTo(anchor.Skip(5)));
                previous = current;
            }
            Assert.That(previous[0], Is.GreaterThan(anchor[0]));
            Assert.That(Values(definition.CalculateStats(int.MaxValue)), Is.EqualTo(previous));
            Assert.That(Values(definition.CalculateStats(int.MinValue)), Is.EqualTo(Values(definition.LevelOneStats)));
        }

        [Test]
        public void AuthoredHundredAnchorOnlyChangesTheHighLevelSegment()
        {
            var definition = Track(Object.Instantiate(Character("kaelo")));
            var old = Enumerable.Range(1, 30).Select(level => Values(definition.CalculateStats(level))).ToArray();
            var anchor = definition.LevelThirtyStats;
            var endpoint = new CombatStatBlock { maxHealth = 1200, attack = 300, defense = 210, technique = 240, speed = 250, accuracy = 115, evasion = 23 };
            definition.ConfigureHighLevelStats(endpoint);
            for (int level = 1; level <= 30; level++) Assert.That(Values(definition.CalculateStats(level)), Is.EqualTo(old[level - 1]));
            Assert.That(Values(definition.CalculateStats(100)), Is.EqualTo(Values(endpoint)));
            Assert.That(Values(definition.CalculateStats(65)), Is.EqualTo(Values(anchor).Select((value, axis) =>
                Mathf.RoundToInt(Mathf.Lerp(value, Values(endpoint)[axis], .5f))).ToArray()));
            definition.ConfigureHighLevelStats(default);
            Assert.That(Values(definition.CalculateStats(100)), Is.EqualTo(Values(anchor)));
        }

        [Test]
        public void ExperienceFormulaAndCombatRulesAreUnchangedBelowTheNewCap()
        {
            Assert.That(Balance.MaximumLevel, Is.EqualTo(100));
            for (int level = 1; level < 100; level++)
                Assert.That(Balance.ExperienceToNextLevel(level), Is.EqualTo(Mathf.RoundToInt(45f + 18f * level + 2.5f * level * level)));
            Assert.That(Balance.ExperienceToNextLevel(100), Is.Zero);
            Assert.That(Balance.ExperienceToNextLevel(int.MaxValue), Is.Zero);
            Assert.That(Balance.ExperienceToNextLevel(int.MinValue), Is.EqualTo(Balance.ExperienceToNextLevel(1)));
            Assert.That(Balance.MaximumEnergy, Is.EqualTo(100)); Assert.That(Balance.BattleStartEnergy, Is.EqualTo(30));
            Assert.That(Balance.MaximumCombatantsPerSide, Is.EqualTo(4));
        }

        private PartyRosterComponent Roster(int level, int health = 17, string id = "kaelo", CombatBalanceProfile balance = null)
        {
            var go = Track(new GameObject("progression fixture"));
            var roster = go.AddComponent<PartyRosterComponent>();
            roster.Configure(Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"), balance ?? Balance, new[] { id });
            roster.ConfigureCombatContentCatalog(Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset"));
            roster.RestoreSave(Save(level, health, id));
            return roster;
        }

        private static GameSaveData Save(int level, int health, string id = "kaelo") => new GameSaveData
        {
            sceneName = GameSaveData.CheatRoomSceneName, slotIndex = 0,
            bronze = 321, playtimeSeconds = 901.5,
            unlockedFlags = new List<string> { "fixture.progression" },
            party = new PartySaveData
            {
                members = new List<PartyMemberSaveData> { new PartyMemberSaveData
                {
                    characterId = id, level = level, currentHealth = health, experience = 7,
                    equippedTalismanId = "salt_crystal", activeSlotIndex = 0,
                    statuses = new List<PartyStatusSaveData> { new PartyStatusSaveData { statusId = "fracture", remainingRounds = 3 } }
                } },
                activeCharacterIds = new List<string> { id }
            }
        };

        [TestCase(29)]
        [TestCase(30)]
        [TestCase(98)]
        [TestCase(99)]
        public void ExperienceAdvancesAcrossBothOldAndNewBoundariesWithoutHealing(int level)
        {
            var roster = Roster(level); var member = roster.FindMember("kaelo");
            member.experience = 0;
            int needed = roster.GetExperienceToNextLevel(member);
            Assert.That(roster.AddExperience("kaelo", needed - 1), Is.True);
            Assert.That(member.level, Is.EqualTo(level));
            Assert.That(roster.AddExperience("kaelo", 1), Is.True);
            Assert.That(member.level, Is.EqualTo(level + 1)); Assert.That(member.experience, Is.Zero);
            Assert.That(member.currentHealth, Is.EqualTo(17)); Assert.That(member.equippedTalismanId, Is.EqualTo("salt_crystal"));
            Assert.That(member.statuses.Single().statusId, Is.EqualTo("fracture"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LargeAwardsAndDirectLevelsCannotOverflowOrRevive(bool direct)
        {
            var roster = Roster(30, 0); var member = roster.FindMember("kaelo"); member.experience = int.MaxValue;
            Assert.That(direct ? roster.TryGainLevels("kaelo", int.MaxValue) : roster.AddExperience("kaelo", int.MaxValue), Is.True);
            Assert.That(member.level, Is.EqualTo(100)); Assert.That(member.experience, Is.Zero); Assert.That(member.currentHealth, Is.Zero);
            Assert.That(roster.GetExperienceToNextLevel(member), Is.Zero);
            Assert.That(roster.TryGainLevels("kaelo", 1), Is.False);
            roster.AddExperience("kaelo", 99); Assert.That(member.level, Is.EqualTo(100)); Assert.That(member.experience, Is.Zero);
        }

        [Test]
        public void ConfiguredLowerCapsRemainSupported()
        {
            var profile = Track(Object.Instantiate(Balance)); var serialized = new SerializedObject(profile);
            serialized.FindProperty("maximumLevel").intValue = 40; serialized.ApplyModifiedPropertiesWithoutUndo();
            var roster = Roster(39, balance: profile); var member = roster.FindMember("kaelo");
            Assert.That(roster.TryGainLevels("kaelo", 50), Is.True);
            Assert.That(member.level, Is.EqualTo(40)); Assert.That(member.experience, Is.Zero);
            Assert.That(profile.ExperienceToNextLevel(40), Is.Zero);
        }

        [TestCase(0)]
        [TestCase(17)]
        public void MemoryFragmentReachesHundredAndCannotBeWastedAtTheCap(int health)
        {
            var roster = Roster(99, health); var member = roster.FindMember("kaelo");
            var inventory = roster.gameObject.AddComponent<InventorySaveComponent>();
            inventory.Configure(Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset")); inventory.AddItem("memory_fragment", 2);
            var item = Load<ConsumableItemDefinition>("Assets/GameData/Items/Consumables/memory_fragment.asset");
            Assert.That(ExplorationItemUseService.TryUse(item, "kaelo", inventory, roster), Is.EqualTo(ExplorationItemUseResult.Success));
            Assert.That(member.level, Is.EqualTo(100)); Assert.That(member.currentHealth, Is.EqualTo(health)); Assert.That(member.experience, Is.Zero);
            Assert.That(inventory.GetQuantity("memory_fragment"), Is.EqualTo(1));
            Assert.That(ExplorationItemUseService.TryUse(item, "kaelo", inventory, roster), Is.EqualTo(ExplorationItemUseResult.MaximumLevel));
            Assert.That(inventory.GetQuantity("memory_fragment"), Is.EqualTo(1));
            Assert.That(member.equippedTalismanId, Is.EqualTo("salt_crystal"));
        }

        [Test]
        public void JonahRemainsRestrictedFromLevelItems()
        {
            var roster = Roster(99, id: "jonah"); var inventory = roster.gameObject.AddComponent<InventorySaveComponent>();
            inventory.Configure(Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset")); inventory.AddItem("memory_fragment", 1);
            Assert.That(ExplorationItemUseService.TryUse(Load<ConsumableItemDefinition>("Assets/GameData/Items/Consumables/memory_fragment.asset"),
                "jonah", inventory, roster), Is.EqualTo(ExplorationItemUseResult.RestrictedTarget));
            Assert.That(roster.FindMember("jonah").level, Is.EqualTo(99)); Assert.That(inventory.GetQuantity("memory_fragment"), Is.EqualTo(1));
        }

        [TestCase(30, 17)]
        [TestCase(99, 0)]
        [TestCase(100, 17)]
        public void ActualDiskSaveRoundtripKeepsLevelsAndUnrelatedState(int level, int health)
        {
            string directory = Path.Combine(Path.GetTempPath(), "divinium-progression-" + Guid.NewGuid().ToString("N"));
            try
            {
                var data = Save(level, health); var storage = new GameSaveStorage(directory);
                Assert.That(storage.Write(data, out string error), Is.True, error);
                var loaded = storage.Read(0); Assert.That(loaded.CanLoad, Is.True, loaded.Error);
                Assert.That(loaded.Data.schemaVersion, Is.EqualTo(7));
                var roster = Roster(1); roster.RestoreSave(loaded.Data); var member = roster.FindMember("kaelo");
                Assert.That(member.level, Is.EqualTo(level)); Assert.That(member.experience, Is.EqualTo(level == 100 ? 0 : 7));
                Assert.That(member.currentHealth, Is.EqualTo(health)); Assert.That(member.equippedTalismanId, Is.EqualTo("salt_crystal"));
                Assert.That(member.statuses.Single().statusId, Is.EqualTo("fracture"));
                Assert.That(loaded.Data.bronze, Is.EqualTo(321)); Assert.That(loaded.Data.playtimeSeconds, Is.EqualTo(901.5));
                Assert.That(loaded.Data.unlockedFlags, Does.Contain("fixture.progression"));
                roster.CaptureSave(loaded.Data); Assert.That(storage.Write(loaded.Data, out error), Is.True, error);
                Assert.That(storage.Read(0).Data.party.members.Single().level, Is.EqualTo(level));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void TechniqueUnlocksAtHundredAndCombatStateClampsToSupportedLevels()
        {
            var technique = Track(ScriptableObject.CreateInstance<TechniqueDefinition>());
            var hit = new TechniqueHitProfile(); hit.Configure(CombatScalingStat.Attack, DamageType.Physical, 1f);
            technique.Configure("fixture.level100", "Fixture", "Fixture", "", "", 100, 0, 0, TechniqueTarget.SingleEnemy, new[] { hit });
            var definition = Track(Object.Instantiate(Character("kaelo")));
            var serialized = new SerializedObject(definition); var list = serialized.FindProperty("techniques");
            list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = technique; serialized.ApplyModifiedPropertiesWithoutUndo();
            var session = new CombatSession(Balance, 7);
            CombatantState State(int level) => CombatantState.CreatePartyMember("fixture", 0, definition, level,
                definition.CalculateStats(level), 1, 30, 100, "");
            Assert.That(session.IsTechniqueAvailable(State(99), technique), Is.False);
            Assert.That(session.IsTechniqueAvailable(State(100), technique), Is.True);
            Assert.That(State(int.MaxValue).Level, Is.EqualTo(100)); Assert.That(State(int.MinValue).Level, Is.EqualTo(1));
        }

        [Test]
        public void EnemyAndQuestDefinitionsCanRepresentHighLevels()
        {
            var enemy = Track(ScriptableObject.CreateInstance<EnemyDefinition>());
            enemy.Configure("fixture", "", "", "", "", "", "", 100, CombatantNature.Human, DamageType.Physical,
                DamageType.Physical, .05f, Character("kaelo").CalculateStats(100), EnemyAiProfile.Aggressive, null, 0, 0);
            Assert.That(enemy.Level, Is.EqualTo(100));
            Assert.That(CombatantState.CreateEnemy("fixture", "", 0, enemy, 30, 100).Level, Is.EqualTo(100));
            var quest = Track(ScriptableObject.CreateInstance<QuestDefinition>());
            quest.Configure("fixture", QuestCategory.Secondary, "", "", "", "", "", "", 100, null, null);
            Assert.That(quest.ExpectedLevel, Is.EqualTo(100));
        }

        [TestCase(30)]
        [TestCase(99)]
        [TestCase(100)]
        public void VictoryAwardsUseTheNewCapAndCannotGrantTwice(int level)
        {
            var roster = Roster(level); var member = roster.FindMember("kaelo");
            member.experience = level == 100 ? 0 : roster.GetExperienceToNextLevel(member) - 1;
            var inventory = roster.gameObject.AddComponent<InventorySaveComponent>();
            inventory.Configure(Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"));
            var definition = Character("kaelo"); var stats = roster.CalculateEffectiveStats(member);
            var actor = CombatantState.CreatePartyMember("fixture.party", 0, definition, level, stats, 17, 30, 100, "salt_crystal");
            var enemyDefinition = Track(Object.Instantiate(Load<EnemyDefinition>("Assets/GameData/Combat/Enemies/training_sentinel.asset")));
            var enemy = CombatantState.CreateEnemy("fixture.enemy", "Fixture", 0, enemyDefinition, 30, 100);
            var entry = new EncounterEnemyEntry(); entry.Configure(enemyDefinition, 1);
            var encounter = Track(ScriptableObject.CreateInstance<EncounterDefinition>());
            encounter.Configure("fixture.progression", "", "", "", "", "", "", new[] { entry }, false, 0, null, 7);
            var session = new CombatSession(Balance, 7); session.Start(encounter, new[] { actor }, new[] { enemy });
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend);
            Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution(); session.ResolveAction(action);
            enemy.ApplyDamage(enemy.MaximumHealth); session.FinishRound();
            Assert.That(session.Outcome, Is.EqualTo(CombatOutcome.Victory));
            var result = CombatOutcomeCommitter.Commit(session, encounter, roster, inventory);
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            Assert.That(roster.FindMember("kaelo").level, Is.EqualTo(Math.Min(100, level + 1)));
            if (level == 100) Assert.That(result.Members.Single().Experience, Is.Zero);
            else Assert.That(result.Members.Single().Experience, Is.GreaterThan(0));
            string awarded = JsonUtility.ToJson(Snapshot());
            Assert.That(CombatOutcomeCommitter.Commit(session, encounter, roster, inventory), Is.SameAs(result));
            Assert.That(JsonUtility.ToJson(Snapshot()), Is.EqualTo(awarded));
            GameSaveData Snapshot() { var save = new GameSaveData(); roster.CaptureSave(save); inventory.CaptureSave(save); return save; }
        }

        [Test]
        public void RadarExtendsItsCoreScaleWithoutFlatteningEveryAxis()
        {
            var go = Track(new GameObject("radar fixture", typeof(RectTransform), typeof(CanvasRenderer), typeof(PartyStatRadarGraphic)));
            var radar = go.GetComponent<PartyStatRadarGraphic>(); var definition = Character("kaelo");
            radar.SetStats(definition.CalculateStats(30), 30);
            float accuracy = radar.GetNormalizedValue(4), evasion = radar.GetNormalizedValue(5);
            radar.SetStats(definition.CalculateStats(100), 100);
            Assert.That(radar.GetNormalizedValue(0), Is.InRange(.98f, 1f));
            Assert.That(radar.GetNormalizedValue(1), Is.LessThan(.75f));
            Assert.That(radar.GetNormalizedValue(4), Is.EqualTo(accuracy)); Assert.That(radar.GetNormalizedValue(5), Is.EqualTo(evasion));
        }
    }
}
