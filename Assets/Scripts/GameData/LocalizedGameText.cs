using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.GameData
{
    [Serializable]
    public sealed class LocalizedGameText
    {
        [SerializeField] private string tableName = "GameData";
        [SerializeField] private string entryKey;
        [SerializeField, TextArea(1, 8)] private string englishFallback;
        [SerializeField, TextArea(1, 8)] private string italianFallback;

        public string TableName => tableName;
        public string EntryKey => entryKey;
        public string EnglishFallback => englishFallback;
        public string ItalianFallback => italianFallback;
        public bool IsEmpty => string.IsNullOrEmpty(entryKey) &&
            string.IsNullOrEmpty(englishFallback) &&
            string.IsNullOrEmpty(italianFallback);

        public string Resolve()
        {
            if (!string.IsNullOrEmpty(tableName) && !string.IsNullOrEmpty(entryKey))
            {
                try
                {
                    string localized = LocalizationSettings.StringDatabase.GetLocalizedString(
                        tableName,
                        entryKey,
                        LocalizationSettings.SelectedLocale);
                    if (!string.IsNullOrEmpty(localized) &&
                        !localized.StartsWith("No translation found for", StringComparison.Ordinal))
                    {
                        return localized;
                    }
                }
                catch (Exception)
                {
                    // Fallbacks keep data-driven UI available while Localization initializes.
                }
            }

            string localeCode = LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : PlayerPrefs.GetString("divinium.language", "en");
            return localeCode.StartsWith("it", StringComparison.OrdinalIgnoreCase)
                ? italianFallback
                : englishFallback;
        }

        public void Configure(
            string key,
            string english,
            string italian,
            string table = "GameData")
        {
            tableName = table;
            entryKey = key;
            englishFallback = english;
            italianFallback = italian;
        }
    }
}
