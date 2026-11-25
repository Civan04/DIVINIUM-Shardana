using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class VeinsEnglishFirstPass
    {
        [Serializable] internal sealed class Entry { public string italian, english; }
        [Serializable] private sealed class Catalog { public Entry[] entries; }
        [Serializable] private sealed class Change { public string path, property, before, after; }
        [Serializable] private sealed class Report { public List<Change> changes = new List<Change>(); }

        internal static readonly string[] DialogueFiles = {
            "JonahIntroduction", "VeinsServiceDoor", "VeinsJonahFollow", "FirstBattitoDiscovery",
            "FirstSupportApproach", "FirstBattitoRearm", "FirstBattitoBandages",
            "VeinsPatrolApproach", "VeinsCollectorView", "VeinsSupportDone"
        };
        private static Dictionary<string, string> translations;
        internal static IReadOnlyDictionary<string, string> Translations => translations ??= ReadCatalog();

        private static Dictionary<string, string> ReadCatalog()
        {
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText("Tools/Localization/VeinsEnglishFirstPass.json"));
            if (catalog?.entries == null || catalog.entries.Any(e => string.IsNullOrWhiteSpace(e.italian) || string.IsNullOrWhiteSpace(e.english)))
                throw new InvalidOperationException("Invalid Veins English catalog.");
            return catalog.entries.ToDictionary(e => e.italian, e => e.english, StringComparer.Ordinal);
        }

        internal static string English(string italian) => Translations.TryGetValue(italian, out string english) ? english : italian;

        public static void ApplyInIsolatedProject()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                var report = new Report();
                VeinsApprovedLayoutBuilder.ImportTextReviewModels();
                var collection = LocalizationEditorSettings.GetStringTableCollection("Dialogue");
                var italian = collection.StringTables.Single(t => t.LocaleIdentifier.Code == "it");
                var english = collection.StringTables.Single(t => t.LocaleIdentifier.Code == "en");
                foreach (string name in DialogueFiles)
                {
                    string path = VeinsDungeonDialogueBuilder.Folder + name + ".asset";
                    var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
                    if (asset == null) throw new InvalidOperationException(path);
                    var serialized = new SerializedObject(asset);
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.name != "italianFallback" || property.propertyType != SerializedPropertyType.String || string.IsNullOrEmpty(property.stringValue)) continue;
                        if (!Translations.TryGetValue(property.stringValue, out string translated))
                            throw new InvalidOperationException("Untranslated first-pass line: " + property.stringValue);
                        string prefix = property.propertyPath.Substring(0, property.propertyPath.Length - "italianFallback".Length);
                        var fallback = serialized.FindProperty(prefix + "englishFallback");
                        string key = serialized.FindProperty(prefix + "entryKey").stringValue;
                        var source = italian.GetEntry(key);
                        var target = english.GetEntry(key);
                        if (source == null || source.Value != property.stringValue || target == null)
                            throw new InvalidOperationException("Dialogue/table mismatch: " + key);
                        if (target.Value != property.stringValue && target.Value != translated)
                            throw new InvalidOperationException("Do not overwrite a distinct existing translation: " + key);
                        if (fallback.stringValue != property.stringValue && fallback.stringValue != translated)
                            throw new InvalidOperationException("Do not overwrite a distinct fallback: " + key);
                        if (target.Value != translated)
                        {
                            report.changes.Add(new Change { path = AssetDatabase.GetAssetPath(english), property = key, before = target.Value, after = translated });
                            target.Value = translated;
                            EditorUtility.SetDirty(english);
                        }
                        if (fallback.stringValue != translated)
                        {
                            report.changes.Add(new Change { path = path, property = fallback.propertyPath, before = fallback.stringValue, after = translated });
                            fallback.stringValue = translated;
                        }
                    }
                    if (serialized.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
                }
                AssetDatabase.SaveAssets();
                Directory.CreateDirectory("Library/VeinsEnglishFirstPass");
                File.WriteAllText("Library/VeinsEnglishFirstPass/Changes.json", JsonUtility.ToJson(report, true));
                Debug.Log("VEINS ENGLISH FIRST PASS: " + DialogueFiles.Length + " conversations; " + report.changes.Count + " English values changed. Italian and narrative data unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
