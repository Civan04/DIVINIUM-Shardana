using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;

namespace DiviniumShardana.Combat
{
    public static class CombatIdentityText
    {
        private static readonly Dictionary<string, LocalizedGameText> Labels = new Dictionary<string, LocalizedGameText>();

        private static string Text(string key, string english, string italian)
        {
            if (!Labels.TryGetValue(key, out var label))
            {
                label = new LocalizedGameText(); label.Configure(key, english, italian); Labels.Add(key, label);
            }
            return label.Resolve();
        }

        public static string Element(CombatElement element)
        {
            switch (element)
            {
                case CombatElement.Fire: return Text("element.fire", "Fire", "Fuoco");
                case CombatElement.Water: return Text("element.water", "Water", "Acqua");
                case CombatElement.Earth: return Text("element.earth", "Earth", "Terra");
                case CombatElement.Air: return Text("element.air", "Air", "Aria");
                case CombatElement.Philotes: return Text("element.philotes", "Philotes", "Philotes");
                case CombatElement.Neikos: return Text("element.neikos", "Neikos", "Neikos");
                default: return Text("element.none", "Non-elemental", "Non elementale");
            }
        }

        public static string Nature(CombatantNature nature, CombatBodyKind body, bool known)
        {
            if (!known) return Text("nature.unverified", "Unverified", "Non verificata");
            switch (CombatElements.ResolveNature(nature))
            {
                case CombatantNature.Human: return Text("nature.human", "Human", "Umano");
                case CombatantNature.Angelic: return Text("nature.angelic", "Angelic", "Angelico");
                case CombatantNature.Demonic: return Text("nature.demonic", "Demonic", "Demoniaco");
                case CombatantNature.HumanAngelic: return Text("nature.human_angelic", "Human / Angelic", "Umano / Angelico");
                case CombatantNature.HumanDemonic: return Text("nature.human_demonic", "Human / Demonic", "Umano / Demoniaco");
                case CombatantNature.AngelicDemonic: return Text("nature.angelic_demonic", "Angelic / Demonic", "Angelico / Demoniaco");
                default:
                    if (body == CombatBodyKind.Artificial)
                        return Text("nature.artificial", "Artificial construct", "Costrutto artificiale");
                    if (body == CombatBodyKind.Manifested)
                        return Text("nature.manifested", "Manifestation", "Manifestazione");
                    return Text("nature.organic", "Organic creature", "Creatura organica");
            }
        }

        public static string Character(CharacterDefinition definition, Func<string, bool> hasFlag)
        {
            return Nature(definition.Nature, definition.BodyKind,
                CombatElements.IsNatureKnown(definition.NatureRevealFlag, hasFlag)) + " | " + Element(definition.Element);
        }

        public static string Combatant(CombatantState actor, bool analyzed, Func<string, bool> hasFlag)
        {
            bool accessible = actor.Side == CombatSide.Party || analyzed;
            string nature = Nature(actor.Nature, actor.BodyKind, accessible &&
                CombatElements.IsNatureKnown(actor.NatureRevealFlag, hasFlag));
            return nature + " | " + (accessible ? Element(actor.Element)
                : Text("element.unverified", "Unverified element", "Elemento non verificato"));
        }
    }
}
