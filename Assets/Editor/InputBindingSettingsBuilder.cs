using System;
using System.Collections.Generic;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class InputBindingSettingsBuilder
    {
        private const string SettingsPrefabPath =
            "Assets/Prefabs/UI/SettingsMenuView.prefab";
        private const string SettingsTableName = "UI_Settings";
        private const float RowHeight = 60f;
        private const float ChildHeight = 36f;
        private const float LabelWidth = 380f;
        private const float ValueWidth = 270f;
        private const float ActionWidth = 170f;
        private const float SingleControlWidth =
            ValueWidth + ActionWidth + 10f;

        private static readonly string[] KeyboardRowNames =
        {
            "move_up Binding Row",
            "move_down Binding Row",
            "move_left Binding Row",
            "move_right Binding Row",
            "Pause Binding Row",
            "Game Menu Binding Row",
            "attack Binding Row",
            "interact Binding Row",
            "sprint Binding Row",
            "previous Binding Row",
            "next Binding Row",
            "dialogue_auto Binding Row", "dialogue_fast Binding Row", "dialogue_log Binding Row", "world_ability Binding Row"
        };

        private static readonly string[] ControllerRowNames =
        {
            "Pause Binding Row",
            "Game Menu Binding Row",
            "attack Binding Row",
            "interact Binding Row",
            "sprint Binding Row",
            "previous Binding Row",
            "next Binding Row",
            "dialogue_auto Binding Row", "dialogue_fast Binding Row", "dialogue_log Binding Row", "world_ability Binding Row"
        };

        [MenuItem("DIVINIUM/Settings/Complete Input Bindings")]
        public static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                SettingsPrefabPath);
            try
            {
                SettingsMenuView settingsView =
                    root.GetComponent<SettingsMenuView>();
                RectTransform keyboardContent = GetPageContent(
                    root.transform,
                    "Keyboard Bindings Page");
                RectTransform controllerContent = GetPageContent(
                    root.transform,
                    "Controller Bindings Page");
                if (settingsView == null)
                {
                    throw new MissingReferenceException(
                        "The shared settings prefab has no SettingsMenuView.");
                }

                EnsurePauseRow(
                    keyboardContent,
                    "<Keyboard>/escape",
                    "Esc",
                    "Changes the key used to open or close the pause menu.",
                    "Modifica il tasto usato per aprire o chiudere il menu di pausa.");
                EnsurePauseRow(
                    controllerContent,
                    "<Gamepad>/start",
                    "Start",
                    "Changes the controller button used to open or close the pause menu.",
                    "Modifica il pulsante del controller usato per aprire o chiudere il menu di pausa.");

                ConfigureDialogueRows(root);

                NormalizeInputRows(keyboardContent);
                NormalizeInputRows(controllerContent);

                SerializedObject serializedView =
                    new SerializedObject(settingsView);
                SerializedProperty references = serializedView
                    .FindProperty("references");
                ConfigureBindingArray(
                    references.FindPropertyRelative("keyboardBindingRows"),
                    keyboardContent,
                    KeyboardRowNames);
                ConfigureBindingArray(
                    references.FindPropertyRelative("controllerBindingRows"),
                    controllerContent,
                    ControllerRowNames);
                serializedView.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetLocalizationEntries();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Input bindings completed and settings rows normalized.");
        }

        private static void EnsurePauseRow(
            RectTransform content,
            string controlPath,
            string fallback,
            string englishHelp,
            string italianHelp)
        {
            Transform row = FindDirectChild(content, "Pause Binding Row");
            Transform gameMenuRow = FindDirectChild(
                content,
                "Game Menu Binding Row");
            if (gameMenuRow == null)
            {
                throw new MissingReferenceException(
                    content.name + " has no Game Menu binding row template.");
            }

            if (row == null)
            {
                GameObject clone = UnityEngine.Object.Instantiate(
                    gameMenuRow.gameObject,
                    content,
                    false);
                clone.name = "Pause Binding Row";
                row = clone.transform;
            }
            int rowIndex = row.GetSiblingIndex();
            int gameMenuIndex = gameMenuRow.GetSiblingIndex();
            row.SetSiblingIndex(
                rowIndex < gameMenuIndex
                    ? gameMenuIndex - 1
                    : gameMenuIndex);

            Text label = GetDirectChildText(row, 0);
            Button button = row.GetComponentInChildren<Button>(true);
            InputGlyphDisplay glyph = button != null
                ? button.GetComponent<InputGlyphDisplay>()
                : null;
            Text value = glyph != null
                ? glyph.FallbackText
                : FindDirectChild(row, "Current Binding")
                    ?.GetComponent<Text>();
            if (label == null || button == null || value == null)
            {
                throw new MissingReferenceException(
                    "The Pause binding row is incomplete.");
            }

            label.gameObject.name = "Label";
            label.text = "Pause Menu";
            MainMenuLocalizedText localizedLabel =
                label.GetComponent<MainMenuLocalizedText>();
            if (localizedLabel == null)
            {
                localizedLabel = label.gameObject.AddComponent<
                    MainMenuLocalizedText>();
            }
            localizedLabel.Configure(
                label,
                "Pause Menu",
                "Menu di pausa",
                SettingsTableName,
                "settings.binding.pause.label");

            button.name = "Rebind pause";
            MainMenuHelpTarget[] helpTargets =
                row.GetComponentsInChildren<MainMenuHelpTarget>(true);
            for (int i = 0; i < helpTargets.Length; i++)
            {
                helpTargets[i].Configure(englishHelp, italianHelp);
                EditorUtility.SetDirty(helpTargets[i]);
            }

            if (glyph != null)
            {
                glyph.SetControlPath(controlPath, fallback);
                EditorUtility.SetDirty(glyph);
            }
            else
            {
                value.text = fallback;
            }
            EditorUtility.SetDirty(localizedLabel);
            EditorUtility.SetDirty(row.gameObject);
        }

        public static void ConfigureDialogueRows(GameObject root)
        {
            string[] ids = { "dialogue_auto", "dialogue_fast", "dialogue_log", "world_ability" };
            string[] english = { "Dialogue: auto advance", "Dialogue: fast forward", "Dialogue: conversation log", "Exploration abilities" };
            string[] italian = { "Dialoghi: avanzamento automatico", "Dialoghi: avanti veloce", "Dialoghi: registro", "Abilit\u00e0 di esplorazione" };
            string[] keyboard = { "<Keyboard>/c", "<Keyboard>/f", "<Keyboard>/l", "<Keyboard>/q" };
            string[] controller = { "<Gamepad>/rightShoulder", "<Gamepad>/rightTrigger", "<Gamepad>/rightStickPress", "<Gamepad>/leftShoulder" };
            var data = new SerializedObject(root.GetComponent<SettingsMenuView>());
            var references = data.FindProperty("references");
            foreach (bool gamepad in new[] { false, true })
            {
                var content = GetPageContent(root.transform, gamepad ? "Controller Bindings Page" : "Keyboard Bindings Page");
                for (int i = 0; i < ids.Length; i++)
                {
                    var row = FindDirectChild(content, ids[i] + " Binding Row");
                    if (row == null)
                    {
                        row = UnityEngine.Object.Instantiate(FindDirectChild(content, "next Binding Row").gameObject, content, false).transform;
                        row.name = ids[i] + " Binding Row";
                    }
                    var label = GetDirectChildText(row, 0);
                    label.GetComponent<MainMenuLocalizedText>().Configure(label, english[i], italian[i], SettingsTableName,
                        "settings.binding." + ids[i] + ".label");
                    var button = row.GetComponentInChildren<Button>(true); button.name = "Rebind " + ids[i];
                    button.GetComponent<InputGlyphDisplay>().SetControlPath(gamepad ? controller[i] : keyboard[i], "?");
                    foreach (var help in row.GetComponentsInChildren<MainMenuHelpTarget>(true))
                        help.Configure(i == 3 ? "Opens the exploration ability wheel." : "Changes this dialogue shortcut; press again to toggle it.",
                            i == 3 ? "Apre la ruota delle abilit\u00e0 di esplorazione." : "Modifica questo comando dei dialoghi; premi di nuovo per attivarlo o disattivarlo.");
                }
                ConfigureBindingArray(references.FindPropertyRelative(gamepad ? "controllerBindingRows" : "keyboardBindingRows"),
                    content, gamepad ? ControllerRowNames : KeyboardRowNames);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < ids.Length; i++)
                ChapterOneOpeningContentBuilder.AddText(SettingsTableName, "settings.binding." + ids[i] + ".label", english[i], italian[i]);
        }

        private static void NormalizeInputRows(RectTransform content)
        {
            for (int i = 0; i < content.childCount; i++)
            {
                Transform row = content.GetChild(i);
                if (!row.name.EndsWith(" Row", StringComparison.Ordinal))
                {
                    continue;
                }

                SettingsRowLayout rowLayout =
                    row.GetComponent<SettingsRowLayout>();
                if (rowLayout == null)
                {
                    rowLayout = row.gameObject.AddComponent<
                        SettingsRowLayout>();
                }
                rowLayout.Configure(RowHeight);

                HorizontalLayoutGroup layout =
                    row.GetComponent<HorizontalLayoutGroup>();
                if (layout == null)
                {
                    layout = row.gameObject.AddComponent<
                        HorizontalLayoutGroup>();
                }
                layout.padding = new RectOffset(18, 18, 4, 4);
                layout.spacing = 10f;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;

                DisableUnusedMovementSpacer(row);
                List<Transform> children = GetActiveChildren(row);
                if (children.Count < 2)
                {
                    continue;
                }

                ConfigureColumn(children[0], LabelWidth, TextAnchor.MiddleLeft);
                if (children.Count == 2)
                {
                    ConfigureColumn(
                        children[1],
                        SingleControlWidth,
                        TextAnchor.MiddleCenter);
                }
                else
                {
                    ConfigureColumn(
                        children[1],
                        ValueWidth,
                        TextAnchor.MiddleCenter);
                    ConfigureColumn(
                        children[2],
                        ActionWidth,
                        TextAnchor.MiddleCenter);
                }
                EditorUtility.SetDirty(row.gameObject);
            }
        }

        private static void DisableUnusedMovementSpacer(Transform row)
        {
            if (row.name != "Movement Control Row")
            {
                return;
            }

            Transform spacer = FindDirectChild(row, "Current Binding");
            if (spacer != null)
            {
                spacer.gameObject.SetActive(false);
            }
        }

        private static void ConfigureColumn(
            Transform column,
            float width,
            TextAnchor alignment)
        {
            LayoutElement element = column.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = column.gameObject.AddComponent<LayoutElement>();
            }
            element.minWidth = width;
            element.preferredWidth = width;
            element.flexibleWidth = 0f;
            element.minHeight = ChildHeight;
            element.preferredHeight = ChildHeight;
            element.flexibleHeight = 0f;

            Text[] texts = column.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].fontSize = 24;
                texts[i].alignment = alignment;
                EditorUtility.SetDirty(texts[i]);
            }
            EditorUtility.SetDirty(element);
        }

        private static void ConfigureBindingArray(
            SerializedProperty rows,
            RectTransform content,
            string[] rowNames)
        {
            rows.arraySize = rowNames.Length;
            for (int i = 0; i < rowNames.Length; i++)
            {
                Transform row = FindDirectChild(content, rowNames[i]);
                Button button = row != null
                    ? row.GetComponentInChildren<Button>(true)
                    : null;
                InputGlyphDisplay glyph = button != null
                    ? button.GetComponent<InputGlyphDisplay>()
                    : null;
                Text value = glyph != null
                    ? glyph.FallbackText
                    : FindDirectChild(row, "Current Binding")
                        ?.GetComponent<Text>();
                if (row == null || button == null || value == null)
                {
                    throw new MissingReferenceException(
                        "Binding row '" + rowNames[i] + "' is incomplete.");
                }

                SerializedProperty element =
                    rows.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("valueText")
                    .objectReferenceValue = value;
                element.FindPropertyRelative("rebindButton")
                    .objectReferenceValue = button;
            }
        }

        private static void SetLocalizationEntries()
        {
            StringTableCollection collection = LocalizationEditorSettings
                .GetStringTableCollection(SettingsTableName);
            if (collection == null)
            {
                throw new MissingReferenceException(
                    "UI_Settings localization collection is missing.");
            }

            StringTable english = collection.GetTable("en") as StringTable;
            StringTable italian = collection.GetTable("it") as StringTable;
            if (english == null || italian == null)
            {
                throw new MissingReferenceException(
                    "UI_Settings requires English and Italian tables.");
            }

            SetTableEntry(
                english,
                "settings.binding.pause.label",
                "Pause Menu");
            SetTableEntry(
                italian,
                "settings.binding.pause.label",
                "Menu di pausa");
            SetTableEntry(
                english,
                "settings.binding.keyboard.pause.help",
                "Changes the key used to open or close the pause menu.");
            SetTableEntry(
                italian,
                "settings.binding.keyboard.pause.help",
                "Modifica il tasto usato per aprire o chiudere il menu di pausa.");
            SetTableEntry(
                english,
                "settings.binding.controller.pause.help",
                "Changes the controller button used to open or close the pause menu.");
            SetTableEntry(
                italian,
                "settings.binding.controller.pause.help",
                "Modifica il pulsante del controller usato per aprire o chiudere il menu di pausa.");
            EditorUtility.SetDirty(english);
            EditorUtility.SetDirty(italian);
            EditorUtility.SetDirty(english.SharedData);
        }

        private static void SetTableEntry(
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

        private static RectTransform GetPageContent(
            Transform root,
            string pageName)
        {
            Transform page = FindDescendant(root, pageName);
            RectTransform content = page != null
                ? FindDescendant(page, "Content") as RectTransform
                : null;
            if (content == null)
            {
                throw new MissingReferenceException(
                    pageName + " has no Content object.");
            }
            return content;
        }

        private static Text GetDirectChildText(
            Transform parent,
            int index)
        {
            return parent != null && index >= 0 && index < parent.childCount
                ? parent.GetChild(index).GetComponentInChildren<Text>(true)
                : null;
        }

        private static List<Transform> GetActiveChildren(Transform parent)
        {
            var children = new List<Transform>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.gameObject.activeSelf)
                {
                    children.Add(child);
                }
            }
            return children;
        }

        private static Transform FindDirectChild(
            Transform parent,
            string objectName)
        {
            if (parent == null)
            {
                return null;
            }
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == objectName)
                {
                    return child;
                }
            }
            return null;
        }

        private static Transform FindDescendant(
            Transform root,
            string objectName)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == objectName)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(
                    root.GetChild(i),
                    objectName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
