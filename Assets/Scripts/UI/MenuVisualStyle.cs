using UnityEngine;

namespace DiviniumShardana.UI
{
    internal static class MenuVisualStyle
    {
        public static readonly Color BackgroundColor = new Color(0.035f, 0.045f, 0.06f, 0.98f);
        public static readonly Color PanelColor = new Color(0.08f, 0.095f, 0.12f, 0.94f);
        public static readonly Color RowColor = new Color(0.12f, 0.14f, 0.16f, 0.94f);
        public static readonly Color SurfaceColor = new Color(0.065f, 0.075f, 0.09f, 0.98f);
        public static readonly Color GoldColor = new Color(0.92f, 0.72f, 0.36f, 1f);
        public static readonly Color TealColor = new Color(0.25f, 0.62f, 0.58f, 1f);
        public static readonly Color PaleTextColor = new Color(0.92f, 0.9f, 0.84f, 1f);
        public static readonly Color MutedTextColor = new Color(0.62f, 0.66f, 0.68f, 1f);

        private static Font displayFont;
        private static Font bodyFont;
        private static Font fallbackFont;

        public static Font GetFont(bool display)
        {
            return display ? GetDisplayFont() : GetBodyFont();
        }

        private static Font GetDisplayFont()
        {
            if (displayFont != null)
            {
                return displayFont;
            }

            Font foundFont = FindFont(
                new[]
                {
                    "AlegreyaSansSC-Medium",
                    "AlegreyaSansSC-Bold",
                    "Alegreya Sans SC Medium",
                    "Alegreya Sans SC Bold",
                    "Alegreya Sans SC"
                },
                new[]
                {
                    "Fonts/AlegreyaSansSC-Medium",
                    "Fonts/AlegreyaSansSC-Bold",
                    "Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium",
                    "Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Bold"
                });

            if (foundFont != null)
            {
                displayFont = foundFont;
            }

            return displayFont != null ? displayFont : GetFallbackFont();
        }

        private static Font GetBodyFont()
        {
            if (bodyFont != null)
            {
                return bodyFont;
            }

            Font foundFont = FindFont(
                new[]
                {
                    "Alegreya-Medium",
                    "Alegreya-Regular",
                    "Alegreya Medium",
                    "Alegreya Regular",
                    "Alegreya"
                },
                new[]
                {
                    "Fonts/Alegreya-Medium",
                    "Fonts/Alegreya-Regular",
                    "Fonts/Alegreya/static/Alegreya-Medium",
                    "Fonts/Alegreya/static/Alegreya-Regular"
                });

            if (foundFont != null)
            {
                bodyFont = foundFont;
            }

            return bodyFont != null ? bodyFont : GetFallbackFont();
        }

        private static Font FindFont(string[] loadedFontNames, string[] resourcePaths)
        {
            Font loadedFont = FindLoadedFont(loadedFontNames);
            if (loadedFont != null)
            {
                return loadedFont;
            }

            for (int i = 0; i < resourcePaths.Length; i++)
            {
                Font resourceFont = Resources.Load<Font>(resourcePaths[i]);
                if (resourceFont != null)
                {
                    return resourceFont;
                }
            }

            return null;
        }

        private static Font FindLoadedFont(string[] fontNames)
        {
            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < fonts.Length; i++)
            {
                Font font = fonts[i];
                if (font == null)
                {
                    continue;
                }

                for (int j = 0; j < fontNames.Length; j++)
                {
                    if (MatchesFontName(font.name, fontNames[j]))
                    {
                        return font;
                    }
                }
            }

            return null;
        }

        private static bool MatchesFontName(string fontName, string expectedName)
        {
            if (string.Equals(fontName, expectedName, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return NormalizeFontName(fontName) == NormalizeFontName(expectedName);
        }

        private static string NormalizeFontName(string value)
        {
            return value.Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace("_", string.Empty)
                .ToLowerInvariant();
        }

        private static Font GetFallbackFont()
        {
            if (fallbackFont != null)
            {
                return fallbackFont;
            }

            fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallbackFont != null ? fallbackFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
