using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class NarrativePresentationBuilder
    {
        private const string PrefabPath = "Assets/Resources/UI/NarrativeSlideshow.prefab";
        private const string Slides = "Assets/GameData/Story/Chapter01/Slideshows/";

        [MenuItem("DIVINIUM/Story/Update Simple Narrative Presentation")]
        public static void Apply()
        {
            ApplyPanelStyle();
            UpdateNarrativeContent();
        }

        [MenuItem("DIVINIUM/Story/Update Dialogue Panel Readability")]
        public static void ApplyPanelStyle()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<NarrativeSlideshowView>();
                if (!view.HasCoreReferences) throw new InvalidOperationException("Preserve and repair the existing narrative references first.");
                var content = view.bodyText.transform.parent;
                foreach (string name in new[] { "Chapter", "Progress", "Gold Rule", "Cyan Rule" })
                    if (content.Find(name) != null) UnityEngine.Object.DestroyImmediate(content.Find(name).gameObject);
                view.speakerNameText.name = "Speaker Name";
                view.speakerNameText.text = "";
                view.speakerNameText.fontSize = 40;
                view.speakerNameText.resizeTextMaxSize = 40;
                view.bodyText.fontSize = 32;
                view.bodyText.resizeTextMinSize = 28;
                view.bodyText.resizeTextMaxSize = 32;
                Rect(view.speakerNameText.rectTransform, .08f, .305f, .92f, .355f);
                Rect(view.bodyText.rectTransform, .08f, .16f, .92f, .30f);
                view.illustrationVeil = content.Find("Image Veil").GetComponent<Graphic>();
                view.overlayHiddenGraphics = view.overlayHiddenGraphics?.Where(value => value != null).ToArray();
                view.compactLayout = view.compactLayout.Where(value => value != null && value.target != null).ToArray();
                foreach (var element in view.compactLayout)
                {
                    if (element.target == view.speakerNameText.rectTransform)
                    { element.anchorMin = new Vector2(.06f, .485f); element.anchorMax = new Vector2(.94f, .55f); }
                    if (element.target == view.bodyText.rectTransform)
                    { element.anchorMin = new Vector2(.06f, .145f); element.anchorMax = new Vector2(.94f, .475f); }
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            const string dialoguePath = "Assets/Prefabs/UI/DialogueSystem.prefab";
            root = PrefabUtility.LoadPrefabContents(dialoguePath);
            try
            {
                var view = root.GetComponentInChildren<DialogueView>(true);
                if (view == null || !view.HasCoreReferences)
                    throw new InvalidOperationException("Preserve and repair the existing dialogue references first.");
                var accent = view.SubtitleBackground.transform.Find("Gold Accent");
                if (accent != null) UnityEngine.Object.DestroyImmediate(accent.gameObject);
                view.SpeakerNameText.fontSize = 40;
                view.SpeakerNameText.resizeTextMaxSize = 40;
                view.LineText.fontSize = 32;
                view.LineText.resizeTextMaxSize = 32;
                PrefabUtility.SaveAsPrefabAsset(root, dialoguePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        private static void UpdateNarrativeContent()
        {
            var guard = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(Slides + "CellsDeparture.asset");
            ChapterOneCellsOpeningBuilder.ConfigureDeparture(guard);
            var pact = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(Slides + "ArenaPact.asset");
            for (int i = 0; i < pact.Slides.Count; i++)
                pact.Slides[i].ConfigureSpeaker(i % 2 == 0
                    ? Text("gf01.pact.speaker.unknown", "Unknown voice", "Voce sconosciuta")
                    : Text("gf01.pact.speaker.kaelo", "Kaelo", "Kaelo"));
            EditorUtility.SetDirty(pact);
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "gf01.speaker.guard", "Guard", "Guardia");
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "gf01.pact.speaker.unknown", "Unknown voice", "Voce sconosciuta");
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "gf01.pact.speaker.kaelo", "Kaelo", "Kaelo");
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration", "world.location.unknown", "Unknown location", "Luogo sconosciuto");
            AssetDatabase.SaveAssets();
            Debug.Log("Simple narrative presentation updated without rebuilding scenes or changing narrative bodies.");
        }

        public static void ApplyFromCommandLine() { Apply(); EditorApplication.Exit(0); }
        public static void ApplyPanelStyleFromCommandLine() { ApplyPanelStyle(); EditorApplication.Exit(0); }

        private static LocalizedGameText Text(string key, string english, string italian)
        {
            var text = new LocalizedGameText(); text.Configure(key, english, italian, "UI_Story"); return text;
        }

        private static void Rect(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom); rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
