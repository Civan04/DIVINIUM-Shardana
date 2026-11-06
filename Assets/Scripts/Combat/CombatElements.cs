using System;

namespace DiviniumShardana.Combat
{
    public static class CombatElements
    {
        // Rows attack, columns defend: Fire, Water, Earth, Air, Philotes, Neikos.
        private static readonly float[,] Matchups = {
            { .5f, .5f, 1f, .5f, 2f, 2f },
            { 2f, .5f, 2f, .5f, .5f, 1f },
            { 1f, .5f, .5f, 2f, .5f, 2f },
            { 2f, 2f, .5f, .5f, 1f, .5f },
            { .5f, 2f, 2f, 1f, .5f, .5f },
            { .5f, 1f, .5f, 2f, 2f, .5f }
        };

        public static float Multiplier(CombatElement attack, CombatElement defense)
        {
            int row = (int)attack - 1, column = (int)defense - 1;
            return row >= 0 && row < 6 && column >= 0 && column < 6 ? Matchups[row, column] : 1f;
        }

        public static CombatElementMask Mask(CombatElement element)
        {
            int value = (int)element;
            return value >= 0 && value <= 6 ? (CombatElementMask)(1 << value) : CombatElementMask.None;
        }

        public static CombatantNature ResolveNature(CombatantNature nature)
        {
            if (nature == CombatantNature.Biological) return CombatantNature.Human;
            if (nature == CombatantNature.Construct || nature == CombatantNature.Divine || nature == CombatantNature.Manifestation)
                return CombatantNature.Unspecified;
            return Enum.IsDefined(typeof(CombatantNature), nature) ? nature : CombatantNature.Unspecified;
        }

        public static CombatBodyKind LegacyBody(CombatantNature nature)
        {
            if (nature == CombatantNature.Construct) return CombatBodyKind.Artificial;
            return nature == CombatantNature.Manifestation ? CombatBodyKind.Manifested : CombatBodyKind.Organic;
        }

        public static bool IsNatureKnown(string requiredFlag, Func<string, bool> hasFlag)
        {
            return string.IsNullOrWhiteSpace(requiredFlag) || hasFlag?.Invoke(requiredFlag) == true;
        }

        public static CombatElementMask LegacyResistance(DamageType type)
        {
            switch (type)
            {
                case DamageType.Angelic: return CombatElementMask.Fire | CombatElementMask.Air;
                case DamageType.Demonic: return CombatElementMask.Water | CombatElementMask.Neikos;
                default: return CombatElementMask.NonElemental;
            }
        }
    }
}
