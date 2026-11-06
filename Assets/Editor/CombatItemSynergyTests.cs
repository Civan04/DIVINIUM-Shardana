using System;
using System.Collections.Generic;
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
    public sealed class CombatItemSynergyTests
    {
        private CombatSession session;
        private CombatContentCatalog content;
        private CombatantState[] party;
        private CombatantState enemy;
        private readonly List<Object> temporary = new List<Object>();
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static ConsumableItemDefinition Item(string id) => Load<ConsumableItemDefinition>("Assets/GameData/Items/Consumables/" + id + ".asset");
        private CombatantState Member(string id, int slot, string talisman = "", int energy = 30)
        {
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(30);
            var trinket = string.IsNullOrEmpty(talisman) ? null : Load<TalismanDefinition>("Assets/GameData/Items/Talismans/" + talisman + ".asset");
            return CombatantState.CreatePartyMember("item-test." + id, slot, definition, 30, stats, stats.maxHealth, energy, 100, talisman, trinket);
        }
        [SetUp] public void Setup()
        {
            content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            party = new[] { Member("kaelo", 0), Member("arua", 1), Member("silar", 2), Member("jonah", 3) };
            var probe = Object.Instantiate(content.FindEnemy("training_sentinel")); temporary.Add(probe);
            var data = new SerializedObject(probe); data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.ApplyModifiedPropertiesWithoutUndo();
            enemy = CombatantState.CreateEnemy("item-test.enemy", "Probe", 0, probe, 100, 100);
            Restart();
        }
        private void Restart(Func<ConsumableItemDefinition, bool> availability = null)
        {
            session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 1403, content, _ => true, availability);
            session.Start(content.FindEncounter("prototype_combat_trial"), party, new[] { enemy });
        }
        [TearDown] public void Cleanup() { foreach (var value in temporary) Object.DestroyImmediate(value); temporary.Clear(); }
        private void Status(string id, CombatantState target = null)
        {
            Assert.That((target ?? party[1]).AddStatus(content.FindStatus(id), 1, 3, 1, "item.fixture"), Is.True);
        }
        private void Begin(CombatActionSelection action)
        {
            foreach (var member in party.Where(value => !value.IsDefeated))
                Assert.That(session.TryQueuePlayerAction(member == party[0] ? action :
                    new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out string error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
        }
        private CombatActionSelection Bag(string id) => new CombatActionSelection(party[0].RuntimeId,
            CombatCommandType.Item, new[] { party[1].RuntimeId }, item: Item(id));
        private CombatActionResolution Use(string id) { var action = Bag(id); Begin(action); return session.ResolveAction(action); }

        [TestCase("clear_infusion", 1)]
        [TestCase("purified_salt", 0)]
        public void PurificationRemovesOnlyNegativeCommonStatuses(string id, int remaining)
        {
            Status("exposed"); Status("fracture"); Status("vigor");
            var result = Use(id);
            Assert.That(result.ConsumeItem, Is.True);
            Assert.That(party[1].HasStatus("vigor"), Is.True, "A cure removed a beneficial status.");
            Assert.That(party[1].Statuses.Count(value => value.Definition.Category == StatusCategory.Negative), Is.EqualTo(remaining));
        }

        [Test]
        public void OneInfusionRemovesOnlyOneNegativeModifier()
        {
            party[1].AddModifier(CombatModifierKind.AttackPercent, -.2f, 3, 1, "attack.debuff");
            party[1].AddModifier(CombatModifierKind.SpeedPercent, -.2f, 3, 1, "speed.debuff");
            Assert.That(Use("clear_infusion").ConsumeItem, Is.True);
            Assert.That(party[1].Modifiers.Count, Is.EqualTo(1));
        }

        [TestCase(CombatModifierKind.AccuracyFlat)]
        [TestCase(CombatModifierKind.EvasionFlat)]
        public void CommonStatPenaltiesArePurifiable(CombatModifierKind kind)
        {
            party[1].AddModifier(kind, -10, 3, 1, "stat.debuff");
            Assert.That(Use("clear_infusion").ConsumeItem, Is.True);
            Assert.That(party[1].Modifiers, Is.Empty);
        }

        [TestCase("resonant_fragment")]
        [TestCase("vein_core")]
        public void EnergyItemDoesNotAffectTargetKnockedOutBeforeExecution(string id)
        {
            var action = Bag(id); Begin(action); party[1].ApplyDamage(party[1].MaximumHealth * 2);
            int before = party[1].Energy;
            Assert.That(session.ResolveAction(action).ConsumeItem, Is.False);
            Assert.That(party[1].Energy, Is.EqualTo(before));
        }

        [Test]
        public void RevivingSomeoneDoesNotRestoreTheirCancelledActionInTheSameRound()
        {
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Attack, new[] { enemy.RuntimeId });
            Begin(action); party[0].ApplyDamage(party[0].MaximumHealth * 2); party[0].Revive(.5f);
            int health = enemy.CurrentHealth, energy = party[0].Energy;
            session.ResolveAction(action);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(health)); Assert.That(party[0].Energy, Is.EqualTo(energy));
        }

        [Test]
        public void AnActionCannotExecuteTwice()
        {
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Defend); Begin(action);
            session.ResolveAction(action); int energy = party[0].Energy;
            session.ResolveAction(action); Assert.That(party[0].Energy, Is.EqualTo(energy));
        }

        [Test]
        public void HealingItemBecomingUselessIsNotConsumed()
        {
            party[1].ApplyDamage(20); var action = Bag("linen_bandage"); Begin(action); party[1].Heal(99999);
            Assert.That(session.ResolveAction(action).ConsumeItem, Is.False);
        }

        [TestCase("clear_infusion")]
        [TestCase("purified_salt")]
        public void PositivesHardControlsAndUniqueStatusesAloneAreNotPurifiable(string id)
        {
            Status("vigor"); Status("clarity"); Status("silenced"); Status("exhausted");
            Assert.That(session.CanItemAffectTarget(Item(id), party[1]), Is.False);
            Assert.That(session.TryQueuePlayerAction(Bag(id), out _), Is.False);
            Assert.That(party[1].Statuses.Count, Is.EqualTo(4));
        }

        [TestCase("linen_bandage")]
        [TestCase("resonant_fragment")]
        public void MissingStockAtExecutionCannotGrantFreeResources(string id)
        {
            bool available = true; Restart(_ => available); party[1].ApplyDamage(100);
            var action = Bag(id); Begin(action); available = false;
            int health = party[1].CurrentHealth, energy = party[1].Energy;
            Assert.That(session.ResolveAction(action).ConsumeItem, Is.False);
            Assert.That(party[1].CurrentHealth, Is.EqualTo(health)); Assert.That(party[1].Energy, Is.EqualTo(energy));
        }

        [TestCase("linen_bandage")]
        [TestCase("resonant_fragment")]
        public void MissingStockCannotBeSelected(string id)
        {
            Restart(_ => false); party[1].ApplyDamage(100);
            Assert.That(session.TryQueuePlayerAction(Bag(id), out string error), Is.False);
            Assert.That(error, Is.EqualTo("item_unavailable"));
        }

        [TestCase("resonant_fragment", 30)]
        [TestCase("vein_core", 60)]
        public void EnergyItemsRespectAmountsAndCapWithoutGeneratingExtraEnergy(string id, int amount)
        {
            int actorEnergy = party[0].Energy;
            Assert.That(Use(id).ConsumeItem, Is.True);
            Assert.That(party[1].Energy, Is.EqualTo(30 + amount)); Assert.That(party[0].Energy, Is.EqualTo(actorEnergy));
            session.FinishRound(); party[1].GainEnergy(90 - party[1].Energy);
            Assert.That(Use(id).ConsumeItem, Is.True); Assert.That(party[1].Energy, Is.EqualTo(100));
            session.FinishRound();
            Assert.That(session.CanItemAffectTarget(Item(id), party[1]), Is.False);
        }

        [TestCase("waking_salts", .25f)]
        [TestCase("preserved_breath", .5f)]
        public void ReviveTargetsOnlyKnockedOutMembersAndDoesNotSpendTheirCancelledCommand(string id, float health)
        {
            party[1].ApplyDamage(999999);
            Assert.That(Use(id).ConsumeItem, Is.True);
            Assert.That(party[1].CurrentHealth, Is.EqualTo(Mathf.CeilToInt(party[1].MaximumHealth * health)));
            Assert.That(session.CanItemAffectTarget(Item(id), party[1]), Is.False);
        }

        [Test]
        public void AreaReviveIncludesKnockedOutRecipientsWithoutAffectingLivingMembers()
        {
            var item = Object.Instantiate(Item("preserved_breath")); temporary.Add(item);
            var data = new SerializedObject(item); data.FindProperty("target").intValue = (int)ItemTarget.AllPartyMembers; data.ApplyModifiedPropertiesWithoutUndo();
            party[1].ApplyDamage(999999); party[2].ApplyDamage(999999); int health = party[3].CurrentHealth;
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Item, item: item); Begin(action);
            Assert.That(session.ResolveAction(action).ConsumeItem, Is.True);
            Assert.That(party[1].IsDefeated || party[2].IsDefeated, Is.False); Assert.That(party[3].CurrentHealth, Is.EqualTo(health));
        }

        [TestCase("bronze_powder", "vigor", CombatModifierKind.AttackPercent)]
        [TestCase("still_water", "defense_up", CombatModifierKind.DefensePercent)]
        [TestCase("golden_sip", "focus", CombatModifierKind.TechniquePercent)]
        [TestCase("taut_cord", "haste", CombatModifierKind.SpeedPercent)]
        public void BuffConsumablesKeepDurationAndDoNotStackEquivalentBonuses(string id, string status, CombatModifierKind modifier)
        {
            party[1].AddModifier(modifier, .2f, 3, 1, "equivalent.buff");
            int Stat() { var s = party[1].GetEffectiveStats(); return modifier == CombatModifierKind.AttackPercent ? s.attack :
                modifier == CombatModifierKind.DefensePercent ? s.defense : modifier == CombatModifierKind.TechniquePercent ? s.technique : s.speed; }
            int before = Stat(); Assert.That(Use(id).ConsumeItem, Is.True); Assert.That(Stat(), Is.EqualTo(before));
            Assert.That(party[1].FindStatus(status).RemainingRounds, Is.EqualTo(3));
            session.FinishRound(); Assert.That(party[1].FindStatus(status).RemainingRounds, Is.EqualTo(3));
        }

        [TestCase("linen_bandage", .25f)]
        [TestCase("medicinal_poultice", .5f)]
        [TestCase("three_villages_preparation", 1f)]
        public void HealingConsumesOneActionAndCombinesTalismanBonusesWithoutElementScaling(string id, float fraction)
        {
            party[0] = Member("kaelo", 0, "common_cup"); party[1] = Member("arua", 1, "amber_vial"); Restart();
            party[1].ApplyDamage(party[1].MaximumHealth - 1);
            int raw = Mathf.CeilToInt(party[1].MaximumHealth * fraction);
            int expected = Mathf.Min(party[1].MaximumHealth - 1, Mathf.RoundToInt(raw * 1.15f * 1.2f));
            var result = Use(id);
            Assert.That(result.ConsumeItem, Is.True); Assert.That(party[1].CurrentHealth, Is.EqualTo(1 + expected));
            Assert.That(party[0].Energy, Is.EqualTo(30));
        }

        [TestCase("clear_infusion", 1)]
        [TestCase("purified_salt", 0)]
        public void ExplorationPurificationPreservesPositiveLegacyEntries(string id, int remaining)
        {
            var go = new GameObject("item exploration fixture"); temporary.Add(go);
            var items = Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            var roster = go.AddComponent<PartyRosterComponent>();
            roster.Configure(Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"), items,
                Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
            roster.ConfigureCombatContentCatalog(content);
            roster.RestoreSave(new GameSaveData { party = new PartySaveData { members = new List<PartyMemberSaveData> {
                new PartyMemberSaveData { characterId = "kaelo", currentHealth = 100, isAvailable = true, activeSlotIndex = 0 }
            }, activeCharacterIds = new List<string> { "kaelo" } } });
            // Explicit malformed/legacy entries test the filter independently of load normalization.
            var member = roster.FindMember("kaelo"); member.statuses = new List<PartyStatusSaveData> {
                new PartyStatusSaveData { statusId = "exposed" }, new PartyStatusSaveData { statusId = "fracture" },
                new PartyStatusSaveData { statusId = "vigor" }, new PartyStatusSaveData { statusId = "exhausted" }
            };
            var inventory = go.AddComponent<InventorySaveComponent>(); inventory.Configure(items); inventory.AddItem(id, 2);
            Assert.That(ExplorationItemUseService.TryUse(Item(id), "kaelo", inventory, roster), Is.EqualTo(ExplorationItemUseResult.Success));
            Assert.That(member.statuses.Any(value => value.statusId == "vigor"), Is.True);
            Assert.That(member.statuses.Any(value => value.statusId == "exhausted"), Is.True);
            Assert.That(roster.CountPersistentStatuses("kaelo", StatusDispelGroup.Common, true), Is.EqualTo(remaining));
        }

        [TestCase(30, 5, 25)]
        [TestCase(40, 10, 30)]
        [TestCase(25, 0, 25)]
        public void DirectDrainsCannotSpendCommittedTechniqueEnergy(int energy, int drained, int left)
        {
            party[0] = Member("kaelo", 0, energy: energy); Restart();
            var technique = party[0].CharacterDefinition.Techniques.Single(value => value.TechniqueId == "kaelo.eye_of_the_abyss");
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, technique);
            Begin(action); Assert.That(session.GetReservedEnergy(party[0]), Is.EqualTo(25));
            Assert.That(session.DrainEnergy(party[0], 10, enemy), Is.EqualTo(drained)); Assert.That(party[0].Energy, Is.EqualTo(left));
            session.ResolveAction(action); Assert.That(party[0].Energy, Is.EqualTo(left - 25));
            Assert.That(session.GetReservedEnergy(party[0]), Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CancellationAndKnockoutReleaseCommitmentWithoutRefund(bool knockout)
        {
            var technique = party[0].CharacterDefinition.Techniques.First(value => value.EnergyCost == 25);
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, technique);
            Begin(action);
            if (knockout) { party[0].ApplyDamage(999999); party[0].Revive(.5f); }
            else Assert.That(session.CancelPendingAction(party[0].RuntimeId), Is.True);
            Assert.That(session.GetReservedEnergy(party[0]), Is.Zero);
            Assert.That(session.DrainEnergy(party[0], 100), Is.EqualTo(30));
            session.ResolveAction(action); Assert.That(party[0].Energy, Is.Zero); Assert.That(party[0].HasUsedTechnique(technique.TechniqueId), Is.False);
        }

        [Test]
        public void ReturnToSelectionAndScriptedExitLeaveNoReservations()
        {
            var technique = party[0].CharacterDefinition.Techniques.First(value => value.EnergyCost == 25);
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, technique);
            foreach (var actor in party) Assert.That(session.TryQueuePlayerAction(actor == party[0] ? action :
                new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend), out _), Is.True);
            Assert.That(session.PrepareRound(), Is.True); Assert.That(session.GetReservedEnergy(party[0]), Is.EqualTo(25));
            Assert.That(session.ReturnToSelection(), Is.True); Assert.That(session.GetReservedEnergy(party[0]), Is.Zero);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution(); session.CompleteScriptedEncounter();
            Assert.That(session.GetReservedEnergy(party[0]), Is.Zero); Assert.That(party[0].Energy, Is.EqualTo(30));
        }

        [TestCase("linen_bandage", ConsumableEffectKind.HealHealthPercent, .25f, 40, 20, 3, "")]
        [TestCase("medicinal_poultice", ConsumableEffectKind.HealHealthPercent, .5f, 110, 20, 3, "")]
        [TestCase("three_villages_preparation", ConsumableEffectKind.HealHealthPercent, 1f, 280, 5, 3, "")]
        [TestCase("clear_infusion", ConsumableEffectKind.RemoveOneCommonStatus, 1f, 60, 20, 3, "")]
        [TestCase("purified_salt", ConsumableEffectKind.RemoveAllCommonStatuses, 1f, 150, 5, 3, "")]
        [TestCase("waking_salts", ConsumableEffectKind.ReviveHealthPercent, .25f, 220, 5, 1, "")]
        [TestCase("preserved_breath", ConsumableEffectKind.ReviveHealthPercent, .5f, -1, 5, 1, "")]
        [TestCase("resonant_fragment", ConsumableEffectKind.RestoreEnergy, 30f, 250, 5, 1, "")]
        [TestCase("vein_core", ConsumableEffectKind.RestoreEnergy, 60f, -1, 5, 1, "")]
        [TestCase("bronze_powder", ConsumableEffectKind.ApplyStatus, 3f, 90, 20, 1, "vigor")]
        [TestCase("still_water", ConsumableEffectKind.ApplyStatus, 3f, 90, 20, 1, "defense_up")]
        [TestCase("golden_sip", ConsumableEffectKind.ApplyStatus, 3f, 100, 20, 1, "focus")]
        [TestCase("taut_cord", ConsumableEffectKind.ApplyStatus, 3f, 100, 20, 1, "haste")]
        [TestCase("memory_fragment", ConsumableEffectKind.GainLevel, 1f, -1, 5, 2, "")]
        public void AllFourteenConsumablesRetainTheApprovedContract(string id, ConsumableEffectKind kind,
            float value, int price, int cap, int context, string status)
        {
            var item = Item(id); Assert.That(item.ItemId, Is.EqualTo(id)); Assert.That(item.EffectKind, Is.EqualTo(kind));
            Assert.That(item.EffectValue, Is.EqualTo(value)); Assert.That(item.PurchasePrice, Is.EqualTo(price));
            Assert.That(item.MaximumQuantity, Is.EqualTo(cap)); Assert.That((int)item.UsageContext, Is.EqualTo(context));
            Assert.That(item.StatusId ?? "", Is.EqualTo(status)); Assert.That(item.Target, Is.EqualTo(ItemTarget.SinglePartyMember));
        }

        [TestCase("salt_crystal", TalismanEffectKind.MaximumHealthPercent, .12f, 0f)]
        [TestCase("bulkhead_stone", TalismanEffectKind.DefensePercent, .1f, 0f)]
        [TestCase("pit_tooth", TalismanEffectKind.AttackPercent, .1f, 0f)]
        [TestCase("amber_thread", TalismanEffectKind.TechniquePercent, .1f, 0f)]
        [TestCase("open_knot", TalismanEffectKind.EvasionFlat, 8f, 0f)]
        [TestCase("salt_eye", TalismanEffectKind.AccuracyAndCritical, 5f, .03f)]
        [TestCase("broken_seal", TalismanEffectKind.StartingEnergy, 45f, 0f)]
        [TestCase("current_ring", TalismanEffectKind.GuardAndDodgeEnergyPercent, .25f, 0f)]
        [TestCase("resonant_stone", TalismanEffectKind.FirstBasicAttackEnergy, 20f, 0f)]
        [TestCase("common_cup", TalismanEffectKind.HealingDonePercent, .15f, 0f)]
        [TestCase("amber_vial", TalismanEffectKind.HealingReceivedPercent, .2f, 0f)]
        [TestCase("unbroken_thread", TalismanEffectKind.SurviveFirstLethalHit, 1f, 0f)]
        [TestCase("white_fragment", TalismanEffectKind.DamageResistance, .15f, 0f)]
        [TestCase("abyss_scale", TalismanEffectKind.DamageResistance, .15f, 0f)]
        [TestCase("bare_stone", TalismanEffectKind.DamageResistance, .12f, 0f)]
        [TestCase("drivers_rope", TalismanEffectKind.NegateFirstControl, 1f, 0f)]
        [TestCase("broken_mask", TalismanEffectKind.ConditionalDamagePercent, .12f, 0f)]
        public void AllSeventeenTalismansRetainTheirUniqueEffectContract(string id, TalismanEffectKind kind, float primary, float secondary)
        {
            var item = Load<TalismanDefinition>("Assets/GameData/Items/Talismans/" + id + ".asset");
            Assert.That(item.ItemId, Is.EqualTo(id)); Assert.That(item.MaximumQuantity, Is.EqualTo(1));
            Assert.That(item.Rarity, Is.EqualTo(ItemRarity.Unique)); Assert.That(item.PurchasePrice, Is.EqualTo(-1));
            Assert.That(item.EffectKind, Is.EqualTo(kind)); Assert.That(item.PrimaryValue, Is.EqualTo(primary));
            Assert.That(item.SecondaryValue, Is.EqualTo(secondary));
        }

        [TestCase("salt_crystal")]
        [TestCase("bulkhead_stone")]
        [TestCase("pit_tooth")]
        [TestCase("amber_thread")]
        [TestCase("open_knot")]
        [TestCase("salt_eye")]
        public void StatTalismansApplyOnceBeforeOrdinaryBuffs(string id)
        {
            var go = new GameObject("roster stats fixture"); temporary.Add(go);
            var roster = go.AddComponent<PartyRosterComponent>();
            var items = Load<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            roster.Configure(Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"), items,
                Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
            var member = new PartyMemberSaveData { characterId = "kaelo", level = 30, equippedTalismanId = id };
            var stats = roster.CalculateEffectiveStats(member);
            var actor = CombatantState.CreatePartyMember("stats.fixture", 0, definition, 30, stats, stats.maxHealth, 30, 100,
                id, roster.FindTalismanDefinition(id));
            var baseStats = definition.CalculateStats(30); var effective = actor.GetEffectiveStats();
            Assert.That(effective.maxHealth, Is.EqualTo(Mathf.RoundToInt(baseStats.maxHealth * (id == "salt_crystal" ? 1.12f : 1f))));
            Assert.That(effective.attack, Is.EqualTo(Mathf.RoundToInt(baseStats.attack * (id == "pit_tooth" ? 1.1f : 1f))));
            Assert.That(effective.defense, Is.EqualTo(Mathf.RoundToInt(baseStats.defense * (id == "bulkhead_stone" ? 1.1f : 1f))));
            Assert.That(effective.technique, Is.EqualTo(Mathf.RoundToInt(baseStats.technique * (id == "amber_thread" ? 1.1f : 1f))));
            Assert.That(effective.evasion, Is.EqualTo(baseStats.evasion + (id == "open_knot" ? 8 : 0)));
            Assert.That(effective.accuracy, Is.EqualTo(baseStats.accuracy + (id == "salt_eye" ? 5 : 0)));
            Assert.That(actor.CriticalChance, Is.EqualTo(actor.BaseCriticalChance + (id == "salt_eye" ? .03f : 0f)).Within(.0001));
            actor.AddModifier(CombatModifierKind.AttackPercent, .2f, 3, 1, "buff");
            Assert.That(actor.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(effective.attack * 1.2f)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ADrainTransfersOnlyWhatWasTakenAndNeverExceedsRecipientCap(bool receive)
        {
            enemy.SpendEnergy(5); Begin(new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Defend));
            Assert.That(session.DrainEnergy(party[0], 90, receive ? enemy : null), Is.EqualTo(30));
            Assert.That(party[0].Energy, Is.Zero); Assert.That(enemy.Energy, Is.EqualTo(receive ? 100 : 95));
        }

        [Test]
        public void DrainProtectsEnemyCommitmentsToo()
        {
            var enemyDefinition = Object.Instantiate(content.FindEnemy("pressure_regulator_c1_maintenance_elite")); temporary.Add(enemyDefinition);
            enemy = CombatantState.CreateEnemy("item-test.enemy", "Elite", 0, enemyDefinition, 100, 100);
            Restart();
            for (int attempt = 0; attempt < 8 && session.EnemyActions.Single().Command != CombatCommandType.Technique; attempt++)
            {
                Begin(new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Defend));
                foreach (var selected in session.Timeline.ToArray()) session.ResolveAction(selected);
                session.FinishRound();
            }
            var action = session.EnemyActions.Single();
            Assert.That(action.Command, Is.EqualTo(CombatCommandType.Technique));
            Begin(new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Defend));
            int cost = action.Technique.EnergyCost;
            Assert.That(session.GetReservedEnergy(enemy), Is.EqualTo(cost));
            Assert.That(session.DrainEnergy(enemy, 100, party[0]), Is.EqualTo(100 - cost));
            session.ResolveAction(action); Assert.That(enemy.Energy, Is.Zero); Assert.That(session.GetReservedEnergy(enemy), Is.Zero);
        }

        [Test]
        public void StunReleasesReservationWithoutSpendingEnergyOrDiscount()
        {
            party[0].AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 0, 1, "discount");
            var technique = party[0].CharacterDefinition.Techniques.First(value => value.EnergyCost == 25);
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, technique);
            Begin(action); Assert.That(session.GetReservedEnergy(party[0]), Is.EqualTo(15));
            Status("stunned", party[0]); session.ResolveAction(action);
            Assert.That(session.GetReservedEnergy(party[0]), Is.Zero); Assert.That(party[0].Energy, Is.EqualTo(30));
            Assert.That(party[0].GetTechniqueCost(technique), Is.EqualTo(15));
        }

        [Test]
        public void LaterDiscountIsNotIncludedInTheReservationAndSurvivesThePayment()
        {
            var technique = party[0].CharacterDefinition.Techniques.First(value => value.EnergyCost == 25);
            var action = new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, technique);
            Begin(action); party[0].AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 0, 1, "late.discount");
            Assert.That(session.GetReservedEnergy(party[0]), Is.EqualTo(25));
            Assert.That(session.DrainEnergy(party[0], 100), Is.EqualTo(5));
            session.ResolveAction(action); Assert.That(party[0].Energy, Is.Zero);
            Assert.That(party[0].GetTechniqueCost(technique), Is.EqualTo(15));
        }

        [TestCase("linen_bandage")]
        [TestCase("resonant_fragment")]
        [TestCase("bronze_powder")]
        public void ACompletedItemActionCannotConsumeOrApplyAgain(string id)
        {
            party[1].ApplyDamage(200); var action = Bag(id); Begin(action);
            Assert.That(session.ResolveAction(action).ConsumeItem, Is.True);
            int health = party[1].CurrentHealth, energy = party[1].Energy;
            var second = session.ResolveAction(action);
            Assert.That(second.ConsumeItem, Is.False); Assert.That(second.Events, Is.Empty);
            Assert.That(party[1].CurrentHealth, Is.EqualTo(health)); Assert.That(party[1].Energy, Is.EqualTo(energy));
        }

        [Test]
        public void NativeHealingAndPurificationRespectReducedHealingAndUniqueStatuses()
        {
            Status("reduced_healing"); Status("protected"); Status("exhausted"); party[1].ApplyDamage(200);
            int before = party[1].CurrentHealth;
            int raw = Mathf.CeilToInt(party[1].MaximumHealth * .25f);
            Assert.That(Use("linen_bandage").ConsumeItem, Is.True);
            Assert.That(party[1].CurrentHealth - before, Is.EqualTo(Mathf.RoundToInt(raw * .8f)));
            session.FinishRound(); Assert.That(Use("purified_salt").ConsumeItem, Is.True);
            Assert.That(party[1].HasStatus("protected"), Is.True); Assert.That(party[1].HasStatus("exhausted"), Is.True);
            Assert.That(party[1].HasStatus("reduced_healing"), Is.False);
        }

        [Test]
        public void SilarPurificationUsesTheSameSingleNegativeEffectRuleAsInfusion()
        {
            var technique = party[2].CharacterDefinition.Techniques.Single(value => value.TechniqueId == "silar.shared_water");
            party[1].ApplyDamage(100); Status("vigor");
            party[1].AddModifier(CombatModifierKind.AttackPercent, -.2f, 3, 1, "attack.penalty");
            party[1].AddModifier(CombatModifierKind.EvasionFlat, -10, 3, 1, "evasion.penalty");
            party[2].GainEnergy(100);
            foreach (var actor in party)
                Assert.That(session.TryQueuePlayerAction(actor == party[2]
                    ? new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique, new[] { party[1].RuntimeId }, technique)
                    : new CombatActionSelection(actor.RuntimeId, CombatCommandType.Defend), out string error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
            session.ResolveAction(session.PlayerActions.Single(value => value.ActorRuntimeId == party[2].RuntimeId));
            Assert.That(party[1].HasStatus("vigor"), Is.True);
            Assert.That(party[1].Modifiers.Count(value => value.Value < 0), Is.EqualTo(1));
        }
    }
}
