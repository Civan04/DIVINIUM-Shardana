using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class NarrativePresentationTests
    {
        [Test]
        public void NarrativePrefabContainsOnlySpeakerBodyAndExistingControls()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab");
            var view = root.GetComponent<NarrativeSlideshowView>();
            Assert.That(view.HasCoreReferences, Is.True);
            Assert.That(view.illustrationVeil, Is.Not.Null);
            var names = root.GetComponentsInChildren<Transform>(true).Select(value => value.name).ToArray();
            Assert.That(names, Does.Not.Contain("Chapter").And.Not.Contain("Progress").And.Not.Contain("Title"));
            Assert.That(names, Does.Not.Contain("Gold Rule").And.Not.Contain("Cyan Rule"));
            Assert.That(view.speakerNameText.fontSize, Is.EqualTo(40));
            Assert.That(view.bodyText.fontSize, Is.EqualTo(32));
            Assert.That(view.bodyText.resizeTextMinSize, Is.GreaterThanOrEqualTo(28));
            Assert.That(view.overlayHiddenGraphics.All(value => value != null), Is.True);
            Assert.That(view.compactLayout.All(value => value.target != null), Is.True);
            Assert.That(view.bodyText.rectTransform.anchorMin.y, Is.GreaterThan(view.continueButton.GetComponent<RectTransform>().anchorMax.y));
        }

        [Test]
        public void OrdinaryDialogueUsesTheSameReadableNameAndBodySizes()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab");
            var view = root.GetComponentInChildren<DialogueView>(true);
            Assert.That(view.HasCoreReferences, Is.True);
            Assert.That(view.SubtitleBackground.transform.Find("Gold Accent"), Is.Null);
            Assert.That(view.SpeakerNameText.fontSize, Is.EqualTo(40));
            Assert.That(view.LineText.fontSize, Is.EqualTo(32));
            Assert.That(view.SpeakerNameText.rectTransform.anchorMin.y, Is.GreaterThan(view.LineText.rectTransform.anchorMax.y));
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(640, 480)]
        [TestCase(2560, 1080)]
        public void ChapterOneDialogueFitsAtEverySubtitleSize(int width, int height)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab"));
            var cameraObject = new GameObject("Dialogue readability camera", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            GameObject narrativeRoot = null;
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var view = root.GetComponentInChildren<DialogueView>(true);
                var canvas = view.Canvas;
                var scaler = canvas.GetComponent<CanvasScaler>();
                scaler.enabled = false;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .01f;
                canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(
                    Mathf.Log((float)width / scaler.referenceResolution.x, 2f),
                    Mathf.Log((float)height / scaler.referenceResolution.y, 2f), scaler.matchWidthOrHeight));
                view.SetVisibleImmediate(true);
                view.SetPresentation(DialoguePresentationMode.Standard, null);
                view.SetLogVisible(false, "Registro", "Chiudi", "");
                view.SetToolLabels("Avanzamento automatico", "Avanti veloce", "Registro");
                view.HideChoices();
                var conversations = AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/Dialogue/Chapter01/Data" })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<DialogueAsset>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
                Assert.That(conversations, Is.Not.Empty);
                for (int size = 0; size < 3; size++)
                {
                    view.ApplySubtitleAccessibility(new DiviniumShardana.Settings.GameSettingsData { subtitleSizeIndex = size });
                    foreach (var conversation in conversations)
                        foreach (var line in conversation.Nodes.Where(node => node.type == DialogueNodeType.Line))
                            foreach (var body in new[] { line.text.ItalianFallback, line.text.EnglishFallback })
                            {
                                view.SetDialogueText("Voce sconosciuta", body);
                                Canvas.ForceUpdateCanvases();
                                foreach (var label in view.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled))
                                    Assert.That(label.cachedTextGenerator.characterCountVisible,
                                        Is.GreaterThanOrEqualTo(label.text.TrimEnd().Length), "Dialogue control clipped: " + label.name + "/" + width + "x" + height);
                                Assert.That(view.LineText.cachedTextGenerator.characterCountVisible,
                                    Is.GreaterThanOrEqualTo(body.TrimEnd().Length),
                                    conversation.name + "/" + line.nodeId + " at " + width + "x" + height + ", subtitle " + size);
                                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view, conversation.name);
                            }
                }
                narrativeRoot = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
                var narrative = narrativeRoot.GetComponent<NarrativeSlideshowView>();
                narrative.canvas.GetComponent<CanvasScaler>().enabled = false;
                narrative.canvas.renderMode = RenderMode.ScreenSpaceCamera; narrative.canvas.worldCamera = camera;
                narrative.canvas.planeDistance = camera.nearClipPlane + .02f; narrative.canvas.scaleFactor = canvas.scaleFactor;
                narrative.SetVisibleImmediate(true);
                foreach (string guid in AssetDatabase.FindAssets("t:NarrativeSlideshowDefinition", new[] { "Assets/GameData/Story/Chapter01/Slideshows" }))
                {
                    var story = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                    narrative.SetWorldDialogue(story.DialogueOverWorld);
                    foreach (var slide in story.Slides.Where(s => s.SpeakerName != null && !s.SpeakerName.IsEmpty))
                        for (int size = 0; size < 3; size++)
                        {
                            narrative.SetContent(slide.SpeakerName.ItalianFallback, slide.Body.ItalianFallback, slide.InnerThought);
                            narrative.ApplySubtitleAccessibility(new DiviniumShardana.Settings.GameSettingsData { subtitleSizeIndex = size });
                            Canvas.ForceUpdateCanvases();
                            Assert.That(narrative.bodyText.cachedTextGenerator.characterCountVisible,
                                Is.GreaterThanOrEqualTo(slide.Body.ItalianFallback.Length), story.name + "/" + width + "x" + height + "/" + size);
                            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(narrative, story.name);
                        }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (narrativeRoot != null) Object.DestroyImmediate(narrativeRoot);
                Object.DestroyImmediate(cameraObject);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void GuardHasNoTemporaryImageAndPactUsesNamesInsteadOfStageDirections()
        {
            const string folder = "Assets/GameData/Story/Chapter01/Slideshows/";
            var guardSequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/CellsDeparture.asset");
            Assert.That(guardSequence.Slideshow, Is.Null);
            var guard = guardSequence.Dialogue;
            Assert.That(guard.PresentationMode, Is.EqualTo(DialoguePresentationMode.Standard));
            Assert.That(guard.VisualNovelBackground, Is.Null);
            var lines = guard.Nodes.Where(n => n.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Length, Is.EqualTo(7));
            for (int i = 0; i < lines.Length; i++)
                Assert.That(lines[i].speaker.DisplayName.ItalianFallback, Is.EqualTo(i == 0 || i == 2 || i == 4 ? "Kaelo" : "Guardia"));
            var pact = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(folder + "ArenaPact.asset");
            for (int i = 0; i < pact.Slides.Count; i++)
                Assert.That(pact.Slides[i].SpeakerName.ItalianFallback, Is.EqualTo(i % 2 == 0 ? "Voce sconosciuta" : "Kaelo"));
            var prologue = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(folder + "Prologue.asset");
            Assert.That(prologue.Slides.All(value => value.SpeakerName == null || value.SpeakerName.IsEmpty), Is.True);
        }

        [TestCase(1920, 1080)] [TestCase(1280, 720)] [TestCase(640, 480)] [TestCase(2560, 1080)]
        public void PrologueUsesFramedNarrationAndAllTwelveTextsFit(int width, int height)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            var cameraRoot = new GameObject("Prologue panel camera", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            try
            {
                var view = root.GetComponent<NarrativeSlideshowView>(); var camera = cameraRoot.GetComponent<Camera>();
                camera.targetTexture = target; camera.aspect = (float)width / height;
                view.canvas.GetComponent<CanvasScaler>().enabled = false;
                view.canvas.renderMode = RenderMode.ScreenSpaceCamera; view.canvas.worldCamera = camera;
                view.canvas.scaleFactor = Mathf.Sqrt((float)width / 1920 * height / 1080);
                view.SetVisibleImmediate(true); view.SetWorldOverlay(false); view.SetWorldDialogue(false);
                Assert.That(view.backgroundImage.color, Is.EqualTo(Color.white), "Slideshow illustration has a color tint.");
                Assert.That(view.illustrationVeil.color.a, Is.Zero, "Slideshow illustration is darkened by the full-screen veil.");
                view.skipLabel.text = "Salta"; view.continueLabel.text = ">";
                var prologue = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>("Assets/GameData/Story/Chapter01/Slideshows/Prologue.asset");
                foreach (var slide in prologue.Slides)
                    for (int size = 0; size < 3; size++)
                    {
                        view.SetContent(null, slide.Body.ItalianFallback);
                        view.ApplySubtitleAccessibility(new DiviniumShardana.Settings.GameSettingsData { subtitleSizeIndex = size });
                        Canvas.ForceUpdateCanvases(); view.RefreshResponsiveLayout(); Canvas.ForceUpdateCanvases();
                        Assert.That(view.frameNarration && view.dialogueFrame.activeSelf, Is.True);
                        Assert.That(view.speakerNameText.gameObject.activeSelf, Is.False);
                        Assert.That(view.subtitleBackground.rectTransform.anchorMin.x, Is.GreaterThan(0));
                        Assert.That(view.subtitleBackground.rectTransform.anchorMax.x, Is.LessThan(1));
                        foreach (var text in new[] { view.bodyText, view.skipLabel, view.continueLabel })
                            Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(text.text.TrimEnd().Length),
                                text.name + "/" + width + "x" + height + "/" + size);
                        UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view, "Prologue box");
                    }
                Assert.That(view.skipGlyph.IsShowingGlyph, Is.True);
                foreach (var button in new[] { view.skipButton, view.continueButton })
                {
                    Assert.That(button.GetComponent<Image>().color.a, Is.Zero);
                    Assert.That(button.GetComponent<DiviniumShardana.UI.MenuSelectionVisual>(), Is.Null);
                }
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(cameraRoot); target.Release(); Object.DestroyImmediate(target); }
        }

        [Test]
        public void WorldDialogueRestoresAuthoredBackdropAndVeilWhenClosed()
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            try
            {
                var view = root.GetComponent<NarrativeSlideshowView>();
                var backdrop = view.root.GetComponent<UnityEngine.UI.Image>();
                Color authored = backdrop.color;
                view.SetWorldDialogue(true); view.SetWorldDialogue(true);
                view.SetContent("Guardia", "\u00c8 il tuo turno.");
                Assert.That(backdrop.color, Is.EqualTo(Color.clear));
                Assert.That(view.illustrationVeil.gameObject.activeSelf, Is.False);
                Assert.That(view.speakerNameText.gameObject.activeSelf, Is.True);
                view.SetVisibleImmediate(false);
                Assert.That(backdrop.color, Is.EqualTo(authored));
                Assert.That(view.illustrationVeil.gameObject.activeSelf, Is.True);
                view.SetContent(null, "Solo narrazione.");
                Assert.That(view.speakerNameText.gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
