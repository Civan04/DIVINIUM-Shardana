using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsUvEnglishTests
    {
        [Serializable] private sealed class NativeModel { public NativeElement[] elements; }
        [Serializable] private sealed class NativeElement { public string name; public float[] from, to; public NativeFaces faces; }
        [Serializable] private sealed class NativeFaces { public NativeFace north, south; }
        [Serializable] private sealed class NativeFace { public float[] uv; }

        [Test]
        public void HydraulicLintelsAndFoundationsUseTheSameFloorTextureDatum()
        {
            var native = JsonUtility.FromJson<NativeModel>(File.ReadAllText("Assets/Art/Environment/Chapter01/Veins/Sources/VeinsChannelStraight.bbmodel"));
            var stone = native.elements.Where(e => e.name == "Hydraulic mouth wall-matched stone").ToArray();
            var footing = native.elements.Where(e => e.name == "Hydraulic mouth damp foundation").ToArray();
            Assert.That(stone.Length, Is.EqualTo(16)); Assert.That(footing.Length, Is.EqualTo(16));
            foreach (var item in stone.Concat(footing))
            foreach (var face in new[] { item.faces.north, item.faces.south })
            {
                Assert.That(face.uv[1], Is.EqualTo(128 - item.to[1]).Within(.001));
                Assert.That(face.uv[3], Is.EqualTo(128 - item.from[1]).Within(.001));
                Assert.That(face.uv[1],Is.InRange(0,256));Assert.That(face.uv[3],Is.InRange(0,256));
            }
        }

        [Test]
        public void FirstPassTablesFallbacksAndCatalogAgreeIncludingEveryChoice()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("Dialogue");
            var english = collection.StringTables.Single(t => t.LocaleIdentifier.Code == "en");
            var italian = collection.StringTables.Single(t => t.LocaleIdentifier.Code == "it");
            int checkedValues = 0;
            foreach (string name in VeinsEnglishFirstPass.DialogueFiles)
            {
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(VeinsDungeonDialogueBuilder.Folder + name + ".asset");
                var serialized = new SerializedObject(asset); var p = serialized.GetIterator();
                while (p.Next(true))
                {
                    if (p.name != "italianFallback" || p.propertyType != SerializedPropertyType.String || string.IsNullOrEmpty(p.stringValue)) continue;
                    Assert.That(VeinsEnglishFirstPass.Translations.ContainsKey(p.stringValue), Is.True, p.stringValue);
                    string prefix = p.propertyPath.Substring(0, p.propertyPath.Length - "italianFallback".Length);
                    string key = serialized.FindProperty(prefix + "entryKey").stringValue;
                    string translation = VeinsEnglishFirstPass.English(p.stringValue);
                    Assert.That(serialized.FindProperty(prefix + "englishFallback").stringValue, Is.EqualTo(translation), key);
                    Assert.That(english.GetEntry(key)?.Value, Is.EqualTo(translation), key);
                    Assert.That(italian.GetEntry(key)?.Value, Is.EqualTo(p.stringValue), key);
                    checkedValues++;
                }
            }
            Assert.That(checkedValues, Is.EqualTo(65));
        }

        [TestCase("en", "Yes. It shut behind me. It won't open from this side.")]
        [TestCase("it", "S\u00ec. Si \u00e8 richiusa dietro di me. Da questo lato non si apre.")]
        public void SwitchingLanguageResolvesTheSameAuthoredDialogue(string locale, string expected)
        {
            var previous = LocalizationSettings.SelectedLocale;
            try
            {
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(VeinsDungeonDialogueBuilder.Folder + "VeinsServiceDoor.asset");
                Assert.That(asset.Nodes.Single(n => n.nodeId == "line_1").text.Resolve(), Is.EqualTo(expected));
            }
            finally { LocalizationSettings.SelectedLocale = previous; }
        }

        [Test]
        public void UntranslatedLinesRemainExplicitlyOutsideTheFirstPass()
        {
            const string source = "Questa riga non appartiene al primo blocco.";
            Assert.That(VeinsEnglishFirstPass.English(source), Is.EqualTo(source));
            Assert.That(VeinsEnglishFirstPass.English("S\u00ec. Adesso la tengono i fermi, non io."), Is.EqualTo("Yes. The supports are holding it now, not me."));
        }
    }
}
