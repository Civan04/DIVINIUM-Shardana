using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using UnityEngine;

namespace DiviniumShardana.UI
{
    [CreateAssetMenu(menuName = "DIVINIUM/UI/Game Icon Catalog", fileName = "GameIconCatalog")]
    public sealed class GameIconCatalog : ScriptableObject
    {
        [Serializable]
        private sealed class Entry
        {
            public string id;
            public Sprite sprite;
        }

        [SerializeField] private List<Entry> icons = new List<Entry>();
        public int Count => icons.Count;

        public Sprite Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            foreach (var entry in icons)
                if (string.Equals(entry.id, id, StringComparison.Ordinal)) return entry.sprite;
            return null;
        }

        public Sprite Element(CombatElement element, bool known = true)
        {
            if (!known) return Find("identity_unknown");
            switch (element)
            {
                case CombatElement.None: return Find("element_neutral");
                case CombatElement.Fire: return Find("element_fire");
                case CombatElement.Water: return Find("element_water");
                case CombatElement.Earth: return Find("element_earth");
                case CombatElement.Air: return Find("element_air");
                case CombatElement.Philotes: return Find("element_philotes");
                case CombatElement.Neikos: return Find("element_neikos");
                default: return Find("identity_unknown");
            }
        }

        public Sprite Nature(CombatantNature nature, CombatBodyKind body, bool known)
        {
            if (!known) return Find("identity_unknown");
            switch (CombatElements.ResolveNature(nature))
            {
                case CombatantNature.Human: return Find("nature_human");
                case CombatantNature.Angelic: return Find("nature_angelic");
                case CombatantNature.Demonic: return Find("nature_demonic");
                case CombatantNature.HumanAngelic: return Find("nature_human_angelic");
                case CombatantNature.HumanDemonic: return Find("nature_human_demonic");
                case CombatantNature.AngelicDemonic: return Find("nature_angelic_demonic");
                default: return Find(body == CombatBodyKind.Artificial ? "structure_artificial" : "identity_unknown");
            }
        }

        public void ConfigureSprites(IReadOnlyList<Sprite> sprites)
        {
            icons.Clear();
            foreach (var sprite in sprites)
            {
                if (sprite == null) continue;
                if (Find(sprite.name) != null) throw new ArgumentException("Duplicate game icon: " + sprite.name);
                icons.Add(new Entry { id = sprite.name, sprite = sprite });
            }
            icons.Sort((left, right) => string.Compare(left.id, right.id, StringComparison.Ordinal));
        }

        public bool AddIfMissing(string id, Sprite sprite)
        {
            foreach (var entry in icons)
            {
                if (entry.id != id) continue;
                if (entry.sprite != null) return false;
                entry.sprite = sprite; return true;
            }
            icons.Add(new Entry { id = id, sprite = sprite });
            icons.Sort((left, right) => string.Compare(left.id, right.id, StringComparison.Ordinal));
            return true;
        }
    }
}
