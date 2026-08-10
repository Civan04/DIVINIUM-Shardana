using DiviniumShardana.Combat;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class CombatPreferencesBuilder
    {
        private const string CombatViewPrefabPath =
            "Assets/Prefabs/UI/CombatView.prefab";

        [MenuItem("DIVINIUM/Combat/Configure Combat Preferences UI")]
        public static void ConfigureCombatPreferencesUi()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                CombatViewPrefabPath);
            try
            {
                CombatView view = root.GetComponent<CombatView>();
                Transform combatLog = FindDescendant(
                    root.transform,
                    "Combat Log");
                Transform planButtons = FindDescendant(
                    root.transform,
                    "Plan Buttons");
                Transform backButton = FindDescendant(
                    planButtons,
                    "Back");
                Transform confirmButton = FindDescendant(
                    planButtons,
                    "Confirm");
                if (view == null || combatLog == null ||
                    planButtons == null || backButton == null ||
                    confirmButton == null)
                {
                    throw new MissingReferenceException(
                        "CombatView prefab is missing its log or plan controls.");
                }

                Transform toggle = FindDescendant(
                    planButtons,
                    "Combat Log Toggle");
                if (toggle == null)
                {
                    toggle = Object.Instantiate(
                        backButton.gameObject,
                        planButtons,
                        false).transform;
                    toggle.name = "Combat Log Toggle";
                }
                toggle.SetSiblingIndex(confirmButton.GetSiblingIndex());

                Button toggleButton = toggle.GetComponent<Button>();
                Text toggleLabel = toggleButton != null
                    ? toggleButton.GetComponentInChildren<Text>(true)
                    : null;
                if (toggleButton == null || toggleLabel == null)
                {
                    throw new MissingReferenceException(
                        "Combat Log Toggle is missing its Button or label.");
                }
                toggleButton.onClick = new Button.ButtonClickedEvent();
                toggleLabel.text = "Show log";

                var serializedView = new SerializedObject(view);
                serializedView.FindProperty("logRoot")
                    .objectReferenceValue = combatLog.gameObject;
                serializedView.FindProperty("logToggleButton")
                    .objectReferenceValue = toggleButton;
                serializedView.FindProperty("logToggleButtonLabel")
                    .objectReferenceValue = toggleLabel;
                serializedView.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(
                    root,
                    CombatViewPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetLocalizationEntries();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Combat log toggle and preference references configured.");
        }

        private static void SetLocalizationEntries()
        {
            StringTableCollection collection = LocalizationEditorSettings
                .GetStringTableCollection("UI_Combat");
            if (collection == null)
            {
                throw new MissingReferenceException(
                    "UI_Combat localization collection is missing.");
            }

            StringTable english = collection.GetTable("en") as StringTable;
            StringTable italian = collection.GetTable("it") as StringTable;
            if (english == null || italian == null)
            {
                throw new MissingReferenceException(
                    "UI_Combat requires English and Italian tables.");
            }

            SetEntry(english, "button.log_open", "Show log");
            SetEntry(italian, "button.log_open", "Mostra registro");
            SetEntry(english, "button.log_close", "Hide log");
            SetEntry(italian, "button.log_close", "Nascondi registro");
            EditorUtility.SetDirty(english);
            EditorUtility.SetDirty(italian);
            EditorUtility.SetDirty(english.SharedData);
        }

        private static void SetEntry(
            StringTable table,
            string key,
            string value)
        {
            StringTableEntry entry = table.GetEntry(key);
            if (entry == null)
            {
                table.AddEntry(key, value);
            }
            else
            {
                entry.Value = value;
            }
        }

        private static Transform FindDescendant(
            Transform root,
            string name)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == name)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
