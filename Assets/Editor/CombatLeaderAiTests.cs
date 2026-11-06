using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatLeaderAiTests
    {
        private readonly List<Object> temporary = new List<Object>();

        private T Make<T>() where T : ScriptableObject
        {
            T value = ScriptableObject.CreateInstance<T>();
            temporary.Add(value);
            return value;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (Object value in temporary) Object.DestroyImmediate(value);
            temporary.Clear();
        }

        private sealed class Fixture
        {
            public CombatSession Session;
            public CombatantState Leader;
            public CombatantState Organic;
            public CombatantState Artificial;
            public CombatantState[] Party;
            public StatusDefinition Bound, Silence, Stun;
            public readonly CombatLeaderAi Ai = new CombatLeaderAi();

            public CombatActionSelection Choose()
            {
                Assert.That(Ai.TryChoose(Session, Leader, out CombatActionSelection action), Is.True);
                return action;
            }

            public CombatActionResolution Step(CombatActionSelection selected = null)
            {
                selected = selected ?? Choose();
                foreach (CombatantState member in Session.Party.Where(value => !value.IsDefeated))
                    Assert.That(Session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId,
                        CombatCommandType.Defend), out string error), Is.True, error);
                Assert.That(Session.PrepareRound(), Is.True);
                Session.BeginResolution();
                CombatActionResolution result = null;
                foreach (CombatActionSelection planned in Session.Timeline.ToArray())
                {
                    CombatActionSelection action = planned.ActorRuntimeId == Leader.RuntimeId ? selected : planned;
                    CombatActionResolution resolution = Session.ResolveAction(action);
                    Ai.Observe(Session, action, resolution);
                    if (action == selected) result = resolution;
                }
                Session.FinishRound();
                Assert.That(Session.Outcome, Is.EqualTo(CombatOutcome.None));
                return result;
            }
        }

        private static CombatStatBlock Stats(int health = 10000) => new CombatStatBlock
        {
            maxHealth = health, attack = 10, defense = 20, technique = 10,
            speed = 10, accuracy = 100, evasion = 0
        };

        private StatusDefinition Status(string id, StatusEffectKind kind, float amount = 0)
        {
            var effect = new StatusEffectProfile(); effect.Configure(kind, amount);
            var status = Make<StatusDefinition>();
            status.Configure(id, id, id, "", "", StatusCategory.Negative, 4,
                StatusDispelGroup.Control, configuredEffects: new[] { effect });
            return status;
        }

        private TechniqueDefinition Technique(string id, int cost, TechniqueTarget target, string rule,
            TechniqueEffectKind? effectKind = null, StatusDefinition status = null, float amount = 0,
            bool once = false, bool charge = false)
        {
            var hits = new List<TechniqueHitProfile>();
            var effects = new List<TechniqueEffectProfile>();
            if (effectKind.HasValue)
            {
                var effect = new TechniqueEffectProfile();
                effect.Configure(effectKind.Value, TechniqueEffectRecipient.ActionTargets, amount,
                    configuredDurationRounds: 2, configuredStatus: status);
                effects.Add(effect);
            }
            else
            {
                var hit = new TechniqueHitProfile(); hit.Configure(CombatScalingStat.Attack, DamageType.Physical, 1);
                hits.Add(hit);
            }
            var technique = Make<TechniqueDefinition>();
            technique.Configure(id, id, id, "", "", 1, cost, 0, target, hits, effects, true, once);
            technique.ConfigureSelectionRule(rule);
            technique.ConfigurePreparation(charge, !charge);
            return technique;
        }

        private CombatantState Enemy(string id, int slot, EnemyAiProfile profile,
            IReadOnlyList<TechniqueDefinition> techniques, int energy, CombatBodyKind body = CombatBodyKind.Organic)
        {
            var definition = Make<EnemyDefinition>();
            definition.Configure(id, id, id, "", "", "", "", 30, CombatantNature.Demonic,
                DamageType.Physical, DamageType.Physical, 0, Stats(), profile, techniques, 0, 0);
            definition.ConfigureIdentity(CombatantNature.Demonic, body, CombatElement.None);
            return CombatantState.CreateEnemy("fixture." + id, id, slot, definition, energy, 100);
        }

        private Fixture Create(bool vepar = false, int energy = 30, bool armourOnly = false)
        {
            var f = new Fixture
            {
                Bound = Status("bound", StatusEffectKind.SpeedPercent, -.25f),
                Silence = Status("silenced", StatusEffectKind.PreventTechniques),
                Stun = Status("stunned", StatusEffectKind.SkipAction)
            };
            var techniques = vepar ? new[]
            {
                Technique("vepar.shipwreck_surge", 60, TechniqueTarget.AllEnemies, "snapshot_conscious_enemy_formation", once: true, charge: true),
                Technique("vepar.undertow_cut", 25, TechniqueTarget.SingleEnemy, "conscious_enemy"),
                Technique("vepar.tainted_waters", 40, TechniqueTarget.AllEnemies, "conscious_enemy_formation"),
                Technique("vepar.grasping_seabed", 35, TechniqueTarget.SingleEnemy, "conscious_enemy_not_bound_respect_provoke", TechniqueEffectKind.ApplyStatus, f.Bound, 1)
            } : new[]
            {
                Technique("marbas.armoured_form", 60, TechniqueTarget.Self, "self_with_weaker_barrier", TechniqueEffectKind.ApplyBarrier, amount: .2f),
                Technique("marbas.modellers_incision", 25, TechniqueTarget.SingleEnemy, "conscious_enemy"),
                Technique("marbas.living_binding", 35, TechniqueTarget.SingleEnemy, "conscious_enemy_not_bound_respect_provoke", TechniqueEffectKind.ApplyStatus, f.Bound, 1),
                Technique("marbas.forced_mending", 40, TechniqueTarget.SingleAlly, "conscious_wounded_organic_ally", TechniqueEffectKind.Heal, amount: .2f, once: true)
            };
            f.Leader = Enemy(vepar ? "vepar" : "marbas", 0, vepar ? EnemyAiProfile.Vepar : EnemyAiProfile.Marbas,
                armourOnly ? techniques.Take(1).ToArray() : techniques, energy);
            f.Organic = Enemy("organic", 1, EnemyAiProfile.Aggressive, null, 30);
            f.Artificial = Enemy("artificial", 2, EnemyAiProfile.Aggressive, null, 30, CombatBodyKind.Artificial);
            f.Party = Enumerable.Range(0, 2).Select(slot =>
            {
                var definition = Make<CharacterDefinition>();
                CombatStatBlock stats = Stats(20000 + slot * 20000);
                definition.Configure("party" + slot, "Party", "Party", "", "", "", "", CharacterRole.Attacker,
                    CombatantNature.Human, DamageType.Physical, 0, 1, stats, stats, null);
                return CombatantState.CreatePartyMember("fixture.party" + slot, slot, definition, 30, stats,
                    stats.maxHealth, 30, 100, "");
            }).ToArray();
            var balance = Make<CombatBalanceProfile>(); balance.ConfigureCanonDefaults();
            var content = Make<CombatContentCatalog>();
            content.Configure(new[] { f.Bound, f.Silence, f.Stun }, null, null);
            var entry = new EncounterEnemyEntry(); entry.Configure(f.Leader.EnemyDefinition, 1);
            var encounter = Make<EncounterDefinition>();
            encounter.Configure("fixture.leader", "Fixture", "Fixture", "", "", "", "", new[] { entry }, true, 1, null, 71);
            f.Session = new CombatSession(balance, 71, content);
            f.Session.Start(encounter, f.Party, new[] { f.Leader, f.Organic, f.Artificial });
            return f;
        }

        [TestCase(false, "marbas.armoured_form")]
        [TestCase(true, "vepar.shipwreck_surge")]
        public void ThirtyEnergyFundsSignatureOnFourthTurnUsingOnlyThreeRealBasics(bool vepar, string signature)
        {
            Fixture f = Create(vepar);
            for (int turn = 1; turn <= 3; turn++)
            {
                Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack));
                f.Step();
                Assert.That(f.Leader.Energy, Is.EqualTo(30 + 10 * turn));
            }
            Assert.That(f.Session.RoundNumber, Is.EqualTo(4));
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo(signature));
            f.Step();
            Assert.That(f.Leader.Energy, Is.Zero);
        }

        [TestCase(false, 12, "4,8,12")]
        [TestCase(true, 18, "4,9,14,18")]
        public void FullFirstRotationIsFundedWithoutInjectedEnergy(bool vepar, int lastTurn, string expected)
        {
            Fixture f = Create(vepar);
            var paidTurns = new List<int>();
            var paidIds = new List<string>();
            for (int turn = 1; turn <= lastTurn; turn++)
            {
                CombatActionSelection action = f.Choose();
                if (action.Command == CombatCommandType.Technique && !action.IsChargeRelease)
                {
                    paidTurns.Add(turn);
                    paidIds.Add(action.Technique.TechniqueId);
                }
                f.Step(action);
            }
            Assert.That(string.Join(",", paidTurns), Is.EqualTo(expected));
            Assert.That(paidIds, Is.EqualTo(vepar ? new[] { "vepar.shipwreck_surge", "vepar.undertow_cut",
                "vepar.tainted_waters", "vepar.grasping_seabed" } : new[] { "marbas.armoured_form",
                "marbas.modellers_incision", "marbas.living_binding" }));
            Assert.That(f.Leader.Energy, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlanningIsFrozenAndDoesNotPayOrAdvance(bool vepar)
        {
            Fixture f = Create(vepar, 100);
            CombatActionSelection first = f.Choose();
            Assert.That(f.Choose(), Is.SameAs(first));
            Assert.That(f.Session.TryQueuePlayerAction(new CombatActionSelection(f.Party[0].RuntimeId,
                CombatCommandType.Defend), out _), Is.True);
            Assert.That(f.Session.UndoLastPlayerAction(), Is.True);
            Assert.That(f.Choose(), Is.SameAs(first));
            Assert.That(f.Leader.Energy, Is.EqualTo(100));
            Assert.That(f.Leader.HasUsedTechnique(first.Technique.TechniqueId), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BlockBeforePaymentKeepsGoalAndEnergy(bool stun)
        {
            Fixture f = Create(energy: 100);
            CombatActionSelection first = f.Choose();
            f.Leader.AddStatus(stun ? f.Stun : f.Silence, 1, 4, 1, "fixture");
            f.Step(first);
            f.Leader.TryConsumeStatus(stun ? "stunned" : "silenced", out _);
            Assert.That(f.Leader.Energy, Is.EqualTo(100));
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.armoured_form"));
        }

        [Test]
        public void HealInterruptIncludesFiftyFivePercentButNotArtificialBodyAndDoesNotAdvanceCycle()
        {
            Fixture f = Create(energy: 100);
            f.Organic.SetHealthAfterBattle(5500);
            f.Artificial.SetHealthAfterBattle(1);
            CombatActionSelection heal = f.Choose();
            Assert.That(heal.Technique.TechniqueId, Is.EqualTo("marbas.forced_mending"));
            Assert.That(heal.TargetRuntimeIds.Single(), Is.EqualTo(f.Organic.RuntimeId));
            f.Step(heal);
            f.Organic.SetHealthAfterBattle(100);
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.armoured_form"));
            Assert.That(f.Leader.HasUsedTechnique("marbas.forced_mending"), Is.True);
        }

        [Test]
        public void UnaffordableHealDoesNotReplaceTheBankedGoal()
        {
            Fixture f = Create(); f.Organic.SetHealthAfterBattle(100);
            Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack));
            Assert.That(f.Leader.Energy, Is.EqualTo(30));
        }

        [Test]
        public void ArmourRequiresWeakerBarrierAndThreeRoundsSincePaidCast()
        {
            Fixture f = Create(energy: 100, armourOnly: true);
            f.Step();
            f.Leader.ApplyDamage(f.Leader.BarrierHealth);
            f.Leader.GainEnergy(100);
            for (int round = 2; round <= 3; round++)
            {
                Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack));
                f.Step();
            }
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.armoured_form"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BindingRetargetsAlreadyBoundUnlessProvokeForcesSkip(bool provoke)
        {
            Fixture f = Create(energy: 100);
            f.Leader.ApplyBarrier(3000, 10, 1);
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.modellers_incision"));
            f.Step();
            f.Party[0].AddStatus(f.Bound, 1, 4, f.Session.RoundNumber, "fixture");
            if (provoke) f.Leader.AddModifier(CombatModifierKind.Provoke, 1, 4, f.Session.RoundNumber, f.Party[0].RuntimeId);
            CombatActionSelection action = f.Choose();
            Assert.That(action.Technique.TechniqueId, Is.EqualTo(provoke ? "marbas.modellers_incision" : "marbas.living_binding"));
            Assert.That(action.TargetRuntimeIds.Single(), Is.EqualTo(f.Party[provoke ? 0 : 1].RuntimeId));
        }

        [Test]
        public void BasicTargetsLowestRatioThenSlotNotRawHealth()
        {
            Fixture f = Create();
            f.Party[0].SetHealthAfterBattle(10000);
            f.Party[1].SetHealthAfterBattle(16000);
            Assert.That(f.Choose().TargetRuntimeIds.Single(), Is.EqualTo(f.Party[1].RuntimeId));
            f.Ai.Reset(); f.Party[1].SetHealthAfterBattle(20000);
            Assert.That(f.Choose().TargetRuntimeIds.Single(), Is.EqualTo(f.Party[0].RuntimeId));
        }

        [Test]
        public void PaidResistedControlAdvancesAndDuplicateObservationDoesNotAdvanceAgain()
        {
            Fixture f = Create(energy: 100); f.Leader.ApplyBarrier(3000, 10, 1); f.Step();
            StatusDefinition resistance = Status("fixture.resistance", StatusEffectKind.StatusResistance, 1);
            foreach (CombatantState target in f.Party) target.AddStatus(resistance, 1, 4, 2, "fixture");
            CombatActionSelection binding = f.Choose();
            Assert.That(binding.Technique.TechniqueId, Is.EqualTo("marbas.living_binding"));
            CombatActionResolution result = f.Step(binding);
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.StatusResisted && value.Detail == "bound"), Is.True);
            Assert.That(f.Leader.Energy, Is.EqualTo(40));
            f.Ai.Observe(f.Session, binding, result);
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.modellers_incision"));
        }

        [Test]
        public void KnockoutAndReviveDoNotResetTheCycleOrEnergy()
        {
            Fixture f = Create(energy: 100); f.Step();
            f.Leader.ApplyDamage(int.MaxValue); f.Leader.Revive(1);
            Assert.That(f.Leader.Energy, Is.EqualTo(40));
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("marbas.modellers_incision"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ChargeReleaseOrCancellationRequiresOneActualBasicBeforeCycle(bool cancel)
        {
            Fixture f = Create(true, 100);
            f.Step();
            Assert.That(f.Leader.Energy, Is.EqualTo(40));
            CombatActionSelection release = f.Choose();
            Assert.That(release.IsChargeRelease, Is.True);
            if (cancel) f.Leader.AddStatus(f.Silence, 1, 4, f.Session.RoundNumber, "fixture");
            f.Step(release);
            f.Leader.TryConsumeStatus("silenced", out _);
            Assert.That(f.Leader.Energy, Is.EqualTo(40));
            Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack));
            f.Leader.AddStatus(f.Stun, 1, 4, f.Session.RoundNumber, "fixture");
            f.Step();
            Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack), "A blocked attack must not clear recovery.");
            f.Step();
            Assert.That(f.Leader.Energy, Is.EqualTo(50));
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("vepar.undertow_cut"));
        }

        [Test]
        public void CancellationByAnotherActorAndRepeatedObservationAreIdempotent()
        {
            Fixture f = Create(true, 100); f.Step();
            var cancelled = new CombatActionResolution();
            foreach (CombatantState member in f.Party)
                Assert.That(f.Session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _), Is.True);
            Assert.That(f.Session.PrepareRound(), Is.True);
            Assert.That(f.Session.CancelPendingAction(f.Leader.RuntimeId, cancelled), Is.True);
            Assert.That(cancelled.Events.Any(value => value.Kind == CombatEventKind.ChargeCancelled), Is.True);
            f.Ai.Observe(f.Session, new CombatActionSelection(f.Party[0].RuntimeId, CombatCommandType.Attack), cancelled);
            f.Session.BeginResolution();
            foreach (CombatActionSelection action in f.Session.Timeline.ToArray())
                f.Ai.Observe(f.Session, action, f.Session.ResolveAction(action));
            f.Session.FinishRound();
            Assert.That(f.Choose().Command, Is.EqualTo(CombatCommandType.Attack));
            f.Step();
            f.Ai.Observe(f.Session, null, cancelled);
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("vepar.undertow_cut"));
        }

        [Test]
        public void ResetDoesNotRestoreTheCombatantsSpentCharge()
        {
            Fixture f = Create(true, 100); f.Step(); f.Step(); f.Step();
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("vepar.undertow_cut"));
            f.Ai.Reset(); f.Leader.GainEnergy(100);
            Assert.That(f.Choose().Technique.TechniqueId, Is.EqualTo("vepar.undertow_cut"), "The once-per-battle charge remains spent.");
        }

        [Test]
        public void NewSessionCannotInheritCycleForAnIdenticalRuntimeId()
        {
            Fixture first = Create(true, 100); first.Step(); first.Step(); first.Step();
            Fixture next = Create(true, 100);
            Assert.That(first.Ai.TryChoose(next.Session, next.Leader, out CombatActionSelection action), Is.True);
            Assert.That(action.Technique.TechniqueId, Is.EqualTo("vepar.shipwreck_surge"));
        }

        [Test]
        public void UnrelatedProfilesAreNotIntercepted()
        {
            Fixture f = Create();
            Assert.That(f.Ai.TryChoose(f.Session, f.Organic, out CombatActionSelection action), Is.False);
            Assert.That(action, Is.Null);
        }
    }
}
