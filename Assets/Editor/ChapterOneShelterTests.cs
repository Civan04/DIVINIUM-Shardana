using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneShelterTests
    {
        [Test]
        public void PreparationUsesApprovedLinesAndNightWithoutHealingOrRewards()
        {
            var dialogue = Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + ChapterOneShelterContentBuilder.PreparationId + ".asset");
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            var lines = dialogue.Nodes.Where(node => node.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Select(node => node.text.ItalianFallback), Is.EqualTo(ChapterOneShelterContentBuilder.Lines.Take(2)));
            Assert.That(lines.Select(node => node.speaker.SpeakerId), Is.EqualTo(new[] { "jonah", "kaelo" }));
            var effect = dialogue.Nodes.SelectMany(node => node.events).Single();
            Assert.That(effect.type, Is.EqualTo(DialogueEventType.BeginStorySequence));
            Assert.That(effect.key, Is.EqualTo(ChapterOneShelterContentBuilder.HabitableId));
            Assert.That(dialogue.CompletionMessages.Single().EntryKey, Is.EqualTo("TXT_ND_C1_018_UI_01"));
            var sequence = Load<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuHabitable.asset");
            Assert.That(sequence.SetTimeOfDayPhase, Is.True); Assert.That(sequence.TimeOfDayPhase, Is.EqualTo(TimeOfDayPhase.Night));
            Assert.That(sequence.FixedExperience, Is.Zero); Assert.That(sequence.UnlockFlags, Is.Empty);
            Assert.That(sequence.QuestEffects, Is.Empty); Assert.That(sequence.HasSceneTransition, Is.False);
        }

        [Test]
        public void EveningIsLinearKaeloSpeaksAndCannotOpenSalinas()
        {
            var asset = Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + "SaDomuEvening.asset");
            Assert.That(asset.IsValid(out string error), Is.True, error);
            var lines = asset.Nodes.Where(node => node.type == DialogueNodeType.Line).ToArray();
            Assert.That(lines.Length, Is.EqualTo(14));
            Assert.That(lines.Select(node => node.text.ItalianFallback), Is.EqualTo(ChapterOneShelterContentBuilder.Lines.Skip(2).Where(line => line != "")));
            Assert.That(lines.First().speaker.SpeakerId, Is.EqualTo("kaelo"));
            Assert.That(lines.Select(node => node.speaker.SpeakerId), Is.EqualTo(new[] { "kaelo", "jonah", "kaelo", "jonah", "kaelo", "jonah", "kaelo", "jonah", "kaelo", "jonah", "kaelo", "jonah", "kaelo", "jonah" }));
            Assert.That(lines.Single(node => node.nodeId == "TXT_ND_C1_018_09").minimumAdvanceDelay, Is.GreaterThan(0));
            Assert.That(asset.Nodes.SelectMany(node => node.events), Is.Empty);
            Assert.That(asset.Nodes.Any(node => node.type == DialogueNodeType.Choice), Is.False);
            var close = Load<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuFirstEvening.asset");
            Assert.That(close.IsValid(out error), Is.True, error);
            Assert.That(close.Prerequisites.Conditions.Select(value => value.Key), Is.EquivalentTo(new[] {
                ChapterOneShelterContentBuilder.HabitableId, ChapterOneShelterContentBuilder.RestId, ChapterOneContentBuilder.SaDomuEveningDialogueId }));
            Assert.That(close.UnlockFlags, Is.Empty); Assert.That(close.BeginStoryDayId, Is.Empty);
            Assert.That(close.SetTimeOfDayPhase, Is.False); Assert.That(close.FixedExperience, Is.Zero);
            Assert.That(close.Slideshow.Slides.Single().Body.EntryKey, Is.EqualTo("TXT_ND_C1_018_UI_02"));
        }

        [Test]
        public void RestAndPresentationUseExistingIndependentOwnersAndLegacyNpcStaysOff()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var rest = nodes.Select(node => node.GetComponent<WorldRestSiteInteractable>()).Single(value => value != null);
                Assert.That(rest.enabled && rest.SaveAfterRest, Is.True);
                Assert.That(rest.CompletedInteractionId, Is.EqualTo(ChapterOneShelterContentBuilder.RestId));
                Assert.That(rest.Prerequisites.Conditions.Single().Kind, Is.EqualTo(StoryConditionKind.StorySequenceCompleted));
                Assert.That(rest.Prerequisites.Conditions.Single().Key, Is.EqualTo(ChapterOneShelterContentBuilder.HabitableId));
                var presentation = nodes.Single(node => node.name == ChapterOneShelterContentBuilder.RootName).GetComponent<WorldStoryPresentation>();
                Assert.That(presentation.PendingConditions.Conditions.Select(value => value.Key), Is.EquivalentTo(new[] {
                    ChapterOneShelterContentBuilder.HabitableId, ChapterOneShelterContentBuilder.RestId, ChapterOneShelterContentBuilder.ClosureId }));
                Assert.That(presentation.PendingConditions.Conditions.Single(value => value.Key == ChapterOneShelterContentBuilder.ClosureId).Negate, Is.True);
                Assert.That(nodes.Single(node => node.name == "Jonah at Sa Domu").gameObject.activeSelf, Is.False);
                Assert.That(nodes.Select(node => node.GetComponent<WorldPreparationInteractable>()).Count(value => value != null), Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
