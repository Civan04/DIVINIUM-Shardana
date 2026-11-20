using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsBestiaryTests
    {
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CombatContentCatalog Content => Load<CombatContentCatalog>(VeinsBestiaryContentBuilder.CatalogPath);
        private static CombatContentCatalog Campaign => Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");

        [Test]
        public void ScopedCatalogHasSixEncountersAndPreservesLegacyAssetsAndSerializedIds()
        {
            Assert.That(Content.IsValid(out string error), Is.True, error);
            Assert.That(Content.Encounters.Count, Is.EqualTo(6));
            Assert.That(Content.Enemies.Count, Is.EqualTo(9));
            foreach (string id in VeinsBestiaryContentBuilder.MandatoryIds)
                Assert.That(Content.FindEncounter(id), Is.SameAs(Campaign.FindEncounter(id)));
            var old = Campaign.FindEncounter(VeinsBestiaryContentBuilder.LegacySlotId);
            var replacement = Content.FindEncounter(old.EncounterId);
            Assert.That(replacement, Is.Not.SameAs(old));
            Assert.That(old.Enemies.Single().Enemy.EnemyId, Is.EqualTo("pressure_regulator_c1_maintenance_elite"));
            Assert.That(replacement.Enemies.Single().Enemy.EnemyId, Is.EqualTo("infested_chest_c1"));
            Assert.That(replacement.DisplayName.EntryKey, Is.EqualTo("encounter.gf01_veins_infested_chest.name"));
            Assert.That(replacement.DisplayName.Resolve(), Is.EqualTo("C\u00e0scia Mac\u00e8dda"));
            Assert.That(Content.Enemies.Contains(old.Enemies.Single().Enemy), Is.False);
            Assert.That((int)EnemyAiProfile.Vepar, Is.EqualTo(14));
            Assert.That((int)CombatantNature.Human, Is.EqualTo(4));
        }

        [TestCase("water_slime_c1", CombatBodyKind.Manifested, CombatElement.Water, 2, 60)]
        [TestCase("cheese_blob_c1", CombatBodyKind.Organic, CombatElement.Neikos, 2, 122)]
        [TestCase("infested_chest_c1", CombatBodyKind.Organic, CombatElement.None, 3, 190)]
        public void CreaturesHaveExplicitNonHumanIdentityAndNoInheritedEliteImmunities(string id,
            CombatBodyKind body, CombatElement element, int level, int health)
        {
            var enemy = Content.FindEnemy(id);
            Assert.That(enemy.Nature, Is.EqualTo(CombatantNature.Unspecified));
            Assert.That(enemy.BodyKind, Is.EqualTo(body)); Assert.That(enemy.Element, Is.EqualTo(element));
            Assert.That(enemy.Level, Is.EqualTo(level)); Assert.That(enemy.Stats.maxHealth, Is.EqualTo(health));
            Assert.That(enemy.IsElite, Is.False); Assert.That(enemy.StatusResistance, Is.Zero);
            Assert.That(enemy.Techniques.Count, Is.EqualTo(1));
            Assert.That(enemy.Portrait, Is.Not.Null);
            Assert.That(enemy.BasicAttackType, Is.EqualTo(DamageType.Physical));
            Assert.That(CombatIdentityText.Nature(enemy.Nature, body, true),
                Is.Not.EqualTo(CombatIdentityText.Nature(CombatantNature.Human, body, true)));
            Assert.That(CombatIdentityText.Nature(enemy.Nature, body, false),
                Is.EqualTo(CombatIdentityText.Nature(CombatantNature.Human, body, false)));
        }

        [TestCase("gf01_veins_colony", 2, 30, 0, "")]
        [TestCase("gf01_veins_blob", 1, 45, 0, "")]
        [TestCase("gf01_veins_maintenance_elite", 1, 90, 36, "white_fragment")]
        public void NewEncountersHaveFiniteWholeRewardsGenericMusicAndCommonEscape(string id, int count, int xp, int bronze, string item)
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                f.Start(id);
                Assert.That(f.Session.Encounter.TotalEnemyCount, Is.EqualTo(count));
                Assert.That(f.Session.BaseExperienceReward, Is.EqualTo(xp)); Assert.That(f.Session.BronzeReward, Is.EqualTo(bronze));
                Assert.That(f.Session.Encounter.EscapeAllowed, Is.True);
                Assert.That(f.Session.Encounter.EscapeChance, Is.EqualTo(.75f));
                Assert.That(f.Session.Encounter.MusicMode, Is.EqualTo(EncounterMusicMode.Generic));
                Assert.That(f.Session.Encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
                Assert.That(f.Session.Encounter.AllowsParty(new[] { "kaelo" }), Is.False);
                Assert.That(f.Session.Encounter.ItemRewards.Select(r => r.ItemId),
                    Is.EqualTo(string.IsNullOrEmpty(item) ? Array.Empty<string>() : new[] { item }));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SlimesSpreadTargetsAndUseOneHitDependentSlowThenReturnToAttacks(bool reverse)
        {
            using (var f = new VeinsBestiaryValidation.Fixture(reverse: reverse))
            {
                f.Start("gf01_veins_colony", 17);
                Assert.That(f.Session.EnemyActions.All(a => a.Command == CombatCommandType.Attack), Is.True);
                Assert.That(f.Session.EnemyActions.SelectMany(a => a.TargetRuntimeIds).Distinct().Count(), Is.EqualTo(2));
                Round(f);
                Assert.That(f.Session.EnemyActions.All(a => a.Command == CombatCommandType.Technique), Is.True);
                var events = Round(f);
                foreach (var enemy in f.Enemies)
                {
                    Assert.That(enemy.Energy, Is.EqualTo(15));
                    Assert.That(enemy.HasUsedTechnique("c1.slime_viscous_spray"), Is.True);
                    var effects = enemy.EnemyDefinition.Techniques.Single().Effects.Single();
                    Assert.That(effects.Status.StatusId, Is.EqualTo("slowed"));
                    Assert.That(effects.DurationRounds, Is.EqualTo(1));
                    Assert.That(effects.RequiresSuccessfulHit, Is.True);
                }
                foreach (var status in events.Where(e => e.Kind == CombatEventKind.StatusApplied))
                    Assert.That(events.Any(e => e.Kind == CombatEventKind.Damage && e.ActorRuntimeId == status.ActorRuntimeId &&
                        e.TargetRuntimeId == status.TargetRuntimeId), Is.True);
                Assert.That(f.Session.EnemyActions.All(a => a.Command == CombatCommandType.Attack), Is.True);
                Round(f);
                Assert.That(f.Session.EnemyActions.All(a => a.Command == CombatCommandType.Attack), Is.True);
            }
        }

        [Test]
        public void BlobProtectsItselfOnceWithoutHealingOrCreatingDamageOnItsDefensiveTurn()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                f.Start("gf01_veins_blob"); var blob = f.Enemies.Single();
                var events = Round(f);
                Assert.That(blob.HasStatus("protected"), Is.True);
                Assert.That(blob.FindStatus("protected").RemainingRounds, Is.EqualTo(2));
                Assert.That(blob.GetDamageTakenMultiplier(), Is.EqualTo(.8f).Within(.0001f));
                Assert.That(blob.Energy, Is.EqualTo(5));
                Assert.That(events.Any(e => e.ActorRuntimeId == blob.RuntimeId &&
                    (e.Kind == CombatEventKind.Healing || e.Kind == CombatEventKind.Damage)), Is.False);
                for (int i = 0; i < 3; i++)
                { Assert.That(f.Session.EnemyActions.Single().Command, Is.EqualTo(CombatCommandType.Attack)); Round(f); }
                Assert.That(blob.HasStatus("protected"), Is.False);
            }
        }

        [Test]
        public void ChestEarnsEnergyBeforeItsSingleAnnouncedAreaAttackAndNeverPaysTwice()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                f.Start(VeinsBestiaryContentBuilder.LegacySlotId); var chest = f.Enemies.Single();
                Assert.That(f.Session.EnemyActions.Single().Command, Is.EqualTo(CombatCommandType.Attack));
                Round(f); Assert.That(chest.Energy, Is.EqualTo(40));
                var preparation = Round(f);
                Assert.That(chest.Energy, Is.Zero);
                Assert.That(preparation.Count(e => e.ActorRuntimeId == chest.RuntimeId && e.Kind == CombatEventKind.ChargePrepared), Is.EqualTo(1));
                Assert.That(preparation.Any(e => e.ActorRuntimeId == chest.RuntimeId && e.Kind == CombatEventKind.Damage), Is.False);
                Assert.That(f.Session.PreparedCharges.Single().TargetRuntimeIds.Count, Is.EqualTo(2));
                Assert.That(f.Session.EnemyActions.Single().IsChargeRelease, Is.True);
                var release = Round(f);
                Assert.That(chest.Energy, Is.Zero);
                Assert.That(release.Count(e => e.ActorRuntimeId == chest.RuntimeId && e.Kind == CombatEventKind.ChargeReleased), Is.EqualTo(1));
                Assert.That(release.Where(e => e.ActorRuntimeId == chest.RuntimeId &&
                    (e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Miss || e.Kind == CombatEventKind.Dodge))
                    .Select(e => e.TargetRuntimeId).Distinct().Count(), Is.EqualTo(2));
                Assert.That(release.Any(e => e.ActorRuntimeId == chest.RuntimeId && e.Critical), Is.False);
                Assert.That(f.Session.PreparedCharges, Is.Empty);
                for (int i = 0; i < 3; i++)
                { Assert.That(f.Session.EnemyActions.Single().Command, Is.EqualTo(CombatCommandType.Attack)); Round(f); }
            }
        }

        [Test]
        public void ChestDoesNotRetargetItsAreaAttackWhenOneRecipientIsKnockedOut()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                f.Start(VeinsBestiaryContentBuilder.LegacySlotId); Round(f); Round(f);
                var defeated = f.Allies[0]; defeated.ApplyDamage(defeated.MaximumHealth);
                var events = Round(f);
                Assert.That(events.Any(e => e.ActorRuntimeId == f.Enemies[0].RuntimeId && e.TargetRuntimeId == defeated.RuntimeId &&
                    (e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Miss)), Is.False);
                Assert.That(events.Count(e => e.ActorRuntimeId == f.Enemies[0].RuntimeId &&
                    (e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Miss || e.Kind == CombatEventKind.Dodge)), Is.EqualTo(1));
            }
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void OldSlotCompletionOrReceiptConsumesTheReplacementWithoutTouchingPendingItems(bool flag, bool receipt, bool pending)
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                string id = VeinsBestiaryContentBuilder.LegacySlotId;
                var save = new GameSaveData();
                if (flag) save.customData.Add(new SaveKeyValue { key = "world.exploration.encounter." + id, value = "1" });
                if (receipt) save.customData.Add(new SaveKeyValue { key = "save.commit.world_encounter." + id, value = "1" });
                if (pending) save.customData.Add(new SaveKeyValue { key = "inventory.pending_reward.white_fragment", value = "1" });
                f.Inventory.RestoreSave(save);
                var state = f.Root.AddComponent<ExplorationStateSaveComponent>(); state.RestoreSave(save);
                var actor = f.Root.AddComponent<WorldEncounterActor>();
                actor.Configure(id, Content.FindEncounter(id), WorldEncounterTriggerMode.Interaction, true, state, null);
                Assert.That(actor.IsDefeated, Is.EqualTo(flag || receipt));
                Assert.That(actor.OutcomeCommitId, Is.EqualTo("world_encounter." + id));
                Assert.That(f.Inventory.PendingRewards.Sum(item => item.quantity), Is.EqualTo(pending ? 1 : 0));
                var roundtrip = new GameSaveData(); state.CaptureSave(roundtrip); f.Inventory.CaptureSave(roundtrip);
                state.RestoreSave(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(roundtrip)));
                f.Inventory.RestoreSave(roundtrip);
                Assert.That(actor.IsDefeated, Is.EqualTo(flag || receipt));
                Assert.That(f.Inventory.PendingRewards.Sum(item => item.quantity), Is.EqualTo(pending ? 1 : 0));
                Assert.That(f.Inventory.Bronze, Is.Zero);
                Assert.That(f.Inventory.GetQuantity("white_fragment"), Is.Zero);
            }
        }

        [Test]
        public void GenericCombatAndFalseReceiptsDoNotCompleteAWorldEncounter()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                var state = f.Root.AddComponent<ExplorationStateSaveComponent>();
                var save = new GameSaveData();
                save.customData.Add(new SaveKeyValue { key = "save.commit.combat.escape", value = "1" });
                save.customData.Add(new SaveKeyValue { key = "save.commit.world_encounter.not_committed", value = "0" });
                save.customData.Add(new SaveKeyValue { key = "save.commit.world_encounter.gf01_veins_outlet_guard", value = "1" });
                state.RestoreSave(save);
                Assert.That(state.DefeatedEncounterIds, Is.Empty);
            }
        }

        [Test]
        public void OptionalReceiptRecoveryIsSnapshotLocalAndDoesNotInventRewardsOrErasePendingOnes()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                var state = f.Root.AddComponent<ExplorationStateSaveComponent>();
                var save = new GameSaveData(); string id = VeinsBestiaryContentBuilder.LegacySlotId;
                save.customData.Add(new SaveKeyValue { key = "save.commit.world_encounter." + id, value = "1" });
                save.customData.Add(new SaveKeyValue { key = "inventory.pending_reward.white_fragment", value = "1" });
                save.customData.Add(new SaveKeyValue { key = "unrelated.key", value = "keep" });
                save.inventory.Add(new InventoryItemSaveData { itemId = "white_fragment", quantity = 1 });
                string before = JsonUtility.ToJson(save);
                f.Inventory.RestoreSave(save); state.RestoreSave(save); state.RestoreSave(save);
                Assert.That(JsonUtility.ToJson(save), Is.EqualTo(before));
                Assert.That(state.DefeatedEncounterIds.Count, Is.EqualTo(1));
                state.CaptureSave(save); f.Inventory.CaptureSave(save);
                Assert.That(save.customData.Any(e => e.key == "unrelated.key" && e.value == "keep"), Is.True);
                Assert.That(save.customData.Any(e => e.key == "save.commit.world_encounter." + id && e.value == "1"), Is.True);
                Assert.That(f.Inventory.GetQuantity("white_fragment"), Is.EqualTo(1));
                Assert.That(f.Inventory.PendingRewards.Single().quantity, Is.EqualTo(1));
                state.RestoreSave(new GameSaveData());
                Assert.That(state.IsEncounterDefeated(id), Is.False, "A previous checkpoint cannot inherit a later receipt.");
            }
        }

        [Test]
        public void RejectedReplacementVictoryRollsBackEveryOwnerAndRetryPaysOnlyOnce()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                f.Start(VeinsBestiaryContentBuilder.LegacySlotId);
                // Transaction fixture only; numeric battle validation uses actual player actions.
                f.Session.TryQueuePlayerAction(new CombatActionSelection(f.Allies[0].RuntimeId, CombatCommandType.Defend), out _);
                f.Session.TryQueuePlayerAction(new CombatActionSelection(f.Allies[1].RuntimeId, CombatCommandType.Defend), out _);
                Assert.That(f.Session.PrepareRound(), Is.True); f.Session.BeginResolution();
                f.Enemies.Single().ApplyDamage(f.Enemies.Single().MaximumHealth); f.Session.FinishRound();
                Assert.That(f.Session.Outcome, Is.EqualTo(CombatOutcome.Victory));
                var state = f.Root.AddComponent<ExplorationStateSaveComponent>();
                var source = new RewardSource { state = state, reject = true };
                var failed = CombatOutcomeCommitter.Commit(f.Session, f.Session.Encounter, f.Party, f.Inventory, encounterSource: source);
                Assert.That(failed.CommitSucceeded, Is.False);
                Assert.That(state.IsEncounterDefeated(VeinsBestiaryContentBuilder.LegacySlotId), Is.False);
                Assert.That(f.Party.Members.All(m => m.level == 1 && m.experience == 0), Is.True);
                Assert.That(f.Inventory.Bronze, Is.Zero); Assert.That(f.Inventory.GetQuantity("white_fragment"), Is.Zero);
                source.reject = false;
                var succeeded = CombatOutcomeCommitter.Commit(f.Session, f.Session.Encounter, f.Party, f.Inventory, encounterSource: source);
                Assert.That(succeeded.CommitSucceeded, Is.True, succeeded.CommitError);
                Assert.That(f.Inventory.Bronze, Is.EqualTo(36)); Assert.That(f.Inventory.GetQuantity("white_fragment"), Is.EqualTo(1));
                Assert.That(state.IsEncounterDefeated(VeinsBestiaryContentBuilder.LegacySlotId), Is.True);
                var repeated = CombatOutcomeCommitter.Commit(f.Session, f.Session.Encounter, f.Party, f.Inventory, encounterSource: source);
                Assert.That(repeated, Is.SameAs(succeeded));
                Assert.That(f.Inventory.Bronze, Is.EqualTo(36)); Assert.That(f.Inventory.PendingRewards, Is.Empty);
            }
        }

        private sealed class RewardSource : ICombatEncounterCommitParticipant
        {
            internal ExplorationStateSaveComponent state; internal bool reject;
            public string OutcomeCommitId => "world_encounter." + VeinsBestiaryContentBuilder.LegacySlotId;
            public IGameSaveParticipant OutcomeSaveOwner => state;
            public bool StageCombatOutcome(EncounterDefinition encounter, CombatOutcomeCommitResult result) =>
                !reject && (state.IsEncounterDefeated(encounter.EncounterId) || state.MarkEncounterDefeated(encounter.EncounterId));
        }

        [Test]
        public void B3RetainsFullBagRewardAcrossReloadAndCannotBeCollectedTwice()
        {
            using (var f = new VeinsBestiaryValidation.Fixture())
            {
                var field = typeof(UIAudioService).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
                var previous = field.GetValue(null); var audio = f.Root.AddComponent<UIAudioService>(); field.SetValue(null, audio);
                try
                {
                    var spec = VeinsBestiaryContentBuilder.ReadContract().dryChest;
                    int cap = f.Inventory.FindDefinition(spec.itemId).MaximumQuantity;
                    f.Inventory.AddItem(spec.itemId, cap);
                    var state = f.Root.AddComponent<ExplorationStateSaveComponent>();
                    var pickup = f.Root.AddComponent<WorldPickupInteractable>();
                    pickup.Configure(spec.pickupId, spec.itemId, spec.quantity, spec.bronze, state, f.Inventory,
                        configuredCriticalPickup: spec.criticalPickup);
                    f.Root.SetActive(true);
                    pickup.Interact(null); pickup.Interact(null);
                    Assert.That(pickup.IsCollected, Is.True);
                    Assert.That(f.Inventory.PendingRewards.Single().quantity, Is.EqualTo(1));
                    var save = new GameSaveData(); state.CaptureSave(save); f.Inventory.CaptureSave(save);
                    var reloaded = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(save));
                    state.RestoreSave(reloaded); f.Inventory.RestoreSave(reloaded);
                    pickup.Interact(null);
                    Assert.That(f.Inventory.PendingRewards.Single().quantity, Is.EqualTo(1));
                    f.Inventory.RemoveItem(spec.itemId, 1);
                    Assert.That(f.Inventory.DeliverPendingRewards(), Is.True);
                    Assert.That(f.Inventory.PendingRewards, Is.Empty);
                    Assert.That(f.Inventory.GetQuantity(spec.itemId), Is.EqualTo(cap));
                    Assert.That(f.Inventory.DeliverPendingRewards(), Is.False);
                }
                finally { field.SetValue(null, previous); }
            }
        }

        [Test]
        public void ReplayingTheSameSeedUsesTheSameHealthExperienceAndFiniteStock()
        {
            var first = VeinsBestiaryValidation.RunRoute("CompleteNoRest", "Cautious", 4107);
            var second = VeinsBestiaryValidation.RunRoute("CompleteNoRest", "Cautious", 4107);
            Assert.That(JsonUtility.ToJson(second), Is.EqualTo(JsonUtility.ToJson(first)));
            Assert.That(first.battles.Sum(b => b.knockoutSkips), Is.GreaterThan(0));
            Assert.That(first.battles.Sum(b => b.failedActions), Is.Zero);
        }

        [Test]
        public void NumericRoutesCoverNaturalProgressionAndBothColonyOrdersWithFiniteStock()
        {
            var report = VeinsBestiaryValidation.BuildReport();
            Assert.That(report.passed, Is.True, string.Join("\n", report.errors.Take(12)));
            Assert.That(report.routes.Count, Is.EqualTo(5 * 3 * 32));
            foreach (string policy in new[] { "Cautious", "SupportAware" })
                Assert.That(report.routes.Where(r => r.policy == policy).All(r => r.victory), Is.True);
            Assert.That(report.routes.Where(r => r.route == "Direct").All(r => r.recoveryUses == 0), Is.True);
            Assert.That(report.routes.Where(r => r.route == "CompleteNoRest").All(r => r.recoveryUses == 0), Is.True);
            Assert.That(report.routes.All(r => r.bandagesUsed <= 6), Is.True);
            Assert.That(report.routes.SelectMany(r => r.battles).All(b => b.resourceViolations == 0), Is.True);
        }

        private static List<CombatEvent> Round(VeinsBestiaryValidation.Fixture f)
        {
            foreach (var actor in f.Allies.Where(a => !a.IsDefeated))
                Assert.That(f.Session.TryQueuePlayerAction(new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend), out string error), Is.True, error);
            Assert.That(f.Session.PrepareRound(), Is.True); f.Session.BeginResolution();
            var events = new List<CombatEvent>();
            for (int i = 0; i < f.Session.Timeline.Count && f.Session.Outcome == CombatOutcome.None; i++)
                events.AddRange(f.Session.ResolveAction(f.Session.Timeline[i]).Events);
            events.AddRange(f.Session.FinishRound().Events);
            return events;
        }
    }
}
