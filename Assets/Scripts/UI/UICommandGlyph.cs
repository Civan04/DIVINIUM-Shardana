using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class UICommandGlyph : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Selectable control;
        [SerializeField] private InputGlyphDisplay glyph;
        [SerializeField] private Text sourceLabel;
        [SerializeField] private string actionPath = "UI/Submit";
        [SerializeField] private bool alwaysVisible;
        private bool pointerInside;
        private string previousPath;

        public InputGlyphDisplay Glyph => glyph;
        public string ActionPath => actionPath;
        public bool AlwaysVisible => alwaysVisible;

        public void Configure(Selectable target, InputGlyphDisplay display, Text label, string path, bool always)
        {
            control = target; glyph = display; sourceLabel = label; actionPath = path; alwaysVisible = always; previousPath = null;
        }

        public void Refresh()
        {
            if (glyph == null || control == null) return;
            bool gamepad = UIInputHints.UsesGamepad;
            bool selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == control.gameObject;
            bool pointer = !gamepad && pointerInside && control is Button;
            bool labelVisible = sourceLabel == null || sourceLabel.isActiveAndEnabled && sourceLabel.color.a > .01f && !string.IsNullOrWhiteSpace(sourceLabel.text);
            bool visible = !string.IsNullOrEmpty(actionPath) && control.IsActive() && control.IsInteractable() && labelVisible && (alwaysVisible || selected || pointer);
            string path = null;
            if (visible)
            {
                if (actionPath.StartsWith("<")) path = actionPath;
                else path = UIInputHints.ResolvePath(UIInputHints.FindAction(pointer && actionPath == "UI/Submit" ? "UI/Click" : actionPath), gamepad, pointer && actionPath == "UI/Submit");
                visible = !string.IsNullOrEmpty(path);
            }
            glyph.gameObject.SetActive(visible);
            if (visible && path != previousPath)
            {
                glyph.SetControlPath(path, UIInputHints.Label(path));
                previousPath = path;
            }
        }

        private void OnEnable() { UIInputHints.Listen(); previousPath = null; pointerInside = false; Refresh(); }
        private void OnDisable() { pointerInside = false; if (glyph != null) glyph.gameObject.SetActive(false); }
        private void Update() => Refresh();
        public void OnPointerEnter(PointerEventData data) { pointerInside = true; Refresh(); }
        public void OnPointerExit(PointerEventData data) { pointerInside = false; Refresh(); }
        public void OnSelect(BaseEventData data) => Refresh();
        public void OnDeselect(BaseEventData data) => Refresh();
    }
}
