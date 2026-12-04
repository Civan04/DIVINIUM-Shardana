using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneTerritoryTests
    {
        [Test]
        public void ExitPreservesGrantAndRequirementsButTravelsToIsolatedShore()
        {
            var exit = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset");
            Assert.That(exit.IsValid(out string error), Is.True, error);
            Assert.That(exit.DestinationSceneName, Is.EqualTo(ChapterOneTerritoryBuilder.SceneName));
            Assert.That(exit.DestinationArrivalId, Is.EqualTo(ChapterOneVeinsContentBuilder.ExteriorArrivalId));
            Assert.That(exit.TransitionStyle, Is.EqualTo(LoadingTransitionStyle.Cinematic));
            Assert.That(LoadingScreen.ShowsLoadingContent(exit.TransitionStyle), Is.False);
            Assert.That(exit.FixedExperience, Is.EqualTo(122)); Assert.That(exit.Prerequisites.Conditions.Count, Is.EqualTo(8));
            Assert.That(exit.ExperienceRecipients, Is.EquivalentTo(new[] { "kaelo", "jonah" }));
            Assert.That(exit.UnlockFlags, Is.EquivalentTo(new[] { GameProgressFlags.VeinsCleared.ToLowerInvariant() }));
        }

        [Test]
        public void LogoIsCommittedEllipsisNotFastTravelOrAnotherReward()
        {
            var logo = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOnePanoramaContentBuilder.LogoPath);
            Assert.That(logo.IsValid(out string error), Is.True, error);
            Assert.That(logo.DestinationSceneName, Is.EqualTo(ChapterOneTerritoryBuilder.SceneName));
            Assert.That(logo.DestinationArrivalId, Is.EqualTo(ChapterOneTerritoryBuilder.VillageArrival));
            Assert.That(logo.TransitionStyle, Is.EqualTo(LoadingTransitionStyle.Cinematic));
            Assert.That(logo.FixedExperience, Is.Zero); Assert.That(logo.QuestEffects, Is.Empty);
            Assert.That(logo.Slideshow.Slides[0].MinimumDuration, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void CampaignSceneUsesOneRealPartyAndNoStudyHotkeysOrDuplicateJonah()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                Assert.That(nodes.Count(n => n.GetComponent<GameSaveSession>() != null), Is.EqualTo(1));
                Assert.That(nodes.Count(n => n.GetComponent<PartyRosterComponent>() != null), Is.EqualTo(1));
                Assert.That(nodes.Count(n => n.GetComponent<PlayerMotor>() != null), Is.EqualTo(1));
                Assert.That(nodes.Count(n => n.GetComponent<CompanionFollower>() != null), Is.EqualTo(1));
                Assert.That(nodes.Any(n => n.GetComponent<TerritoryScaleStudy>() != null), Is.False);
                Assert.That(nodes.Any(n => n.GetComponent<WorldEncounterActor>() != null), Is.False);
                Assert.That(nodes.Select(n => n.GetComponent<SceneArrivalPoint>()).Where(a => a != null).Select(a => a.ArrivalId),
                    Is.EquivalentTo(new[] { ChapterOneVeinsContentBuilder.ExteriorArrivalId, ChapterOneTerritoryBuilder.VillageArrival, ChapterOneCrossroadsContentBuilder.ReturnArrival }));
                Assert.That(nodes.Single(n => n.GetComponent<SceneArrivalPoint>()?.ArrivalId == ChapterOneTerritoryBuilder.VillageArrival).position.x, Is.Zero.Within(.01));
                var stage = nodes.Select(n => n.GetComponent<ChapterOneTerritoryStage>()).Single(s => s != null);
                Assert.That(stage.DistantCamera.farClipPlane, Is.GreaterThan(10000)); Assert.That(stage.WorldLogo.sprite, Is.Not.Null);
                Assert.That(nodes.Select(n => n.GetComponent<StorySceneExitInteractable>()).Single(e => e != null).DestinationSceneName, Is.EqualTo("Chapter01_SaDomu"));
                Assert.That(nodes.Any(n => n.name == "Chiusura C1 E"), Is.True); Assert.That(nodes.Any(n => n.name == "Chiusura C1 F"), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ShoreFreezesTheBodyWithoutDisablingAnyCoreSaveService()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                var stage = all.OfType<ChapterOneTerritoryStage>().Single();
                var data = new GameSaveData(); data.unlockedFlags.Add(GameProgressFlags.VeinsCleared.ToLowerInvariant());
                stage.RestoreSave(data);
                Assert.That(all.OfType<PlayerMotor>().Single().isActiveAndEnabled, Is.True);
                Assert.That(all.OfType<PlayerMotor>().Single().GetComponent<CharacterController>().enabled, Is.False);
                Assert.That(GameSaveRestorePlan.TryBuild(all, true, out _, out string error), Is.True, error);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void VillageWorldMapProjectionUsesExistingHomeAnchorWithoutUnlockingTravel()
        {
            var area = AssetDatabase.LoadAssetAtPath<MapAreaDefinition>(ChapterOneTerritoryBuilder.Data + "/MariErmiMap.asset");
            var world = AssetDatabase.LoadAssetAtPath<WorldMapDefinition>("Assets/Mapping/WorldMap.asset");
            Assert.That(world.TryProjectPlayer(area, Vector3.zero, out var uv), Is.True);
            Assert.That(Vector2.Distance(uv, world.Find("ft_sa_domu").Position), Is.LessThan(.00001));
            Assert.That(area.Markers.Any(m => m.FastTravelPoint), Is.False);
            Assert.That(world.LocationRevealedIn(area), Is.Empty);
        }

        [Test]
        public void HouseReturnsToVillageAndOldVeinsSavesHaveAnExplicitBridge()
        {
            foreach (string name in new[] { "Chapter01_SaDomu", "Chapter01_Veins" })
            {
                var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/" + name + ".unity");
                try
                {
                    var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                    if (name.EndsWith("SaDomu"))
                    {
                        var exit = nodes.Select(n => n.GetComponent<StorySceneExitInteractable>()).Single(e => e != null);
                        Assert.That(exit.DestinationSceneName, Is.EqualTo(ChapterOneTerritoryBuilder.SceneName));
                        Assert.That(exit.DestinationArrivalId, Is.EqualTo(ChapterOneCrossroadsContentBuilder.ReturnArrival));
                    }
                    else Assert.That(nodes.Count(n => n.GetComponent<ChapterOneLegacyExteriorTransfer>() != null), Is.EqualTo(1));
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }
    }
}
