using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class SettingsLanguagePageBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/SettingsMenuView.prefab";
        public static readonly string[] Categories = { "gameplayCategoryButton", "audioCategoryButton", "graphicsCategoryButton", "displayCategoryButton",
            "keyboardCategoryButton", "controllerCategoryButton", "languageCategoryButton", "accessibilityCategoryButton" };

        [MenuItem("DIVINIUM/Settings/Install Language Page And Hub Order")]
        public static void Apply()
        {
            string before = File.ReadAllText(PrefabPath);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            bool changed;
            try
            {
                var view = root.GetComponent<SettingsMenuView>();
                var serialized = new SerializedObject(view);
                var refs = serialized.FindProperty("references");
                changed = refs.FindPropertyRelative("languagePage.group").objectReferenceValue == null;
                if (changed)
                {
                    var source = refs.FindPropertyRelative("audioPage");
                    var original = Get<CanvasGroup>(source, "group");
                    var page = Object.Instantiate(original.gameObject, original.transform.parent, false);
                    page.name = "Language Page";
                    var target = refs.FindPropertyRelative("languagePage");
                    foreach (string field in new[] { "group", "helpText", "dirtyText", "applyButton", "backButton" })
                    {
                        var component = (Component)source.FindPropertyRelative(field).objectReferenceValue;
                        target.FindPropertyRelative(field).objectReferenceValue = Remap(component, original.transform, page.transform);
                    }
                    var scroll = page.GetComponentInChildren<ScrollRect>(true);
                    foreach (Transform row in scroll.content.Cast<Transform>().ToArray()) Object.DestroyImmediate(row.gameObject);
                    var english = Get<Button>(refs, "englishButton");
                    var rowTransform = (RectTransform)english.transform.parent;
                    rowTransform.SetParent(scroll.content, false);
                    var rowLayout = rowTransform.GetComponent<LayoutElement>() ?? rowTransform.gameObject.AddComponent<LayoutElement>();
                    rowLayout.minHeight = rowLayout.preferredHeight = 60; rowLayout.flexibleHeight = 0;
                    rowTransform.gameObject.AddComponent<SettingsRowLayout>().Configure(60);
                    var horizontal = rowTransform.GetComponent<HorizontalLayoutGroup>();
                    horizontal.padding = new RectOffset(18, 18, 4, 4);
                    horizontal.childAlignment = TextAnchor.MiddleCenter; horizontal.childControlWidth = horizontal.childControlHeight = false;
                    horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = false; horizontal.spacing = 12;
                    foreach (var button in rowTransform.GetComponentsInChildren<Button>(true))
                        ((RectTransform)button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 52);
                    target.FindPropertyRelative("firstSelectable").objectReferenceValue = english;
                    foreach (var label in page.GetComponentsInChildren<MainMenuLocalizedText>(true))
                    {
                        if (label.EntryKey == "settings.audio.title") label.Configure(label.TargetText, "Language", "Lingua", "UI_Common", "common.language");
                        if (label.EntryKey == "settings.audio.help") label.Configure(label.TargetText,
                            "Choose the interface and text language, then confirm to apply it.",
                            "Scegli la lingua dell'interfaccia e dei testi, poi conferma per applicarla.", "UI_Settings", "settings.language.help");
                    }
                    var hub = Get<CanvasGroup>(refs, "hub");
                    var oldLabel = hub.transform.Find("Settings Hub Frame/Language Label");
                    if (oldLabel != null) oldLabel.gameObject.SetActive(false);
                    var template = Get<Button>(refs, "gameplayCategoryButton");
                    var category = Object.Instantiate(template, template.transform.parent, false);
                    category.name = "Language Category Button";
                    var categoryLabel = category.GetComponentInChildren<MainMenuLocalizedText>(true);
                    categoryLabel.Configure(categoryLabel.TargetText, "Language", "Lingua", "UI_Common", "common.language");
                    categoryLabel.TargetText.text = "Language";
                    refs.FindPropertyRelative("languageCategoryButton").objectReferenceValue = category;
                    page.SetActive(false);
                    ConfigureHub(refs);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var languageGroup = Get<CanvasGroup>(refs.FindPropertyRelative("languagePage"), "group");
                var frame = languageGroup.transform.Find("Audio Frame");
                if (frame != null) { frame.name = "Language Frame"; changed = true; }
                foreach (var label in languageGroup.GetComponentsInChildren<MainMenuLocalizedText>(true))
                    if (label.EntryKey == "common.language" && label.TargetText.text != "Language")
                    { label.TargetText.text = "Language"; changed = true; }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            if (changed)
            {
                File.WriteAllText(PrefabPath, PreserveUnrelatedRecords(before, File.ReadAllText(PrefabPath)), new UTF8Encoding(false));
                AssetDatabase.ImportAsset(PrefabPath);
            }
            SetTranslation("UI_Common", "common.display", "Screen", "Schermo");
            SetTranslation("UI_Settings", "settings.keyboard.title", "Keyboard", "Tastiera");
            SetTranslation("UI_Settings", "settings.controller.title", "Controller", "Controller");
            SetTranslation("UI_Settings", "settings.language.help", "Choose the interface and text language, then confirm to apply it.",
                "Scegli la lingua dell'interfaccia e dei testi, poi conferma per applicarla.");
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureHub(SerializedProperty refs)
        {
            var buttons = Categories.Select(name => Get<Button>(refs, name)).ToArray();
            var stack = (RectTransform)buttons[0].transform.parent;
            stack.sizeDelta = new Vector2(520, 518);
            var stackLayout = stack.GetComponent<VerticalLayoutGroup>();
            stackLayout.padding = new RectOffset(); stackLayout.spacing = 10;
            stackLayout.childControlWidth = stackLayout.childControlHeight = true;
            stackLayout.childForceExpandWidth = true; stackLayout.childForceExpandHeight = false;
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i]; button.transform.SetSiblingIndex(i);
                var layout = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = layout.preferredHeight = 56; layout.flexibleHeight = 0;
                var navigation = button.navigation; navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = i > 0 ? buttons[i-1] : Get<Button>(refs, "hubBackButton");
                navigation.selectOnDown = i+1 < buttons.Length ? buttons[i+1] : Get<Button>(refs, "hubBackButton");
                navigation.selectOnLeft = navigation.selectOnRight = null; button.navigation = navigation;
            }
            var back = Get<Button>(refs, "hubBackButton");
            var backNavigation = back.navigation; backNavigation.mode = Navigation.Mode.Explicit;
            backNavigation.selectOnUp = buttons.Last(); backNavigation.selectOnDown = buttons[0]; back.navigation = backNavigation;
            var frame = (RectTransform)stack.parent;
            frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 840);
            var frameLayout = frame.GetComponent<VerticalLayoutGroup>();
            frameLayout.padding = new RectOffset(24, 24, 24, 24); frameLayout.spacing = 24;
            frameLayout.childAlignment = TextAnchor.MiddleCenter;
            frameLayout.childControlWidth = frameLayout.childControlHeight = false;
            frameLayout.childForceExpandWidth = frameLayout.childForceExpandHeight = false;
        }

        private static Component Remap(Component source, Transform original, Transform clone)
        {
            string path = AnimationUtility.CalculateTransformPath(source.transform, original);
            return (string.IsNullOrEmpty(path) ? clone : clone.Find(path)).GetComponent(source.GetType());
        }
        private static T Get<T>(SerializedProperty refs, string field) where T : Object => (T)refs.FindPropertyRelative(field).objectReferenceValue;

        private static void SetTranslation(string collection, string key, string english, string italian)
        {
            var tables = LocalizationEditorSettings.GetStringTableCollection(collection);
            foreach (var table in tables.StringTables)
            {
                string value = table.LocaleIdentifier.Code == "it" ? italian : english;
                var entry = table.GetEntry(key);
                if (entry != null && entry.Value == value) continue;
                table.AddEntry(key, value); EditorUtility.SetDirty(table); EditorUtility.SetDirty(tables.SharedData);
            }
        }

        private static string PreserveUnrelatedRecords(string before, string after)
        {
            var header = new Regex(@"^--- !u!(\d+) &(-?\d+)[^\r\n]*\r?\n", RegexOptions.Multiline);
            var oldHeaders = header.Matches(before).Cast<Match>().ToArray();
            var old = oldHeaders.Select((m,i) => new { id = m.Groups[2].Value, body = before.Substring(m.Index,
                (i+1 < oldHeaders.Length ? oldHeaders[i+1].Index : before.Length)-m.Index) }).ToDictionary(x => x.id, x => x.body);
            var allowed = new HashSet<string> { "5f7201a12d95ffc409449d95f23cf332", "59f8146938fff824cb5fd77236b75775", "306cc8c2b49d7114eaa3623786fc2126", "30649d3a9faa99c48a7b1166b86bf2a0", "4e29b1a8efbd4b44bb3f3716e73f07ff" };
            foreach (string script in new[] { "SettingsMenuView", "MainMenuLocalizedText" }) allowed.Add(AssetDatabase.AssetPathToGUID("Assets/Scripts/UI/" + script + ".cs"));
            var current = header.Matches(after).Cast<Match>().ToArray();
            if (old.Keys.Except(current.Select(m => m.Groups[2].Value)).Any()) throw new InvalidOperationException("Language migration removed existing records.");
            var output = new StringBuilder(after.Substring(0, current[0].Index));
            for (int i = 0; i < current.Length; i++)
            {
                var m = current[i]; string body = after.Substring(m.Index, (i+1 < current.Length ? current[i+1].Index : after.Length)-m.Index);
                if (old.TryGetValue(m.Groups[2].Value, out string original) && m.Groups[1].Value != "1" && m.Groups[1].Value != "224" &&
                    !(m.Groups[1].Value == "114" && allowed.Any(guid => original.Contains("guid: " + guid)))) body = original;
                output.Append(body);
            }
            return output.ToString();
        }

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" || Application.productName != "Isolated C1 Save Tests")
                    throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); Debug.Log("Language page and settings hub installed."); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
