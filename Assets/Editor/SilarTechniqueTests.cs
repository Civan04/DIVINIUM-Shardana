using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class SilarTechniqueTests
    {
        private CombatContentCatalog content;
        private CombatSession session;
        private CombatantState[] party;
        private EnemyDefinition probe;
        private CombatantState Silar => party[0];
        private CombatantState Kaelo => party[1];
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private CombatantState Member(string id, int slot, TalismanDefinition talisman = null)
        {
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(30);
            return CombatantState.CreatePartyMember("silar-probe." + id, slot, definition, 30,
                stats, stats.maxHealth, 100, 100, talisman?.ItemId ?? "", talisman);
        }

        [SetUp]
        public void Setup()
        {
            content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            party = new[] { Member("silar", 0), Member("kaelo", 1), Member("arua", 2), Member("tiria", 3) };
            probe = Object.Instantiate(content.FindEnemy("training_sentinel"));
            var data = new SerializedObject(probe);
            data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.ApplyModifiedPropertiesWithoutUndo();
            Restart();
        }

        private void Restart()
        {
            session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"),
                7421, content, _ => true);
            session.Start(content.FindEncounter("prototype_combat_trial"), party,
                new[] { CombatantState.CreateEnemy("silar-probe.enemy", "Probe", 0, probe, 100, 100) });
        }

        [TearDown] public void Cleanup() { Object.DestroyImmediate(probe); }

        private TechniqueDefinition Technique(string name) =>
            Load<TechniqueDefinition>("Assets/GameData/Combat/Techniques/silar_" + name + ".asset");

        private void Begin(string name, CombatantState target = null, TechniqueDefinition aruaTechnique = null)
        {
            var technique = name == null ? null : Technique(name);
            foreach (var member in party.Where(member => !member.IsDefeated))
            {
                CombatActionSelection action;
                if (member == Silar && technique != null)
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique,
                        target != null ? new[] { target.RuntimeId } : null, technique);
                else if (member == party[2] && aruaTechnique != null)
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique, technique: aruaTechnique);
                else
                    action = new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend);
                Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            }
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
        }

        private CombatActionResolution ResolveSilar() =>
            session.ResolveAction(session.Timeline.Single(action => action.ActorRuntimeId == Silar.RuntimeId));

        private void ResolveAll()
        {
            foreach (var action in session.Timeline.ToArray()) session.ResolveAction(action);
        }

        [Test]
        public void BasicHealIsRepeatableWithoutSpendingOrGeneratingEnergy()
        {
            Kaelo.ApplyDamage(Kaelo.MaximumHealth - 1);
            Silar.SpendEnergy(70);
            foreach (var member in party) member.ApplyBarrier(100000, 10, 0);
            int expected = Mathf.RoundToInt(Kaelo.MaximumHealth * .12f + Silar.GetEffectiveStats().technique * .7f);
            for (int round = 1; round <= 2; round++)
            {
                foreach (var member in party)
                {
                    var action = member == Silar
                        ? new CombatActionSelection(member.RuntimeId, CombatCommandType.Heal, new[] { Kaelo.RuntimeId })
                        : new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend);
                    Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
                }
                Assert.That(session.PrepareRound(), Is.True);
                session.BeginResolution();
                int before = Kaelo.CurrentHealth;
                ResolveAll();
                session.FinishRound();
                Assert.That(Kaelo.CurrentHealth - before, Is.EqualTo(expected));
                Assert.That(Silar.Energy, Is.EqualTo(30));
                Assert.That(Silar.UniversalHealUsed, Is.False);
            }
        }

        [Test]
        public void MendingMatchesNativeHealFormulaCostAndSingleTarget()
        {
            Kaelo.ApplyDamage(Kaelo.MaximumHealth - 1);
            Begin("mending_the_breath", Kaelo);
            var result = ResolveSilar();
            int expected = Mathf.RoundToInt(Kaelo.MaximumHealth * .12f + Silar.GetEffectiveStats().technique * .95f);
            Assert.That(Kaelo.CurrentHealth, Is.EqualTo(1 + expected));
            Assert.That(result.Events.Single(e => e.Detail == "technique_heal").Amount, Is.EqualTo(expected));
            Assert.That(Silar.Energy, Is.EqualTo(75));
            Assert.That(Kaelo.HasStatus("thread"), Is.True);
            Assert.That(party.Where(member => member != Kaelo).Any(member => member.HasStatus("thread")), Is.False);
        }

        [Test]
        public void ThreadHasExactlyTwoPulsesIncludingTheApplicationRound()
        {
            Kaelo.ApplyDamage(Kaelo.MaximumHealth - 1);
            // Absorb native enemy attacks without changing the heal or Filo definition.
            foreach (var member in party) member.ApplyBarrier(100000, 10, 0);
            var pulses = new List<int>();
            for (int round = 1; round <= 3; round++)
            {
                Begin(round == 1 ? "mending_the_breath" : null, round == 1 ? Kaelo : null);
                ResolveAll();
                var end = session.FinishRound();
                var events = end.Events.Where(e => e.Detail == "periodic_heal" && e.TargetRuntimeId == Kaelo.RuntimeId).ToArray();
                pulses.Add(events.Length);
                foreach (var pulse in events)
                    Assert.That(pulse.Amount, Is.EqualTo(Mathf.CeilToInt(Kaelo.MaximumHealth * .04f)));
            }
            TestContext.WriteLine("Filo pulses at end of rounds 1/2/3: " + string.Join(",", pulses));
            Assert.That(pulses, Is.EqualTo(new[] { 1, 1, 0 }));
            Assert.That(Kaelo.HasStatus("thread"), Is.False);
        }

        [Test]
        public void RefreshingThreadRenewsTwoPulsesWithoutStackingThem()
        {
            foreach (var member in party) member.ApplyBarrier(100000, 10, 0);
            var pulses = new List<int>();
            for (int round = 1; round <= 4; round++)
            {
                Begin(round <= 2 ? "mending_the_breath" : null, round <= 2 ? Kaelo : null);
                ResolveAll();
                // Keep room for the periodic heal, independently of the immediate heal.
                Kaelo.ApplyNonLethalPeriodicDamage(Kaelo.MaximumHealth);
                var end = session.FinishRound();
                var events = end.Events.Where(e => e.Detail == "periodic_heal" && e.TargetRuntimeId == Kaelo.RuntimeId).ToArray();
                pulses.Add(events.Length);
                foreach (var pulse in events)
                    Assert.That(pulse.Amount, Is.EqualTo(Mathf.CeilToInt(Kaelo.MaximumHealth * .04f)));
            }
            Assert.That(pulses, Is.EqualTo(new[] { 1, 1, 1, 0 }));
            Assert.That(Kaelo.HasStatus("thread"), Is.False);
        }

        [Test]
        public void SharedWaterHealsAndRemovesOnlyOneCommonPerLivingAlly()
        {
            foreach (var member in party)
            {
                member.ApplyDamage(150);
                foreach (string id in new[] { "weakened", "fracture", "slowed", "abyssal_mark" })
                    member.AddStatus(content.FindStatus(id), 1, 3, 1, "fixture");
            }
            var before = party.Select(member => member.CurrentHealth).ToArray();
            Begin("shared_water");
            ResolveSilar();
            for (int i = 0; i < party.Length; i++)
            {
                var member = party[i];
                Assert.That(member.CurrentHealth - before[i],
                    Is.EqualTo(Mathf.RoundToInt(member.MaximumHealth * .07f + Silar.GetEffectiveStats().technique * .45f)));
                Assert.That(member.Statuses.Count(status => status.Definition.DispelGroup == StatusDispelGroup.Common), Is.EqualTo(1));
                Assert.That(member.HasStatus("slowed"), Is.True);
                Assert.That(member.HasStatus("abyssal_mark"), Is.True);
            }
            Assert.That(Silar.Energy, Is.EqualTo(60));
        }

        [Test]
        public void SharedWaterDoesNotReviveAKnockedOutAlly()
        {
            Kaelo.ApplyDamage(Kaelo.MaximumHealth);
            Begin("shared_water");
            ResolveSilar();
            Assert.That(Kaelo.IsDefeated, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnseveredThreadProtectsOneAllyOrSelfForThreeOrdinaryRounds(bool self)
        {
            var target = self ? Silar : Kaelo;
            Begin("unsevered_thread", target);
            ResolveSilar();
            Assert.That(target.BarrierHealth,
                Is.EqualTo(Mathf.RoundToInt(target.MaximumHealth * .2f + Silar.GetEffectiveStats().technique * .8f)));
            Assert.That(party.Where(member => member != target).All(member => member.BarrierHealth == 0 && !member.HasStatus("unsevered_thread")), Is.True);
            Assert.That(Silar.Energy, Is.EqualTo(40));
            for (int round = 1; round <= 4; round++)
            {
                bool expired = target.TickBarrierAtRoundEnd(round);
                target.TickStatusesAtRoundEnd(round, new List<CombatStatusState>());
                Assert.That(expired, Is.EqualTo(round == 4));
                Assert.That(target.HasStatus("unsevered_thread"), Is.EqualTo(round < 4));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DifferentOneHpProtectionsDoNotStack(bool talisman)
        {
            if (talisman)
            {
                party[1] = Member("kaelo", 1,
                    Load<TalismanDefinition>("Assets/GameData/Items/Talismans/unbroken_thread.asset"));
                Restart();
            }
            var target = talisman ? Kaelo : party[2];
            Begin("unsevered_thread", target);
            ResolveSilar();
            if (!talisman) target.AddStatus(content.FindStatus("burden_anchor"), 1, 1, session.RoundNumber, "fixture.arua");
            target.AddStatus(content.FindStatus("protected"), 1, 2, session.RoundNumber, "fixture");
            var first = target.ApplyIncomingDamage(target.CurrentHealth + target.BarrierHealth + 1000);
            Assert.That(target.HasStatus("unsevered_thread"), Is.False);
            Assert.That(target.HasStatus("burden_anchor"), Is.False);
            Assert.That(target.HasStatus("protected"), Is.True, "Non-lethal protections must not be consumed together.");
            var second = target.ApplyIncomingDamage(1000);
            TestContext.WriteLine("Talisman=" + talisman + "; first prevented=" + first.LethalHitPrevented +
                "; second prevented=" + second.LethalHitPrevented + "; HP=" + target.CurrentHealth);
            Assert.That(first.LethalHitPrevented, Is.True);
            Assert.That(second.LethalHitPrevented, Is.False, "Different sources must not grant consecutive 1 HP survivals.");
            Assert.That(target.IsDefeated, Is.True);
        }

        [Test]
        public void AnchorAppliedBeforeThreadAlsoSharesItsActivation()
        {
            var arua = party[2];
            arua.AddStatus(content.FindStatus("burden_anchor"), 1, 1, session.RoundNumber, "fixture.arua");
            Begin("unsevered_thread", arua);
            ResolveSilar();
            Assert.That(arua.ApplyIncomingDamage(arua.CurrentHealth + arua.BarrierHealth + 1000).LethalHitPrevented, Is.True);
            Assert.That(arua.HasStatus("burden_anchor"), Is.False);
            Assert.That(arua.HasStatus("unsevered_thread"), Is.False);
            Assert.That(arua.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
            Assert.That(arua.IsDefeated, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AFreshThreadCastCanProtectAgainWithoutRestoringASpentTalisman(bool talisman)
        {
            if (talisman)
            {
                party[1] = Member("kaelo", 1,
                    Load<TalismanDefinition>("Assets/GameData/Items/Talismans/unbroken_thread.asset"));
                Restart();
            }
            Begin("unsevered_thread", Kaelo);
            ResolveAll();
            session.FinishRound();
            Assert.That(Kaelo.ApplyIncomingDamage(Kaelo.CurrentHealth + Kaelo.BarrierHealth + 1000).LethalHitPrevented, Is.True);
            Assert.That(Kaelo.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
            Assert.That(Kaelo.IsDefeated, Is.True);
            Kaelo.Revive(.5f);
            Silar.GainEnergy(100);
            Begin("unsevered_thread", Kaelo);
            ResolveSilar();
            Assert.That(Kaelo.ApplyIncomingDamage(Kaelo.CurrentHealth + Kaelo.BarrierHealth + 1000).LethalHitPrevented, Is.True);
            Assert.That(Kaelo.CurrentHealth, Is.EqualTo(1));
            Assert.That(Kaelo.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
            Assert.That(Kaelo.IsDefeated, Is.True);
        }

        [Test]
        public void AbsorbedHitsAndNaturalThreadExpiryDoNotSpendTheTalisman()
        {
            party[1] = Member("kaelo", 1,
                Load<TalismanDefinition>("Assets/GameData/Items/Talismans/unbroken_thread.asset"));
            Restart();
            Begin("unsevered_thread", Kaelo);
            ResolveSilar();
            var absorbed = Kaelo.ApplyIncomingDamage(1);
            Assert.That(absorbed.BarrierDamage, Is.EqualTo(1));
            Assert.That(absorbed.HealthDamage, Is.EqualTo(0));
            Assert.That(absorbed.LethalHitPrevented, Is.False);
            Assert.That(Kaelo.HasStatus("unsevered_thread"), Is.True);
            for (int round = 1; round <= 4; round++)
            {
                Kaelo.TickBarrierAtRoundEnd(round);
                Kaelo.TickStatusesAtRoundEnd(round, new List<CombatStatusState>());
            }
            Assert.That(Kaelo.HasStatus("unsevered_thread"), Is.False);
            Assert.That(Kaelo.ApplyIncomingDamage(Kaelo.CurrentHealth + 1000).LethalHitPrevented, Is.True);
            Assert.That(Kaelo.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
            Assert.That(Kaelo.IsDefeated, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SharedSilarAndAruaProtectionStillAppliesExhaustionExactlyOnce(bool talisman)
        {
            if (talisman)
            {
                party[2] = Member("arua", 2,
                    Load<TalismanDefinition>("Assets/GameData/Items/Talismans/unbroken_thread.asset"));
                Restart();
            }
            var arua = party[2];
            var enemy = session.Enemies[0];
            arua.ApplyDamage(arua.MaximumHealth - 1);
            enemy.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "fixture");
            Begin("unsevered_thread", arua,
                Load<TechniqueDefinition>("Assets/GameData/Combat/Techniques/arua_bearer_of_the_burden.asset"));
            var events = new List<CombatEvent>();
            foreach (var action in session.Timeline.ToArray())
            {
                if (action.ActorRuntimeId == enemy.RuntimeId)
                {
                    Assert.That(arua.HasStatus("burden_anchor") && arua.HasStatus("unsevered_thread"), Is.True);
                    // Remove only the barrier so the native enemy hit tests lethal protection.
                    arua.ApplyIncomingDamage(arua.BarrierHealth);
                }
                events.AddRange(session.ResolveAction(action).Events);
            }
            Assert.That(events.Count(e => e.Detail == "lethal_hit_prevented" && e.TargetRuntimeId == arua.RuntimeId), Is.EqualTo(1));
            Assert.That(events.Count(e => e.Kind == CombatEventKind.StatusApplied && e.Detail == "exhausted"), Is.EqualTo(1));
            Assert.That(arua.CurrentHealth, Is.EqualTo(1));
            Assert.That(arua.HasStatus("burden_anchor") || arua.HasStatus("unsevered_thread"), Is.False);
            var end = session.FinishRound();
            Assert.That(end.Events.Any(e => e.Kind == CombatEventKind.StatusApplied && e.Detail == "exhausted"), Is.False);
            Assert.That(arua.FindStatus("exhausted").RemainingRounds, Is.EqualTo(1));
            Assert.That(arua.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
            Assert.That(arua.IsDefeated, Is.True);
        }

        [Test]
        public void TalismanHasOneActivationAgainInANewBattle()
        {
            var talisman = Load<TalismanDefinition>("Assets/GameData/Items/Talismans/unbroken_thread.asset");
            for (int battle = 0; battle < 2; battle++)
            {
                party[1] = Member("kaelo", 1, talisman);
                Restart();
                Assert.That(Kaelo.ApplyIncomingDamage(Kaelo.MaximumHealth + 1000).LethalHitPrevented, Is.True);
                Assert.That(Kaelo.CurrentHealth, Is.EqualTo(1));
                Assert.That(Kaelo.ApplyIncomingDamage(1).LethalHitPrevented, Is.False);
                Assert.That(Kaelo.IsDefeated, Is.True);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RecallRestoresOnlyKnockedOutAlliesAtTheSpecifiedFraction(int count)
        {
            foreach (var member in party.Skip(1).Take(count)) member.ApplyDamage(member.MaximumHealth);
            Begin("recall_of_breaths");
            var result = ResolveSilar();
            var revives = result.Events.Where(e => e.Detail == "revive").ToArray();
            Assert.That(revives.Length, Is.EqualTo(count));
            Assert.That(revives.Any(e => e.TargetRuntimeId == Silar.RuntimeId), Is.False);
            foreach (var member in party.Skip(1).Take(count))
                Assert.That(member.CurrentHealth, Is.EqualTo(Mathf.CeilToInt(member.MaximumHealth * (count == 1 ? .5f : .25f))));
            Assert.That(Silar.CurrentHealth, Is.EqualTo(Silar.MaximumHealth));
            Assert.That(Silar.Energy, Is.EqualTo(0));
        }

        [Test]
        public void RecallCannotBeRepeatedInTheSameBattleWithRestoredEnergy()
        {
            Kaelo.ApplyDamage(Kaelo.MaximumHealth);
            Begin("recall_of_breaths");
            ResolveAll();
            session.FinishRound();
            Silar.GainEnergy(100);
            Kaelo.ApplyDamage(Kaelo.MaximumHealth);
            var action = new CombatActionSelection(Silar.RuntimeId, CombatCommandType.Technique, technique: Technique("recall_of_breaths"));
            Assert.That(session.TryQueuePlayerAction(action, out _), Is.False);
            Assert.That(Silar.HasUsedTechnique(action.Technique.TechniqueId), Is.True);
        }

        [Test]
        public void KnockedOutSilarCannotCastRecall()
        {
            Silar.ApplyDamage(Silar.MaximumHealth);
            var action = new CombatActionSelection(Silar.RuntimeId, CombatCommandType.Technique, technique: Technique("recall_of_breaths"));
            Assert.That(session.TryQueuePlayerAction(action, out _), Is.False);
            Assert.That(Silar.IsDefeated, Is.True);
        }
    }
}
