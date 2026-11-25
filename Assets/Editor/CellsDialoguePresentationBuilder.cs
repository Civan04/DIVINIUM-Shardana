using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CellsDialoguePresentationBuilder
    {
        private const string DialogueFolder = "Assets/Dialogue/Chapter01/Data/";
        private static DiviniumUiTheme Theme => AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            ConfigureConversations();
            ConfigureActions();
            PatchPrefab("Assets/Prefabs/UI/DialogueSystem.prefab", ConfigureView);
            PatchPrefab(ChapterOneCellsOpeningBuilder.HudPath, root => ConfigureTutorial(root.GetComponent<CellsOpeningView>()));
            PatchPrefab("Assets/Prefabs/UI/SettingsMenuView.prefab", InputBindingSettingsBuilder.ConfigureDialogueRows);
            AddText("dialogue.autoplay.label", "Auto advance", "Avanzamento automatico");
            AddText("dialogue.fast.label", "Fast forward", "Avanti veloce");
            AddText("dialogue.log.label", "Log", "Registro");
            AddText("dialogue.save_failed", "Unable to save. Advance to retry.", "Impossibile salvare. Avanza per riprovare.");
            string[] tutorialKeys = { "use", "nearby", "collect", "stick", "forward", "left", "back", "right" };
            string[] tutorialEnglish = { "Use:", "Near people and objects:", "to interact and collect", "to move in any direction",
                "to move forward", "to move left", "to move backward", "to move right" };
            string[] tutorialItalian = { "Usa:", "Vicino a persone e oggetti:", "per interagire e raccogliere", "per muoverti in ogni direzione",
                "per andare avanti", "per andare a sinistra", "per andare indietro", "per andare a destra" };
            for (int i = 0; i < tutorialKeys.Length; i++)
                ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.tutorial." + tutorialKeys[i], tutorialEnglish[i], tutorialItalian[i]);
            AssetDatabase.SaveAssets();
            Debug.Log("CELLS DIALOGUES MIGRATED: genuine DialogueAssets, atomic story handoff, glyph shortcuts and vertical tutorial; no scene rebuild or audio changes.");
            EditorApplication.Exit(0);
        }

        public static void ConfigureConversations()
        {
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var guard = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/ConcordGuard.asset");
            if (string.IsNullOrEmpty(guard.SpeakerId) || guard.DisplayName.IsEmpty)
            {
                var name = new LocalizedDialogueText(); name.Configure("gf01.speaker.guard", "Guard", "Guardia", "UI_Story");
                guard.Configure("concord_guard", false, name, guard.GetPortrait(DialogueEmotion.Neutral));
                EditorUtility.SetDirty(guard);
            }
            ConfigureConversation("CellsWakeup", CellsOpeningDirector.WakeSequenceId, "wakeup", ChapterOneCellsOpeningBuilder.Thoughts,
                i => kaelo, kaelo, true);
            ConfigureConversation("CellsDeparture", CellsOpeningDirector.DepartureId, "departure", ChapterOneCellsOpeningBuilder.DepartureLines,
                i => i == 0 || i == 2 || i == 4 ? kaelo : guard, kaelo, false);
        }

        private static void ConfigureConversation(string name, string id, string key, string[] lines,
            Func<int, DialogueSpeakerProfile> speaker, DialogueSpeakerProfile protagonist, bool thought)
        {
            string path = DialogueFolder + name + ".asset";
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (dialogue == null) { dialogue = ScriptableObject.CreateInstance<DialogueAsset>(); AssetDatabase.CreateAsset(dialogue, path); }
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < lines.Length; i++)
            {
                var text = new LocalizedDialogueText();
                text.Configure("cells." + key + "." + (i + 1).ToString("00"), lines[i], lines[i], "UI_Story");
                nodes.Add(new DialogueNodeData { nodeId = "line_" + i, type = DialogueNodeType.Line,
                    speaker = speaker(i), text = text, innerThought = thought, nextNodeId = i == lines.Length - 1 ? "end" : "line_" + (i + 1),
                    autoAdvanceDelay = 2.5f, minimumAdvanceDelay = .12f });
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            dialogue.Configure(id, DialoguePresentationMode.Standard, protagonist, null, "line_0", nodes);
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/" + name + ".asset");
            sequence.ConfigureDialogue(dialogue); EditorUtility.SetDirty(sequence); EditorUtility.SetDirty(dialogue);
        }

        private static void ConfigureActions()
        {
            const string path = "Assets/InputSystem_Actions.inputactions";
            var actions = InputActionAsset.FromJson(File.ReadAllText(path));
            try
            {
                var map = actions.FindActionMap("Player", true);
                string[] names = { "DialogueAuto", "DialogueFastForward", "DialogueLog" };
                string[] keyboard = { "<Keyboard>/c", "<Keyboard>/f", "<Keyboard>/l" };
                string[] gamepad = { "<Gamepad>/rightShoulder", "<Gamepad>/rightTrigger", "<Gamepad>/rightStickPress" };
                for (int i = 0; i < names.Length; i++)
                {
                    if (map.FindAction(names[i], false) != null) continue;
                    var action = map.AddAction(names[i], InputActionType.Button, expectedControlLayout: "Button");
                    action.AddBinding(keyboard[i], groups: "Keyboard&Mouse");
                    action.AddBinding(gamepad[i], groups: "Gamepad");
                }
                File.WriteAllText(path, actions.ToJson() + Environment.NewLine);
            }
            finally { Object.DestroyImmediate(actions); }
            AssetDatabase.ImportAsset(path);
        }

        private static void ConfigureView(GameObject root)
        {
            var view = root.GetComponentInChildren<DialogueView>(true);
            var data = new SerializedObject(view);
            var box = view.SubtitleBackground.rectTransform;
            var toolbar = view.AutoPlayButton.transform.parent.GetComponent<RectTransform>();
            toolbar.name = "Dialogue Shortcuts";
            foreach (var oldGroup in toolbar.GetComponents<LayoutGroup>())
                if (!(oldGroup is GridLayoutGroup)) Object.DestroyImmediate(oldGroup);
            var layout = toolbar.GetComponent<GridLayoutGroup>() ?? toolbar.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; layout.constraintCount = 3;
            layout.cellSize = new Vector2(400, 44); layout.spacing = new Vector2(18, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            data.FindProperty("toolsLayout").objectReferenceValue = layout;
            var glyphs = data.FindProperty("toolGlyphs"); glyphs.arraySize = 3;
            Button[] buttons = { view.AutoPlayButton, view.FastForwardButton, view.LogButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i]; StripChrome(button);
                var text = button.GetComponentInChildren<Text>(true);
                text.fontSize = 26; text.alignment = TextAnchor.MiddleLeft;
                Rect(text.rectTransform, .15f, 0, 1, 1);
                var size = button.GetComponent<UnityEngine.UI.LayoutElement>() ?? button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                size.minWidth = size.preferredWidth = i == 0 ? 400 : i == 1 ? 300 : 230;
                size.minHeight = size.preferredHeight = 44; size.flexibleWidth = size.flexibleHeight = 0;
                var glyph = Glyph(button.transform, "Binding"); Rect(glyph.GetComponent<RectTransform>(), 0, 0, .12f, 1);
                glyphs.GetArrayElementAtIndex(i).objectReferenceValue = glyph;
            }
            StripChrome(view.AdvanceButton);
            var indicator = view.AdvanceButton.GetComponentInChildren<Text>(true);
            indicator.text = ">"; indicator.fontSize = 40; indicator.alignment = TextAnchor.MiddleCenter;
            data.FindProperty("advanceIndicator").objectReferenceValue = indicator;
            var advanceLayout = view.AdvanceButton.GetComponent<UnityEngine.UI.LayoutElement>();
            if (advanceLayout != null) Object.DestroyImmediate(advanceLayout);
            view.AdvanceButton.transform.SetParent(toolbar.parent, false);
            var wide = new[] { E(box, .065f, .04f, .935f, .36f), E(view.SpeakerNameText, .03f, .81f, .97f, .96f),
                E(view.LineText, .03f, .29f, .97f, .79f), E(toolbar, .03f, .045f, .86f, .24f), E(view.AdvanceButton, .90f, .04f, .97f, .23f),
                E(view.Choices[0].transform.parent, .15f, .39f, .85f, .68f) };
            var compact = new[] { E(box, .04f, .04f, .96f, .64f), E(view.SpeakerNameText, .03f, .84f, .97f, .97f),
                E(view.LineText, .03f, .44f, .97f, .82f), E(toolbar, .03f, .035f, .86f, .42f), E(view.AdvanceButton, .90f, .035f, .97f, .18f),
                E(view.Choices[0].transform.parent, .08f, .67f, .92f, .97f) };
            SetLayout(data.FindProperty("wideLayout"), wide); SetLayout(data.FindProperty("compactLayout"), compact);
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach (var element in wide) Rect(element.target, element.minimum.x, element.minimum.y, element.maximum.x, element.maximum.y);
        }

        private static void StripChrome(Button button)
        {
            button.transition = Selectable.Transition.None;
            var image = button.GetComponent<Image>(); image.color = Color.clear; image.raycastTarget = true;
            foreach (var accent in button.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Selection Accent").ToArray())
                Object.DestroyImmediate(accent.gameObject);
            var feedback = button.GetComponent<MenuSelectionVisual>();
            if (feedback != null) Object.DestroyImmediate(feedback);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        public static void ConfigureTutorial(CellsOpeningView view)
        {
            Rect(view.titleText.rectTransform, .05f, .81f, .95f, .96f);
            Rect(view.tutorialText.rectTransform, .05f, .69f, .95f, .80f);
            Rect(view.glyphRow.GetComponent<RectTransform>(), .05f, .05f, .95f, .67f);
            foreach (var group in view.glyphRow.GetComponents<LayoutGroup>())
                if (!(group is VerticalLayoutGroup)) Object.DestroyImmediate(group);
            var layout = view.glyphRow.GetComponent<VerticalLayoutGroup>() ?? view.glyphRow.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.UpperLeft;
            view.directionLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var row = view.glyphRow.transform.Find("Direction " + i)?.GetComponent<RectTransform>() ?? NewRect(view.glyphRow.transform, "Direction " + i);
                var height = row.GetComponent<UnityEngine.UI.LayoutElement>() ?? row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                height.minHeight = height.preferredHeight = 46;
                view.glyphs[i].transform.SetParent(row, false);
                Rect(view.glyphs[i].GetComponent<RectTransform>(), 0, 0, .16f, 1);
                var oldLayout = view.glyphs[i].GetComponent<UnityEngine.UI.LayoutElement>();
                if (oldLayout != null) Object.DestroyImmediate(oldLayout);
                var label = Label(row, "Direction Label"); Rect(label.rectTransform, .19f, 0, 1, 1);
                label.fontSize = 26; label.alignment = TextAnchor.MiddleLeft;
                view.directionLabels[i] = label;
            }
            EditorUtility.SetDirty(view);
        }

        private static InputGlyphDisplay Glyph(Transform parent, string name)
        {
            var rect = parent.Find(name) as RectTransform ?? NewRect(parent, name);
            var text = Label(rect, "Key"); Rect(text.rectTransform, 0, 0, 1, 1); text.alignment = TextAnchor.MiddleCenter;
            var iconRect = text.transform.Find("Icon") as RectTransform ?? NewRect(text.transform, "Icon");
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, .5f); iconRect.anchoredPosition = Vector2.zero;
            var image = iconRect.GetComponent<Image>() ?? iconRect.gameObject.AddComponent<Image>(); image.raycastTarget = false;
            var glyph = rect.GetComponent<InputGlyphDisplay>() ?? rect.gameObject.AddComponent<InputGlyphDisplay>();
            glyph.Configure(AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>("Assets/Resources/UI/InputGlyphCatalog.asset"), image, text);
            return glyph;
        }
        private static Text Label(Transform parent, string name)
        {
            var rect = parent.Find(name) as RectTransform ?? NewRect(parent, name);
            var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
            text.font = Theme.BodyFont; text.fontSize = 26; text.color = Theme.PrimaryText; text.raycastTarget = false;
            return text;
        }
        private static DialogueView.LayoutElement E(Component target, float x1, float y1, float x2, float y2) =>
            new DialogueView.LayoutElement { target = target.GetComponent<RectTransform>(), minimum = new Vector2(x1, y1), maximum = new Vector2(x2, y2) };
        private static void SetLayout(SerializedProperty property, DialogueView.LayoutElement[] elements)
        {
            property.arraySize = elements.Length;
            for (int i = 0; i < elements.Length; i++)
            {
                var element = property.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("target").objectReferenceValue = elements[i].target;
                element.FindPropertyRelative("minimum").vector2Value = elements[i].minimum;
                element.FindPropertyRelative("maximum").vector2Value = elements[i].maximum;
            }
        }
        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static void Rect(RectTransform rect, float x1, float y1, float x2, float y2)
        { rect.anchorMin = new Vector2(x1, y1); rect.anchorMax = new Vector2(x2, y2); rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void PatchPrefab(string path, Action<GameObject> apply)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { apply(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static void AddText(string key, string english, string italian) =>
            ChapterOneOpeningContentBuilder.AddText("UI_Dialogue", key, english, italian);
    }
}
