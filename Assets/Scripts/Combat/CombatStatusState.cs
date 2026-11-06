using UnityEngine;

namespace DiviniumShardana.Combat
{
    public sealed class CombatStatusState
    {
        private bool movementControlNegationConsumed;

        public CombatStatusState(
            StatusDefinition definition,
            float strength,
            int durationRounds,
            int appliedRound,
            string sourceRuntimeId)
        {
            Definition = definition;
            Strength = Mathf.Approximately(strength, 0f) ? 1f : strength;
            RemainingRounds = durationRounds > 0
                ? durationRounds
                : -1;
            AppliedRound = appliedRound;
            SourceRuntimeId = sourceRuntimeId ?? string.Empty;
        }

        public StatusDefinition Definition { get; }
        public float Strength { get; private set; }
        public int RemainingRounds { get; private set; }
        public int AppliedRound { get; private set; }
        public string SourceRuntimeId { get; private set; }
        public bool ExpiresByRound => RemainingRounds >= 0;

        public float GetEffectValue(StatusEffectKind effectKind)
        {
            if (Definition?.Effects == null ||
                effectKind == StatusEffectKind.NegateNextMovementControl && movementControlNegationConsumed)
            {
                return 0f;
            }
            float total = 0f;
            for (int i = 0; i < Definition.Effects.Count; i++)
            {
                StatusEffectProfile effect = Definition.Effects[i];
                if (effect != null && effect.EffectKind == effectKind)
                {
                    total += effect.Value * Strength;
                }
            }
            return total;
        }

        public bool HasEffect(StatusEffectKind effectKind)
        {
            if (Definition?.Effects == null ||
                effectKind == StatusEffectKind.NegateNextMovementControl && movementControlNegationConsumed)
            {
                return false;
            }
            for (int i = 0; i < Definition.Effects.Count; i++)
            {
                StatusEffectProfile effect = Definition.Effects[i];
                if (effect != null && effect.EffectKind == effectKind)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryConsumeMovementControlProtection()
        {
            if (!HasEffect(StatusEffectKind.NegateNextMovementControl))
            {
                return false;
            }
            movementControlNegationConsumed = true;
            return true;
        }

        public bool Refresh(
            float strength,
            int durationRounds,
            int appliedRound,
            string sourceRuntimeId)
        {
            switch (Definition.StackPolicy)
            {
                case StatusStackPolicy.Ignore:
                    return false;

                case StatusStackPolicy.Replace:
                    Strength = Mathf.Approximately(strength, 0f)
                        ? 1f
                        : strength;
                    SourceRuntimeId = sourceRuntimeId ?? string.Empty;
                    break;

                default:
                    float candidate = Mathf.Approximately(strength, 0f)
                        ? 1f
                        : strength;
                    if (Mathf.Abs(candidate) > Mathf.Abs(Strength))
                    {
                        Strength = candidate;
                        SourceRuntimeId = sourceRuntimeId ?? string.Empty;
                    }
                    break;
            }

            if (durationRounds <= 0)
            {
                RemainingRounds = -1;
            }
            else if (RemainingRounds >= 0)
            {
                RemainingRounds = Mathf.Max(
                    RemainingRounds,
                    durationRounds);
            }
            movementControlNegationConsumed = false;
            AppliedRound = appliedRound;
            return true;
        }

        public bool TickAtRoundEnd(int roundNumber)
        {
            if (!ExpiresByRound || roundNumber < AppliedRound ||
                roundNumber == AppliedRound && !Definition.CountApplicationRound)
            {
                return false;
            }
            RemainingRounds--;
            return RemainingRounds <= 0;
        }
    }

    public readonly struct CombatDamageResult
    {
        public CombatDamageResult(
            int healthDamage,
            int barrierDamage,
            bool lethalHitPrevented)
        {
            HealthDamage = healthDamage;
            BarrierDamage = barrierDamage;
            LethalHitPrevented = lethalHitPrevented;
        }

        public int HealthDamage { get; }
        public int BarrierDamage { get; }
        public bool LethalHitPrevented { get; }
        public int TotalApplied => HealthDamage + BarrierDamage;
    }
}
