using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class SharedCombatExperienceTests
    {
        private static readonly string[] Ids = { "kaelo", "jonah", "arua", "silar", "tiria", "soria", "coren", "meris" };
        private readonly List<Object> temporary = new List<Object>();
        private PartyRosterComponent roster;
        private InventorySaveComponent inventory;
        private CombatSession session;
        private EncounterDefinition encounter;
        private CombatBalanceProfile balance;
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private T Track<T>(T item) where T : Object { temporary.Add(item); return item; }

        [SetUp]
        public void Setup()
        {
            var root = Track(new GameObject("Shared combat experience fixture"));
            var items = Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            balance = Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            roster = root.AddComponent<PartyRosterComponent>();
            roster.Configure(Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"), items, balance, new[] { "kaelo" });
            roster.RestoreSave(new GameSaveData());
            inventory = root.AddComponent<InventorySaveComponent>(); inventory.Configure(items);
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var item in temporary) Object.DestroyImmediate(item);
            temporary.Clear();
        }

        private void Recruit(int count)
        {
            foreach (string id in Ids.Take(count)) Assert.That(roster.Recruit(id, 30, false), Is.True);
            Assert.That(roster.SetActiveParty(new[] { "kaelo" }), Is.True);
            foreach (var member in roster.Members) { member.level = 30; member.experience = 0; member.currentHealth = 7; }
        }

        private void StartBattle()
        {
            var definition = Track(Object.Instantiate(Load<EnemyDefinition>("Assets/GameData/Combat/Enemies/training_sentinel.asset")));
            var data = new SerializedObject(definition); data.FindProperty("experienceReward").intValue = 1000;
            data.ApplyModifiedPropertiesWithoutUndo();
            var entry = new EncounterEnemyEntry(); entry.Configure(definition, 30);
            encounter = Track(ScriptableObject.CreateInstance<EncounterDefinition>());
            encounter.Configure("shared_experience.fixture", "", "", "", "", "", "", new[] { entry }, true, 1f, null, 7);
            CombatantState Actor(PartyMemberSaveData member)
            {
                var character = roster.FindDefinition(member.characterId);
                return CombatantState.CreatePartyMember("shared." + member.characterId, member.characterId == "kaelo" ? 0 : -1,
                    character, member.level, roster.CalculateEffectiveStats(member), member.currentHealth, 30, 100, member.equippedTalismanId);
            }
            var active = Actor(roster.FindMember("kaelo"));
            var reserves = roster.Members.Where(m => m.isAvailable && m.characterId != "kaelo").Select(Actor).ToArray();
            var enemy = CombatantState.CreateEnemy("shared.enemy", "Fixture", 0, definition, 30, 100);
            session = new CombatSession(balance, 7);
            session.Start(encounter, new[] { active }, new[] { enemy }, reserves);
        }

        private void Win()
        {
            var defend = new CombatActionSelection(session.Party[0].RuntimeId, CombatCommandType.Defend);
            Assert.That(session.TryQueuePlayerAction(defend, out string error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution(); session.ResolveAction(defend);
            session.Enemies[0].ApplyDamage(session.Enemies[0].MaximumHealth); session.FinishRound();
            Assert.That(session.Outcome, Is.EqualTo(CombatOutcome.Victory));
        }

        private CombatOutcomeCommitResult Commit(Func<bool> stage = null) =>
            CombatOutcomeCommitter.Commit(session, encounter, roster, inventory, stageNarrative: stage);

        private GameSaveData Snapshot()
        {
            var save = new GameSaveData { sceneName = GameSaveData.CheatRoomSceneName };
            roster.CaptureSave(save); inventory.CaptureSave(save); return save;
        }

        [TestCase(1)]
        [TestCase(4)]
        [TestCase(8)]
        public void EveryAvailableCompanionReceivesTheFullIndividualAwardWithoutEntering(int count)
        {
            Recruit(count); StartBattle(); Win();
            int expected = session.CalculateExperienceReward(30);
            var result = Commit();
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            Assert.That(session.Participants.Count, Is.EqualTo(1));
            Assert.That(result.Members.Select(m => m.CharacterId), Is.EqualTo(Ids.Take(count)));
            Assert.That(result.Members.All(m => m.Experience == expected), Is.True);
            Assert.That(result.BronzeGained, Is.EqualTo(session.BronzeReward));
            Assert.That(roster.ActiveCharacterIds, Is.EqualTo(new[] { "kaelo" }));
        }

        [Test]
        public void PersonalPreGrantLevelsCapAndKoReservesKeepHealthAndStatuses()
        {
            Recruit(8);
            int[] levels = { 30, 1, 7, 14, 70, 99, 100, 30 };
            for (int i = 0; i < levels.Length; i++) roster.FindMember(Ids[i]).level = levels[i];
            var capped = roster.FindMember("soria"); capped.experience = roster.GetExperienceToNextLevel(capped) - 1;
            var knockedOut = roster.FindMember("tiria"); knockedOut.currentHealth = 0;
            knockedOut.statuses.Add(new PartyStatusSaveData { statusId = "bleeding", strength = 1, remainingRounds = 3 });
            string statuses = JsonUtility.ToJson(knockedOut);
            StartBattle(); Win(); var result = Commit();
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            for (int i = 0; i < levels.Length; i++)
            {
                var reward = result.Members.Single(m => m.CharacterId == Ids[i]);
                Assert.That(reward.PreviousLevel, Is.EqualTo(levels[i]));
                Assert.That(reward.Experience, Is.EqualTo(levels[i] == 100 ? 0 : session.CalculateExperienceReward(levels[i])));
                Assert.That(roster.FindMember(Ids[i]).currentHealth, Is.EqualTo(i == 4 ? 0 : 7), Ids[i]);
            }
            Assert.That(roster.FindMember("jonah").level, Is.GreaterThan(2));
            Assert.That(roster.FindMember("soria").level, Is.EqualTo(100));
            Assert.That(roster.FindMember("soria").experience, Is.Zero);
            Assert.That(JsonUtility.ToJson(roster.FindMember("tiria").statuses[0]),
                Is.EqualTo(JsonUtility.ToJson(JsonUtility.FromJson<PartyMemberSaveData>(statuses).statuses[0])));
            var saved = Snapshot(); string expectedParty = JsonUtility.ToJson(saved.party);
            string directory = Path.Combine(Path.GetTempPath(), "divinium-shared-exp-" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new GameSaveStorage(directory);
                Assert.That(storage.Write(saved, out string error), Is.True, error);
                var loaded = storage.Read(0); Assert.That(loaded.CanLoad, Is.True, loaded.Error);
                roster.RestoreSave(loaded.Data);
                Assert.That(JsonUtility.ToJson(Snapshot().party), Is.EqualTo(expectedParty));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void AbsentUnrecruitedAndLaterRecruitedCompanionsNeverReceiveRetroactiveExperience()
        {
            Recruit(3); Assert.That(roster.SetMemberAvailability("jonah", false), Is.True);
            string absent = JsonUtility.ToJson(roster.FindMember("jonah"));
            StartBattle(); Win(); var result = Commit();
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            Assert.That(result.Members.Select(m => m.CharacterId), Is.EquivalentTo(new[] { "kaelo", "arua" }));
            Assert.That(JsonUtility.ToJson(roster.FindMember("jonah")), Is.EqualTo(absent));
            Assert.That(roster.FindMember("silar"), Is.Null);
            roster.SetMemberAvailability("jonah", true); roster.Recruit("silar", 5, false);
            string beforeRetry = JsonUtility.ToJson(Snapshot());
            Assert.That(Commit(), Is.SameAs(result));
            Assert.That(JsonUtility.ToJson(Snapshot()), Is.EqualTo(beforeRetry));
        }

        [TestCase(CombatOutcome.None)]
        [TestCase(CombatOutcome.Defeat)]
        [TestCase(CombatOutcome.Escaped)]
        [TestCase(CombatOutcome.Scripted)]
        public void NonVictoryOutcomesNeverGrantSharedExperience(CombatOutcome outcome)
        {
            Recruit(8); StartBattle();
            var command = outcome == CombatOutcome.Escaped ? CombatCommandType.Escape : CombatCommandType.Defend;
            if (outcome == CombatOutcome.Scripted) Assert.That(session.CompleteScriptedEncounter(), Is.True);
            else if (outcome != CombatOutcome.None)
            {
                var action = new CombatActionSelection(session.Party[0].RuntimeId, command);
                Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
                Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
                if (outcome == CombatOutcome.Defeat)
                    foreach (var member in session.Party.Concat(session.Reserves)) member.ApplyDamage(member.MaximumHealth);
                else session.ResolveAction(action);
                session.FinishRound();
            }
            Assert.That(session.Outcome, Is.EqualTo(outcome));
            var result = Commit();
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            Assert.That(result.Members, Is.Empty);
            Assert.That(roster.Members.All(m => m.level == 30 && m.experience == 0), Is.True);
        }

        [Test]
        public void RejectedCommitRollsBackEveryRecipientAndRetryAwardsExactlyOnce()
        {
            Recruit(8); StartBattle(); Win();
            string before = JsonUtility.ToJson(Snapshot()); int notifications = 0;
            roster.Changed += () => notifications++;
            var rejected = Commit(() => false);
            Assert.That(rejected.CommitSucceeded, Is.False);
            Assert.That(rejected.Members, Is.Empty);
            Assert.That(JsonUtility.ToJson(Snapshot()), Is.EqualTo(before));
            Assert.That(notifications, Is.Zero);
            var committed = Commit();
            Assert.That(committed.CommitSucceeded, Is.True, committed.CommitError);
            Assert.That(committed.Members.Count, Is.EqualTo(8));
            Assert.That(notifications, Is.GreaterThan(0));
            string after = JsonUtility.ToJson(Snapshot()); int published = notifications;
            Assert.That(Commit(), Is.SameAs(committed));
            Assert.That(JsonUtility.ToJson(Snapshot()), Is.EqualTo(after));
            Assert.That(notifications, Is.EqualTo(published));
        }
    }
}
