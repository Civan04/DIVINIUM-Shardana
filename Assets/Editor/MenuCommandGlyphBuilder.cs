using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Economy;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    // An explicit migration: authored panels are never rebuilt at startup or import.
    public static class MenuCommandGlyphBuilder
    {
        public static readonly string[] Prefabs = {
            "Assets/Prefabs/UI/SettingsMenuView.prefab", "Assets/Prefabs/UI/MainMenuView.prefab",
            "Assets/Prefabs/UI/PauseMenuView.prefab", "Assets/Prefabs/UI/GameMenuView.prefab",
            "Assets/Prefabs/UI/CombatView.prefab", "Assets/Prefabs/UI/DialogueSystem.prefab",
            "Assets/Prefabs/UI/ShopView.prefab", "Assets/Prefabs/UI/GameOverView.prefab",
            "Assets/Resources/UI/CheatConsole.prefab"
        };

        public readonly struct Target
        {
            public readonly Selectable Control;
            public readonly string Action;
            public readonly bool Always, Square;
            public Target(Selectable control, string action = "UI/Submit", bool always = false, bool square = false)
            { Control = control; Action = action; Always = always; Square = square; }
        }

        [MenuItem("DIVINIUM/UI/Install Effective Command Glyphs")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string path in Prefabs)
            {
                string before = File.ReadAllText(path);
                var root = PrefabUtility.LoadPrefabContents(path);
                bool changed;
                try { changed = Patch(root); if (changed) PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                if (changed) Narrow(path, before);
            }
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    string before = File.ReadAllText(path);
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    bool changed = false;
                    foreach (var root in scene.GetRootGameObjects()) changed |= Patch(root);
                    if (!changed) continue;
                    EditorSceneManager.SaveScene(scene);
                    Narrow(path, before);
                }
            }
            finally
            {
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void Narrow(string path, string before)
        {
            string after = MapPreludePanelsBuilder.PreserveNonUiSceneRecords(before, File.ReadAllText(path));
            File.WriteAllText(path, after, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path);
        }

        public static IEnumerable<Target> Targets(GameObject root)
        {
            foreach (var view in root.GetComponentsInChildren<MainMenuView>(true))
            {
                foreach (var slot in view.saveSlots) if (slot != null) yield return new Target(slot.button);
                foreach (var button in new[] { view.continueButton, view.newGameButton, view.loadGameButton, view.settingsButton, view.creditsButton, view.exitGameButton, view.confirmationConfirmButton })
                    yield return new Target(button);
                foreach (var button in new[] { view.loadGameBackButton, view.creditsBackButton, view.confirmationCancelButton })
                    yield return new Target(button, "UI/Cancel", true);
            }
            foreach (var view in root.GetComponentsInChildren<PauseMenuView>(true))
            {
                foreach (var slot in view.saveSlots) if (slot != null) yield return new Target(slot.button);
                yield return new Target(view.resumeButton, "UI/Cancel", true);
                foreach (var button in new[] { view.saveButton, view.loadGameButton, view.settingsButton, view.returnToMainMenuButton, view.exitGameButton, view.confirmationConfirmButton })
                    yield return new Target(button);
                foreach (var button in new[] { view.loadGameBackButton, view.confirmationCancelButton })
                    yield return new Target(button, "UI/Cancel", true);
            }
            foreach (var view in root.GetComponentsInChildren<SettingsMenuView>(true))
            {
                var refs = new SerializedObject(view).FindProperty("references");
                foreach (string name in new[] { "englishButton", "italianButton", "languageCategoryButton", "audioCategoryButton", "gameplayCategoryButton", "graphicsCategoryButton", "displayCategoryButton", "keyboardCategoryButton", "controllerCategoryButton", "accessibilityCategoryButton", "unsavedApplyButton", "unsavedDiscardButton", "displayConfirmKeepButton", "keyboardResetButton", "controllerResetButton" })
                    yield return new Target((Button)refs.FindPropertyRelative(name).objectReferenceValue);
                foreach (string name in new[] { "hubBackButton", "unsavedCancelButton", "displayConfirmRevertButton" })
                    yield return new Target((Button)refs.FindPropertyRelative(name).objectReferenceValue, "UI/Cancel", true);
                foreach (string name in new[] { "audioPage", "gameplayPage", "graphicsPage", "displayPage", "keyboardPage", "controllerPage", "accessibilityPage", "languagePage" })
                {
                    var page = refs.FindPropertyRelative(name);
                    yield return new Target((Button)page.FindPropertyRelative("applyButton").objectReferenceValue);
                    yield return new Target((Button)page.FindPropertyRelative("backButton").objectReferenceValue, "UI/Cancel", true);
                }
            }
            foreach (var view in root.GetComponentsInChildren<GameMenuView>(true))
            {
                yield return new Target(view.mapZoomInButton, "UI/MapZoomIn", true);
                yield return new Target(view.mapZoomOutButton, "UI/MapZoomOut", true);
                yield return new Target(view.closeButton, "UI/Cancel", true, true);
                yield return new Target(view.partyTechniqueDetailsCloseButton, "UI/Cancel", true, true);
                foreach (var button in new[] { view.mapTabButton, view.missionsTabButton, view.inventoryTabButton, view.partyTabButton,
                    view.mapFastTravelButton, view.questTrackButton, view.inventoryUseButton, view.partyCompositionButton })
                    yield return new Target(button);
            }
            foreach (var view in root.GetComponentsInChildren<ShopView>(true))
            {
                yield return new Target(view.closeButton, "UI/Cancel", true, true);
                yield return new Target(view.purchaseButton);
                yield return new Target(view.buyModeButton);
                yield return new Target(view.sellModeButton);
                yield return new Target(view.confirmButton);
                yield return new Target(view.cancelButton, "UI/Cancel", true);
            }
            foreach (var view in root.GetComponentsInChildren<GameOverView>(true))
                foreach (var button in new[] { view.retryCheckpointButton, view.loadLastSaveButton, view.mainMenuButton }) yield return new Target(button);
            foreach (var view in root.GetComponentsInChildren<DialogueView>(true))
            {
                yield return new Target(view.CloseLogButton, "UI/Cancel", true);
                foreach (var choice in view.Choices) if (choice != null) yield return new Target(choice.Button);
            }
            foreach (var view in root.GetComponentsInChildren<CheatConsoleView>(true)) yield return new Target(view.InputField, "<Keyboard>/enter");
        }

        public static bool Patch(GameObject root)
        {
            bool changed = false;
            foreach (var target in Targets(root))
            {
                var control = target.Control;
                if (control == null || control.GetComponent<UICommandGlyph>() != null || control.GetComponentInChildren<InputGlyphDisplay>(true) != null) continue;
                var label = control is InputField field ? field.textComponent : control.GetComponentInChildren<Text>(true);
                if (label == null) throw new InvalidOperationException("Command has no authored label: " + control.name);
                var slot = new GameObject("Command Binding", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
                slot.SetParent(control.transform, false);
                slot.GetComponent<LayoutElement>().ignoreLayout = true;
                slot.anchorMin = slot.anchorMax = new Vector2(target.Square ? .5f : 1, .5f);
                slot.pivot = new Vector2(.5f, .5f); slot.sizeDelta = new Vector2(40, 40);
                slot.anchoredPosition = new Vector2(target.Square ? 0 : -24, 0);
                var fallback = slot.gameObject.AddComponent<Text>();
                fallback.font = label.font; fallback.fontSize = 20; fallback.color = label.color;
                fallback.alignment = TextAnchor.MiddleCenter; fallback.raycastTarget = false;
                fallback.resizeTextForBestFit = true; fallback.resizeTextMinSize = 10; fallback.resizeTextMaxSize = 20;
                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(slot, false);
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, .5f);
                icon.raycastTarget = false; icon.preserveAspect = true;
                var glyph = slot.gameObject.AddComponent<InputGlyphDisplay>();
                glyph.Configure(AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>("Assets/Resources/UI/InputGlyphCatalog.asset"), icon, fallback);
                var glyphData = new SerializedObject(glyph);
                glyphData.FindProperty("iconHeight").floatValue = 32;
                glyphData.FindProperty("maximumIconWidth").floatValue = 38;
                glyphData.ApplyModifiedPropertiesWithoutUndo();
                glyph.SetControlPath(target.Action == "UI/Cancel" ? "<Keyboard>/escape" : "<Keyboard>/enter", string.Empty);
                if (target.Square) label.gameObject.SetActive(false);
                else
                {
                    ReserveSpace(label.rectTransform);
                    if (control is InputField input && input.placeholder != null) ReserveSpace(input.placeholder.rectTransform);
                }
                var command = control.gameObject.AddComponent<UICommandGlyph>();
                command.Configure(control, glyph, target.Square ? null : label, target.Action, target.Always);
                slot.gameObject.SetActive(target.Always);
                changed = true;
            }
            return changed;
        }

        private static void ReserveSpace(RectTransform text)
        {
            text.offsetMax = new Vector2(text.offsetMax.x - 44, text.offsetMax.y);
        }

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" || Application.productName != "Isolated C1 Save Tests")
                    throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); Debug.Log("Effective menu command glyphs installed."); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
