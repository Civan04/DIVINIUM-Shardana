using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneEnglishCompletion
    {
        [Serializable] private sealed class Entry { public string italian, english; }
        [Serializable] private sealed class Catalog { public Entry[] entries; }
        [Serializable] private sealed class Change { public string path, property, before, after; }
        [Serializable] private sealed class Report { public List<Change> changes = new List<Change>(); }
        public static Dictionary<string, string> ReadTranslations() => JsonUtility.FromJson<Catalog>(
            File.ReadAllText("Tools/Localization/ChapterOneEnglishCompletion.json")).entries.ToDictionary(e => e.italian, e => e.english, StringComparer.Ordinal);
        public static readonly string[] Unchanged = { "Caliel", "Chamuel", "Cleito", "Jonah", "Kaelo", "Kaelo.", "Limarra", "Mari Ermi.", "No.", "Plip!", "Plip! Plip!", "Plip... prru!" };

        public static void Apply()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); var translations = ReadTranslations(); var report = new Report();
                foreach (string guid in AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/Dialogue/Chapter01" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var asset = AssetDatabase.LoadMainAssetAtPath(path); var data = new SerializedObject(asset); var property = data.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.name != "italianFallback" || string.IsNullOrEmpty(property.stringValue)) continue;
                        string italian = property.stringValue;
                        string prefix = property.propertyPath.Substring(0, property.propertyPath.Length - "italianFallback".Length);
                        var fallback = data.FindProperty(prefix + "englishFallback");
                        string key = data.FindProperty(prefix + "entryKey").stringValue;
                        var collection = LocalizationEditorSettings.GetStringTableCollection(data.FindProperty(prefix + "tableName").stringValue);
                        var english = collection?.StringTables.SingleOrDefault(t => t.LocaleIdentifier.Code == "en");
                        var entry = english?.GetEntry(key);
                        string translated = entry != null && !string.IsNullOrEmpty(entry.Value) && entry.Value != italian ? entry.Value :
                            !string.IsNullOrEmpty(fallback.stringValue) && fallback.stringValue != italian ? fallback.stringValue :
                            translations.TryGetValue(italian, out var value) ? value : VeinsEnglishFirstPass.English(italian);
                        if (translated == italian && !Unchanged.Contains(italian)) throw new InvalidDataException("Untranslated C1 line: " + path + "/" + key + ": " + italian);
                        if ((fallback.stringValue == italian || string.IsNullOrEmpty(fallback.stringValue)) && fallback.stringValue != translated)
                        {
                            report.changes.Add(new Change { path = path, property = fallback.propertyPath, before = fallback.stringValue, after = translated });
                            fallback.stringValue = translated;
                        }
                        if (entry != null && (entry.Value == italian || string.IsNullOrEmpty(entry.Value)) && entry.Value != translated)
                        {
                            report.changes.Add(new Change { path = AssetDatabase.GetAssetPath(english), property = key, before = entry.Value, after = translated });
                            entry.Value = translated; EditorUtility.SetDirty(english);
                        }
                    }
                    if (data.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
                }
                AssetDatabase.SaveAssets(); Directory.CreateDirectory(ChapterOneSpriteIntegration.Evidence);
                File.WriteAllText(ChapterOneSpriteIntegration.Evidence + "/EnglishChanges.json", JsonUtility.ToJson(report, true));
                Debug.Log("C1 ENGLISH COMPLETION PASSED: " + report.changes.Count + " English values updated; original Italian and narrative events preserved.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
