using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.World
{
    [Serializable]
    public sealed class LocalizedWorldText
    {
        [SerializeField] private string tableName = "UI_World";
        [SerializeField] private string entryKey;
        [SerializeField] private string englishFallback;
        [SerializeField] private string italianFallback;

        public string EntryKey => entryKey;

        public string Resolve()
        {
            if (!string.IsNullOrEmpty(tableName) && !string.IsNullOrEmpty(entryKey))
            {
                try
                {
                    string localized = LocalizationSettings.StringDatabase.GetLocalizedString(tableName, entryKey, LocalizationSettings.SelectedLocale);
                    if (!string.IsNullOrEmpty(localized) && !localized.StartsWith("No translation found for", StringComparison.Ordinal))
                    {
                        return localized;
                    }
                }
                catch (Exception)
                {
                    // Fallback text keeps the world UI usable while Localization initializes.
                }
            }

            string localeCode = LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : PlayerPrefs.GetString("divinium.language", "en");
            return localeCode.StartsWith("it", StringComparison.OrdinalIgnoreCase) ? italianFallback : englishFallback;
        }

        public void Configure(string key, string english, string italian, string table = "UI_World")
        {
            tableName = table;
            entryKey = key;
            englishFallback = english;
            italianFallback = italian;
        }
    }
}
