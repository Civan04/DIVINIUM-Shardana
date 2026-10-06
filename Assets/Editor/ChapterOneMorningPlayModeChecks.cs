using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using PathChecks = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneMorningPlayModeChecks
    {
        public static void IsolateFixtureLoad() => SceneManager.sceneLoaded += DisableMorning;
        public static void ReleaseFixtureIsolation() => SceneManager.sceneLoaded -= DisableMorning;
        private static void DisableMorning(Scene scene, LoadSceneMode mode)
        { var root = MorningRoot(); if (root != null) root.SetActive(false); }
        private static GameObject MorningRoot() => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).FirstOrDefault(node => node.name == ChapterOneMorningContentBuilder.RootName)?.gameObject;

        public static IEnumerator Verify(GameSaveSession session)
        {
            var closed = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(closed.customData.Any(value => value.key == "story.flow.completed." + ChapterOneShelterContentBuilder.ClosureId), "Morning fixture has not actually closed C1.");
            Require(!Has(GameProgressFlags.SalinasRouteOpen), "Morning already opened in the night fixture.");
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            try
            {
                // Negative snapshots only: neither an arbitrary phase change nor reload substitutes a narrative prerequisite.
                foreach (string key in new[] { "story.flow.completed." + ChapterOneShelterContentBuilder.ClosureId,
                    "story.flow.completed." + ChapterOneShelterContentBuilder.HabitableId,
                    "world.exploration.interaction." + ChapterOneShelterContentBuilder.RestId,
                    "dialogue.completed." + ChapterOneContentBuilder.SaDomuEveningDialogueId })
                {
                    var incomplete = GameSaveManager.Clone(closed); incomplete.customData.RemoveAll(value => value.key == key);
                    yield return PathChecks.Restore(incomplete);
                    Object.FindFirstObjectByType<WorldEnvironmentController>().SetPhase(TimeOfDayPhase.Morning, 0f);
                    Require(!StoryFlowController.Instance.TryBeginImmediateSequence(ChapterOneMorningContentBuilder.MorningId) && !Has(GameProgressFlags.SalinasRouteOpen),
                        "A missing prerequisite was replaced by time/reload: " + key);
                }
                yield return PathChecks.Restore(closed);
                session = Object.FindFirstObjectByType<GameSaveSession>();
                Directory.CreateDirectory(temporary); ReleaseFixtureIsolation(); MorningRoot().SetActive(true);
                yield return PathChecks.Wait(() => StoryFlowController.Instance.LastCommitError != null, "Morning write failure was not exercised.");
                Require(!Has(GameProgressFlags.SalinasRouteOpen) && !Completed(ChapterOneMorningContentBuilder.MorningId) &&
                    Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentPhase == TimeOfDayPhase.Night,
                    "Failed morning leaked the open route or changed the narrative day.");
                Require(!session.SaveNow() && !PlayerInputReader.CanReadGameplayInput, "Failed morning released its staged world.");
                RequireNoResources(closed, GameSaveManager.Load(session.ActiveSlotIndex));
                Directory.Delete(temporary);
                yield return PathChecks.Wait(() => DialogueController.IsDialogueActive, "Morning retry did not start the departure dialogue.");
                Require(Completed(ChapterOneMorningContentBuilder.MorningId) && Has(GameProgressFlags.SalinasRouteOpen), "Morning dialogue started before the opening commit.");
                var environment = Object.FindFirstObjectByType<WorldEnvironmentController>();
                Require(environment.CurrentDay.DayId == ChapterOneMorningContentBuilder.DayId && environment.CurrentDayNumber == 2 &&
                    environment.CurrentPhase == TimeOfDayPhase.Morning && !environment.IsTransitioning, "Morning light/day was not ready for the conversation.");
                Require(!Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOneMorningContentBuilder.CrossroadsDialogueId), "The house observed the open crossroads prematurely.");
                var morning = GameSaveManager.Load(session.ActiveSlotIndex); RequireNoResources(closed, morning);
                var dialogue = Object.FindFirstObjectByType<DialogueController>();
                if (!dialogue.IsCurrentLineComplete) PathChecks.Submit(dialogue.View.AdvanceButton);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("MorningHouseLow.png", 640, 480);
                yield return PathChecks.Restore(morning);
                yield return FinishDialogue(ChapterOneMorningContentBuilder.HouseDialogueId, temporary);
                yield return PathChecks.Wait(() => Completed(ChapterOneMorningContentBuilder.DepartureId) && PlayerInputReader.CanReadGameplayInput, "Departure did not return control for ordinary preparation.");
                session = Object.FindFirstObjectByType<GameSaveSession>(); var departed = GameSaveManager.Load(session.ActiveSlotIndex);
                RequireNoResources(closed, departed); RequireNoC2Progress();
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "MorningDepartureNaturalFixture.json")), JsonUtility.ToJson(departed, true));
                yield return PathChecks.Restore(departed); yield return PathChecks.Delay(1.2f);
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying, "Completed departure replayed or advanced another day.");
                Require(Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentDayNumber == 2, "Reload incremented the story day.");
                var player = Object.FindFirstObjectByType<PlayerMotor>();
                var rest = Object.FindFirstObjectByType<WorldRestSiteInteractable>(); rest.Interact(player.gameObject);
                yield return PathChecks.Delay(1f);
                Require(!DialogueController.IsDialogueActive && Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentDayNumber == 2, "Ordinary rest repeated the morning.");

                yield return PathChecks.Walk(player, new Vector3(3f, 0f, -5.6f));
                yield return PathChecks.Interact("Ritorno al Sentiero degli Stagni");
                yield return PathChecks.Wait(() => SceneManager.GetActiveScene().name == "Chapter01_Veins" && !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady,
                    "Departure did not arrive on foot at the existing crossroads.", 30d);
                player = Object.FindFirstObjectByType<PlayerMotor>(); session = Object.FindFirstObjectByType<GameSaveSession>();
                Require(Vector3.Distance(player.transform.position, new Vector3(-36f, 0f, 46f)) < 0.3f, "Wrong return arrival.");
                var gate = Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(value => value.GateId == "gf01_salinas_flock");
                gate.RefreshState(true); Require(gate.IsOpen && !GameObject.Find("Pecore - prototipo visibile"), "Reload restored the flock/collision after opening.");
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 46f));
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 50f), stopAtDialogue: true);
                dialogue = Object.FindFirstObjectByType<DialogueController>();
                if (!dialogue.IsCurrentLineComplete) PathChecks.Submit(dialogue.View.AdvanceButton);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("MorningCrossroadsLow.png", 640, 480);
                yield return FinishDialogue(ChapterOneMorningContentBuilder.CrossroadsDialogueId, temporary);
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 54.8f));
                Require(player.transform.position.z > 54.5f, "The vanished flock still blocked passage.");
                var exterior = GameSaveManager.Load(session.ActiveSlotIndex);
                RequireNoResources(closed, exterior); RequireNoC2Progress();
                yield return PathChecks.Restore(exterior); yield return PathChecks.Delay(1f);
                Require(!DialogueController.IsDialogueActive && Has(GameProgressFlags.SalinasRouteOpen), "Open route/remark did not persist.");
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 56.4f), stopAtDialogue: true);
                dialogue = Object.FindFirstObjectByType<DialogueController>();
                if (!dialogue.IsCurrentLineComplete) PathChecks.Submit(dialogue.View.AdvanceButton);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("MorningSliceBoundaryLow.png", 640, 480);
                yield return FinishDialogue(ChapterOneMorningContentBuilder.BoundaryDialogueId);
                Require(SceneManager.GetActiveScene().name == "Chapter01_Veins" && !LoadingScreen.IsLoading, "The slice attempted a missing C2 scene load.");
                yield return PathChecks.Push(player, new Vector3(-18f, 0f, 60f), 1f);
                Require(player.transform.position.z < 57.9f && player.transform.position.y > -0.4f, "The explicit technical slice endpoint allowed falling outside the map.");
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 46f));
                yield return PathChecks.Walk(player, new Vector3(6.7f, 0f, 46f));
                yield return PathChecks.Push(player, new Vector3(12f, 0f, 46f), 1f);
                Require(player.transform.position.x < 7.8f, "Morning opened Maimoni.");
                Require(!DiviniumShardana.Combat.CombatController.IsCombatActive, "Morning created an extra combat.");

                // Separate history variant: the previous flock conversation is absent, not a prerequisite of the new remark.
                var directHouse = GameSaveManager.Clone(departed);
                directHouse.customData.RemoveAll(value => value.key.StartsWith("dialogue.") && value.key.Contains(ChapterOneCrossroadsContentBuilder.FlockId));
                yield return PathChecks.Restore(directHouse); player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return PathChecks.Walk(player, new Vector3(3f, 0f, -5.6f)); yield return PathChecks.Interact("Ritorno al Sentiero degli Stagni");
                yield return PathChecks.Wait(() => SceneManager.GetActiveScene().name == "Chapter01_Veins" && !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady, "Direct-house history did not return.", 30d);
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 46f));
                yield return PathChecks.Walk(player, new Vector3(-18f, 0f, 50f), stopAtDialogue: true);
                yield return FinishDialogue(ChapterOneMorningContentBuilder.CrossroadsDialogueId);
                Require(!Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOneCrossroadsContentBuilder.FlockId), "Morning forced yesterday's flock dialogue.");
                RequireNoC2Progress(); RequireNoResources(closed, GameSaveManager.Load(Object.FindFirstObjectByType<GameSaveSession>().ActiveSlotIndex));
                Debug.Log("C1 morning passed: narrative prerequisites, phase/reload negatives, opening write rollback/retry, visible morning before dialogue, pending dialogue reload and End retry, no rewards/heal/levels, preparation and manual house departure, crossroads once, missing-flock history, collision passage/load, Maimoni closed and explicit production endpoint without missing C2 load.");
            }
            finally { ReleaseFixtureIsolation(); if (Directory.Exists(temporary)) Directory.Delete(temporary); }
        }

        private static IEnumerator FinishDialogue(string id, string blockedTemporary = null)
        {
            yield return PathChecks.Wait(() => DialogueController.IsDialogueActive, "Missing morning dialogue: " + id);
            var controller = Object.FindFirstObjectByType<DialogueController>();
            Require(controller.ActiveDialogue.ConversationId == id, "Wrong morning dialogue: " + controller.ActiveDialogue.ConversationId);
            bool failed = false; double deadline = EditorApplication.timeSinceStartup + 30d;
            while (controller.ActiveDialogue?.ConversationId == id)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Morning dialogue did not finish.");
                if (!controller.IsCurrentLineComplete) PathChecks.Submit(controller.View.AdvanceButton);
                Canvas.ForceUpdateCanvases();
                Require(controller.View.LineText.cachedTextGenerator.characterCountVisible >= controller.View.LineText.text.TrimEnd().Length, "Clipped morning text.");
                if (controller.CurrentNode?.nextNodeId == "end" && blockedTemporary != null && !failed) Directory.CreateDirectory(blockedTemporary);
                PathChecks.Submit(controller.View.AdvanceButton); yield return PathChecks.Delay(0.12f);
                if (blockedTemporary != null && !failed && controller.LastCommitError != null)
                {
                    Require(!Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(id) && DialogueController.IsDialogueActive, "Failed End lost its durable retry.");
                    Directory.Delete(blockedTemporary); failed = true;
                }
            }
            Require(blockedTemporary == null || failed, "Morning End failure was not exercised.");
            yield return PathChecks.Wait(() => PlayerInputReader.CanReadGameplayInput, "Morning dialogue did not return control.");
        }
        private static bool Completed(string id) => Object.FindFirstObjectByType<StoryFlowStateSaveComponent>().IsSequenceCompleted(id);
        private static bool Has(string flag) => Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(flag);
        private static void RequireNoC2Progress()
        {
            Require(!Has(GameProgressFlags.SalinasAllied) && !Has(GameProgressFlags.FastTravelUnlocked), "Morning advanced alliance or fast travel.");
            var data = GameSaveManager.Load(Object.FindFirstObjectByType<GameSaveSession>().ActiveSlotIndex);
            Require(!data.customData.Any(value => (value.key.StartsWith("world.exploration.encounter.") || value.key.StartsWith("map.fast_travel.")) && value.key.Contains("salinas")),
                "Morning marked C2 encounters or Salinas travel/visit.");
        }
        private static void RequireNoResources(GameSaveData before, GameSaveData after)
        {
            Require(after.bronze == before.bronze && JsonUtility.ToJson(after.party) == JsonUtility.ToJson(before.party) &&
                after.inventory.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.inventory.Select(value => JsonUtility.ToJson(value))) &&
                after.quests.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.quests.Select(value => JsonUtility.ToJson(value))), "Morning changed party HP/status/EXP/levels, rewards, inventory or quests.");
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
