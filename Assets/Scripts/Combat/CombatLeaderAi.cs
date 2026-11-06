using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public sealed class CombatLeaderAi
    {
        private static readonly string[] MarbasCycle =
        {
            "marbas.armoured_form", "marbas.modellers_incision", "marbas.living_binding"
        };
        private static readonly string[] VeparCycle =
        {
            "vepar.shipwreck_surge", "vepar.undertow_cut", "vepar.tainted_waters", "vepar.grasping_seabed"
        };

        private sealed class LeaderState
        {
            public int CycleIndex;
            public int? LastArmouredRound;
            public bool PostChargeAttack;
            public bool ChargeOutstanding;
            public int PlannedRound = -1;
            public CombatActionSelection PlannedAction;
            public readonly HashSet<CombatActionSelection> Observed = new HashSet<CombatActionSelection>();
        }

        private readonly Dictionary<string, LeaderState> states =
            new Dictionary<string, LeaderState>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<CombatActionResolution> observedResolutions = new HashSet<CombatActionResolution>();
        private CombatSession owner;

        public void Reset()
        {
            states.Clear();
            observedResolutions.Clear();
            owner = null;
        }

        public bool TryChoose(CombatSession session, CombatantState enemy, out CombatActionSelection action)
        {
            action = null;
            if (session == null || enemy == null || enemy.IsDefeated || !IsLeader(enemy)) return false;
            Bind(session);
            LeaderState state = State(enemy.RuntimeId);
            if (state.PlannedRound == session.RoundNumber)
            {
                action = state.PlannedAction;
                return true;
            }

            PreparedCombatCharge charge = session.PreparedCharges.FirstOrDefault(value =>
                Same(value.ActorRuntimeId, enemy.RuntimeId));
            if (charge != null)
            {
                state.ChargeOutstanding = true;
                action = new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                    charge.TargetRuntimeIds, charge.Technique, isChargeRelease: true);
            }
            else
            {
                // Also detect cancellation outside ResolveAction, such as CancelPendingAction.
                if (state.ChargeOutstanding)
                {
                    state.ChargeOutstanding = false;
                    state.PostChargeAttack = true;
                }
                if (state.PostChargeAttack || enemy.IsTechniqueBlocked)
                    action = Basic(session, enemy);
                else
                    action = ChooseTechnique(session, enemy, state) ?? Basic(session, enemy);
            }
            state.PlannedRound = session.RoundNumber;
            state.PlannedAction = action;
            return true;
        }

        public void Observe(CombatSession session, CombatActionSelection action, CombatActionResolution resolution)
        {
            if (session == null || resolution == null) return;
            Bind(session);
            if (!observedResolutions.Add(resolution)) return;
            // A player's hit can cancel a different actor's charge.
            foreach (CombatEvent combatEvent in resolution.Events)
            {
                if (combatEvent.Kind != CombatEventKind.ChargeReleased &&
                    combatEvent.Kind != CombatEventKind.ChargeCancelled) continue;
                CombatantState leader = session.FindCombatant(combatEvent.ActorRuntimeId);
                if (leader?.EnemyDefinition?.AiProfile != EnemyAiProfile.Vepar) continue;
                LeaderState ended = State(leader.RuntimeId);
                ended.ChargeOutstanding = false;
                ended.PostChargeAttack = true;
            }
            if (action == null) return;
            CombatantState enemy = session.FindCombatant(action.ActorRuntimeId);
            if (enemy == null || !IsLeader(enemy)) return;
            LeaderState state = State(enemy.RuntimeId);
            if (!state.Observed.Add(action)) return;

            if (action.Command == CombatCommandType.Attack)
            {
                bool attempted = resolution.Events.Any(value => value.Kind == CombatEventKind.Action &&
                    Same(value.ActorRuntimeId, enemy.RuntimeId)) &&
                    !resolution.Events.Any(value => value.Kind == CombatEventKind.Failed &&
                        Same(value.ActorRuntimeId, enemy.RuntimeId));
                if (attempted) state.PostChargeAttack = false;
                return;
            }
            if (action.Command != CombatCommandType.Technique || action.Technique == null || action.IsChargeRelease) return;
            string id = action.Technique.TechniqueId;
            bool prepared = resolution.Events.Any(value => value.Kind == CombatEventKind.ChargePrepared &&
                Same(value.ActorRuntimeId, enemy.RuntimeId) && Same(value.Detail, id));
            bool paid = prepared || Same(resolution.ExecutedTechniqueId, id);
            if (!paid) return;
            if (Same(id, "marbas.armoured_form")) state.LastArmouredRound = session.RoundNumber;
            if (prepared) state.ChargeOutstanding = true;
            string[] cycle = Cycle(enemy);
            if (Same(id, cycle[state.CycleIndex])) state.CycleIndex = (state.CycleIndex + 1) % cycle.Length;
        }

        private CombatActionSelection ChooseTechnique(CombatSession session, CombatantState enemy, LeaderState state)
        {
            if (enemy.EnemyDefinition.AiProfile == EnemyAiProfile.Marbas)
            {
                TechniqueDefinition heal = Find(enemy, "marbas.forced_mending");
                if (Available(session, enemy, heal) && enemy.Energy >= enemy.GetTechniqueCost(heal))
                {
                    CombatantState wounded = Lowest(Allies(session, enemy).Where(target => !target.IsDefeated &&
                        target.BodyKind == CombatBodyKind.Organic &&
                        (long)target.CurrentHealth * 100 <= (long)target.MaximumHealth * 55 &&
                        session.CanTechniqueAffectTarget(enemy, heal, target)));
                    if (wounded != null) return Technique(enemy, heal, new[] { wounded.RuntimeId });
                }
            }

            string[] cycle = Cycle(enemy);
            for (int skipped = 0; skipped < cycle.Length; skipped++)
            {
                TechniqueDefinition technique = Find(enemy, cycle[state.CycleIndex]);
                CombatantState target = null;
                bool useful = Available(session, enemy, technique);
                if (useful && Same(technique.TechniqueId, "marbas.armoured_form"))
                {
                    int amount = Mathf.RoundToInt(enemy.MaximumHealth * .2f);
                    useful = enemy.BarrierHealth < amount &&
                        (!state.LastArmouredRound.HasValue || session.RoundNumber - state.LastArmouredRound.Value >= 3);
                }
                if (useful && technique.Target == TechniqueTarget.SingleEnemy)
                {
                    bool control = Same(technique.TechniqueId, "marbas.living_binding") ||
                        Same(technique.TechniqueId, "vepar.grasping_seabed");
                    target = SingleTarget(session, enemy, technique, control);
                    useful = target != null;
                }
                if (useful)
                {
                    // An unaffordable but useful goal is retained, never replaced by a cheaper move.
                    if (enemy.Energy < enemy.GetTechniqueCost(technique)) return Basic(session, enemy);
                    IEnumerable<string> ids = technique.Target == TechniqueTarget.Self
                        ? new[] { enemy.RuntimeId }
                        : technique.Target == TechniqueTarget.SingleEnemy
                            ? new[] { target.RuntimeId }
                            : Opponents(session, enemy).Where(value => !value.IsDefeated).Select(value => value.RuntimeId);
                    return Technique(enemy, technique, ids.ToArray());
                }
                state.CycleIndex = (state.CycleIndex + 1) % cycle.Length;
            }
            return null;
        }

        private static bool Available(CombatSession session, CombatantState enemy, TechniqueDefinition technique) =>
            technique != null && session.IsTechniqueAvailable(enemy, technique) &&
            (!technique.OncePerBattle || !enemy.HasUsedTechnique(technique.TechniqueId)) &&
            session.HasTechniqueTargets(enemy, technique);

        private static CombatantState SingleTarget(CombatSession session, CombatantState enemy,
            TechniqueDefinition technique = null, bool control = false)
        {
            IReadOnlyList<CombatantState> opponents = Opponents(session, enemy);
            CombatantState provoked = opponents.FirstOrDefault(value => !value.IsDefeated &&
                Same(value.RuntimeId, enemy.GetProvokedTargetId()));
            if (provoked != null)
                return (!control || !provoked.HasStatus("bound")) &&
                    (technique == null || session.CanTechniqueAffectTarget(enemy, technique, provoked)) ? provoked : null;
            return Lowest(opponents.Where(value => !value.IsDefeated && (!control || !value.HasStatus("bound")) &&
                (technique == null || session.CanTechniqueAffectTarget(enemy, technique, value))));
        }

        private static CombatActionSelection Basic(CombatSession session, CombatantState enemy)
        {
            CombatantState target = SingleTarget(session, enemy);
            return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Attack,
                target != null ? new[] { target.RuntimeId } : null);
        }

        private static CombatActionSelection Technique(CombatantState enemy, TechniqueDefinition technique,
            IReadOnlyList<string> ids) => new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique, ids, technique);

        private static CombatantState Lowest(IEnumerable<CombatantState> candidates) => candidates
            .OrderBy(value => value.CurrentHealth / (double)value.MaximumHealth)
            .ThenBy(value => value.SlotIndex).ThenBy(value => value.RuntimeId, StringComparer.Ordinal).FirstOrDefault();

        private static IReadOnlyList<CombatantState> Allies(CombatSession session, CombatantState actor) =>
            actor.Side == CombatSide.Enemy ? session.Enemies : session.Party;
        private static IReadOnlyList<CombatantState> Opponents(CombatSession session, CombatantState actor) =>
            actor.Side == CombatSide.Enemy ? session.Party : session.Enemies;
        private static TechniqueDefinition Find(CombatantState enemy, string id) =>
            enemy.EnemyDefinition.Techniques.FirstOrDefault(value => value != null && Same(value.TechniqueId, id));
        private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        private static bool IsLeader(CombatantState enemy) => enemy.Side == CombatSide.Enemy &&
            (enemy.EnemyDefinition?.AiProfile == EnemyAiProfile.Marbas || enemy.EnemyDefinition?.AiProfile == EnemyAiProfile.Vepar);
        private static string[] Cycle(CombatantState enemy) =>
            enemy.EnemyDefinition.AiProfile == EnemyAiProfile.Marbas ? MarbasCycle : VeparCycle;

        private LeaderState State(string runtimeId)
        {
            if (!states.TryGetValue(runtimeId, out LeaderState state)) states.Add(runtimeId, state = new LeaderState());
            return state;
        }

        private void Bind(CombatSession session)
        {
            if (ReferenceEquals(owner, session)) return;
            Reset();
            owner = session;
        }
    }
}
