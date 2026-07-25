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
        TacticalAttacker,
        Support,
        Tank,
        Healer,
        Controller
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

    [Serializable]
    public sealed class TechniqueHitProfile
    {
        [SerializeField] private CombatScalingStat scalingStat;
        [SerializeField] private DamageType damageType = DamageType.Neutral;
        [SerializeField, Min(0f)] private float coefficient;
        [SerializeField, Range(0, 200)] private int baseAccuracy = 100;
        [SerializeField] private bool infallible;

        public CombatScalingStat ScalingStat => scalingStat;
        public DamageType DamageType => damageType;
        public float Coefficient => coefficient;
        public int BaseAccuracy => baseAccuracy;
        public bool Infallible => infallible;

        public void Configure(
            CombatScalingStat configuredScalingStat,
            DamageType configuredDamageType,
            float configuredCoefficient,
            int configuredAccuracy = 100,
            bool configuredInfallible = false)
        {
            scalingStat = configuredScalingStat;
            damageType = configuredDamageType;
            coefficient = Mathf.Max(0f, configuredCoefficient);
            baseAccuracy = Mathf.Clamp(configuredAccuracy, 0, 200);
            infallible = configuredInfallible;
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
