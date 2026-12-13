using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneEnglishCompletionTests
    {
        [Test] public void EveryC1DialogueHasEnglishFallbackAndEffectiveEnglishText()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/Dialogue/Chapter01" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path)); var p = data.GetIterator();
                while (p.Next(true))
                {
                    if (p.name != "italianFallback" || string.IsNullOrEmpty(p.stringValue)) continue;
                    string prefix = p.propertyPath.Substring(0, p.propertyPath.Length - "italianFallback".Length);
                    string italian = p.stringValue, english = data.FindProperty(prefix + "englishFallback").stringValue;
                    string key = data.FindProperty(prefix + "entryKey").stringValue;
                    Assert.That(english, Is.Not.Empty, path + "/" + key);
                    if (ChapterOneEnglishCompletion.Unchanged.Contains(italian)) continue;
                    Assert.That(english, Is.Not.EqualTo(italian), path + "/" + key + " fallback");
                    var table = LocalizationEditorSettings.GetStringTableCollection(data.FindProperty(prefix + "tableName").stringValue)
                        ?.StringTables.SingleOrDefault(t => t.LocaleIdentifier.Code == "en");
                    Assert.That(table?.GetEntry(key)?.Value ?? english, Is.Not.EqualTo(italian), path + "/" + key + " table");
                }
            }
        }
    }
}
