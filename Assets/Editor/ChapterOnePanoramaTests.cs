using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOnePanoramaTests
    {
        [Test]
        public void WorldOverlayRejectsMissingImageInsteadOfShowingABlankTitle()
        {
            var slideshow = ScriptableObject.CreateInstance<NarrativeSlideshowDefinition>();
            try
            {
                var slide = new NarrativeSlide(); slide.Configure(null, null, null);
                slideshow.Configure("invalid_logo", true, new[] { slide }); slideshow.ConfigureWorldOverlay(true);
                Assert.That(slideshow.IsValid(out _), Is.False);
                slideshow.ConfigureWorldOverlay(false);
                Assert.That(slideshow.IsValid(out _), Is.True);
            }
            finally { Object.DestroyImmediate(slideshow); }
        }
        [Test]
        public void SixApprovedShoreLinesAreSpokenWithoutTheRetiredDescription()
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOnePanoramaContentBuilder.DialoguePath);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            var lines = dialogue.Nodes.Where(value => value.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Length, Is.EqualTo(6)); Assert.That(lines.All(l=>l.speaker!=null),Is.True);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(lines[i].speaker.SpeakerId, Is.EqualTo(i % 2 == 0 ? "kaelo" : "jonah"));
                Assert.That(lines[i].text.ItalianFallback, Is.EqualTo(ChapterOnePanoramaContentBuilder.Lines[i]));
            }
            Assert.That(lines[1].minimumAdvanceDelay, Is.GreaterThanOrEqualTo(1));
            var end = dialogue.Nodes.Single(value => value.type == DialogueNodeType.End);
            Assert.That(end.events, Is.Empty);
            Assert.That(dialogue.CompletionMessages, Is.Empty);
        }

        [Test]
        public void LogoRecordsHandledPresentationAndVillageEllipsisWithoutRewardsOrChapterClose()
        {
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOnePanoramaContentBuilder.LogoPath);
            Assert.That(sequence.IsValid(out string error), Is.True, error);
            Assert.That(sequence.FixedExperience, Is.Zero); Assert.That(sequence.ExperienceRecipients, Is.Empty);
            Assert.That(sequence.Repeatable, Is.False); Assert.That(sequence.UnlockFlags, Is.EquivalentTo(new[] { GameProgressFlags.LogoShown.ToLowerInvariant() }));
            Assert.That(sequence.QuestEffects, Is.Empty); Assert.That(sequence.HasSceneTransition, Is.True);
            Assert.That(sequence.DestinationSceneName, Is.EqualTo(ChapterOneTerritoryBuilder.SceneName));
            Assert.That(sequence.DestinationArrivalId, Is.EqualTo(ChapterOneTerritoryBuilder.VillageArrival));
            Assert.That(sequence.BeginStoryDayId, Is.Empty); Assert.That(sequence.SetTimeOfDayPhase, Is.False);
            Assert.That(sequence.NextSequenceId, Is.Empty);
            Assert.That(sequence.Slideshow.WorldOverlay, Is.True); Assert.That(sequence.Slideshow.Skippable, Is.True);
            Assert.That(sequence.Slideshow.Slides.Count, Is.EqualTo(1));
            Assert.That(sequence.Slideshow.Slides[0].Image, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Logos/Divinium Shardana Text Logo.png")));
            Assert.That(sequence.Slideshow.Slides[0].Body.IsEmpty, Is.True);
        }

        [Test]
        public void LogoRequiresBothExitAndDialogue()
        {
            var root = new GameObject("Panorama conditions fixture");
            try
            {
                var progress = root.AddComponent<GameProgressSaveComponent>(); var dialogue = root.AddComponent<DialogueSaveComponent>();
                var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOnePanoramaContentBuilder.LogoPath);
                var context = new StoryConditionContext(progress, null, dialogue, null, null, null, null, null);
                Assert.That(StoryConditionEvaluator.Evaluate(sequence.Prerequisites, context), Is.False);
                progress.UnlockFlag(GameProgressFlags.VeinsCleared);
                Assert.That(StoryConditionEvaluator.Evaluate(sequence.Prerequisites, context), Is.False);
                dialogue.MarkCompleted(ChapterOnePanoramaContentBuilder.DialogueId);
                Assert.That(StoryConditionEvaluator.Evaluate(sequence.Prerequisites, context), Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void OverlayKeepsWorldVisibleAndRestoresOrdinarySlideshowIncludingErrorText()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab");
            var root = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            try
            {
                var view = root.GetComponentInChildren<NarrativeSlideshowView>(true);
                var expected = view.overlayHiddenGraphics.Select(value => value.enabled).ToArray();
                var fontSize = view.continueLabel.fontSize;
                var offsetMin = view.continueLabel.rectTransform.offsetMin;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Logos/Divinium Shardana Text Logo.png");
                view.SetWorldOverlay(true, sprite);
                Assert.That(view.overlayLogo.gameObject.activeSelf, Is.True);
                Assert.That(view.overlayHiddenGraphics.All(value => !value.enabled), Is.True);
                Assert.That(view.bodyText.enabled || view.subtitleBackground.enabled, Is.False);
                Assert.That(view.continueLabel.rectTransform.offsetMin.x, Is.GreaterThan(offsetMin.x));
                view.SetWorldOverlay(true, sprite, true);
                Assert.That(view.bodyText.enabled && view.subtitleBackground.enabled, Is.True);
                view.SetWorldOverlay(false);
                Assert.That(view.continueLabel.fontSize, Is.EqualTo(fontSize));
                Assert.That(view.continueLabel.rectTransform.offsetMin, Is.EqualTo(offsetMin));
                Assert.That(view.overlayLogo.gameObject.activeSelf, Is.False);
                Assert.That(view.overlayHiddenGraphics.Select(value => value.enabled), Is.EqualTo(expected));
                Assert.That(view.bodyText.enabled && view.subtitleBackground.enabled, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ExteriorStagingIsSceneOwnedAndRewardNoticeIsDeferredUntilLogo()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var presentation = nodes.Select(value => value.GetComponent<WorldStoryPresentation>()).Single(value => value != null);
                Assert.That(presentation.CompanionVisual.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
                Assert.That(presentation.CompanionVisual.activeSelf, Is.False);
                var zone = presentation.GetComponentInChildren<CameraZone>();
                Assert.That(zone.Profile, Is.SameAs(AssetDatabase.LoadAssetAtPath<CameraProfile>(ChapterOnePanoramaContentBuilder.CameraPath)));
                var thresholds = nodes.Select(value => value.GetComponent<WorldStoryThreshold>()).Where(value => value != null).ToArray();
                Assert.That(thresholds.Length,Is.EqualTo(3));
                foreach(var threshold in thresholds)
                {
                var serialized = new SerializedObject(threshold);
                Assert.That(serialized.FindProperty("rewardNoticeHandledFlag").stringValue, Is.EqualTo(GameProgressFlags.SaDomuFound));
                Assert.That(serialized.FindProperty("rewardNoticeRequiredFlag").stringValue, Is.EqualTo(GameProgressFlags.LogoShown));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
