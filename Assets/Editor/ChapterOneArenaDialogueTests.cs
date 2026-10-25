using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneArenaDialogueTests
    {
        [TestCase("ArenaIntroduction", 4)]
        [TestCase("ArenaPact", 8)]
        [TestCase("ArenaCourt", 3)]
        public void AuthoredConversationsUseVisualNovelAndPerLineEmotions(string name, int count)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneArenaDialogueBuilder.Folder + name + ".asset");
            Assert.That(dialogue, Is.Not.Null);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            Assert.That(dialogue.PresentationMode, Is.EqualTo(DialoguePresentationMode.VisualNovel));
            var nodes = dialogue.Nodes.Where(n => n.type == DialogueNodeType.Line).ToArray();
            Assert.That(nodes.Length, Is.EqualTo(count));
            Assert.That(nodes.All(n => n.speaker != null && n.text.TableName == "UI_Story"), Is.True);
        }

        [Test]
        public void IntroductionDoesNotNameTheTributeAndCourtUsesTheTwoKnownAssistants()
        {
            var intro = Dialogue("ArenaIntroduction");
            Assert.That(intro.ProtagonistProfile, Is.Null);
            Assert.That(intro.Nodes.Where(n => n.type == DialogueNodeType.Line).All(n =>
                !n.text.ItalianFallback.Contains("Kaelo") && n.speaker.SpeakerId == "cleito" && n.speakerEmotion == DialogueEmotion.Neutral), Is.True);
            var court = Dialogue("ArenaCourt");
            Assert.That(court.ProtagonistProfile, Is.Null);
            Assert.That(court.Nodes.Take(3).Select(n => n.speaker.SpeakerId), Is.EqualTo(new[] { "cleito", "chamuel", "caliel" }));
            Assert.That(court.Nodes.Take(3).Select(n => n.speakerEmotion), Is.EqualTo(new[] { DialogueEmotion.Angry, DialogueEmotion.Surprised, DialogueEmotion.Neutral }));
            Assert.That(court.Nodes.Take(3).Select(n => n.text.ItalianFallback), Is.EqualTo(ChapterOneArenaDialogueBuilder.Court));
        }

        [Test]
        public void PactIsMentalWithoutIdentifyingJonahOrChangingTheAcceptedEffect()
        {
            var pact = Dialogue("ArenaPact");
            Assert.That(pact.Nodes.Take(8).Select(n => n.text.ItalianFallback), Is.EqualTo(ChapterOneArenaDialogueBuilder.Pact));
            Assert.That(pact.ProtagonistProfile.SpeakerId, Is.EqualTo("kaelo"));
            foreach (var node in pact.Nodes.Where(n => n.type == DialogueNodeType.Line))
            {
                if (node.speaker.IsProtagonist) Assert.That(node.innerThought, Is.False);
                else
                {
                    Assert.That(node.speaker.DisplayName.ItalianFallback, Is.EqualTo("Voce sconosciuta"));
                    Assert.That(node.speaker.HasAnyPortrait, Is.False);
                    Assert.That(node.innerThought, Is.True);
                }
            }
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOneArenaDialogueBuilder.StoryFolder + "Sequences/ArenaPact.asset");
            Assert.That(sequence.Slideshow, Is.Null);
            Assert.That(sequence.Dialogue, Is.SameAs(pact));
            Assert.That(sequence.UnlockFlags, Does.Contain("gf01_pact_active"));
        }

        [Test]
        public void CourtHoldsBlackBeforeTheCinematicArrivalInTheVeins()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOneArenaDialogueBuilder.StoryFolder + "Sequences/ArenaPactAndFall.asset");
            Assert.That(sequence.Dialogue, Is.SameAs(Dialogue("ArenaCourt")));
            Assert.That(sequence.Slideshow, Is.Null);
            Assert.That(sequence.Dialogue.BlackBackdrop, Is.True);
            Assert.That(sequence.Dialogue.BlackFadeDuration, Is.GreaterThanOrEqualTo(.65f));
            Assert.That(sequence.TransitionStyle, Is.EqualTo(LoadingTransitionStyle.Cinematic));
            Assert.That(sequence.DestinationSceneName, Is.EqualTo("Chapter01_Veins"));
            Assert.That(sequence.DestinationArrivalId, Is.EqualTo("veins_entry"));
        }

        [Test]
        public void PactBackgroundUsesTheNewIllustratedProposalWithoutMipmapsOrStretchImport()
        {
            var pact = Dialogue("ArenaPact");
            Assert.That(pact.VisualNovelBackground, Is.Not.Null);
            Assert.That(pact.VisualNovelBackground.rect.width / pact.VisualNovelBackground.rect.height, Is.EqualTo(16f / 9f).Within(.01f));
            var importer = (TextureImporter)AssetImporter.GetAtPath(ChapterOneArenaDialogueBuilder.BackgroundPath);
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
        }

        private static DialogueAsset Dialogue(string name) => AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneArenaDialogueBuilder.Folder + name + ".asset");

        [Test]
        public void BlackBackdropDoesNotExposeOldArtAndNextDialogueRestoresNormalPresentation()
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/DialogueSystem.prefab"));
            try
            {
                var view = instance.GetComponentInChildren<DialogueView>(true);
                view.SetPresentation(DialoguePresentationMode.VisualNovel, Dialogue("ArenaPact").VisualNovelBackground);
                view.SetPresentationContentVisible(false);
                view.SetBlackBackdrop(.5f);
                view.SetBackground(Dialogue("ArenaPact").VisualNovelBackground);
                Assert.That(view.BackgroundImage.sprite, Is.Null);
                Assert.That(view.BackgroundImage.color, Is.EqualTo(new Color(0, 0, 0, .5f)));
                Assert.That(view.IsPresentationContentVisible, Is.False);
                view.SetPresentation(DialoguePresentationMode.Standard, null);
                Assert.That(view.IsPresentationContentVisible, Is.True);
                Assert.That(view.VisualNovelRoot.activeSelf, Is.False);
                Assert.That(view.BackgroundImage.color, Is.EqualTo(Color.white));
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
