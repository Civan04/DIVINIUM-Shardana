using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TiriaTechniqueTests
    {
        private CombatContentCatalog content;
        private CombatSession session;
        private CombatantState[] party;
        private CombatantState enemy;
        private EnemyDefinition probe;
        private int nextAction;
        private readonly List<string> executed = new List<string>();
        private CombatantState Tiria => party[0];
        private CombatantState Kaelo => party[1];
        private CombatantState Arua => party[2];
        private CombatantState Silar => party[3];
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private CombatantState Member(string id, int slot, int level, int speedOverride = 0, TalismanDefinition talisman = null)
        {
            var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            var stats = definition.CalculateStats(level);
            if (speedOverride > 0) stats.speed = speedOverride;
            return CombatantState.CreatePartyMember("tiria-probe." + id, slot, definition, level,
                stats, stats.maxHealth, id == "tiria" ? 100 : 30, 100, talisman?.ItemId ?? "", talisman);
        }

        [SetUp]
        public void Setup()
        {
            content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            party = new[] { Member("tiria", 0, 30), Member("kaelo", 1, 30), Member("arua", 2, 1), Member("silar", 3, 1) };
            UseEnemy("training_sentinel");
        }

        private void UseEnemy(string id, bool noResistance = false)
        {
            if (probe != null) Object.DestroyImmediate(probe);
            probe = Object.Instantiate(content.FindEnemy(id));
            var data = new SerializedObject(probe);
            data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.FindProperty("stats").FindPropertyRelative("speed").intValue = 25;
            if (noResistance) data.FindProperty("statusResistance").floatValue = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            Restart();
        }

        private void Restart()
        {
            session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"),
                7421, content, _ => true);
            enemy = CombatantState.CreateEnemy("tiria-probe.enemy", "Probe", 0, probe, 100, 100);
            session.Start(content.FindEncounter("prototype_combat_trial"), party, new[] { enemy });
        }

        [TearDown] public void Cleanup() { Object.DestroyImmediate(probe); }
        private TechniqueDefinition Technique(string name) =>
            Load<TechniqueDefinition>("Assets/GameData/Combat/Techniques/tiria_" + name + ".asset");

        private void Begin(string name, CombatantState target = null, bool kaeloDefends = false)
        {
            var technique = name == null ? null : Technique(name);
            foreach (var member in party.Where(member => !member.IsDefeated))
            {
                var action = member == Tiria && technique != null
                    ? new CombatActionSelection(member.RuntimeId, CombatCommandType.Technique,
                        target != null ? new[] { target.RuntimeId } : null, technique)
                    : new CombatActionSelection(member.RuntimeId,
                        member == Kaelo && kaeloDefends ? CombatCommandType.Defend : CombatCommandType.Attack,
                        new[] { enemy.RuntimeId });
                Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            }
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
            nextAction = 0;
            executed.Clear();
        }

        private CombatActionResolution Step()
        {
            var action = session.Timeline[nextAction++];
            executed.Add(action.ActorRuntimeId);
            return session.ResolveAction(action);
        }

        private CombatActionResolution ResolveThrough(CombatantState actor)
        {
            while (nextAction < session.Timeline.Count)
            {
                string id = session.Timeline[nextAction].ActorRuntimeId;
                var result = Step();
                if (id == actor.RuntimeId) return result;
            }
            Assert.Fail("Actor had no pending action: " + actor.RuntimeId);
            return null;
        }

        private void ResolveAll() { while (nextAction < session.Timeline.Count) Step(); }
        private bool ApplyIncomingStatus(CombatantState target, string id)
        {
            var status = content.FindStatus(id);
            // Exercise the native status gate independently of a particular enemy kit.
            return (bool)typeof(CombatSession).GetMethod("TryApplyStatus", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(session, new object[] { enemy, target, status, 1f, status.DefaultDurationRounds, new CombatActionResolution() });
        }

        [Test]
        public void KnotCleansesAndAdvancesOnlyThePendingAction()
        {
            Arua.AddStatus(content.FindStatus("bound"), 1, 2, 1, "fixture");
            Begin("loosened_knot", Arua);
            var aruaAction = session.Timeline.Single(action => action.ActorRuntimeId == Arua.RuntimeId);
            int before = aruaAction.Initiative;
            var frozenEnemy = session.Timeline.Single(action => action.ActorRuntimeId == enemy.RuntimeId);
            var targets = frozenEnemy.TargetRuntimeIds.ToArray();
            var result = ResolveThrough(Tiria);
            Assert.That(Arua.HasStatus("bound"), Is.False);
            Assert.That(aruaAction.Initiative, Is.EqualTo(before + 25));
            Assert.That(Arua.GetEffectiveStats().evasion, Is.EqualTo(Arua.BaseStats.evasion + 15));
            Assert.That(result.Events.Count(e => e.Detail == "initiative_advanced"), Is.EqualTo(1));
            Assert.That(frozenEnemy.TargetRuntimeIds, Is.EqualTo(targets));
            Assert.That(session.Timeline.Select(action => action.ActorRuntimeId).Distinct().Count(), Is.EqualTo(5));
            Assert.That(Tiria.Energy, Is.EqualTo(75));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnotEvasionEndsAtTheRecipientsNextAction(bool self)
        {
            var target = self ? Tiria : Arua;
            int expected = target.GetEffectiveStats().evasion;
            Begin("loosened_knot", target);
            ResolveThrough(Tiria);
            Assert.That(target.GetEffectiveStats().evasion, Is.EqualTo(expected + 15));
            if (self)
            {
                ResolveAll(); session.FinishRound(); Begin(null);
            }
            ResolveThrough(target);
            TestContext.WriteLine("Self=" + self + "; evasion after next action=" + target.GetEffectiveStats().evasion + "; base=" + expected);
            Assert.That(target.GetEffectiveStats().evasion, Is.EqualTo(expected));
        }

        [Test]
        public void KnotOnAnAlreadyActedAllyDoesNotAdvanceTheFollowingRound()
        {
            Begin("loosened_knot", Kaelo, kaeloDefends: true);
            ResolveThrough(Kaelo);
            var result = ResolveThrough(Tiria);
            Assert.That(result.Events.Any(e => e.Detail == "initiative_advanced"), Is.False);
            ResolveAll(); session.FinishRound(); Begin(null);
            var action = session.Timeline.Single(value => value.ActorRuntimeId == Kaelo.RuntimeId);
            TestContext.WriteLine("Following round initiative=" + action.Initiative + "; speed=" + Kaelo.GetEffectiveStats().speed);
            Assert.That(action.Initiative, Is.EqualTo(Kaelo.GetEffectiveStats().speed));
        }

        [Test]
        public void KnotRemovesOnlyOneControlAndPreservesCommonAndUniqueStates()
        {
            foreach (string id in new[] { "bound", "slowed", "weakened", "abyssal_mark" })
                Arua.AddStatus(content.FindStatus(id), 1, 2, 1, "fixture");
            Begin("loosened_knot", Arua); ResolveThrough(Tiria);
            Assert.That(Arua.Statuses.Count(status => status.Definition.DispelGroup == StatusDispelGroup.Control), Is.EqualTo(1));
            Assert.That(Arua.HasStatus("weakened") && Arua.HasStatus("abyssal_mark"), Is.True);
        }

        [Test]
        public void StepsBuffsOnlyLivingAlliesAndKeepsItsOrdinaryDuration()
        {
            Silar.ApplyDamage(Silar.MaximumHealth);
            Begin("concordant_steps"); ResolveThrough(Tiria);
            foreach (var member in party.Where(member => !member.IsDefeated))
            {
                Assert.That(member.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(member.BaseStats.speed * 1.2f)));
                Assert.That(member.GetEffectiveStats().evasion, Is.EqualTo(member.BaseStats.evasion + 10));
            }
            Assert.That(Silar.HasStatus("concordant_steps"), Is.False);
            Assert.That(Tiria.Energy, Is.EqualTo(40));
            ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.FindStatus("concordant_steps").RemainingRounds, Is.EqualTo(2));
            for (int round = 2; round <= 3; round++)
            {
                Begin(null); ResolveAll(); session.FinishRound();
                Assert.That(Kaelo.HasStatus("concordant_steps"), Is.EqualTo(round < 3));
            }
        }

        [TestCase("slowed")]
        [TestCase("immobilized")]
        public void StepsPreventsTheAllowedControlWithoutLosingItsBuffs(string id)
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(ApplyIncomingStatus(Kaelo, id), Is.False);
            Assert.That(Kaelo.HasStatus(id), Is.False);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True, "Consuming the protection must not erase the two-round buff.");
            Assert.That(Kaelo.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(Kaelo.BaseStats.speed * 1.2f)));
            Assert.That(Kaelo.GetEffectiveStats().evasion, Is.EqualTo(Kaelo.BaseStats.evasion + 10));
        }

        [TestCase("bound")]
        [TestCase("silenced")]
        [TestCase("stunned")]
        public void StepsDoesNotNegateUnlistedControls(string id)
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            bool applied = ApplyIncomingStatus(Kaelo, id);
            TestContext.WriteLine(id + ": applied=" + applied + "; Steps retained=" + Kaelo.HasStatus("concordant_steps"));
            Assert.That(applied, Is.True, "Steps is not universal control immunity.");
            Assert.That(Kaelo.HasStatus(id), Is.True);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
        }

        [Test]
        public void StepsNegatesOneInitiativeDelayWithoutLosingItsBuffs()
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
            Assert.That(Kaelo.GetEffectiveStats().evasion, Is.EqualTo(Kaelo.BaseStats.evasion + 10));
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
        }

        [TestCase("immobilized", false)]
        [TestCase("stunned", true)]
        public void StepsChecksTheOriginalControlWhenControlResistanceConvertsIt(string id, bool applied)
        {
            Kaelo.AddStatus(content.FindStatus("control_resistance"), 1, 2, 1, "fixture");
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(ApplyIncomingStatus(Kaelo, id), Is.EqualTo(applied));
            Assert.That(Kaelo.HasStatus("off_balance"), Is.EqualTo(applied));
            Assert.That(Kaelo.FindStatus("concordant_steps").HasEffect(StatusEffectKind.NegateNextMovementControl), Is.EqualTo(applied));
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
        }

        [Test]
        public void StepsHasOnlyOneNegationPerAlly()
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
            Assert.That(Arua.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Arua.TryNegateInitiativeDelay(), Is.False);
        }

        [TestCase("bound")]
        [TestCase("silenced")]
        public void ClarityStillPreventsAnOrdinaryControl(string id)
        {
            Kaelo.AddStatus(content.FindStatus("clarity"), 1, 2, 1, "fixture");
            Assert.That(ApplyIncomingStatus(Kaelo, id), Is.False);
            Assert.That(Kaelo.HasStatus(id) || Kaelo.HasStatus("clarity"), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LassoDealsPhysicalDamageAndAppliesNativeControlConversion(bool elite)
        {
            if (elite) UseEnemy("pressure_regulator_c1_maintenance_elite", noResistance: true);
            var technique = Technique("returning_lasso");
            Assert.That(technique.Hits[0].Coefficient, Is.EqualTo(1.1f));
            Tiria.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "fixture");
            Begin("returning_lasso", enemy);
            var result = ResolveThrough(Tiria);
            Assert.That(result.Events.Any(e => e.Kind == CombatEventKind.Damage && e.DamageType == DamageType.Physical && e.Amount > 0), Is.True);
            Assert.That(Tiria.Energy, Is.EqualTo(60));
            Assert.That(enemy.HasStatus("bound"), Is.EqualTo(!elite));
            if (elite)
                Assert.That(enemy.HasStatus(content.FindStatus("bound").BossConversionStatusId), Is.True);
            else
                Assert.That(enemy.FindStatus("bound").RemainingRounds, Is.EqualTo(2));
        }

        [Test]
        public void OpenWayReordersOnlyPendingAlliesAndRewardsOnlyActedAllies()
        {
            Begin("open_way", kaeloDefends: true);
            ResolveThrough(Kaelo);
            int energy = Kaelo.Energy;
            var frozenEnemy = session.Timeline.Single(action => action.ActorRuntimeId == enemy.RuntimeId);
            var targets = frozenEnemy.TargetRuntimeIds.ToArray();
            ResolveThrough(Tiria);
            Assert.That(session.Timeline.Skip(2).Take(2).Select(action => action.ActorRuntimeId), Is.EqualTo(new[] { Silar.RuntimeId, Arua.RuntimeId }));
            Assert.That(Kaelo.Energy, Is.EqualTo(energy + 20));
            Assert.That(Arua.Energy, Is.EqualTo(30));
            Assert.That(Silar.Energy, Is.EqualTo(30));
            Assert.That(Tiria.Energy, Is.EqualTo(0));
            Assert.That(frozenEnemy.TargetRuntimeIds, Is.EqualTo(targets));
            ResolveAll();
            Assert.That(executed.Count, Is.EqualTo(5));
            Assert.That(executed.Distinct().Count(), Is.EqualTo(5));
        }

        [Test]
        public void OpenWayRemovesControlsButNotCommonOrUniqueStates()
        {
            foreach (string id in new[] { "bound", "slowed", "silenced", "weakened", "abyssal_mark" })
                Kaelo.AddStatus(content.FindStatus(id), 1, 2, 1, "fixture");
            Begin("open_way"); ResolveThrough(Tiria);
            Assert.That(Kaelo.Statuses.Any(status => status.Definition.DispelGroup == StatusDispelGroup.Control), Is.False);
            Assert.That(Kaelo.HasStatus("weakened") && Kaelo.HasStatus("abyssal_mark"), Is.True);
            Assert.That(party.All(member => member.HasStatus("delay_immunity")), Is.True);
        }

        [Test]
        public void OpenWayDelayImmunityEndsAtTheEndOfTheFollowingRound()
        {
            Begin("open_way"); ResolveAll(); session.FinishRound();
            Assert.That(Kaelo.HasStatus("delay_immunity"), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Begin(null); ResolveAll(); session.FinishRound();
            Assert.That(party.Any(member => member.HasStatus("delay_immunity")), Is.False);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
        }

        [Test]
        public void OpenWayWithNoPendingAlliesDoesNotCreateAnotherAction()
        {
            party[0] = Member("tiria", 0, 30, speedOverride: 1);
            Restart(); Begin("open_way");
            ResolveThrough(Tiria);
            Assert.That(executed.Last(), Is.EqualTo(Tiria.RuntimeId));
            Assert.That(executed.Count, Is.EqualTo(session.Timeline.Count));
            Assert.That(executed.Distinct().Count(), Is.EqualTo(5));
            foreach (var member in party.Skip(1)) Assert.That(member.Energy, Is.EqualTo(60));
            Assert.That(Tiria.Energy, Is.EqualTo(0));
        }

        [TestCase(10)]
        [TestCase(20)]
        [TestCase(-20)]
        public void KnotExpiryPreservesOtherEvasionModifiersWithoutStacking(int value)
        {
            Arua.AddModifier(CombatModifierKind.EvasionFlat, value, 3, 1, "fixture.other");
            Begin("loosened_knot", Arua); ResolveThrough(Tiria);
            float strongest = Mathf.Abs(value) >= 15 ? value : 15;
            Assert.That(Arua.GetEffectiveStats().evasion, Is.EqualTo(Mathf.Max(0, Arua.BaseStats.evasion + strongest)));
            ResolveThrough(Arua);
            Assert.That(Arua.GetEffectiveStats().evasion, Is.EqualTo(Mathf.Max(0, Arua.BaseStats.evasion + value)));
            Assert.That(Arua.HasModifier(CombatModifierKind.EvasionFlat), Is.True);
            Assert.That(Arua.HasModifier(CombatModifierKind.EvasionUntilNextAction), Is.False);
        }

        [Test]
        public void ABlockedActionAlsoEndsKnotEvasion()
        {
            Begin("loosened_knot", Arua); ResolveThrough(Tiria);
            Arua.AddStatus(content.FindStatus("stunned"), 1, 1, 1, "fixture");
            var result = ResolveThrough(Arua);
            Assert.That(result.Events.Any(e => e.Detail == "action_blocked_by_status"), Is.True);
            Assert.That(Arua.GetEffectiveStats().evasion, Is.EqualTo(Arua.BaseStats.evasion));
            Assert.That(executed.Count(id => id == Arua.RuntimeId), Is.EqualTo(1));
        }

        [Test]
        public void RecastingStepsRenewsOneChargeWithoutStackingStats()
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
            ResolveAll(); session.FinishRound();
            Tiria.GainEnergy(100);
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(Kaelo.Statuses.Count(status => status.Definition.StatusId == "concordant_steps"), Is.EqualTo(1));
            Assert.That(Kaelo.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(Kaelo.BaseStats.speed * 1.2f)));
            Assert.That(Kaelo.GetEffectiveStats().evasion, Is.EqualTo(Kaelo.BaseStats.evasion + 10));
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
        }

        [Test]
        public void AnIgnoredRefreshDoesNotRearmAConsumedCharge()
        {
            var definition = Object.Instantiate(content.FindStatus("concordant_steps"));
            try
            {
                var data = new SerializedObject(definition);
                data.FindProperty("stackPolicy").enumValueIndex = (int)StatusStackPolicy.Ignore;
                data.ApplyModifiedPropertiesWithoutUndo();
                var state = new CombatStatusState(definition, 1, 2, 1, "fixture");
                Assert.That(state.TryConsumeMovementControlProtection(), Is.True);
                Assert.That(state.Refresh(1, 2, 2, "refresh"), Is.False);
                Assert.That(state.TryConsumeMovementControlProtection(), Is.False);
                Assert.That(state.RemainingRounds, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(definition); }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void StepsAndClarityUseOnlyTheMatchingChargeRegardlessOfOrder(bool clarityFirst, bool movementFirst)
        {
            if (clarityFirst) Kaelo.AddStatus(content.FindStatus("clarity"), 1, 2, 1, "fixture");
            Begin("concordant_steps"); ResolveThrough(Tiria);
            if (!clarityFirst) Kaelo.AddStatus(content.FindStatus("clarity"), 1, 2, 1, "fixture");
            Assert.That(ApplyIncomingStatus(Kaelo, movementFirst ? "slowed" : "silenced"), Is.False);
            Assert.That(Kaelo.HasStatus("clarity"), Is.EqualTo(movementFirst));
            Assert.That(Kaelo.FindStatus("concordant_steps").HasEffect(StatusEffectKind.NegateNextMovementControl), Is.EqualTo(!movementFirst));
            Assert.That(ApplyIncomingStatus(Kaelo, movementFirst ? "silenced" : "slowed"), Is.False);
            Assert.That(Kaelo.HasStatus("clarity"), Is.False);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StepsAndTalismanKeepSeparateMatchingBudgets(bool movementFirst)
        {
            party[1] = Member("kaelo", 1, 30,
                talisman: Load<TalismanDefinition>("Assets/GameData/Items/Talismans/drivers_rope.asset"));
            Restart(); Begin("concordant_steps"); ResolveThrough(Tiria);
            Assert.That(ApplyIncomingStatus(Kaelo, movementFirst ? "slowed" : "silenced"), Is.False);
            Assert.That(ApplyIncomingStatus(Kaelo, movementFirst ? "silenced" : "slowed"), Is.False);
            Assert.That(ApplyIncomingStatus(Kaelo, "bound"), Is.True);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
        }

        [Test]
        public void DelayImmunityDoesNotConsumeTheStepsCharge()
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            Kaelo.AddStatus(content.FindStatus("delay_immunity"), 1, 1, 1, "fixture");
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.FindStatus("concordant_steps").HasEffect(StatusEffectKind.NegateNextMovementControl), Is.True);
            Kaelo.TryConsumeStatus("delay_immunity", out _);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
            Assert.That(Kaelo.HasStatus("concordant_steps"), Is.True);
        }

        [Test]
        public void NativeEnumIdsAndTechniqueValuesArePreserved()
        {
            Assert.That((int)CombatModifierKind.InitiativeShift, Is.EqualTo(12));
            Assert.That((int)CombatModifierKind.EvasionUntilNextAction, Is.EqualTo(13));
            Assert.That((int)StatusEffectKind.DelayImmunity, Is.EqualTo(21));
            Assert.That((int)StatusEffectKind.NegateNextMovementControl, Is.EqualTo(22));
            var techniques = new[] { "loosened_knot", "returning_lasso", "concordant_steps", "open_way" }.Select(Technique).ToArray();
            Assert.That(techniques.Select(technique => technique.UnlockLevel), Is.EqualTo(new[] { 1, 7, 14, 22 }));
            Assert.That(techniques.Select(technique => technique.EnergyCost), Is.EqualTo(new[] { 25, 40, 60, 100 }));
            Assert.That(techniques[0].Effects.Any(effect => effect.EffectKind == TechniqueEffectKind.ApplyModifier &&
                effect.ModifierKind == CombatModifierKind.InitiativeShift), Is.False);
            Assert.That(techniques[0].Effects.Single(effect => effect.EffectKind == TechniqueEffectKind.ApplyModifier).PrimaryValue, Is.EqualTo(15));
        }

        [Test]
        public void TechniqueAndBattleDetailsShowActionExpiryInsteadOfRoundExpiry()
        {
            var host = new GameObject("Inactive Tiria description fixture"); host.SetActive(false);
            try
            {
                var controller = host.AddComponent<GameMenuController>();
                string details = (string)typeof(GameMenuController).GetMethod("BuildTechniqueEffects", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(controller, new object[] { Technique("loosened_knot") });
                Assert.That(details, Does.Contain("next action").Or.Contain("prossima azione"));
                Assert.That(details, Does.Not.Contain("(1 round)"));
                var modifier = new CombatModifierState(CombatModifierKind.EvasionUntilNextAction, 15, 1, 1, "fixture");
                string duration = (string)typeof(CombatController).GetMethod("ModifierDuration", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { modifier });
                Assert.That(duration, Does.Contain("next action").Or.Contain("prossima azione"));
                string value = (string)typeof(CombatController).GetMethod("FormatModifierValue", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { modifier });
                Assert.That(value, Is.EqualTo("+15"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void TimingAndChargeLabelsExistInBothLanguages()
        {
            foreach (string language in new[] { "en", "it" })
            {
                var combat = LocalizationEditorSettings.GetStringTableCollection("UI_Combat").StringTables
                    .Single(table => table.LocaleIdentifier.Code == language);
                foreach (string key in new[] { "status.details.until_next_action", "status.details.movement_protection_ready", "status.details.movement_protection_spent" })
                    Assert.That(combat.GetEntry(key)?.Value, Is.Not.Null.And.Not.Empty, language + ": " + key);
                var game = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu").StringTables
                    .Single(table => table.LocaleIdentifier.Code == language);
                Assert.That(game.GetEntry("party.technique.until_next_action")?.Value, Is.Not.Null.And.Not.Empty);
                var data = LocalizationEditorSettings.GetStringTableCollection("GameData").StringTables
                    .Single(table => table.LocaleIdentifier.Code == language);
                string description = data.GetEntry("status.concordant_steps.description").Value;
                Assert.That(description, Does.Contain(language == "en" ? "without removing the bonuses" : "senza rimuovere i bonus"));
            }
        }

        [Test]
        public void RenderingChargeDetailsDoesNotConsumeOrRearmTheProtection()
        {
            Begin("concordant_steps"); ResolveThrough(Tiria);
            var state = Kaelo.FindStatus("concordant_steps");
            var describe = typeof(CombatController).GetMethod("DescribeStatus", BindingFlags.Static | BindingFlags.NonPublic);
            for (int i = 0; i < 20; i++)
            {
                string text = (string)describe.Invoke(null, new object[] { state });
                Assert.That(text, Does.Contain("ready").Or.Contain("disponibile"));
                Assert.That(state.HasEffect(StatusEffectKind.NegateNextMovementControl), Is.True);
            }
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.True);
            string spent = (string)describe.Invoke(null, new object[] { state });
            Assert.That(spent, Does.Contain("spent").Or.Contain("consumata"));
            Assert.That(Kaelo.TryNegateInitiativeDelay(), Is.False);
            Assert.That(Kaelo.GetEffectiveStats().evasion, Is.EqualTo(Kaelo.BaseStats.evasion + 10));
        }
    }
}
