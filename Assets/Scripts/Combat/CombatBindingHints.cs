using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace DiviniumShardana.Combat
{
    public sealed class CombatBindingHints : MonoBehaviour
    {
        public InputGlyphDisplay[] backGlyphs;
        public InputGlyphDisplay[] confirmGlyphs;
        private string previousBack, previousConfirm;
        public static InputAction CancelAction => UIInputHints.CancelAction;
        public static InputAction SubmitAction => UIInputHints.FindAction("UI/Submit");

        public static string ResolvePath(InputAction action, bool gamepad)
        {
            return UIInputHints.ResolvePath(action, gamepad);
        }

        public void Refresh()
        {
            bool gamepad = UIInputHints.UsesGamepad;
            string back = ResolvePath(CancelAction, gamepad), confirm = ResolvePath(SubmitAction, gamepad);
            if (back != previousBack) { Apply(backGlyphs, back); previousBack = back; }
            if (confirm != previousConfirm) { Apply(confirmGlyphs, confirm); previousConfirm = confirm; }
        }

        private static void Apply(InputGlyphDisplay[] glyphs, string path)
        {
            if (glyphs == null) return;
            string label = path == null ? "?" : InputControlPath.ToHumanReadableString(path,
                InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames);
            foreach (var glyph in glyphs) if (glyph != null) glyph.SetControlPath(path, label);
        }
        private void OnEnable() { previousBack = previousConfirm = "unresolved"; }
        private void Update() { Refresh(); }
    }
}
