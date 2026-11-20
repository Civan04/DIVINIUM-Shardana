using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Audio;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneOpeningPlayModeChecks
    {
        private static Keyboard testKeyboard;
        private static GameSaveData savedArenaContinuation;
        private static GameSaveData firstVeinsResult;
        public static IEnumerator Verify(GameSaveSession session) => Flatten(VerifyPath(session));
        public static IEnumerator VerifyWithoutOptionalInspections(GameSaveSession session) => Flatten(VerifyPath(session));
        public static IEnumerator VerifyOrdeal(GameSaveSession session) => Flatten(VerifyOrdealPath(session));
        public static IEnumerator VerifyJonah(GameSaveSession session) => Flatten(VerifyJonahPath(session));
        public static IEnumerator VerifyFirstBattito(GameSaveSession session) => Flatten(VerifyFirstBattitoPath(session));
        public static IEnumerator VerifyOutletAndGallery(GameSaveSession session) => Flatten(VerifyOutletAndGalleryPath(session));
        public static IEnumerator VerifyReturnAndCheckpoint(GameSaveSession session) => Flatten(VerifyReturnAndCheckpointPath(session));
        public static IEnumerator VerifyThreeCurrents(GameSaveSession session) => Flatten(VerifyThreeCurrentsPath(session));
        public static IEnumerator VerifyOutletGuard(GameSaveSession session) => Flatten(VerifyOutletGuardPath(session));
        public static IEnumerator VerifyDam(GameSaveSession session) => Flatten(VerifyDamPath(session));
        public static IEnumerator VerifyMaintenanceElite(GameSaveSession session) => Flatten(VerifyMaintenanceElitePath(session));
        public static IEnumerator VerifyVeinsExit(GameSaveSession session) => Flatten(VerifyVeinsExitPath(session));

        private static long TotalExperience(PartyMemberSaveData member, CombatBalanceProfile balance)
        {
            long result = member.experience;
            for (int level = 1; level < member.level; level++) result += balance.ExperienceToNextLevel(level);
            return result;
        }

        private static void RequireExitGrant(GameSaveData before, GameSaveData after, CombatBalanceProfile balance)
        {
            foreach (string id in new[] { "kaelo", "jonah" })
            {
                var prior = before.party.members.Single(value => value.characterId == id);
                var next = after.party.members.Single(value => value.characterId == id);
                Require(TotalExperience(next, balance) - TotalExperience(prior, balance) == 122 &&
                    next.currentHealth == prior.currentHealth && next.equippedTalismanId == prior.equippedTalismanId &&
                    next.statuses.Count == prior.statuses.Count && next.statuses.Zip(prior.statuses, (a, b) =>
                        a.statusId == b.statusId && a.strength == b.strength && a.remainingRounds == b.remainingRounds).All(value => value),
                    "Exit did not give fixed individual experience or changed health/equipment/status: " + id);
            }
            Require(after.bronze == before.bronze && JsonUtility.ToJson(new InventoryComparison { items = after.inventory }) ==
                JsonUtility.ToJson(new InventoryComparison { items = before.inventory }), "Exit changed Bronze or inventory.");
            Require(after.unlockedFlags.Contains(GameProgressFlags.VeinsCleared.ToLowerInvariant()) && !after.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()) &&
                !after.unlockedFlags.Contains(GameProgressFlags.SaDomuFound.ToLowerInvariant()) && after.sceneName == "Chapter01_Veins" &&
                after.customData.Any(value => value.key == "story.flow.completed." + ChapterOneContentBuilder.VeinsExitSequenceId && value.value == "1"),
                "Exit did not persist completion separately from logo/home.");
            var quest = after.quests.Single(value => value.questId == "gf01_escape_from_atlantis");
            Require(quest.state == QuestSaveState.Active && quest.objectives.Single(value => value.objectiveId == "gf01_leave_veins").currentAmount == 1,
                "Exit failed the objective or closed the chapter early.");
        }

        private static IEnumerator ReloadExitSnapshot(GameSaveData snapshot)
        {
            var previousSession = Object.FindFirstObjectByType<GameSaveSession>();
            Require(GameSaveManager.Save(snapshot) && GameSaveSession.QueueRestoreForNextScene(snapshot), "Could not stage exterior resume fixture.");
            LoadingScreen.LoadScene("Chapter01_Veins");
            double deadline = EditorApplication.timeSinceStartup + 20d;
            yield return null;
            while (LoadingScreen.IsLoading || !GameSaveSession.IsGameplayReady ||
                Object.FindFirstObjectByType<GameSaveSession>() == previousSession)
            { Require(EditorApplication.timeSinceStartup < deadline, "Exterior restore timed out."); yield return null; }
            yield return WaitForWorldInteraction();
        }

        private static IEnumerator VerifyVeinsExitPath(GameSaveSession session)
        {
            // Threshold diagnostics isolate the committed grant from the following presentation.
            void SuspendPresentation(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
            {
                foreach (var presentation in Object.FindObjectsByType<WorldStoryPresentation>(FindObjectsSortMode.None))
                    presentation.enabled = false;
            }
            SuspendPresentation(default, default);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += SuspendPresentation;
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var flow = Object.FindFirstObjectByType<StoryFlowController>();
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var threshold = Object.FindFirstObjectByType<WorldStoryThreshold>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return WaitForWorldInteraction(); Require(session.SaveNow(), "Could not save the natural open Dam state.");
                var natural = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(flow.CanBeginSequence(ChapterOneContentBuilder.VeinsExitSequenceId), "Mandatory route did not authorize the exit.");
                string[] missing = { "gf01_jonah_joined", "world.exploration.interaction." + ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant(),
                    "world.exploration.encounter.gf01_veins_patrol", "world.exploration.interaction." + ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant(),
                    "world.exploration.encounter." + ChapterOneVeinsContentBuilder.CheckpointId, "world.puzzle.solved." + ChapterOneVeinsContentBuilder.NodeId,
                    "world.exploration.encounter." + ChapterOneVeinsContentBuilder.OutletGuardId,
                    "world.exploration.interaction." + ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant() };
                foreach (string key in missing)
                {
                    var fixture = GameSaveManager.Clone(natural); fixture.customData.RemoveAll(value => value.key == key); fixture.unlockedFlags.Remove(key);
                    Require(GameSaveManager.Save(fixture) && session.LoadActiveSlot(), "Could not prepare missing exit prerequisite.");
                    yield return WaitForWorldInteraction();
                    Require(!flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId) && !flow.HasActiveSequence &&
                        !Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared), "Exit bypassed a mandatory prerequisite: " + key);
                }
                Require(GameSaveManager.Save(natural) && session.LoadActiveSlot(), "Could not restore natural Dam after prerequisite fixtures.");
                yield return WaitForWorldInteraction();
                var arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                    .Single(value => value.ArrivalId == ChapterOneVeinsContentBuilder.ExteriorArrivalId);
                var duplicateArrival = new GameObject("Ambiguous arrival test fixture");
                try
                {
                    duplicateArrival.AddComponent<SceneArrivalPoint>().Configure(arrival.ArrivalId, arrival.LocationName);
                    Require(!flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId) && !flow.HasActiveSequence,
                        "Threshold committed with an ambiguous arrival.");
                }
                finally { Object.DestroyImmediate(duplicateArrival); }
                var missingRecipient = GameSaveManager.Clone(natural);
                missingRecipient.party.members.RemoveAll(value => value.characterId == "jonah");
                missingRecipient.party.activeCharacterIds.Remove("jonah");
                Require(GameSaveManager.Save(missingRecipient) && session.LoadActiveSlot(), "Could not prepare missing-recipient fixture.");
                yield return WaitForWorldInteraction();
                Require(!flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId) && !flow.HasActiveSequence &&
                    !Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared) &&
                    Object.FindFirstObjectByType<PartyRosterComponent>().FindMember("kaelo").experience ==
                    missingRecipient.party.members.Single(value => value.characterId == "kaelo").experience,
                    "Missing recipient left a partial grant or exit flag.");
                Require(GameSaveManager.Save(natural) && session.LoadActiveSlot(), "Could not restore after missing-recipient fixture.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(0f, 0f, 32f));
                var prompt = Object.FindFirstObjectByType<InteractionPromptView>();
                var message = (Text)typeof(InteractionPromptView).GetField("messageText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prompt);
                Canvas.ForceUpdateCanvases();
                Require(message.isActiveAndEnabled && message.text == "Proseguendo lascerai definitivamente le Vene." &&
                    message.cachedTextGenerator.characterCountVisible >= message.text.Length, "Threshold warning was missing or clipped before crossing.");
                Require(session.SaveNow(), "Could not save before the threshold."); natural = GameSaveManager.Load(session.ActiveSlotIndex);
                string unchangedDisk = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                yield return WalkTo(player, new Vector3(0f, 0f, 35f));
                double deadline = EditorApplication.timeSinceStartup + 6d;
                while (threshold.LastError == null) { Require(EditorApplication.timeSinceStartup < deadline, "Threshold did not report the failed write."); yield return null; }
                Require(!LoadingScreen.IsLoading && !flow.HasActiveSequence && !flow.State.IsSequenceCompleted(ChapterOneContentBuilder.VeinsExitSequenceId) &&
                    !Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared) &&
                    JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(natural.party) &&
                    File.ReadAllText(path) == unchangedDisk && PlayerInputReader.CanReadGameplayInput && !session.IsSavingSuspended,
                    "Failed threshold left a grant/flag/active sequence, changed disk, loaded or blocked control.");
                Canvas.ForceUpdateCanvases();
                Require(message.isActiveAndEnabled && message.text == threshold.LastError &&
                    message.cachedTextGenerator.characterCountVisible >= message.text.Length, "Exit error feedback was hidden or clipped.");
                yield return WalkTo(player, new Vector3(0f, 0f, 32f));
                Directory.Delete(temporary);
                GameSaveData pendingExit = null;
                System.Action<StorySequenceDefinition> captureCommit = value => {
                    if (value.SequenceId == ChapterOneContentBuilder.VeinsExitSequenceId) pendingExit = GameSaveManager.Load(session.ActiveSlotIndex);
                };
                flow.SequenceCompleted += captureCommit;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                deadline = EditorApplication.timeSinceStartup + 12d;
                while (pendingExit == null) { Require(EditorApplication.timeSinceStartup < deadline, "Retry crossing did not commit exit."); yield return null; }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); flow.SequenceCompleted -= captureCommit;
                RequireExitGrant(natural, pendingExit, balance);
                Require(SceneArrivalCoordinator.GetPendingArrival(pendingExit) == ChapterOneVeinsContentBuilder.ExteriorArrivalId,
                    "Durable exit lacks its safe exterior arrival.");
                yield return null;
                while (LoadingScreen.IsLoading || !GameSaveSession.IsGameplayReady ||
                    Object.FindFirstObjectByType<GameSaveSession>() == session)
                { Require(EditorApplication.timeSinceStartup < deadline + 15d, "Exterior arrival timed out."); yield return null; }
                yield return WaitForWorldInteraction();
                player = Object.FindFirstObjectByType<PlayerMotor>(); session = Object.FindFirstObjectByType<GameSaveSession>();
                flow = Object.FindFirstObjectByType<StoryFlowController>();
                Require(player.transform.position.z > 36.5f && player.transform.position.y > -0.1f && PlayerInputReader.CanReadGameplayInput,
                    "Exit restored inside the Veins, fell through the floor or kept control blocked.");
                var arrived = GameSaveManager.Load(session.ActiveSlotIndex); RequireExitGrant(natural, arrived, balance);
                Require(session.HasCommittedEffect("story.complete." + ChapterOneContentBuilder.VeinsExitSequenceId),
                    "Fixed grant has no existing commit receipt for its notification.");
                Require(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(arrived)), "Arrival was not consumed durably.");
                prompt = Object.FindFirstObjectByType<InteractionPromptView>();
                message = (Text)typeof(InteractionPromptView).GetField("messageText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prompt);
                yield return null; Canvas.ForceUpdateCanvases();
                Require((!message.isActiveAndEnabled || !message.text.Contains("Kaelo: +122 EXP")) && !NarrativeSlideshowController.IsPlaying,
                    "Recorded reward notice covered the pending panorama.");
                Require(!flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId), "Completed exit could be awarded again.");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.S));
                deadline = EditorApplication.timeSinceStartup + 1.5d;
                while (EditorApplication.timeSinceStartup < deadline) yield return null;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                Require(player.transform.position.z > 35.8f && player.transform.position.y > -0.1f, "Player returned to the closed Veins or fell off the threshold.");
                Require(session.SaveNow(), "Could not save after exterior return attempt.");
                var exterior = GameSaveManager.Load(session.ActiveSlotIndex);
                var inconsistent = GameSaveManager.Clone(natural);
                inconsistent.customData.Add(new SaveKeyValue { key = "save.commit.story.complete." + ChapterOneContentBuilder.VeinsExitSequenceId, value = "1" });
                Require(GameSaveManager.Save(inconsistent) && session.LoadActiveSlot(), "Could not load conflicting receipt fixture.");
                yield return WaitForWorldInteraction();
                Require(!flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId) && !flow.HasActiveSequence &&
                    JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(inconsistent.party),
                    "Conflicting completion state paid an existing receipt again.");
                Require(GameSaveManager.Save(exterior) && session.LoadActiveSlot(), "Could not restore after conflicting receipt fixture.");
                yield return ReloadExitSnapshot(pendingExit);
                session = Object.FindFirstObjectByType<GameSaveSession>(); player = Object.FindFirstObjectByType<PlayerMotor>();
                Require(player.transform.position.z > 36.5f && player.transform.position.y > -0.1f, "Pending exit resume used interior coordinates.");
                RequireExitGrant(natural, GameSaveManager.Load(session.ActiveSlotIndex), balance);
                // Diagnostic fixture only: different levels, Jonah KO and inactive. No modifier or revival.
                var unequal = GameSaveManager.Clone(natural); unequal.party.members.Single(value => value.characterId == "kaelo").level = 2;
                unequal.party.members.Single(value => value.characterId == "kaelo").experience = 0;
                var jonah = unequal.party.members.Single(value => value.characterId == "jonah"); jonah.level = 7; jonah.experience = 10; jonah.currentHealth = 0;
                unequal.party.activeCharacterIds.Remove("jonah");
                yield return ReloadExitSnapshot(unequal);
                session = Object.FindFirstObjectByType<GameSaveSession>(); flow = Object.FindFirstObjectByType<StoryFlowController>();
                Require(flow.TryBeginImmediateSequence(ChapterOneContentBuilder.VeinsExitSequenceId), "Fixed-recipient diagnostic grant failed.");
                RequireExitGrant(unequal, GameSaveManager.Load(session.ActiveSlotIndex), balance);
                yield return null;
                deadline = EditorApplication.timeSinceStartup + 20d;
                while (LoadingScreen.IsLoading || !GameSaveSession.IsGameplayReady ||
                    Object.FindFirstObjectByType<GameSaveSession>() == session)
                { Require(EditorApplication.timeSinceStartup < deadline, "Different-level grant arrival timed out."); yield return null; }
                yield return ReloadExitSnapshot(arrived);
                session = Object.FindFirstObjectByType<GameSaveSession>(); Require(session.SaveNow(), "Could not finish with natural exterior arrival result.");
                RequireExitGrant(natural, GameSaveManager.Load(session.ActiveSlotIndex), balance);
                Debug.Log("C1 external threshold passed: natural New Game through mandatory encounters and Dam, distinct readable warning, all mandatory prerequisites, real trigger crossing, I/O rollback/free return/retry, fixed 122 each/no heal or loot, safe committed/pending arrival reload, no replay grant or return inside, unequal-level/inactive/KO recipients; logo/home remain pending.");
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SuspendPresentation;
                foreach (var presentation in Object.FindObjectsByType<WorldStoryPresentation>(FindObjectsSortMode.None))
                    presentation.enabled = true;
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) { InputSystem.RemoveDevice(testKeyboard); testKeyboard = null; }
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            }
        }

        private static IEnumerator ReadEliteConfirmation(int choice, bool abort = false)
        {
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            Require(dialogue.ActiveDialogue?.ConversationId == "gf01_maintenance_elite_confirmation", "Missing repeated elite confirmation.");
            if (!dialogue.IsCurrentLineComplete) Submit(dialogue.View.AdvanceButton, false);
            yield return new WaitForSecondsRealtime(Mathf.Max(.15f, dialogue.CurrentNode.minimumAdvanceDelay));
            VerifyDialogueLayout(dialogue.View);
            Require(dialogue.View.LineText.text.Contains("non potrai usare Fuga"), "No warning before elite engagement.");
            Submit(dialogue.View.AdvanceButton, true); yield return null;
            Require(dialogue.IsWaitingForChoice && dialogue.VisibleChoiceCount == 2, "Elite confirmation is not an explicit two-way choice.");
            Submit(dialogue.View.Choices[choice].Button, choice == 0); yield return null;
            Require(dialogue.CurrentNode?.nodeId == (choice == 0 ? "accept_line" : "decline_line"), "Accept and decline lines were mixed.");
            if (abort) { dialogue.AbortDialogue(); yield return null; yield break; }
            yield return ReadCurrentDialogue("gf01_maintenance_elite_confirmation", 1, 0);
        }

        private static IEnumerator WaitForEliteBattle(CombatController combat)
        {
            double deadline = EditorApplication.timeSinceStartup + 8d;
            while (!CombatController.IsCombatActive || combat.View.presentationPlayer.IsOpening)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Confirmed elite attempt did not start."); yield return null;
            }
        }

        private static IEnumerator VerifyMaintenanceElitePath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>(); var interaction = player.GetComponent<PlayerInteraction>();
            var actor = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(value => value.WorldEncounterId == ChapterOneVeinsContentBuilder.MaintenanceEliteId);
            var combat = Object.FindFirstObjectByType<CombatController>(); var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>(); var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var settingsBefore = GameSettingsStore.Load(); var settings = settingsBefore.Clone();
            settings.autoAdvanceDialogues = false; settings.combatHints = false; GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior; var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            string recoveryTemporary = GameSaveManager.GetCheckpointSlotPath(session.ActiveSlotIndex) + ".tmp";
            try
            {
                Require(world.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId) && !actor.IsDefeated &&
                    !dialogue.SaveState.HasCompleted("gf01_maintenance_elite_approach"), "Main path discovered/completed the optional elite.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(0f, 0f, 23f));
                yield return WalkTo(player, new Vector3(0f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 12.25f));
                yield return WalkTo(player, new Vector3(4.4f, 0f, 12.25f));
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                double deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline && player.transform.position.z < 13.5f, "Niche observation missing or bypassed."); yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_maintenance_elite_approach", 2, 0);
                Require(!CombatController.IsCombatActive && !actor.IsEngaged, "Observation auto-engaged the custodian.");
                yield return WaitForWorldInteraction(); yield return WalkTo(player, new Vector3(5.3f, 0f, 13.4f));
                Require(session.SaveNow(), "Could not save optional preparation.");
                var before = GameSaveManager.Load(session.ActiveSlotIndex);
                InteractWith(interaction, actor); yield return ReadEliteConfirmation(1); yield return WaitForWorldInteraction();
                Require(!CombatController.IsCombatActive && !actor.IsDefeated && inventory.Bronze == before.bronze &&
                    JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(before.party), "Decline changed preparation or started combat.");
                InteractWith(interaction, actor); yield return ReadEliteConfirmation(0, abort: true);
                Require(session.LoadActiveSlot(), "Could not reload aborted acceptance."); yield return WaitForWorldInteraction();
                Require(!CombatController.IsCombatActive, "Aborted selection auto-started on load.");
                Directory.CreateDirectory(recoveryTemporary);
                InteractWith(interaction, actor); yield return ReadEliteConfirmation(0);
                yield return null;
                Require(!CombatController.IsCombatActive && !actor.IsEngaged, "Failed recovery checkpoint allowed elite combat.");
                Directory.Delete(recoveryTemporary);
                Require(session.LoadActiveSlot(), "Could not reload old accepted choice."); yield return WaitForWorldInteraction();
                Require(!CombatController.IsCombatActive && actor.CanBeginEncounter, "Old accepted choice was treated as permission after load.");
                InteractWith(interaction, actor); yield return ReadEliteConfirmation(0); yield return WaitForEliteBattle(combat);
                var preparation = GameSaveManager.Load(session.ActiveSlotIndex);
                var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
                Require(checkpoint.LastActivationPersisted && checkpoint.TryGetRecoverySnapshot(out var recovery) &&
                    JsonUtility.ToJson(recovery.party) == JsonUtility.ToJson(preparation.party) &&
                    Mathf.Abs(recovery.player.position.ToVector3().z - 12.8f) < 0.1f, "Elite checkpoint changed current HP/preparations or safe return.");
                var expectedExperience = combat.Session.Party.ToDictionary(value => value.DefinitionId,
                    value => combat.Session.CalculateExperienceReward(preparation.party.members.Single(member => member.characterId == value.DefinitionId).level));
                deadline = EditorApplication.timeSinceStartup + 180d;
                int rounds = 0; bool sawWarning = false, failedVictory = false;
                Dictionary<string, int> health = null;
                while (CombatController.IsCombatActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline && combat.Session.Outcome != CombatOutcome.Defeat, "Natural elite fight failed/timed out: " + combat.CurrentSelectionMode);
                    if (combat.CurrentSelectionMode == "Commands")
                    {
                        var charges = combat.Session.PreparedCharges;
                        if (charges.Count > 0)
                        {
                            Require(charges.Single().TargetRuntimeIds.Count == 2 && combat.View.logText.text.Contains("colpirà l'intero gruppo"), "Area warning/log missing with optional hints disabled.");
                            foreach (var member in combat.Session.Party)
                            {
                                var card = combat.View.GetComponentsInChildren<CombatantCardView>().Single(value => value.RuntimeId == member.RuntimeId);
                                var label = (Text)typeof(CombatantCardView).GetField("intentText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card);
                                Canvas.ForceUpdateCanvases();
                                Require(string.IsNullOrEmpty(label.text), "Party HUD leaks a future enemy action.");
                            }
                            sawWarning = true;
                        }
                        if (!Directory.Exists(temporary)) Directory.CreateDirectory(temporary);
                        var current = combat.Session.GetNextUnplannedPartyCombatant();
                        var heal = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>().FirstOrDefault(value => (value.Title == "Cura" || value.Title == "Heal") && value.Button.interactable);
                        Submit((charges.Count > 0 ? FindCombatOption(combat, "Difendi") : current.CurrentHealth < current.MaximumHealth / 2 && heal != null ? heal : FindCombatOption(combat, "Attacca")).Button, rounds % 2 == 0);
                    }
                    else if (combat.CurrentSelectionMode == "Targets")
                    {
                        var options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>().Where(value => value.gameObject.activeInHierarchy && value.Button.interactable).ToArray();
                        var current = combat.Session.GetNextUnplannedPartyCombatant();
                        Submit((options.FirstOrDefault(value => value.Title == current.DisplayName) ?? options.First()).Button, rounds % 2 != 0);
                    }
                    else if (combat.CurrentSelectionMode == "Resolving")
                    {
                        rounds = combat.Session.RoundNumber;
                        Require(!combat.View.timelineRoot.activeInHierarchy && !combat.View.confirmButton.gameObject.activeInHierarchy,
                            "Elite showed removed preview controls.");
                    }
                    else if (combat.CurrentSelectionMode == "Result" && combat.LastOutcomeResult?.CommitSucceeded != true)
                    {
                        Require(!actor.IsDefeated && inventory.Bronze == preparation.bronze && !inventory.HasItem("white_fragment"), "Failed elite victory leaked completion/rewards.");
                        health = combat.Session.Party.ToDictionary(value => value.DefinitionId, value => value.IsDefeated ? 1 : value.CurrentHealth);
                        Directory.Delete(temporary); Submit(combat.View.resultContinueButton, true); failedVictory = true;
                    }
                    yield return null;
                }
                Require(sawWarning && failedVictory && actor.IsDefeated && inventory.Bronze == preparation.bronze + 36 && inventory.GetQuantity("white_fragment") == 1 &&
                    combat.LastOutcomeResult.Members.All(value => value.Experience == expectedExperience[value.CharacterId]) &&
                    party.Members.All(value => value.currentHealth == health[value.characterId] && string.IsNullOrEmpty(value.equippedTalismanId)), "Elite canonical once-only rewards/HP/equipment are incorrect.");
                while (!DialogueController.IsDialogueActive) { Require(EditorApplication.timeSinceStartup < deadline, "Elite aftermath never opened."); yield return null; }
                dialogue.AbortDialogue(); Require(session.LoadActiveSlot(), "Could not reload interrupted elite aftermath.");
                deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive) { Require(EditorApplication.timeSinceStartup < deadline, "Interrupted aftermath did not resume in the niche."); yield return null; }
                yield return ReadCurrentDialogue("gf01_maintenance_elite_victory", 1, 1); yield return WaitForWorldInteraction();
                Require(!actor.CanBeginEncounter && !Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.VeinsCleared), "Optional victory respawned or cleared the dungeon.");
                Require(session.SaveNow(), "Could not save complete optional branch."); var victory = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(session.LoadActiveSlot() && inventory.GetQuantity("white_fragment") == 1 && inventory.Bronze == victory.bronze, "Load duplicated the optional reward.");
                yield return WaitForWorldInteraction(); yield return WalkTo(player, new Vector3(4.4f, 0f, 12.25f));
                yield return WalkTo(player, new Vector3(0f, 0f, 12.25f));
                // Forced outcome only for the separate unique-item/overflow persistence fixture.
                deadline = EditorApplication.timeSinceStartup + 60d;
                Require(GameSaveManager.Save(preparation) && session.LoadActiveSlot() && inventory.TryAddItem("white_fragment", 1, out int accepted, out _) &&
                    accepted == 1 && session.SaveNow(), "Could not set up the capped Talisman fixture.");
                yield return WaitForWorldInteraction(); Require(actor.TryBeginEncounter(), "Could not engage overflow fixture.");
                yield return ReadEliteConfirmation(0); yield return WaitForEliteBattle(combat);
                typeof(GameSaveCommitPlayModeChecks).GetMethod("SetOutcome", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { combat.Session, CombatOutcome.Victory });
                typeof(GameSaveCommitPlayModeChecks).GetMethod("ShowResult", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { combat });
                Require(combat.LastOutcomeResult.CommitSucceeded && inventory.GetQuantity("white_fragment") == 1 &&
                    inventory.PendingRewards.Single(value => value.itemId == "white_fragment").quantity == 1, "Capped Talisman duplicated or lost the persistent entitlement.");
                combat.ContinueAfterResultImmediate();
                while (!DialogueController.IsDialogueActive) { Require(EditorApplication.timeSinceStartup < deadline, "Overflow aftermath timed out."); yield return null; }
                yield return ReadCurrentDialogue("gf01_maintenance_elite_victory", 1, 1);
                Require(session.LoadActiveSlot() && inventory.PendingRewards.Single(value => value.itemId == "white_fragment").quantity == 1 && !actor.CanBeginEncounter,
                    "Load lost pending Talisman or respawned the elite.");
                yield return WaitForWorldInteraction(); Require(inventory.RemoveItem("white_fragment", 1) && session.SaveNow(), "Could not free space for the pending reward.");
                string pendingBefore = File.ReadAllText(path); Directory.CreateDirectory(temporary);
                Require(!inventory.DeliverPendingRewards() && inventory.GetQuantity("white_fragment") == 0 &&
                    inventory.PendingRewards.Single(value => value.itemId == "white_fragment").quantity == 1 && File.ReadAllText(path) == pendingBefore,
                    "Failed pending delivery lost entitlement or published partial inventory.");
                Directory.Delete(temporary);
                Require(inventory.DeliverPendingRewards() && inventory.GetQuantity("white_fragment") == 1 && inventory.PendingRewards.Count == 0 &&
                    session.LoadActiveSlot() && inventory.GetQuantity("white_fragment") == 1 && !inventory.DeliverPendingRewards(), "Pending reward did not deliver/save exactly once.");
                Require(GameSaveManager.Save(victory) && session.LoadActiveSlot(), "Could not restore natural victory after overflow fixture.");
                yield return VerifyPatrolDefeatRetry(session, actor, combat, preparation, victory, confirmElite: true);
                Debug.Log("C1 optional maintenance elite passed: natural route after Dam, observation/decline/abort/load, checkpoint failure/repeated explicit confirmation, real 2v1 commands and party charge signals, atomic outcome retry, 90 base EXP/36 Bronze/white fragment/retained HP/no autoequip/no respawn, interrupted aftermath and real defeat/Game Over/checkpoint retry.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (Directory.Exists(recoveryTemporary)) Directory.Delete(recoveryTemporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard); testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground; InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(settingsBefore);
            }
        }

        private static IEnumerator VerifyDamPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var flow = Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
            var command = Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None)
                .Single(value => value.InteractionId == ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant());
            var presentation = Object.FindObjectsByType<WorldMechanismPresentation>(FindObjectsSortMode.None)
                .Single(value => value.name == "Diga delle Bocche");
            var barrier = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Single(value => value.name == "Final Dam").GetComponent<Collider>();
            var previousSettings = GameSettingsStore.Load(); var settings = previousSettings.Clone();
            settings.autoAdvanceDialogues = false; settings.reduceMotion = false; GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return WaitForWorldInteraction();
                Require(!command.IsCompleted && barrier.enabled, "Dam opened before deliberate command.");
                double deadline = EditorApplication.timeSinceStartup + 20d;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                while (!DialogueController.IsDialogueActive)
                {
                    Require(player.transform.position.z < 29.6f && EditorApplication.timeSinceStartup < deadline,
                        "Dam approach missing or bypassed."); yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_dam_approach", 3, 0);
                yield return WaitForWorldInteraction();
                Require(!command.IsCompleted && barrier.enabled, "Approach dialogue opened the Dam.");
                yield return WalkTo(player, new Vector3(0f, 0f, 28.6f));
                Require(session.SaveNow(), "Could not save closed Dam approach.");
                var closed = GameSaveManager.Load(session.ActiveSlotIndex);
                string before = File.ReadAllText(path); Vector3 position = player.transform.position;
                Directory.CreateDirectory(temporary); InteractWith(interaction, command);
                Require(command.IsCompleted && presentation.IsAnimating && !PlayerInputReader.CanReadGameplayInput &&
                    session.IsSavingSuspended && !session.SaveNow() && barrier.enabled && File.ReadAllText(path) == before,
                    "Automatic opening did not block control/partial saves.");
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                deadline = EditorApplication.timeSinceStartup + 10d;
                while (presentation.IsAnimating || command.LastCommitError == null)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Dam opening/error feedback timed out."); yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                Require(command.IsCompleted && !barrier.enabled && !session.IsSavingSuspended && PlayerInputReader.CanReadGameplayInput &&
                    Vector3.Distance(position, player.transform.position) < 0.1f && File.ReadAllText(path) == before &&
                    command.LastCommitError.Contains("Le Bocche sono aperte") && !DialogueController.IsDialogueActive,
                    "Save error rolled back the Dam, changed disk, moved player, or trapped control.");
                var prompt = Object.FindFirstObjectByType<InteractionPromptView>();
                var message = (Text)typeof(InteractionPromptView).GetField("messageText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prompt);
                Canvas.ForceUpdateCanvases();
                Require(message.isActiveAndEnabled && message.text == command.LastCommitError &&
                    message.cachedTextGenerator.characterCountVisible >= message.text.Length, "Dam autosave warning is hidden or clipped.");
                Directory.Delete(temporary);
                Require(session.SaveNow(), "Manual save did not retry retained opening.");
                Require(session.LoadActiveSlot() && command.IsCompleted && !presentation.IsAnimating && !barrier.enabled &&
                    !session.IsSavingSuspended && !GameplayTimeCoordinator.IsPaused, "Open Dam did not snap safely on restore.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, command);
                deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Pending Dam reaction did not resume after retry."); yield return null;
                }
                yield return ReadCurrentDialogue("gf01_dam_opened", 2, 0);
                yield return WaitForWorldInteraction();
                var opened = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(JsonUtility.ToJson(opened.party) == JsonUtility.ToJson(closed.party) && opened.bronze == closed.bronze &&
                    JsonUtility.ToJson(new InventoryComparison { items = opened.inventory }) == JsonUtility.ToJson(new InventoryComparison { items = closed.inventory }) &&
                    !progress.HasFlag(GameProgressFlags.VeinsCleared) && !progress.HasFlag(GameProgressFlags.LogoShown) &&
                    !flow.IsSequenceCompleted(ChapterOneContentBuilder.VeinsExitSequenceId) && opened.sceneName == "Chapter01_Veins",
                    "Opening healed, rewarded, granted exit/logo, or left the room.");
                var quest = opened.quests.Single(value => value.questId == "gf01_escape_from_atlantis");
                Require(quest.objectives.Single(value => value.objectiveId == "gf01_open_bocche").currentAmount == 1 &&
                    quest.objectives.Single(value => value.objectiveId == "gf01_leave_veins").currentAmount == 0,
                    "Dam objective was missing, duplicated, or confused with exit.");
                yield return WalkTo(player, new Vector3(0f, 0f, 31.2f));
                yield return WalkTo(player, new Vector3(0f, 0f, 23f));
                yield return WalkTo(player, new Vector3(0f, 0f, 28.6f));
                InteractWith(interaction, command);
                yield return null; yield return null;
                Require(!presentation.IsAnimating && !DialogueController.IsDialogueActive, "Return replayed the opening/finished dialogue.");
                Require(session.SaveNow(), "Could not persist Dam return."); opened = GameSaveManager.Load(session.ActiveSlotIndex);

                // Separate corrupt/partial state fixtures: no retroactive solving or fake prerequisite completion.
                string[] missingKeys = {
                    "world.exploration.interaction." + ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant(),
                    "world.exploration.interaction." + ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant(),
                    "world.puzzle.solved." + ChapterOneVeinsContentBuilder.NodeId,
                    "world.exploration.encounter." + ChapterOneVeinsContentBuilder.OutletGuardId };
                string[] names = { "Primo Battito", "Galleria", "Nodo", "Presidio" };
                for (int i = 0; i < missingKeys.Length; i++)
                {
                    var fixture = GameSaveManager.Clone(closed); fixture.customData.RemoveAll(value => value.key == missingKeys[i]);
                    Require(GameSaveManager.Save(fixture) && session.LoadActiveSlot(), "Could not load missing Dam prerequisite fixture.");
                    yield return WaitForWorldInteraction();
                    Require(command.CanInteract(player.gameObject) && command.Interact(player.gameObject).Contains(names[i]) &&
                        !command.IsCompleted && !presentation.IsAnimating && barrier.enabled && !session.IsSavingSuspended,
                        "Missing prerequisite was silently disabled, fabricated, or trapped the command: " + names[i]);
                    if (i == 3)
                    {
                        yield return WalkTo(player, new Vector3(0f, 0f, 26.1f));
                        Require(!world.IsEncounterDefeated(ChapterOneVeinsContentBuilder.OutletGuardId),
                            "Safe return from an incoherent room invented the guard's defeat.");
                        yield return HoldForwardAgainstGate(player, 26.5f);
                    }
                }
                var partial = GameSaveManager.Clone(closed);
                partial.customData.Add(new SaveKeyValue { key = "world.puzzle.sequence." + ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant(), value = "4" });
                partial.customData.Add(new SaveKeyValue { key = "world.puzzle.mechanism", value = ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant() + "|support|1" });
                Require(GameSaveManager.Save(partial) && session.LoadActiveSlot() && !command.IsCompleted && barrier.enabled,
                    "Legacy partial preparations opened the Dam.");
                yield return WaitForWorldInteraction();
                InteractWith(interaction, command); Require(presentation.IsAnimating && session.IsSavingSuspended, "Interruption fixture did not start animation.");
                // Restore previous coherent disk snapshot during an interrupted movement, not half-open transforms.
                Require(session.LoadActiveSlot() && !command.IsCompleted && !presentation.IsAnimating && barrier.enabled &&
                    !session.IsSavingSuspended && !GameplayTimeCoordinator.IsPaused, "Interrupted restore leaked pause/save blockers or half-open geometry.");
                yield return null; yield return null;
                Require(!DialogueController.IsDialogueActive, "Interrupted closed restore started the completed reaction.");
                Require(GameSaveManager.Save(opened) && session.LoadActiveSlot() && command.IsCompleted && !barrier.enabled,
                    "Could not restore natural open Dam result after diagnostics.");
                Require(GameSaveManager.Save(closed) && session.LoadActiveSlot(), "Could not prepare interrupted-component fixture.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, command);
                presentation.enabled = false;
                Require(!presentation.IsAnimating && !barrier.enabled && !session.IsSavingSuspended && !GameplayTimeCoordinator.IsPaused,
                    "Disabled presentation left half collision or pause/save blockers.");
                presentation.enabled = true;
                yield return null; yield return null;
                if (DialogueController.IsDialogueActive) dialogue.AbortDialogue();
                settings.reduceMotion = true; GameSettingsStore.Save(settings);
                Require(GameSaveManager.Save(closed) && session.LoadActiveSlot(), "Could not load reduced-motion Dam fixture.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, command);
                Require(command.IsCompleted && !presentation.IsAnimating && !barrier.enabled && !session.IsSavingSuspended,
                    "Reduced motion left the Dam blocked or partially open.");
                deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive) { Require(EditorApplication.timeSinceStartup < deadline, "Reduced-motion reaction missing."); yield return null; }
                dialogue.AbortDialogue();
                Require(GameSaveManager.Save(opened) && session.LoadActiveSlot(), "Could not finish with the natural Dam result.");
                Debug.Log("C1 Dam passed: natural New Game through Presidio, deliberate command, automatic staged movement/input/save blocking, retained opening on I/O error and unchanged disk, readable warning/manual retry/load, approved reaction, traversable room and free return, separate quest/exit/logo/no rewards; missing/partial/reduced-motion/interrupted restore fixtures.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard); testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground; InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        [Serializable]
        private sealed class InventoryComparison { public List<InventoryItemSaveData> items; }

        private static IEnumerator VerifyOutletGuardPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var actor = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None)
                .Single(value => value.WorldEncounterId == ChapterOneVeinsContentBuilder.OutletGuardId);
            var combat = Object.FindFirstObjectByType<CombatController>();
            var previousSettings = GameSettingsStore.Load(); var settings = previousSettings.Clone();
            settings.autoAdvanceDialogues = false; settings.combatHints = false; GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return WaitForWorldInteraction();
                Require(!world.IsEncounterDefeated(ChapterOneVeinsContentBuilder.OutletGuardId), "Outlet guard was already defeated by an earlier puzzle.");
                yield return WalkTo(player, new Vector3(0f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 23.5f));
                Require(!CombatController.IsCombatActive && !DialogueController.IsDialogueActive && actor.CanBeginEncounter,
                    "No safe preparation space before visible constructs.");
                Require(session.SaveNow(), "Could not save real outlet preparations.");
                var prepared = GameSaveManager.Load(session.ActiveSlotIndex);
                double deadline = EditorApplication.timeSinceStartup + 240d;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                while (!DialogueController.IsDialogueActive)
                {
                    Require(player.transform.position.z < 25.2f && EditorApplication.timeSinceStartup < deadline, "Outlet contact bypassed or inaccessible."); yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_outlet_guard_approach", 3, 0);
                while (!CombatController.IsCombatActive || combat.View.presentationPlayer.IsOpening)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Outlet battle did not start."); yield return null;
                }
                var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
                Require(checkpoint.LastActivationPersisted && checkpoint.TryGetRecoverySnapshot(out var recovery) &&
                    JsonUtility.ToJson(recovery.party) == JsonUtility.ToJson(prepared.party) && Mathf.Abs(recovery.player.position.ToVector3().z - 23.5f) < 0.1f,
                    "Outlet checkpoint altered real preparations.");
                var prebattle = GameSaveManager.Load(session.ActiveSlotIndex);
                var expectedExperience = combat.Session.Party.ToDictionary(value => value.DefinitionId,
                    value => combat.Session.CalculateExperienceReward(prepared.party.members.Single(member => member.characterId == value.DefinitionId).level));
                var regulator = combat.Session.Enemies.Single(value => value.EnemyDefinition.AiProfile == EnemyAiProfile.OutletRegulator);
                var regulatorCard = combat.View.GetComponentsInChildren<CombatantCardView>().Single(value => value.RuntimeId == regulator.RuntimeId);
                var planned = (Text)typeof(CombatantCardView).GetField("intentText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(regulatorCard);
                Require(string.IsNullOrEmpty(planned.text), "Unexecuted support/category/target leaked into the HUD: " + planned.text);
                int rounds = 0; bool sawWarning = false, sawProtection = false, failedVictory = false;
                Dictionary<string, int> expectedHealth = null;
                while (CombatController.IsCombatActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Outlet battle timed out: " + combat.CurrentSelectionMode);
                    Require(combat.Session.Outcome != CombatOutcome.Defeat, "Natural outlet commands defeated the party.");
                    if (combat.CurrentSelectionMode == "Commands")
                    {
                        foreach (var charge in combat.Session.PreparedCharges)
                        {
                            var card = combat.View.GetComponentsInChildren<CombatantCardView>().Single(value => value.RuntimeId == charge.TargetRuntimeId);
                            var label = (Text)typeof(CombatantCardView).GetField("intentText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card);
                            Canvas.ForceUpdateCanvases();
                            Require(charge.TargetRuntimeId == combat.Session.Party.Single(value => value.DefinitionId == "jonah").RuntimeId &&
                                string.IsNullOrEmpty(label.text), "A future target leaked into the party HUD."); sawWarning = true;
                        }
                        sawProtection |= combat.Session.Enemies.Any(value => value.HasStatus("protected"));
                        if (rounds == 1)
                            Require(combat.View.logText.text.Contains("Scarica preparata su Jonah") &&
                                combat.View.logText.text.Contains("Il KO del Regolatore non rimuove la protezione"),
                                "Approved actual charge/protection messages are missing with optional hints disabled.");
                        if (!Directory.Exists(temporary)) Directory.CreateDirectory(temporary);
                        var current = combat.Session.GetNextUnplannedPartyCombatant();
                        var heal = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                            .FirstOrDefault(value => (value.Title == "Cura" || value.Title == "Heal") && value.Button.interactable);
                        Submit((current != null && current.CurrentHealth < current.MaximumHealth / 2 && heal != null
                            ? heal : FindCombatOption(combat, "Attacca")).Button, rounds % 2 == 0);
                    }
                    else if (combat.CurrentSelectionMode == "Targets")
                    {
                        var options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                            .Where(value => value.gameObject.activeInHierarchy && value.Button.interactable).ToArray();
                        Submit((options.FirstOrDefault(value => value.Title.Contains("Pulsatore")) ?? options.First()).Button, rounds % 2 != 0);
                    }
                    else if (combat.CurrentSelectionMode == "Resolving")
                    {
                        rounds = combat.Session.RoundNumber;
                        Require(!combat.View.timelineRoot.activeInHierarchy && !combat.View.confirmButton.gameObject.activeInHierarchy,
                            "Outlet showed removed preview controls.");
                    }
                    else if (combat.CurrentSelectionMode == "Result" && combat.LastOutcomeResult?.CommitSucceeded != true)
                    {
                        Require(!actor.IsDefeated && inventory.Bronze == prepared.bronze, "Failed outlet outcome leaked rewards/gate.");
                        expectedHealth = combat.Session.Party.ToDictionary(value => value.DefinitionId, value => value.IsDefeated ? 1 : value.CurrentHealth);
                        Directory.Delete(temporary); Submit(combat.View.resultContinueButton, true); failedVictory = true;
                    }
                    yield return null;
                }
                int previousBandages = prepared.inventory.FirstOrDefault(value => value.itemId == "linen_bandage")?.quantity ?? 0;
                Require(sawWarning && sawProtection && failedVictory && actor.IsDefeated && inventory.Bronze == prepared.bronze + 34 &&
                    inventory.GetQuantity("linen_bandage") == previousBandages + 1 && party.Members.All(value => value.currentHealth == expectedHealth[value.characterId]) &&
                    combat.LastOutcomeResult.Members.All(value => value.Experience == expectedExperience[value.CharacterId]),
                    "Outlet warning/protection, canonical rewards, retained HP, or atomic retry failed.");
                Require(!world.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId) &&
                    !Object.FindFirstObjectByType<StoryFlowController>().CanBeginSequence(ChapterOneContentBuilder.VeinsExitSequenceId), "Outlet victory completed the Dam/exit.");
                yield return WaitForWorldInteraction(); yield return WalkTo(player, new Vector3(0f, 0f, 28f));
                Require(session.SaveNow(), "Could not save the open access to the Dam.");
                var victory = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(session.LoadActiveSlot() && !actor.CanBeginEncounter, "Outlet respawned after victory load.");
                yield return WaitForWorldInteraction();
                yield return VerifyCheckpointFleeFixture(session, actor, combat, player, prebattle, victory, 23.5f);
                yield return VerifyPatrolDefeatRetry(session, actor, combat, prebattle, victory);
                Debug.Log("C1 outlet guard passed: natural New Game route, safe preparation/contact/approved dialogue, real rounds and Scarica/Protetto without hints/Eye, manual commands, atomic victory error/retry, 100 base EXP/34 Bronze/bandage/retained HP/no respawn; separate forced-flee fixture and real defeat/Game Over/reload/retry.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard); testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground; InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator VerifyThreeCurrentsPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var story = Object.FindFirstObjectByType<StoryFlowController>();
            var root = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Single(value => value.name == "Nodo delle Tre Correnti");
            var actions = root.GetComponentsInChildren<ContextualWorldInteractable>();
            var perception = actions.Single(value => value.IsPerception);
            var command = actions.Single(value => !value.IsPerception);
            var closed = root.Find("Closed Channel").gameObject;
            var response = root.Find("Risposta della rete").gameObject;
            var outline = root.Find("Corridoio percepito").gameObject;
            var previousSettings = GameSettingsStore.Load();
            var settings = previousSettings.Clone(); settings.autoAdvanceDialogues = false;
            GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return WaitForWorldInteraction();
                var baseline = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(world.IsEncounterDefeated(ChapterOneVeinsContentBuilder.CheckpointId) && !command.IsCompleted &&
                    !command.CanInteract(player.gameObject) && !outline.activeSelf && closed.activeSelf && !response.activeSelf,
                    "Node auto-completed or allowed the collector before voluntary Perception.");
                yield return WalkTo(player, new Vector3(0f, 0f, 16.2f));
                yield return HoldForwardAgainstGate(player, 16.65f);
                yield return WalkTo(player, new Vector3(0f, 0f, 13.6f));
                yield return WalkTo(player, new Vector3(-2.7f, 0f, 12.9f));
                string before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary); InteractWith(interaction, perception);
                Require(perception.LastCommitError != null && !perception.IsCompleted && !outline.activeSelf && File.ReadAllText(path) == before,
                    "Failed Node discovery revealed the corridor or changed the save.");
                Directory.Delete(temporary); InteractWith(interaction, perception);
                Require(perception.IsCompleted && outline.activeSelf && !command.IsCompleted && closed.activeSelf,
                    "Perception opened the collector instead of revealing the corridor.");
                yield return null; dialogue.AbortDialogue();
                Require(session.LoadActiveSlot() && outline.activeSelf && !command.IsCompleted,
                    "Interrupted discovery did not restore its readable result.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, perception);
                yield return ReadCurrentDialogue(ChapterOneVeinsContentBuilder.NodeDiscoveryId, 2, 1);
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 17.8f));
                Require(command.CanInteract(player.gameObject) && closed.activeSelf, "Service corridor did not reach the ordinary collector command.");
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary); InteractWith(interaction, command);
                Require(command.LastCommitError != null && !command.IsCompleted && closed.activeSelf && !response.activeSelf && File.ReadAllText(path) == before,
                    "Failed collector commit published the network response or opened the channel.");
                Directory.Delete(temporary); InteractWith(interaction, command);
                Require(command.IsCompleted && !closed.activeSelf && response.activeSelf,
                    "Collector retry did not persist the fixed regulators/network response.");
                yield return null; dialogue.AbortDialogue();
                Require(session.LoadActiveSlot() && command.IsCompleted && !closed.activeSelf && response.activeSelf,
                    "Interrupted collector presentation lost the safe completed layout.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, command);
                yield return ReadCurrentDialogue("gf01_three_currents_restored", 4, 0);
                yield return WaitForWorldInteraction();
                InteractWith(interaction, command);
                Require(!DialogueController.IsDialogueActive && !story.CanBeginSequence(ChapterOneContentBuilder.VeinsExitSequenceId),
                    "Return replayed the completed response or bypassed the Dam/exit.");
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 20.1f));
                Require(!world.IsEncounterDefeated(ChapterOneVeinsContentBuilder.OutletGuardId),
                    "Node incorrectly completed the downstream guard.");
                yield return WalkTo(player, new Vector3(0f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 19.4f));
                yield return WalkTo(player, new Vector3(-5.4f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 13.4f));
                yield return WalkTo(player, new Vector3(0f, 0f, 8.6f));
                Require(session.SaveNow(), "Could not save the return from the Node.");
                var completed = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(JsonUtility.ToJson(completed.party) == JsonUtility.ToJson(baseline.party) && completed.bronze == baseline.bronze &&
                    completed.inventory.Select(value => value.itemId + ":" + value.quantity).SequenceEqual(baseline.inventory.Select(value => value.itemId + ":" + value.quantity)) &&
                    completed.customData.Any(value => value.key == "world.puzzle.solved." + ChapterOneVeinsContentBuilder.NodeId && value.value == "1") &&
                    !world.IsInteractionCompleted(ChapterOneVeinsContentBuilder.NodeId) && !world.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DamId),
                    "Node granted HP/EXP/Bronze/items, duplicated its completion, or opened the Dam.");

                // Isolated historical snapshots, not part of the natural New Game route above.
                var legacy = GameSaveManager.Clone(baseline);
                legacy.customData.Add(new SaveKeyValue { key = "world.puzzle.solved." + ChapterOneVeinsContentBuilder.NodeId, value = "1" });
                legacy.customData.Add(new SaveKeyValue { key = "world.puzzle.solved.unrelated_puzzle", value = "1" });
                Require(GameSaveManager.Save(legacy) && session.LoadActiveSlot() && command.IsCompleted && outline.activeSelf && !closed.activeSelf && response.activeSelf &&
                    !perception.IsCompleted && !perception.CanInteract(player.gameObject), "Completed legacy Node required retroactive Perception or remained blocked.");
                var partial = GameSaveManager.Clone(baseline);
                foreach (string mechanism in new[] { "western_current|1", "central_current|2", "eastern_current|1" })
                    partial.customData.Add(new SaveKeyValue { key = "world.puzzle.mechanism", value = ChapterOneVeinsContentBuilder.NodeId + "|" + mechanism });
                partial.customData.Add(new SaveKeyValue { key = "world.puzzle.attempts." + ChapterOneVeinsContentBuilder.NodeId, value = "10" });
                partial.customData.Add(new SaveKeyValue { key = "world.puzzle.sequence." + ChapterOneVeinsContentBuilder.NodeId, value = "3" });
                Require(GameSaveManager.Save(partial) && session.LoadActiveSlot() && !command.IsCompleted && closed.activeSelf && !outline.activeSelf &&
                    !command.CanInteract(player.gameObject) && perception.CanInteract(player.gameObject),
                    "Partial numeric legacy solution completed the Node or blocked its fresh discovery.");
                Require(GameSaveManager.Save(completed) && session.LoadActiveSlot() && command.IsCompleted && outline.activeSelf && !closed.activeSelf,
                    "Could not restore the natural Node result after legacy diagnostics.");
                Debug.Log("C1 Node passed: natural motor/collisions and blocked walkway, voluntary Perception and service corridor, failed writes/retry/interrupted presentations/reload, fixed network response, free return, no rewards or Dam/exit bypass; separate completed/partial legacy fixtures.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard); testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator VerifyReturnAndCheckpointPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var shortcut = Object.FindObjectsByType<WorldShortcutInteractable>(FindObjectsSortMode.None)
                .Single(value => value.ShortcutId == ChapterOneVeinsContentBuilder.ReturnShortcutId);
            var actor = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None)
                .Single(value => value.WorldEncounterId == ChapterOneVeinsContentBuilder.CheckpointId);
            var combat = Object.FindFirstObjectByType<CombatController>();
            var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
            var previousSettings = GameSettingsStore.Load();
            var settings = previousSettings.Clone(); settings.autoAdvanceDialogues = false; settings.combatHints = false;
            GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return WaitForWorldInteraction();
                var beforeShortcut = session.CaptureCurrentStateSnapshot();
                Require(!shortcut.IsUnlocked && world.IsInteractionCompleted(ChapterOneVeinsContentBuilder.GalleryId), "Natural gallery result is not ready for the shortcut/checkpoint.");
                // Explore the initial dead end: it must not give access to the inner command.
                yield return WalkTo(player, new Vector3(5.8f, 0f, 0f));
                yield return WalkTo(player, new Vector3(9f, 0f, 0f));
                yield return WalkTo(player, new Vector3(9f, 0f, 4.1f));
                Require(!shortcut.CanInteract(player.gameObject), "Winch is operable from its initial side.");
                yield return HoldForwardAgainstGate(player, 4.7f);
                yield return WalkTo(player, new Vector3(9f, 0f, 0f));
                yield return WalkTo(player, new Vector3(5.8f, 0f, 0f));
                yield return WalkTo(player, new Vector3(3f, 0f, 7.3f));
                yield return WalkTo(player, new Vector3(3f, 0f, 9.5f));
                Require(!shortcut.IsUnlocked && !DialogueController.IsDialogueActive && actor.CanBeginEncounter,
                    "Optional shortcut became mandatory or opened automatically.");
                // Reach the inner niche through the Gallery, not through the closed return gate.
                yield return WalkTo(player, new Vector3(5.8f, 0f, 8.2f));
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.D));
                double deadline = EditorApplication.timeSinceStartup + 10d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Return niche approach was not reachable.");
                    yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_return_gear_approach", 2, 0);
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(9f, 0f, 7.8f));
                string before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary); InteractWith(interaction, shortcut);
                Require(shortcut.LastCommitError != null && !shortcut.IsUnlocked && File.ReadAllText(path) == before,
                    "Failed shortcut write opened its gate or modified the primary save.");
                Directory.Delete(temporary); InteractWith(interaction, shortcut);
                Require(shortcut.IsUnlocked, "Voluntary winch did not open the return gate.");
                yield return null; dialogue.AbortDialogue();
                Require(session.LoadActiveSlot() && shortcut.IsUnlocked, "Interrupted winch presentation lost the persisted opening.");
                yield return WaitForWorldInteraction(); InteractWith(interaction, shortcut);
                yield return ReadCurrentDialogue("gf01_return_gear_opened", 2, 1);
                yield return WaitForWorldInteraction();
                InteractWith(interaction, shortcut);
                Require(!DialogueController.IsDialogueActive && JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(beforeShortcut.party) &&
                    inventory.Bronze == beforeShortcut.bronze, "Shortcut replay granted progression or healed the party.");
                yield return WalkTo(player, new Vector3(9f, 0f, 0f));
                yield return WalkTo(player, new Vector3(5.8f, 0f, 0f));
                yield return WalkTo(player, new Vector3(9f, 0f, 0f));
                yield return WalkTo(player, new Vector3(9f, 0f, 8.2f));
                yield return WalkTo(player, new Vector3(3f, 0f, 8.2f));
                // Leave enough room for a slow batch frame before the contact trigger pauses movement.
                yield return WalkTo(player, new Vector3(0f, 0f, 8.9f));
                Require(session.SaveNow(), "Could not save natural checkpoint preparations.");
                var prepared = GameSaveManager.Load(session.ActiveSlotIndex);
                // Both branches meet here; the victory gate and contact line cover the whole main corridor.
                deadline = EditorApplication.timeSinceStartup + 180d;
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                while (!DialogueController.IsDialogueActive)
                {
                    Require(player.transform.position.z < 11.2f && EditorApplication.timeSinceStartup < deadline, "Checkpoint contact was bypassed or inaccessible.");
                    yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_veins_checkpoint_approach", 3, 0);
                while (!CombatController.IsCombatActive || combat.View.presentationPlayer.IsOpening)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Checkpoint battle failed to start."); yield return null;
                }
                Require(checkpoint.LastActivationPersisted && checkpoint.TryGetRecoverySnapshot(out var recovery) &&
                    Mathf.Abs(recovery.player.position.ToVector3().z - 9.8f) < 0.1f &&
                    recovery.bronze == prepared.bronze && world.IsShortcutUnlocked(ChapterOneVeinsContentBuilder.ReturnShortcutId),
                    "Checkpoint lost current preparations or shortcut state.");
                var prebattle = GameSaveManager.Load(session.ActiveSlotIndex);
                var expectedExperience = combat.Session.Party.ToDictionary(value => value.DefinitionId,
                    value => combat.Session.CalculateExperienceReward(prepared.party.members.Single(member => member.characterId == value.DefinitionId).level));
                int rounds = 0; bool sawWarning = false; bool failedVictory = false;
                Dictionary<string, int> expectedHealth = null;
                while (CombatController.IsCombatActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Checkpoint battle timed out: " + combat.CurrentSelectionMode);
                    Require(combat.Session.Outcome != CombatOutcome.Defeat, "Natural checkpoint commands defeated the prepared party.");
                    if (combat.CurrentSelectionMode == "Commands")
                    {
                        if (combat.Session.PreparedCharges.Count > 0)
                        {
                            var charge = combat.Session.PreparedCharges.Single();
                            var card = combat.View.GetComponentsInChildren<CombatantCardView>().Single(value => value.RuntimeId == charge.TargetRuntimeId);
                            var label = (Text)typeof(CombatantCardView).GetField("intentText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card);
                            Canvas.ForceUpdateCanvases();
                            Require(string.IsNullOrEmpty(label.text), "A future enemy action leaked into the party HUD.");
                            sawWarning = true;
                        }
                        if (!Directory.Exists(temporary)) Directory.CreateDirectory(temporary);
                        Submit(FindCombatOption(combat, "Attacca").Button, rounds % 2 == 0);
                    }
                    else if (combat.CurrentSelectionMode == "Targets")
                    {
                        var options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                            .Where(value => value.gameObject.activeInHierarchy && value.Button.interactable).ToArray();
                        Submit((options.FirstOrDefault(value => value.Title.Contains("asta")) ?? options.First()).Button, rounds % 2 != 0);
                    }
                    else if (combat.CurrentSelectionMode == "Resolving")
                    {
                        rounds = combat.Session.RoundNumber;
                        Require(!combat.View.timelineRoot.activeInHierarchy && !combat.View.confirmButton.gameObject.activeInHierarchy,
                            "Checkpoint showed removed preview controls.");
                    }
                    else if (combat.CurrentSelectionMode == "Result" && combat.LastOutcomeResult?.CommitSucceeded != true)
                    {
                        Require(!actor.IsDefeated && inventory.Bronze == prepared.bronze, "Failed checkpoint victory published completion or rewards.");
                        expectedHealth = combat.Session.Party.ToDictionary(value => value.DefinitionId, value => value.IsDefeated ? 1 : value.CurrentHealth);
                        Directory.Delete(temporary); Submit(combat.View.resultContinueButton, true); failedVictory = true;
                    }
                    yield return null;
                }
                Require(sawWarning && failedVictory && actor.IsDefeated && inventory.Bronze == prepared.bronze + 26 &&
                    inventory.GetQuantity("linen_bandage") == prepared.inventory.Single(value => value.itemId == "linen_bandage").quantity + 1,
                    "Checkpoint charge warning, atomic outcome retry, or canonical rewards failed.");
                Require(party.Members.All(value => value.currentHealth == expectedHealth[value.characterId]) &&
                    combat.LastOutcomeResult.Members.All(value => value.Experience == expectedExperience[value.CharacterId]),
                    "Checkpoint silently healed or used fixed per-level EXP.");
                var victory = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(session.LoadActiveSlot() && !actor.CanBeginEncounter && shortcut.IsUnlocked,
                    "Load reset the shortcut or respawned the blockade.");
                yield return WaitForWorldInteraction(); yield return WalkTo(player, new Vector3(0f, 0f, 12.8f));
                yield return VerifyCheckpointFleeFixture(session, actor, combat, player, prebattle, victory);
                Debug.Log("C1 return/checkpoint passed: natural movement and both shortcut directions, closed-side access rejection, opening save error/retry/interruption/load; real checkpoint rounds and mandatory charge warning without hints/Eye, victory error/retry/rewards/HP/no respawn; separate flee persistence fixture.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard); testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator HoldForwardAgainstGate(PlayerMotor player, float maximumZ)
        {
            double until = EditorApplication.timeSinceStartup + 0.6d;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
            while (EditorApplication.timeSinceStartup < until) { Require(player.transform.position.z < maximumZ, "Closed return gate was physically bypassed."); yield return null; }
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
        }

        private static IEnumerator VerifyCheckpointFleeFixture(GameSaveSession session, WorldEncounterActor actor,
            CombatController combat, PlayerMotor player, GameSaveData prepared, GameSaveData victory, float safeZ = 9.8f)
        {
            var outcome = typeof(GameSaveCommitPlayModeChecks).GetMethod("SetOutcome", BindingFlags.Static | BindingFlags.NonPublic);
            var show = typeof(GameSaveCommitPlayModeChecks).GetMethod("ShowResult", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                Require(GameSaveManager.Save(prepared) && session.LoadActiveSlot(), "Could not restore pre-checkpoint fixture.");
                yield return WaitForWorldInteraction();
                Require(actor.TryBeginEncounter(), "Checkpoint flee fixture failed to start.");
                while (combat.View.presentationPlayer.IsOpening) yield return null;
                outcome.Invoke(null, new object[] { combat.Session, CombatOutcome.Escaped }); show.Invoke(null, new object[] { combat });
                combat.ContinueAfterResultImmediate();
                var escaped = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(escaped.bronze == prepared.bronze - Mathf.CeilToInt(prepared.bronze * 0.1f) && !actor.IsDefeated &&
                    Mathf.Abs(player.transform.position.z - safeZ) < 0.1f && escaped.party.members.All(member => member.experience ==
                        prepared.party.members.Single(value => value.characterId == member.characterId).experience), "Flee granted rewards or lost its safe return/cost.");
                Require(session.LoadActiveSlot() && !actor.IsDefeated, "Flee reload marked victory.");
                yield return WaitForWorldInteraction();
                Require(actor.TryBeginEncounter() && combat.Session.RoundNumber == 1 && combat.Session.PreparedCharges.Count == 0 &&
                    combat.Session.Enemies.All(enemy => enemy.Energy == 30 && enemy.CurrentHealth == enemy.MaximumHealth), "Retry inherited a prepared charge or wounded enemies.");
                while (combat.View.presentationPlayer.IsOpening) yield return null;
                outcome.Invoke(null, new object[] { combat.Session, CombatOutcome.Escaped }); show.Invoke(null, new object[] { combat }); combat.ContinueAfterResultImmediate();
            }
            finally { Require(GameSaveManager.Save(victory) && session.LoadActiveSlot(), "Could not restore natural checkpoint victory after flee fixture."); }
        }

        private static IEnumerator VerifyOutletAndGalleryPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var actions = Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None);
            ContextualWorldInteractable Find(string id) => actions.Single(value => value.InteractionId == id.ToLowerInvariant());
            var perception = Find(ChapterOneVeinsContentBuilder.BuriedDiscoveryId);
            var drain = Find(ChapterOneVeinsContentBuilder.DrainId);
            var panel = Find(ChapterOneVeinsContentBuilder.ReservePanelId);
            var command = Find(ChapterOneVeinsContentBuilder.GalleryId);
            var pickup = Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None)
                .Single(value => value.PickupId == ChapterOneVeinsContentBuilder.CorePickupId);
            var mechanism = Object.FindObjectsByType<WorldMechanismPresentation>(FindObjectsSortMode.None)
                .Single(value => value.name == "Galleria delle Pressioni");
            var gates = mechanism.GetComponentsInChildren<BoxCollider>().Where(collider => collider.name.StartsWith("Paratia ")).ToArray();
            var water = drain.transform.parent.Find("Vasca piena").gameObject;
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousSettings = GameSettingsStore.Load();
            var settings = GameSettingsStore.Load(); settings.autoAdvanceDialogues = false;
            GameSettingsStore.Save(settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            string temporary = path + ".tmp";
            var baseline = GameSaveManager.Load(session.ActiveSlotIndex);
            try
            {
                yield return WaitForWorldInteraction();
                Require(gates.Length == 2 && gates.All(gate => gate.enabled) && !pickup.CanInteract(player.gameObject),
                    "Gallery gates or protected reserve are already open.");
                // Natural continuation after the real patrol: ignore the optional basin entirely.
                yield return WalkTo(player, new Vector3(3f, 0f, -4.2f));
                yield return WalkTo(player, new Vector3(3f, 0f, -0.8f));
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                double deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Gallery approach did not present its dialogue.");
                    yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_pressure_gallery_approach", 2, 1);
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(3f, 0f, 2.3f));
                Require(command.CanInteract(player.gameObject) && !perception.IsCompleted && !drain.IsCompleted &&
                    !panel.IsCompleted && !pickup.IsCollected && gates.All(gate => gate.enabled),
                    "Gallery depends on the optional basin or approach opened gates automatically.");
                string before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, command);
                Require(command.LastCommitError != null && !command.IsCompleted && !mechanism.IsAnimating &&
                    gates.All(gate => gate.enabled) && File.ReadAllText(path) == before, "Failed gallery write opened or animated gates.");
                Directory.Delete(temporary);
                InteractWith(interaction, command);
                Require(command.IsCompleted && mechanism.IsAnimating && gates.All(gate => gate.enabled), "Saved gallery did not begin its gate sequence.");
                yield return null;
                dialogue.AbortDialogue();
                Require(session.LoadActiveSlot() && command.IsCompleted && !mechanism.IsAnimating && gates.All(gate => !gate.enabled),
                    "Reload during the gate animation failed to reconstruct both open gates immediately.");
                yield return WaitForWorldInteraction();
                InteractWith(interaction, command);
                yield return ReadCurrentDialogue("gf01_pressure_gallery_restored", 2, 1);
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(3f, 0f, 7.3f));
                yield return WalkTo(player, new Vector3(3f, 0f, 2.3f));
                InteractWith(interaction, command);
                Require(!DialogueController.IsDialogueActive && !mechanism.IsAnimating && command.IsCompleted &&
                    !world.IsPickupCollected(ChapterOneVeinsContentBuilder.CorePickupId), "Return replayed productive gallery sequence or granted a core.");
                Require(JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(baseline.party) &&
                    inventory.Bronze == baseline.bronze, "Gallery healed the party or granted EXP/Bronze.");
                var skippedOutletResult = GameSaveManager.Load(session.ActiveSlotIndex);

                // Separate saved-state fixtures cover the optional orderings, without granting world flags by hand.
                Require(GameSaveManager.Save(baseline) && session.LoadActiveSlot(), "Could not restore pre-gallery branch fixture.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -4.2f));
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -3.2f));
                Require(!perception.IsCompleted && water.activeSelf, "Basin was revealed automatically.");
                before = File.ReadAllText(path); Directory.CreateDirectory(temporary);
                InteractWith(interaction, perception);
                Require(perception.LastCommitError != null && !perception.IsCompleted && File.ReadAllText(path) == before,
                    "Failed optional Perception persisted discovery.");
                Directory.Delete(temporary);
                InteractWith(interaction, perception);
                yield return ReadCurrentDialogue("gf01_buried_reserve_discovery", 4, 0);
                Require(perception.IsCompleted && !drain.IsCompleted && !panel.CanInteract(player.gameObject) &&
                    !pickup.CanInteract(player.gameObject), "Perception drained, opened or collected the reserve.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -1.6f));
                before = File.ReadAllText(path); Directory.CreateDirectory(temporary);
                InteractWith(interaction, drain);
                Require(drain.LastCommitError != null && !drain.IsCompleted && water.activeSelf && File.ReadAllText(path) == before,
                    "Failed drain removed water or opened the protected reserve.");
                Directory.Delete(temporary);
                InteractWith(interaction, drain);
                Require(session.LoadActiveSlot() && drain.IsCompleted && !panel.IsCompleted && !pickup.IsCollected,
                    "Drain and panel/pickup are not distinct persistent events.");
                Require(!water.activeSelf && !perception.CanInteract(player.gameObject), "Drained basin state is delayed: water=" +
                    water.activeSelf + ", perception=" + perception.CanInteract(player.gameObject));
                yield return WalkTo(player, new Vector3(-4.2f, 0f, -2.2f));
                pickup.Interact(player.gameObject);
                Require(!pickup.IsCollected && !DialogueController.IsDialogueActive, "Direct pickup bypassed the closed panel.");
                before = File.ReadAllText(path); Directory.CreateDirectory(temporary);
                InteractWith(interaction, panel);
                Require(panel.LastCommitError != null && !panel.IsCompleted && !pickup.CanInteract(player.gameObject) &&
                    File.ReadAllText(path) == before, "Failed panel opening unlocked collection.");
                Directory.Delete(temporary);
                InteractWith(interaction, panel);
                yield return ReadCurrentDialogue("gf01_buried_reserve_panel", 1, 0);
                yield return WaitForWorldInteraction();
                Require(!panel.CanInteract(player.gameObject) && pickup.CanInteract(player.gameObject), "Opened panel steals the pickup interaction.");
                InteractWith(interaction, pickup);
                yield return ReadCurrentDialogue("gf01_buried_reserve_contents", 0, 1);
                yield return WaitForWorldInteraction();
                var beforeCore = GameSaveManager.Load(session.ActiveSlotIndex);
                inventory.AddItem("vein_core", inventory.FindDefinition("vein_core").MaximumQuantity);
                Require(session.SaveNow(), "Could not persist the full-bag fixture.");
                Require(pickup.Interact(player.gameObject).Contains("resta nella riserva") && !pickup.IsCollected,
                    "Full bag lost the core or omitted the approved capacity message.");
                Require(session.LoadActiveSlot() && !pickup.IsCollected && panel.IsCompleted && drain.IsCompleted,
                    "Full-bag reload depleted or closed the reserve.");
                inventory.RestoreSave(beforeCore);
                Require(session.SaveNow(), "Could not free capacity for the pickup retry.");
                before = File.ReadAllText(path); Directory.CreateDirectory(temporary);
                InteractWith(interaction, pickup);
                Require(pickup.LastCommitError != null && !pickup.IsCollected && inventory.GetQuantity("vein_core") == 0 &&
                    File.ReadAllText(path) == before, "Failed core grant depleted the source or changed inventory.");
                Directory.Delete(temporary);
                InteractWith(interaction, pickup);
                Require(pickup.IsCollected && inventory.GetQuantity("vein_core") == 1 && session.LoadActiveSlot() &&
                    inventory.GetQuantity("vein_core") == 1 && pickup.IsCollected, "Core quantity/unique source failed round-trip.");
                Require(JsonUtility.ToJson(session.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(baseline.party) &&
                    inventory.Bronze == baseline.bronze, "Optional environmental actions healed or granted EXP/Bronze.");
                inventory.RemoveItem("vein_core", 1);
                Require(session.SaveNow() && session.LoadActiveSlot() && pickup.IsCollected, "Consumed/sold core regenerated its source.");
                pickup.Interact(player.gameObject);
                Require(inventory.GetQuantity("vein_core") == 0 && !DialogueController.IsDialogueActive, "Depleted source granted a second core.");
                Require(GameSaveManager.Save(baseline) && session.LoadActiveSlot(), "Could not restore drain-first fixture.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -4.2f));
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -1.6f));
                InteractWith(interaction, drain);
                Require(drain.IsCompleted && !perception.IsCompleted && !perception.CanInteract(player.gameObject) &&
                    !DialogueController.IsDialogueActive && !pickup.IsCollected, "Drain-first retroactively requires Perception or grants the item.");
                yield return WalkTo(player, new Vector3(-4.2f, 0f, -2.2f));
                InteractWith(interaction, panel);
                yield return ReadCurrentDialogue("gf01_buried_reserve_panel", 1, 0);
                Require(session.LoadActiveSlot() && panel.IsCompleted && !pickup.IsCollected && !perception.IsCompleted,
                    "Drain-first panel inspection was not persisted independently.");
                yield return WaitForWorldInteraction();
                InteractWith(interaction, pickup);
                yield return ReadCurrentDialogue("gf01_buried_reserve_contents", 0, 1);
                yield return WaitForWorldInteraction();
                InteractWith(interaction, pickup);
                Require(pickup.IsCollected && inventory.GetQuantity("vein_core") == 1 && !perception.IsCompleted &&
                    session.LoadActiveSlot() && pickup.IsCollected, "Drain-first collection required retroactive Perception or failed to persist.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -2.2f));
                yield return WalkTo(player, new Vector3(3f, 0f, -2.2f));
                yield return WalkTo(player, new Vector3(3f, 0f, -0.8f));
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W));
                deadline = EditorApplication.timeSinceStartup + 8d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Second gallery approach did not start.");
                    yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_pressure_gallery_approach", 2, 1);
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(3f, 0f, 2.3f));
                InteractWith(interaction, command);
                yield return ReadCurrentDialogue("gf01_pressure_gallery_restored", 2, 1);
                bool observedStagger = gates.Any(gate => !gate.enabled) && gates.Any(gate => gate.enabled);
                deadline = EditorApplication.timeSinceStartup + 4d;
                while (mechanism.IsAnimating)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Gallery animation did not finish.");
                    observedStagger |= gates.Any(gate => !gate.enabled) && gates.Any(gate => gate.enabled);
                    yield return null;
                }
                Require(observedStagger && gates.All(gate => !gate.enabled) && session.LoadActiveSlot() &&
                    !mechanism.IsAnimating && gates.All(gate => !gate.enabled), "Gate sequence did not open in order or remain stable on load.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(3f, 0f, 7.3f));
                yield return WalkTo(player, new Vector3(3f, 0f, -0.8f));
                yield return WalkTo(player, new Vector3(-2.2f, 0f, -2.2f));
                Require(drain.IsCompleted && panel.IsCompleted && pickup.IsCollected && !perception.IsCompleted,
                    "Returning through the Gallery reset the optional reserve.");
                Require(GameSaveManager.Save(skippedOutletResult) && session.LoadActiveSlot(), "Could not restore the natural gallery result.");
                Require(command.IsCompleted && !drain.IsCompleted && !pickup.IsCollected && gates.All(gate => !gate.enabled),
                    "Restoring the skip path inherited optional fixture states.");
                Debug.Log("C1 outlet/gallery passed: natural patrol continuation with optional branch ignored, visible reachable command, two gates/pass-through/return; Perception-first and drain-first saved-state fixtures, separate panel/pickup, capacity, failed-write rollback/retry, reload during animation, no respawn or HP/EXP/Bronze grant.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator VerifyFirstBattitoPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var combat = Object.FindFirstObjectByType<CombatController>();
            var actor = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None)
                .Single(value => value.WorldEncounterId == "gf01_veins_patrol");
            var actions = Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None);
            var perception = actions.Single(value => value.InteractionId == ChapterOneVeinsContentBuilder.FirstDiscoveryId);
            var command = actions.Single(value => value.InteractionId == ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant());
            var pickup = Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None)
                .Single(value => value.PickupId == ChapterOneVeinsContentBuilder.BandageReserveId);
            var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousSettings = GameSettingsStore.Load();
            var settings = GameSettingsStore.Load();
            settings.autoAdvanceDialogues = false;
            settings.rememberPreviousCombatCommands = false;
            settings.combatHints = true;
            settings.combatPresentationSpeedIndex = 2;
            GameSettingsStore.Save(settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            string temporary = path + ".tmp";
            var baseline = GameSaveManager.Load(session.ActiveSlotIndex);
            try
            {
                yield return WaitForWorldInteraction();
                Require(!actor.CanBeginEncounter && !command.CanInteract(player.gameObject), "Patrol/rearm became available before discovery.");
                yield return WalkTo(player, new Vector3(-1.8f, 0f, -14.2f));
                Require(!perception.IsCompleted && !progress.HasFlag(GameProgressFlags.VeinsPatrolActive), "Approach performed Perception automatically.");
                string before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, perception);
                Require(perception.LastCommitError != null && !perception.IsCompleted &&
                    !DialogueController.IsDialogueActive && File.ReadAllText(path) == before, "Failed Perception left discovery or presentation behind.");
                Directory.Delete(temporary);
                InteractWith(interaction, perception);
                Require(DialogueController.IsDialogueActive && perception.IsCompleted,
                    "Discovery was not saved before its presentation.");
                Object.FindFirstObjectByType<DialogueController>().AbortDialogue();
                Require(session.LoadActiveSlot() && perception.IsCompleted, "Interrupted discovery was lost on load.");
                yield return WaitForWorldInteraction();
                InteractWith(interaction, perception);
                yield return ReadCurrentDialogue("gf01_first_battito_discovery", 2, 1);
                Require(perception.IsCompleted && !command.IsCompleted && !actor.CanBeginEncounter, "Perception opened the door or activated patrol.");
                Require(session.LoadActiveSlot() && perception.IsCompleted && !command.IsCompleted, "Reload lost discovery or completed rearm.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(-1.8f, 0f, -14.8f));
                yield return WalkTo(player, new Vector3(-5.2f, 0f, -14.8f));
                yield return WalkTo(player, new Vector3(-5.2f, 0f, -13.5f));
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, command);
                Require(command.LastCommitError != null && !command.IsCompleted &&
                    !progress.HasFlag(GameProgressFlags.VeinsPatrolActive) && File.ReadAllText(path) == before,
                    "Failed rearm opened the door or published patrol activation.");
                Directory.Delete(temporary);
                InteractWith(interaction, command);
                yield return ReadCurrentDialogue("gf01_first_battito_rearm", 4, 1);
                Require(command.IsCompleted && progress.HasFlag(GameProgressFlags.VeinsPatrolActive) && actor.CanBeginEncounter,
                    "Rearm did not save local completion and patrol activation together.");
                Require(session.LoadActiveSlot(), "Could not reload rearm.");
                Require(inventory.Bronze == baseline.bronze && inventory.GetQuantity("linen_bandage") ==
                    baseline.inventory.Where(item => item.itemId == "linen_bandage").Sum(item => item.quantity) &&
                    party.Members.All(member => member.currentHealth == baseline.party.members.Single(saved => saved.characterId == member.characterId).currentHealth &&
                        member.experience == baseline.party.members.Single(saved => saved.characterId == member.characterId).experience),
                    "Environmental discovery/rearm consumed health or granted items, EXP or Bronze.");
                yield return WaitForWorldInteraction();
                InteractWith(interaction, command);
                Require(!DialogueController.IsDialogueActive && command.IsCompleted, "Repeat rearm replayed its first conversation.");
                yield return WalkTo(player, new Vector3(-5.2f, 0f, -14.8f));
                yield return WalkTo(player, new Vector3(0f, 0f, -14.8f));
                yield return WalkTo(player, new Vector3(0f, 0f, -9.5f));
                Require(!CombatController.IsCombatActive && !DialogueController.IsDialogueActive, "Contact fired before the safe preparation area.");
                yield return WalkTo(player, new Vector3(2f, 0f, -9.5f));
                InteractWith(interaction, pickup);
                yield return ReadCurrentDialogue("gf01_intro_bandages_inspection", 2, 2);
                yield return WaitForWorldInteraction();
                Require(!pickup.IsCollected, "Reading the reserve presentation granted the pickup.");
                // Negative capacity fixture: restore just this owner before the natural collection continues.
                var reserveBaseline = GameSaveManager.Load(session.ActiveSlotIndex);
                inventory.AddItem("linen_bandage", inventory.FindDefinition("linen_bandage").MaximumQuantity);
                InteractWith(interaction, pickup);
                Require(!pickup.IsCollected && !DialogueController.IsDialogueActive,
                    "Full inventory depleted the reserve or replayed its inspection.");
                inventory.RestoreSave(reserveBaseline);
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, pickup);
                Require(pickup.LastCommitError != null && !pickup.IsCollected && File.ReadAllText(path) == before,
                    "Failed reserve pickup was marked collected.");
                Directory.Delete(temporary);
                int previousQuantity = inventory.GetQuantity("linen_bandage");
                InteractWith(interaction, pickup);
                Require(pickup.IsCollected && inventory.GetQuantity("linen_bandage") == previousQuantity + 2,
                    "Reserve did not grant exactly two separate bandages.");
                Require(session.LoadActiveSlot() && pickup.IsCollected && inventory.GetQuantity("linen_bandage") == previousQuantity + 2,
                    "Reload duplicated or lost the reserve.");
                InteractWith(interaction, pickup);
                Require(!DialogueController.IsDialogueActive && inventory.GetQuantity("linen_bandage") == previousQuantity + 2 &&
                    pickup.GetPrompt().Contains("raccolte"), "Depleted reserve replayed dialogue or granted items.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(0f, 0f, -9.5f));
                var formation = party.ActiveCharacterIds.ToArray();
                Require(party.SetActiveParty(new[] { "kaelo" }), "Could not test an incomplete formation.");
                string beforeInvalidFormation = File.ReadAllText(path);
                Require(!actor.TryBeginEncounter() && !DialogueController.IsDialogueActive && !CombatController.IsCombatActive &&
                    File.ReadAllText(path) == beforeInvalidFormation, "Invalid formation started presentation/combat or changed the save.");
                Require(party.SetActiveParty(new[] { "jonah", "kaelo" }) && combat.HasRequiredParty(actor.Encounter),
                    "Canonical formation rejected reordered slots.");
                Require(party.SetActiveParty(formation), "Could not restore the original party order.");
                // Approach through normal movement; the trigger pauses movement for its conversation.
                double contactDeadline = EditorApplication.timeSinceStartup + 12d;
                while (!DialogueController.IsDialogueActive)
                {
                    Vector3 direction = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(direction.z >= 0f ? Key.W : Key.S));
                    Require(player.transform.position.z < -7f && EditorApplication.timeSinceStartup < contactDeadline,
                        "Player bypassed or could not reach patrol contact.");
                    yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
                yield return ReadCurrentDialogue("gf01_veins_patrol_approach", 3, 0);
                double deadline = EditorApplication.timeSinceStartup + 160d;
                while (!CombatController.IsCombatActive || combat.View.presentationPlayer.IsOpening)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Patrol did not start after its approach presentation.");
                    yield return null;
                }
                Require(combat.Session.Party.Count == 2 && combat.Session.Enemies.Count == 2 && checkpoint.LastActivationPersisted &&
                    checkpoint.TryGetRecoverySnapshot(out var recovery) &&
                    recovery.inventory.Single(item => item.itemId == "linen_bandage").quantity == previousQuantity + 2 &&
                    Mathf.Abs(recovery.player.position.ToVector3().z + 9.5f) < 0.1f,
                    "Patrol checkpoint did not retain the preparation and safe-side position.");
                var prebattle = GameSaveManager.Load(session.ActiveSlotIndex);
                yield return VerifyPatrolContextualHelp(combat);
                int rounds = 0;
                bool failedVictory = false;
                bool sawActiveDefense = false;
                Dictionary<string, int> survivingHealth = null;
                Dictionary<string, int> expectedExperience = null;
                while (CombatController.IsCombatActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Patrol timed out: " + combat.CurrentSelectionMode);
                    Require(combat.Session.Outcome != CombatOutcome.Defeat, "The canonical introductory patrol defeated the prepared party.");
                    if (combat.CurrentSelectionMode == "Commands")
                    {
                        if (!Directory.Exists(temporary)) Directory.CreateDirectory(temporary);
                        Submit(FindCombatOption(combat, "Attacca").Button, rounds % 2 == 0);
                    }
                    else if (combat.CurrentSelectionMode == "Targets")
                    {
                        Submit(combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                            .First(option => option.gameObject.activeInHierarchy && option.Button.interactable).Button, rounds % 2 != 0);
                    }
                    else if (combat.CurrentSelectionMode == "Resolving")
                    {
                        rounds = combat.Session.RoundNumber;
                        Require(!combat.View.timelineRoot.activeInHierarchy && !combat.View.confirmButton.gameObject.activeInHierarchy,
                            "Patrol showed removed preview controls.");
                        var regulator = combat.Session.Enemies.Single(enemy => enemy.DefinitionId == "pressure_regulator_c1_patrol");
                        if (combat.View.helpText.text == ChapterOneVeinsContentBuilder.PatrolTutorialLines[5])
                        {
                            Require(regulator.IsGuarding && !regulator.IsDefeated, "Defense help claims protection before execution or after KO.");
                            sawActiveDefense = true;
                        }
                    }
                    else if (combat.CurrentSelectionMode == "Result" && combat.LastOutcomeResult?.CommitSucceeded != true)
                    {
                        Require(!actor.IsDefeated && !combat.LastOutcomeResult.CommitSucceeded &&
                            inventory.Bronze == prebattle.bronze,
                            "Failed victory published world completion or rewards: defeated=" + actor.IsDefeated +
                            ", committed=" + combat.LastOutcomeResult.CommitSucceeded + ", Bronze=" + inventory.Bronze + "/" + prebattle.bronze);
                        survivingHealth = combat.Session.Party.ToDictionary(member => member.DefinitionId,
                            member => member.IsDefeated ? 1 : member.CurrentHealth);
                        expectedExperience = combat.Session.Party.ToDictionary(member => member.DefinitionId,
                            member => combat.Session.CalculateExperienceReward(prebattle.party.members.Single(saved => saved.characterId == member.DefinitionId).level));
                        Directory.Delete(temporary);
                        Submit(combat.View.resultContinueButton, true);
                        failedVictory = true;
                    }
                    yield return null;
                }
                Require(sawActiveDefense && failedVictory && actor.IsDefeated && rounds >= 2 && inventory.Bronze == prebattle.bronze + 20 &&
                    inventory.GetQuantity("linen_bandage") == previousQuantity + 3 &&
                    combat.LastOutcomeResult.CommitSucceeded, "Patrol victory/retry did not grant the canonical reward once.");
                Require(combat.LastOutcomeResult.Members.All(member => member.Experience == expectedExperience[member.CharacterId]) &&
                    party.Members.All(member => member.currentHealth == survivingHealth[member.characterId]),
                    "Victory used a fixed EXP amount or silently healed wounded members.");
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Committed victory did not present Kaelo's line.");
                    yield return null;
                }
                yield return ReadCurrentDialogue("gf01_veins_patrol_victory", 1, 0);
                var victory = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(session.LoadActiveSlot() && !actor.CanBeginEncounter && pickup.IsCollected && command.IsCompleted,
                    "Reload reactivated a cleared encounter, reserve or first gate.");
                yield return WaitForWorldInteraction();
                yield return WalkTo(player, new Vector3(0f, 0f, -4.6f));
                yield return VerifyPatrolRecoveryFixture(session, actor, combat, player, prebattle, victory);
                yield return VerifyPatrolDefeatRetry(session, actor, combat, prebattle, victory);
                Debug.Log("C1 First Battito passed: natural New Game path, voluntary discovery, lateral access, atomic rearm/retry/reload, separate reserve, actual 2v2 commands and manual turns, victory error/retry/reward/no respawn; isolated flee and checkpoint failure/recovery fixtures.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator VerifyPatrolContextualHelp(CombatController combat)
        {
            var session = combat.Session;
            var intentions = session.EnemyActions.ToArray();
            Require(session.PlayerActions.Count == 0 && intentions.Length == 2 &&
                !session.Enemies[1].IsGuarding, "Intents are missing before commands or defense was executed early.");
            Require(combat.View.helpText.text == session.Encounter.OpeningInstruction.Resolve(), "Initial collaboration help is missing.");
            foreach (var card in combat.View.enemyContent.GetComponentsInChildren<CombatantCardView>())
                if (card.gameObject.activeInHierarchy)
                    Require(!card.GetComponentsInChildren<Text>().Any(text => text.text.Contains("Intento:") || text.text.Contains("Intent:")), "Enemy intent/category/target leaked during selection: " +
                        card.name + " | " + string.Join(" | ", card.GetComponentsInChildren<Text>(true).Select(text => text.name + "=" + text.text)));
            Submit(FindCombatOption(combat, "Attacca").Button, false);
            yield return null;
            Submit(FindCombatOption(combat, "Attacca").Button, false);
            yield return null;
            var regulator = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                .Single(option => option.gameObject.activeInHierarchy && option.Title.Contains("Regolatore"));
            EventSystem.current.SetSelectedGameObject(regulator.Button.gameObject);
            Require(combat.View.helpText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[0]) &&
                !combat.View.helpText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[4]) &&
                !combat.View.helpText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[5]), "Target help confuses planned and active defense.");
            Canvas.ForceUpdateCanvases();
            Require(combat.View.panels.targetText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[0]), "Target tutorial is not visible in the compact prompt.");
            UiTextReadabilityAssertions.AssertVisibleTextFits(combat.View.panels.targets, "Patrol target prompt");
            Submit(combat.View.ContextBackButton, false);
            yield return null;
            Require(combat.CurrentSelectionMode == "Commands", "Could not cancel target selection.");
            Submit(FindCombatOption(combat, "Attacca").Button, true);
            yield return null;
            Submit(combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                .First(option => option.gameObject.activeInHierarchy && option.Button.interactable).Button, false);
            yield return null;
            var technique = FindCombatOption(combat, "Tecnica");
            EventSystem.current.SetSelectedGameObject(technique.Button.gameObject);
            Require(combat.View.helpText.text == ChapterOneVeinsContentBuilder.PatrolTutorialLines[1], "Optional support suggestion is missing.");
            Submit(technique.Button, true);
            yield return null;
            var counsel = FindCombatOption(combat, session.Party[1].CharacterDefinition.Techniques
                .Single(value => value.TechniqueId == "jonah.fallen_kings_counsel").DisplayName.Resolve());
            EventSystem.current.SetSelectedGameObject(counsel.Button.gameObject);
            Require(combat.View.helpText.text == ChapterOneVeinsContentBuilder.PatrolTutorialLines[2], "Support description is missing.");
            Submit(counsel.Button, false);
            yield return null;
            var targets = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                .Where(option => option.gameObject.activeInHierarchy && option.Button.interactable).ToArray();
            Require(targets.Length == 1 && targets[0].Title == "Kaelo" && session.Party[1].Energy == 30 &&
                session.Party[0].Modifiers.Count == 0, "Support selection targets Jonah or prematurely applies cost/buffs.");
            Require(combat.View.helpText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[0]) &&
                combat.View.helpText.text.Contains(ChapterOneVeinsContentBuilder.PatrolTutorialLines[2]), "Support target help is missing.");
            Submit(combat.View.ContextBackButton, true);
            yield return null;
            Require(combat.CurrentSelectionMode == "Techniques", "Could not return to the technique list.");
            Submit(combat.View.ContextBackButton, true);
            yield return null;
            Require(combat.CurrentSelectionMode == "Commands", "Could not leave support selection.");
            combat.UndoLastAction();
            Require(session.PlayerActions.Count == 0 && session.EnemyActions.SequenceEqual(intentions), "Cancel rerolled intentions or kept actions.");
        }

        private static CombatOptionButtonView FindCombatOption(CombatController combat, string title)
        {
            if (combat.CurrentSelectionMode == "Commands" && !combat.IsActionMenuOpen &&
                new[] { "Attacca", "Difendi", "Schiva", "Cura" }.Contains(title))
            {
                var action = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                    .Single(o => o.gameObject.activeInHierarchy && (o.Title == "Azione" || o.Title == "Action"));
                return action;
            }
            string alternative = title == "Attacca" ? "Attack" : title == "Difendi" ? "Defend" : title == "Tecnica" ? "Technique" : title;
            return combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                .Single(option => option.gameObject.activeInHierarchy && option.Button.interactable &&
                    (option.Title == title || option.Title == alternative));
        }

        private static IEnumerator VerifyPatrolDefeatRetry(GameSaveSession session, WorldEncounterActor actor,
            CombatController combat, GameSaveData preparation, GameSaveData victory, bool confirmElite = false)
        {
            string encounterId = actor.WorldEncounterId;
            Require(GameSaveManager.Save(preparation) && session.LoadActiveSlot(), "Could not restore the prebattle test snapshot.");
            yield return WaitForWorldInteraction();
            Require(actor.TryBeginEncounter(), "Could not engage the patrol for the defeat test.");
            if (confirmElite) { yield return ReadEliteConfirmation(0); yield return WaitForEliteBattle(combat); }
            while (combat.View.presentationPlayer.IsOpening) yield return null;
            var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
            Require(checkpoint.TryGetRecoverySnapshot(out var before), "Defeat attempt has no recovery snapshot.");
            double deadline = EditorApplication.timeSinceStartup + 180d;
            // Deliberately defend every round; defeat comes from real enemy actions, not forced HP/outcomes.
            while (combat.CurrentSelectionMode != "Result")
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Defeat test timed out.");
                if (combat.CurrentSelectionMode == "Commands") Submit(FindCombatOption(combat, "Difendi").Button, false);
                yield return null;
            }
            Require(combat.Session.Outcome == CombatOutcome.Defeat && combat.Session.Party.All(member => member.IsDefeated) &&
                !actor.IsDefeated && combat.LastOutcomeResult.CommitSucceeded, "Actual defeat did not preserve the blocked patrol.");
            Submit(combat.View.resultContinueButton, true);
            while (!GameOverController.IsOpen)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Game Over did not open after defeat.");
                yield return null;
            }
            var gameOver = Object.FindFirstObjectByType<GameOverController>();
            while (gameOver.IsTransitioning || !gameOver.View.retryCheckpointButton.IsInteractable())
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Game Over did not finish opening its interactive panel.");
                yield return null;
            }
            Require(gameOver.View.retryCheckpointButton.interactable, "Retry is unavailable with a valid patrol checkpoint.");
            Submit(gameOver.View.retryCheckpointButton, false);
            yield return null;
            while (session != null || LoadingScreen.IsLoading || GameOverController.IsOpen ||
                Object.FindFirstObjectByType<GameSaveSession>()?.IsReady != true)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Checkpoint retry did not reload a ready Veins scene.");
                yield return null;
            }
            session = Object.FindFirstObjectByType<GameSaveSession>();
            actor = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(value => value.WorldEncounterId == encounterId);
            combat = Object.FindFirstObjectByType<CombatController>();
            var restored = session.CaptureCurrentStateSnapshot();
            Require(restored.bronze == before.bronze && JsonUtility.ToJson(restored.party) == JsonUtility.ToJson(before.party) &&
                restored.inventory.Select(item => item.itemId + ":" + item.quantity).OrderBy(value => value)
                    .SequenceEqual(before.inventory.Select(item => item.itemId + ":" + item.quantity).OrderBy(value => value)) &&
                Mathf.Abs(Object.FindFirstObjectByType<PlayerMotor>().transform.position.z - before.player.position.ToVector3().z) < 0.1f &&
                Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None).Single(value => value.PickupId == ChapterOneVeinsContentBuilder.BandageReserveId).IsCollected &&
                !actor.IsDefeated && !CombatController.IsCombatActive, "Retry lost preparations, healed the party, recreated reserve or retriggered combat. " +
                "Bronze=" + restored.bronze + "/" + before.bronze + ", party=" + JsonUtility.ToJson(restored.party) + "/" + JsonUtility.ToJson(before.party) +
                ", inventory=" + string.Join(",", restored.inventory.Select(item => item.itemId + ":" + item.quantity)) + "/" +
                string.Join(",", before.inventory.Select(item => item.itemId + ":" + item.quantity)) +
                ", player=" + Object.FindFirstObjectByType<PlayerMotor>().transform.position + "/" + before.player.position.ToVector3() +
                ", reserve=" + Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None).Single(value => value.PickupId == ChapterOneVeinsContentBuilder.BandageReserveId).IsCollected +
                ", defeated=" + actor.IsDefeated + ", combat=" + CombatController.IsCombatActive);
            yield return WaitForWorldInteraction();
            Require(actor.TryBeginEncounter(), "Retry could not engage the original formation.");
            if (confirmElite) { yield return ReadEliteConfirmation(0); yield return WaitForEliteBattle(combat); }
            Require(combat.Session.Enemies.All(enemy => enemy.CurrentHealth == enemy.MaximumHealth), "Retry did not recreate the original enemy formation.");
            combat.gameObject.SetActive(false);
            Require(!CombatController.IsCombatActive && !combat.MusicPlayer.AudioSource.isPlaying,
                "Disabling the combat root did not immediately release combat/music.");
            combat.gameObject.SetActive(true);
            Require(GameSaveManager.Save(victory) && session.LoadActiveSlot(), "Could not restore the completed patrol after defeat diagnostics.");
            Debug.Log("C1 patrol actual defeat -> Game Over -> checkpoint scene reload -> retry passed: preparation HP/inventory/Bronze/reserve retained, no rewards or gate bypass.");
        }

        private static IEnumerator ReadCurrentDialogue(string id, int lines, int notices)
        {
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            Require(DialogueController.IsDialogueActive && dialogue.ActiveDialogue.ConversationId == id, "Expected conversation " + id);
            for (int i = 0; i < lines; i++)
            {
                Require(dialogue.CurrentNode?.type == DialogueNodeType.Line, "Missing spoken line in " + id);
                if (!dialogue.IsCurrentLineComplete) Submit(dialogue.View.AdvanceButton, false);
                yield return new WaitForSecondsRealtime(.15f);
                VerifyDialogueLayout(dialogue.View);
                Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                yield return null;
            }
            for (int i = 0; i < notices; i++)
            {
                Require(DialogueController.IsDialogueActive && dialogue.CurrentNode == null, "Missing notice in " + id);
                VerifyDialogueLayout(dialogue.View);
                Submit(dialogue.View.AdvanceButton, false);
                yield return null;
            }
            Require(!DialogueController.IsDialogueActive, "Conversation did not close: " + id);
        }

        private static IEnumerator WaitForWorldInteraction()
        {
            double deadline = EditorApplication.timeSinceStartup + 6d;
            while (!DialogueController.CanStartFromInteraction || !CombatController.CanStartFromInteraction)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "World interaction did not re-arm.");
                yield return null;
            }
        }

        // Forced outcomes here isolate persistence only; the preceding patrol is won with actual UI commands.
        private static IEnumerator VerifyPatrolRecoveryFixture(GameSaveSession session, WorldEncounterActor actor,
            CombatController combat, PlayerMotor player, GameSaveData prebattle, GameSaveData victory)
        {
            var checkpoint = Object.FindFirstObjectByType<CheckpointService>();
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            string checkpointTemporary = GameSaveManager.GetCheckpointSlotPath(session.ActiveSlotIndex) + ".tmp";
            var outcome = typeof(GameSaveCommitPlayModeChecks).GetMethod("SetOutcome", BindingFlags.Static | BindingFlags.NonPublic);
            var show = typeof(GameSaveCommitPlayModeChecks).GetMethod("ShowResult", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                Require(GameSaveManager.Save(prebattle) && session.LoadActiveSlot(), "Could not restore isolated prebattle fixture.");
                yield return WaitForWorldInteraction();
                string before = File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex));
                string checkpointId = checkpoint.ActiveCheckpoint.checkpointId;
                Directory.CreateDirectory(temporary);
                Require(!actor.TryBeginEncounter() && !CombatController.IsCombatActive && !checkpoint.LastActivationPersisted &&
                    checkpoint.ActiveCheckpoint.checkpointId == checkpointId && File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex)) == before,
                    "Failed checkpoint began a battle or changed the primary snapshot.");
                Directory.Delete(temporary);
                Directory.CreateDirectory(checkpointTemporary);
                Require(!actor.TryBeginEncounter() && !CombatController.IsCombatActive && !checkpoint.LastActivationPersisted,
                    "Failed recovery-snapshot write started the patrol.");
                Directory.Delete(checkpointTemporary);
                Require(actor.TryBeginEncounter() && checkpoint.LastActivationPersisted, "Checkpoint retry did not start the same patrol.");
                while (combat.View.presentationPlayer.IsOpening) yield return null;
                Vector3 contactPosition = player.transform.position;
                outcome.Invoke(null, new object[] { combat.Session, CombatOutcome.Escaped });
                Directory.CreateDirectory(temporary);
                show.Invoke(null, new object[] { combat });
                Require(!combat.LastOutcomeResult.CommitSucceeded && Vector3.Distance(player.transform.position, contactPosition) < 0.1f &&
                    !actor.IsDefeated, "Failed flee write did not roll back placement.");
                Directory.Delete(temporary);
                combat.ContinueAfterResultImmediate();
                Require(combat.LastOutcomeResult.CommitSucceeded && Mathf.Abs(player.transform.position.z + 9.5f) < 0.1f &&
                    !actor.IsDefeated, "Flee did not persist safe placement without victory.");
                Require(session.LoadActiveSlot() && Mathf.Abs(player.transform.position.z + 9.5f) < 0.1f && !actor.IsDefeated,
                    "Flee reload lost safe placement or marked victory.");
                yield return WaitForWorldInteraction();
                Require(!CombatController.IsCombatActive && actor.CanBeginEncounter, "Flee immediately retriggered or removed the patrol.");
                Require(actor.TryBeginEncounter(), "A second attempt did not start.");
                Require(checkpoint.TryGetRecoverySnapshot(out var retry), "A second attempt did not refresh its checkpoint.");
                Require(retry.bronze == GameSaveManager.Load(session.ActiveSlotIndex).bronze &&
                    retry.inventory.Single(item => item.itemId == "linen_bandage").quantity == prebattle.inventory.Single(item => item.itemId == "linen_bandage").quantity,
                    "New attempt checkpoint lost preparations or restored pre-flee Bronze.");
                outcome.Invoke(null, new object[] { combat.Session, CombatOutcome.Escaped });
                show.Invoke(null, new object[] { combat });
                combat.ContinueAfterResultImmediate();
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (Directory.Exists(checkpointTemporary)) Directory.Delete(checkpointTemporary);
                Require(GameSaveManager.Save(victory) && session.LoadActiveSlot(), "Could not restore the completed natural patrol after diagnostic fixtures.");
            }
        }

        private static IEnumerator VerifyJonahPath(GameSaveSession session)
        {
            var baseline = GameSaveManager.Load(session.ActiveSlotIndex);
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            var roster = Object.FindFirstObjectByType<PartyRosterComponent>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var npc = Object.FindObjectsByType<NpcDialogueInteractable>(FindObjectsSortMode.None)
                .Single(actor => actor.DefaultDialogue.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId);
            var originalSettings = GameSettingsStore.Load();
            var settings = GameSettingsStore.Load();
            settings.autoAdvanceDialogues = false;
            GameSettingsStore.Save(settings);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            string temporary = path + ".tmp";
            int notifications = 0;
            string conversationId = npc.DefaultDialogue.ConversationId;
            Action<DialogueEventData> onEvent = effect => {
                if (effect.eventId != "gf01.jonah_joined.flag" && effect.eventId != "gf01.jonah_joined.party") return;
                var saved = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(saved.party.members.Count(member => member.characterId == "jonah") == 1 &&
                    saved.customData.Any(entry => entry.key == "dialogue.completed." + conversationId) &&
                    saved.customData.Any(entry => entry.key == "dialogue.event." + effect.eventId),
                    "Recruitment was published before party, completion and effect receipt were saved together.");
                notifications++;
            };
            DialogueEventBus.EventRaised += onEvent;
            try
            {
                int kaeloHealth = roster.FindMember("kaelo").currentHealth;
                Require(!npc.GetPrompt().Contains("Jonah"), "World prompt reveals the name before the introduction.");
                yield return WalkTo(player, new Vector3(0f, 0f, -18.7f));
                InteractWith(interaction, npc);
                Require(DialogueController.IsDialogueActive && dialogue.ActiveDialogue == npc.DefaultDialogue, "Jonah introduction did not open.");
                for (int i = 0; i < 11; i++)
                {
                    Require(dialogue.CurrentNode?.text.EntryKey == "TXT_ND_C1_006_" + (i + 1).ToString("00"), "An approved Jonah line was skipped.");
                    Require(roster.FindMember("jonah") == null && !progress.HasFlag(GameProgressFlags.JonahJoined), "Recruitment occurred before the final spoken line.");
                    if (!dialogue.IsCurrentLineComplete)
                    {
                        Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                        yield return null;
                    }
                    Require(dialogue.View.LineText.text == ChapterOneVeinsContentBuilder.IntroductionLines[i], "Localized Jonah text is incorrect.");
                    Require(dialogue.View.SpeakerNameText.text == (i == 0 ? "Sconosciuto" :
                        i == 1 || i == 3 || i == 5 || i == 8 || i == 10 ? "Kaelo" : "Jonah"), "Speaker/channel attribution is incorrect.");
                    VerifyDialogueLayout(dialogue.View);
                    if (i == 0)
                    {
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JonahDialogueBox.png", 1920, 1080);
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JonahDialogueBoxLow.png", 640, 480);
                    }
                    if (i == 10)
                    {
                        string before = File.ReadAllText(path);
                        Directory.CreateDirectory(temporary);
                        Submit(dialogue.View.AdvanceButton, false);
                        Require(dialogue.LastCommitError != null && DialogueController.IsDialogueActive &&
                            !dialogue.SaveState.HasCompleted(conversationId) && !progress.HasFlag(GameProgressFlags.JonahJoined) &&
                            roster.FindMember("jonah") == null && notifications == 0 && File.ReadAllText(path) == before,
                            "Failed End-node save left a recruitment, completion, notification or partial disk write.");
                        Require(dialogue.View.LineText.text != ChapterOneVeinsContentBuilder.IntroductionMessages[0], "Failure displayed successful recruitment.");
                        Directory.Delete(temporary);
                        yield return null;
                    }
                    Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                    yield return null;
                }
                Require(dialogue.SaveState.HasCompleted(conversationId) && progress.HasFlag(GameProgressFlags.JonahJoined) &&
                    roster.ActiveCharacterIds.Count == 2 && roster.FindMember("jonah").level == 1 && notifications == 2,
                    "Recruitment retry did not commit exactly once.");
                for (int i = 0; i < 2; i++)
                {
                    Require(DialogueController.IsDialogueActive && dialogue.CurrentNode == null &&
                        dialogue.View.SpeakerNameText.text == string.Empty &&
                        dialogue.View.LineText.text == ChapterOneVeinsContentBuilder.IntroductionMessages[i],
                        "Post-commit message is missing or falsely attributed to a speaker.");
                    VerifyDialogueLayout(dialogue.View);
                    Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                    yield return null;
                }
                Require(!DialogueController.IsDialogueActive && roster.FindMember("kaelo").currentHealth == kaeloHealth,
                    "Introduction did not return control or modified Kaelo's health.");
                var recruited = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(recruited.bronze == baseline.bronze &&
                    recruited.party.members.Single(member => member.characterId == "kaelo").experience ==
                    baseline.party.members.Single(member => member.characterId == "kaelo").experience,
                    "Introduction granted Bronze or retroactive EXP.");
                Require(session.LoadActiveSlot() && roster.FindMember("jonah") != null &&
                    npc.Dialogue != npc.DefaultDialogue && roster.Members.Count == 2,
                    "Reload lost recruitment or selected the first-introduction variant again.");
                double deadline = EditorApplication.timeSinceStartup + 5d;
                while (!DialogueController.CanStartFromInteraction)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "World interaction did not re-arm after recruitment.");
                    yield return null;
                }
                InteractWith(interaction, npc);
                Require(dialogue.ActiveDialogue == npc.Dialogue && dialogue.ActiveDialogue != npc.DefaultDialogue, "Return to Jonah repeated his introduction.");
                while (DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Repeat conversation did not close.");
                    Submit(dialogue.View.AdvanceButton, false);
                    yield return null;
                }
                Require(notifications == 2 && roster.Members.Count == 2 &&
                    roster.FindMember("kaelo").currentHealth == kaeloHealth, "Repeat conversation duplicated recruitment or changed HP.");
                yield return VerifyVeinsEntrance(session, player, interaction);
                Debug.Log("C1 Jonah passed: eleven canonical lines, physical approach, UI click/Submit, atomic End error/retry, post-commit notices, reload and repeat without duplicate recruitment or rewards.");
            }
            finally
            {
                DialogueEventBus.EventRaised -= onEvent;
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(originalSettings);
            }
        }

        private static void VerifyDialogueLayout(DialogueView view)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in new[] { view.SpeakerNameText, view.LineText })
                Require(text.cachedTextGenerator.characterCountVisible >= text.text.TrimEnd().Length,
                    "C1 dialogue text is truncated at " + Screen.width + "x" + Screen.height + ": " + text.name);
        }

        private static IEnumerator VerifyOrdealPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var actor = Object.FindFirstObjectByType<WorldEncounterActor>();
            var combat = Object.FindFirstObjectByType<CombatController>();
            var story = Object.FindFirstObjectByType<StoryFlowController>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousSettings = GameSettingsStore.Load();
            var settings = GameSettingsStore.Load();
            settings.autoAdvanceNarrativeSequences = false;
            settings.autoAdvanceDialogues = false;
            settings.combatHints = false; // Required tutorial remains readable with optional hints disabled.
            settings.rememberPreviousCombatCommands = false;
            GameSettingsStore.Save(settings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            double deadline = EditorApplication.timeSinceStartup + 160d;
            bool sawPact = false;
            bool sawEye = false;
            int plannedRounds = 0;
            bool injectedFailure = false;
            bool retriedOutcome = false;
            string lastDiagnosticState = null;
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            string originalDisk = File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex));
            try
            {
                Vector3 playerArrival = player.transform.position;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Cleito's introduction did not open.");
                    yield return null;
                }
                yield return ReadArenaDialogue(ArenaOpeningDirector.IntroductionId, 4, "ArenaIntroduction");
                bool approached = false;
                bool preludeMusic = false, preludeCamera = false;
                double preludeLoopAt = 0;
                float preludeMusicTime = 0, firstPreludeFov = 0, minimumPreludeFov = 180;
                Vector3 warriorStart = actor.transform.position;
                while (!CombatController.IsCombatActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "The Warrior did not approach and start the fight automatically.");
                    Require(!PlayerInputReader.CanReadGameplayInput && !session.SaveNow(), "Approach exposed input or saving.");
                    Require(Vector3.Distance(player.transform.position, playerArrival) < .05f, "Kaelo had to move to start the Ordalia.");
                    approached |= Vector3.Distance(actor.transform.position, warriorStart) > .1f;
                    var approach = Object.FindFirstObjectByType<ArenaOpeningDirector>().GetComponent<StoryActorApproach>();
                    if (approach != null && approach.IsApproaching)
                    {
                        preludeMusic |= combat.MusicPlayer != null && combat.MusicPlayer.IsPlaying;
                        if (preludeLoopAt == 0 && combat.MusicPlayer != null) preludeLoopAt = combat.MusicPlayer.LoopStartsAt;
                        if (combat.MusicPlayer != null) preludeMusicTime = combat.MusicPlayer.AudioSource.time;
                        preludeCamera |= approach.HasPreludeCamera;
                        if (approach.HasPreludeCamera)
                        {
                            if (firstPreludeFov == 0) firstPreludeFov = Camera.main.fieldOfView;
                            minimumPreludeFov = Mathf.Min(minimumPreludeFov, Camera.main.fieldOfView);
                        }
                        Require(!combat.View.root.activeInHierarchy, "Battle HUD appeared before the approach ended.");
                    }
                    yield return null;
                }
                Require(approached, "The Warrior was teleported instead of walking to Kaelo.");
                Require(preludeMusic && (settings.reduceMotion || preludeCamera), "Approach did not begin the music/camera prelude.");
                Require(settings.reduceMotion || minimumPreludeFov < firstPreludeFov - .1f, "Approach camera did not ease in.");
                Require(combat.MusicPlayer.AudioSource.time >= preludeMusicTime - .05f, "Combat restarted the approach music.");
                Require(preludeLoopAt > 0 && combat.MusicPlayer.LoopStartsAt == preludeLoopAt &&
                    combat.MusicPlayer.CurrentClip == combat.Session.Encounter.ResolveBattleMusic(combat.MusicPlayer.GenericBattleClip),
                    "Ordalia restarted or lost its scheduled approved cue.");
                var arenaMusic = Object.FindFirstObjectByType<SceneMusicController>();
                Require(arenaMusic != null && !arenaMusic.Player.IntroSource.isPlaying && !arenaMusic.Player.LoopSource.isPlaying,
                    "Arena ceremony music overlapped the Ordalia.");
                originalDisk = File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex));
                Require(combat.Session != null && combat.Session.Party.Count == 1 && combat.Session.Enemies.Count == 1,
                    "Ordalia did not start as a normal one-versus-one encounter.");
                bool coveredHandoff = false;
                float musicPosition = combat.MusicPlayer.AudioSource.time;
                while (combat.View.presentationPlayer.IsOpening)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Combat opening did not finish.");
                    if (combat.WorldStage.IsActive)
                        coveredHandoff |= combat.View.presentationPlayer.OpeningCurtainAlpha >= .999f &&
                            combat.View.presentationPlayer.OpeningMask.Coverage >= .999f;
                    yield return null;
                }
                Require(coveredHandoff && combat.MusicPlayer.AudioSource.time >= musicPosition,
                    "Battle camera did not switch on black, or the approach music restarted.");
                Require(combat.WorldStage != null && combat.WorldStage.IsActive && combat.View.UsesWorldStage,
                    "The natural Ordalia did not hand over to the native world stage.");
                Require(player.GetComponentsInChildren<Renderer>(true).Concat(actor.GetComponentsInChildren<Renderer>(true))
                    .All(renderer => renderer.forceRenderingOff), "Exploration fighters remained visible during the Ordalia.");
                Require(!Camera.main.GetComponent<ZoneCameraController>().enabled &&
                    combat.WorldStage.PartySlots.Count(slot => slot.gameObject.activeSelf) == 1 &&
                    combat.WorldStage.EnemySlots.Count(slot => slot.gameObject.activeSelf) == 1,
                    "The world battle did not own the camera and exactly two fighters.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaWorldOrdalia_1920.png", 1920, 1080);
                VerifyTutorialLayout(combat.View);
                Require(combat.View.helpText.gameObject.activeInHierarchy, "Required tutorial was hidden by optional combat hints.");
                Require(combat.View.logText.text.Contains(ChapterOneOpeningContentBuilder.TutorialLines[1]), "HP tutorial is missing from the current log.");
                while (CombatController.IsCombatActive)
                {
                    string diagnosticState = combat.CurrentSelectionMode + "/" + combat.Session.RoundNumber + "/" +
                        story.State.ActiveSequenceId + "/" + NarrativeSlideshowController.IsPlaying;
                    if (diagnosticState != lastDiagnosticState)
                    {
                        Debug.Log("C1 Ordalia diagnostic: " + diagnosticState + ", presentation=" + combat.View.presentationPlayer.IsPresenting +
                            ", HP=" + combat.Session.Party[0].CurrentHealth + ", outcome=" + combat.Session.Outcome + ", commit=" + story.LastCommitError);
                        lastDiagnosticState = diagnosticState;
                    }
                    Require(EditorApplication.timeSinceStartup < deadline, "Ordalia timed out in " + diagnosticState +
                        "; presentation=" + combat.View.presentationPlayer.IsPresenting + "; commit=" + story.LastCommitError);
                    if (DialogueController.IsDialogueActive)
                    {
                        var dialogue = Object.FindFirstObjectByType<DialogueController>();
                        Require(dialogue.ActiveDialogue.ConversationId == "gf01_arena_pact", "Unexpected mid-battle presentation.");
                        Require(!sawPact, "Pact repeated within the encounter.");
                        Require(!progress.HasFlag("gf01_pact_active"), "Pact became active before its presentation completed.");
                        Require(!session.SaveNow(), "A mid-battle save bypassed the combat blocker.");
                        Require(combat.Session.Party[0].CurrentHealth <= combat.Session.Party[0].MaximumHealth / 2,
                            "Pact opened before Kaelo's health threshold.");
                        Require(!DialogueController.TryStartDialogue(dialogue.ActiveDialogue), "A world dialogue bypassed the combat restriction.");
                        string beforePact = File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex));
                        yield return ReadArenaDialogue("gf01_arena_pact", 8, "ArenaPact");
                        yield return new WaitForSecondsRealtime(.5f);
                        Require(!combat.MusicPlayer.IsNarrativeMuted && combat.MusicPlayer.IsPlaying && combat.MusicPlayer.AudioSource.volume > 0,
                            "Ordalia music did not return after the Pact.");
                        Require(File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex)) == beforePact,
                            "A Pact line wrote a mid-combat save instead of staging under the combat owner.");
                        Require(progress.HasFlag("gf01_pact_active"), "Pact completion did not unlock the technique.");
                        sawPact = true;
                        continue;
                    }
                    if (combat.Session.Party[0].HasUsedTechnique("kaelo.eye_of_the_abyss"))
                    {
                        sawEye = true;
                        Require(combat.Session.Enemies[0].HasStatus("abyssal_mark"), "Executed Eye did not apply the Mark.");
                        Require(combat.View.logText.text.Contains(ChapterOneOpeningContentBuilder.TutorialLines[9]),
                            "Executed Eye explanation was not recorded.");
                    }
                    Require(combat.Session.Outcome != CombatOutcome.Defeat && combat.Session.Outcome != CombatOutcome.Victory,
                        "Natural encounter ended before the scripted escape: " + combat.Session.Outcome);
                    if (combat.CurrentSelectionMode == "Result")
                    {
                        Require(injectedFailure && !retriedOutcome && !actor.IsDefeated && !story.HasActiveSequence,
                            "Failed scripted outcome published world defeat or started the escape.");
                        Require(File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex)) == originalDisk,
                            "Failed scripted outcome changed the previous save.");
                        Directory.Delete(temporary);
                        Submit(combat.View.resultContinueButton, true);
                        retriedOutcome = true;
                        yield return null;
                        continue;
                    }
                    if (combat.CurrentSelectionMode == "Commands" || combat.CurrentSelectionMode == "Techniques")
                    {
                        var options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                            .Where(option => option.gameObject.activeInHierarchy && option.Button.interactable).ToArray();
                        CombatOptionButtonView choice;
                        if (combat.CurrentSelectionMode == "Techniques")
                        {
                            VerifyTutorialLayout(combat.View);
                            choice = options.Single(option => option.Title == "Occhio dell'Abisso" || option.Title == "Eye of the Abyss");
                            Directory.CreateDirectory(temporary);
                            injectedFailure = true;
                        }
                        else
                        {
                            string[] english = { "Defend", "Dodge", "Attack", "Heal" };
                            string[] italian = { "Difendi", "Schiva", "Attacca", "Cura" };
                            int command = plannedRounds < 4 ? plannedRounds : 2;
                            if (!combat.IsActionMenuOpen)
                            {
                                Submit(options.Single(o => o.Title == "Azione" || o.Title == "Action").Button, plannedRounds % 2 == 0);
                                yield return null;
                                options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                                    .Where(o => o.gameObject.activeInHierarchy && o.Button.interactable).ToArray();
                            }
                            choice = options.Single(option => option.Title == english[command] || option.Title == italian[command]);
                        }
                        Submit(choice.Button, plannedRounds % 2 == 0);
                        yield return null;
                        if (combat.CurrentSelectionMode == "Targets")
                        {
                            var target = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>()
                                .First(option => option.gameObject.activeInHierarchy && option.Button.interactable);
                            Submit(target.Button, plannedRounds % 2 != 0);
                            yield return null;
                        }
                        Require(combat.CurrentSelectionMode == "Resolving" && !combat.View.confirmButton.gameObject.activeInHierarchy &&
                            !combat.View.timelineRoot.activeInHierarchy, "The last selected action did not start the turn without preview.");
                        plannedRounds++;
                    }
                    yield return null;
                }
                Require(sawPact && sawEye && retriedOutcome && plannedRounds >= 4, "Natural commands did not execute Pact, Eye and the failed-outcome retry.");
                savedArenaContinuation = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(savedArenaContinuation.customData.Any(entry => entry.key == "story.flow.active_sequence" && entry.value == "gf01_arena_pact_and_fall"),
                    "The scripted outcome did not atomically save its narrative continuation.");
                while (!DialogueController.IsDialogueActive || DialogueController.Instance.CurrentNode == null)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Fall presentation did not open.");
                    yield return null;
                }
                var fall = Object.FindFirstObjectByType<DialogueController>();
                Require(!combat.WorldStage.IsActive && !combat.View.UsesWorldStage &&
                    Camera.main.GetComponent<ZoneCameraController>().enabled,
                    "The battle stage/camera survived into the Court escape sequence.");
                Require(fall.ActiveDialogue.BlackBackdrop && fall.View.BackgroundImage.color == Color.black,
                    "The Court spoke before the screen was fully black.");
                Require(fall.ActiveDialogue.ConversationId == "gf01_arena_pact_and_fall", "Scripted battle did not start the escape.");
                Require(player.transform.position.y >= 0f && player.GetComponent<CharacterController>().enabled,
                    "The narrative jump moved the physical save position under the floor.");
                var roster = Object.FindFirstObjectByType<PartyRosterComponent>();
                Require(roster.Members.All(member => member.currentHealth == roster.GetMaximumHealth(member)), "Ordalia did not fully heal the Party.");
                yield return ReadArenaDialogue("gf01_arena_pact_and_fall", 3, "ArenaCourt");
                Require(fall.View.Canvas.enabled && !fall.View.IsPresentationContentVisible && fall.View.BackgroundImage.color == Color.black,
                    "The black Court backdrop was released before the scene loader covered it.");
                Debug.Log("C1 natural Ordalia passed: automatic Warrior approach, Defend, Dodge, Attack, Heal, direct round start, eight Pact lines, executed Eye, warrior blow, full recovery and three Court voices on held black. No forced HP or outcome.");
            }
            finally
            {
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                GameSettingsStore.Save(previousSettings);
            }
        }

        private static IEnumerator ReadSlides(NarrativeSlideshowController slideshow, int count)
        {
            double deadline = EditorApplication.timeSinceStartup + 15d;
            var seen = new HashSet<int>();
            while (NarrativeSlideshowController.IsPlaying)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Narrative did not finish with normal Advance.");
                Require(slideshow.ActiveSlideshow.Slides.Count == count, "Unexpected narrative line count.");
                if (!slideshow.IsTransitioning) seen.Add(slideshow.SlideIndex);
                slideshow.Advance();
                yield return null;
            }
            Require(seen.Count == count, "Some approved narrative lines were skipped.");
        }

        private static IEnumerator ReadArenaDialogue(string id, int count, string capture = null)
        {
            var dialogue = DialogueController.Instance;
            Require(dialogue.ActiveDialogue?.ConversationId == id, "Unexpected Arena conversation.");
            double transitionDeadline = EditorApplication.timeSinceStartup + 3;
            while (dialogue.IsBackgroundTransitioning)
            {
                Require(EditorApplication.timeSinceStartup < transitionDeadline, "Arena dialogue entry fade timed out.");
                yield return null;
            }
            if (id == "gf01_arena_pact")
            {
                var combat = Object.FindFirstObjectByType<CombatController>();
                Require(combat.View.root.activeInHierarchy && !combat.View.presentationPlayer.CombatCanvasGroup.interactable,
                    "Pact hid the battle or left its controls interactable.");
                yield return new WaitForSecondsRealtime(.4f);
                Require(combat.MusicPlayer.IsNarrativeMuted && combat.MusicPlayer.IntroSource.volume == 0 && combat.MusicPlayer.AudioSource.volume == 0,
                    "Ordalia music was not silent during the Pact background.");
            }
            if (id == ArenaOpeningDirector.IntroductionId)
            {
                yield return new WaitForSecondsRealtime(.4f);
                var music = Object.FindFirstObjectByType<SceneMusicController>();
                Require(music != null && music.Player.IntroSource.isPlaying &&
                    music.Player.IntroSource.clip == AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaIntroPath),
                    "Cleito's introduction did not use the approved Arena opening. loading=" + LoadingScreen.IsLoading +
                    ", blocked=" + LoadingScreen.BlocksScenePresentation + ", listenerPaused=" + AudioListener.pause +
                    ", playing=" + (music != null && music.Player.IntroSource.isPlaying));
            }
            for (int i = 0; i < count; i++)
            {
                Require(dialogue.CurrentNode?.nodeId == "line_" + i, "Arena dialogue skipped a line: " + id + "/" + i);
                yield return NextPlayerFrame();
                if (!dialogue.IsCurrentLineComplete) Submit(dialogue.View.AdvanceButton, false);
                yield return new WaitForSecondsRealtime(.15f);
                yield return NextPlayerFrame();
                VerifyDialogueLayout(dialogue.View);
                if (id == ArenaOpeningDirector.IntroductionId && i == 2)
                {
                    var pauseMenu = Object.FindFirstObjectByType<PauseMenuController>();
                    pauseMenu.OpenPauseMenu(); yield return null;
                    Vector3 pausedCamera = Camera.main.transform.position;
                    yield return new WaitForSecondsRealtime(.35f);
                    Require(Vector3.Distance(Camera.main.transform.position, pausedCamera) < .001f,
                        "The Arena cinematic continued moving while the pause menu was open.");
                    pauseMenu.ResumeGame();
                    yield return new WaitForSecondsRealtime(3.8f);
                    var cleito = Object.FindFirstObjectByType<StorySeatedActor>();
                    Require(cleito != null && cleito.GetComponent<PlayerSpritePresenter>().ActivePose == PlayerSpritePose.Seated,
                        "Cleito did not remain seated during her speech.");
                    var cinematic = Object.FindFirstObjectByType<ArenaCinematicCamera>();
                    var courtShot = new SerializedObject(cinematic).FindProperty("courtShot").objectReferenceValue as Transform;
                    Require(cinematic.IsPresenting && Vector3.Distance(Camera.main.transform.position, courtShot.position) < .25f,
                        "The introduction camera did not reach the authored Court shot.");
                    ChapterOneArenaArtVisualChecks.VerifyRuntimeNight();
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaCourtShot1080.png", 1920, 1080);
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaCourtShotLow.png", 640, 480);
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("ArenaCourtShotUltrawide.png", 2560, 1080);
                    yield return ChapterOneArenaArtVisualChecks.VerifyRuntimeGraphics();
                    Debug.Log("ARENA STAGING PASS: Cleito held seated and camera reached Court; screenshots captured in three viewports.");
                }
                if (i == 0 && capture != null)
                {
                    yield return ChapterOnePanoramaPlayModeChecks.Capture(capture + "1080.png", 1920, 1080);
                    yield return ChapterOnePanoramaPlayModeChecks.Capture(capture + "Low.png", 640, 480);
                    if (dialogue.ActiveDialogue.BlackBackdrop)
                    {
                        var pixels = new Texture2D(2, 2);
                        try
                        {
                            pixels.LoadImage(File.ReadAllBytes(Path.Combine(Application.dataPath, "..", capture + "Low.png")));
                            for (int x = 0; x < pixels.width; x += 16)
                                for (int y = pixels.height - 1; y > pixels.height * .7f; y -= 16)
                                {
                                    Color32 pixel = pixels.GetPixel(x, y);
                                    Require(pixel.r <= 2 && pixel.g <= 2 && pixel.b <= 2, "Court background is tinted instead of black: " + pixel);
                                }
                        }
                        finally { Object.Destroy(pixels); }
                    }
                }
                bool courtRetry = id == ArenaOpeningDirector.FallId && capture != null && i == count - 1;
                string slot = GameSaveManager.GetSaveSlotPath(GameSaveManager.ActiveSlotIndex);
                string before = courtRetry ? File.ReadAllText(slot) : null;
                if (courtRetry) Directory.CreateDirectory(slot + ".tmp");
                Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                yield return null;
                if (courtRetry)
                {
                    Require(DialogueController.IsDialogueActive && dialogue.LastCommitError != null &&
                        dialogue.View.BackgroundImage.color == Color.black && File.ReadAllText(slot) == before,
                        "Failed Court completion exposed the world, changed the save or lost the retry.");
                    Directory.Delete(slot + ".tmp");
                    Submit(dialogue.View.AdvanceButton, true); yield return null;
                }
            }
            transitionDeadline = EditorApplication.timeSinceStartup + 3;
            while (dialogue.IsBackgroundTransitioning)
            {
                Require(EditorApplication.timeSinceStartup < transitionDeadline, "Arena dialogue exit fade timed out.");
                yield return null;
            }
            Require(!DialogueController.IsDialogueActive, "Arena conversation did not finish: " + id +
                "; node=" + dialogue.CurrentNode?.nodeId + "; lineComplete=" + dialogue.IsCurrentLineComplete +
                "; error=" + dialogue.LastCommitError);
        }

        private static IEnumerator NextPlayerFrame()
        {
            // EditorApplication.update can tick more than once per player frame.
            int frame = Time.frameCount;
            double deadline = EditorApplication.timeSinceStartup + 3;
            while (Time.frameCount == frame)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Player frame did not advance.");
                yield return null;
            }
        }

        private static void Submit(Button button, bool pointer)
        {
            Require(button != null && button.gameObject.activeInHierarchy && button.IsInteractable(), "UI button cannot be submitted.");
            if (pointer) button.onClick.Invoke();
            else
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
                ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            }
        }

        private static void VerifyTutorialLayout(CombatView view)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Text text in new[] { view.instructionText, view.helpText })
            {
                var rect = text.rectTransform.rect;
                // Font ink can overhang advance bounds without overflowing a line.
                float glyphOverhang = Mathf.Max(2f, text.cachedTextGenerator.fontSizeUsedForBestFit * 0.5f / text.pixelsPerUnit);
                foreach (var vertex in text.cachedTextGenerator.verts)
                {
                    Vector3 local = vertex.position / text.pixelsPerUnit;
                    Require(local.x >= rect.xMin - glyphOverhang && local.x <= rect.xMax + glyphOverhang &&
                        local.y >= rect.yMin - glyphOverhang && local.y <= rect.yMax + glyphOverhang,
                        "Tutorial text exceeds its layout: " + text.name + ", bounds=" + rect + ", vertex=" + local);
                }
                Require(text.cachedTextGenerator.characterCountVisible >= text.text.TrimEnd().Length,
                    "Tutorial text was truncated: " + text.name);
            }
            Debug.Log("C1 tutorial text layout passed at " + Screen.width + "x" + Screen.height + ".");
        }

        public static void VerifyVeinsArrival(GameSaveSession session)
        {
            var roster = Object.FindFirstObjectByType<PartyRosterComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var story = Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None).Single(point => point.ArrivalId == "veins_entry");
            Require(Vector3.Distance(player.transform.position, arrival.ArrivalPosition) < 0.3f && player.transform.position.y > -0.4f,
                "Escape placed Kaelo incorrectly or through the floor.");
            Require(world.IsPickupCollected(ChapterOneOpeningContentBuilder.WeightId) && world.IsEncounterDefeated("gf01_arena_ordeal"),
                "Escape lost the Weight or scripted encounter completion.");
            Require(progress.HasFlag("gf01_pact_active") && story.IsSequenceCompleted("gf01_arena_pact") && story.IsSequenceCompleted("gf01_arena_pact_and_fall"),
                "Escape did not persist both narrative completions.");
            Require(roster.ActiveCharacterIds.Count == 1 && roster.ActiveCharacterIds[0] == "kaelo", "Jonah joined before his in-person dialogue.");
            Require(roster.Members.All(member => member.currentHealth == roster.GetMaximumHealth(member)), "Full recovery was lost across the scene transition.");
            var saved = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(saved.sceneName == "Chapter01_Veins" && string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(saved)),
                "Veins arrival did not persist its cleared destination.");
            Require(session.LoadActiveSlot(), "Veins result could not be reloaded.");
            Require(roster.Members.All(member => member.currentHealth == roster.GetMaximumHealth(member)) && progress.HasFlag("gf01_pact_active"),
                "Reload lost the post-Ordalia recovery or Pact.");
            Debug.Log("C1 natural Ordalia -> Veins save/load passed: correct arrival, protected Weight, full heal, Pact and no premature Jonah recruitment.");
        }

        public static void RestartFromSavedArenaContinuation(GameSaveSession session)
        {
            firstVeinsResult = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(savedArenaContinuation != null && GameSaveManager.Save(savedArenaContinuation), "Could not prepare the isolated interrupted-escape snapshot.");
            LoadingScreen.LoadScene("Chapter01_Arena");
        }

        public static IEnumerator VerifyResumedEscape(GameSaveSession session) => Flatten(VerifyResumedEscapePath(session));

        private static IEnumerator VerifyResumedEscapePath(GameSaveSession session)
        {
            double deadline = EditorApplication.timeSinceStartup + 15d;
            while (!DialogueController.IsDialogueActive || DialogueController.Instance.CurrentNode == null)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Reload did not resume the saved escape.");
                yield return null;
            }
            var story = Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            Require(story.ActiveSequenceId == "gf01_arena_pact_and_fall" && world.IsEncounterDefeated("gf01_arena_ordeal") && !CombatController.IsCombatActive,
                "Reload repeated the fight or lost the active escape.");
            Require(DialogueController.Instance.ActiveDialogue.ConversationId == "gf01_arena_pact_and_fall", "Reload presented the Pact instead of the saved escape.");
            yield return ReadArenaDialogue("gf01_arena_pact_and_fall", 3);
        }

        public static void VerifyResumedVeinsArrival(GameSaveSession session)
        {
            VerifyVeinsArrival(session);
            var final = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(final.bronze == firstVeinsResult.bronze &&
                final.party.members.Sum(member => member.experience) == firstVeinsResult.party.members.Sum(member => member.experience),
                "Reloading the interrupted escape paid the combat rewards twice.");
            savedArenaContinuation = firstVeinsResult = null;
            Debug.Log("C1 interrupted Ordalia escape resumed after a real scene reload; battle, Pact and rewards were not repeated.");
        }

        private static IEnumerator VerifyPath(GameSaveSession session)
        {
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var story = Object.FindFirstObjectByType<StoryFlowController>();
            var weight = Object.FindFirstObjectByType<StoryObjectInspectionInteractable>();
            var door = Object.FindObjectsByType<StorySequenceInteractable>(FindObjectsSortMode.None)
                .Single(actor => actor.Sequence.SequenceId == ChapterOneContentBuilder.CellsSequenceId);
            var points = Object.FindObjectsByType<WorldPointOfInterestInteractable>(FindObjectsSortMode.None);
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousSettings = GameSettingsStore.Load();
            var audioTestSettings = previousSettings.Clone();
            audioTestSettings.muteAudioWhenUnfocused = false;
            AccessibilityRuntimeController.Apply(audioTestSettings);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard = InputSystem.AddDevice<Keyboard>();
            var reader = player.GetComponent<PlayerInputReader>();
            var move = (InputAction)typeof(PlayerInputReader).GetField("moveAction", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(reader);
            Debug.Log("C1 walking input: ready=" + PlayerInputReader.CanReadGameplayInput + ", action enabled=" + move.enabled + ", keyboard enabled=" + testKeyboard.enabled);
            try
            {
                Require(weight != null && !weight.IsCollected, "Fresh game already owns the protected weight or the deposit is missing.");
                yield return VerifyCellsHudAndLegacy(session, player);
                yield return VerifyNarrativeSkipBindings();
                var music = Object.FindFirstObjectByType<SceneMusicController>();
                double musicDeadline = EditorApplication.timeSinceStartup + 5d;
                while (music != null && !music.Player.LoopSource.isPlaying && EditorApplication.timeSinceStartup < musicDeadline) yield return null;
                Require(music != null && music.Loop != null && music.Player.LoopSource.isPlaying &&
                    music.Player.LoopSource.outputAudioMixerGroup == music.Player.MusicMixerGroup &&
                    music.Player.MusicMixerGroup.name == "Music" && !music.Player.LoopSource.ignoreListenerPause,
                    "Cells music did not start on the shared Music mixer after the prologue: listener pause=" + AudioListener.pause +
                    ", clip=" + music?.Player?.LoopSource?.clip + ", scheduled=" + music?.Player?.LoopStartsAt);
                Require(music.Player.LoopSource.loop && music.Player.LoopSource.clip == music.Loop, "Wrong Cells loop or loop disabled.");
                music.enabled = false;
                Require(music.Player.LoopSource.clip == null && !music.Player.LoopSource.isPlaying, "Disabled scene music remained scheduled.");
                music.enabled = true;
                double restartDeadline = EditorApplication.timeSinceStartup + 5d;
                while (!music.Player.LoopSource.isPlaying && EditorApplication.timeSinceStartup < restartDeadline) yield return null;
                Require(music.Player.LoopSource.isPlaying, "Scene music did not recover after re-enabling.");
                while ((AudioSettings.dspTime < music.Player.LoopStartsAt + .15 || music.Player.LoopSource.timeSamples == 0) &&
                    EditorApplication.timeSinceStartup < restartDeadline) yield return null;
                Require(music.Player.LoopSource.timeSamples > 0, "Cells loop was scheduled but did not actually advance.");
                music.Player.LoopSource.timeSamples = music.Loop.samples - 4410;
                double wrapDeadline = EditorApplication.timeSinceStartup + 3d;
                while (music.Player.LoopSource.timeSamples > 44100 && EditorApplication.timeSinceStartup < wrapDeadline) yield return null;
                Require(music.Player.LoopSource.isPlaying && music.Player.LoopSource.timeSamples < 44100, "Cells music did not wrap.");
                foreach (var guard in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None)
                    .Where(c => c.name.StartsWith("Corridor Guard ", StringComparison.Ordinal)))
                {
                    var probe = new GameObject("Guard collision probe");
                    try
                    {
                        probe.transform.position = new Vector3(guard.transform.position.x, .01f, guard.transform.position.z - .7f);
                        var capsule = probe.AddComponent<CharacterController>(); capsule.center = Vector3.up * .8f;
                        capsule.height = 1.6f; capsule.radius = .25f;
                        Physics.SyncTransforms(); capsule.Move(Vector3.forward * 1.2f);
                        Require(probe.transform.position.z < guard.transform.position.z - .35f, "CharacterController crossed a corridor guard.");
                    }
                    finally { Object.Destroy(probe); }
                }
                yield return WalkTo(player, new Vector3(0f, 0f, -2f));
                double gateDeadline = EditorApplication.timeSinceStartup + .8d;
                while (EditorApplication.timeSinceStartup < gateDeadline)
                {
                    InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(Key.W)); yield return null;
                }
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return null;
                Require(player.transform.position.z < -1.3f && player.transform.position.z > -2.1f,
                    "The visible gate does not block the real player.");
                var sprite = player.GetComponentInChildren<PlayerSpritePresenter>().Renderer;
                Require(Vector3.Dot(sprite.transform.up, Vector3.up) > .999f,
                    "The Cells sprite still leans with the fixed camera.");
                Require(Physics.Raycast(player.transform.position + Vector3.up, Vector3.forward, out var gateHit, 2f,
                    ~0, QueryTriggerInteraction.Ignore) && sprite.bounds.max.z < gateHit.collider.bounds.min.z - .02f,
                    "The physical player stops but the visible sprite still crosses the gate.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsUprightGate.png", 1920, 1080);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsUprightGateLow.png", 640, 480);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsUprightGateWide.png", 2560, 1080);
                Require(Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(CellsOpeningDirector.MovementLearnedFlag) &&
                    GameSaveManager.Load(session.ActiveSlotIndex).unlockedFlags.Contains(CellsOpeningDirector.MovementLearnedFlag.ToLowerInvariant()),
                    "Walking did not persist the movement tutorial completion.");
                var cellsHelp = Object.FindFirstObjectByType<CellsOpeningDirector>().View;
                Require(interaction.CurrentTarget != null && cellsHelp.tutorialText.gameObject.activeInHierarchy &&
                    cellsHelp.directionLabels[0].text.Contains("interagire") && cellsHelp.glyphs.Count(g => g.gameObject.activeInHierarchy) == 4,
                    "Movement help did not give way to the contextual interaction tutorial.");
                Require(!story.CanBeginSequence(ChapterOneContentBuilder.CellsSequenceId), "Grate ignores the required Weight.");
                foreach (int width in new[] { 640, 1920, 2560 })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsUtilityTutorial_" + width + ".png", width, width == 640 ? 480 : 1080);
                Require(points.Length == 0, "An obsolete Cells inspection is still selectable.");
                string[] ids = CellsClosureBuilder.RetiredIds;
                yield return WalkTo(player, new Vector3(0f, 0f, -3.2f));
                yield return WalkTo(player, new Vector3(0f, 0f, -2f));
                InteractWith(interaction, door);
                Require(!story.HasActiveSequence && !NarrativeSlideshowController.IsPlaying &&
                    !story.CanBeginSequence(ChapterOneContentBuilder.CellsSequenceId), "Inspections alone bypassed the weight prerequisite.");
                Require(session.SaveNow(), "Could not persist the completed inspections.");
                yield return WalkTo(player, new Vector3(0f, 0f, -2.7f));

                string before = File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex));
                var bag = session.CaptureCurrentStateSnapshot();
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, weight);
                Require(!weight.IsCollected && !string.IsNullOrEmpty(weight.LastCommitError) &&
                    File.ReadAllText(GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex)) == before,
                    "Failed weight collection advanced the source or damaged the save.");
                Directory.Delete(temporary);
                InteractWith(interaction, weight);
                Require(weight.IsCollected && string.IsNullOrEmpty(weight.LastCommitError), "Weight retry did not commit.");
                Require(!Object.FindFirstObjectByType<InteractionPromptView>().HasVisibleMessage,
                    "Successful story-object inspection retained its old error/discovery banner.");
                var after = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(after.inventory.Count == bag.inventory.Count && after.bronze == bag.bronze,
                    "Protected weight entered the ordinary bag or awarded Bronze.");
                Require(after.customData.Any(entry => entry.key == "world.exploration.pickup." + weight.ObjectId && entry.value == "1"),
                    "Weight was not persisted under its single exploration identity.");
                Require(session.LoadActiveSlot() && weight.IsCollected, "Weight was lost on reload.");
                yield return null;
                Require(!cellsHelp.panel.gameObject.activeSelf && Object.FindFirstObjectByType<QuestLogSaveComponent>()
                    .FindQuest(CellsOpeningDirector.IntroQuestId).objectives.Single(o => o.objectiveId == "gf01_cell_weight").completed,
                    "Reloading the protected Weight did not retain the grate objective or dismiss the learned tutorial.");
                yield return VerifyCellMissionJournal("Raggiungi la grata e interagisci.", 2, "CellsMissionJournalAfterWeight.png");
                var menu = Object.FindFirstObjectByType<GameMenuController>();
                menu.OpenGameMenu(); yield return ChapterOneCrossroadsPlayModeChecks.Wait(() => menu.IsOpen && !menu.IsTransitioning, "Inventory did not open.");
                menu.ShowInventoryPanel(); yield return ChapterOneCrossroadsPlayModeChecks.Wait(() => !menu.IsTransitioning, "Inventory panel did not settle.");
                var weightRow = menu.View.inventoryListContent.GetComponentsInChildren<GameMenuInventoryListItem>()
                    .Single(row => row.GetComponentsInChildren<Text>().Any(text => text.text == "Piccolo peso inciso"));
                weightRow.Button.onClick.Invoke(); yield return null;
                Require(menu.View.inventoryNameText.text == "Piccolo peso inciso" &&
                    menu.View.inventoryQuantityValueText.text == "1 / 1" && !menu.View.inventoryUseButton.gameObject.activeInHierarchy,
                    "Collected Weight is missing, duplicated or usable in the real inventory after reload.");
                foreach (int width in new[] { 640, 1920, 2560 })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsProtectedWeight_" + width + ".png", width, width == 640 ? 480 : 1080);
                menu.CloseGameMenu(); yield return ChapterOneCrossroadsPlayModeChecks.Wait(() => !menu.IsOpen && !menu.IsTransitioning, "Inventory did not close.");
                int collected = world.CollectedPickupIds.Count;
                InteractWith(interaction, weight);
                Require(world.CollectedPickupIds.Count == collected, "Repeat inspection duplicated the weight.");
                Require(story.CanBeginSequence(ChapterOneContentBuilder.CellsSequenceId), "Door remained locked after all prerequisites.");
                Require(ids.All(id => !world.IsPointOfInterestDiscovered(id)), "A retired Cells inspection was still recorded.");
                var legacy = GameSaveManager.Clone(after);
                legacy.player.position = new SerializableVector3(new Vector3(0f, 0f, 6f));
                Require(GameSaveManager.Save(legacy) && session.LoadActiveSlot(), "Could not exercise an old-layout save.");
                Require(Vector3.Distance(player.transform.position, new Vector3(0f, 0f, -6f)) < .1f && weight.IsCollected &&
                    ids.All(id => !world.IsPointOfInterestDiscovered(id)),
                    "Old-layout restore stranded the player or changed progression.");
                Require(session.SaveNow() && Object.FindFirstObjectByType<ScenePlayerPlacementBounds>().IsSafe(
                    GameSaveManager.Load(session.ActiveSlotIndex).player.position.ToVector3()), "Safe migrated placement did not persist.");
                yield return WalkTo(player, new Vector3(0f, 0f, -2f));
                var approach = door.GetComponent<StoryActorApproach>();
                Vector3 guardStart = approach.Actor.position;
                var guardPresenter = approach.Actor.GetComponentInChildren<PlayerSpritePresenter>();
                Vector3 cameraToGuard = guardPresenter.Renderer.bounds.center - Camera.main.transform.position;
                Require(Physics.Raycast(Camera.main.transform.position, cameraToGuard.normalized, cameraToGuard.magnitude - .4f,
                    ~0, QueryTriggerInteraction.Ignore) || !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(Camera.main), guardPresenter.Renderer.bounds),
                    "The guard's authored starting point is visible from the Cells camera.");
                InteractWith(interaction, door);
                Require(approach.IsApproaching && !NarrativeSlideshowController.IsPlaying && Time.timeScale == 0f,
                    "The guard did not approach before the first spoken question.");
                bool guardMoved = false;
                double deadline = EditorApplication.timeSinceStartup + 25d;
                while (!DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Guard presentation did not open.");
                    Require(Time.timeScale == 0f && session.IsSavingSuspended, "Guard staging released gameplay or saving too early.");
                    guardMoved |= Vector3.Distance(guardStart, approach.Actor.position) > .05f;
                    yield return null;
                }
                Require(guardMoved && Vector3.Distance(approach.Actor.position, approach.Destination.position) < .02f,
                    "Guard dialogue opened before its authored corridor approach finished.");
                yield return null; yield return null;
                Require(guardPresenter.Renderer.sprite == guardPresenter.AnimationProfile.Sample(PlayerSpriteDirection.Front, false, false, 0),
                    "The arrived guard retained a walking/sideways sprite instead of its front idle.");
                var dialogue = DialogueController.Instance;
                Require(dialogue.ActiveDialogue.Nodes.Count(n => n.type == DialogueNodeType.Line) == 7,
                    "Guard presentation does not contain the revised approved conversation.");
                while (!dialogue.IsCurrentLineComplete) yield return null;
                Require(!NarrativeSlideshowController.IsPlaying && dialogue.View.SpeakerNameText.text == "Kaelo" &&
                    !dialogue.View.VisualNovelRoot.activeSelf,
                    "Guard dialogue still uses the placeholder backdrop or does not show a clean speaker name.");
                deadline = EditorApplication.timeSinceStartup + 90d;
                yield return VerifyDialogueShortcuts(dialogue);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsGuardWorldDialogue.png", 1920, 1080);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsGuardWorldDialogue720.png", 1280, 720);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsGuardWorldDialogueLow.png", 640, 480);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsGuardWorldDialogueWide.png", 2560, 1080);
                for (int i = 0; i < 7; i++)
                {
                    while (!dialogue.IsCurrentLineComplete) yield return null;
                    double canAdvanceAt = EditorApplication.timeSinceStartup + .15d;
                    while (EditorApplication.timeSinceStartup < canAdvanceAt) yield return null;
                    Require(dialogue.View.LineText.text == ChapterOneCellsOpeningBuilder.DepartureLines[i] &&
                        dialogue.View.SpeakerNameText.text == (i == 0 || i == 2 || i == 4 ? "Kaelo" : "Guardia"),
                        "Guard line mismatch at " + i + ": node=" + dialogue.CurrentNode.nodeId +
                        ", speaker=" + dialogue.View.SpeakerNameText.text + ", text=" + dialogue.View.LineText.text);
                    if (i == 6) break;
                    Submit(dialogue.View.AdvanceButton, i % 2 == 0);
                    double lineReadyAt = EditorApplication.timeSinceStartup + .25d;
                    while (EditorApplication.timeSinceStartup < lineReadyAt) yield return null;
                }
                Directory.CreateDirectory(temporary);
                while (string.IsNullOrEmpty(story.LastCommitError))
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Guard departure did not attempt its commit.");
                    Submit(dialogue.View.AdvanceButton, true);
                    yield return null;
                }
                Require(DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && !LoadingScreen.IsLoading &&
                    !story.State.IsSequenceCompleted(ChapterOneContentBuilder.CellsSequenceId) && weight.IsCollected,
                    "Failed guard departure closed the panel, lost the weight or started loading.");
                Directory.Delete(temporary);
                while (DialogueController.IsDialogueActive)
                {
                    Require(EditorApplication.timeSinceStartup < deadline + 12d, "Guard retry did not close its presentation.");
                    Submit(dialogue.View.AdvanceButton, true);
                    yield return null;
                }
                Debug.Log("C1 Cells opening passed: physical motor/collisions, only deposit/grate interactions, protected Weight visible in inventory after reload, " +
                    "failed writes/retry, old-layout restore, Music routing, solid gates/guards and guard departure.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (testKeyboard != null) InputSystem.RemoveDevice(testKeyboard);
                testKeyboard = null;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                AccessibilityRuntimeController.Apply(previousSettings);
            }
        }

        public static void VerifyArrival(GameSaveSession session)
        {
            ChapterOneCellsArtPlayModeChecks.FinishRouteCapture();
            var arenaMusic = Object.FindFirstObjectByType<SceneMusicController>();
            Require(arenaMusic != null && arenaMusic.Loop == AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaTrackPath),
                "Cells music leaked into the Arena, or approved Arena cue is missing.");
            var world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            var story = Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                .Single(point => point.ArrivalId == "arena_entry");
            Require(world.IsPickupCollected(ChapterOneOpeningContentBuilder.WeightId), "Arena arrival lost the protected weight.");
            Require(story.IsSequenceCompleted(ChapterOneContentBuilder.CellsSequenceId), "Guard departure was not completed on arrival.");
            Require(Vector3.Distance(player.transform.position, arrival.transform.position) < 0.3f,
                "Arena player was placed at the wrong arrival.");
            var saved = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(saved.sceneName == "Chapter01_Arena" && saved.customData.All(entry => entry.key != "story.scene.pending_arrival"),
                "Arena arrival did not clear its persisted pending destination.");
            Require(saved.quests.Single(q => q.questId == CellsOpeningDirector.IntroQuestId).state == QuestSaveState.Completed &&
                saved.trackedQuestId == ChapterOneContentBuilder.QuestId, "Cell mission did not close or restore tracking to the chapter quest.");
            Debug.Log("C1 Cells -> Arena real narrative transition passed; no cheat command or forced battle was used.");
        }

        public static void VerifyInitialArrival(GameSaveSession session)
        {
            var start = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                .Single(point => point.ArrivalId == "cells_start");
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var director = Object.FindFirstObjectByType<CellsOpeningDirector>();
            var seat = director.transform.Find("Seated Kaelo Position");
            Require(Vector3.Distance(player.transform.position, seat.position) < 0.3f && !director.IsSeated &&
                Object.FindFirstObjectByType<StoryFlowStateSaveComponent>().IsSequenceCompleted(CellsOpeningDirector.WakeSequenceId),
                "New Game did not release Kaelo beside the bed after the approved waking sequence.");
            Require(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(GameSaveManager.Load(session.ActiveSlotIndex))),
                "New Game did not persist its resolved arrival.");
            MapOcclusionPlayModeChecks.VerifyCells();
        }

        private static IEnumerator VerifyCellsHudAndLegacy(GameSaveSession session, PlayerMotor player)
        {
            var baseline = session.CaptureCurrentStateSnapshot();
            var legacy = GameSaveManager.Clone(baseline);
            legacy.unlockedFlags.RemoveAll(flag => flag == CellsOpeningDirector.OpeningFlag.ToLowerInvariant() ||
                flag == CellsOpeningDirector.MovementLearnedFlag.ToLowerInvariant());
            legacy.customData.RemoveAll(entry => entry.key == "story.flow.completed." + CellsOpeningDirector.WakeSequenceId);
            legacy.quests.RemoveAll(q => q.questId == CellsOpeningDirector.IntroQuestId);
            legacy.player.position = new SerializableVector3(new Vector3(0, .01f, -4.5f));
            Require(GameSaveManager.Save(legacy) && session.LoadActiveSlot(), "Could not load the legacy Cells fixture.");
            double settleAt = EditorApplication.timeSinceStartup + .4d;
            while (EditorApplication.timeSinceStartup < settleAt) yield return null;
            Require(!NarrativeSlideshowController.IsPlaying && !Object.FindFirstObjectByType<CellsOpeningDirector>().IsSeated &&
                Vector3.Distance(player.transform.position, legacy.player.position.ToVector3()) < .15f,
                "A legacy Cells save was forced back onto the bed or replayed the new opening.");
            Require(GameSaveManager.Save(baseline) && session.LoadActiveSlot(), "Could not restore the natural route after the legacy fixture.");
            yield return null;
            var view = Object.FindFirstObjectByType<CellsOpeningDirector>().View;
            Require(view.panel.gameObject.activeInHierarchy && view.titleText.text.Contains("Benvenuto") &&
                view.tutorialText.text == "Usa:" && view.directionLabels[0].text.Contains("avanti"),
                "Initial objective and movement tutorial are not shown after waking.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsTutorial.png", 1920, 1080);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsTutorial720.png", 1280, 720);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsTutorialLow.png", 640, 480);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsTutorialWide.png", 2560, 1080);
            yield return VerifyCellMissionJournal("Esamina il deposito e raccogli il Piccolo peso inciso.", 1, "CellsMissionJournal.png");
            var director = Object.FindFirstObjectByType<CellsOpeningDirector>();
            float elapsed = director.TutorialElapsed;
            var pauseOwner = new GameObject("Tutorial pause probe");
            GameplayTimeCoordinator.Pause(pauseOwner);
            double pausedUntil = EditorApplication.timeSinceStartup + .5d;
            while (EditorApplication.timeSinceStartup < pausedUntil) yield return null;
            Require(Mathf.Abs(director.TutorialElapsed - elapsed) < .01f && !view.panel.gameObject.activeSelf,
                "Tutorial timer advanced while the world was paused.");
            GameplayTimeCoordinator.Resume(pauseOwner); Object.Destroy(pauseOwner);
            double timeout = EditorApplication.timeSinceStartup + 30d;
            while (director.TutorialStep != CellsOpeningDirector.TutorialKind.Interaction)
            { Require(EditorApplication.timeSinceStartup < timeout, "Movement tutorial did not expire after 12 seconds."); yield return null; }
            Require(director.TutorialDuration == 12f && GameSaveManager.Load(session.ActiveSlotIndex).unlockedFlags
                .Contains(CellsOpeningDirector.MovementDismissedFlag), "Movement timeout was not persisted.");
            while (director.TutorialStep != CellsOpeningDirector.TutorialKind.None || !view.noticePanel.gameObject.activeSelf)
            { Require(EditorApplication.timeSinceStartup < timeout, "Interaction tutorial did not expire/show its queued mission notice."); yield return null; }
            Require(GameSaveManager.Load(session.ActiveSlotIndex).unlockedFlags.Contains(CellsOpeningDirector.InteractionDismissedFlag) &&
                view.noticeTitle.text == "Esamina la cella", "Second timeout or mission notification was lost.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsMissionNotice.png", 1920, 1080);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CellsMissionNoticeLow.png", 640, 480);
            Require(session.LoadActiveSlot(), "Could not reload the timed-out tutorials.");
            yield return null; yield return null;
            Require(director.TutorialStep == CellsOpeningDirector.TutorialKind.None && !view.panel.gameObject.activeSelf &&
                !view.noticePanel.gameObject.activeSelf, "Reload replayed a dismissed tutorial or consumed mission notice.");
            Require(GameSaveManager.Save(baseline) && session.LoadActiveSlot(), "Could not restore the natural route after timeout diagnostics.");
            yield return null;
            Debug.Log("CELLS HUD/LEGACY FIXTURE PASSED: old saves retain placement/no intro; both 12-second tutorial timeouts/pause/persistence, queued mission banner and natural route restored.");
        }

        private static IEnumerator VerifyNarrativeSkipBindings()
        {
            var fixture = ScriptableObject.CreateInstance<NarrativeSlideshowDefinition>();
            var prologue = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>("Assets/GameData/Story/Chapter01/Slideshows/Prologue.asset");
            var gamepad = InputSystem.AddDevice<Gamepad>();
            int completed = 0;
            try
            {
                foreach (bool controller in new[] { false, true })
                {
                    fixture.Configure("verify_skip_binding", true, new[] { prologue.Slides[0] });
                    Require(NarrativeSlideshowController.Play(fixture, "", () => completed++), "Could not start the isolated narrative input fixture.");
                    double ready = EditorApplication.timeSinceStartup + .7d;
                    while (EditorApplication.timeSinceStartup < ready) yield return null;
                    if (!controller)
                    {
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("PrologueBoxFinal1080.png", 1920, 1080);
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("PrologueBoxFinalLow.png", 640, 480);
                    }
                    if (controller)
                    {
                        InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.East)); yield return null; yield return null;
                        InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null;
                    }
                    else yield return PressDialogueKey(Key.Escape);
                    double deadline = EditorApplication.timeSinceStartup + 4d;
                    while (NarrativeSlideshowController.IsPlaying)
                    { Require(EditorApplication.timeSinceStartup < deadline, "Cancel did not skip the presentation."); yield return null; }
                    Require(completed == (controller ? 2 : 1) && !Object.FindFirstObjectByType<PauseMenuController>().IsPaused,
                        "Narrative cancel opened the pause menu or completed more than once.");
                }
                fixture.Configure("verify_unskippable_binding", false, new[] { prologue.Slides[0], prologue.Slides[1] });
                Require(NarrativeSlideshowController.Play(fixture, "", () => completed++), "Could not start the unskippable input fixture.");
                double armedAt = EditorApplication.timeSinceStartup + .7d;
                while (EditorApplication.timeSinceStartup < armedAt) yield return null;
                yield return PressDialogueKey(Key.Escape);
                Require(NarrativeSlideshowController.IsPlaying && Object.FindFirstObjectByType<NarrativeSlideshowController>().SlideIndex == 0 &&
                    completed == 2 && !Object.FindFirstObjectByType<PauseMenuController>().IsPaused,
                    "Cancel skipped/advanced an unskippable presentation or opened Pause.");
                NarrativeSlideshowController.CancelForSceneLoad();
                Debug.Log("NARRATIVE SKIP PASSED: Escape and controller Cancel each finish once without opening Pause; an unskippable presentation neither advances nor closes.");
            }
            finally { NarrativeSlideshowController.CancelForSceneLoad(); InputSystem.RemoveDevice(gamepad); Object.Destroy(fixture); }
        }

        private static IEnumerator VerifyDialogueShortcuts(DialogueController dialogue)
        {
            var actions = InputSystem.actions;
            string overrides = actions.SaveBindingOverridesAsJson();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var mouse = InputSystem.AddDevice<Mouse>();
            string node = dialogue.CurrentNode.nodeId;
            bool originalAuto = dialogue.IsAutoPlayEnabled, originalFast = dialogue.IsFastForwardEnabled;
            try
            {
                var arrow = dialogue.View.AdvanceButton.GetComponentInChildren<Text>(true);
                bool seenOn = false, seenOff = false;
                double end = EditorApplication.timeSinceStartup + 1.5d;
                while (EditorApplication.timeSinceStartup < end)
                { seenOn |= arrow.enabled; seenOff |= !arrow.enabled; yield return null; }
                Require(seenOn && seenOff && arrow.text == ">", "Completed dialogue does not show a blinking arrow.");
                yield return PressDialogueKey(Key.L);
                Require(dialogue.IsLogOpen && dialogue.View.LogContent.Contains(ChapterOneCellsOpeningBuilder.DepartureLines[0]),
                    "Keyboard log binding did not open the current conversation log.");
                yield return PressDialogueKey(Key.C); Require(dialogue.IsAutoPlayEnabled != originalAuto, "Keyboard Auto binding did not toggle.");
                yield return PressDialogueKey(Key.C); Require(dialogue.IsAutoPlayEnabled == originalAuto, "Keyboard Auto toggle did not restore.");
                yield return PressDialogueKey(Key.F); Require(dialogue.IsFastForwardEnabled != originalFast, "Keyboard fast forward binding did not toggle.");
                yield return PressDialogueKey(Key.F); Require(dialogue.IsFastForwardEnabled == originalFast, "Keyboard fast forward toggle did not restore.");
                InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.RightShoulder)); yield return null; yield return null;
                Require(dialogue.IsAutoPlayEnabled != originalAuto, "Controller Auto binding did not toggle.");
                InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.RightShoulder)); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
                Require(dialogue.IsAutoPlayEnabled == originalAuto, "Controller Auto toggle did not restore.");
                InputSystem.QueueStateEvent(gamepad, new GamepadState { rightTrigger = 1 }); yield return null; yield return null;
                Require(dialogue.IsFastForwardEnabled != originalFast, "Controller fast forward binding did not toggle.");
                InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState { rightTrigger = 1 }); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
                Require(dialogue.IsFastForwardEnabled == originalFast, "Controller fast forward toggle did not restore.");
                var glyph = dialogue.View.AutoPlayButton.GetComponentInChildren<InputGlyphDisplay>(true);
                Require(glyph.IconImage.sprite.name == InputGlyphCatalog.GetGlyphNameForControlPath("<Gamepad>/rightShoulder"),
                    "Dialogue glyphs did not switch to the last-used controller.");
                InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.RightStick)); yield return null; yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState()); yield return null; yield return null;
                Require(!dialogue.IsLogOpen, "Controller Log binding did not close the log.");
                yield return PressDialogueKey(Key.L); Require(dialogue.IsLogOpen, "Keyboard log could not reopen after switching device.");
                actions.FindAction("Player/DialogueAuto", true).ApplyBindingOverride(0, "<Mouse>/rightButton");
                yield return PressDialogueKey(Key.C); Require(dialogue.IsAutoPlayEnabled == originalAuto, "Old Auto key remained active after rebinding.");
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return null; yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
                Require(dialogue.IsAutoPlayEnabled != originalAuto && glyph.IconImage.sprite.name == InputGlyphCatalog.GetGlyphNameForControlPath("<Mouse>/rightButton"),
                    "Rebound mouse shortcut or its glyph was ignored.");
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); yield return null; yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState()); yield return null; yield return null;
                Require(dialogue.IsAutoPlayEnabled == originalAuto && dialogue.CurrentNode.nodeId == node,
                    "Toggling tools while reading the log advanced the conversation.");
                yield return PressDialogueKey(Key.L); Require(!dialogue.IsLogOpen, "Log did not close after rebinding a tool.");
                Debug.Log("DIALOGUE SHORTCUTS PASSED: blinking arrow, real keyboard/controller action events, mouse rebind with obsolete key ignored, last-device glyphs and current-conversation log; no line skipped.");
            }
            finally
            {
                actions.LoadBindingOverridesFromJson(overrides);
                InputSystem.RemoveDevice(gamepad); InputSystem.RemoveDevice(mouse);
                if (dialogue.IsAutoPlayEnabled != originalAuto) dialogue.ToggleAutoPlay();
                if (dialogue.IsFastForwardEnabled != originalFast) dialogue.ToggleFastForward();
                if (dialogue.IsLogOpen) dialogue.CloseLog();
            }
        }

        private static IEnumerator PressDialogueKey(Key key)
        {
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState()); yield return null; yield return null;
        }

        private static IEnumerator VerifyCellMissionJournal(string description, int visibleObjectives, string capture)
        {
            var menu = Object.FindFirstObjectByType<GameMenuController>();
            menu.OpenGameMenu(); menu.ShowMissionsPanel();
            double timeout = EditorApplication.timeSinceStartup + 5d;
            while (!menu.View.missionsPanel.gameObject.activeInHierarchy || menu.View.missionsPanel.alpha < .99f)
            { Require(EditorApplication.timeSinceStartup < timeout, "Mission journal did not open."); yield return null; }
            var item = menu.View.GetComponentsInChildren<GameMenuQuestListItem>(true)
                .First(i => i.gameObject.activeInHierarchy && i.gameObject.name.EndsWith(CellsOpeningDirector.IntroQuestId));
            while (!item.Button.IsInteractable())
            { Require(EditorApplication.timeSinceStartup < timeout, "Mission journal input remained blocked after its fade."); yield return null; }
            Submit(item.Button, true); yield return null;
            Require(menu.View.questNameText.text == "Esamina la cella" && menu.View.questDescriptionText.text == description &&
                menu.View.questObjectivesContent.GetComponentsInChildren<GameMenuQuestObjectiveItem>().Count(i => i.gameObject.activeInHierarchy) == visibleObjectives,
                "The mission journal did not show the current sequential goal or leaked a future objective.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture(capture, 1920, 1080);
            menu.CloseGameMenu();
            while (GameMenuController.IsAnyOpen || GameplayTimeCoordinator.IsPaused)
            { Require(EditorApplication.timeSinceStartup < timeout, "Mission journal did not return control."); yield return null; }
        }

        private static IEnumerator VerifyVeinsEntrance(GameSaveSession session, PlayerMotor player, PlayerInteraction interaction)
        {
            var follower = Object.FindFirstObjectByType<CompanionFollower>();
            var support = Object.FindObjectsByType<CompanionSupportInteractable>(FindObjectsSortMode.None).Single(s=>s.InteractionId==FirstBattitoLayoutMigration.SupportId);
            var state = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            Require(follower != null && support != null && follower.IsAvailable, "Entrance support/follower is missing.");
            yield return WaitForWorldInteraction();
            yield return ChapterOnePanoramaPlayModeChecks.Capture("VeinsEntrance1080.png", 1920, 1080);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("VeinsEntranceLow.png", 640, 480);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("VeinsEntranceWide.png", 2560, 1080);
            var wall = new GameObject("Temporary follower corner fixture");
            wall.transform.position = new Vector3(1f, .8f, -19.65f);
            var wallCollider = wall.AddComponent<BoxCollider>(); wallCollider.size = new Vector3(1.1f, 1.6f, 1.4f);
            Physics.SyncTransforms();
            try
            {
                foreach (var point in new[] { new Vector3(2f, 0, -21f), new Vector3(2f, 0, -18.3f), new Vector3(0, 0, -18.3f) })
                {
                    var walk = WalkTo(player, point);
                    while (walk.MoveNext())
                    {
                        Require(!wallCollider.bounds.Contains(follower.transform.position + Vector3.up * .8f), "Jonah cut through the corner wall.");
                        yield return walk.Current;
                    }
                }
            }
            finally { Object.Destroy(wall); }
            Require(follower.IsFollowing && follower.Presenter.Renderer.enabled &&
                Vector3.Distance(follower.transform.position, player.transform.position) < 3f, "Jonah did not follow the walked route.");
            Require(follower.GetComponentsInChildren<Collider>().All(c => c.isTrigger), "Follower still blocks Kaelo.");
            Vector3 stopped = follower.transform.position;
            var pauseOwner = new GameObject("Follower pause test");
            GameplayTimeCoordinator.Pause(pauseOwner);
            for (int i = 0; i < 6; i++) yield return null;
            Require(Vector3.Distance(stopped, follower.transform.position) < .001f, "Jonah moved while gameplay was paused.");
            GameplayTimeCoordinator.Resume(pauseOwner); Object.Destroy(pauseOwner);
            yield return WalkTo(player, new Vector3(0, 0, -17.7f));
            var before = session.CaptureCurrentStateSnapshot();
            // Interruption before the lift leaves the barrier closed and releases both save/input locks.
            InteractWith(interaction, support); yield return null;
            Require(support.IsBusy && session.IsSavingSuspended, "Support action did not acquire its save blocker.");
            support.enabled = false; yield return null;
            Require(!support.IsCompleted && !session.IsSavingSuspended && Time.timeScale > 0 && !follower.IsPerformingAction,
                "Interrupted support leaked an input/save lock or completed prematurely.");
            support.enabled = true; yield return WaitForWorldInteraction();
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            string disk = File.ReadAllText(path);
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(temporary);
                InteractWith(interaction, support);
                double deadline = EditorApplication.timeSinceStartup + 10d;
                while (support.IsBusy) { Require(EditorApplication.timeSinceStartup < deadline, "Support failed to finish."); yield return null; }
                Require(support.IsCompleted && support.LastSaveError != null && File.ReadAllText(path) == disk &&
                    !session.IsSavingSuspended && Time.timeScale > 0 && !follower.IsPerformingAction,
                    "Failed final save lost stable support, touched disk or leaked locks.");
            }
            finally { if (Directory.Exists(temporary)) Directory.Delete(temporary); }
            InteractWith(interaction, support);
            Require(support.LastSaveError == null && !support.IsBusy, "Save retry replayed Sostenere or failed.");
            var after = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(after.bronze == before.bronze && JsonUtility.ToJson(after.party) == JsonUtility.ToJson(before.party),
                "Sostenere modified resources, formation, HP or experience.");
            Require(session.LoadActiveSlot() && support.IsCompleted, "Reload lost the stable support.");
            yield return WaitForWorldInteraction();
            Require(!support.IsBusy && !follower.IsPerformingAction, "Reload replayed the gesture.");
            yield return WalkTo(player, new Vector3(0, 0, -14.6f));
            double followDeadline = EditorApplication.timeSinceStartup + 4d;
            while (follower.transform.position.z < -16f)
            { Require(EditorApplication.timeSinceStartup < followDeadline, "Jonah cannot cross the supported beam."); yield return null; }
            yield return ChapterOnePanoramaPlayModeChecks.Capture("VeinsSupportOpen.png", 1920, 1080);
            var natural = GameSaveManager.Load(session.ActiveSlotIndex);
            var legacy = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(natural));
            legacy.player.position = new SerializableVector3(new Vector3(0, 0, -14.6f));
            legacy.customData.RemoveAll(entry => entry.key == "world.exploration.interaction." + support.InteractionId);
            try
            {
                Require(GameSaveManager.Save(legacy) && session.LoadActiveSlot(), "Could not restore legacy entrance fixture.");
                yield return null; yield return null;
                Require(support.IsCompleted && !support.IsBusy && !session.IsSavingSuspended && Time.timeScale > 0,
                    "Legacy save beyond the new obstacle was trapped or replayed the lift.");
            }
            finally { Require(GameSaveManager.Save(natural) && session.LoadActiveSlot(), "Could not restore natural route after legacy fixture."); }
            yield return WaitForWorldInteraction();
            yield return WalkTo(player, new Vector3(0, 0, -14.6f));
            Debug.Log("C1 entrance passed: cardinal route following, pause, same actor, cancelled lift, failed-save retention/retry, resource invariance, reload and both actors crossing.");
        }

        private static IEnumerator WalkTo(PlayerMotor player, Vector3 destination)
        {
            double deadline = EditorApplication.timeSinceStartup + 20d;
            while (Vector3.ProjectOnPlane(destination - player.transform.position, Vector3.up).magnitude > 0.15f)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Blocked walking to " + destination + "; actual " + player.transform.position);
                Vector3 direction = Vector3.ProjectOnPlane(destination - player.transform.position, Vector3.up).normalized;
                Transform camera = Camera.main.transform;
                Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
                Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
                var keys = new List<Key>();
                float horizontal = Vector3.Dot(direction, right);
                float vertical = Vector3.Dot(direction, forward);
                if (horizontal > 0.35f) keys.Add(Key.D);
                if (horizontal < -0.35f) keys.Add(Key.A);
                if (vertical > 0.35f) keys.Add(Key.W);
                if (vertical < -0.35f) keys.Add(Key.S);
                InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(keys.ToArray()));
                Require(player.transform.position.y > -0.4f, "Player fell through the Cells floor.");
                yield return null;
            }
            InputSystem.QueueStateEvent(testKeyboard, new KeyboardState());
            yield return null;
        }

        // The editor smoke runner advances enumerators itself, rather than using StartCoroutine.
        private static IEnumerator Flatten(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    if (CombatController.IsCombatActive)
                    {
                        var deck = Object.FindFirstObjectByType<CombatPanelDeck>();
                        if (deck != null && deck.IsTransitioning) { yield return null; continue; }
                    }
                    IEnumerator current = stack.Peek();
                    if (!current.MoveNext())
                    {
                        (stack.Pop() as IDisposable)?.Dispose();
                        continue;
                    }
                    if (current.Current is IEnumerator child) stack.Push(child);
                    else yield return current.Current;
                }
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            }
        }

        private static void InteractWith(PlayerInteraction interaction, IInteractable target)
        {
            Vector3 facing = Vector3.ProjectOnPlane(target.InteractionTransform.position - interaction.transform.position, Vector3.up);
            if (facing.sqrMagnitude > 0.001f) interaction.transform.rotation = Quaternion.LookRotation(facing);
            Physics.SyncTransforms();
            var selected = interaction.RefreshTarget();
            Require(ReferenceEquals(selected, target), "Normal interaction does not select the reachable target " + target +
                "; selected " + selected + "; available " + target.CanInteract(interaction.gameObject) +
                "; player " + interaction.transform.position + "; target " + target.InteractionTransform.position);
            Require(interaction.TryInteract(), "Normal player interaction rejected " + target);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
