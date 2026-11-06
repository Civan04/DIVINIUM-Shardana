using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class JonahTechniqueTests
    {
        private CombatContentCatalog content;
        private CombatSession session;
        private CombatantState[] party, enemies;
        private EnemyDefinition probe;
        private readonly List<Object> syntheticStates = new List<Object>();
        private int nextAction;
        private CombatantState Jonah => party[0];
        private CombatantState Kaelo => party[1];
        private CombatantState Arua => party[2];
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private TechniqueDefinition Technique(string id) =>
            Load<TechniqueDefinition>("Assets/GameData/Combat/Techniques/" + id + ".asset");

        private CombatantState Member(string id, int slot, int level, int energy)
        {
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(level);
            return CombatantState.CreatePartyMember("jonah-test." + id, slot, definition, level,
                stats, stats.maxHealth, energy, 100, "");
        }

        [SetUp]
        public void Setup()
        {
            content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            party = new[] { Member("jonah", 0, 30, 100), Member("kaelo", 1, 7, 30), Member("arua", 2, 30, 30) };
            probe = Object.Instantiate(content.FindEnemy("training_sentinel"));
            var data = new SerializedObject(probe);
            data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.ApplyModifiedPropertiesWithoutUndo();
            Restart();
        }

        private void Restart(int enemyCount = 1)
        {
            enemies = Enumerable.Range(0, enemyCount).Select(slot => CombatantState.CreateEnemy(
                "jonah-test.enemy." + slot, "Probe " + slot, slot, probe, 100, 100)).ToArray();
            session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"),
                7421, content, _ => true);
            session.Start(content.FindEncounter("prototype_combat_trial"), party, enemies);
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(probe);
            foreach (var state in syntheticStates) Object.DestroyImmediate(state);
            syntheticStates.Clear();
        }

        private void Begin(string name, CombatantState target = null, TechniqueDefinition kaeloTechnique = null,
            CombatCommandType kaeloCommand = CombatCommandType.Attack, bool aruaToll = false)
        {
            var technique = name == null ? null : Technique(name);
            foreach (var member in party.Where(member => !member.IsDefeated))
            {
                CombatActionSelection action;
                if (member == Jonah && technique != null)
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique,
                        target != null ? new[] { target.RuntimeId } : null, technique);
                else if (member == Kaelo && kaeloTechnique != null)
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique,
                        new[] { enemies[0].RuntimeId }, kaeloTechnique);
                else if (member == Kaelo && kaeloCommand != CombatCommandType.Attack)
                    action = new CombatActionSelection(member.RuntimeId, kaeloCommand,
                        new[] { kaeloCommand == CombatCommandType.Heal ? Kaelo.RuntimeId : enemies[0].RuntimeId });
                else if (member == Arua && aruaToll)
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique,
                        technique: Technique("arua_grave_toll"));
                else
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Attack, new[] { enemies[0].RuntimeId });
                Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            }
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution(); nextAction = 0;
        }

        private CombatActionResolution ResolveThrough(CombatantState actor)
        {
            while (nextAction < session.Timeline.Count)
            {
                var action = session.Timeline[nextAction++];
                var result = session.ResolveAction(action);
                if (action.ActorRuntimeId == actor.RuntimeId) return result;
            }
            Assert.Fail("No action for " + actor.RuntimeId); return null;
        }

        private void ResolveAll()
        {
            while (nextAction < session.Timeline.Count) session.ResolveAction(session.Timeline[nextAction++]);
        }

        [TestCase("jonah_fallen_kings_counsel")]
        [TestCase("jonah_castaways_gift")]
        public void SupportCannotTargetJonahHimself(string name)
        {
            var action = new CombatActionSelection(Jonah.RuntimeId, CombatCommandType.Technique,
                new[] { Jonah.RuntimeId }, Technique(name));
            Assert.That(session.TryQueuePlayerAction(action, out string error), Is.False);
            Assert.That(error, Is.EqualTo("self_target_forbidden"));
        }

        [Test]
        public void CounselBuffsOnlyTheChosenAllyAndKeepsItsOrdinaryDuration()
        {
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveThrough(Jonah);
            Assert.That(Kaelo.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Kaelo.BaseStats.attack * 1.2f)));
            Assert.That(Kaelo.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(Kaelo.BaseStats.speed * 1.2f)));
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
            Assert.That(Jonah.Modifiers.Count + Arua.Modifiers.Count, Is.EqualTo(0));
            Assert.That(Jonah.Energy, Is.EqualTo(75));
            ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.Modifiers.Single(m => m.Kind == CombatModifierKind.AttackPercent).RemainingRounds, Is.EqualTo(2));
            for (int round = 2; round <= 3; round++) { Begin(null); ResolveAll(); session.FinishRound(); }
            Assert.That(Kaelo.GetEffectiveStats().attack, Is.EqualTo(Kaelo.BaseStats.attack));
            Assert.That(Kaelo.GetEffectiveStats().speed, Is.EqualTo(Kaelo.BaseStats.speed));
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
        }

        [Test]
        public void CounselDiscountIsConsumedByOnlyTheNextExecutedTechnique()
        {
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveAll(); session.FinishRound();
            int energy = Kaelo.Energy;
            var fracture = Technique("kaelo_resonant_fracture");
            Begin(null, kaeloTechnique: fracture); ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.EqualTo(energy - 30));
            Assert.That(Kaelo.GetTechniqueCost(fracture), Is.EqualTo(40));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
        }

        [TestCase(CombatCommandType.Attack)]
        [TestCase(CombatCommandType.Defend)]
        [TestCase(CombatCommandType.Heal)]
        public void NonTechniqueCommandsDoNotConsumeTheDiscount(CombatCommandType command)
        {
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveAll(); session.FinishRound();
            Kaelo.ApplyDamage(30);
            Begin(null, kaeloCommand: command); ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
        }

        [Test]
        public void RepeatedCounselDoesNotStackStatsOrDiscount()
        {
            for (int round = 1; round <= 2; round++)
            {
                Begin("jonah_fallen_kings_counsel", Kaelo); ResolveAll(); session.FinishRound();
            }
            Assert.That(Kaelo.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Kaelo.BaseStats.attack * 1.2f)));
            Assert.That(Kaelo.Modifiers.Count(m => m.Kind == CombatModifierKind.TechniqueCostReduction), Is.EqualTo(1));
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
        }

        [Test]
        public void UnusedCounselDiscountDoesNotExpireAfterAnArbitraryRoundLimit()
        {
            foreach (var member in party) member.ApplyBarrier(100000, 200, 0);
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveAll(); session.FinishRound();
            for (int round = 2; round <= 100; round++) { Begin(null); ResolveAll(); session.FinishRound(); }
            Assert.That(session.RoundNumber, Is.EqualTo(101));
            TestContext.WriteLine("Unused discount cost at round 101=" + Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")));
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
        }

        [Test]
        public void CounselCannotRepriceAnAlreadyConfirmedTechnique()
        {
            Kaelo.GainEnergy(10);
            Begin("jonah_fallen_kings_counsel", Kaelo, Technique("kaelo_resonant_fracture"));
            ResolveThrough(Jonah);
            var result = ResolveThrough(Kaelo);
            Assert.That(result.ExecutedTechniqueId, Is.EqualTo("kaelo.resonant_fracture"));
            TestContext.WriteLine("Committed at 40; remaining=" + Kaelo.Energy + "; new discount retained=" + Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction));
            Assert.That(Kaelo.Energy, Is.EqualTo(0), "New benefits must not reprice an action already confirmed at 40.");
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.True);
        }

        [Test]
        public void FutureCounselDiscountDoesNotMakeAnUnaffordableTechniqueSelectable()
        {
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(Jonah.RuntimeId, CombatCommandType.Technique,
                new[] { Kaelo.RuntimeId }, Technique("jonah_fallen_kings_counsel")), out string error), Is.True, error);
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(Kaelo.RuntimeId, CombatCommandType.Technique,
                new[] { enemies[0].RuntimeId }, Technique("kaelo_resonant_fracture")), out error), Is.False);
            Assert.That(error, Is.EqualTo("not_enough_energy"));
        }

        [TestCase(30, false)]
        [TestCase(90, false)]
        [TestCase(30, true)]
        [TestCase(90, true)]
        public void GiftRespectsHealingModifiersEnergyCapAndExposed(int startingEnergy, bool reducedHealing)
        {
            Kaelo.GainEnergy(startingEnergy - Kaelo.Energy);
            Kaelo.ApplyDamage(60);
            if (reducedHealing) Kaelo.AddStatus(content.FindStatus("reduced_healing"), 1, 2, 1, "fixture");
            int health = Kaelo.CurrentHealth;
            Begin("jonah_castaways_gift", Kaelo); ResolveThrough(Jonah);
            int raw = Mathf.RoundToInt(Kaelo.MaximumHealth * .15f);
            int expected = Mathf.RoundToInt(raw * (reducedHealing ? .65f : 1f));
            Assert.That(Kaelo.CurrentHealth, Is.EqualTo(health + expected));
            Assert.That(Kaelo.Energy, Is.EqualTo(Mathf.Min(100, startingEnergy + 45)));
            Assert.That(Kaelo.HasStatus("exposed"), Is.True);
            Assert.That(Kaelo.FindStatus("exposed").RemainingRounds, Is.EqualTo(2));
            Assert.That(Jonah.Energy, Is.EqualTo(40));
        }

        [Test]
        public void GiftExposedKeepsItsTwoOrdinaryRounds()
        {
            Begin("jonah_castaways_gift", Kaelo); ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.FindStatus("exposed").RemainingRounds, Is.EqualTo(2));
            Begin(null); ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.HasStatus("exposed"), Is.True);
            Begin(null); ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.HasStatus("exposed"), Is.False);
        }

        [TestCase("jonah_fallen_kings_counsel", false)]
        [TestCase("jonah_fallen_kings_counsel", true)]
        [TestCase("jonah_castaways_gift", false)]
        [TestCase("jonah_castaways_gift", true)]
        public void SupportWithAKnockedOutRecipientDoesNotSpendEnergyOrDiscount(string name, bool discounted)
        {
            if (discounted) Jonah.AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 99, 1, "fixture");
            Begin(name, Kaelo);
            Kaelo.ApplyDamage(Kaelo.MaximumHealth);
            var result = ResolveThrough(Jonah);
            Assert.That(Kaelo.IsDefeated, Is.True);
            Assert.That(string.IsNullOrEmpty(result.ExecutedTechniqueId), Is.True);
            TestContext.WriteLine(name + "; discounted=" + discounted + "; remaining Energy=" + Jonah.Energy +
                "; discount retained=" + Jonah.HasModifier(CombatModifierKind.TechniqueCostReduction));
            Assert.That(Jonah.Energy, Is.EqualTo(100));
            Assert.That(Jonah.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.EqualTo(discounted));
            Assert.That(Jonah.HasUsedTechnique(Technique(name).TechniqueId), Is.False);
        }

        [Test]
        public void CountercurrentDamagesAndWeakensTheEnemyFormationOnly()
        {
            Restart(2);
            Begin("jonah_countercurrent"); var result = ResolveThrough(Jonah);
            Assert.That(result.Events.Where(e => e.Kind == CombatEventKind.Damage).Select(e => e.TargetRuntimeId), Is.EquivalentTo(enemies.Select(e => e.RuntimeId)));
            foreach (var enemy in enemies)
            {
                Assert.That(enemy.HasStatus("countercurrent"), Is.True);
                Assert.That(enemy.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(enemy.BaseStats.attack * .85f)));
                Assert.That(enemy.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(enemy.BaseStats.speed * .85f)));
            }
            Assert.That(party.All(member => member.CurrentHealth == member.MaximumHealth && !member.HasStatus("countercurrent")), Is.True);
            Assert.That(Jonah.Energy, Is.EqualTo(60));
        }

        [TestCase(false, false, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(true, true, false, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, true, false, true)]
        public void CountercurrentOnlyDelaysPendingNonImmuneCharges(bool charged, bool release, bool acted, bool immune)
        {
            Begin("jonah_countercurrent");
            var timeline = (List<CombatActionSelection>)typeof(CombatSession).GetField("timeline", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
            var original = timeline.Single(action => action.ActorRuntimeId == enemies[0].RuntimeId);
            var enemyTechnique = charged ? Technique("c1_checkpoint_lunge")
                : Load<TechniqueDefinition>("Assets/GameData/Combat/EnemyTechniques/concord_ordered_shove.asset");
            Assert.That(enemyTechnique, Is.Not.Null);
            var pending = new CombatActionSelection(enemies[0].RuntimeId, CombatCommandType.Technique,
                new[] { Kaelo.RuntimeId }, enemyTechnique, isChargeRelease: release);
            timeline[timeline.IndexOf(original)] = pending;
            if (acted) { timeline.Remove(pending); timeline.Insert(0, pending); }
            if (immune) enemies[0].AddStatus(content.FindStatus("delay_immunity"), 1, 1, 1, "fixture");
            Jonah.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "fixture");
            int before = pending.Initiative;
            var result = session.ResolveAction(timeline.Single(action => action.ActorRuntimeId == Jonah.RuntimeId));
            bool delayed = charged && !acted && !immune;
            Assert.That(pending.Initiative, Is.EqualTo(before - (delayed ? 20 : 0)));
            Assert.That(result.Events.Any(e => e.Detail == "initiative_delayed"), Is.EqualTo(delayed));
        }

        [Test]
        public void CountercurrentAndGraveTollKeepOnlyTheStrongerAttackDebuff()
        {
            Arua.GainEnergy(70);
            Jonah.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "fixture");
            Arua.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "fixture");
            Begin("jonah_countercurrent", aruaToll: true);
            ResolveThrough(Arua);
            Assert.That(enemies[0].HasStatus("countercurrent") && enemies[0].HasStatus("provoked"), Is.True);
            TestContext.WriteLine("Native Marea + Rintocco ATK=" + enemies[0].GetEffectiveStats().attack + "; base=" + enemies[0].BaseStats.attack);
            Assert.That(enemies[0].GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(enemies[0].BaseStats.attack * .85f)));
        }

        [Test]
        public void KingdomRemovesOneEnemyBuffWithoutRemovingNegativeStatesOrAllyBuffs()
        {
            Restart(2);
            foreach (var actor in party.Concat(enemies))
            {
                actor.AddStatus(content.FindStatus("vigor"), 1, 2, 1, "fixture");
                actor.AddStatus(content.FindStatus("protected"), 1, 2, 1, "fixture");
            }
            foreach (var enemy in enemies) enemy.AddStatus(content.FindStatus("weakened"), 1, 2, 1, "fixture");
            Begin("jonah_sunken_kingdom"); var result = ResolveThrough(Jonah);
            Assert.That(result.Events.Where(e => e.Kind == CombatEventKind.Damage).Select(e => e.TargetRuntimeId), Is.EquivalentTo(enemies.Select(e => e.RuntimeId)));
            foreach (var enemy in enemies)
            {
                Assert.That(enemy.Statuses.Count(s => s.Definition.Category == StatusCategory.Positive), Is.EqualTo(1));
                Assert.That(enemy.HasStatus("weakened"), Is.True);
            }
            foreach (var member in party)
                Assert.That(member.HasStatus("vigor") && member.HasStatus("protected"), Is.True);
        }

        [Test]
        public void KingdomBenefitsOnlyLivingAlliesAndCapsEnergyIncludingItsCaster()
        {
            Kaelo.GainEnergy(65);
            Arua.ApplyDamage(Arua.MaximumHealth);
            Jonah.ApplyDamage(30);
            int health = Jonah.CurrentHealth;
            Begin("jonah_sunken_kingdom"); ResolveThrough(Jonah);
            Assert.That(Jonah.Energy, Is.EqualTo(10));
            Assert.That(Kaelo.Energy, Is.EqualTo(100));
            Assert.That(Jonah.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.attack * 1.15f)));
            Assert.That(Jonah.GetEffectiveStats().defense, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.defense * 1.15f)));
            Assert.That(Jonah.CurrentHealth, Is.EqualTo(health));
            Assert.That(Arua.IsDefeated, Is.True);
            Assert.That(Arua.Modifiers, Is.Empty);
            Assert.That(Arua.Energy, Is.EqualTo(30));
        }

        [Test]
        public void ExistingDiscountIsFrozenAndRenewedCounselIsKeptForTheFollowingTechnique()
        {
            Kaelo.AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 0, "old");
            Begin("jonah_fallen_kings_counsel", Kaelo, Technique("kaelo_resonant_fracture"));
            ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.Zero);
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.True);
            ResolveAll(); session.FinishRound(); Kaelo.GainEnergy(30);
            Begin(null, kaeloTechnique: Technique("kaelo_resonant_fracture")); ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.Zero);
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
        }

        [TestCase("stunned", false)]
        [TestCase("silenced", false)]
        [TestCase("stunned", true)]
        [TestCase("silenced", true)]
        public void BlockedTechniqueDoesNotSpendItsDiscountOrANewlyReceivedDiscount(string status, bool newCounsel)
        {
            if (newCounsel) Kaelo.GainEnergy(10);
            else Kaelo.AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 0, "old");
            int energy = Kaelo.Energy;
            Begin(newCounsel ? "jonah_fallen_kings_counsel" : null, Kaelo, Technique("kaelo_resonant_fracture"));
            Kaelo.AddStatus(content.FindStatus(status), 1, 1, 1, "fixture");
            var result = ResolveThrough(Kaelo);
            Assert.That(string.IsNullOrEmpty(result.ExecutedTechniqueId), Is.True);
            Assert.That(Kaelo.Energy, Is.EqualTo(energy));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.True);
            Assert.That(Kaelo.HasUsedTechnique(Technique("kaelo_resonant_fracture").TechniqueId), Is.False);
        }

        [Test]
        public void LaterDiscountDoesNotCoverAnExternalShortfallAgainstCommittedCost()
        {
            Kaelo.GainEnergy(10);
            Begin("jonah_fallen_kings_counsel", Kaelo, Technique("kaelo_resonant_fracture"));
            // A raw fixture withdrawal is not an implemented enemy Energy-steal mechanic.
            Kaelo.SpendEnergy(10);
            var result = ResolveThrough(Kaelo);
            Assert.That(string.IsNullOrEmpty(result.ExecutedTechniqueId), Is.True);
            Assert.That(Kaelo.Energy, Is.EqualTo(30));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.True);
            Assert.That(result.Events.Any(e => e.Kind == CombatEventKind.Failed && e.Detail == "not_enough_energy"), Is.True);
        }

        [Test]
        public void ResolvingTheSameTechniqueTwiceDoesNotRepeatPaymentOrEffects()
        {
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveThrough(Jonah);
            var action = session.Timeline.Single(value => value.ActorRuntimeId == Jonah.RuntimeId);
            var again = session.ResolveAction(action);
            Assert.That(Jonah.Energy, Is.EqualTo(75));
            Assert.That(string.IsNullOrEmpty(again.ExecutedTechniqueId), Is.True);
            Assert.That(again.Events.Any(e => e.Kind == CombatEventKind.Modifier), Is.False);
        }

        private void QueueAttacksWithKaeloTechnique()
        {
            foreach (var actor in party)
                Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(actor.RuntimeId,
                    actor == Kaelo ? CombatCommandType.Technique : CombatCommandType.Attack,
                    new[] { enemies[0].RuntimeId }, actor == Kaelo ? Technique("kaelo_resonant_fracture") : null), out _), Is.True);
        }

        [Test]
        public void ReturningToSelectionRebuildsTheCommitmentWithoutSpendingAnything()
        {
            Kaelo.GainEnergy(10); QueueAttacksWithKaeloTechnique();
            Assert.That(session.PrepareRound(), Is.True);
            Assert.That(session.ReturnToSelection(), Is.True);
            Assert.That(Kaelo.Energy, Is.EqualTo(40));
            Kaelo.AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 1, "fixture");
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution(); nextAction = 0;
            ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.EqualTo(10));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
        }

        [Test]
        public void RememberedActionUsesTheNewRoundCostNotThePreviousSnapshot()
        {
            Kaelo.GainEnergy(10);
            Begin(null, kaeloTechnique: Technique("kaelo_resonant_fracture"));
            var previous = session.Timeline.Single(action => action.ActorRuntimeId == Kaelo.RuntimeId);
            ResolveAll(); session.FinishRound(); Kaelo.GainEnergy(40);
            Kaelo.AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 2, "fixture");
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(Jonah.RuntimeId, CombatCommandType.Attack,
                new[] { enemies[0].RuntimeId }), out _), Is.True);
            Assert.That(session.TryQueueRememberedPlayerAction(previous, out var queued), Is.True);
            Assert.That(queued, Is.Not.SameAs(previous));
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(Arua.RuntimeId, CombatCommandType.Attack,
                new[] { enemies[0].RuntimeId }), out _), Is.True);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution(); nextAction = 0;
            ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.EqualTo(10));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
        }

        [Test]
        public void DiscountCanReduceTheCostToZeroButCannotGenerateEnergy()
        {
            Kaelo.AddModifier(CombatModifierKind.TechniqueCostReduction, 100, 1, 1, "fixture");
            Begin(null, kaeloTechnique: Technique("kaelo_resonant_fracture"));
            ResolveThrough(Kaelo);
            Assert.That(Kaelo.Energy, Is.EqualTo(30));
            Assert.That(Kaelo.HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PreparedChargePaysOnceAndDoesNotConsumeANewDiscountAtReleaseOrInterruption(bool interrupt)
        {
            var data = new SerializedObject(probe);
            data.FindProperty("techniques").arraySize = 1;
            data.FindProperty("techniques").GetArrayElementAtIndex(0).objectReferenceValue = Technique("c1_checkpoint_lunge");
            data.ApplyModifiedPropertiesWithoutUndo();
            Begin(null);
            var timeline = (List<CombatActionSelection>)typeof(CombatSession).GetField("timeline", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
            var original = timeline.Single(action => action.ActorRuntimeId == enemies[0].RuntimeId);
            var preparation = new CombatActionSelection(enemies[0].RuntimeId, CombatCommandType.Technique,
                new[] { Kaelo.RuntimeId }, Technique("c1_checkpoint_lunge"));
            timeline[timeline.IndexOf(original)] = preparation;
            enemies[0].AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 1, "fixture");
            var first = session.ResolveAction(preparation);
            Assert.That(first.Events.Any(e => e.Kind == CombatEventKind.ChargePrepared), Is.True);
            Assert.That(enemies[0].Energy, Is.EqualTo(85));
            Assert.That(enemies[0].HasModifier(CombatModifierKind.TechniqueCostReduction), Is.False);
            session.FinishRound(); Begin(null);
            enemies[0].AddModifier(CombatModifierKind.TechniqueCostReduction, 10, 1, 2, "new");
            if (interrupt) enemies[0].AddStatus(content.FindStatus("silenced"), 1, 1, 2, "fixture");
            var release = session.Timeline.Single(action => action.ActorRuntimeId == enemies[0].RuntimeId);
            Assert.That(release.IsChargeRelease, Is.True);
            var second = session.ResolveAction(release);
            Assert.That(second.Events.Any(e => e.Kind == (interrupt ? CombatEventKind.ChargeCancelled : CombatEventKind.ChargeReleased)), Is.True);
            Assert.That(enemies[0].Energy, Is.EqualTo(85));
            Assert.That(enemies[0].HasModifier(CombatModifierKind.TechniqueCostReduction), Is.True);
        }

        private StatusDefinition StatStatus(StatusEffectKind kind, float value)
        {
            var state = Object.Instantiate(content.FindStatus("vigor")); syntheticStates.Add(state);
            var data = new SerializedObject(state);
            data.FindProperty("statusId").stringValue = "jonah-test.stat-" + syntheticStates.Count;
            var effect = data.FindProperty("effects").GetArrayElementAtIndex(0);
            effect.FindPropertyRelative("effectKind").intValue = (int)kind;
            effect.FindPropertyRelative("value").floatValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            return state;
        }

        private static float Stat(CombatStatBlock stats, CombatModifierKind kind)
        {
            switch (kind)
            {
                case CombatModifierKind.AttackPercent: return stats.attack;
                case CombatModifierKind.DefensePercent: return stats.defense;
                case CombatModifierKind.TechniquePercent: return stats.technique;
                case CombatModifierKind.SpeedPercent: return stats.speed;
                case CombatModifierKind.AccuracyFlat: return stats.accuracy;
                default: return stats.evasion;
            }
        }

        [TestCase(CombatModifierKind.AttackPercent, StatusEffectKind.AttackPercent)]
        [TestCase(CombatModifierKind.DefensePercent, StatusEffectKind.DefensePercent)]
        [TestCase(CombatModifierKind.TechniquePercent, StatusEffectKind.TechniquePercent)]
        [TestCase(CombatModifierKind.SpeedPercent, StatusEffectKind.SpeedPercent)]
        [TestCase(CombatModifierKind.AccuracyFlat, StatusEffectKind.AccuracyFlat)]
        [TestCase(CombatModifierKind.EvasionFlat, StatusEffectKind.EvasionFlat)]
        public void MixedSourcesUseTheStrongestBuffAndDebuffWithoutStacking(CombatModifierKind modifier, StatusEffectKind status)
        {
            bool percent = modifier != CombatModifierKind.AccuracyFlat && modifier != CombatModifierKind.EvasionFlat;
            float unit = percent ? .01f : 1f;
            Jonah.AddModifier(modifier, 15 * unit, 3, 1, "fixture");
            Jonah.AddModifier(modifier, -10 * unit, 3, 1, "fixture");
            Jonah.AddStatus(StatStatus(status, 20 * unit), 1, 2, 1, "fixture");
            Jonah.AddStatus(StatStatus(status, -15 * unit), 1, 2, 1, "fixture");
            Jonah.AddStatus(StatStatus(status, 10 * unit), 1, 2, 1, "weaker");
            float initial = Stat(Jonah.BaseStats, modifier);
            float expected = percent ? Mathf.RoundToInt(initial * 1.05f) : initial + 5;
            Assert.That(Stat(Jonah.GetEffectiveStats(), modifier), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpposingModifiersWorkRegardlessOfApplicationOrder(bool debuffFirst)
        {
            Jonah.AddModifier(CombatModifierKind.AttackPercent, debuffFirst ? -.15f : .2f, 2, 1, "first");
            Jonah.AddModifier(CombatModifierKind.AttackPercent, debuffFirst ? .2f : -.15f, 2, 1, "second");
            Assert.That(Jonah.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.attack * 1.05f)));
            Assert.That(Jonah.Modifiers.Count, Is.EqualTo(2));
        }

        [TestCase(.5f, .3f)]
        [TestCase(-.5f, -.3f)]
        public void OrdinaryStatCapsStillApply(float value, float capped)
        {
            Jonah.AddModifier(CombatModifierKind.AttackPercent, value, 2, 1, "fixture");
            Assert.That(Jonah.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.attack * (1 + capped))));
        }

        [Test]
        public void ExpiringTheStrongerStateRestoresTheStillActiveWeakerModifier()
        {
            Jonah.AddModifier(CombatModifierKind.AttackPercent, .1f, 3, 1, "fixture");
            Jonah.AddStatus(StatStatus(StatusEffectKind.AttackPercent, .2f), 1, 1, 1, "fixture");
            Assert.That(Jonah.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.attack * 1.2f)));
            Jonah.TickStatusesAtRoundEnd(2, new List<CombatStatusState>());
            Assert.That(Jonah.GetEffectiveStats().attack, Is.EqualTo(Mathf.RoundToInt(Jonah.BaseStats.attack * 1.1f)));
        }

        [Test]
        public void NewBattleStateDoesNotCarryAnUnusedDiscount()
        {
            Begin("jonah_fallen_kings_counsel", Kaelo); ResolveThrough(Jonah);
            Assert.That(Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
            var nextBattleKaelo = Member("kaelo", 1, 7, 30);
            Assert.That(nextBattleKaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(40));
            Assert.That(nextBattleKaelo.Modifiers, Is.Empty);
        }

        [Test]
        public void NativeKitKeepsItsCostsLevelsAndSerializedModifierIds()
        {
            Assert.That((int)CombatModifierKind.TechniqueCostReduction, Is.EqualTo(11));
            var techniques = new[] { "fallen_kings_counsel", "countercurrent", "castaways_gift", "sunken_kingdom" }
                .Select(id => Technique("jonah_" + id)).ToArray();
            Assert.That(techniques.Select(technique => technique.EnergyCost), Is.EqualTo(new[] { 25, 40, 60, 100 }));
            Assert.That(techniques.Select(technique => technique.UnlockLevel), Is.EqualTo(new[] { 1, 5, 9, 13 }));
            Assert.That(techniques[0].Effects.Single(e => e.ModifierKind == CombatModifierKind.TechniqueCostReduction).DurationRounds, Is.Zero);
        }

        [Test]
        public void DiscountDetailsShowNextTechniqueAndEnergyRatherThanRoundsOrPercentages()
        {
            var host = new GameObject("Inactive Jonah description fixture"); host.SetActive(false);
            try
            {
                var controller = host.AddComponent<GameMenuController>();
                string details = (string)typeof(GameMenuController).GetMethod("BuildTechniqueEffects", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, new object[] { Technique("jonah_fallen_kings_counsel") });
                Assert.That(details, Does.Contain("next executed technique").Or.Contain("prossima tecnica eseguita"));
                Assert.That(details, Does.Not.Contain("99"));
                var modifier = new CombatModifierState(CombatModifierKind.TechniqueCostReduction, 10, 1, 1, "fixture");
                Assert.That(modifier.ExpiresByRound, Is.False);
                Assert.That(modifier.TickAtRoundEnd(500), Is.False);
                string duration = (string)typeof(CombatController).GetMethod("ModifierDuration", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { modifier });
                Assert.That(duration, Does.Contain("next executed technique").Or.Contain("prossima tecnica eseguita"));
                string value = (string)typeof(CombatController).GetMethod("FormatModifierValue", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { modifier });
                Assert.That(value, Is.EqualTo("-10 EN"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase("en")]
        [TestCase("it")]
        public void DiscountTimingLabelsExistInBothLanguages(string language)
        {
            var combat = LocalizationEditorSettings.GetStringTableCollection("UI_Combat").StringTables
                .Single(table => table.LocaleIdentifier.Code == language);
            var game = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu").StringTables
                .Single(table => table.LocaleIdentifier.Code == language);
            Assert.That(combat.GetEntry("status.details.until_next_technique")?.Value, Is.Not.Null.And.Not.Empty);
            Assert.That(game.GetEntry("party.technique.until_next_technique")?.Value, Is.Not.Null.And.Not.Empty);
        }
    }
}
