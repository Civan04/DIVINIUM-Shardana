using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.World
{
    public sealed class AbilityWheelHint : MonoBehaviour
    {
        private InputGlyphDisplay glyph;
        private string action;
        private InputAction configuredAction;
        public void Configure(InputGlyphDisplay display, string path, InputAction source = null) { glyph = display; action = path; configuredAction = source; }
        private void Update()
        {
            var path = UIInputHints.ResolvePath(configuredAction ?? UIInputHints.FindAction(action), UIInputHints.UsesGamepad);
            glyph?.SetControlPath(path, UIInputHints.Label(path));
        }
    }
}
