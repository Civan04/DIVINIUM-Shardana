using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.World
{
    internal static class ExplorationLocalization
    {
        private const string TableName = "UI_Exploration";

        public static string Get(
            string entryKey,
            string englishFallback,
            string italianFallback,
            params object[] arguments)
        {
            string value = string.Empty;
            try
            {
                value = LocalizationSettings.StringDatabase
                    .GetLocalizedString(
                        TableName,
                        entryKey,
                        LocalizationSettings.SelectedLocale);
            }
            catch (Exception)
            {
                // Fallbacks keep world interactions available during startup.
            }

            if (string.IsNullOrWhiteSpace(value) ||
                value.StartsWith(
                    "No translation found for",
                    StringComparison.Ordinal))
            {
                string localeCode =
                    LocalizationSettings.SelectedLocale != null
                        ? LocalizationSettings.SelectedLocale
                            .Identifier.Code
                        : PlayerPrefs.GetString(
                            "divinium.language",
                            "en");
                value = localeCode.StartsWith(
                    "it",
                    StringComparison.OrdinalIgnoreCase)
                        ? italianFallback
                        : englishFallback;
            }

            return arguments != null && arguments.Length > 0
                ? string.Format(value, arguments)
                : value;
        }
    }
}
