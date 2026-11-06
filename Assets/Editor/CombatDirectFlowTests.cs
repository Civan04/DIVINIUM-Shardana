using System.Linq;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatDirectFlowTests
    {
        private static T Asset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CombatContentCatalog Content => Asset<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
        private static TechniqueDefinition Technique(string name) => Asset<TechniqueDefinition>("Assets/GameData/Combat/Techniques/" + name + ".asset");
        private static CombatantState Member(string id, int slot = 0, int energy = 100, int level = 30)
        {
            var definition = Asset<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(level);
            return CombatantState.CreatePartyMember("party." + id, slot, definition, level, stats, stats.maxHealth, energy, 100, "");
        }
        private static CombatantState Enemy(int slot = 0) => CombatantState.CreateEnemy("enemy." + slot, "Enemy " + slot,
            slot, Content.FindEnemy("training_sentinel"), 100, 100);
        private static CombatSession Session(CombatantState[] party, CombatantState[] enemies)
        {
            var session = new CombatSession(Asset<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 7421, Content, _ => true);
            session.Start(Content.FindEncounter("prototype_combat_trial"), party, enemies);
            return session;
        }
        private static CombatActionSelection Plan(CombatSession session, CombatantState actor, TechniqueDefinition technique, CombatantState target = null)
        {
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique,
                target != null ? new[] { target.RuntimeId } : null, technique);
            Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            return action;
        }
        private static void Begin(CombatSession session)
        {
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
        }

        [Test]
        public void SunkenKingdomOnlyDamagesAndDispelsEnemiesButBenefitsAllies()
        {
            var jonah = Member("jonah"); var kaelo = Member("kaelo", 1);
            var enemies = new[] { Enemy(), Enemy(1) };
            var session = Session(new[] { jonah, kaelo }, enemies);
            var protectedStatus = Content.FindStatus("protected");
            foreach (var actor in new[] { jonah, kaelo }.Concat(enemies))
                actor.AddStatus(protectedStatus, 1, 2, session.RoundNumber, "test");
            foreach (var enemy in enemies) enemy.ApplyBarrier(10000, 5, 0);
            var technique = Technique("jonah_sunken_kingdom");
            Assert.That(technique.Target, Is.EqualTo(TechniqueTarget.AllEnemies));
            var action = Plan(session, jonah, technique);
            session.TryQueuePlayerAction(new CombatActionSelection(kaelo.RuntimeId, CombatCommandType.Defend), out _);
            Begin(session);
            var result = session.ResolveAction(action);
            Assert.That(result.Events.Where(e => e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Barrier).Select(e => e.TargetRuntimeId),
                Is.EquivalentTo(enemies.Select(e => e.RuntimeId)));
            foreach (var ally in new[] { jonah, kaelo })
            {
                Assert.That(ally.CurrentHealth, Is.EqualTo(ally.MaximumHealth));
                Assert.That(ally.HasStatus("protected"), Is.True);
                Assert.That(ally.HasModifier(CombatModifierKind.AttackPercent), Is.True);
                Assert.That(ally.HasModifier(CombatModifierKind.DefensePercent), Is.True);
            }
            Assert.That(enemies.All(e => !e.IsDefeated && !e.HasStatus("protected")), Is.True,
                "Buff removal must not be confused with status cleanup after KO.");
        }

        [Test]
        public void EyeAnalyzesFormationButMarksAndGuaranteesOnlyTheSelectedEnemy()
        {
            var kaelo = Member("kaelo"); var enemies = new[] { Enemy(), Enemy(1) };
            var session = Session(new[] { kaelo }, enemies);
            var action = Plan(session, kaelo, Technique("kaelo_eye_of_the_abyss"), enemies[0]);
            Begin(session); session.ResolveAction(action);
            Assert.That(enemies.All(e => e.IsAnalyzed), Is.True);
            Assert.That(enemies[0].HasStatus("abyssal_mark"), Is.True);
            Assert.That(enemies[1].HasStatus("abyssal_mark"), Is.False);
            Assert.That(kaelo.Energy, Is.EqualTo(75));
            Assert.That(kaelo.TryConsumeInfallibleAttack(enemies[1].RuntimeId), Is.False);
            Assert.That(kaelo.TryConsumeInfallibleAttack(enemies[0].RuntimeId), Is.True);
            Assert.That(kaelo.TryConsumeInfallibleAttack(enemies[0].RuntimeId), Is.False);
        }

        [TestCase(false, false, false, false)]
        [TestCase(true, false, false, false)]
        [TestCase(true, true, false, false)]
        [TestCase(true, true, true, false)]
        [TestCase(true, true, false, true)]
        public void CountercurrentDelaysPendingChargesNotOrdinaryTechniques(bool charged, bool release, bool alreadyActed, bool immune)
        {
            var jonah = Member("jonah"); var enemy = Enemy();
            enemy.ApplyBarrier(10000, 5, 0);
            var session = Session(new[] { jonah }, new[] { enemy });
            var action = Plan(session, jonah, Technique("jonah_countercurrent"));
            Begin(session);
            var original = session.Timeline.Single(a => a.ActorRuntimeId == enemy.RuntimeId);
            // A controlled pending action isolates the delay from the random AI choice.
            var technique = Asset<TechniqueDefinition>(charged
                ? "Assets/GameData/Combat/Techniques/c1_checkpoint_lunge.asset"
                : "Assets/GameData/Combat/EnemyTechniques/concord_ordered_shove.asset");
            Assert.That(technique, Is.Not.Null, "Use a native charge / ordinary enemy technique.");
            var pending = new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                new[] { jonah.RuntimeId }, technique, isChargeRelease: release);
            var timeline = (System.Collections.Generic.List<CombatActionSelection>)typeof(CombatSession)
                .GetField("timeline", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(session);
            timeline[timeline.IndexOf(original)] = pending;
            if (alreadyActed) { timeline.Remove(pending); timeline.Insert(0, pending); }
            if (immune)
            {
                var protection = Content.Statuses.First(s => s.Effects.Any(e => e.EffectKind == StatusEffectKind.DelayImmunity));
                enemy.AddStatus(protection, 1, 2, session.RoundNumber, "test");
            }
            int initiative = pending.Initiative;
            var result = session.ResolveAction(action);
            bool delayed = charged && !alreadyActed && !immune;
            Assert.That(pending.Initiative, Is.EqualTo(initiative - (delayed ? 20 : 0)));
            Assert.That(result.Events.Any(e => e.Detail == "initiative_delayed"), Is.EqualTo(delayed));
        }

        [Test]
        public void EyeEnumKeepsNativeAssetIdsAndLegacyUiIsInactive()
        {
            Assert.That((int)TechniqueEffectKind.AnalyzeFormation, Is.EqualTo(3));
            Assert.That((int)TechniqueEffectKind.AdjustPendingChargeInitiative, Is.EqualTo(14));
            var view = Asset<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            Assert.That(view.confirmButton.gameObject.activeSelf, Is.False);
            Assert.That(view.timelineRoot.activeSelf, Is.False);
            Assert.That(Technique("kaelo_eye_of_the_abyss").Effects[0].Recipient, Is.EqualTo(TechniqueEffectRecipient.AllEnemies));
        }

        [TestCase(1)] [TestCase(7)] [TestCase(14)] [TestCase(22)]
        public void KaeloCycle_OpeningEyeLeavesFiveEnergyAtEveryUnlockLevel(int level)
        {
            using (var cycle = new EnergyCycle(30, level))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(5));
                Assert.That(cycle.MarkRounds, Is.EqualTo(3), "The application round must not shorten the Mark.");
                foreach (string name in new[] { "kaelo_resonant_fracture", "kaelo_hunt_in_the_dark", "kaelo_the_world_makes_no_sound" })
                {
                    var technique = Technique(name);
                    bool accepted = cycle.Session.TryQueuePlayerAction(cycle.Move(CombatCommandType.Technique, name), out string error);
                    Assert.That(accepted, Is.False);
                    Assert.That(error, Is.EqualTo(technique.UnlockLevel <= level ? "not_enough_energy" : "technique_unavailable"));
                    Assert.That(cycle.Kaelo.Energy, Is.EqualTo(5));
                    Assert.That(cycle.Session.PlayerActions, Is.Empty);
                }
            }
        }

        [TestCase(CombatCommandType.Attack, 6, 45)]
        [TestCase(CombatCommandType.Defend, 5, 50)]
        public void KaeloCycle_BuildingAfterOpeningEyeMissesTheMarkedFractureWindow(
            CombatCommandType recovery, int firstAffordableRound, int energy)
        {
            using (var cycle = new EnergyCycle(30))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                while (cycle.Kaelo.Energy < 40)
                {
                    Assert.That(cycle.Session.RoundNumber, Is.LessThan(8));
                    cycle.Round(cycle.Move(recovery));
                }
                Assert.That(cycle.Session.RoundNumber, Is.EqualTo(firstAffordableRound));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(energy));
                Assert.That(cycle.MarkRounds, Is.Zero);
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_resonant_fracture"));
                Assert.That(cycle.Target.HasStatus("fracture"), Is.False, "An expired Mark must not grant its conditional effect.");
            }
        }

        [TestCase(65, "kaelo_resonant_fracture", true)]
        [TestCase(85, "kaelo_hunt_in_the_dark", false)]
        public void KaeloCycle_PrechargedEnergySupportsTheNextRoundCombo(int energy, string technique, bool consumesMark)
        {
            using (var cycle = new EnergyCycle(energy))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                var result = cycle.Round(cycle.Move(CombatCommandType.Technique, technique));
                Assert.That(result.ExecutedTechniqueId, Is.EqualTo(Technique(technique).TechniqueId));
                Assert.That(cycle.Kaelo.Energy, Is.Zero);
                Assert.That(cycle.Target.HasStatus("abyssal_mark"), Is.EqualTo(!consumesMark));
                if (consumesMark) Assert.That(cycle.Target.HasStatus("fracture"), Is.True);
                else Assert.That(result.Events.Count(e => e.Kind == CombatEventKind.Damage), Is.EqualTo(2));
            }
        }

        [Test]
        public void KaeloCycle_FullEnergyFinisherFitsOnTheLastMarkedRoundAfterRecovery()
        {
            using (var cycle = new EnergyCycle(100))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(75));
                Assert.That(cycle.Session.TryQueuePlayerAction(cycle.Move(CombatCommandType.Technique, "kaelo_the_world_makes_no_sound"), out string error), Is.False);
                Assert.That(error, Is.EqualTo("not_enough_energy"));
                cycle.Round(cycle.Move(CombatCommandType.Defend));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(90));
                cycle.Round(cycle.Move(CombatCommandType.Attack));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(100));
                Assert.That(cycle.Session.RoundNumber, Is.EqualTo(4));
                Assert.That(cycle.MarkRounds, Is.EqualTo(1));
                var result = cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_the_world_makes_no_sound"));
                Assert.That(result.Events.Any(e => e.Kind == CombatEventKind.Damage && e.Critical), Is.True);
                Assert.That(cycle.Kaelo.Energy, Is.Zero);
                Assert.That(cycle.MarkRounds, Is.Zero);
            }
        }

        [TestCase(7, 65, "kaelo_resonant_fracture")]
        [TestCase(14, 85, "kaelo_hunt_in_the_dark")]
        public void KaeloCycle_NormalEntryCanBuildBeforeEyeWithoutExternalEnergy(int level, int reserve, string technique)
        {
            using (var cycle = new EnergyCycle(30, level))
            {
                var preparation = reserve == 65
                    ? new[] { CombatCommandType.Defend, CombatCommandType.Attack, CombatCommandType.Attack }
                    : new[] { CombatCommandType.Defend, CombatCommandType.Defend, CombatCommandType.Defend, CombatCommandType.Attack };
                foreach (var command in preparation) cycle.Round(cycle.Move(command));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(reserve));
                Assert.That(cycle.MarkRounds, Is.Zero);
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(Technique(technique).EnergyCost));
                var result = cycle.Round(cycle.Move(CombatCommandType.Technique, technique));
                Assert.That(result.ExecutedTechniqueId, Is.EqualTo(Technique(technique).TechniqueId));
                Assert.That(cycle.Kaelo.Energy, Is.Zero);
                Assert.That(cycle.Session.RoundNumber, Is.EqualTo(preparation.Length + 3));
                Assert.That(cycle.Target.HasStatus(technique == "kaelo_resonant_fracture" ? "fracture" : "abyssal_mark"), Is.True);
            }
        }

        [Test]
        public void KaeloCycle_CounselMakesMarkedFractureAffordableFromNormalEntry()
        {
            using (var cycle = new EnergyCycle(30, withJonah: true))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"),
                    cycle.JonahMove("jonah_fallen_kings_counsel"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(5), "Counsel acts after the opening Eye at these native speeds.");
                Assert.That(cycle.Jonah.Energy, Is.EqualTo(5));
                Assert.That(cycle.Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(30));
                cycle.Round(cycle.Move(CombatCommandType.Defend), cycle.JonahMove());
                cycle.Round(cycle.Move(CombatCommandType.Defend), cycle.JonahMove());
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(35));
                Assert.That(cycle.MarkRounds, Is.EqualTo(1));
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_resonant_fracture"), cycle.JonahMove());
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(5));
                Assert.That(cycle.Target.HasStatus("fracture"), Is.True);
                Assert.That(cycle.MarkRounds, Is.Zero);
                Assert.That(cycle.Kaelo.GetTechniqueCost(Technique("kaelo_resonant_fracture")), Is.EqualTo(40), "The discount is consumed once.");
            }
        }

        [Test]
        public void KaeloCycle_GiftFundsMarkedHuntButCannotBeBorrowedBeforeItResolves()
        {
            using (var cycle = new EnergyCycle(30, level: 14, withJonah: true))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"), cycle.JonahMove());
                cycle.Round(cycle.Move(CombatCommandType.Defend), cycle.JonahMove());
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(20));
                Assert.That(cycle.Jonah.Energy, Is.EqualTo(60));
                Assert.That(cycle.Session.TryQueuePlayerAction(cycle.Move(CombatCommandType.Technique, "kaelo_hunt_in_the_dark"), out string error), Is.False);
                Assert.That(error, Is.EqualTo("not_enough_energy"));
                Assert.That(cycle.Session.PlayerActions, Is.Empty);
                cycle.Round(cycle.Move(CombatCommandType.Defend), cycle.JonahMove("jonah_castaways_gift"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(80));
                Assert.That(cycle.Jonah.Energy, Is.Zero);
                Assert.That(cycle.Kaelo.HasStatus("exposed"), Is.True);
                Assert.That(cycle.MarkRounds, Is.EqualTo(1));
                var result = cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_hunt_in_the_dark"), cycle.JonahMove());
                Assert.That(result.ExecutedTechniqueId, Is.EqualTo("kaelo.hunt_in_the_dark"));
                Assert.That(cycle.Kaelo.Energy, Is.EqualTo(20));
                Assert.That(result.Events.Any(e => e.Kind == CombatEventKind.StatusRemoved && e.Detail == "abyssal_mark"), Is.False,
                    "Hunt must not consume the Mark; its normal end-of-round expiry is separate.");
            }
        }

        [Test]
        public void KaeloCycle_MarkExpiresAfterThreeFollowingRoundEnds()
        {
            using (var cycle = new EnergyCycle(30))
            {
                cycle.Round(cycle.Move(CombatCommandType.Technique, "kaelo_eye_of_the_abyss"));
                foreach (int expected in new[] { 2, 1, 0 })
                {
                    cycle.Round(cycle.Move(CombatCommandType.Defend));
                    Assert.That(cycle.MarkRounds, Is.EqualTo(expected));
                }
                Assert.That(cycle.Session.RoundNumber, Is.EqualTo(5));
            }
        }

        private sealed class EnergyCycle : System.IDisposable
        {
            public readonly CombatantState Kaelo, Jonah, Target;
            public readonly CombatSession Session;
            private readonly EnemyDefinition probe;
            public int MarkRounds => Target.FindStatus("abyssal_mark")?.RemainingRounds ?? 0;

            public EnergyCycle(int energy, int level = 30, bool withJonah = false)
            {
                Kaelo = Member("kaelo", energy: energy, level: level);
                if (withJonah) Jonah = Member("jonah", 1, 30, level);
                // Extend only the in-memory target's HP so a full resource cycle can finish.
                probe = Object.Instantiate(Content.FindEnemy("training_sentinel"));
                var serialized = new SerializedObject(probe);
                serialized.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Target = CombatantState.CreateEnemy("cycle.target", "Cycle target", 0, probe, 30, 100);
                Session = CombatDirectFlowTests.Session(Jonah == null ? new[] { Kaelo } : new[] { Kaelo, Jonah }, new[] { Target });
            }

            public CombatActionSelection Move(CombatCommandType command, string technique = null) =>
                new CombatActionSelection(Kaelo.RuntimeId, command, new[] { Target.RuntimeId }, technique != null ? Technique(technique) : null);

            public CombatActionSelection JonahMove(string technique = null) => new CombatActionSelection(Jonah.RuntimeId,
                technique == null ? CombatCommandType.Defend : CombatCommandType.Technique, new[] { Kaelo.RuntimeId },
                technique != null ? Technique(technique) : null);

            public CombatActionResolution Round(CombatActionSelection kaelo, CombatActionSelection jonah = null)
            {
                int round = Session.RoundNumber;
                Assert.That(Session.TryQueuePlayerAction(kaelo, out string error), Is.True, error);
                if (Jonah != null) Assert.That(Session.TryQueuePlayerAction(jonah, out error), Is.True, error);
                Begin(Session);
                CombatActionResolution result = null;
                foreach (var action in Session.Timeline.ToArray())
                {
                    var resolved = Session.ResolveAction(action);
                    if (action.ActorRuntimeId == Kaelo.RuntimeId) result = resolved;
                    if (action.ActorRuntimeId == Kaelo.RuntimeId || action.ActorRuntimeId == Jonah?.RuntimeId)
                        Assert.That(resolved.Events.Any(e => e.Kind == CombatEventKind.Failed), Is.False, "A planned party action failed.");
                }
                Session.FinishRound();
                TestContext.WriteLine($"Round {round}: Kaelo EN={Kaelo.Energy}, Jonah EN={Jonah?.Energy}, Mark={MarkRounds}; next={Session.RoundNumber}");
                Assert.That(Session.Phase, Is.EqualTo(CombatPhase.PlayerSelection), "The controlled cycle must not end early.");
                return result;
            }

            public void Dispose() { Object.DestroyImmediate(probe); }
        }
    }
}
