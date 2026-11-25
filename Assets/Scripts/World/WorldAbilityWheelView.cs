using System;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    // Runtime presentation; availability and invocation remain owned by WorldAbilityWheel.
    public sealed class WorldAbilityWheelView : MonoBehaviour
    {
        private readonly Button[] buttons = new Button[AbilityWheelSector.Count];
        private readonly Image[] icons = new Image[AbilityWheelSector.Count];
        private readonly AbilityWheelSector[] borders = new AbilityWheelSector[AbilityWheelSector.Count];
        private Text character, ability, description, availability;
        private Image centerIcon;
        private GameIconCatalog catalog;
        private readonly bool[] available = new bool[AbilityWheelSector.Count];
        public int SelectedIndex { get; private set; }
        public bool IsAvailable(int index) => index >= 0 && index < available.Length && available[index];
        public static readonly Color VisionColor = new Color32(103, 196, 239, 255);
        public static readonly Color SupportColor = new Color32(233, 188, 92, 255);

        public void Build(Action<int> activate)
        {
            catalog = Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            var veil = Node("Velo", transform, Vector2.zero, Vector2.zero);
            veil.anchorMin = Vector2.zero; veil.anchorMax = Vector2.one; veil.offsetMin = veil.offsetMax = Vector2.zero;
            veil.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .6f);
            var center = Node("Fondo della scheda", transform, Vector2.zero, Vector2.one * 240).gameObject.AddComponent<AbilityWheelCenter>();
            center.color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(this), .97f); center.raycastTarget = false;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var rect = Node("Settore " + (i + 1), transform, Vector2.zero, Vector2.one * 440);
                var sector = rect.gameObject.AddComponent<AbilityWheelSector>(); sector.Index = i; sector.Focused = Select;
                var button = rect.gameObject.AddComponent<Button>(); buttons[i] = button; button.targetGraphic = sector;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var colors = button.colors; colors.normalColor = DiviniumUiPalette.Abyss(this);
                colors.highlightedColor = colors.selectedColor = DiviniumUiPalette.Slate(this);
                colors.pressedColor = DiviniumUiPalette.Bronze(this); button.colors = colors;
                button.onClick.AddListener(() => { Select(index); if (IsAvailable(index)) activate(index); });
                var border = Node("Bordo bronzo", rect, Vector2.zero, Vector2.one * 440).gameObject.AddComponent<AbilityWheelSector>();
                border.Index = i; border.BorderOnly = true; border.raycastTarget = false; borders[i] = border;
                icons[i] = Icon(rect, "Icona", AbilityWheelSector.Direction(i) * 172, 46);
            }
            centerIcon = Icon(transform, "Abilita selezionata", new Vector2(0, 78), 32);
            character = Label(transform, "Personaggio", new Vector2(0, 46), new Vector2(198, 24), 18);
            ability = Label(transform, "Abilita", new Vector2(0, 8), new Vector2(210, 56), 23);
            description = Label(transform, "Descrizione", new Vector2(0, -48), new Vector2(180, 60), 16);
            availability = Label(transform, "Disponibilita", new Vector2(0, -88), new Vector2(150, 20), 14);
            Label(transform, ExplorationLocalization.Get("ability.title", "Abilities", "Abilit\u00e0"), new Vector2(0, 266), new Vector2(400, 40), 26);
            Hint("UI/Submit", ExplorationLocalization.Get("ability.confirm", "Confirm", "Conferma"), -100);
            Hint("UI/Cancel", ExplorationLocalization.Get("ability.back", "Back", "Indietro"), 100);
        }

        public void Open(bool kaelo, bool jonah)
        {
            for (int i = 0; i < available.Length; i++)
            {
                available[i] = i == 0 ? kaelo : i == 1 && jonah;
                icons[i].sprite = catalog?.Find(available[i] ? i == 0 ? "ability_vision" : "ability_support" : "ability_locked");
                icons[i].color = available[i] ? i == 0 ? VisionColor : SupportColor : DiviniumUiPalette.InactiveText(this) * new Color(1, 1, 1, .45f);
            }
            gameObject.SetActive(true);
            Select(kaelo ? 0 : jonah ? 1 : 0);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= buttons.Length) return;
            SelectedIndex = index;
            if (EventSystem.current?.currentSelectedGameObject != buttons[index].gameObject) buttons[index].Select();
            for (int i = 0; i < borders.Length; i++)
                borders[i].color = i == index ? IsAvailable(i) ? i == 0 ? VisionColor : SupportColor : DiviniumUiPalette.MutedGold(this)
                    : DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Bronze(this), .55f);
            bool unlocked = IsAvailable(index);
            character.text = unlocked ? index == 0 ? "Kaelo" : "Jonah" : "???";
            ability.text = unlocked ? index == 0 ? ExplorationLocalization.Get("ability.vision", "Abyssal Sight", "Vista Abissale")
                : ExplorationLocalization.Get("ability.support", "Support", "Sostenere")
                : ExplorationLocalization.Get("ability.locked", "Unavailable", "Non disponibile");
            description.text = !unlocked ? string.Empty : index == 0
                ? ExplorationLocalization.Get("ability.vision.description", "Reveals hidden spaces and traces nearby.", "Rivela spazi nascosti e tracce nelle vicinanze.")
                : ExplorationLocalization.Get("ability.support.description", "Jonah holds up nearby obstacles to open a passage.", "Jonah sostiene gli ostacoli vicini e apre il passaggio.");
            availability.text = unlocked ? string.Empty : ExplorationLocalization.Get("ability.locked.hint", "Not yet discovered", "Ancora da scoprire");
            centerIcon.sprite = icons[index].sprite; centerIcon.color = icons[index].color;
            ability.color = unlocked ? index == 0 ? VisionColor : SupportColor : DiviniumUiPalette.PrimaryText(this);
        }

        private Image Icon(Transform parent, string name, Vector2 position, int size)
        {
            var image = Node(name, parent, position, Vector2.one * size).gameObject.AddComponent<Image>();
            image.preserveAspect = true; image.raycastTarget = false; return image;
        }

        private void Hint(string action, string caption, float x)
        {
            Label(transform, caption, new Vector2(x + 25, -266), new Vector2(122, 38), 18);
            var fallback = Label(transform, "Binding", new Vector2(x - 65, -266), new Vector2(54, 36), 16);
            var image = Icon(fallback.transform, "Tasto", Vector2.zero, 32);
            var glyph = fallback.gameObject.AddComponent<InputGlyphDisplay>(); glyph.Configure(null, image, fallback);
            fallback.gameObject.AddComponent<AbilityWheelHint>().Configure(glyph, action);
        }

        private Text Label(Transform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var text = Node(name, parent, position, size).gameObject.AddComponent<Text>();
            text.font = DiviniumUiThemeContext.Resolve(this)?.BodyFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = name; text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter;
            text.color = DiviniumUiPalette.PrimaryText(this); text.raycastTarget = false;
            return text;
        }

        private static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
        }
    }
}
