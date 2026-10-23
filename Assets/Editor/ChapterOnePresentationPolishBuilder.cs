using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOnePresentationPolishBuilder
    {
        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            const string path = "Assets/Resources/UI/NarrativeSlideshow.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Configure(root.GetComponent<NarrativeSlideshowView>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath("Kaelo"));
            var data = new SerializedObject(profile);
            data.FindProperty("seatedHoldFrame").intValue = 2;
            var frames = data.FindProperty("standUpFrames"); frames.arraySize = 3;
            for (int i = 0; i < 3; i++) frames.GetArrayElementAtIndex(i).intValue = new[] { 2, 3, 0 }[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("C1 PRESENTATION POLISHED: framed narration, unframed Skip/advance indicator, static seated frame 03 and one-shot 03/04/01 stand-up; no scene, sprite, narrative body or audio rebuilt.");
            EditorApplication.Exit(0);
        }

        public static void Configure(NarrativeSlideshowView view)
        {
            var theme = AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");
            view.frameNarration = true;
            view.bodyText.color = theme.PrimaryText; view.skipLabel.color = theme.PrimaryText;
            view.dialogueFrame = CellsPresentationBuilder.Border(view.subtitleBackground);
            view.subtitleBackground.color = new Color(theme.Abyss.r, theme.Abyss.g, theme.Abyss.b, .96f);
            foreach (var button in new[] { view.continueButton, view.skipButton })
            {
                foreach (var selection in button.GetComponentsInChildren<MenuSelectionVisual>(true)) Object.DestroyImmediate(selection);
                foreach (var decoration in button.GetComponentsInChildren<Image>(true))
                    if (decoration.gameObject != button.gameObject && decoration.name != "Icon") Object.DestroyImmediate(decoration);
                var image = button.GetComponent<Image>(); image.color = Color.clear; image.raycastTarget = true;
                button.transition = Selectable.Transition.None;
            }
            view.continueLabel.text = ">"; view.continueLabel.fontSize = 40;
            view.continueLabel.resizeTextMinSize = 28; view.continueLabel.resizeTextMaxSize = 40;
            view.continueLabel.color = theme.MutedGold;
            view.skipLabel.fontSize = 26; view.skipLabel.resizeTextMinSize = 24; view.skipLabel.resizeTextMaxSize = 26;
            view.skipLabel.alignment = TextAnchor.MiddleLeft;
            Rect(view.skipLabel.rectTransform, .24f, 0, 1, 1);
            var glyphRect = view.skipButton.transform.Find("Cancel Binding") as RectTransform ?? NewRect(view.skipButton.transform, "Cancel Binding");
            Rect(glyphRect, 0, 0, .20f, 1);
            var text = glyphRect.GetComponent<Text>() ?? glyphRect.gameObject.AddComponent<Text>();
            text.font = theme.MenuFont; text.fontSize = 24; text.alignment = TextAnchor.MiddleCenter; text.color = theme.PrimaryText; text.raycastTarget = false;
            var iconRect = glyphRect.Find("Icon") as RectTransform ?? NewRect(glyphRect, "Icon");
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, .5f); iconRect.anchoredPosition = Vector2.zero;
            var icon = iconRect.GetComponent<Image>() ?? iconRect.gameObject.AddComponent<Image>(); icon.raycastTarget = false;
            view.skipGlyph = glyphRect.GetComponent<InputGlyphDisplay>() ?? glyphRect.gameObject.AddComponent<InputGlyphDisplay>();
            view.skipGlyph.Configure(AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>("Assets/Resources/UI/InputGlyphCatalog.asset"), icon, text);
            view.skipGlyph.SetControlPath("<Keyboard>/escape", "Esc");
            view.narrationLayout = new[] {
                E(view.subtitleBackground, .065f, .04f, .935f, .34f), E(view.bodyText, .095f, .13f, .905f, .31f),
                E(view.skipButton, .095f, .055f, .25f, .11f), E(view.continueButton, .845f, .055f, .905f, .11f)
            };
            view.compactNarrationLayout = new[] {
                E(view.subtitleBackground, .04f, .04f, .96f, .50f), E(view.bodyText, .075f, .15f, .925f, .47f),
                E(view.skipButton, .075f, .055f, .40f, .12f), E(view.continueButton, .85f, .055f, .925f, .12f)
            };
            foreach (var element in view.narrationLayout) Rect(element.target, element.anchorMin.x, element.anchorMin.y, element.anchorMax.x, element.anchorMax.y);
            EditorUtility.SetDirty(view);
        }

        private static NarrativeSlideshowView.CompactLayoutElement E(Component target, float x1, float y1, float x2, float y2) =>
            new NarrativeSlideshowView.CompactLayoutElement { target = target.GetComponent<RectTransform>(), anchorMin = new Vector2(x1, y1), anchorMax = new Vector2(x2, y2) };
        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static void Rect(RectTransform rect, float x1, float y1, float x2, float y2)
        { rect.anchorMin = new Vector2(x1, y1); rect.anchorMax = new Vector2(x2, y2); rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
