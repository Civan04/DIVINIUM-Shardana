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
    public sealed class CombatReserveTests
    {
        private readonly List<Object> temporary = new List<Object>();
        private CombatSession session;
        private CombatantState kaelo, jonah, arua, enemy;
        private EncounterDefinition encounter;
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CombatBalanceProfile Balance => Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
        private T Track<T>(T value) where T : Object { temporary.Add(value); return value; }
        private static CombatantState Member(string id, int slot)
        {
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(30);
            return CombatantState.CreatePartyMember("reserve." + id, slot, definition, 30, stats, stats.maxHealth, 30, 100, "");
        }
        [SetUp]
        public void Setup()
        {
            kaelo = Member("kaelo", 0); jonah = Member("jonah", 1); arua = Member("arua", -1);
            var definition = Track(Object.Instantiate(Load<EnemyDefinition>("Assets/GameData/Combat/Enemies/training_sentinel.asset")));
            var data = new SerializedObject(definition); data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.ApplyModifiedPropertiesWithoutUndo();
            enemy = CombatantState.CreateEnemy("reserve.enemy", "Probe", 0, definition, 30, 100);
            var entry = new EncounterEnemyEntry(); entry.Configure(definition, 1);
            encounter = Track(ScriptableObject.CreateInstance<EncounterDefinition>());
            encounter.Configure("reserve.fixture", "", "", "", "", "", "", new[] { entry }, true, 1, null, 9);
            session = new CombatSession(Balance, 9, Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset"));
            session.Start(encounter, new[] { kaelo, jonah }, new[] { enemy }, new[] { arua });
        }
        [TearDown] public void Cleanup() { foreach (var value in temporary) Object.DestroyImmediate(value); temporary.Clear(); }
        private static CombatActionSelection Swap(CombatantState outgoing, CombatantState incoming) =>
            new CombatActionSelection(outgoing.RuntimeId, CombatCommandType.Switch, new[] { incoming.RuntimeId });
        private void Queue(CombatActionSelection action) => Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
        private void Prepare(CombatActionSelection first)
        {
            Queue(first);
            foreach (var member in session.Party.Where(member => !member.IsDefeated && member.RuntimeId != first.ActorRuntimeId))
                Queue(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend));
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
        }

        [Test]
        public void QueueAndUndoNeverMutateFormationOrResources()
        {
            Queue(Swap(kaelo, arua));
            Assert.That(session.Party[0], Is.SameAs(kaelo)); Assert.That(arua.Energy, Is.EqualTo(30));
            Assert.That(session.CanQueueSwitch(jonah, arua), Is.False);
            Assert.That(session.UndoLastPlayerAction(), Is.True);
            Assert.That(session.Party[0], Is.SameAs(kaelo)); Assert.That(session.Reserves.Single(), Is.SameAs(arua));
            Assert.That(session.CanQueueSwitch(kaelo, arua), Is.True);
        }

        [Test]
        public void SwitchUsesOneCommandWithoutResettingHealthEnergyOrBattleLimits()
        {
            kaelo.ApplyDamage(20); kaelo.UniversalHealUsed = true; kaelo.MarkTechniqueUsed("fixture.once");
            kaelo.SpendEnergy(7); arua.ApplyDamage(33); arua.SpendEnergy(9);
            int outgoingHealth = kaelo.CurrentHealth, incomingHealth = arua.CurrentHealth;
            var action = Swap(kaelo, arua); Prepare(action);
            var result = session.ResolveAction(action);
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.Switched), Is.True);
            Assert.That(session.Party[0], Is.SameAs(arua)); Assert.That(session.Reserves.Single(), Is.SameAs(kaelo));
            Assert.That(arua.SlotIndex, Is.Zero); Assert.That(kaelo.SlotIndex, Is.EqualTo(-1));
            Assert.That(kaelo.CurrentHealth, Is.EqualTo(outgoingHealth)); Assert.That(arua.CurrentHealth, Is.EqualTo(incomingHealth));
            Assert.That(kaelo.Energy, Is.EqualTo(23)); Assert.That(arua.Energy, Is.EqualTo(21));
            Assert.That(kaelo.UniversalHealUsed && kaelo.HasUsedTechnique("fixture.once"), Is.True);
            Assert.That(session.Timeline.Any(value => value.ActorRuntimeId == arua.RuntimeId), Is.False);
            Assert.That(session.ResolveAction(action).Events, Is.Empty);
            session.FinishRound();
            Assert.That(session.GetNextUnplannedPartyCombatant(), Is.SameAs(arua));
            var back = Swap(arua, kaelo); Prepare(back); session.ResolveAction(back);
            Assert.That(session.Party[0], Is.SameAs(kaelo)); Assert.That(kaelo.UniversalHealUsed, Is.True);
            Assert.That(kaelo.HasUsedTechnique("fixture.once"), Is.True);
        }

        [Test]
        public void ReservesAreNotLegalTargetsOrAreaRecipients()
        {
            var heal = new CombatActionSelection(kaelo.RuntimeId, CombatCommandType.Heal, new[] { arua.RuntimeId });
            Assert.That(session.FindCombatant(arua.RuntimeId), Is.Null);
            Assert.That(session.TryQueuePlayerAction(heal, out _), Is.False);
            var item = Load<ConsumableItemDefinition>("Assets/GameData/Items/Consumables/linen_bandage.asset");
            arua.ApplyDamage(20);
            Assert.That(session.CanItemAffectTarget(item, arua), Is.False);
        }

        [Test]
        public void SwitchingDoesNotFreezeOrRefreshPersistentEffects()
        {
            var content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            kaelo.AddStatus(content.FindStatus("bleeding"), 1, 2, 0, "fixture");
            var action = Swap(kaelo, arua); Prepare(action); session.ResolveAction(action);
            int health = kaelo.CurrentHealth; session.FinishRound();
            Assert.That(kaelo.CurrentHealth, Is.LessThan(health));
            Assert.That(kaelo.FindStatus("bleeding").RemainingRounds, Is.EqualTo(1));
        }

        [Test]
        public void KnockedOutSlotCanBeReplacedWithoutRevivingOrGrantingAnAction()
        {
            kaelo.ApplyDamage(99999); jonah.ApplyDamage(99999);
            var action = Swap(kaelo, arua); Queue(action);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
            session.ResolveAction(action);
            Assert.That(kaelo.IsDefeated, Is.True); Assert.That(arua.CurrentHealth, Is.EqualTo(arua.MaximumHealth));
            Assert.That(session.Outcome, Is.EqualTo(CombatOutcome.None));
            Assert.That(session.Timeline.Count(value => value.ActorRuntimeId == arua.RuntimeId), Is.Zero);
            session.FinishRound(); Assert.That(session.GetNextUnplannedPartyCombatant(), Is.SameAs(arua));
        }

        [Test]
        public void RequiredNarrativeFormationCannotBeBypassed()
        {
            encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, null, null);
            Assert.That(session.CanQueueSwitch(kaelo, arua), Is.False);
            Assert.That(session.TryQueuePlayerAction(Swap(kaelo, arua), out _), Is.False);
        }

        [Test]
        public void FailedOrKnockedOutSwitchDoesNotConsumeTheIncomingMember()
        {
            var action = Swap(kaelo, arua); Prepare(action);
            kaelo.ApplyDamage(99999); session.ResolveAction(action);
            Assert.That(session.Party[0], Is.SameAs(kaelo)); Assert.That(session.Reserves.Single(), Is.SameAs(arua));
            Assert.That(arua.Energy, Is.EqualTo(30));
        }

        [Test]
        public void VictoryPersistsFormationAndRewardsAllAvailableMembersOnlyOnce()
        {
            var go = Track(new GameObject("reserve save fixture")); var roster = go.AddComponent<PartyRosterComponent>();
            var items = Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            roster.Configure(Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"), items, Balance, new[] { "kaelo", "jonah" });
            roster.RestoreSave(new GameSaveData()); roster.Recruit("arua", 30, false); roster.Recruit("silar", 30, false);
            foreach (var member in roster.Members) { member.level = 30; member.currentHealth = roster.GetMaximumHealth(member); }
            var inventory = go.AddComponent<InventorySaveComponent>(); inventory.Configure(items);
            var action = Swap(kaelo, arua); Prepare(action); session.ResolveAction(action);
            enemy.ApplyDamage(999999); session.FinishRound();
            var result = CombatOutcomeCommitter.Commit(session, encounter, roster, inventory);
            Assert.That(result.CommitSucceeded, Is.True, result.CommitError);
            Assert.That(roster.ActiveCharacterIds, Is.EqualTo(new[] { "arua", "jonah" }));
            Assert.That(result.Members.Select(value => value.CharacterId), Is.EquivalentTo(new[] { "kaelo", "jonah", "arua", "silar" }));
            Assert.That(result.Members.Single(member => member.CharacterId == "silar").Experience,
                Is.EqualTo(session.CalculateExperienceReward(30)));
            Assert.That(roster.FindMember("silar").experience, Is.GreaterThan(0));
            Assert.That(CombatOutcomeCommitter.Commit(session, encounter, roster, inventory), Is.SameAs(result));
            string directory = Path.Combine(Path.GetTempPath(), "divinium-reserve-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var save = new GameSaveData { sceneName = GameSaveData.CheatRoomSceneName };
                roster.CaptureSave(save); inventory.CaptureSave(save);
                string expectedParty = JsonUtility.ToJson(save.party);
                var storage = new GameSaveStorage(directory);
                Assert.That(storage.Write(save, out string error), Is.True, error);
                var loaded = storage.Read(0); Assert.That(loaded.CanLoad, Is.True, loaded.Error);
                roster.RestoreSave(loaded.Data);
                var restored = new GameSaveData(); roster.CaptureSave(restored);
                Assert.That(JsonUtility.ToJson(restored.party), Is.EqualTo(expectedParty));
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        [Test]
        public void PreparedAreaChargeDoesNotAcquireNewlyEnteredReserves()
        {
            var hit = new TechniqueHitProfile(); hit.Configure(CombatScalingStat.Technique, DamageType.Physical, 1, 100, true);
            var charge = Track(ScriptableObject.CreateInstance<TechniqueDefinition>());
            charge.Configure("fixture.charge", "", "", "", "", 1, 0, 0, TechniqueTarget.AllEnemies, new[] { hit });
            charge.ConfigurePreparation(true, false);
            var bossDefinition = Track(ScriptableObject.CreateInstance<EnemyDefinition>());
            bossDefinition.Configure("charge.fixture", "", "", "", "", "", "", 30, CombatantNature.Human, DamageType.Physical,
                DamageType.Physical, 0, enemy.BaseStats, EnemyAiProfile.CheckpointPole, new[] { charge }, 1, 0);
            var boss = CombatantState.CreateEnemy("charge.fixture", "", 0, bossDefinition, 100, 100);
            session.Start(encounter, new[] { kaelo, jonah }, new[] { boss }, new[] { arua });
            Prepare(new CombatActionSelection(kaelo.RuntimeId, CombatCommandType.Defend));
            foreach (var action in session.Timeline.ToArray()) session.ResolveAction(action);
            Assert.That(session.PreparedCharges.Single().TargetRuntimeIds, Does.Contain(kaelo.RuntimeId));
            session.FinishRound();
            var change = Swap(kaelo, arua); Prepare(change); session.ResolveAction(change);
            int health = arua.CurrentHealth;
            var release = session.Timeline.Single(action => action.ActorRuntimeId == boss.RuntimeId);
            session.ResolveAction(release);
            Assert.That(arua.CurrentHealth, Is.EqualTo(health));
        }

        [Test]
        public void NativeReserveControlHasAnIdempotentEditableLayout()
        {
            var view = Load<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>().panels.inspectionView;
            Assert.That(view.switchButton, Is.Not.Null);
            Assert.That(view.switchButton.transform.parent, Is.SameAs(view.closeButton.transform.parent));
            string before = File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatReserveUiBuilder.Build(); Assert.That(File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }
    }
}
