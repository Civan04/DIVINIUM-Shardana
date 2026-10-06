using System;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public enum CombatantNature
    {
        Biological,
        Construct,
        Divine,
        Manifestation
    }

    public enum DamageType
    {
        Neutral,
        Physical,
        Angelic,
        Demonic
    }

    public enum CharacterRole
    {
        Attacker = 0,
        Support = 1,
        Tank = 2,
        Healer = 3
    }

    public enum EnemyAiProfile
    {
        Aggressive,
        LowestHealth,
        Random,
        Defensive,
        Support,
        Controller,
        IntroductoryGuard,
        IntroductoryRegulator,
        CheckpointShield,
        CheckpointPole,
        OutletRegulator,
        OutletPulsator,
        MaintenanceElite
    }

    public enum CombatSide
    {
        Party,
        Enemy
    }

    public enum CombatPhase
    {
        Inactive,
        PlayerSelection,
        RoundPreview,
        Resolving,
        Victory,
        Defeat,
        Escaped,
        Scripted
    }

    public enum CombatCommandType
    {
        Attack,
        Defend,
        Dodge,
        Heal,
        Item,
        Technique,
        Escape
    }

    public enum CombatOutcome
    {
        None,
        Victory,
        Defeat,
        Escaped,
        Scripted
    }

    public enum CombatEventKind
    {
        Action,
        Damage,
        Healing,
        Miss,
        Guard,
        Dodge,
        Energy,
        Modifier,
        Item,
        Knockout,
        Failed,
        Victory,
        Defeat,
        Escaped,
        StatusApplied,
        StatusRemoved,
        StatusResisted,
        Barrier,
        ChargePrepared,
        ChargeReleased,
        ChargeCancelled
    }

    public enum CombatModifierKind
    {
        AttackPercent,
        DefensePercent,
        TechniquePercent,
        SpeedPercent,
        AccuracyFlat,
        EvasionFlat,
        DamageTakenPercent,
        PeriodicHealPercent,
        Provoke,
        AbyssalMark,
        NextAttackInfallible,
        TechniqueCostReduction,
        InitiativeShift
    }

    public enum TechniqueEffectKind
    {
        Heal,
        RestoreEnergy,
        ApplyModifier,
        RevealIntent,
        RemoveCommonNegativeModifier,
        Revive,
        ApplyStatus,
        RemoveOneCommonStatus,
        RemoveAllCommonStatuses,
        RemoveOneControlStatus,
        RemoveAllControlStatuses,
        RemoveOnePositiveStatus,
        ApplyBarrier,
        AdjustPendingInitiative,
        AdjustPendingTechniqueInitiative,
        ReorderPendingAllies
    }

    public enum TechniqueEffectRecipient
    {
        ActionTargets,
        Actor,
        AllAllies,
        AllEnemies,
        AllAlliesIncludingDefeated
    }

    public enum CombatScalingStat
    {
        None,
        Attack,
        Technique
    }

    public enum TechniqueTarget
    {
        Self,
        SingleAlly,
        AllAllies,
        SingleEnemy,
        AllEnemies,
        AnyCombatant,
        AllCombatants
    }

    public enum StatusCategory
    {
        Positive,
        Negative,
        Unique
    }

    public enum StatusStackPolicy
    {
        RefreshAndKeepStrongest,
        Replace,
        Ignore
    }

    public enum StatusDispelGroup
    {
        None,
        Common,
        Control,
        Unique
    }

    public enum StatusPersistence
    {
        CombatOnly,
        BetweenBattles
    }

    public enum StatusEffectKind
    {
        AttackPercent,
        DefensePercent,
        TechniquePercent,
        SpeedPercent,
        AccuracyFlat,
        EvasionFlat,
        DamageTakenPercent,
        HealingDonePercent,
        HealingReceivedPercent,
        PeriodicHealthPercent,
        InitiativeShift,
        PreventTechniques,
        PreventDodgeAndEscape,
        SkipAction,
        Provoke,
        NegateNextControl,
        StatusResistance,
        PreventAreaCritical,
        RedirectDamagePercent,
        RedirectedDamageTakenPercent,
        SurviveLethalHit,
        DelayImmunity
    }

    public enum CombatEnergyGainSource
    {
        Other,
        BasicAttack,
        Defend,
        Dodge
    }

    [Serializable]
    public sealed class StatusEffectProfile
    {
        [SerializeField] private StatusEffectKind effectKind;
        [SerializeField] private float value;

        public StatusEffectKind EffectKind => effectKind;
        public float Value => value;

        public void Configure(
            StatusEffectKind configuredEffectKind,
            float configuredValue = 0f)
        {
            effectKind = configuredEffectKind;
            value = configuredValue;
        }
    }

    [Serializable]
    public sealed class TechniqueEffectProfile
    {
        [SerializeField] private TechniqueEffectKind effectKind;
        [SerializeField] private TechniqueEffectRecipient recipient;
        [SerializeField] private CombatModifierKind modifierKind;
        [SerializeField] private StatusDefinition status;
        [SerializeField] private float primaryValue;
        [SerializeField] private float secondaryValue;
        [SerializeField, Min(0)] private int durationRounds;
        [SerializeField] private bool requiresSuccessfulHit;
        [SerializeField] private bool requiresConditionalHit;
        [SerializeField] private bool excludeActor;

        public TechniqueEffectKind EffectKind => effectKind;
        public TechniqueEffectRecipient Recipient => recipient;
        public CombatModifierKind ModifierKind => modifierKind;
        public StatusDefinition Status => status;
        public float PrimaryValue => primaryValue;
        public float SecondaryValue => secondaryValue;
        public int DurationRounds => durationRounds;
        public bool RequiresSuccessfulHit => requiresSuccessfulHit;
        public bool RequiresConditionalHit => requiresConditionalHit;
        public bool ExcludeActor => excludeActor;

        public void Configure(
            TechniqueEffectKind configuredEffectKind,
            TechniqueEffectRecipient configuredRecipient,
            float configuredPrimaryValue = 0f,
            float configuredSecondaryValue = 0f,
            int configuredDurationRounds = 0,
            CombatModifierKind configuredModifierKind = CombatModifierKind.AttackPercent,
            StatusDefinition configuredStatus = null,
            bool configuredRequiresSuccessfulHit = false,
            bool configuredRequiresConditionalHit = false,
            bool configuredExcludeActor = false)
        {
            effectKind = configuredEffectKind;
            recipient = configuredRecipient;
            modifierKind = configuredModifierKind;
            status = configuredStatus;
            primaryValue = configuredPrimaryValue;
            secondaryValue = configuredSecondaryValue;
            durationRounds = Mathf.Max(0, configuredDurationRounds);
            requiresSuccessfulHit = configuredRequiresSuccessfulHit;
            requiresConditionalHit = configuredRequiresConditionalHit;
            excludeActor = configuredExcludeActor;
        }
    }

    [Serializable]
    public sealed class TechniqueHitProfile
    {
        [SerializeField] private CombatScalingStat scalingStat;
        [SerializeField] private DamageType damageType = DamageType.Neutral;
        [SerializeField, Min(0f)] private float coefficient;
        [SerializeField, Range(0, 200)] private int baseAccuracy = 100;
        [SerializeField] private bool infallible;
        [SerializeField, Range(0f, 1f)] private float defenseIgnorePercent;
        [SerializeField] private string conditionalStatusId;
        [SerializeField] private float conditionalDamagePercent;
        [SerializeField, Range(0f, 1f)] private float conditionalDefenseIgnorePercent;
        [SerializeField] private bool consumeConditionalStatus;
        [SerializeField] private bool criticalWhenConditionalStatus;

        public CombatScalingStat ScalingStat => scalingStat;
        public DamageType DamageType => damageType;
        public float Coefficient => coefficient;
        public int BaseAccuracy => baseAccuracy;
        public bool Infallible => infallible;
        public float DefenseIgnorePercent => defenseIgnorePercent;
        public string ConditionalStatusId => conditionalStatusId;
        public float ConditionalDamagePercent => conditionalDamagePercent;
        public float ConditionalDefenseIgnorePercent =>
            conditionalDefenseIgnorePercent;
        public bool ConsumeConditionalStatus => consumeConditionalStatus;
        public bool CriticalWhenConditionalStatus =>
            criticalWhenConditionalStatus;

        public void Configure(
            CombatScalingStat configuredScalingStat,
            DamageType configuredDamageType,
            float configuredCoefficient,
            int configuredAccuracy = 100,
            bool configuredInfallible = false,
            float configuredDefenseIgnorePercent = 0f,
            string configuredConditionalStatusId = "",
            float configuredConditionalDamagePercent = 0f,
            float configuredConditionalDefenseIgnorePercent = 0f,
            bool configuredConsumeConditionalStatus = false,
            bool configuredCriticalWhenConditionalStatus = false)
        {
            scalingStat = configuredScalingStat;
            damageType = configuredDamageType;
            coefficient = Mathf.Max(0f, configuredCoefficient);
            baseAccuracy = Mathf.Clamp(configuredAccuracy, 0, 200);
            infallible = configuredInfallible;
            defenseIgnorePercent = Mathf.Clamp01(
                configuredDefenseIgnorePercent);
            conditionalStatusId = configuredConditionalStatusId?.Trim();
            conditionalDamagePercent = configuredConditionalDamagePercent;
            conditionalDefenseIgnorePercent = Mathf.Clamp01(
                configuredConditionalDefenseIgnorePercent);
            consumeConditionalStatus = configuredConsumeConditionalStatus;
            criticalWhenConditionalStatus =
                configuredCriticalWhenConditionalStatus;
        }
    }

    [Serializable]
    public struct CombatStatBlock
    {
        [Min(1)] public int maxHealth;
        [Min(0)] public int attack;
        [Min(0)] public int defense;
        [Min(0)] public int technique;
        [Min(0)] public int speed;
        [Min(0)] public int accuracy;
        [Min(0)] public int evasion;

        public static CombatStatBlock Interpolate(CombatStatBlock levelOne, CombatStatBlock levelThirty, int level)
        {
            float progress = Mathf.Clamp(level - 1, 0, 29) / 29f;
            return new CombatStatBlock
            {
                maxHealth = Mathf.RoundToInt(Mathf.Lerp(levelOne.maxHealth, levelThirty.maxHealth, progress)),
                attack = Mathf.RoundToInt(Mathf.Lerp(levelOne.attack, levelThirty.attack, progress)),
                defense = Mathf.RoundToInt(Mathf.Lerp(levelOne.defense, levelThirty.defense, progress)),
                technique = Mathf.RoundToInt(Mathf.Lerp(levelOne.technique, levelThirty.technique, progress)),
                speed = Mathf.RoundToInt(Mathf.Lerp(levelOne.speed, levelThirty.speed, progress)),
                accuracy = Mathf.RoundToInt(Mathf.Lerp(levelOne.accuracy, levelThirty.accuracy, progress)),
                evasion = Mathf.RoundToInt(Mathf.Lerp(levelOne.evasion, levelThirty.evasion, progress))
            };
        }
    }
}
