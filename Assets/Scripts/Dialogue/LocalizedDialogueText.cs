using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Dialogue
{
    [Serializable]
    public sealed class LocalizedDialogueText
    {
        [SerializeField] private string tableName = "Dialogue";
        [SerializeField] private string entryKey;
        [SerializeField, TextArea(1, 6)] private string englishFallback;
        [SerializeField, TextArea(1, 6)] private string italianFallback;

        public string TableName => tableName;
        public string EntryKey => entryKey;
        public string EnglishFallback => englishFallback;
        public string ItalianFallback => italianFallback;
        public bool IsEmpty => string.IsNullOrEmpty(entryKey) && string.IsNullOrEmpty(englishFallback) && string.IsNullOrEmpty(italianFallback);

        public string Resolve()
        {
            return DialogueLocalization.Resolve(tableName, entryKey, englishFallback, italianFallback);
        }

        public void Configure(string key, string english, string italian, string table = "Dialogue")
        {
            tableName = table;
            entryKey = key;
            englishFallback = english;
            italianFallback = italian;
        }
    }

    public static class DialogueLocalization
    {
        private const string LanguagePreferenceKey = "divinium.language";

        public static string Resolve(string tableName, string entryKey, string englishFallback, string italianFallback)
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
                    // Fallback text keeps dialogue usable while Localization initializes.
                }
            }

            return IsItalian ? italianFallback : englishFallback;
        }

        public static string ResolveUi(string entryKey, string englishFallback, string italianFallback)
        {
            return Resolve("UI_Dialogue", entryKey, englishFallback, italianFallback);
        }

        private static bool IsItalian
        {
            get
            {
                string selectedCode = LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : string.Empty;
                if (!string.IsNullOrEmpty(selectedCode))
                {
                    return selectedCode.StartsWith("it", StringComparison.OrdinalIgnoreCase);
                }
                return PlayerPrefs.GetString(LanguagePreferenceKey, "en").StartsWith("it", StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
