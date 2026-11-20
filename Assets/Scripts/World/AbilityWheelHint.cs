using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.World
{
    public sealed class AbilityWheelHint : MonoBehaviour
    {
        private InputGlyphDisplay glyph;
        private string action;
        public void Configure(InputGlyphDisplay display, string path) { glyph = display; action = path; }
        private void Update()
        {
            var path = UIInputHints.ResolvePath(UIInputHints.FindAction(action), UIInputHints.UsesGamepad);
            glyph?.SetControlPath(path, UIInputHints.Label(path));
        }
    }
}
