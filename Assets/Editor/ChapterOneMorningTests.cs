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
    public sealed class ChapterOneMorningTests
    {
        [Test]
        public void MorningRequiresDurableEveningAndOpensOnlySalinasWithoutRewardsOrTravel()
        {
            var sequence = Load<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuMorning.asset");
            Assert.That(sequence.IsValid(out string error), Is.True, error);
            Assert.That(sequence.Prerequisites.Conditions.Select(value => value.Key), Is.EquivalentTo(new[] {
                ChapterOneShelterContentBuilder.ClosureId, ChapterOneShelterContentBuilder.HabitableId,
                ChapterOneShelterContentBuilder.RestId, ChapterOneContentBuilder.SaDomuEveningDialogueId }));
            Assert.That(sequence.Prerequisites.Conditions.All(value => !value.Negate), Is.True);
            Assert.That(sequence.UnlockFlags, Is.EqualTo(new[] { GameProgressFlags.SalinasRouteOpen.ToLowerInvariant() }));
            Assert.That(sequence.FixedExperience, Is.Zero); Assert.That(sequence.QuestEffects, Is.Empty);
            Assert.That(sequence.HasSceneTransition || sequence.Repeatable, Is.False);
            Assert.That(sequence.BeginStoryDayId, Is.EqualTo(ChapterOneMorningContentBuilder.DayId));
            Assert.That(sequence.TimeOfDayPhase, Is.EqualTo(TimeOfDayPhase.Morning));
            Assert.That(sequence.ImmediateTimeChange, Is.True);
            var legacy = Load<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuHabitable.asset");
            Assert.That(legacy.ImmediateTimeChange, Is.False, "Older sequences must preserve normal lighting transitions.");
        }

        [Test]
        public void ApprovedDepartureAndCrossroadsTextsStaySeparateAndUnspokenDescriptionHasNoSpeaker()
        {
            var house = Dialogue(ChapterOneMorningContentBuilder.HouseDialogueId);
            var crossroads = Dialogue(ChapterOneMorningContentBuilder.CrossroadsDialogueId);
            Assert.That(house.IsValid(out string error), Is.True, error); Assert.That(crossroads.IsValid(out error), Is.True, error);
            Assert.That(house.Nodes.Where(node => node.type == DialogueNodeType.Line).Select(node => node.text.ItalianFallback),
                Is.EqualTo(new[] { "Hai dormito?", "Abbastanza. Sei già pronto?", "Sì. Se il passaggio è libero, possiamo partire.", "Allora controlliamolo." }));
            Assert.That(house.Nodes.Where(node => node.type == DialogueNodeType.Line).Select(node => node.speaker.SpeakerId), Is.EqualTo(new[] { "jonah", "kaelo", "jonah", "kaelo" }));
            Assert.That(crossroads.Nodes.Where(n=>n.type==DialogueNodeType.Line).Select(n=>n.speaker.SpeakerId),Is.EqualTo(new[]{"jonah","kaelo","jonah"}));
            Assert.That(crossroads.CompletionMessages,Is.Empty);
            Assert.That(house.Nodes.Concat(crossroads.Nodes).SelectMany(node => node.events), Is.Empty);
            Assert.That(house.Nodes.Concat(crossroads.Nodes).Any(node => node.type == DialogueNodeType.Choice), Is.False);
            var boundary = Dialogue(ChapterOneMorningContentBuilder.BoundaryDialogueId);
            Assert.That(boundary.Nodes[0].speaker, Is.Null); Assert.That(boundary.Nodes[0].text.ItalianFallback, Does.Contain("non è ancora disponibile"));
            Assert.That(boundary.Nodes.SelectMany(node => node.events), Is.Empty);
        }

        [TestCase("Chapter01_Cells")]
        [TestCase("Chapter01_Arena")]
        [TestCase("Chapter01_Veins")]
        [TestCase("Chapter01_SaDomu")]
        public void DayIsResolvableAcrossC1AndPresentationsUseExistingOwners(string sceneName)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/" + sceneName + ".unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var environment = nodes.Select(node => node.GetComponent<WorldEnvironmentController>()).Single(value => value != null);
                var dayList = new SerializedObject(environment).FindProperty("storyDays");
                var day = Load<StoryDayDefinition>(ChapterOneMorningContentBuilder.DayPath);
                Assert.That(Enumerable.Range(0, dayList.arraySize).Count(i => dayList.GetArrayElementAtIndex(i).objectReferenceValue == day), Is.EqualTo(1));
                Assert.That(day.DayNumber, Is.EqualTo(2)); Assert.That(day.StartingPhase, Is.EqualTo(TimeOfDayPhase.Morning));
                if (sceneName == "Chapter01_SaDomu")
                {
                    var staging = nodes.Single(node => node.name == ChapterOneMorningContentBuilder.RootName).GetComponent<WorldStoryPresentation>();
                    Assert.That(staging.PreparationSequenceId, Is.EqualTo(ChapterOneMorningContentBuilder.MorningId));
                    Assert.That(staging.PendingConditions.Conditions.Select(value => value.Key), Is.EquivalentTo(new[] {
                        ChapterOneShelterContentBuilder.ClosureId, ChapterOneMorningContentBuilder.DepartureId }));
                    Assert.That(staging.Dialogue.ConversationId, Is.EqualTo(ChapterOneMorningContentBuilder.HouseDialogueId));
                }
                if (sceneName == "Chapter01_Veins")
                {
                    var trigger = nodes.Single(node => node.name == "Crocevia al mattino").GetComponent<WorldDialogueTrigger>();
                    Assert.That(trigger.transform.position, Is.EqualTo(new Vector3(-18f, 0f, 50f) + VeinsLayoutSaveMigration.ExteriorOffset + FinalVeinsLayoutSaveMigration.ExteriorDelta));
                    Assert.That(trigger.Conditions.Conditions.Select(value => value.Key), Is.EquivalentTo(new[] {
                        ChapterOneMorningContentBuilder.MorningId, GameProgressFlags.SalinasRouteOpen.ToLowerInvariant() }));
                    Assert.That(nodes.Single(node => node.name == "Limite tecnico prototipo C1 (non CANON)").GetComponent<BoxCollider>(), Is.Not.Null);
                    Assert.That(nodes.Single(node => node.name == "Fine prototipo C1").GetComponent<WorldDialogueTrigger>().Dialogue.ConversationId,
                        Is.EqualTo(ChapterOneMorningContentBuilder.BoundaryDialogueId));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static DialogueAsset Dialogue(string id) => Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + id + ".asset");
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
