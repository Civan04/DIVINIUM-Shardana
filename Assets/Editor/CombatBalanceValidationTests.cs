using System;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatBalanceValidationTests
    {
        private CombatBalanceValidation.Content content;
        private CombatBalanceValidation.Report report;

        [OneTimeSetUp]
        public void SampleActualRuntimeOnce()
        {
            content = new CombatBalanceValidation.Content();
            report = CombatBalanceValidation.BuildReport();
        }

        [OneTimeTearDown]
        public void Cleanup() { content?.Dispose(); }

        private static string Problems(CombatBalanceValidation.Report value, string code = null) => string.Join("\n",
            value.issues.Where(issue => issue.severity == "error" && (code == null || issue.code == code))
                .Take(20).Select(issue => issue.code + " " + issue.context + ": " + issue.message));

        [Test]
        public void CommandLineGuardRejectsPersonalAndInteractiveProfiles()
        {
            Assert.That(CombatBalanceValidation.IsIsolatedProfile(false, CombatBalanceValidation.VerificationCompany,
                CombatBalanceValidation.VerificationProduct), Is.False);
            Assert.That(CombatBalanceValidation.IsIsolatedProfile(true, "Divano Studios", "DIVINIUM Shardana"), Is.False);
            Assert.That(CombatBalanceValidation.IsIsolatedProfile(true, CombatBalanceValidation.VerificationCompany,
                "DIVINIUM Shardana"), Is.False);
            Assert.That(CombatBalanceValidation.IsIsolatedProfile(true, CombatBalanceValidation.VerificationCompany,
                CombatBalanceValidation.VerificationProduct), Is.True);
        }

        [Test]
        public void CoverageRequiresEightRealProfilesFourRolesAndThirtyTwoTechniques()
        {
            Assert.That(report.profileCount, Is.EqualTo(8), Problems(report));
            Assert.That(report.techniqueCount, Is.EqualTo(32), Problems(report));
            Assert.That(content.Characters.Select(character => character.CharacterId),
                Is.EquivalentTo(CombatBalanceValidation.ExpectedProfiles));
            Assert.That(content.Characters.Select(character => character.Role).Distinct().Count(), Is.EqualTo(4));
            Assert.That(report.contentHashes, Is.Not.Empty);
            Assert.That(report.issues.Where(issue => issue.code == "legacy_stats_changed" || issue.code == "legacy_exp_changed" ||
                issue.code == "probability_extrapolation"), Is.Empty, Problems(report));
        }

        [Test]
        public void CumulativeExperiencePreservesLegacyAndReachesFiniteOptionalMilestones()
        {
            Assert.That(report.progression.Select(value => value.level), Is.EquivalentTo(CombatBalanceValidation.SampleLevels));
            long previous = -1;
            foreach (var metric in report.progression.OrderBy(value => value.level))
            {
                Assert.That(metric.cumulativeExperience, Is.GreaterThan(previous).And.LessThan(int.MaxValue));
                Assert.That(metric.actualAwardReachedLevel, Is.EqualTo(metric.level));
                Assert.That(metric.actualAwardRemainder, Is.Zero);
                Assert.That(metric.legacyCumulativeMatches, Is.True);
                Assert.That(metric.experienceToNextLevel, metric.level == 100 ? Is.Zero : Is.GreaterThan(0));
                previous = metric.cumulativeExperience;
            }
            long legacy = 0;
            for (int level = 1; level < 30; level++) legacy += Mathf.RoundToInt(45f + 18f * level + 2.5f * level * level);
            Assert.That(report.progression.Single(value => value.level == 30).cumulativeExperience, Is.EqualTo(legacy));
            Assert.That(report.issues.Where(issue => issue.code == "exp_award_milestone" || issue.code == "nonpositive_exp"), Is.Empty, Problems(report));
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(14)]
        [TestCase(22)]
        [TestCase(30)]
        [TestCase(50)]
        [TestCase(75)]
        [TestCase(100)]
        public void FormationsAreCoveredWithoutCensoredOrResourceBrokenBattles(int level)
        {
            var battles = report.battles.Where(value => value.level == level).ToArray();
            Assert.That(battles.Length, Is.EqualTo(8 * 3 * 2 * 2 * 3));
            foreach (int size in new[] { 1, 2, 4 })
            {
                var formation = battles.Where(value => value.size == size).ToArray();
                Assert.That(formation.Select(value => value.seed).Distinct(), Is.EquivalentTo(CombatBalanceValidation.SampleSeeds));
                Assert.That(formation.SelectMany(value => value.actors).Where(actor => actor.side == "Party")
                    .Select(actor => actor.definitionId).Distinct(), Is.EquivalentTo(CombatBalanceValidation.ExpectedProfiles));
                Assert.That(formation.All(value => value.completed), Is.True,
                    string.Join("\n", formation.Where(value => !value.completed).Select(value => value.key + ": " + value.stopReason)));
                Assert.That(formation.All(value => value.rounds >= 1 && value.rounds <= 200), Is.True);
                Assert.That(formation.All(value => value.firstKnockoutRound >= 1 && value.firstKnockoutResolution >= 1), Is.True);
                Assert.That(formation.All(value => value.damage > 0 && value.resourceViolations == 0), Is.True);
                Assert.That(formation.All(value => value.failedActions <= Math.Max(8, value.resolutionSlots / 3)), Is.True,
                    Problems(report, "failed_action_rate"));
                foreach (var battle in formation)
                    foreach (var actor in battle.actors)
                    {
                        Assert.That(actor.finalEnergy, Is.InRange(0, content.Balance.MaximumEnergy), battle.key);
                        Assert.That(actor.initialEnergy + actor.energyGained - actor.energySpent, Is.EqualTo(actor.finalEnergy), battle.key);
                        Assert.That(actor.finalHealth, Is.InRange(0, actor.stats.maxHealth), battle.key);
                    }
            }
        }

        [TestCase("kaelo")]
        [TestCase("jonah")]
        [TestCase("arua")]
        [TestCase("silar")]
        [TestCase("tiria")]
        [TestCase("soria")]
        [TestCase("coren")]
        [TestCase("meris")]
        public void EveryAuthoredTechniqueIsUnlockedAffordableAndActuallyResolvable(string owner)
        {
            var definition = content.Roster.Find(owner);
            Assert.That(definition, Is.Not.Null, "Import ExpandedCombatRosterBuilder first.");
            Assert.That(definition.Techniques.Count, Is.EqualTo(4));
            foreach (var technique in definition.Techniques)
            {
                var probes = report.techniques.Where(value => value.id == technique.TechniqueId).ToArray();
                Assert.That(probes.Length, Is.EqualTo(CombatBalanceValidation.SampleLevels.Count(level => level >= technique.UnlockLevel) * 3));
                Assert.That(probes.All(value => value.available && value.queued && value.executed && value.lockedBelowUnlock &&
                    value.gateRejected && value.insufficientEnergyRejected && value.chargeRoundsFromNativeStart >= 0), Is.True,
                    technique.TechniqueId + "\n" + Problems(report, "unreachable_technique"));
                Assert.That(probes.All(value => value.energySpent == technique.EnergyCost), Is.True, technique.TechniqueId);
                Assert.That(probes.All(value => value.chargeRoundsFromNativeStart <= 7), Is.True,
                    "A native 0..100 cost must be affordable within seven Defend rounds from battle start.");
                if (technique.OncePerBattle) Assert.That(probes.All(value => value.repeatRejected), Is.True, technique.TechniqueId);
                if (technique.HasDirectDamage) Assert.That(probes.Any(value => value.damage > 0), Is.True, technique.TechniqueId);
                if (technique.Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.Revive))
                    Assert.That(probes.All(value => value.revivals > 0), Is.True, technique.TechniqueId);
                if (technique.Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.Heal))
                    Assert.That(probes.Any(value => value.healing > 0), Is.True, technique.TechniqueId);
                if (technique.Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.ApplyBarrier))
                    Assert.That(probes.Any(value => value.barriers > 0), Is.True, technique.TechniqueId);
                Assert.That(probes.Any(value => value.damage > 0 || value.healing > 0 || value.energyRestored > 0 ||
                    value.revivals > 0 || value.utilityEvents > 0 || value.barriers > 0), Is.True, technique.TechniqueId);
            }
        }

        [Test]
        public void CombatConsumablesHaveMeasurableEffectsAndConsumeFiniteStock()
        {
            var items = content.Items.Items.OfType<ConsumableItemDefinition>().ToArray();
            Assert.That(items.Length, Is.EqualTo(14));
            Assert.That(report.consumables.Count, Is.EqualTo(items.Length * CombatBalanceValidation.SampleLevels.Length));
            foreach (var item in items)
                foreach (var probe in report.consumables.Where(value => value.id == item.ItemId))
                {
                    if (!item.CanUseIn(ItemUsageContext.Combat)) { Assert.That(probe.queued, Is.False, item.ItemId); continue; }
                    Assert.That(probe.queued && probe.executed && probe.stockConsumed && probe.stockDepletedRejected, Is.True,
                        item.ItemId + "/" + probe.level + ": " + probe.rejection);
                    if (item.EffectKind == ConsumableEffectKind.ReviveHealthPercent) Assert.That(probe.revivals, Is.EqualTo(1));
                    if (item.EffectKind == ConsumableEffectKind.RestoreEnergy) Assert.That(probe.energyRestored, Is.EqualTo(Mathf.RoundToInt(item.EffectValue)));
                    if (item.EffectKind == ConsumableEffectKind.HealHealthPercent) Assert.That(probe.healing, Is.GreaterThan(0));
                    if (item.EffectKind == ConsumableEffectKind.RemoveOneCommonStatus || item.EffectKind == ConsumableEffectKind.RemoveAllCommonStatuses)
                        Assert.That(probe.utilityEvents, Is.GreaterThan(0));
                }
        }

        [Test]
        public void ClassIdentityHasMeasuredBroadSeparationNotEqualWinRates()
        {
            Assert.That(report.comparisons.Count, Is.EqualTo(CombatBalanceValidation.SampleLevels.Length));
            foreach (var comparison in report.comparisons)
            {
                Assert.That(comparison.attackerToHealerDamage, Is.GreaterThanOrEqualTo(1.15f), "Damage at " + comparison.level);
                Assert.That(comparison.healerToNonHealerHealing, Is.GreaterThanOrEqualTo(1.15f), "Healing at " + comparison.level);
                Assert.That(comparison.tankToAttackerDurability, Is.GreaterThanOrEqualTo(1.1f), "Durability at " + comparison.level);
            }
            Assert.That(report.profiles.All(value => value.basicHitChance >= 1 && value.basicHitChance < 100), Is.True);
            Assert.That(report.profiles.Sum(value => value.missed), Is.GreaterThan(0));
            Assert.That(report.profiles.All(value => value.healEnergyDelta == 0 &&
                value.secondHealAccepted == (value.role == "Healer")), Is.True);
        }

        [TestCase(1, 1)]
        [TestCase(30, 2)]
        [TestCase(100, 4)]
        public void EqualSeedReplaysTheSameActionsOutcomesAndResourceLedger(int level, int size)
        {
            var formation = content.Characters.Take(size).ToArray();
            var options = new CombatBalanceValidation.Options();
            var first = CombatBalanceValidation.Simulate(content, formation, level, 7421, "pressure_regulator", true, options);
            var second = CombatBalanceValidation.Simulate(content, formation, level, 7421, "pressure_regulator", true, options);
            Assert.That(JsonUtility.ToJson(second), Is.EqualTo(JsonUtility.ToJson(first)));
        }

        [Test]
        public void MultipleSeedsActuallyExerciseDifferentResolutionPaths()
        {
            var variants = report.battles.Where(value => value.level == 30 && value.size == 4 &&
                value.fixture == "pressure_regulator" && value.policy == "RoleAware" &&
                value.actors[0].definitionId == "kaelo").ToArray();
            Assert.That(variants.Length, Is.EqualTo(3));
            Assert.That(variants.Select(value => value.digest).Distinct().Count(), Is.GreaterThan(1));
        }

        [TestCase(.6f)]
        [TestCase(1f)]
        public void NoWastePolicyDoesNotBuyMendingOrThreadAtComfortableHealth(float healthFraction)
        {
            var silar = content.Roster.Find("silar");
            var mending = silar.Techniques.Single(value => value.TechniqueId == "silar.mending_the_breath");
            using (var fixture = new CombatBalanceValidation.Fixture(content, new[] { silar }, 100, 17))
            {
                var actor = fixture.Party[0];
                actor.ApplyNonLethalPeriodicDamage(Mathf.RoundToInt(actor.MaximumHealth * (1 - healthFraction)));
                Assert.That(CombatBalanceValidation.LegacyUseful(fixture, actor, mending), Is.True,
                    "The legacy secondary-status branch reproduces the proactive cast, even at full health.");
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, mending), Is.False);
                actor.AddStatus(content.Catalog.FindStatus("thread"), 1, 2, 1, actor.RuntimeId);
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, mending), Is.False,
                    "An active regeneration status must not make redundant refreshing useful.");
            }
        }

        [Test]
        public void NoWastePolicyKeepsUrgentMendingUsefulEvenWithActiveThread()
        {
            var silar = content.Roster.Find("silar");
            var mending = silar.Techniques.Single(value => value.TechniqueId == "silar.mending_the_breath");
            using (var fixture = new CombatBalanceValidation.Fixture(content, new[] { silar }, 100, 17))
            {
                var actor = fixture.Party[0];
                actor.ApplyNonLethalPeriodicDamage(Mathf.RoundToInt(actor.MaximumHealth * .8f));
                actor.AddStatus(content.Catalog.FindStatus("thread"), 1, 2, 1, actor.RuntimeId);
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, mending), Is.True);
                int health = actor.CurrentHealth;
                var resolution = fixture.Directed(CombatBalanceValidation.TechniqueAction(fixture, actor, mending));
                Assert.That(actor.CurrentHealth, Is.GreaterThan(health));
                Assert.That(resolution.Events.Any(value => value.Kind == CombatEventKind.Healing), Is.True);
                Assert.That(actor.Energy, Is.EqualTo(5));
            }
        }

        [TestCase(-.2f)]
        [TestCase(-.3f)]
        public void NoWastePolicyDoesNotRefreshEqualOrStrongerDefense(float protection)
        {
            var coren = content.Roster.Find("coren");
            var protectionTechnique = coren.Techniques.Single(value => value.TechniqueId == "coren.hold_the_line");
            using (var fixture = new CombatBalanceValidation.Fixture(content, new[] { coren }, 100, 17))
            {
                var actor = fixture.Party[0];
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, protectionTechnique), Is.True);
                actor.AddModifier(CombatModifierKind.DamageTakenPercent, protection, 2, 1, actor.RuntimeId);
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, protectionTechnique), Is.False);
            }
        }

        [Test]
        public void NoWastePolicyDoesNotTopUpAnUndamagedNativeBarrierForDuration()
        {
            var coren = content.Roster.Find("coren");
            var barrier = coren.Techniques.Single(value => value.TechniqueId == "coren.herd_shelter");
            using (var fixture = new CombatBalanceValidation.Fixture(content, new[] { coren }, 100, 17, startingEnergy: 100))
            {
                var actor = fixture.Party[0];
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, barrier), Is.True);
                fixture.Directed(CombatBalanceValidation.TechniqueAction(fixture, actor, barrier));
                Assert.That(actor.BarrierHealth, Is.GreaterThan(0));
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, barrier), Is.False);
                actor.ApplyIncomingDamage(1);
                Assert.That(CombatBalanceValidation.Useful(fixture, actor, barrier), Is.True,
                    "Actual barrier damage can make a replacement meaningful; this is not a blanket utility ban.");
            }
        }

        [Test]
        public void ComparativeReplayRetainsBothPoliciesAndFlagsAnyRemainingStall()
        {
            var comparison = report.policyComparisons.Single(value => value.legacy.level == 100 &&
                value.legacy.seed == 17 && value.legacy.actors[0].definitionId == "silar");
            Assert.That(comparison.legacy.policy, Is.EqualTo("RoleAwareLegacy"));
            Assert.That(comparison.legacy.resourceViolations, Is.Zero);
            Assert.That(comparison.revised.completed, Is.True);
            Assert.That(comparison.revised.resourceViolations, Is.Zero);
            Assert.That(report.issues.Any(value => value.code == "policy_sensitive_sustain" && value.context == comparison.legacy.key),
                Is.EqualTo(!comparison.legacy.completed || comparison.legacy.rounds > 100),
                "A legacy sustain problem must stay visible even when revised-policy gates pass.");
        }

        [Test]
        public void RoundCapsAreCensoredFailuresAndNeverInventVictories()
        {
            var options = new CombatBalanceValidation.Options { maximumRounds = 1 };
            var battle = CombatBalanceValidation.Simulate(content, content.Characters.Take(1).ToArray(), 100, 7421,
                "training_sentinel", false, options);
            Assert.That(battle.completed, Is.False);
            Assert.That(battle.outcome, Is.EqualTo("None"));
            Assert.That(battle.stopReason, Is.EqualTo("round_limit"));
            var censored = new CombatBalanceValidation.Report(); censored.battles.Add(battle);
            CombatBalanceValidation.Assess(censored);
            Assert.That(censored.issues.Any(value => value.code == "censored_battle" && value.severity == "error"), Is.True);
        }

        [Test]
        public void AllExplicitAcceptanceGatesPassOrExposeActualProblems()
        {
            Assert.That(report.passed, Is.True, Problems(report));
            TestContext.WriteLine("Sampled " + report.battles.Count + " native battles, " + report.techniques.Count +
                " technique probes, " + report.consumables.Count + " item probes. Warnings=" +
                report.issues.Count(value => value.severity == "warning") + ". This does not certify a full campaign.");
        }
    }
}
