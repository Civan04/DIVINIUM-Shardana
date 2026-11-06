using System;
using DiviniumShardana.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class CombatIdentityIconView : MonoBehaviour
    {
        [SerializeField] private GameIconCatalog catalog;
        [SerializeField] private Image natureIcon;
        [SerializeField] private Image elementIcon;
        public Image NatureIcon => natureIcon;
        public Image ElementIcon => elementIcon;

        public void Configure(GameIconCatalog source, Image nature, Image element)
        {
            catalog = source; natureIcon = nature; elementIcon = element;
        }

        public void Present(CharacterDefinition character, Func<string, bool> hasFlag)
        {
            if (character == null) { Clear(); return; }
            Apply(character.Nature, character.BodyKind, character.Element,
                CombatElements.IsNatureKnown(character.NatureRevealFlag, hasFlag), true);
        }

        public void Present(CombatantState actor, bool analyzed, Func<string, bool> hasFlag)
        {
            if (actor == null) { Clear(); return; }
            bool accessible = actor.Side == CombatSide.Party || analyzed;
            Apply(actor.Nature, actor.BodyKind, actor.Element,
                accessible && CombatElements.IsNatureKnown(actor.NatureRevealFlag, hasFlag), accessible);
        }

        private void Apply(CombatantNature nature, CombatBodyKind body, CombatElement element,
            bool natureKnown, bool elementKnown)
        {
            Set(natureIcon, catalog != null ? catalog.Nature(nature, body, natureKnown) : null);
            Set(elementIcon, catalog != null ? catalog.Element(element, elementKnown) : null);
        }

        private void Clear() { Set(natureIcon, null); Set(elementIcon, null); }

        private static void Set(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = false;
            image.gameObject.SetActive(sprite != null);
        }
    }
}
