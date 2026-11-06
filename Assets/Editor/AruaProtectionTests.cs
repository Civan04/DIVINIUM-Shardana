using System.Linq;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class AruaProtectionTests
    {
        private CombatContentCatalog content;
        private CombatSession session;
        private CombatantState arua, kaelo, enemy;
        private EnemyDefinition probe;
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [SetUp] public void Setup()
        {
            content = Load<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            CombatantState Member(string id, int slot)
            {
                var definition = Load<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
                var stats = definition.CalculateStats(30);
                return CombatantState.CreatePartyMember("protection." + id, slot, definition, 30, stats, stats.maxHealth, 100, 100, "");
            }
            arua = Member("arua", 0); kaelo = Member("kaelo", 1);
            // Keep the native attack/AI, extending only the in-memory target's HP.
            probe = Object.Instantiate(content.FindEnemy("training_sentinel"));
            var data = new SerializedObject(probe);
            data.FindProperty("stats").FindPropertyRelative("maxHealth").intValue = 100000;
            data.ApplyModifiedPropertiesWithoutUndo();
            enemy = CombatantState.CreateEnemy("protection.enemy", "Probe", 0, probe, 100, 100);
            session = new CombatSession(Load<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 7421, content, _ => true);
            session.Start(content.FindEncounter("prototype_combat_trial"), new[] { arua, kaelo }, new[] { enemy });
        }

        [TearDown] public void Cleanup() { Object.DestroyImmediate(probe); }

        private void Plan(string name)
        {
            var technique = name == null ? null : Load<TechniqueDefinition>("Assets/GameData/Combat/Techniques/" + name + ".asset");
            var action = new CombatActionSelection(arua.RuntimeId,
                technique == null ? CombatCommandType.Defend : CombatCommandType.Technique,
                technique?.Target == TechniqueTarget.SingleAlly ? new[] { kaelo.RuntimeId } : null, technique);
            Assert.That(session.TryQueuePlayerAction(action, out string error), Is.True, error);
            if (session.Party.Count > 1)
                Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(kaelo.RuntimeId, CombatCommandType.Defend), out error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True); session.BeginResolution();
        }

        private CombatEvent[] Resolve()
        {
            return session.Timeline.ToArray().SelectMany(action => session.ResolveAction(action).Events).ToArray();
        }

        [TestCase("arua_dike_guard", "dike_guard")]
        [TestCase("arua_bearer_of_the_burden", "bearer_burden")]
        public void ProtectionExpiresAtTheEndOfItsExecutionRound(string technique, string status)
        {
            Plan(technique); Resolve();
            Assert.That(kaelo.HasStatus(status), Is.True, "Protection must remain active throughout execution.");
            session.FinishRound();
            Assert.That(session.RoundNumber, Is.EqualTo(2));
            Assert.That(session.Party.Any(actor => actor.HasStatus(status)), Is.False);
            Assert.That(arua.HasStatus("burden_anchor"), Is.False);
        }

        [Test] public void NaturalExpiryAppliesUnremovableExhaustionForTheFollowingRound()
        {
            Plan("arua_bearer_of_the_burden"); Resolve();
            var end = session.FinishRound();
            Assert.That(arua.HasStatus("exhausted"), Is.True);
            Assert.That(arua.FindStatus("exhausted").RemainingRounds, Is.EqualTo(1));
            Assert.That(end.Events.Count(e => e.Kind == CombatEventKind.StatusApplied && e.Detail == "exhausted"), Is.EqualTo(1));
            Assert.That(arua.GetEffectiveStats().defense, Is.EqualTo(Mathf.RoundToInt(arua.BaseStats.defense * .75f)));
            Assert.That(arua.GetEffectiveStats().speed, Is.EqualTo(Mathf.RoundToInt(arua.BaseStats.speed * .8f)));
            arua.RemoveStatuses(StatusDispelGroup.Common, true);
            Assert.That(arua.HasStatus("exhausted"), Is.True);
            Plan(null); Resolve();
            Assert.That(arua.HasStatus("exhausted"), Is.True, "Exhaustion must cover the next action, not expire at its start.");
            session.FinishRound();
            Assert.That(arua.HasStatus("exhausted"), Is.False);
            Assert.That(arua.GetEffectiveStats().defense, Is.EqualTo(arua.BaseStats.defense));
        }

        [Test] public void ConsumingBearerLethalProtectionAppliesExhaustionOnlyOnce()
        {
            arua.ApplyDamage(arua.CurrentHealth - 1);
            enemy.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "test");
            Plan("arua_bearer_of_the_burden");
            var hits = Resolve();
            Assert.That(hits.Any(e => e.Detail == "lethal_hit_prevented" && e.TargetRuntimeId == arua.RuntimeId), Is.True);
            Assert.That(arua.CurrentHealth, Is.EqualTo(1));
            Assert.That(arua.HasStatus("burden_anchor"), Is.False);
            Assert.That(arua.HasStatus("exhausted"), Is.True);
            Assert.That(hits.Count(e => e.Kind == CombatEventKind.StatusApplied && e.Detail == "exhausted"), Is.EqualTo(1));
            var end = session.FinishRound();
            Assert.That(end.Events.Any(e => e.Kind == CombatEventKind.StatusApplied && e.Detail == "exhausted"), Is.False);
            Assert.That(arua.HasStatus("exhausted"), Is.True);
            Assert.That(kaelo.HasStatus("bearer_burden"), Is.False);
        }

        [Test] public void OtherLethalProtectionsDoNotApplyBearerExhaustion()
        {
            session.Start(content.FindEncounter("prototype_combat_trial"), new[] { arua }, new[] { enemy });
            arua.ApplyDamage(arua.CurrentHealth - 1);
            arua.AddStatus(content.FindStatus("unsevered_thread"), 1, 3, 1, "test");
            enemy.AddModifier(CombatModifierKind.NextAttackInfallible, 1, 1, 1, "test");
            Plan(null); var hits = Resolve();
            Assert.That(hits.Any(e => e.Detail == "lethal_hit_prevented"), Is.True);
            Assert.That(arua.CurrentHealth, Is.EqualTo(1));
            Assert.That(arua.HasStatus("unsevered_thread"), Is.False);
            Assert.That(arua.HasStatus("exhausted"), Is.False);
        }

        [Test] public void ProvokePreservesFrozenTargetsAndAffectsNextRoundChoices()
        {
            Plan("arua_grave_toll");
            var frozen = session.Timeline.Single(action => action.ActorRuntimeId == enemy.RuntimeId);
            var before = frozen.TargetRuntimeIds.ToArray();
            Resolve(); session.FinishRound();
            Assert.That(enemy.HasStatus("provoked"), Is.True);
            Assert.That(frozen.TargetRuntimeIds, Is.EqualTo(before));
            Plan(null);
            Assert.That(session.Timeline.Single(action => action.ActorRuntimeId == enemy.RuntimeId).TargetRuntimeIds,
                Is.EqualTo(new[] { arua.RuntimeId }));
        }

        [TestCase("abyssal_mark")]
        [TestCase("provoked")]
        [TestCase("shared_burden")]
        [TestCase("protected")]
        public void OrdinaryStatesKeepTheirApplicationRound(string id)
        {
            var state = new CombatStatusState(content.FindStatus(id), 1, 1, 3, "test");
            Assert.That(state.TickAtRoundEnd(2), Is.False);
            Assert.That(state.TickAtRoundEnd(3), Is.False);
            Assert.That(state.RemainingRounds, Is.EqualTo(1));
            Assert.That(state.TickAtRoundEnd(4), Is.True);
        }

        [Test] public void OnlyExplicitRoundExceptionsCountTheirApplicationRound()
        {
            Assert.That(content.Statuses.Where(status => status.CountApplicationRound).Select(status => status.StatusId),
                Is.EquivalentTo(new[] { "dike_guard", "bearer_burden", "burden_anchor", "thread" }));
        }
    }
}
