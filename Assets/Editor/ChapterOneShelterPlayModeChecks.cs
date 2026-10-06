using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using PathChecks = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneShelterPlayModeChecks
    {
        public static IEnumerator Verify(GameSaveSession session, Keyboard keyboard)
        {
            // This regression isolates ND_C1_018; ND_C1_019 has its own continuation checks.
            SceneManager.sceneLoaded += DisableMorning;
            DisableMorning(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            var discovered = GameSaveManager.Load(session.ActiveSlotIndex);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ShelterDiscoveredFixture.json")), JsonUtility.ToJson(discovered, true));
            var rest = Object.FindFirstObjectByType<WorldRestSiteInteractable>();
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            Require(!rest.CanInteract(player.gameObject) && !Rested(), "Discovery already made the house habitable or rested.");
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            var settings = GameSettingsStore.Load();
            try
            {
                var animated = settings.Clone(); animated.reduceMotion = false; animated.fastForwardModeIndex = 0; GameSettingsStore.Save(animated);
                yield return PathChecks.Walk(player, new Vector3(2.4f, 0f, -0.2f));
                var preparation = Object.FindFirstObjectByType<WorldPreparationInteractable>();
                // Interrupt at the first coroutine boundary, before frame stalls can finish a short presentation.
                Require(preparation.CanInteract(player.gameObject), "Preparation fixture is not interactable.");
                preparation.Interact(player.gameObject);
                Require(preparation.IsPreparing && !session.SaveNow(), "Preparation allowed a partial ordinary save.");
                preparation.enabled = false; yield return null;
                Require(!GameplayTimeCoordinator.IsPaused && !Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOneShelterContentBuilder.PreparationId),
                    "Interrupted work retained its blocker or declared completion.");
                yield return PathChecks.Restore(discovered);
                player = Object.FindFirstObjectByType<PlayerMotor>(); session = Object.FindFirstObjectByType<GameSaveSession>();
                yield return PathChecks.Walk(player, new Vector3(2.4f, 0f, -0.2f));
                yield return PathChecks.Interact("Rendi abitabile la casa");
                yield return FinishDialogue(ChapterOneShelterContentBuilder.PreparationId, temporary);
                yield return PathChecks.Wait(Habitable, "Preparation did not persist narrative night.");
                Require(Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentPhase == TimeOfDayPhase.Night && !Rested(), "Preparation rested or failed to advance to night.");
                var prepared = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(JsonUtility.ToJson(prepared.party) == JsonUtility.ToJson(discovered.party), "Preparation healed or changed party statistics.");
                RequireNoRewards(discovered, prepared);
                yield return PathChecks.Restore(prepared); yield return PathChecks.Delay(0.5f);
                Require(!DialogueController.IsDialogueActive && !Object.FindFirstObjectByType<WorldPreparationInteractable>().CanInteract(null), "Preparation replayed after load or evening began without actual rest.");
                player = Object.FindFirstObjectByType<PlayerMotor>(); session = Object.FindFirstObjectByType<GameSaveSession>();
                yield return PathChecks.Walk(player, new Vector3(6f, 0f, -0.2f));
                yield return PathChecks.Walk(player, new Vector3(6f, 0f, 0.8f));
                rest = Object.FindFirstObjectByType<WorldRestSiteInteractable>();
                var beforeRest = GameSaveManager.Load(session.ActiveSlotIndex);
                string partyBeforeRest = JsonUtility.ToJson(beforeRest.party);
                Directory.CreateDirectory(temporary);
                yield return PathChecks.Interact(rest.name);
                Require(rest.LastResult.Status == WorldRestSiteStatus.SaveFailed && !rest.LastResult.SaveSucceeded && !Rested(), "Failed rest leaked a marker or success.");
                var live = new GameSaveData(); Object.FindFirstObjectByType<PartyRosterComponent>().CaptureSave(live);
                Require(JsonUtility.ToJson(live.party) == partyBeforeRest && JsonUtility.ToJson(GameSaveManager.Load(session.ActiveSlotIndex).party) == partyBeforeRest,
                    "Failed rest leaked healing in memory or on disk.");
                Require(!DialogueController.IsDialogueActive, "Failed rest started evening.");
                Directory.Delete(temporary);
                yield return PathChecks.Interact(rest.name);
                Require(rest.LastResult.Status == WorldRestSiteStatus.Rested && rest.LastResult.SaveSucceeded && Rested(), "Actual free rest did not commit.");
                Require(!PartyRecoveryUtility.EvaluateActiveParty(Object.FindFirstObjectByType<PartyRosterComponent>()).NeedsRecovery, "Actual rest left HP/status unrestored.");
                var rested = GameSaveManager.Load(session.ActiveSlotIndex);
                RequireNoRewards(beforeRest, rested); RequireEnvironmentUnchanged(beforeRest, rested);
                yield return PathChecks.Restore(rested);
                session = Object.FindFirstObjectByType<GameSaveSession>();
                yield return FinishDialogue(ChapterOneContentBuilder.SaDomuEveningDialogueId, temporary);
                yield return PathChecks.Wait(() => NarrativeSlideshowController.IsPlaying, "First evening did not begin the chapter-closing cut.");
                yield return PathChecks.Delay(1.2f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ShelterNightLow.png", 640, 480);
                var slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                Directory.CreateDirectory(temporary);
                PathChecks.Submit(slideshow.View.continueButton); yield return PathChecks.Delay(0.3f);
                Require(NarrativeSlideshowController.IsPlaying && !Closed(), "Failed closing write lost its retry or falsely closed C1.");
                Directory.Delete(temporary);
                var pendingCut = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(pendingCut.quests.Single(quest => quest.questId == ChapterOneContentBuilder.QuestId).state == QuestSaveState.Active,
                    "The dialogue or failed closing cut completed C1 before its durable conclusion.");
                yield return PathChecks.Restore(pendingCut);
                yield return PathChecks.Wait(() => NarrativeSlideshowController.IsPlaying, "Reload lost the pending closing cut.");
                yield return PathChecks.Delay(1.2f);
                session = Object.FindFirstObjectByType<GameSaveSession>();
                slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                PathChecks.Submit(slideshow.View.continueButton);
                yield return PathChecks.Wait(() => Closed() && PlayerInputReader.CanReadGameplayInput, "Closing retry did not return control.");
                var closed = GameSaveManager.Load(session.ActiveSlotIndex);
                RequireNoRewards(rested, closed); RequireEnvironmentUnchanged(rested, closed); RequireClosedFlags();
                Require(closed.quests.Single(quest => quest.questId == ChapterOneContentBuilder.QuestId).state == QuestSaveState.Completed,
                    "The natural first evening did not complete the existing C1 quest.");
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ShelterClosedNaturalFixture.json")), JsonUtility.ToJson(closed, true));
                yield return PathChecks.Restore(closed); yield return PathChecks.Delay(1f);
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && Closed(), "Closed chapter replayed work, dialogue or cut after load.");

                // Separate fixture exercises later injuries, statuses and already-full first rest, not natural combat outcomes.
                var party = Object.FindFirstObjectByType<PartyRosterComponent>();
                Require(party.SetCurrentHealth("kaelo", 1) && party.ReplacePersistentStatuses("kaelo", new[] {
                    new PartyStatusSaveData { statusId = "bleeding", remainingRounds = 3 } }), "Cannot prepare recovery fixture.");
                Require(party.FindMember("kaelo").statuses.Count == 1, "Status fixture was not accepted.");
                session = Object.FindFirstObjectByType<GameSaveSession>(); Require(session.SaveNow(), "Cannot save recovery fixture.");
                var wounded = GameSaveManager.Load(session.ActiveSlotIndex);
                rest = Object.FindFirstObjectByType<WorldRestSiteInteractable>(); rest.Interact(party.gameObject);
                Require(rest.LastResult.Recovery.RemovedStatuses == 1 && rest.LastResult.Recovery.RestoredHealth > 0 && rest.LastResult.SaveSucceeded,
                    "Repeat free rest did not heal HP/status.");
                RequireEnvironmentUnchanged(wounded, GameSaveManager.Load(session.ActiveSlotIndex));
                RequireNoRewards(wounded, GameSaveManager.Load(session.ActiveSlotIndex));
                yield return PathChecks.Delay(1f); Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && Closed(), "Repeat rest restarted C1 or advanced morning.");

                yield return PathChecks.Restore(prepared);
                party = Object.FindFirstObjectByType<PartyRosterComponent>(); PartyRecoveryUtility.RecoverActiveParty(party);
                session = Object.FindFirstObjectByType<GameSaveSession>(); Require(session.SaveNow(), "Cannot save full-HP fixture.");
                var full = GameSaveManager.Load(session.ActiveSlotIndex);
                rest = Object.FindFirstObjectByType<WorldRestSiteInteractable>(); rest.Interact(party.gameObject);
                Require(RestEdAndUnchanged(full, session), "Already-full first rest failed or changed resources.");
                yield return FinishDialogue(ChapterOneContentBuilder.SaDomuEveningDialogueId, fastForward: true);
                yield return PathChecks.Wait(() => NarrativeSlideshowController.IsPlaying, "Full-HP rest blocked evening.");
                yield return PathChecks.Delay(1.2f);
                PathChecks.Submit(Object.FindFirstObjectByType<NarrativeSlideshowController>().View.skipButton);
                yield return PathChecks.Wait(() => Closed() && PlayerInputReader.CanReadGameplayInput, "Skipped cut did not persist its one closing result.");
                RequireClosedFlags();
                yield return PathChecks.Restore(GameSaveManager.Load(session.ActiveSlotIndex)); yield return PathChecks.Delay(1f);
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying, "Skipped cut replayed after load.");
                var reduced = GameSettingsStore.Load().Clone(); reduced.reduceMotion = true; GameSettingsStore.Save(reduced);
                yield return PathChecks.Restore(discovered);
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return PathChecks.Walk(player, new Vector3(2.4f, 0f, -0.2f));
                yield return PathChecks.Interact("Rendi abitabile la casa");
                yield return FinishDialogue(ChapterOneShelterContentBuilder.PreparationId);
                yield return PathChecks.Wait(Habitable, "Reduced-motion work did not complete.");
                Require(!Rested() && PartyRecoveryUtility.EvaluateActiveParty(Object.FindFirstObjectByType<PartyRosterComponent>()).HasActiveParty,
                    "Reduced-motion work invented actual rest or lost the party.");
                Require(JsonUtility.ToJson(GameSaveManager.Load(Object.FindFirstObjectByType<GameSaveSession>().ActiveSlotIndex).party) == JsonUtility.ToJson(discovered.party),
                    "Reduced-motion work healed the party.");
                Debug.Log("C1 shelter passed: interrupted work/load, real preparation input, approved dialogue and End rollback/retry, no premature cure, night without rewards, rest write rollback/retry, full HP/status recovery, first evening and closing write retry, reload without repetition, repeat free rest without morning, full-HP first rest and skippable cut. Salinas/fast travel remain closed.");
            }
            finally
            {
                SceneManager.sceneLoaded -= DisableMorning;
                var morning = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(node => node.name == ChapterOneMorningContentBuilder.RootName);
                if (morning != null) morning.gameObject.SetActive(true);
                if (Directory.Exists(temporary)) Directory.Delete(temporary); GameSettingsStore.Save(settings);
            }
        }

        private static void DisableMorning(Scene scene, LoadSceneMode mode)
        {
            var morning = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(node => node.name == ChapterOneMorningContentBuilder.RootName);
            if (morning != null) morning.gameObject.SetActive(false);
        }

        private static bool RestEdAndUnchanged(GameSaveData before, GameSaveSession session)
        {
            var after = GameSaveManager.Load(session.ActiveSlotIndex);
            RequireNoRewards(before, after); RequireEnvironmentUnchanged(before, after);
            return Rested() && JsonUtility.ToJson(before.party) == JsonUtility.ToJson(after.party);
        }
        private static bool Habitable() => Object.FindFirstObjectByType<StoryFlowStateSaveComponent>().IsSequenceCompleted(ChapterOneShelterContentBuilder.HabitableId);
        private static bool Rested() => Object.FindFirstObjectByType<ExplorationStateSaveComponent>().IsInteractionCompleted(ChapterOneShelterContentBuilder.RestId);
        private static bool Closed() => Object.FindFirstObjectByType<StoryFlowStateSaveComponent>().IsSequenceCompleted(ChapterOneShelterContentBuilder.ClosureId);
        private static void RequireClosedFlags()
        {
            var flags = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            Require(!flags.HasFlag(GameProgressFlags.SalinasRouteOpen) && !flags.HasFlag(GameProgressFlags.FastTravelUnlocked), "House advanced morning or fast travel.");
        }
        private static void RequireNoRewards(GameSaveData before, GameSaveData after)
        {
            Require(after.bronze == before.bronze && after.inventory.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.inventory.Select(value => JsonUtility.ToJson(value))) &&
                after.party.members.Select(member => member.characterId + ":" + member.level + ":" + member.experience)
                    .SequenceEqual(before.party.members.Select(member => member.characterId + ":" + member.level + ":" + member.experience)), "Shelter granted Bronze/items/EXP/levels.");
        }
        private static void RequireEnvironmentUnchanged(GameSaveData before, GameSaveData after)
        {
            // Solar time is the presentation's interpolated light value; narrative phase/day/weather are authoritative.
            var previous = before.customData.Where(value => value.key.StartsWith("world.environment.") && value.key != "world.environment.solar_time")
                .Select(value => value.key + "=" + value.value).OrderBy(value => value).ToArray();
            var current = after.customData.Where(value => value.key.StartsWith("world.environment.") && value.key != "world.environment.solar_time")
                .Select(value => value.key + "=" + value.value).OrderBy(value => value).ToArray();
            Require(previous.SequenceEqual(current), "Rest/evening advanced the day/weather: " + string.Join(";", previous) + " -> " + string.Join(";", current));
        }
        private static IEnumerator FinishDialogue(string id, string blockedTemporary = null, bool fastForward = false)
        {
            yield return PathChecks.Wait(() => DialogueController.IsDialogueActive, "Missing shelter dialogue " + id);
            var controller = Object.FindFirstObjectByType<DialogueController>();
            Require(controller.ActiveDialogue.ConversationId == id, "Unexpected shelter dialogue.");
            if (fastForward)
            {
                PathChecks.Submit(controller.View.FastForwardButton);
                Require(controller.IsFastForwardEnabled && controller.IsFastForwardingCurrentLine, "Evening fast-forward button did not accelerate the line.");
            }
            bool failed = false;
            bool captured = false;
            double deadline = EditorApplication.timeSinceStartup + 35d;
            while (controller.ActiveDialogue?.ConversationId == id)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Shelter dialogue did not finish.");
                if (!controller.IsCurrentLineComplete) PathChecks.Submit(controller.View.AdvanceButton);
                Canvas.ForceUpdateCanvases();
                Require(controller.View.LineText.cachedTextGenerator.characterCountVisible >= controller.View.LineText.text.TrimEnd().Length, "Clipped shelter line.");
                if (!fastForward && !captured && controller.CurrentNode?.nodeId == "TXT_ND_C1_018_11")
                {
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ShelterEveningLow.png", 640, 480);
                    captured = true;
                }
                bool last = controller.CurrentNode?.nextNodeId == "end";
                if (last && blockedTemporary != null && !failed) Directory.CreateDirectory(blockedTemporary);
                PathChecks.Submit(controller.View.AdvanceButton); yield return PathChecks.Delay(0.12f);
                if (controller.LastCommitError != null && blockedTemporary != null && !failed)
                {
                    Require(!Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(id) && !Closed(), "Failed End leaked dialogue/chapter completion.");
                    Require(DialogueController.IsDialogueActive, "Failed End lost retry."); Directory.Delete(blockedTemporary); failed = true;
                }
            }
            Require(blockedTemporary == null || failed, "Shelter End failure not exercised.");
            yield return null;
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
