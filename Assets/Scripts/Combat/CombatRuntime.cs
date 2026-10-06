using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Inventory;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public sealed class CombatModifierState
    {
        public CombatModifierState(
            CombatModifierKind kind,
            float value,
            int durationRounds,
            int appliedRound,
            string sourceRuntimeId)
        {
            Kind = kind;
            Value = value;
            RemainingRounds = Mathf.Max(1, durationRounds);
            AppliedRound = appliedRound;
            SourceRuntimeId = sourceRuntimeId ?? string.Empty;
        }

        public CombatModifierKind Kind { get; }
        public float Value { get; private set; }
        public int RemainingRounds { get; private set; }
        public int AppliedRound { get; private set; }
        public string SourceRuntimeId { get; }

        public void Refresh(float value, int durationRounds, int appliedRound)
        {
            if (Mathf.Abs(value) > Mathf.Abs(Value))
            {
                Value = value;
            }
            RemainingRounds = Mathf.Max(RemainingRounds, Mathf.Max(1, durationRounds));
            AppliedRound = appliedRound;
        }

        public bool TickAtRoundEnd(int roundNumber)
        {
            if (roundNumber <= AppliedRound)
            {
                return false;
            }
            RemainingRounds--;
            return RemainingRounds <= 0;
        }
    }

    public sealed class CombatantState
    {
        private readonly List<CombatModifierState> modifiers =
            new List<CombatModifierState>();
        private readonly List<CombatStatusState> statuses =
            new List<CombatStatusState>();
        private readonly HashSet<string> usedTechniqueIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool talismanLethalProtectionAvailable;
        private bool talismanControlProtectionAvailable;
        private bool firstBasicAttackEnergyAvailable;
        private string lastSelectedTechniqueId = string.Empty;
        private int consecutiveTechniqueUses;

        private CombatantState()
        {
        }

        public string RuntimeId { get; private set; }
        public string DefinitionId { get; private set; }
        public string DisplayName { get; private set; }
        public string RoleName { get; private set; }
        public string TalismanId { get; private set; }
        public TalismanDefinition TalismanDefinition { get; private set; }
        public CombatSide Side { get; private set; }
        public int SlotIndex { get; private set; }
        public int Level { get; private set; }
        public CombatantNature Nature { get; private set; }
        public DamageType AffinityType { get; private set; }
        public DamageType BasicAttackType { get; private set; }
        public float BaseCriticalChance { get; private set; }
        public CombatStatBlock BaseStats { get; private set; }
        public int CurrentHealth { get; private set; }
        public int Energy { get; private set; }
        public int MaximumEnergy { get; private set; }
        public bool IsGuarding { get; private set; }
        public bool IsDodging { get; private set; }
        public bool DodgeTriggered { get; private set; }
        public bool UniversalHealUsed { get; set; }
        public bool IntentRevealed { get; set; }
        public CharacterDefinition CharacterDefinition { get; private set; }
        public EnemyDefinition EnemyDefinition { get; private set; }
        public Sprite Portrait { get; private set; }
        public IReadOnlyList<CombatModifierState> Modifiers => modifiers;
        public IReadOnlyList<CombatStatusState> Statuses => statuses;
        public bool IsDefeated => CurrentHealth <= 0;
        public int MaximumHealth => Mathf.Max(1, GetEffectiveStats().maxHealth);
        public int BarrierHealth { get; private set; }
        public int BarrierRemainingRounds { get; private set; }
        public int BarrierAppliedRound { get; private set; }
        public float CriticalChance
        {
            get
            {
                float bonus = TalismanDefinition != null &&
                    TalismanDefinition.EffectKind ==
                    TalismanEffectKind.AccuracyAndCritical
                        ? TalismanDefinition.SecondaryValue
                        : 0f;
                return Mathf.Clamp01(BaseCriticalChance + bonus);
            }
        }

        public static CombatantState CreatePartyMember(
            string runtimeId,
            int slotIndex,
            CharacterDefinition definition,
            int level,
            CombatStatBlock effectiveStats,
            int currentHealth,
            int startingEnergy,
            int maximumEnergy,
            string talismanId,
            TalismanDefinition talismanDefinition = null)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var state = new CombatantState
            {
                RuntimeId = runtimeId,
                DefinitionId = definition.CharacterId,
                DisplayName = definition.DisplayName?.Resolve() ?? definition.CharacterId,
                RoleName = definition.RoleName?.Resolve() ?? definition.Role.ToString(),
                TalismanId = talismanId ?? string.Empty,
                TalismanDefinition = talismanDefinition,
                Side = CombatSide.Party,
                SlotIndex = Mathf.Max(0, slotIndex),
                Level = Mathf.Max(1, level),
                Nature = definition.Nature,
                AffinityType = definition.AffinityType,
                BasicAttackType = definition.BasicAttackType,
                BaseCriticalChance = definition.BaseCriticalChance,
                BaseStats = NormalizeStats(effectiveStats),
                MaximumEnergy = Mathf.Max(1, maximumEnergy),
                CharacterDefinition = definition,
                Portrait = definition.Portrait
            };
            state.CurrentHealth = Mathf.Clamp(
                currentHealth,
                0,
                state.BaseStats.maxHealth);
            int configuredStartingEnergy =
                talismanDefinition != null &&
                talismanDefinition.EffectKind ==
                TalismanEffectKind.StartingEnergy
                    ? Mathf.RoundToInt(talismanDefinition.PrimaryValue)
                    : startingEnergy;
            state.Energy = Mathf.Clamp(
                configuredStartingEnergy,
                0,
                state.MaximumEnergy);
            state.InitializeBattlePassives();
            return state;
        }

        public static CombatantState CreateEnemy(
            string runtimeId,
            string displayName,
            int slotIndex,
            EnemyDefinition definition,
            int startingEnergy,
            int maximumEnergy)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var state = new CombatantState
            {
                RuntimeId = runtimeId,
                DefinitionId = definition.EnemyId,
                DisplayName = displayName,
                RoleName = definition.ArchetypeName?.Resolve() ?? string.Empty,
                TalismanId = string.Empty,
                Side = CombatSide.Enemy,
                SlotIndex = Mathf.Max(0, slotIndex),
                Level = definition.Level,
                Nature = definition.Nature,
                AffinityType = definition.AffinityType,
                BasicAttackType = definition.BasicAttackType,
                BaseCriticalChance = definition.BaseCriticalChance,
                BaseStats = NormalizeStats(definition.Stats),
                MaximumEnergy = Mathf.Max(1, maximumEnergy),
                EnemyDefinition = definition,
                Portrait = definition.Portrait
            };
            state.CurrentHealth = state.BaseStats.maxHealth;
            state.Energy = Mathf.Clamp(startingEnergy, 0, state.MaximumEnergy);
            state.InitializeBattlePassives();
            return state;
        }

        public CombatStatBlock GetEffectiveStats()
        {
            float attackPercent = Mathf.Clamp(
                SumModifier(CombatModifierKind.AttackPercent, false) +
                SumStatusEffect(StatusEffectKind.AttackPercent),
                -0.3f,
                0.3f);
            float defensePercent = Mathf.Clamp(
                SumModifier(CombatModifierKind.DefensePercent, false) +
                SumStatusEffect(StatusEffectKind.DefensePercent),
                -0.3f,
                0.3f);
            float techniquePercent = Mathf.Clamp(
                SumModifier(CombatModifierKind.TechniquePercent, false) +
                SumStatusEffect(StatusEffectKind.TechniquePercent),
                -0.3f,
                0.3f);
            float speedPercent = Mathf.Clamp(
                SumModifier(CombatModifierKind.SpeedPercent, false) +
                SumStatusEffect(StatusEffectKind.SpeedPercent),
                -0.3f,
                0.3f);
            return new CombatStatBlock
            {
                maxHealth = Mathf.Max(1, BaseStats.maxHealth),
                attack = ApplyPercentage(BaseStats.attack, attackPercent),
                defense = ApplyPercentage(BaseStats.defense, defensePercent),
                technique = ApplyPercentage(BaseStats.technique, techniquePercent),
                speed = ApplyPercentage(BaseStats.speed, speedPercent),
                accuracy = Mathf.Max(
                    0,
                    BaseStats.accuracy +
                    Mathf.RoundToInt(
                        SumModifier(CombatModifierKind.AccuracyFlat, false) +
                        SumStatusEffect(StatusEffectKind.AccuracyFlat))),
                evasion = Mathf.Max(
                    0,
                    BaseStats.evasion +
                    Mathf.RoundToInt(
                        SumModifier(CombatModifierKind.EvasionFlat, false) +
                        SumStatusEffect(StatusEffectKind.EvasionFlat)))
            };
        }

        public int BeginAction()
        {
            int energyGained = 0;
            if (IsDodging && !DodgeTriggered)
            {
                energyGained = GainEnergy(5, CombatEnergyGainSource.Dodge);
            }
            IsGuarding = false;
            IsDodging = false;
            DodgeTriggered = false;
            RemoveModifiers(CombatModifierKind.InitiativeShift);
            return energyGained;
        }

        public void EnterGuard()
        {
            IsGuarding = true;
            IsDodging = false;
            DodgeTriggered = false;
        }

        public void EnterDodge()
        {
            IsDodging = true;
            IsGuarding = false;
            DodgeTriggered = false;
        }

        public int TriggerDodgeReward()
        {
            if (!IsDodging || DodgeTriggered)
            {
                return 0;
            }
            DodgeTriggered = true;
            return GainEnergy(20, CombatEnergyGainSource.Dodge);
        }

        public int ApplyDamage(int amount)
        {
            return ApplyIncomingDamage(amount).HealthDamage;
        }

        public CombatDamageResult ApplyIncomingDamage(int amount)
        {
            int remainingDamage = Mathf.Max(0, amount);
            int absorbed = Mathf.Min(BarrierHealth, remainingDamage);
            BarrierHealth -= absorbed;
            remainingDamage -= absorbed;

            int previous = CurrentHealth;
            bool lethalPrevented = false;
            if (remainingDamage >= CurrentHealth &&
                CurrentHealth > 0 &&
                TryConsumeLethalProtection())
            {
                CurrentHealth = 1;
                lethalPrevented = true;
            }
            else
            {
                CurrentHealth = Mathf.Max(0, CurrentHealth - remainingDamage);
            }
            if (CurrentHealth <= 0)
            {
                IsGuarding = false;
                IsDodging = false;
                DodgeTriggered = false;
                RemoveCommonBattleModifiers();
                RemoveStatusesOnKnockout();
                ClearBarrier();
            }
            return new CombatDamageResult(
                previous - CurrentHealth,
                absorbed,
                lethalPrevented);
        }

        public int ApplyNonLethalPeriodicDamage(int amount)
        {
            if (IsDefeated || CurrentHealth <= 1)
            {
                return 0;
            }
            int previous = CurrentHealth;
            CurrentHealth = Mathf.Max(
                1,
                CurrentHealth - Mathf.Max(0, amount));
            return previous - CurrentHealth;
        }

        public int Heal(int amount)
        {
            if (IsDefeated)
            {
                return 0;
            }
            int previous = CurrentHealth;
            CurrentHealth = Mathf.Clamp(
                CurrentHealth + Mathf.Max(0, amount),
                0,
                MaximumHealth);
            return CurrentHealth - previous;
        }

        public int Revive(float healthFraction)
        {
            if (!IsDefeated)
            {
                return 0;
            }
            CurrentHealth = Mathf.Clamp(
                Mathf.CeilToInt(MaximumHealth * Mathf.Clamp01(healthFraction)),
                1,
                MaximumHealth);
            return CurrentHealth;
        }

        public int GainEnergy(
            int amount,
            CombatEnergyGainSource source = CombatEnergyGainSource.Other)
        {
            int adjustedAmount = Mathf.Max(0, amount);
            if ((source == CombatEnergyGainSource.Defend ||
                 source == CombatEnergyGainSource.Dodge) &&
                TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.GuardAndDodgeEnergyPercent)
            {
                adjustedAmount = Mathf.RoundToInt(
                    adjustedAmount *
                    (1f + TalismanDefinition.PrimaryValue));
            }
            int previous = Energy;
            Energy = Mathf.Clamp(
                Energy + adjustedAmount,
                0,
                MaximumEnergy);
            return Energy - previous;
        }

        public int GetBasicAttackEnergyGain()
        {
            if (firstBasicAttackEnergyAvailable)
            {
                firstBasicAttackEnergyAvailable = false;
                return Mathf.Max(
                    0,
                    Mathf.RoundToInt(TalismanDefinition.PrimaryValue));
            }
            return 10;
        }

        public bool SpendEnergy(int amount)
        {
            int cost = Mathf.Max(0, amount);
            if (Energy < cost)
            {
                return false;
            }
            Energy -= cost;
            return true;
        }

        public int GetTechniqueCost(TechniqueDefinition technique)
        {
            if (technique == null)
            {
                return int.MaxValue;
            }
            int discount = Mathf.RoundToInt(
                SumModifier(CombatModifierKind.TechniqueCostReduction, false));
            return Mathf.Max(0, technique.EnergyCost - Mathf.Max(0, discount));
        }

        public void ConsumeTechniqueDiscount()
        {
            RemoveModifiers(CombatModifierKind.TechniqueCostReduction);
        }

        public bool HasStatus(string statusId)
        {
            return FindStatus(statusId) != null;
        }

        public CombatStatusState FindStatus(string statusId)
        {
            if (string.IsNullOrWhiteSpace(statusId))
            {
                return null;
            }
            for (int i = 0; i < statuses.Count; i++)
            {
                CombatStatusState status = statuses[i];
                if (status?.Definition != null &&
                    string.Equals(
                        status.Definition.StatusId,
                        statusId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return status;
                }
            }
            return null;
        }

        public bool AddStatus(
            StatusDefinition definition,
            float strength,
            int durationRounds,
            int appliedRound,
            string sourceRuntimeId)
        {
            if (definition == null || IsDefeated)
            {
                return false;
            }

            CombatStatusState existing = FindStatus(definition.StatusId);
            int duration = durationRounds > 0
                ? durationRounds
                : definition.DefaultDurationRounds;
            if (existing != null)
            {
                return existing.Refresh(
                    strength,
                    duration,
                    appliedRound,
                    sourceRuntimeId);
            }

            statuses.Add(new CombatStatusState(
                definition,
                strength,
                duration,
                appliedRound,
                sourceRuntimeId));
            return true;
        }

        public bool TryConsumeStatus(
            string statusId,
            out CombatStatusState consumed)
        {
            consumed = FindStatus(statusId);
            return consumed != null && statuses.Remove(consumed);
        }

        public bool TryConsumeActionBlockingStatus(
            out CombatStatusState consumed)
        {
            consumed = FindFirstStatusWithEffect(StatusEffectKind.SkipAction);
            return consumed != null && statuses.Remove(consumed);
        }

        public bool TryNegateControlStatus()
        {
            CombatStatusState clarity = FindFirstStatusWithEffect(
                StatusEffectKind.NegateNextControl);
            if (clarity != null)
            {
                statuses.Remove(clarity);
                return true;
            }
            if (talismanControlProtectionAvailable)
            {
                talismanControlProtectionAvailable = false;
                return true;
            }
            return false;
        }

        public bool TryNegateInitiativeDelay()
        {
            if (HasStatusEffect(StatusEffectKind.DelayImmunity))
            {
                return true;
            }

            CombatStatusState protection = FindFirstStatusWithEffect(
                StatusEffectKind.NegateNextControl);
            if (protection == null)
            {
                return false;
            }
            statuses.Remove(protection);
            return true;
        }

        public int RemoveStatuses(
            StatusDispelGroup group,
            bool removeAll)
        {
            int removed = 0;
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                StatusDefinition definition = statuses[i].Definition;
                if (definition == null || definition.DispelGroup != group)
                {
                    continue;
                }
                statuses.RemoveAt(i);
                removed++;
                if (!removeAll)
                {
                    break;
                }
            }
            return removed;
        }

        public int RemovePositiveStatuses(bool removeAll)
        {
            int removed = 0;
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                StatusDefinition definition = statuses[i].Definition;
                if (definition == null ||
                    definition.Category != StatusCategory.Positive)
                {
                    continue;
                }
                statuses.RemoveAt(i);
                removed++;
                if (!removeAll)
                {
                    break;
                }
            }
            return removed;
        }

        public bool HasStatusEffect(StatusEffectKind effectKind)
        {
            return FindFirstStatusWithEffect(effectKind) != null;
        }

        public float GetStatusEffectTotal(StatusEffectKind effectKind)
        {
            return SumStatusEffect(effectKind);
        }

        public bool TryGetStatusEffectSource(
            StatusEffectKind effectKind,
            out string sourceRuntimeId,
            out float value)
        {
            for (int i = 0; i < statuses.Count; i++)
            {
                CombatStatusState status = statuses[i];
                if (status != null && status.HasEffect(effectKind))
                {
                    sourceRuntimeId = status.SourceRuntimeId;
                    value = status.GetEffectValue(effectKind);
                    return true;
                }
            }
            sourceRuntimeId = string.Empty;
            value = 0f;
            return false;
        }

        public float GetStatusResistance()
        {
            float baseResistance = EnemyDefinition != null
                ? EnemyDefinition.StatusResistance
                : 0f;
            return Mathf.Clamp01(
                baseResistance +
                SumStatusEffect(StatusEffectKind.StatusResistance));
        }

        public bool IsTechniqueBlocked =>
            HasStatusEffect(StatusEffectKind.PreventTechniques);

        public bool IsDodgeOrEscapeBlocked =>
            HasStatusEffect(StatusEffectKind.PreventDodgeAndEscape);

        public bool PreventsAreaCritical =>
            HasStatusEffect(StatusEffectKind.PreventAreaCritical);

        public float GetHealingDoneMultiplier()
        {
            float talismanBonus = TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.HealingDonePercent
                    ? TalismanDefinition.PrimaryValue
                    : 0f;
            return Mathf.Max(
                0f,
                1f + talismanBonus +
                SumStatusEffect(StatusEffectKind.HealingDonePercent));
        }

        public float GetHealingReceivedMultiplier()
        {
            float talismanBonus = TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.HealingReceivedPercent
                    ? TalismanDefinition.PrimaryValue
                    : 0f;
            return Mathf.Max(
                0f,
                1f + talismanBonus +
                SumStatusEffect(StatusEffectKind.HealingReceivedPercent));
        }

        public float GetDamageTypeResistanceMultiplier(DamageType damageType)
        {
            if (TalismanDefinition == null ||
                TalismanDefinition.EffectKind !=
                TalismanEffectKind.DamageResistance ||
                TalismanDefinition.AffectedDamageType != damageType)
            {
                return 1f;
            }
            return Mathf.Clamp01(1f - TalismanDefinition.PrimaryValue);
        }

        public float GetConditionalDamageMultiplier(
            CombatantState target)
        {
            if (TalismanDefinition == null ||
                TalismanDefinition.EffectKind !=
                TalismanEffectKind.ConditionalDamagePercent ||
                target == null)
            {
                return 1f;
            }

            bool conditionMet = string.Equals(
                TalismanDefinition.ConditionId,
                "marked_or_exposed_or_fractured",
                StringComparison.OrdinalIgnoreCase) &&
                (target.HasStatus("abyssal_mark") ||
                 target.HasStatus("exposed") ||
                 target.HasStatus("fracture"));
            return conditionMet
                ? Mathf.Max(0f, 1f + TalismanDefinition.PrimaryValue)
                : 1f;
        }

        public void ApplyBarrier(
            int amount,
            int durationRounds,
            int appliedRound)
        {
            int barrier = Mathf.Max(0, amount);
            if (barrier <= BarrierHealth)
            {
                return;
            }
            BarrierHealth = barrier;
            BarrierRemainingRounds = Mathf.Max(1, durationRounds);
            BarrierAppliedRound = appliedRound;
        }

        public bool TickBarrierAtRoundEnd(int roundNumber)
        {
            if (BarrierHealth <= 0 || roundNumber <= BarrierAppliedRound)
            {
                return false;
            }
            BarrierRemainingRounds--;
            if (BarrierRemainingRounds > 0)
            {
                return false;
            }
            ClearBarrier();
            return true;
        }

        public void TickStatusesAtRoundEnd(
            int roundNumber,
            List<CombatStatusState> expired)
        {
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                CombatStatusState status = statuses[i];
                if (status.TickAtRoundEnd(roundNumber))
                {
                    statuses.RemoveAt(i);
                    expired?.Add(status);
                }
            }
        }

        public bool HasUsedTechnique(string techniqueId)
        {
            return !string.IsNullOrWhiteSpace(techniqueId) &&
                usedTechniqueIds.Contains(techniqueId);
        }

        public void MarkTechniqueUsed(string techniqueId)
        {
            if (!string.IsNullOrWhiteSpace(techniqueId))
            {
                usedTechniqueIds.Add(techniqueId);
            }
        }

        public bool CanSelectTechnique(TechniqueDefinition technique)
        {
            return technique != null &&
                (!string.Equals(
                     lastSelectedTechniqueId,
                     technique.TechniqueId,
                     StringComparison.OrdinalIgnoreCase) ||
                 consecutiveTechniqueUses < 2);
        }

        public void RecordTechniqueSelection(TechniqueDefinition technique)
        {
            string techniqueId = technique?.TechniqueId ?? string.Empty;
            if (string.Equals(
                    lastSelectedTechniqueId,
                    techniqueId,
                    StringComparison.OrdinalIgnoreCase))
            {
                consecutiveTechniqueUses++;
            }
            else
            {
                lastSelectedTechniqueId = techniqueId;
                consecutiveTechniqueUses = 1;
            }
        }

        public void RecordBasicAttackSelection()
        {
            lastSelectedTechniqueId = string.Empty;
            consecutiveTechniqueUses = 0;
        }

        public void AddModifier(
            CombatModifierKind kind,
            float value,
            int durationRounds,
            int appliedRound,
            string sourceRuntimeId)
        {
            CombatModifierState existing = FindModifier(kind, sourceRuntimeId);
            if (existing != null)
            {
                existing.Refresh(value, durationRounds, appliedRound);
                return;
            }
            modifiers.Add(new CombatModifierState(
                kind,
                value,
                durationRounds,
                appliedRound,
                sourceRuntimeId));
        }

        public bool HasModifier(CombatModifierKind kind)
        {
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryConsumeModifier(CombatModifierKind kind)
        {
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].Kind == kind)
                {
                    modifiers.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public int RemoveCommonNegativeModifiers()
        {
            return modifiers.RemoveAll(modifier =>
                modifier.Kind == CombatModifierKind.AttackPercent && modifier.Value < 0f ||
                modifier.Kind == CombatModifierKind.DefensePercent && modifier.Value < 0f ||
                modifier.Kind == CombatModifierKind.TechniquePercent && modifier.Value < 0f ||
                modifier.Kind == CombatModifierKind.SpeedPercent && modifier.Value < 0f ||
                modifier.Kind == CombatModifierKind.DamageTakenPercent && modifier.Value > 0f ||
                modifier.Kind == CombatModifierKind.Provoke);
        }

        public void TickModifiersAtRoundEnd(int roundNumber)
        {
            for (int i = modifiers.Count - 1; i >= 0; i--)
            {
                if (modifiers[i].TickAtRoundEnd(roundNumber))
                {
                    modifiers.RemoveAt(i);
                }
            }
        }

        public float GetDamageTakenMultiplier()
        {
            return Mathf.Max(
                0.1f,
                1f +
                SumModifier(CombatModifierKind.DamageTakenPercent, false) +
                SumStatusEffect(StatusEffectKind.DamageTakenPercent));
        }

        public float GetPeriodicHealFraction()
        {
            return Mathf.Max(
                0f,
                SumModifier(CombatModifierKind.PeriodicHealPercent, false) +
                Mathf.Max(
                    0f,
                    SumStatusEffect(StatusEffectKind.PeriodicHealthPercent)));
        }

        public float GetPeriodicDamageFraction()
        {
            return Mathf.Max(
                0f,
                -SumStatusEffect(StatusEffectKind.PeriodicHealthPercent));
        }

        public int GetInitiativeShift()
        {
            float shift =
                SumModifier(CombatModifierKind.InitiativeShift, false) +
                SumStatusEffect(StatusEffectKind.InitiativeShift);
            if (shift < 0f &&
                HasStatusEffect(StatusEffectKind.DelayImmunity))
            {
                shift = 0f;
            }
            return Mathf.RoundToInt(shift);
        }

        public string GetProvokedTargetId()
        {
            CombatStatusState provoke = FindFirstStatusWithEffect(
                StatusEffectKind.Provoke);
            if (provoke != null)
            {
                return provoke.SourceRuntimeId;
            }
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].Kind == CombatModifierKind.Provoke)
                {
                    return modifiers[i].SourceRuntimeId;
                }
            }
            return string.Empty;
        }

        public void SetHealthAfterBattle(int health)
        {
            CurrentHealth = Mathf.Clamp(health, 0, MaximumHealth);
        }

        public void FullyRecoverAfterBattle()
        {
            CurrentHealth = MaximumHealth;
            statuses.Clear();
            ClearBarrier();
        }

        private CombatModifierState FindModifier(
            CombatModifierKind kind,
            string sourceRuntimeId)
        {
            for (int i = 0; i < modifiers.Count; i++)
            {
                CombatModifierState modifier = modifiers[i];
                if (modifier.Kind == kind &&
                    (kind != CombatModifierKind.Provoke ||
                     string.Equals(
                         modifier.SourceRuntimeId,
                         sourceRuntimeId,
                         StringComparison.OrdinalIgnoreCase)))
                {
                    return modifier;
                }
            }
            return null;
        }

        private float SumModifier(CombatModifierKind kind, bool clampPercentage)
        {
            float total = 0f;
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].Kind == kind)
                {
                    total += modifiers[i].Value;
                }
            }
            return clampPercentage ? Mathf.Clamp(total, -0.3f, 0.3f) : total;
        }

        private void RemoveModifiers(CombatModifierKind kind)
        {
            modifiers.RemoveAll(modifier => modifier.Kind == kind);
        }

        private void RemoveCommonBattleModifiers()
        {
            modifiers.RemoveAll(modifier =>
                modifier.Kind != CombatModifierKind.AbyssalMark &&
                modifier.Kind != CombatModifierKind.NextAttackInfallible);
        }

        private float SumStatusEffect(StatusEffectKind effectKind)
        {
            float total = 0f;
            for (int i = 0; i < statuses.Count; i++)
            {
                total += statuses[i]?.GetEffectValue(effectKind) ?? 0f;
            }
            return total;
        }

        private CombatStatusState FindFirstStatusWithEffect(
            StatusEffectKind effectKind)
        {
            for (int i = 0; i < statuses.Count; i++)
            {
                CombatStatusState status = statuses[i];
                if (status != null && status.HasEffect(effectKind))
                {
                    return status;
                }
            }
            return null;
        }

        private bool TryConsumeLethalProtection()
        {
            CombatStatusState protection = FindFirstStatusWithEffect(
                StatusEffectKind.SurviveLethalHit);
            if (protection != null)
            {
                statuses.Remove(protection);
                return true;
            }
            if (talismanLethalProtectionAvailable)
            {
                talismanLethalProtectionAvailable = false;
                return true;
            }
            return false;
        }

        private void RemoveStatusesOnKnockout()
        {
            statuses.RemoveAll(status =>
                status?.Definition == null ||
                status.Definition.DispelGroup ==
                StatusDispelGroup.Common ||
                status.Definition.DispelGroup ==
                StatusDispelGroup.Control);
        }

        private void ClearBarrier()
        {
            BarrierHealth = 0;
            BarrierRemainingRounds = 0;
            BarrierAppliedRound = 0;
        }

        private void InitializeBattlePassives()
        {
            talismanLethalProtectionAvailable =
                TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.SurviveFirstLethalHit;
            talismanControlProtectionAvailable =
                TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.NegateFirstControl;
            firstBasicAttackEnergyAvailable =
                TalismanDefinition != null &&
                TalismanDefinition.EffectKind ==
                TalismanEffectKind.FirstBasicAttackEnergy;
        }

        private static CombatStatBlock NormalizeStats(CombatStatBlock stats)
        {
            stats.maxHealth = Mathf.Max(1, stats.maxHealth);
            stats.attack = Mathf.Max(0, stats.attack);
            stats.defense = Mathf.Max(0, stats.defense);
            stats.technique = Mathf.Max(0, stats.technique);
            stats.speed = Mathf.Max(0, stats.speed);
            stats.accuracy = Mathf.Max(0, stats.accuracy);
            stats.evasion = Mathf.Max(0, stats.evasion);
            return stats;
        }

        private static int ApplyPercentage(int value, float percentage)
        {
            return Mathf.Max(0, Mathf.RoundToInt(value * (1f + percentage)));
        }
    }

    public sealed class CombatActionSelection
    {
        public CombatActionSelection(
            string actorRuntimeId,
            CombatCommandType command,
            IReadOnlyList<string> targetRuntimeIds = null,
            TechniqueDefinition technique = null,
            ConsumableItemDefinition item = null,
            bool isChargeRelease = false)
        {
            ActorRuntimeId = actorRuntimeId ?? string.Empty;
            Command = command;
            TargetRuntimeIds = targetRuntimeIds != null
                ? new List<string>(targetRuntimeIds)
                : new List<string>();
            Technique = technique;
            Item = item;
            IsChargeRelease = isChargeRelease;
        }

        public string ActorRuntimeId { get; }
        public CombatCommandType Command { get; }
        public IReadOnlyList<string> TargetRuntimeIds { get; }
        public TechniqueDefinition Technique { get; }
        public ConsumableItemDefinition Item { get; }
        public bool IsChargeRelease { get; }
        public int Initiative { get; internal set; }
        public int NaturalSpeed { get; internal set; }

        public int Priority
        {
            get
            {
                switch (Command)
                {
                    case CombatCommandType.Escape:
                        return 100;
                    case CombatCommandType.Defend:
                        return 40;
                    case CombatCommandType.Dodge:
                        return 30;
                    case CombatCommandType.Item:
                        return 20;
                    case CombatCommandType.Heal:
                        return 15;
                    case CombatCommandType.Technique:
                        return Technique != null ? Technique.InitiativePriority : 0;
                    default:
                        return 0;
                }
            }
        }
    }

    public sealed class CombatEvent
    {
        public CombatEvent(
            CombatEventKind kind,
            string actorRuntimeId,
            string targetRuntimeId,
            int amount,
            string detail,
            bool critical = false,
            DamageType damageType = DamageType.Neutral)
        {
            Kind = kind;
            ActorRuntimeId = actorRuntimeId ?? string.Empty;
            TargetRuntimeId = targetRuntimeId ?? string.Empty;
            Amount = amount;
            Detail = detail ?? string.Empty;
            Critical = critical;
            DamageType = damageType;
        }

        public CombatEventKind Kind { get; }
        public string ActorRuntimeId { get; }
        public string TargetRuntimeId { get; }
        public int Amount { get; }
        public string Detail { get; }
        public bool Critical { get; }
        public DamageType DamageType { get; }
    }

    public sealed class CombatActionResolution
    {
        public List<CombatEvent> Events { get; } = new List<CombatEvent>();
        public string ExecutedTechniqueId { get; internal set; }
        public bool ConsumeItem { get; set; }
        public CombatOutcome Outcome { get; set; }
    }

    public sealed class PreparedCombatCharge
    {
        public string ActorRuntimeId { get; }
        public string TargetRuntimeId => TargetRuntimeIds[0];
        public IReadOnlyList<string> TargetRuntimeIds { get; }
        public TechniqueDefinition Technique { get; }
        public int ReleaseRound { get; }

        internal PreparedCombatCharge(string actor, IEnumerable<string> targets, TechniqueDefinition technique, int releaseRound)
        {
            ActorRuntimeId = actor;
            TargetRuntimeIds = Array.AsReadOnly(targets.ToArray());
            Technique = technique;
            ReleaseRound = releaseRound;
        }
    }

    public sealed class CombatSession
    {
        private readonly CombatBalanceProfile balance;
        private readonly CombatContentCatalog content;
        private readonly System.Random random;
        private readonly Func<TechniqueDefinition, bool>
            techniqueAvailability;
        private readonly List<CombatantState> party = new List<CombatantState>();
        private readonly List<CombatantState> enemies = new List<CombatantState>();
        private readonly List<CombatActionSelection> playerActions =
            new List<CombatActionSelection>();
        private readonly List<CombatActionSelection> timeline =
            new List<CombatActionSelection>();
        private int resolvingTimelineIndex = -1;
        private readonly List<PreparedCombatCharge> preparedCharges = new List<PreparedCombatCharge>();
        public IReadOnlyList<PreparedCombatCharge> PreparedCharges => preparedCharges.AsReadOnly();

        public CombatSession(
            CombatBalanceProfile balanceProfile,
            int deterministicSeed,
            CombatContentCatalog contentCatalog = null,
            Func<TechniqueDefinition, bool>
                configuredTechniqueAvailability = null)
        {
            balance = balanceProfile != null
                ? balanceProfile
                : throw new ArgumentNullException(nameof(balanceProfile));
            content = contentCatalog;
            random = new System.Random(deterministicSeed);
            techniqueAvailability = configuredTechniqueAvailability;
        }

        public EncounterDefinition Encounter { get; private set; }
        public IReadOnlyList<CombatantState> Party => party;
        public IReadOnlyList<CombatantState> Enemies => enemies;
        public IReadOnlyList<CombatActionSelection> PlayerActions => playerActions;
        private readonly List<CombatActionSelection> enemyActions = new List<CombatActionSelection>();
        public IReadOnlyList<CombatActionSelection> EnemyActions => enemyActions;
        public IReadOnlyList<CombatActionSelection> Timeline => timeline;
        public CombatPhase Phase { get; private set; } = CombatPhase.Inactive;
        public CombatOutcome Outcome { get; private set; }
        public int RoundNumber { get; private set; }
        public bool BagCommittedThisRound { get; private set; }

        public int BronzeReward
        {
            get
            {
                int reward = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    reward += enemies[i].EnemyDefinition?.BronzeReward ?? 0;
                }
                return reward;
            }
        }

        public int BaseExperienceReward
        {
            get
            {
                int reward = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    reward += enemies[i].EnemyDefinition?.ExperienceReward ?? 0;
                }
                return reward;
            }
        }

        public int AverageEnemyLevel
        {
            get
            {
                if (enemies.Count == 0)
                {
                    return 1;
                }
                int total = 0;
                for (int i = 0; i < enemies.Count; i++)
                {
                    total += enemies[i].Level;
                }
                return Mathf.Max(1, Mathf.RoundToInt(total / (float)enemies.Count));
            }
        }

        public void Start(
            EncounterDefinition encounter,
            IReadOnlyList<CombatantState> partyCombatants,
            IReadOnlyList<CombatantState> enemyCombatants)
        {
            if (encounter == null)
            {
                throw new ArgumentNullException(nameof(encounter));
            }
            if (!encounter.IsValid(out string error))
            {
                throw new ArgumentException(error, nameof(encounter));
            }
            if (partyCombatants == null ||
                partyCombatants.Count == 0 ||
                partyCombatants.Count > balance.MaximumCombatantsPerSide)
            {
                throw new ArgumentException("Party formation is invalid.", nameof(partyCombatants));
            }
            if (enemyCombatants == null ||
                enemyCombatants.Count == 0 ||
                enemyCombatants.Count > balance.MaximumCombatantsPerSide)
            {
                throw new ArgumentException("Enemy formation is invalid.", nameof(enemyCombatants));
            }

            Encounter = encounter;
            party.Clear();
            enemies.Clear();
            party.AddRange(partyCombatants);
            enemies.AddRange(enemyCombatants);
            playerActions.Clear();
            preparedCharges.Clear();
            timeline.Clear();
            resolvingTimelineIndex = -1;
            Outcome = CombatOutcome.None;
            RoundNumber = 1;
            BagCommittedThisRound = false;
            Phase = CombatPhase.PlayerSelection;
            PlanEnemyActions();
        }

        // Freeze AI choices before player input; undo never rerolls targets or advances AI cycles.
        private void PlanEnemyActions()
        {
            enemyActions.Clear();
            for (int i = 0; i < enemies.Count; i++)
                if (!enemies[i].IsDefeated) enemyActions.Add(BuildEnemyAction(enemies[i]));
        }

        public CombatantState FindCombatant(string runtimeId)
        {
            for (int i = 0; i < party.Count; i++)
            {
                if (string.Equals(
                    party[i].RuntimeId,
                    runtimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return party[i];
                }
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                if (string.Equals(
                    enemies[i].RuntimeId,
                    runtimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return enemies[i];
                }
            }
            return null;
        }

        public CombatantState GetNextUnplannedPartyCombatant()
        {
            for (int i = 0; i < party.Count; i++)
            {
                CombatantState combatant = party[i];
                if (!combatant.IsDefeated && !HasPlayerAction(combatant.RuntimeId))
                {
                    return combatant;
                }
            }
            return null;
        }

        public bool TryQueuePlayerAction(
            CombatActionSelection action,
            out string validationError)
        {
            validationError = string.Empty;
            if (Phase != CombatPhase.PlayerSelection || action == null)
            {
                validationError = "selection_closed";
                return false;
            }

            CombatantState actor = FindCombatant(action.ActorRuntimeId);
            CombatantState expectedActor = GetNextUnplannedPartyCombatant();
            if (actor == null ||
                actor.Side != CombatSide.Party ||
                actor.IsDefeated ||
                expectedActor != actor)
            {
                validationError = "invalid_actor";
                return false;
            }
            if (!ValidateAction(actor, action, out validationError))
            {
                return false;
            }

            playerActions.Add(action);
            if (action.Command == CombatCommandType.Item)
            {
                BagCommittedThisRound = true;
            }
            return true;
        }

        public bool TryQueueRememberedPlayerAction(
            CombatActionSelection previousAction,
            out CombatActionSelection queuedAction)
        {
            queuedAction = null;
            CombatantState actor = GetNextUnplannedPartyCombatant();
            if (Phase != CombatPhase.PlayerSelection ||
                previousAction == null ||
                actor == null ||
                !string.Equals(
                    actor.RuntimeId,
                    previousAction.ActorRuntimeId,
                    StringComparison.OrdinalIgnoreCase) ||
                !CanRemember(previousAction.Command))
            {
                return false;
            }

            CombatActionSelection exactCopy = CopyAction(previousAction);
            if (TryQueuePlayerAction(exactCopy, out _))
            {
                queuedAction = exactCopy;
                return true;
            }

            switch (previousAction.Command)
            {
                case CombatCommandType.Attack:
                    return TryQueueRememberedTarget(
                        previousAction,
                        actor.Side == CombatSide.Party ? enemies : party,
                        out queuedAction);
                case CombatCommandType.Heal:
                    return TryQueueRememberedTarget(
                        previousAction,
                        actor.Side == CombatSide.Party ? party : enemies,
                        out queuedAction);
                case CombatCommandType.Technique:
                    return TryQueueRememberedTechniqueTarget(
                        actor,
                        previousAction,
                        out queuedAction);
                default:
                    return false;
            }
        }

        private bool TryQueueRememberedTechniqueTarget(
            CombatantState actor,
            CombatActionSelection previousAction,
            out CombatActionSelection queuedAction)
        {
            queuedAction = null;
            if (previousAction.Technique == null)
            {
                return false;
            }

            switch (previousAction.Technique.Target)
            {
                case TechniqueTarget.SingleAlly:
                    return TryQueueRememberedTarget(
                        previousAction,
                        actor.Side == CombatSide.Party ? party : enemies,
                        out queuedAction);
                case TechniqueTarget.SingleEnemy:
                    return TryQueueRememberedTarget(
                        previousAction,
                        actor.Side == CombatSide.Party ? enemies : party,
                        out queuedAction);
                case TechniqueTarget.AnyCombatant:
                    if (TryQueueRememberedTarget(
                            previousAction,
                            party,
                            out queuedAction))
                    {
                        return true;
                    }
                    return TryQueueRememberedTarget(
                        previousAction,
                        enemies,
                        out queuedAction);
                default:
                    return false;
            }
        }

        private bool TryQueueRememberedTarget(
            CombatActionSelection previousAction,
            IReadOnlyList<CombatantState> candidates,
            out CombatActionSelection queuedAction)
        {
            queuedAction = null;
            string previousTarget = previousAction.TargetRuntimeIds.Count > 0
                ? previousAction.TargetRuntimeIds[0]
                : string.Empty;
            for (int i = 0; candidates != null && i < candidates.Count; i++)
            {
                CombatantState target = candidates[i];
                if (target == null || string.Equals(
                        target.RuntimeId,
                        previousTarget,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var candidate = new CombatActionSelection(
                    previousAction.ActorRuntimeId,
                    previousAction.Command,
                    new[] { target.RuntimeId },
                    previousAction.Technique,
                    previousAction.Item);
                if (TryQueuePlayerAction(candidate, out _))
                {
                    queuedAction = candidate;
                    return true;
                }
            }
            return false;
        }

        private static CombatActionSelection CopyAction(
            CombatActionSelection source)
        {
            return new CombatActionSelection(
                source.ActorRuntimeId,
                source.Command,
                source.TargetRuntimeIds,
                source.Technique,
                source.Item);
        }

        private static bool CanRemember(CombatCommandType command)
        {
            return command == CombatCommandType.Attack ||
                command == CombatCommandType.Technique ||
                command == CombatCommandType.Heal ||
                command == CombatCommandType.Defend ||
                command == CombatCommandType.Dodge;
        }

        public bool UndoLastPlayerAction()
        {
            if (Phase != CombatPhase.PlayerSelection || playerActions.Count == 0)
            {
                return false;
            }
            CombatActionSelection removed = playerActions[playerActions.Count - 1];
            playerActions.RemoveAt(playerActions.Count - 1);
            if (removed.Command == CombatCommandType.Item)
            {
                BagCommittedThisRound = false;
                for (int i = 0; i < playerActions.Count; i++)
                {
                    BagCommittedThisRound |=
                        playerActions[i].Command == CombatCommandType.Item;
                }
            }
            return true;
        }

        public bool CanConfirmRound()
        {
            return Phase == CombatPhase.RoundPreview &&
                HasCompletePlayerPlan();
        }

        private bool HasCompletePlayerPlan()
        {
            int consciousMembers = 0;
            for (int i = 0; i < party.Count; i++)
            {
                consciousMembers += party[i].IsDefeated ? 0 : 1;
            }
            return consciousMembers > 0 && playerActions.Count == consciousMembers;
        }

        public bool PrepareRound()
        {
            if (Phase != CombatPhase.PlayerSelection ||
                !HasCompletePlayerPlan())
            {
                return false;
            }

            timeline.Clear();
            timeline.AddRange(playerActions);
            timeline.AddRange(enemyActions);

            for (int i = 0; i < timeline.Count; i++)
            {
                CombatantState actor = FindCombatant(timeline[i].ActorRuntimeId);
                CombatStatBlock stats = actor.GetEffectiveStats();
                timeline[i].NaturalSpeed = stats.speed;
                timeline[i].Initiative =
                    stats.speed +
                    timeline[i].Priority +
                    actor.GetInitiativeShift();
            }
            timeline.Sort(CompareActions);
            Phase = CombatPhase.RoundPreview;
            return true;
        }

        public bool ReturnToSelection()
        {
            if (Phase != CombatPhase.RoundPreview)
            {
                return false;
            }

            timeline.Clear();
            Phase = CombatPhase.PlayerSelection;
            return true;
        }

        public void BeginResolution()
        {
            if (Phase == CombatPhase.RoundPreview)
            {
                for (int i = 0; i < enemies.Count; i++) enemies[i].IntentRevealed = false;
                resolvingTimelineIndex = -1;
                Phase = CombatPhase.Resolving;
            }
        }

        public bool CompleteScriptedEncounter()
        {
            if ((Outcome != CombatOutcome.None &&
                 Outcome != CombatOutcome.Defeat) ||
                Phase == CombatPhase.Inactive)
            {
                return false;
            }

            Outcome = CombatOutcome.Scripted;
            Phase = CombatPhase.Scripted;
            return true;
        }

        public void FullyRecoverParty()
        {
            for (int i = 0; i < party.Count; i++)
            {
                party[i]?.FullyRecoverAfterBattle();
            }
        }

        public bool IsTechniqueAvailable(
            CombatantState actor,
            TechniqueDefinition technique)
        {
            return actor != null &&
                technique != null &&
                technique.UnlockLevel <= actor.Level &&
                ActorHasTechnique(actor, technique) &&
                (!technique.RequiresPreparation || actor.Side == CombatSide.Enemy) &&
                (technique.HasDirectDamage ||
                 technique.HasResolvableEffects) &&
                (techniqueAvailability == null ||
                 techniqueAvailability(technique));
        }

        public CombatActionResolution ResolveAction(CombatActionSelection action)
        {
            var resolution = new CombatActionResolution();
            if (Phase != CombatPhase.Resolving || action == null || Outcome != CombatOutcome.None)
            {
                return resolution;
            }

            resolvingTimelineIndex = timeline.IndexOf(action);
            CombatantState actor = FindCombatant(action.ActorRuntimeId);
            if (actor == null || actor.IsDefeated)
            {
                CancelCharge(action.ActorRuntimeId, resolution);
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Failed,
                    action.ActorRuntimeId,
                    string.Empty,
                    0,
                    "actor_unavailable"));
                return resolution;
            }

            if (actor.TryConsumeActionBlockingStatus(
                    out CombatStatusState blockingStatus))
            {
                actor.BeginAction();
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.StatusRemoved,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    0,
                    blockingStatus.Definition.StatusId));
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Failed,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    0,
                    "action_blocked_by_status"));
                GrantControlResistance(actor, resolution);
                CancelCharge(actor.RuntimeId, resolution);
                EvaluateOutcome(resolution);
                resolution.Outcome = Outcome;
                return resolution;
            }

            int stanceEnergy = actor.BeginAction();
            if (stanceEnergy > 0)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Energy,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    stanceEnergy,
                    "dodge_not_triggered"));
            }

            string actionDetail = ResolveActionName(action);
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Action,
                actor.RuntimeId,
                string.Empty,
                0,
                actionDetail));

            switch (action.Command)
            {
                case CombatCommandType.Defend:
                    ResolveDefend(actor, resolution);
                    break;
                case CombatCommandType.Dodge:
                    ResolveDodge(actor, resolution);
                    break;
                case CombatCommandType.Heal:
                    ResolveUniversalHeal(actor, action, resolution);
                    break;
                case CombatCommandType.Item:
                    ResolveItem(actor, action, resolution);
                    break;
                case CombatCommandType.Technique:
                    ResolveTechnique(actor, action, resolution);
                    break;
                case CombatCommandType.Escape:
                    ResolveEscape(actor, resolution);
                    break;
                default:
                    ResolveBasicAttack(actor, action, resolution);
                    break;
            }

            CancelDefeatedCharges(resolution);
            EvaluateOutcome(resolution);
            resolution.Outcome = Outcome;
            return resolution;
        }

        public CombatActionResolution FinishRound()
        {
            var resolution = new CombatActionResolution();
            if (Phase != CombatPhase.Resolving || Outcome != CombatOutcome.None)
            {
                resolution.Outcome = Outcome;
                return resolution;
            }

            ApplyEndRoundEffects(party, resolution);
            ApplyEndRoundEffects(enemies, resolution);
            CancelDefeatedCharges(resolution);
            for (int i = 0; i < party.Count; i++)
            {
                TickCombatantRoundState(party[i], resolution);
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                TickCombatantRoundState(enemies[i], resolution);
            }

            EvaluateOutcome(resolution);
            if (Outcome == CombatOutcome.None)
            {
                RoundNumber++;
                playerActions.Clear();
                timeline.Clear();
                resolvingTimelineIndex = -1;
                BagCommittedThisRound = false;
                Phase = CombatPhase.PlayerSelection;
                PlanEnemyActions();
            }
            resolution.Outcome = Outcome;
            return resolution;
        }

        public int CalculateExperienceReward(int memberLevel)
        {
            float modifier = Mathf.Clamp(
                1f + 0.12f * (AverageEnemyLevel - Mathf.Max(1, memberLevel)),
                0.2f,
                1.5f);
            return Mathf.Max(0, Mathf.RoundToInt(BaseExperienceReward * modifier));
        }

        private bool ValidateAction(
            CombatantState actor,
            CombatActionSelection action,
            out string validationError)
        {
            validationError = string.Empty;
            switch (action.Command)
            {
                case CombatCommandType.Attack:
                    return ValidateLivingTarget(action, CombatSide.Enemy, out validationError);

                case CombatCommandType.Defend:
                case CombatCommandType.Dodge:
                    if (action.Command == CombatCommandType.Dodge &&
                        actor.IsDodgeOrEscapeBlocked)
                    {
                        validationError = "dodge_blocked";
                        return false;
                    }
                    return true;

                case CombatCommandType.Heal:
                    if (actor.CharacterDefinition != null &&
                        actor.CharacterDefinition.Role != CharacterRole.Healer &&
                        actor.UniversalHealUsed)
                    {
                        validationError = "heal_spent";
                        return false;
                    }
                    return ValidateHealingTarget(action, out validationError);

                case CombatCommandType.Item:
                    if (BagCommittedThisRound)
                    {
                        validationError = "bag_committed";
                        return false;
                    }
                    if (action.Item == null ||
                        !action.Item.CanUseIn(ItemUsageContext.Combat))
                    {
                        validationError = "item_unavailable";
                        return false;
                    }
                    return ValidateItemTarget(action, out validationError);

                case CombatCommandType.Technique:
                    if (!IsTechniqueAvailable(actor, action.Technique))
                    {
                        validationError = "technique_unavailable";
                        return false;
                    }
                    if (actor.IsTechniqueBlocked)
                    {
                        validationError = "technique_blocked";
                        return false;
                    }
                    if (action.Technique.OncePerBattle &&
                        actor.HasUsedTechnique(action.Technique.TechniqueId))
                    {
                        validationError = "technique_spent";
                        return false;
                    }
                    if (actor.Energy < actor.GetTechniqueCost(action.Technique))
                    {
                        validationError = "not_enough_energy";
                        return false;
                    }
                    return ValidateTechniqueTarget(actor, action, out validationError);

                case CombatCommandType.Escape:
                    if (Encounter == null || !Encounter.EscapeAllowed)
                    {
                        validationError = "escape_forbidden";
                        return false;
                    }
                    if (actor.IsDodgeOrEscapeBlocked)
                    {
                        validationError = "escape_blocked";
                        return false;
                    }
                    return true;
            }

            validationError = "unsupported_action";
            return false;
        }

        private bool ValidateLivingTarget(
            CombatActionSelection action,
            CombatSide side,
            out string error)
        {
            error = string.Empty;
            if (action.TargetRuntimeIds.Count != 1)
            {
                error = "invalid_target";
                return false;
            }
            CombatantState target = FindCombatant(action.TargetRuntimeIds[0]);
            if (target == null || target.Side != side || target.IsDefeated)
            {
                error = "invalid_target";
                return false;
            }
            return true;
        }

        private bool ValidateHealingTarget(
            CombatActionSelection action,
            out string error)
        {
            error = string.Empty;
            if (action.TargetRuntimeIds.Count != 1)
            {
                error = "invalid_target";
                return false;
            }
            CombatantState target = FindCombatant(action.TargetRuntimeIds[0]);
            if (target == null ||
                target.Side != CombatSide.Party ||
                target.IsDefeated ||
                target.CurrentHealth >= target.MaximumHealth)
            {
                error = "invalid_healing_target";
                return false;
            }
            return true;
        }

        private bool ValidateItemTarget(
            CombatActionSelection action,
            out string error)
        {
            error = string.Empty;
            if (action.Item.Target == ItemTarget.AllPartyMembers)
            {
                return true;
            }
            if (action.TargetRuntimeIds.Count != 1)
            {
                error = "invalid_target";
                return false;
            }
            CombatantState target = FindCombatant(action.TargetRuntimeIds[0]);
            if (target == null || target.Side != CombatSide.Party)
            {
                error = "invalid_target";
                return false;
            }
            bool valid = action.Item.EffectKind == ConsumableEffectKind.ReviveHealthPercent
                ? target.IsDefeated
                : !target.IsDefeated;
            if (!valid)
            {
                error = "invalid_target";
            }
            return valid;
        }

        private bool ValidateTechniqueTarget(
            CombatantState actor,
            CombatActionSelection action,
            out string error)
        {
            error = string.Empty;
            switch (action.Technique.Target)
            {
                case TechniqueTarget.Self:
                    return true;
                case TechniqueTarget.SingleAlly:
                    if (!ValidateLivingTarget(action, actor.Side, out error))
                    {
                        return false;
                    }
                    if (!action.Technique.AllowSelfTarget &&
                        string.Equals(
                            action.TargetRuntimeIds[0],
                            actor.RuntimeId,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        error = "self_target_forbidden";
                        return false;
                    }
                    return true;
                case TechniqueTarget.SingleEnemy:
                    return ValidateLivingTarget(
                        action,
                        Opposite(actor.Side),
                        out error);
                case TechniqueTarget.AnyCombatant:
                    if (action.TargetRuntimeIds.Count != 1 ||
                        FindCombatant(action.TargetRuntimeIds[0]) == null)
                    {
                        error = "invalid_target";
                        return false;
                    }
                    return true;
                case TechniqueTarget.AllAllies:
                case TechniqueTarget.AllEnemies:
                case TechniqueTarget.AllCombatants:
                    return true;
                default:
                    error = "invalid_target";
                    return false;
            }
        }

        private void ResolveDefend(
            CombatantState actor,
            CombatActionResolution resolution)
        {
            actor.EnterGuard();
            int energy = actor.GainEnergy(
                15,
                CombatEnergyGainSource.Defend);
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Guard,
                actor.RuntimeId,
                actor.RuntimeId,
                0,
                "defend"));
            if (energy > 0)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Energy,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    energy,
                    "defend"));
            }
        }

        private static void ResolveDodge(
            CombatantState actor,
            CombatActionResolution resolution)
        {
            actor.EnterDodge();
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Dodge,
                actor.RuntimeId,
                actor.RuntimeId,
                0,
                "dodge_ready"));
        }

        private void ResolveUniversalHeal(
            CombatantState actor,
            CombatActionSelection action,
            CombatActionResolution resolution)
        {
            CombatantState target = ResolveExactTarget(action);
            if (target == null || target.IsDefeated)
            {
                AddFailedEvent(actor, resolution, "heal_target_invalid");
                return;
            }

            bool healer = actor.CharacterDefinition != null &&
                actor.CharacterDefinition.Role == CharacterRole.Healer;
            CombatStatBlock stats = actor.GetEffectiveStats();
            float maximumHealthFraction = healer ? 0.12f : 0.08f;
            float techniqueCoefficient = healer ? 0.70f : 0.30f;
            int amount = Mathf.RoundToInt(
                target.MaximumHealth * maximumHealthFraction +
                stats.technique * techniqueCoefficient);
            amount = CalculateHealingAmount(actor, target, amount);
            int restored = target.Heal(amount);
            if (restored <= 0)
            {
                AddFailedEvent(actor, resolution, "heal_no_effect");
                return;
            }
            if (!healer)
            {
                actor.UniversalHealUsed = true;
            }
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Healing,
                actor.RuntimeId,
                target.RuntimeId,
                restored,
                "universal_heal"));
        }

        private void ResolveBasicAttack(
            CombatantState actor,
            CombatActionSelection action,
            CombatActionResolution resolution)
        {
            CombatantState target = ResolveOffensiveTarget(
                action,
                Opposite(actor.Side));
            if (target == null)
            {
                AddFailedEvent(actor, resolution, "no_compatible_target");
                return;
            }

            bool infallible = actor.TryConsumeModifier(
                CombatModifierKind.NextAttackInfallible);
            ResolveHit(
                actor,
                target,
                CombatScalingStat.Attack,
                actor.BasicAttackType,
                1f,
                100,
                infallible,
                resolution);
            int energy = actor.GainEnergy(
                actor.GetBasicAttackEnergyGain(),
                CombatEnergyGainSource.BasicAttack);
            if (energy > 0)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Energy,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    energy,
                    "basic_attack"));
            }
        }

        private void ResolveTechnique(
            CombatantState actor,
            CombatActionSelection action,
            CombatActionResolution resolution)
        {
            TechniqueDefinition technique = action.Technique;
            var prepared = preparedCharges.Find(charge => charge.ActorRuntimeId == actor.RuntimeId);
            bool releasing = action.IsChargeRelease && prepared != null && prepared.Technique == technique &&
                prepared.ReleaseRound <= RoundNumber;
            if (action.IsChargeRelease && !releasing)
            {
                AddFailedEvent(actor, resolution, "charge_unavailable");
                return;
            }
            if (!IsTechniqueAvailable(actor, technique) || actor.IsTechniqueBlocked || !releasing &&
                technique.OncePerBattle && actor.HasUsedTechnique(technique.TechniqueId))
            {
                if (releasing) CancelCharge(actor.RuntimeId, resolution);
                AddFailedEvent(actor, resolution, actor.IsTechniqueBlocked ? "technique_blocked" : "technique_unavailable");
                return;
            }
            var targets = new List<CombatantState>();
            if (releasing)
            {
                foreach (var id in prepared.TargetRuntimeIds)
                {
                    var fixedTarget = FindCombatant(id);
                    if (fixedTarget != null && !fixedTarget.IsDefeated) targets.Add(fixedTarget);
                }
                if (targets.Count == 0)
                {
                    CancelCharge(actor.RuntimeId, resolution);
                    return;
                }
                preparedCharges.Remove(prepared);
                resolution.Events.Add(new CombatEvent(CombatEventKind.ChargeReleased, actor.RuntimeId,
                    targets[0].RuntimeId, 0, technique.TechniqueId));
            }
            else
            {
                targets = ResolveTechniqueTargets(actor, action);
                // These encounters prioritize identity at execution, not the party's slot order.
                var profile = actor.EnemyDefinition?.AiProfile;
                if (technique.RequiresPreparation && (profile == EnemyAiProfile.CheckpointPole || profile == EnemyAiProfile.OutletPulsator))
                {
                    var preferred = profile == EnemyAiProfile.OutletPulsator
                        ? FindLivingPartyMember("jonah") ?? FindLivingPartyMember("kaelo")
                        : FindLivingPartyMember("kaelo") ?? FindLivingPartyMember("jonah");
                    targets.Clear();
                    if (preferred != null) targets.Add(preferred);
                }
                if (technique.RequiresPreparation)
                    targets.RemoveAll(target => target == null || target.IsDefeated);
                if (technique.RequiresPreparation && (targets.Count == 0 || !IsAreaTarget(technique.Target) && targets.Count != 1))
                {
                    AddFailedEvent(actor, resolution, "invalid_target");
                    return;
                }
                if (profile == EnemyAiProfile.OutletRegulator && !targets.Exists(target => target != null && !target.IsDefeated))
                {
                    AddFailedEvent(actor, resolution, "invalid_target");
                    return;
                }
                if (!actor.SpendEnergy(actor.GetTechniqueCost(technique)))
                {
                    AddFailedEvent(actor, resolution, "not_enough_energy");
                    return;
                }
                actor.ConsumeTechniqueDiscount();
                actor.MarkTechniqueUsed(technique.TechniqueId);
                if (technique.RequiresPreparation)
                {
                    preparedCharges.Add(new PreparedCombatCharge(actor.RuntimeId, targets.Select(target => target.RuntimeId), technique, RoundNumber + 1));
                    resolution.Events.Add(new CombatEvent(CombatEventKind.ChargePrepared, actor.RuntimeId,
                        targets[0].RuntimeId, 0, technique.TechniqueId));
                    return;
                }
            }
            bool hasLivingTarget = targets.Exists(target => target != null && !target.IsDefeated);
            var successfulTargets = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            var conditionalTargets = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            bool infallibleModifier = technique.HasDirectDamage &&
                actor.TryConsumeModifier(CombatModifierKind.NextAttackInfallible);
            bool areaAction = IsAreaTarget(technique.Target);
            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                CombatantState target = targets[targetIndex];
                if (target == null || target.IsDefeated)
                {
                    continue;
                }
                for (int hitIndex = 0; hitIndex < technique.Hits.Count; hitIndex++)
                {
                    TechniqueHitProfile hit = technique.Hits[hitIndex];
                    if (hit == null)
                    {
                        continue;
                    }
                    bool conditionWasActive =
                        !string.IsNullOrWhiteSpace(
                            hit.ConditionalStatusId) &&
                        target.HasStatus(hit.ConditionalStatusId);
                    bool landed = ResolveHit(
                        actor,
                        target,
                        hit.ScalingStat,
                        hit.DamageType,
                        hit.Coefficient,
                        hit.BaseAccuracy,
                        hit.Infallible || infallibleModifier,
                        resolution,
                        hit,
                        areaAction,
                        technique.AllowCritical);
                    if (landed)
                    {
                        successfulTargets.Add(target.RuntimeId);
                        if (conditionWasActive)
                        {
                            conditionalTargets.Add(target.RuntimeId);
                        }
                    }
                }
            }

            for (int i = 0; i < technique.Effects.Count; i++)
            {
                TechniqueEffectProfile effect = technique.Effects[i];
                if (effect != null)
                {
                    ApplyTechniqueEffect(
                        actor,
                        targets,
                        successfulTargets,
                        conditionalTargets,
                        effect,
                        resolution);
                }
            }
            if (hasLivingTarget)
            {
                resolution.ExecutedTechniqueId = technique.TechniqueId;
            }
        }

        private CombatantState FindLivingPartyMember(string definitionId) => party.Find(member =>
            !member.IsDefeated && string.Equals(member.DefinitionId, definitionId, StringComparison.OrdinalIgnoreCase));

        private void CancelCharge(string actorId, CombatActionResolution resolution)
        {
            var charge = preparedCharges.Find(value => value.ActorRuntimeId == actorId);
            if (charge == null) return;
            preparedCharges.Remove(charge);
            resolution.Events.Add(new CombatEvent(CombatEventKind.ChargeCancelled, actorId,
                charge.TargetRuntimeId, 0, charge.Technique.TechniqueId));
        }

        private void CancelDefeatedCharges(CombatActionResolution resolution)
        {
            for (int i = preparedCharges.Count - 1; i >= 0; i--)
                if (FindCombatant(preparedCharges[i].ActorRuntimeId)?.IsDefeated != false)
                    CancelCharge(preparedCharges[i].ActorRuntimeId, resolution);
        }

        private void ApplyTechniqueEffect(
            CombatantState actor,
            IReadOnlyList<CombatantState> actionTargets,
            ISet<string> successfulTargets,
            ISet<string> conditionalTargets,
            TechniqueEffectProfile effect,
            CombatActionResolution resolution)
        {
            List<CombatantState> recipients = ResolveEffectRecipients(
                actor,
                actionTargets,
                effect.Recipient);
            int defeatedRecipients = 0;
            if (effect.EffectKind == TechniqueEffectKind.Revive)
            {
                for (int i = 0; i < recipients.Count; i++)
                {
                    if (recipients[i] != null &&
                        recipients[i].IsDefeated &&
                        (!effect.ExcludeActor || recipients[i] != actor))
                    {
                        defeatedRecipients++;
                    }
                }
            }
            for (int i = 0; i < recipients.Count; i++)
            {
                CombatantState target = recipients[i];
                if (target == null)
                {
                    continue;
                }
                if (effect.ExcludeActor && target == actor)
                {
                    continue;
                }
                if (effect.RequiresSuccessfulHit &&
                    (successfulTargets == null ||
                     !successfulTargets.Contains(target.RuntimeId)))
                {
                    continue;
                }
                if (effect.RequiresConditionalHit &&
                    (conditionalTargets == null ||
                     !conditionalTargets.Contains(target.RuntimeId)))
                {
                    continue;
                }
                switch (effect.EffectKind)
                {
                    case TechniqueEffectKind.Heal:
                        if (!target.IsDefeated)
                        {
                            int healing = Mathf.RoundToInt(
                                target.MaximumHealth * effect.PrimaryValue +
                                actor.GetEffectiveStats().technique *
                                effect.SecondaryValue);
                            healing = CalculateHealingAmount(
                                actor,
                                target,
                                healing);
                            int restored = target.Heal(healing);
                            if (restored > 0)
                            {
                                resolution.Events.Add(new CombatEvent(
                                    CombatEventKind.Healing,
                                    actor.RuntimeId,
                                    target.RuntimeId,
                                    restored,
                                    "technique_heal"));
                            }
                        }
                        break;

                    case TechniqueEffectKind.RestoreEnergy:
                        if (!target.IsDefeated)
                        {
                            int energy = target.GainEnergy(
                                Mathf.RoundToInt(effect.PrimaryValue));
                            if (energy > 0)
                            {
                                resolution.Events.Add(new CombatEvent(
                                    CombatEventKind.Energy,
                                    actor.RuntimeId,
                                    target.RuntimeId,
                                    energy,
                                    "technique_energy"));
                            }
                        }
                        break;

                    case TechniqueEffectKind.ApplyModifier:
                        if (!target.IsDefeated)
                        {
                            target.AddModifier(
                                effect.ModifierKind,
                                effect.PrimaryValue,
                                Mathf.Max(1, effect.DurationRounds),
                                RoundNumber,
                                actor.RuntimeId);
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Modifier,
                                actor.RuntimeId,
                                target.RuntimeId,
                                effect.DurationRounds,
                                effect.ModifierKind.ToString()));
                        }
                        break;

                    case TechniqueEffectKind.RevealIntent:
                        target.IntentRevealed = true;
                        resolution.Events.Add(new CombatEvent(
                            CombatEventKind.Modifier,
                            actor.RuntimeId,
                            target.RuntimeId,
                            0,
                            "intent_revealed"));
                        break;

                    case TechniqueEffectKind.RemoveCommonNegativeModifier:
                        int removed = target.RemoveCommonNegativeModifiers();
                        removed += target.RemoveStatuses(
                            StatusDispelGroup.Common,
                            true);
                        resolution.Events.Add(new CombatEvent(
                            CombatEventKind.StatusRemoved,
                            actor.RuntimeId,
                            target.RuntimeId,
                            removed,
                            "negative_modifiers_removed"));
                        break;

                    case TechniqueEffectKind.Revive:
                        float reviveFraction =
                            defeatedRecipients == 1 &&
                            effect.SecondaryValue > 0f
                                ? effect.SecondaryValue
                                : effect.PrimaryValue;
                        int revived = target.Revive(reviveFraction);
                        if (revived > 0)
                        {
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Healing,
                                actor.RuntimeId,
                                target.RuntimeId,
                                revived,
                                "revive"));
                        }
                        break;

                    case TechniqueEffectKind.ApplyStatus:
                        TryApplyStatus(
                            actor,
                            target,
                            effect.Status,
                            effect.PrimaryValue,
                            effect.DurationRounds,
                            resolution);
                        break;

                    case TechniqueEffectKind.RemoveOneCommonStatus:
                        AddRemovalEvent(
                            actor,
                            target,
                            target.RemoveStatuses(
                                StatusDispelGroup.Common,
                                false),
                            "common_status",
                            resolution);
                        break;

                    case TechniqueEffectKind.RemoveAllCommonStatuses:
                        AddRemovalEvent(
                            actor,
                            target,
                            target.RemoveStatuses(
                                StatusDispelGroup.Common,
                                true),
                            "common_statuses",
                            resolution);
                        break;

                    case TechniqueEffectKind.RemoveOneControlStatus:
                        AddRemovalEvent(
                            actor,
                            target,
                            target.RemoveStatuses(
                                StatusDispelGroup.Control,
                                false),
                            "control_status",
                            resolution);
                        break;

                    case TechniqueEffectKind.RemoveAllControlStatuses:
                        AddRemovalEvent(
                            actor,
                            target,
                            target.RemoveStatuses(
                                StatusDispelGroup.Control,
                                true),
                            "control_statuses",
                            resolution);
                        break;

                    case TechniqueEffectKind.RemoveOnePositiveStatus:
                        AddRemovalEvent(
                            actor,
                            target,
                            target.RemovePositiveStatuses(false),
                            "positive_status",
                            resolution);
                        break;

                    case TechniqueEffectKind.ApplyBarrier:
                        if (!target.IsDefeated)
                        {
                            int barrier = Mathf.RoundToInt(
                                target.MaximumHealth * effect.PrimaryValue +
                                actor.GetEffectiveStats().technique *
                                effect.SecondaryValue);
                            target.ApplyBarrier(
                                barrier,
                                Mathf.Max(1, effect.DurationRounds),
                                RoundNumber);
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Barrier,
                                actor.RuntimeId,
                                target.RuntimeId,
                                barrier,
                                "barrier_applied"));
                        }
                        break;

                    case TechniqueEffectKind.AdjustPendingInitiative:
                        AdjustPendingInitiative(
                            actor,
                            target,
                            Mathf.RoundToInt(effect.PrimaryValue),
                            false,
                            resolution);
                        break;

                    case TechniqueEffectKind.AdjustPendingTechniqueInitiative:
                        AdjustPendingInitiative(
                            actor,
                            target,
                            Mathf.RoundToInt(effect.PrimaryValue),
                            true,
                            resolution);
                        break;

                    case TechniqueEffectKind.ReorderPendingAllies:
                        ReorderPendingAllies(
                            actor,
                            Mathf.RoundToInt(effect.PrimaryValue),
                            resolution);
                        break;
                }
            }
        }

        private void AdjustPendingInitiative(
            CombatantState actor,
            CombatantState target,
            int amount,
            bool techniqueOnly,
            CombatActionResolution resolution)
        {
            if (target == null ||
                target.IsDefeated ||
                amount == 0 ||
                resolvingTimelineIndex < 0)
            {
                return;
            }

            int targetIndex = FindPendingTimelineIndex(target.RuntimeId);
            if (targetIndex < 0)
            {
                return;
            }

            CombatActionSelection pendingAction = timeline[targetIndex];
            if (techniqueOnly &&
                pendingAction.Command != CombatCommandType.Technique)
            {
                return;
            }
            if (amount < 0 && target.TryNegateInitiativeDelay())
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.StatusResisted,
                    actor.RuntimeId,
                    target.RuntimeId,
                    0,
                    "initiative_delay"));
                return;
            }

            pendingAction.Initiative += amount;
            SortPendingTimeline();
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Modifier,
                actor.RuntimeId,
                target.RuntimeId,
                Mathf.Abs(amount),
                amount > 0
                    ? "initiative_advanced"
                    : "initiative_delayed"));
        }

        private void ReorderPendingAllies(
            CombatantState actor,
            int actedAllyEnergy,
            CombatActionResolution resolution)
        {
            if (actor == null || resolvingTimelineIndex < 0)
            {
                return;
            }

            var pendingAllies = new List<CombatActionSelection>();
            for (int i = resolvingTimelineIndex + 1;
                 i < timeline.Count;
                 i++)
            {
                CombatantState pendingActor = FindCombatant(
                    timeline[i].ActorRuntimeId);
                if (pendingActor != null &&
                    !pendingActor.IsDefeated &&
                    pendingActor.Side == actor.Side)
                {
                    pendingAllies.Add(timeline[i]);
                }
            }

            if (pendingAllies.Count > 0)
            {
                timeline.RemoveAll(pendingAllies.Contains);
                timeline.InsertRange(
                    resolvingTimelineIndex + 1,
                    pendingAllies);
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Modifier,
                    actor.RuntimeId,
                    actor.RuntimeId,
                    pendingAllies.Count,
                    "timeline_reordered"));
            }

            if (actedAllyEnergy <= 0)
            {
                return;
            }
            for (int i = 0; i < resolvingTimelineIndex; i++)
            {
                CombatantState actedAlly = FindCombatant(
                    timeline[i].ActorRuntimeId);
                if (actedAlly == null ||
                    actedAlly.IsDefeated ||
                    actedAlly.Side != actor.Side)
                {
                    continue;
                }

                int gained = actedAlly.GainEnergy(actedAllyEnergy);
                if (gained > 0)
                {
                    resolution.Events.Add(new CombatEvent(
                        CombatEventKind.Energy,
                        actor.RuntimeId,
                        actedAlly.RuntimeId,
                        gained,
                        "already_acted_ally"));
                }
            }
        }

        private int FindPendingTimelineIndex(string actorRuntimeId)
        {
            for (int i = resolvingTimelineIndex + 1;
                 i < timeline.Count;
                 i++)
            {
                if (string.Equals(
                    timeline[i].ActorRuntimeId,
                    actorRuntimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private void SortPendingTimeline()
        {
            int firstPending = resolvingTimelineIndex + 1;
            int pendingCount = timeline.Count - firstPending;
            if (firstPending < 0 || pendingCount <= 1)
            {
                return;
            }

            List<CombatActionSelection> pending =
                timeline.GetRange(firstPending, pendingCount);
            pending.Sort(CompareActions);
            timeline.RemoveRange(firstPending, pendingCount);
            timeline.AddRange(pending);
        }

        private void ResolveItem(
            CombatantState actor,
            CombatActionSelection action,
            CombatActionResolution resolution)
        {
            ConsumableItemDefinition item = action.Item;
            if (item == null)
            {
                AddFailedEvent(actor, resolution, "item_unavailable");
                return;
            }

            List<CombatantState> targets = new List<CombatantState>();
            if (item.Target == ItemTarget.AllPartyMembers)
            {
                AddAllCombatants(targets, party, true);
            }
            else
            {
                CombatantState target = ResolveExactTarget(action);
                if (target != null)
                {
                    targets.Add(target);
                }
            }

            bool applied = false;
            for (int i = 0; i < targets.Count; i++)
            {
                CombatantState target = targets[i];
                switch (item.EffectKind)
                {
                    case ConsumableEffectKind.HealHealthPercent:
                        int rawHealing = Mathf.CeilToInt(
                            target.MaximumHealth * item.EffectValue);
                        int healed = target.Heal(
                            CalculateHealingAmount(
                                actor,
                                target,
                                rawHealing));
                        if (healed > 0)
                        {
                            applied = true;
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Healing,
                                actor.RuntimeId,
                                target.RuntimeId,
                                healed,
                                item.ItemId));
                        }
                        break;

                    case ConsumableEffectKind.ReviveHealthPercent:
                        int revived = target.Revive(item.EffectValue);
                        if (revived > 0)
                        {
                            applied = true;
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Healing,
                                actor.RuntimeId,
                                target.RuntimeId,
                                revived,
                                item.ItemId));
                        }
                        break;

                    case ConsumableEffectKind.RestoreEnergy:
                        int energy = target.GainEnergy(
                            Mathf.RoundToInt(item.EffectValue));
                        if (energy > 0)
                        {
                            applied = true;
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Energy,
                                actor.RuntimeId,
                                target.RuntimeId,
                                energy,
                                item.ItemId));
                        }
                        break;

                    case ConsumableEffectKind.RemoveOneCommonStatus:
                        int removed = target.RemoveStatuses(
                            StatusDispelGroup.Common,
                            false);
                        if (removed <= 0)
                        {
                            removed = Mathf.Min(
                                1,
                                target.RemoveCommonNegativeModifiers());
                        }
                        if (removed > 0)
                        {
                            applied = true;
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Item,
                                actor.RuntimeId,
                                target.RuntimeId,
                                removed,
                                item.ItemId));
                        }
                        break;

                    case ConsumableEffectKind.RemoveAllCommonStatuses:
                        int removedAll = target.RemoveStatuses(
                            StatusDispelGroup.Common,
                            true);
                        removedAll += target.RemoveCommonNegativeModifiers();
                        if (removedAll > 0)
                        {
                            applied = true;
                            resolution.Events.Add(new CombatEvent(
                                CombatEventKind.Item,
                                actor.RuntimeId,
                                target.RuntimeId,
                                removedAll,
                                item.ItemId));
                        }
                        break;

                    case ConsumableEffectKind.ApplyStatus:
                        StatusDefinition status = content?.FindStatus(
                            item.StatusId);
                        int eventCount = resolution.Events.Count;
                        TryApplyStatus(
                            actor,
                            target,
                            status,
                            1f,
                            Mathf.RoundToInt(item.EffectValue),
                            resolution);
                        applied |= resolution.Events.Count > eventCount &&
                            resolution.Events[
                                resolution.Events.Count - 1].Kind ==
                            CombatEventKind.StatusApplied;
                        break;
                }
            }

            resolution.ConsumeItem = applied;
            if (!applied)
            {
                AddFailedEvent(actor, resolution, "item_no_effect");
            }
        }

        private void ResolveEscape(
            CombatantState actor,
            CombatActionResolution resolution)
        {
            bool escaped = Encounter != null &&
                Encounter.EscapeAllowed &&
                random.NextDouble() <= Encounter.EscapeChance;
            if (escaped)
            {
                Outcome = CombatOutcome.Escaped;
                Phase = CombatPhase.Escaped;
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Escaped,
                    actor.RuntimeId,
                    string.Empty,
                    0,
                    "escape_success"));
            }
            else
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Failed,
                    actor.RuntimeId,
                    string.Empty,
                    0,
                    "escape_failed"));
            }
        }

        private bool ResolveHit(
            CombatantState actor,
            CombatantState target,
            CombatScalingStat scalingStat,
            DamageType damageType,
            float coefficient,
            int baseAccuracy,
            bool infallible,
            CombatActionResolution resolution,
            TechniqueHitProfile hitProfile = null,
            bool areaAction = false,
            bool allowCritical = true)
        {
            if (target == null || target.IsDefeated)
            {
                return false;
            }

            CombatStatBlock actorStats = actor.GetEffectiveStats();
            CombatStatBlock targetStats = target.GetEffectiveStats();
            bool conditionalStatusActive =
                hitProfile != null &&
                !string.IsNullOrWhiteSpace(
                    hitProfile.ConditionalStatusId) &&
                target.HasStatus(hitProfile.ConditionalStatusId);
            int dodgeBonus = target.IsDodging ? 35 : 0;
            int baselineHitChance = balance.CalculateHitChance(
                baseAccuracy,
                actorStats.accuracy,
                targetStats.evasion,
                0);
            int hitChance = infallible
                ? 100
                : balance.CalculateHitChance(
                    baseAccuracy,
                    actorStats.accuracy,
                    targetStats.evasion,
                    dodgeBonus);
            int hitRoll = random.Next(1, 101);
            if (!infallible && hitRoll > hitChance)
            {
                bool dodgedBecauseOfStance =
                    target.IsDodging &&
                    hitRoll <= baselineHitChance;
                if (dodgedBecauseOfStance)
                {
                    int energy = target.TriggerDodgeReward();
                    resolution.Events.Add(new CombatEvent(
                        CombatEventKind.Dodge,
                        target.RuntimeId,
                        target.RuntimeId,
                        energy,
                        "dodge_triggered"));
                }
                else
                {
                    resolution.Events.Add(new CombatEvent(
                        CombatEventKind.Miss,
                        actor.RuntimeId,
                        target.RuntimeId,
                        0,
                        "miss"));
                }
                return false;
            }

            bool critical = allowCritical && (
                conditionalStatusActive &&
                hitProfile.CriticalWhenConditionalStatus ||
                random.NextDouble() < actor.CriticalChance);
            if (areaAction && target.PreventsAreaCritical)
            {
                critical = false;
            }

            float power = scalingStat == CombatScalingStat.Technique
                ? actorStats.technique
                : actorStats.attack;
            float effectiveCoefficient =
                coefficient *
                actor.GetConditionalDamageMultiplier(target);
            if (conditionalStatusActive)
            {
                effectiveCoefficient *= Mathf.Max(
                    0f,
                    1f + hitProfile.ConditionalDamagePercent);
            }
            float defenseIgnore = hitProfile != null
                ? hitProfile.DefenseIgnorePercent
                : 0f;
            if (conditionalStatusActive)
            {
                defenseIgnore +=
                    hitProfile.ConditionalDefenseIgnorePercent;
            }
            int effectiveDefense = Mathf.RoundToInt(
                targetStats.defense *
                (1f - Mathf.Clamp01(defenseIgnore)));
            float actionMultiplier =
                (target.IsGuarding ? 0.5f : 1f) *
                target.GetDamageTakenMultiplier();
            float variation = Mathf.Lerp(
                balance.DamageVariation.x,
                balance.DamageVariation.y,
                (float)random.NextDouble());
            float typeMultiplier = CalculateTypeMultiplier(
                damageType,
                target.AffinityType) *
                target.GetDamageTypeResistanceMultiplier(damageType);
            int damage;
            if (critical && target.IsGuarding)
            {
                damage = balance.CalculateDamage(
                    power,
                    effectiveCoefficient,
                    effectiveDefense,
                    typeMultiplier,
                    actionMultiplier * 1.15f,
                    false,
                    variation);
            }
            else
            {
                damage = balance.CalculateDamage(
                    power,
                    effectiveCoefficient,
                    effectiveDefense,
                    typeMultiplier,
                    actionMultiplier,
                    critical,
                    variation);
            }

            if (target.TryGetStatusEffectSource(
                    StatusEffectKind.RedirectDamagePercent,
                    out string redirectRuntimeId,
                    out float redirectFraction))
            {
                CombatantState redirectTarget = FindCombatant(
                    redirectRuntimeId);
                if (redirectTarget != null &&
                    redirectTarget != target &&
                    !redirectTarget.IsDefeated)
                {
                    float safeRedirect = Mathf.Clamp01(redirectFraction);
                    int directDamage = Mathf.RoundToInt(
                        damage * (1f - safeRedirect));
                    int redirectedDamage = Mathf.Max(
                        0,
                        damage - directDamage);
                    ApplyDamageEvent(
                        actor,
                        target,
                        directDamage,
                        critical,
                        damageType,
                        "damage",
                        resolution);

                    float redirectMultiplier = Mathf.Max(
                        0f,
                        1f + redirectTarget.GetStatusEffectTotal(
                            StatusEffectKind.RedirectedDamageTakenPercent));
                    ApplyDamageEvent(
                        actor,
                        redirectTarget,
                        Mathf.RoundToInt(
                            redirectedDamage * redirectMultiplier),
                        false,
                        damageType,
                        "redirected_damage",
                        resolution);
                }
                else
                {
                    ApplyDamageEvent(
                        actor,
                        target,
                        damage,
                        critical,
                        damageType,
                        "damage",
                        resolution);
                }
            }
            else
            {
                ApplyDamageEvent(
                    actor,
                    target,
                    damage,
                    critical,
                    damageType,
                    "damage",
                    resolution);
            }

            if (conditionalStatusActive &&
                hitProfile.ConsumeConditionalStatus &&
                target.TryConsumeStatus(
                    hitProfile.ConditionalStatusId,
                    out CombatStatusState consumed))
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.StatusRemoved,
                    actor.RuntimeId,
                    target.RuntimeId,
                    0,
                    consumed.Definition.StatusId));
            }
            return true;
        }

        private static void ApplyDamageEvent(
            CombatantState actor,
            CombatantState target,
            int damage,
            bool critical,
            DamageType damageType,
            string detail,
            CombatActionResolution resolution)
        {
            if (target == null || target.IsDefeated || damage <= 0)
            {
                return;
            }

            CombatDamageResult applied = target.ApplyIncomingDamage(damage);
            if (applied.BarrierDamage > 0)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Barrier,
                    actor.RuntimeId,
                    target.RuntimeId,
                    applied.BarrierDamage,
                    "barrier_absorbed"));
            }
            if (applied.HealthDamage > 0)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Damage,
                    actor.RuntimeId,
                    target.RuntimeId,
                    applied.HealthDamage,
                    detail,
                    critical,
                    damageType));
            }
            if (applied.LethalHitPrevented)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Modifier,
                    target.RuntimeId,
                    target.RuntimeId,
                    1,
                    "lethal_hit_prevented"));
            }
            if (target.IsDefeated)
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Knockout,
                    actor.RuntimeId,
                    target.RuntimeId,
                    0,
                    "knockout"));
            }
        }

        private bool TryApplyStatus(
            CombatantState actor,
            CombatantState target,
            StatusDefinition requestedStatus,
            float strength,
            int durationRounds,
            CombatActionResolution resolution)
        {
            if (target == null || target.IsDefeated || requestedStatus == null)
            {
                return false;
            }

            StatusDefinition status = ResolveConvertedStatus(
                target,
                requestedStatus);
            if (status == null)
            {
                return false;
            }

            if (target.Nature == CombatantNature.Construct &&
                string.Equals(
                    status.StatusId,
                    "bleeding",
                    StringComparison.OrdinalIgnoreCase))
            {
                AddStatusResistedEvent(
                    actor,
                    target,
                    status.StatusId,
                    resolution);
                return false;
            }

            if (status.DispelGroup == StatusDispelGroup.Control &&
                target.TryNegateControlStatus())
            {
                AddStatusResistedEvent(
                    actor,
                    target,
                    status.StatusId,
                    resolution);
                return false;
            }

            if (status.Category == StatusCategory.Negative &&
                target.GetStatusResistance() > 0f &&
                random.NextDouble() < target.GetStatusResistance())
            {
                AddStatusResistedEvent(
                    actor,
                    target,
                    status.StatusId,
                    resolution);
                return false;
            }

            if (string.Equals(
                    status.StatusId,
                    "abyssal_mark",
                    StringComparison.OrdinalIgnoreCase))
            {
                RemoveStatusFromFormation(
                    target.Side,
                    status.StatusId,
                    resolution,
                    actor);
            }

            bool applied = target.AddStatus(
                status,
                strength,
                durationRounds,
                RoundNumber,
                actor?.RuntimeId);
            if (!applied)
            {
                return false;
            }

            resolution.Events.Add(new CombatEvent(
                CombatEventKind.StatusApplied,
                actor?.RuntimeId,
                target.RuntimeId,
                durationRounds > 0
                    ? durationRounds
                    : status.DefaultDurationRounds,
                status.StatusId));
            return true;
        }

        private StatusDefinition ResolveConvertedStatus(
            CombatantState target,
            StatusDefinition requestedStatus)
        {
            bool reducedControl =
                requestedStatus.DispelGroup ==
                StatusDispelGroup.Control &&
                (target.EnemyDefinition?.IsElite == true ||
                 target.HasStatus("control_resistance"));
            if (!reducedControl)
            {
                return requestedStatus;
            }

            string conversionId =
                requestedStatus.BossConversionStatusId;
            if (string.IsNullOrWhiteSpace(conversionId))
            {
                conversionId = "off_balance";
            }
            return content?.FindStatus(conversionId) ?? requestedStatus;
        }

        private void RemoveStatusFromFormation(
            CombatSide side,
            string statusId,
            CombatActionResolution resolution,
            CombatantState actor)
        {
            IReadOnlyList<CombatantState> formation =
                side == CombatSide.Party ? party : enemies;
            for (int i = 0; i < formation.Count; i++)
            {
                CombatantState combatant = formation[i];
                if (combatant.TryConsumeStatus(
                        statusId,
                        out CombatStatusState removed))
                {
                    resolution.Events.Add(new CombatEvent(
                        CombatEventKind.StatusRemoved,
                        actor?.RuntimeId,
                        combatant.RuntimeId,
                        0,
                        removed.Definition.StatusId));
                }
            }
        }

        private static void AddStatusResistedEvent(
            CombatantState actor,
            CombatantState target,
            string statusId,
            CombatActionResolution resolution)
        {
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.StatusResisted,
                actor?.RuntimeId,
                target?.RuntimeId,
                0,
                statusId));
        }

        private static void AddRemovalEvent(
            CombatantState actor,
            CombatantState target,
            int removed,
            string detail,
            CombatActionResolution resolution)
        {
            if (removed <= 0)
            {
                return;
            }
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.StatusRemoved,
                actor?.RuntimeId,
                target?.RuntimeId,
                removed,
                detail));
        }

        private void GrantControlResistance(
            CombatantState target,
            CombatActionResolution resolution)
        {
            StatusDefinition resistance = content?.FindStatus(
                "control_resistance");
            if (resistance != null)
            {
                TryApplyStatus(
                    target,
                    target,
                    resistance,
                    1f,
                    resistance.DefaultDurationRounds,
                    resolution);
            }
        }

        private void TickCombatantRoundState(
            CombatantState combatant,
            CombatActionResolution resolution)
        {
            combatant.TickModifiersAtRoundEnd(RoundNumber);
            if (combatant.TickBarrierAtRoundEnd(RoundNumber))
            {
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Barrier,
                    combatant.RuntimeId,
                    combatant.RuntimeId,
                    0,
                    "barrier_expired"));
            }

            var expired = new List<CombatStatusState>();
            combatant.TickStatusesAtRoundEnd(RoundNumber, expired);
            bool grantControlResistance = false;
            for (int i = 0; i < expired.Count; i++)
            {
                CombatStatusState status = expired[i];
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.StatusRemoved,
                    combatant.RuntimeId,
                    combatant.RuntimeId,
                    0,
                    status.Definition.StatusId));
                grantControlResistance |=
                    status.Definition.DispelGroup ==
                    StatusDispelGroup.Control &&
                    (status.HasEffect(StatusEffectKind.SkipAction) ||
                     string.Equals(
                         status.Definition.StatusId,
                         "immobilized",
                         StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(
                         status.Definition.StatusId,
                         "silenced",
                         StringComparison.OrdinalIgnoreCase));
            }
            if (grantControlResistance)
            {
                GrantControlResistance(combatant, resolution);
            }
        }

        private static int CalculateHealingAmount(
            CombatantState actor,
            CombatantState target,
            int rawAmount)
        {
            float multiplier =
                (actor?.GetHealingDoneMultiplier() ?? 1f) *
                (target?.GetHealingReceivedMultiplier() ?? 1f);
            return Mathf.Max(
                0,
                Mathf.RoundToInt(Mathf.Max(0, rawAmount) * multiplier));
        }

        private static bool IsAreaTarget(TechniqueTarget target)
        {
            return target == TechniqueTarget.AllAllies ||
                target == TechniqueTarget.AllEnemies ||
                target == TechniqueTarget.AllCombatants;
        }

        private void ApplyEndRoundEffects(
            IReadOnlyList<CombatantState> combatants,
            CombatActionResolution resolution)
        {
            for (int i = 0; i < combatants.Count; i++)
            {
                CombatantState combatant = combatants[i];
                if (combatant.IsDefeated)
                {
                    continue;
                }
                float periodicFraction = combatant.GetPeriodicHealFraction();
                if (periodicFraction > 0f)
                {
                    int rawHealing = Mathf.CeilToInt(
                        combatant.MaximumHealth * periodicFraction);
                    int healed = combatant.Heal(
                        Mathf.RoundToInt(
                            rawHealing *
                            combatant.GetHealingReceivedMultiplier()));
                    if (healed > 0)
                    {
                        resolution.Events.Add(new CombatEvent(
                            CombatEventKind.Healing,
                            combatant.RuntimeId,
                            combatant.RuntimeId,
                            healed,
                            "periodic_heal"));
                    }
                }

                float damageFraction = combatant.GetPeriodicDamageFraction();
                if (damageFraction > 0f)
                {
                    int damage = combatant.ApplyNonLethalPeriodicDamage(
                        Mathf.CeilToInt(
                            combatant.MaximumHealth * damageFraction));
                    if (damage > 0)
                    {
                        resolution.Events.Add(new CombatEvent(
                            CombatEventKind.Damage,
                            combatant.RuntimeId,
                            combatant.RuntimeId,
                            damage,
                            "periodic_damage"));
                    }
                }
            }
        }

        private CombatActionSelection BuildEnemyAction(CombatantState enemy)
        {
            var prepared = preparedCharges.Find(charge => charge.ActorRuntimeId == enemy.RuntimeId);
            if (prepared != null && prepared.ReleaseRound <= RoundNumber)
                return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                    prepared.TargetRuntimeIds.ToArray(), prepared.Technique, isChargeRelease: true);
            var profile = enemy.EnemyDefinition?.AiProfile;
            if (profile == EnemyAiProfile.MaintenanceElite)
            {
                if (RoundNumber == 1)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Defend);
                var charge = enemy.EnemyDefinition.Techniques.FirstOrDefault(value => value != null &&
                    value.RequiresPreparation && IsTechniqueAvailable(enemy, value) && enemy.CanSelectTechnique(value) &&
                    !enemy.HasUsedTechnique(value.TechniqueId) && enemy.Energy >= enemy.GetTechniqueCost(value));
                if (RoundNumber == 2 && charge != null && !enemy.IsTechniqueBlocked)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                        BuildAutomaticTargetIds(enemy, charge.Target, FindLivingPartyMember("kaelo") ?? FindLivingPartyMember("jonah")), charge);
            }
            if (profile == EnemyAiProfile.CheckpointShield && RoundNumber == 1)
                return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Defend);
            if (profile == EnemyAiProfile.CheckpointPole && RoundNumber == 1)
            {
                var charge = enemy.EnemyDefinition.Techniques.FirstOrDefault(technique => technique != null &&
                    technique.RequiresPreparation && IsTechniqueAvailable(enemy, technique) &&
                    enemy.Energy >= enemy.GetTechniqueCost(technique) && !enemy.IsTechniqueBlocked);
                var chargeTarget = FindLivingPartyMember("kaelo") ?? FindLivingPartyMember("jonah");
                if (charge != null && chargeTarget != null)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                        new[] { chargeTarget.RuntimeId }, charge);
            }
            if (profile == EnemyAiProfile.OutletRegulator && RoundNumber == 1)
            {
                var support = enemy.EnemyDefinition.Techniques.FirstOrDefault(technique => technique != null &&
                    !technique.HasDirectDamage && IsTechniqueAvailable(enemy, technique) &&
                    enemy.CanSelectTechnique(technique) && enemy.Energy >= enemy.GetTechniqueCost(technique) && !enemy.IsTechniqueBlocked);
                var ally = enemies.FirstOrDefault(value => !value.IsDefeated && value.EnemyDefinition?.AiProfile == EnemyAiProfile.OutletPulsator);
                if (support != null && ally != null)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique, new[] { ally.RuntimeId }, support);
            }
            if (profile == EnemyAiProfile.OutletPulsator && !enemy.IsTechniqueBlocked)
            {
                var technique = enemy.EnemyDefinition.Techniques.FirstOrDefault(value => value != null &&
                    (RoundNumber == 1 ? value.RequiresPreparation : RoundNumber >= 5 && !value.RequiresPreparation) &&
                    IsTechniqueAvailable(enemy, value) && enemy.CanSelectTechnique(value) &&
                    (!value.OncePerBattle || !enemy.HasUsedTechnique(value.TechniqueId)) && enemy.Energy >= enemy.GetTechniqueCost(value));
                var outletTarget = FindLivingPartyMember("jonah") ?? FindLivingPartyMember("kaelo");
                if (technique != null && outletTarget != null)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Technique,
                        BuildAutomaticTargetIds(enemy, technique.Target, outletTarget), technique);
            }
            if (profile == EnemyAiProfile.CheckpointShield || profile == EnemyAiProfile.CheckpointPole ||
                profile == EnemyAiProfile.OutletRegulator || profile == EnemyAiProfile.OutletPulsator || profile == EnemyAiProfile.MaintenanceElite)
            {
                var basicTarget = SelectEnemyTarget(enemy);
                enemy.RecordBasicAttackSelection();
                return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Attack,
                    basicTarget != null ? new[] { basicTarget.RuntimeId } : null);
            }
            if (profile == EnemyAiProfile.IntroductoryGuard || profile == EnemyAiProfile.IntroductoryRegulator)
            {
                if (profile == EnemyAiProfile.IntroductoryRegulator && RoundNumber == 1)
                    return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Defend);
                string preferredId = (RoundNumber - 1) % 2 == 0 ? "kaelo" : "jonah";
                CombatantState preferred = null;
                for (int i = 0; i < party.Count; i++)
                    if (!party[i].IsDefeated && string.Equals(party[i].DefinitionId, preferredId, StringComparison.OrdinalIgnoreCase))
                        preferred = party[i];
                preferred ??= SelectEnemyTarget(enemy);
                enemy.RecordBasicAttackSelection();
                return new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Attack,
                    preferred != null ? new[] { preferred.RuntimeId } : null);
            }
            TechniqueDefinition selectedTechnique = null;
            int selectedScore = int.MinValue;
            bool urgentSupport = false;
            if (enemy.EnemyDefinition?.Techniques != null &&
                !enemy.IsTechniqueBlocked)
            {
                for (int i = 0; i < enemy.EnemyDefinition.Techniques.Count; i++)
                {
                    TechniqueDefinition candidate =
                        enemy.EnemyDefinition.Techniques[i];
                    if (candidate != null &&
                        candidate.UnlockLevel <= enemy.Level &&
                        enemy.Energy >= enemy.GetTechniqueCost(candidate) &&
                        (!candidate.OncePerBattle ||
                         !enemy.HasUsedTechnique(candidate.TechniqueId)) &&
                        enemy.CanSelectTechnique(candidate) &&
                        TechniqueHasValidTarget(enemy, candidate))
                    {
                        int score = ScoreEnemyTechnique(
                            enemy,
                            candidate,
                            out bool candidateUrgent);
                        if (score > selectedScore)
                        {
                            selectedTechnique = candidate;
                            selectedScore = score;
                            urgentSupport = candidateUrgent;
                        }
                    }
                }
            }

            CombatantState target = SelectEnemyTarget(enemy);
            float techniqueChance = GetEnemyTechniqueChance(enemy);
            if (selectedTechnique == null ||
                (!urgentSupport && random.NextDouble() > techniqueChance))
            {
                enemy.RecordBasicAttackSelection();
                return new CombatActionSelection(
                    enemy.RuntimeId,
                    CombatCommandType.Attack,
                    target != null ? new[] { target.RuntimeId } : null);
            }

            CombatantState techniqueTarget = SelectTechniqueTarget(
                enemy,
                selectedTechnique,
                target);
            IReadOnlyList<string> targetIds = BuildAutomaticTargetIds(
                enemy,
                selectedTechnique.Target,
                techniqueTarget);
            enemy.RecordTechniqueSelection(selectedTechnique);
            return new CombatActionSelection(
                enemy.RuntimeId,
                CombatCommandType.Technique,
                targetIds,
                selectedTechnique);
        }

        private int ScoreEnemyTechnique(
            CombatantState enemy,
            TechniqueDefinition technique,
            out bool urgent)
        {
            int score = technique.HasDirectDamage ? 45 : 20;
            urgent = false;
            for (int i = 0; i < technique.Effects.Count; i++)
            {
                TechniqueEffectProfile effect = technique.Effects[i];
                if (effect == null)
                {
                    continue;
                }
                switch (effect.EffectKind)
                {
                    case TechniqueEffectKind.Heal:
                        CombatantState wounded = SelectLowestHealthAlly(
                            enemy,
                            technique.AllowSelfTarget,
                            false);
                        if (wounded != null &&
                            wounded.CurrentHealth <
                            wounded.MaximumHealth * 0.55f)
                        {
                            score += 100;
                            urgent = true;
                        }
                        else
                        {
                            score -= 50;
                        }
                        break;

                    case TechniqueEffectKind.Revive:
                        CombatantState defeated = SelectLowestHealthAlly(
                            enemy,
                            technique.AllowSelfTarget,
                            true);
                        if (defeated != null && defeated.IsDefeated)
                        {
                            score += 140;
                            urgent = true;
                        }
                        else
                        {
                            score -= 80;
                        }
                        break;

                    case TechniqueEffectKind.ApplyBarrier:
                        score += 45;
                        break;

                    case TechniqueEffectKind.ApplyStatus:
                        if (effect.Status != null &&
                            effect.Status.Category ==
                            StatusCategory.Negative)
                        {
                            score +=
                                enemy.EnemyDefinition.AiProfile ==
                                EnemyAiProfile.Controller
                                    ? 60
                                    : 35;
                        }
                        else
                        {
                            score += 35;
                        }
                        break;

                    case TechniqueEffectKind.RestoreEnergy:
                        score += 25;
                        break;
                }
            }

            switch (enemy.EnemyDefinition.AiProfile)
            {
                case EnemyAiProfile.Aggressive:
                    score += technique.HasDirectDamage ? 20 : -10;
                    break;
                case EnemyAiProfile.Defensive:
                    score += technique.Target == TechniqueTarget.Self ||
                        technique.Target == TechniqueTarget.SingleAlly ||
                        technique.Target == TechniqueTarget.AllAllies
                            ? 20
                            : 0;
                    break;
                case EnemyAiProfile.Support:
                    score += technique.HasDirectDamage ? 0 : 25;
                    break;
                case EnemyAiProfile.Controller:
                    score += technique.InitiativePriority != 0 ? 10 : 0;
                    break;
                case EnemyAiProfile.Random:
                    score += random.Next(0, 31);
                    break;
            }
            return score;
        }

        private static float GetEnemyTechniqueChance(CombatantState enemy)
        {
            switch (enemy.EnemyDefinition?.AiProfile ??
                    EnemyAiProfile.Aggressive)
            {
                case EnemyAiProfile.Defensive:
                    return 0.62f;
                case EnemyAiProfile.Support:
                    return 0.75f;
                case EnemyAiProfile.Controller:
                    return 0.70f;
                case EnemyAiProfile.Random:
                    return 0.50f;
                default:
                    return 0.48f;
            }
        }

        private bool TechniqueHasValidTarget(
            CombatantState actor,
            TechniqueDefinition technique)
        {
            if (technique.Target == TechniqueTarget.SingleAlly)
            {
                return SelectLowestHealthAlly(
                    actor,
                    technique.AllowSelfTarget,
                    TechniqueHasEffect(
                        technique,
                        TechniqueEffectKind.Revive)) != null;
            }
            if (technique.Target == TechniqueTarget.SingleEnemy ||
                technique.Target == TechniqueTarget.AnyCombatant)
            {
                return SelectEnemyTarget(actor) != null;
            }
            return true;
        }

        private CombatantState SelectTechniqueTarget(
            CombatantState actor,
            TechniqueDefinition technique,
            CombatantState preferredEnemy)
        {
            switch (technique.Target)
            {
                case TechniqueTarget.Self:
                    return actor;
                case TechniqueTarget.SingleAlly:
                    return SelectLowestHealthAlly(
                        actor,
                        technique.AllowSelfTarget,
                        TechniqueHasEffect(
                            technique,
                            TechniqueEffectKind.Revive));
                case TechniqueTarget.SingleEnemy:
                case TechniqueTarget.AnyCombatant:
                    return preferredEnemy;
                default:
                    return null;
            }
        }

        private CombatantState SelectLowestHealthAlly(
            CombatantState actor,
            bool allowSelf,
            bool includeDefeated)
        {
            IReadOnlyList<CombatantState> formation =
                actor.Side == CombatSide.Party ? party : enemies;
            CombatantState selected = null;
            float selectedHealth = float.MaxValue;
            for (int i = 0; i < formation.Count; i++)
            {
                CombatantState candidate = formation[i];
                if ((!allowSelf && candidate == actor) ||
                    (!includeDefeated && candidate.IsDefeated))
                {
                    continue;
                }
                float health = candidate.IsDefeated
                    ? -1f
                    : candidate.CurrentHealth /
                      (float)candidate.MaximumHealth;
                if (selected == null || health < selectedHealth)
                {
                    selected = candidate;
                    selectedHealth = health;
                }
            }
            return selected;
        }

        private static bool TechniqueHasEffect(
            TechniqueDefinition technique,
            TechniqueEffectKind effectKind)
        {
            if (technique?.Effects == null)
            {
                return false;
            }
            for (int i = 0; i < technique.Effects.Count; i++)
            {
                TechniqueEffectProfile effect = technique.Effects[i];
                if (effect != null && effect.EffectKind == effectKind)
                {
                    return true;
                }
            }
            return false;
        }

        private CombatantState SelectEnemyTarget(CombatantState enemy)
        {
            string provokedTargetId = enemy.GetProvokedTargetId();
            CombatantState provokedTarget = FindCombatant(provokedTargetId);
            if (provokedTarget != null &&
                provokedTarget.Side == CombatSide.Party &&
                !provokedTarget.IsDefeated)
            {
                return provokedTarget;
            }

            var candidates = new List<CombatantState>();
            for (int i = 0; i < party.Count; i++)
            {
                if (!party[i].IsDefeated)
                {
                    candidates.Add(party[i]);
                }
            }
            if (candidates.Count == 0)
            {
                return null;
            }

            switch (enemy.EnemyDefinition?.AiProfile ?? EnemyAiProfile.Aggressive)
            {
                case EnemyAiProfile.LowestHealth:
                    candidates.Sort((left, right) =>
                        (left.CurrentHealth / (float)left.MaximumHealth).CompareTo(
                            right.CurrentHealth / (float)right.MaximumHealth));
                    return candidates[0];
                case EnemyAiProfile.Random:
                    return candidates[random.Next(0, candidates.Count)];
                default:
                    candidates.Sort((left, right) =>
                    {
                        int healthComparison = left.CurrentHealth.CompareTo(
                            right.CurrentHealth);
                        return healthComparison != 0
                            ? healthComparison
                            : left.SlotIndex.CompareTo(right.SlotIndex);
                    });
                    return candidates[0];
            }
        }

        private IReadOnlyList<string> BuildAutomaticTargetIds(
            CombatantState actor,
            TechniqueTarget targetType,
            CombatantState preferredTarget)
        {
            var ids = new List<string>();
            switch (targetType)
            {
                case TechniqueTarget.Self:
                    ids.Add(actor.RuntimeId);
                    break;
                case TechniqueTarget.AllAllies:
                    AddLivingIds(ids, actor.Side);
                    break;
                case TechniqueTarget.AllEnemies:
                    AddLivingIds(ids, Opposite(actor.Side));
                    break;
                case TechniqueTarget.AllCombatants:
                    AddLivingIds(ids, CombatSide.Party);
                    AddLivingIds(ids, CombatSide.Enemy);
                    break;
                default:
                    if (preferredTarget != null)
                    {
                        ids.Add(preferredTarget.RuntimeId);
                    }
                    break;
            }
            return ids;
        }

        private List<CombatantState> ResolveTechniqueTargets(
            CombatantState actor,
            CombatActionSelection action)
        {
            var targets = new List<CombatantState>();
            switch (action.Technique.Target)
            {
                case TechniqueTarget.Self:
                    targets.Add(actor);
                    break;
                case TechniqueTarget.AllAllies:
                    AddLivingCombatants(targets, actor.Side);
                    break;
                case TechniqueTarget.AllEnemies:
                    AddLivingCombatants(targets, Opposite(actor.Side));
                    break;
                case TechniqueTarget.AllCombatants:
                    AddLivingCombatants(targets, CombatSide.Party);
                    AddLivingCombatants(targets, CombatSide.Enemy);
                    break;
                case TechniqueTarget.SingleEnemy:
                    CombatantState offensiveTarget = ResolveOffensiveTarget(
                        action,
                        Opposite(actor.Side));
                    if (offensiveTarget != null)
                    {
                        targets.Add(offensiveTarget);
                    }
                    break;
                default:
                    CombatantState target = ResolveExactTarget(action);
                    if (target != null)
                    {
                        targets.Add(target);
                    }
                    break;
            }
            return targets;
        }

        private List<CombatantState> ResolveEffectRecipients(
            CombatantState actor,
            IReadOnlyList<CombatantState> actionTargets,
            TechniqueEffectRecipient recipient)
        {
            var recipients = new List<CombatantState>();
            switch (recipient)
            {
                case TechniqueEffectRecipient.Actor:
                    recipients.Add(actor);
                    break;
                case TechniqueEffectRecipient.AllAllies:
                    AddLivingCombatants(recipients, actor.Side);
                    break;
                case TechniqueEffectRecipient.AllEnemies:
                    AddLivingCombatants(recipients, Opposite(actor.Side));
                    break;
                case TechniqueEffectRecipient.AllAlliesIncludingDefeated:
                    AddAllCombatants(
                        recipients,
                        actor.Side == CombatSide.Party ? party : enemies,
                        false);
                    break;
                default:
                    for (int i = 0; i < actionTargets.Count; i++)
                    {
                        if (actionTargets[i] != null)
                        {
                            recipients.Add(actionTargets[i]);
                        }
                    }
                    break;
            }
            return recipients;
        }

        private CombatantState ResolveExactTarget(CombatActionSelection action)
        {
            return action.TargetRuntimeIds.Count > 0
                ? FindCombatant(action.TargetRuntimeIds[0])
                : null;
        }

        private CombatantState ResolveOffensiveTarget(
            CombatActionSelection action,
            CombatSide targetSide)
        {
            CombatantState selected = ResolveExactTarget(action);
            if (selected != null &&
                selected.Side == targetSide &&
                !selected.IsDefeated)
            {
                return selected;
            }
            IReadOnlyList<CombatantState> source =
                targetSide == CombatSide.Party ? party : enemies;
            for (int i = 0; i < source.Count; i++)
            {
                if (!source[i].IsDefeated)
                {
                    return source[i];
                }
            }
            return null;
        }

        private void EvaluateOutcome(CombatActionResolution resolution)
        {
            if (Outcome != CombatOutcome.None)
            {
                return;
            }
            bool enemiesDefeated = AllDefeated(enemies);
            bool partyDefeated = AllDefeated(party);
            if (enemiesDefeated)
            {
                Outcome = CombatOutcome.Victory;
                Phase = CombatPhase.Victory;
                for (int i = 0; i < party.Count; i++)
                {
                    if (party[i].IsDefeated)
                    {
                        party[i].SetHealthAfterBattle(1);
                    }
                }
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Victory,
                    string.Empty,
                    string.Empty,
                    0,
                    "victory"));
            }
            else if (partyDefeated)
            {
                Outcome = CombatOutcome.Defeat;
                Phase = CombatPhase.Defeat;
                resolution.Events.Add(new CombatEvent(
                    CombatEventKind.Defeat,
                    string.Empty,
                    string.Empty,
                    0,
                    "defeat"));
            }
        }

        private bool HasPlayerAction(string runtimeId)
        {
            for (int i = 0; i < playerActions.Count; i++)
            {
                if (string.Equals(
                    playerActions[i].ActorRuntimeId,
                    runtimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private bool ActorHasTechnique(
            CombatantState actor,
            TechniqueDefinition technique)
        {
            IReadOnlyList<TechniqueDefinition> techniques =
                actor.CharacterDefinition != null
                    ? actor.CharacterDefinition.Techniques
                    : actor.EnemyDefinition?.Techniques;
            if (techniques == null)
            {
                return false;
            }
            for (int i = 0; i < techniques.Count; i++)
            {
                if (techniques[i] == technique)
                {
                    return true;
                }
            }
            return false;
        }

        private int CompareActions(
            CombatActionSelection left,
            CombatActionSelection right)
        {
            int comparison = right.Initiative.CompareTo(left.Initiative);
            if (comparison != 0)
            {
                return comparison;
            }
            comparison = right.NaturalSpeed.CompareTo(left.NaturalSpeed);
            if (comparison != 0)
            {
                return comparison;
            }
            CombatantState leftActor = FindCombatant(left.ActorRuntimeId);
            CombatantState rightActor = FindCombatant(right.ActorRuntimeId);
            comparison = leftActor.Side.CompareTo(rightActor.Side);
            if (comparison != 0)
            {
                return comparison;
            }
            comparison = leftActor.SlotIndex.CompareTo(rightActor.SlotIndex);
            if (comparison != 0)
            {
                return comparison;
            }
            return string.Compare(
                left.ActorRuntimeId,
                right.ActorRuntimeId,
                StringComparison.Ordinal);
        }

        private void AddLivingIds(List<string> ids, CombatSide side)
        {
            IReadOnlyList<CombatantState> source =
                side == CombatSide.Party ? party : enemies;
            for (int i = 0; i < source.Count; i++)
            {
                if (!source[i].IsDefeated)
                {
                    ids.Add(source[i].RuntimeId);
                }
            }
        }

        private void AddLivingCombatants(
            List<CombatantState> target,
            CombatSide side)
        {
            IReadOnlyList<CombatantState> source =
                side == CombatSide.Party ? party : enemies;
            AddAllCombatants(target, source, true);
        }

        private static void AddAllCombatants(
            List<CombatantState> target,
            IReadOnlyList<CombatantState> source,
            bool livingOnly)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (!livingOnly || !source[i].IsDefeated)
                {
                    target.Add(source[i]);
                }
            }
        }

        private static bool AllDefeated(IReadOnlyList<CombatantState> combatants)
        {
            for (int i = 0; i < combatants.Count; i++)
            {
                if (!combatants[i].IsDefeated)
                {
                    return false;
                }
            }
            return true;
        }

        private static CombatSide Opposite(CombatSide side)
        {
            return side == CombatSide.Party
                ? CombatSide.Enemy
                : CombatSide.Party;
        }

        private static float CalculateTypeMultiplier(
            DamageType attackType,
            DamageType targetAffinity)
        {
            if (attackType == DamageType.Neutral ||
                targetAffinity == DamageType.Neutral ||
                attackType == targetAffinity)
            {
                return 1f;
            }
            if (attackType == DamageType.Angelic)
            {
                return targetAffinity == DamageType.Demonic
                    ? 1.5f
                    : targetAffinity == DamageType.Physical ? 0.75f : 1f;
            }
            if (attackType == DamageType.Demonic)
            {
                return targetAffinity == DamageType.Physical
                    ? 1.5f
                    : targetAffinity == DamageType.Angelic ? 0.75f : 1f;
            }
            return targetAffinity == DamageType.Angelic
                ? 1.5f
                : targetAffinity == DamageType.Demonic ? 0.75f : 1f;
        }

        private static string ResolveActionName(CombatActionSelection action)
        {
            if (action.Command == CombatCommandType.Technique)
            {
                return action.Technique?.DisplayName?.Resolve() ??
                    CombatCommandType.Technique.ToString();
            }
            if (action.Command == CombatCommandType.Item)
            {
                return action.Item?.DisplayName?.Resolve() ??
                    CombatCommandType.Item.ToString();
            }
            return action.Command.ToString();
        }

        private static void AddFailedEvent(
            CombatantState actor,
            CombatActionResolution resolution,
            string detail)
        {
            resolution.Events.Add(new CombatEvent(
                CombatEventKind.Failed,
                actor?.RuntimeId,
                string.Empty,
                0,
                detail));
        }
    }
}
