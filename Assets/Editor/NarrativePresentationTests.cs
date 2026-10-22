using System.Linq;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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
            Assert.That(view.overlayHiddenGraphics.All(value => value != null), Is.True);
            Assert.That(view.compactLayout.All(value => value.target != null), Is.True);
            Assert.That(view.bodyText.rectTransform.anchorMin.y, Is.GreaterThan(view.continueButton.GetComponent<RectTransform>().anchorMax.y));
        }

        [Test]
        public void GuardHasNoTemporaryImageAndPactUsesNamesInsteadOfStageDirections()
        {
            const string folder = "Assets/GameData/Story/Chapter01/Slideshows/";
            var guard = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(folder + "CellsDeparture.asset");
            Assert.That(guard.DialogueOverWorld, Is.True);
            Assert.That(guard.Slides.All(value => value.Image == null && value.SpeakerName.ItalianFallback == "Guardia"), Is.True);
            var pact = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(folder + "ArenaPact.asset");
            for (int i = 0; i < pact.Slides.Count; i++)
                Assert.That(pact.Slides[i].SpeakerName.ItalianFallback, Is.EqualTo(i % 2 == 0 ? "Voce sconosciuta" : "Kaelo"));
            var prologue = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(folder + "Prologue.asset");
            Assert.That(prologue.Slides.All(value => value.SpeakerName == null || value.SpeakerName.IsEmpty), Is.True);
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
