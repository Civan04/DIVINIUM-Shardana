using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class SettingsLanguagePageTests
    {
        [Test]
        public void LanguageHasItsOwnCompleteAuthoredPageAndNoChoicesInTheHub()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsLanguagePageBuilder.PrefabPath).GetComponent<SettingsMenuView>();
            Assert.That(view.HasCoreReferences, Is.True);
            var refs = new SerializedObject(view).FindProperty("references");
            var page = (CanvasGroup)refs.FindPropertyRelative("languagePage.group").objectReferenceValue;
            var hub = (CanvasGroup)refs.FindPropertyRelative("hub").objectReferenceValue;
            foreach (string language in new[] { "englishButton", "italianButton" })
            {
                var button = (Button)refs.FindPropertyRelative(language).objectReferenceValue;
                Assert.That(button.transform.IsChildOf(page.transform), Is.True);
                Assert.That(button.transform.IsChildOf(hub.transform), Is.False);
                Assert.That(button.GetComponent<UICommandGlyph>(), Is.Not.Null);
            }
            Assert.That(page.GetComponentsInChildren<Button>(true).Length, Is.EqualTo(4));
            Assert.That(page.GetComponentsInChildren<Slider>(true), Is.Empty);
            Assert.That(page.gameObject.activeSelf, Is.False);
            Assert.That(hub.transform.Find("Settings Hub Frame/Language Label").gameObject.activeSelf, Is.False);
            foreach (string command in new[] { "applyButton", "backButton" })
                Assert.That(((Button)refs.FindPropertyRelative("languagePage." + command).objectReferenceValue).GetComponent<UICommandGlyph>(), Is.Not.Null);
        }

        [Test]
        public void HubHasEightUniformCategoriesInTheApprovedFixedOrder()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsLanguagePageBuilder.PrefabPath).GetComponent<SettingsMenuView>();
            var refs = new SerializedObject(view).FindProperty("references");
            var buttons = SettingsLanguagePageBuilder.Categories.Select(name => (Button)refs.FindPropertyRelative(name).objectReferenceValue).ToArray();
            Assert.That(buttons.Select(button => button.transform.GetSiblingIndex()), Is.EqualTo(Enumerable.Range(0, 8)));
            Assert.That(buttons.Select(button => button.transform.parent).Distinct().Count(), Is.EqualTo(1));
            foreach (var button in buttons)
            {
                Assert.That(button.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(56));
                Assert.That(button.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit));
            }
            Assert.That(buttons.Last().navigation.selectOnDown, Is.SameAs(refs.FindPropertyRelative("hubBackButton").objectReferenceValue));
        }

        [TestCase("UI_Common", "common.display", "en", "Screen")]
        [TestCase("UI_Common", "common.display", "it", "Schermo")]
        [TestCase("UI_Settings", "settings.keyboard.title", "en", "Keyboard")]
        [TestCase("UI_Settings", "settings.keyboard.title", "it", "Tastiera")]
        [TestCase("UI_Settings", "settings.controller.title", "it", "Controller")]
        public void ShortCategoryNamesUseTheExistingUnityTables(string collection, string key, string locale, string expected)
        {
            var table = LocalizationEditorSettings.GetStringTableCollection(collection).StringTables.Single(value => value.LocaleIdentifier.Code == locale);
            Assert.That(table.GetEntry(key).Value, Is.EqualTo(expected));
        }
    }
}
