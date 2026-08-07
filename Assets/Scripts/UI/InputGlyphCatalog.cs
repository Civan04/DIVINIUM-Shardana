using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.UI
{
    [CreateAssetMenu(
        menuName = "DIVINIUM/UI/Input Glyph Catalog",
        fileName = "InputGlyphCatalog")]
    public sealed class InputGlyphCatalog : ScriptableObject
    {
        [Serializable]
        private sealed class GlyphEntry
        {
            [SerializeField] private string glyphName;
            [SerializeField] private Sprite sprite;

            public string GlyphName => glyphName;
            public Sprite Sprite => sprite;

            public GlyphEntry(string name, Sprite glyphSprite)
            {
                glyphName = name;
                sprite = glyphSprite;
            }
        }

        [SerializeField] private List<GlyphEntry> glyphs =
            new List<GlyphEntry>();

        private Dictionary<string, Sprite> spriteLookup;

        public int Count => glyphs?.Count ?? 0;

        public bool TryGetSpriteForControlPath(
            string controlPath,
            out Sprite sprite)
        {
            string glyphName = GetGlyphNameForControlPath(controlPath);
            return TryGetSprite(glyphName, out sprite);
        }

        public bool TryGetSprite(string glyphName, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrWhiteSpace(glyphName))
            {
                return false;
            }

            EnsureLookup();
            return spriteLookup.TryGetValue(glyphName, out sprite) &&
                sprite != null;
        }

        public void ConfigureSprites(IReadOnlyList<Sprite> sprites)
        {
            glyphs.Clear();
            if (sprites != null)
            {
                for (int i = 0; i < sprites.Count; i++)
                {
                    Sprite sprite = sprites[i];
                    if (sprite != null && !string.IsNullOrWhiteSpace(sprite.name))
                    {
                        glyphs.Add(new GlyphEntry(sprite.name, sprite));
                    }
                }
            }

            glyphs.Sort((left, right) => string.Compare(
                left.GlyphName,
                right.GlyphName,
                StringComparison.Ordinal));
            spriteLookup = null;
        }

        public static string GetGlyphNameForControlPath(string controlPath)
        {
            if (string.IsNullOrWhiteSpace(controlPath))
            {
                return string.Empty;
            }

            string path = controlPath.Trim().Replace('\\', '/');
            string lowerPath = path.ToLowerInvariant();
            if (lowerPath.Contains("mouse"))
            {
                return GetMouseGlyph(lowerPath);
            }

            if (lowerPath.Contains("keyboard"))
            {
                return GetKeyboardGlyph(GetLastControlName(lowerPath));
            }

            if (lowerPath.Contains("gamepad") ||
                lowerPath.Contains("controller") ||
                lowerPath.Contains("xinput") ||
                lowerPath.Contains("dualshock") ||
                lowerPath.Contains("dualsense"))
            {
                return GetGamepadGlyph(lowerPath);
            }

            return string.Empty;
        }

        private static string GetMouseGlyph(string path)
        {
            string control = GetLastControlName(path);
            switch (control)
            {
                case "leftbutton":
                case "press":
                    return "ml";
                case "middlebutton":
                    return "mm";
                case "rightbutton":
                    return "mr";
                default:
                    return "mouse";
            }
        }

        private static string GetKeyboardGlyph(string control)
        {
            if (control.Length == 1 &&
                ((control[0] >= 'a' && control[0] <= 'z') ||
                 (control[0] >= '0' && control[0] <= '9')))
            {
                return control;
            }

            if (control.StartsWith("digit", StringComparison.Ordinal) &&
                control.Length == 6)
            {
                return control.Substring(5, 1);
            }

            switch (control)
            {
                case "uparrow": return "ku";
                case "downarrow": return "kd";
                case "leftarrow": return "kl";
                case "rightarrow": return "kr";
                case "leftshift":
                case "rightshift":
                case "shift": return "shift";
                case "leftctrl":
                case "rightctrl":
                case "ctrl": return "ctrl";
                case "leftalt":
                case "rightalt":
                case "alt": return "alt";
                case "enter":
                case "numpadenter": return "enter";
                case "escape": return "esc";
                case "space": return "space";
                case "tab": return "tab";
                case "backspace": return "backspace";
                case "delete": return "del";
                case "insert": return "ins";
                case "pageup": return "pageup";
                case "pagedown": return "pagedown";
                case "home": return "home";
                case "end": return "end";
                case "capslock": return "capslock";
                case "numlock": return "numlock";
                case "printscreen": return "prtscrn";
                case "backquote": return "~";
                case "minus": return "-";
                case "equals": return "+";
                case "leftbracket": return "[";
                case "rightbracket": return "]";
                case "semicolon": return ";";
                case "quote": return "quote";
                case "comma": return "less";
                case "period": return "more";
                case "slash": return "slash";
                case "backslash": return "slash";
                case "numpadplus": return "n+";
                case "numpadminus": return "n-";
                case "numpadmultiply": return "asterisk";
                default:
                    return control.StartsWith("f", StringComparison.Ordinal)
                        ? control
                        : string.Empty;
            }
        }

        private static string GetGamepadGlyph(string path)
        {
            if (path.Contains("/dpad/left")) return "dl";
            if (path.Contains("/dpad/right")) return "dr";
            if (path.Contains("/dpad/up")) return "du";
            if (path.Contains("/dpad/down")) return "dd";

            string control = GetLastControlName(path);
            switch (control)
            {
                case "buttonsouth": return "xa";
                case "buttoneast": return "xb";
                case "buttonwest": return "xx";
                case "buttonnorth": return "xy";
                case "leftshoulder": return "lb";
                case "rightshoulder": return "rb";
                case "lefttrigger": return "lt";
                case "righttrigger": return "rt";
                case "leftstick": return "jl";
                case "rightstick": return "jr";
                case "leftstickpress": return "jlclick";
                case "rightstickpress": return "jrclick";
                case "dpad": return "dpad";
                case "start": return "xmenu";
                case "select": return "share";
                default: return string.Empty;
            }
        }

        private static string GetLastControlName(string path)
        {
            int separator = path.LastIndexOf('/');
            return separator >= 0 && separator + 1 < path.Length
                ? path.Substring(separator + 1)
                : path;
        }

        private void EnsureLookup()
        {
            if (spriteLookup != null)
            {
                return;
            }

            spriteLookup = new Dictionary<string, Sprite>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; glyphs != null && i < glyphs.Count; i++)
            {
                GlyphEntry entry = glyphs[i];
                if (entry?.Sprite != null &&
                    !string.IsNullOrWhiteSpace(entry.GlyphName))
                {
                    spriteLookup[entry.GlyphName] = entry.Sprite;
                }
            }
        }

        private void OnValidate()
        {
            spriteLookup = null;
        }
    }
}
