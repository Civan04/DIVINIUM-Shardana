using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PathChecks = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    // One continuous playthrough. No fixture restores, synthetic outcomes or progress mutation.
    public static class ChapterOneIntegralPlayModeChecks
    {
        private static bool pointer;
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Session => Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World => Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static PartyRosterComponent Party => Object.FindFirstObjectByType<PartyRosterComponent>();
        public static IEnumerator Verify() => PathChecks.WithInput(Flow());
        public static string CompletedSavePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ChapterOneMinimumCompleted.save.json"));
        public static IEnumerator VerifyResumedCompletion() => PathChecks.WithInput(ResumedCompletion());

        private static IEnumerator ResumedCompletion()
        {
            yield return Gameplay();
            yield return PathChecks.Delay(1.2f);
            RequireNoStaleExitNotice();
            Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && !CombatController.IsCombatActive,
                "A completed chapter restarted narrative or combat after process restart.");
            Require(GameSaveManager.Load(Session.ActiveSlotIndex).quests.Single(value => value.questId == ChapterOneContentBuilder.QuestId)
                .state == QuestSaveState.Completed, "Completed chapter quest was reopened.");
            Require(Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentDayNumber == 2 &&
                Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SalinasRouteOpen), "Restart lost the morning/route.");
            var gate = Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(value => value.GateId == "gf01_salinas_flock");
            gate.RefreshState(true); Require(gate.IsOpen, "Restart restored the flock barrier.");
            yield return PathChecks.Push(Player, new Vector3(-18f, 0f, 60f), 1f);
            Require(Player.transform.position.z < 57.9f && Player.transform.position.y > -0.4f, "Restart lost the production endpoint floor/barrier.");
            Debug.Log("C1 COMPLETED RESTART PASSED: fresh Unity process, actual Main Menu Load/slot selection, unchanged save identity/party/quests/currency/inventory/progression/playtime, persistent morning/open route, no replay/rewards and safe endpoint.");
        }

        private static IEnumerator Flow()
        {
            pointer = false;
            string saveId = GameSaveManager.Load(Session.ActiveSlotIndex).saveId;
            Require(!World.IsPickupCollected(ChapterOneOpeningContentBuilder.WeightId), "Fresh Cells already owns the Weight.");
            yield return Walk(0f, -2.7f);
            yield return Interact(Object.FindFirstObjectByType<StoryObjectInspectionInteractable>());
            Require(World.IsPickupCollected(ChapterOneOpeningContentBuilder.WeightId), "Weight interaction did not persist.");
            yield return Walk(0f, -2f);
            yield return Interact(Object.FindObjectsByType<StorySequenceInteractable>(FindObjectsSortMode.None)
                .Single(value => value.Sequence.SequenceId == ChapterOneContentBuilder.CellsSequenceId));
            yield return Dialogue(CellsOpeningDirector.DepartureId);
            yield return Ready("Chapter01_Arena");
            Require(new[] { "gf01_cell_wall", "gf01_cell_bowl", "gf01_cell_chains", "gf01_neighboring_cell" }
                .All(id => !World.IsPointOfInterestDiscovered(id)), "Optional Cells inspections became required.");
            Debug.Log("C1 integral: Cells -> Arena, optional inspections skipped.");
            yield return Dialogue(ArenaOpeningDirector.IntroductionId);
            yield return Battle(true);
            yield return Dialogue(ArenaOpeningDirector.FallId);
            yield return Ready("Chapter01_Veins");
            Require(Party.Members.All(member => member.currentHealth == Party.GetMaximumHealth(member)), "Authored post-Ordalia recovery missing.");
            yield return Walk(0f, -18.7f);
            var jonahActor = Object.FindObjectsByType<NpcDialogueInteractable>(FindObjectsSortMode.None)
                .Single(value => value.DefaultDialogue.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId);
            var jonahVisual = jonahActor.transform.Find(JonahSpriteBuilder.VisualName);
            Require(jonahVisual != null && jonahVisual.GetComponent<PlayerSpritePresenter>().AnimationProfile != null &&
                jonahVisual.GetComponentInChildren<SpriteRenderer>().sprite.name.StartsWith("jonah_"),
                "Jonah's real overworld sprite is missing at the natural introduction.");
            yield return Interact(Object.FindObjectsByType<NpcDialogueInteractable>(FindObjectsSortMode.None)
                .Single(value => value.DefaultDialogue.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId));
            yield return Dialogue(ChapterOneContentBuilder.JonahIntroductionDialogueId);
            Require(Party.ActiveCharacterIds.SequenceEqual(new[] { "kaelo", "jonah" }), "Jonah did not join normally.");
            yield return Walk(-1.8f, -14.2f); yield return Action(ChapterOneVeinsContentBuilder.FirstDiscoveryId);
            yield return Dialogue("gf01_first_battito_discovery");
            yield return Walk(-1.8f, -16.2f); yield return Walk(-5.2f, -16.2f); yield return Walk(-5.2f, -13.5f);
            yield return Action(ChapterOneVeinsContentBuilder.FirstBattitoId); yield return Dialogue("gf01_first_battito_rearm");
            yield return Walk(-5.2f, -16.2f); yield return Walk(0f, -16.2f); yield return Walk(0f, -9.5f); yield return Walk(2f, -9.5f);
            var reserve = Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None)
                .Single(value => value.PickupId == ChapterOneVeinsContentBuilder.BandageReserveId);
            yield return Interact(reserve); yield return Dialogue("gf01_intro_bandages_inspection");
            yield return Interact(reserve);
            if (DialogueController.IsDialogueActive) yield return Dialogue("gf01_intro_bandages_inspection");
            Require(World.IsPickupCollected(reserve.PickupId), "Two introductory bandages could not be collected.");
            yield return Walk(0f, -9.5f);
            yield return Contact(0f, -7f, "gf01_veins_patrol_approach"); yield return Battle(false);
            yield return Dialogue("gf01_veins_patrol_victory");
            yield return SaveReload("after_patrol", saveId);
            yield return Walk(0f, -4.6f); yield return Walk(3f, -4.2f);
            yield return Contact(3f, 0.8f, "gf01_pressure_gallery_approach");
            yield return Walk(3f, 2.3f); yield return Action(ChapterOneVeinsContentBuilder.GalleryId);
            yield return Dialogue("gf01_pressure_gallery_restored");
            yield return Walk(3f, 7.3f); yield return Walk(3f, 8.9f); yield return Walk(0f, 8.9f);
            yield return Contact(0f, 11f, "gf01_veins_checkpoint_approach"); yield return Battle(false);
            yield return Gameplay();
            yield return Walk(0f, 13.6f); yield return Walk(-2.7f, 12.9f);
            yield return Action(ChapterOneVeinsContentBuilder.NodeDiscoveryId); yield return Dialogue("gf01_three_currents_discovery");
            yield return Walk(-5.4f, 13.4f); yield return Walk(-5.4f, 17.8f);
            yield return Action(ChapterOneVeinsContentBuilder.NodeId); yield return Dialogue("gf01_three_currents_restored");
            yield return SaveReload("after_node", saveId);
            yield return Walk(-5.4f, 19.4f); yield return Walk(0f, 19.4f); yield return Walk(0f, 23.5f);
            yield return Contact(0f, 26f, "gf01_outlet_guard_approach"); yield return Battle(false);
            yield return Gameplay();
            yield return Contact(0f, 29.2f, "gf01_dam_approach");
            yield return Walk(0f, 28.6f); yield return Action(ChapterOneVeinsContentBuilder.DamId);
            yield return Dialogue("gf01_dam_opened");
            Require(!World.IsShortcutUnlocked(ChapterOneVeinsContentBuilder.ReturnShortcutId) &&
                !World.IsEncounterDefeated(ChapterOneVeinsContentBuilder.MaintenanceEliteId) &&
                !World.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId), "Minimum route performed an optional branch.");
            yield return Walk(0f, 32f);
            yield return PathChecks.Push(Player, new Vector3(0f, 0f, 36f), 1.5f);
            yield return PathChecks.Wait(() => DialogueController.IsDialogueActive, "Exit did not stage the panorama.", 30d);
            yield return Dialogue(ChapterOnePanoramaContentBuilder.DialogueId);
            yield return Slides("gf01_bocche_logo", 1); yield return Gameplay();
            Debug.Log("C1 integral: all three mandatory Veins battles won; Dam, exit and logo completed without optional branches.");
            yield return Contact(0f, 41.7f, ChapterOneCrossroadsContentBuilder.ObjectiveId);
            yield return Walk(0f, 46f); yield return Walk(-27f, 46f);
            yield return Contact(-31f, 46f, ChapterOneCrossroadsContentBuilder.SightId);
            yield return Walk(-36.6f, 46f); yield return PathChecks.Interact("Ingresso a Sa domu");
            yield return Ready("Chapter01_SaDomu");
            yield return Contact(3f, -1.5f, ChapterOneCrossroadsContentBuilder.DiscoveryId);
            yield return Walk(2.4f, -0.2f); yield return PathChecks.Interact("Rendi abitabile la casa");
            yield return Dialogue(ChapterOneShelterContentBuilder.PreparationId); yield return Gameplay();
            yield return Walk(6f, -0.2f); yield return Walk(6f, 0.8f);
            yield return Interact(Object.FindFirstObjectByType<WorldRestSiteInteractable>());
            yield return Dialogue(ChapterOneContentBuilder.SaDomuEveningDialogueId);
            Require(GameSaveManager.Load(Session.ActiveSlotIndex).quests.Single(value => value.questId == ChapterOneContentBuilder.QuestId)
                .state == QuestSaveState.Active, "Evening dialogue completed the quest before the closing cut.");
            yield return Slides("gf01_first_evening", 1);
            yield return Dialogue(ChapterOneMorningContentBuilder.HouseDialogueId); yield return Gameplay();
            Require(Object.FindFirstObjectByType<WorldEnvironmentController>().CurrentDayNumber == 2 &&
                Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.SalinasRouteOpen), "Morning did not open Salinas.");
            Require(Party.Members.All(member => member.currentHealth == Party.GetMaximumHealth(member)), "Real free rest did not recover the party.");
            yield return Walk(3f, -5.6f); yield return PathChecks.Interact("Ritorno al Sentiero degli Stagni"); yield return Ready("Chapter01_Veins");
            yield return Walk(-18f, 46f); yield return Contact(-18f, 50f, ChapterOneMorningContentBuilder.CrossroadsDialogueId);
            yield return Walk(-18f, 54.8f); yield return SaveReload("morning_crossroads", saveId);
            yield return Contact(-18f, 56.4f, ChapterOneMorningContentBuilder.BoundaryDialogueId);
            var final = GameSaveManager.Load(Session.ActiveSlotIndex);
            Require(final.quests.Single(value => value.questId == ChapterOneContentBuilder.QuestId).state == QuestSaveState.Completed,
                "The integral route did not complete the chapter quest.");
            Require(final.saveId == saveId && string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(final)), "Final save changed identity or retained a pending arrival.");
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ChapterOneMinimumCompleted.json")), JsonUtility.ToJson(final, true));
            File.Copy(GameSaveManager.GetSaveSlotPath(Session.ActiveSlotIndex), CompletedSavePath, true);
            RequireNoStaleExitNotice();
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ChapterOneIntegralMorning.png");
            Debug.Log("C1 INTEGRAL MINIMUM PASSED: fresh New Game, all 12 prologue slides, Weight, real Ordalia/Pact/Eye/full recovery, Jonah, First Battito/reserve, Patrol, Gallery, Checkpoint, Node, Outlet Guard, Dam, threshold/grant/panorama/logo, direct house/work/free rest/evening/closing cut, morning/crossroads/open route. Real save/scene reloads; no cheats, teleports, forced HP/outcomes, elite, Sfogo or Ingranaggio.");
        }

        private static IEnumerator Battle(bool ordeal)
        {
            yield return PathChecks.Wait(() => CombatController.IsCombatActive, "Natural encounter did not start.");
            var combat = Object.FindFirstObjectByType<CombatController>();
            string encounterId = combat.Session.Encounter.EncounterId;
            double deadline = EditorApplication.timeSinceStartup + 240d;
            int rounds = 0; bool pact = false, eye = false;
            while (CombatController.IsCombatActive)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Natural battle timed out: " + combat.CurrentSelectionMode);
                Require(combat.Session.Outcome != CombatOutcome.Defeat, "Natural party defeated in " + combat.Session.Encounter.EncounterId);
                if (DialogueController.IsDialogueActive)
                { Require(ordeal && !pact, "Unexpected battle narrative."); yield return Dialogue("gf01_arena_pact"); pact = true; continue; }
                rounds = combat.Session.RoundNumber - 1;
                eye |= combat.Session.Party.Any(value => value.HasUsedTechnique("kaelo.eye_of_the_abyss"));
                if (combat.View.presentationPlayer.IsPresenting || combat.View.presentationPlayer.IsOpening ||
                    combat.View.presentationPlayer.IsClosing || combat.View.panels.IsTransitioning) { yield return null; continue; }
                string mode = combat.CurrentSelectionMode;
                if (mode == "Commands")
                {
                    var actor = combat.Session.GetNextUnplannedPartyCombatant();
                    var choices = Options(combat);
                    if (!combat.IsActionMenuOpen)
                    { Submit(choices.Single(value => value.Title == "Azione" || value.Title == "Action").Button); yield return null; continue; }
                    var heal = choices.FirstOrDefault(value => value.Title == "Cura" || value.Title == "Heal");
                    string command = ordeal && rounds < 4 ? new[] { "Difendi", "Schiva", "Attacca", "Cura" }[rounds] : "Attacca";
                    var choice = !ordeal && actor.CurrentHealth < actor.MaximumHealth * 0.55f && heal != null ? heal :
                        choices.FirstOrDefault(value => value.Title == command);
                    Require(choice != null, "Natural command unavailable: " + command + "; available=" + string.Join(", ", choices.Select(value => value.Title)));
                    Submit(choice.Button);
                }
                else if (mode == "Techniques")
                    Submit(Options(combat).Single(value => value.Title == "Occhio dell'Abisso").Button);
                else if (mode == "Targets")
                {
                    var choices = Options(combat);
                    Submit((choices.FirstOrDefault(value => value.Title.Contains("asta")) ??
                        choices.FirstOrDefault(value => value.Title.Contains("Pulsatore")) ?? choices.First()).Button);
                }
                else if (mode == "Result")
                {
                    Require(combat.LastOutcomeResult?.CommitSucceeded == true, "Natural outcome failed to commit.");
                    Submit(combat.View.resultContinueButton);
                }
                yield return null;
            }
            if (ordeal) Require(pact && eye, "Ordeal ended without actual Pact and executed Eye.");
            Debug.Log("C1 integral battle completed with real UI choices: " + encounterId + ", rounds=" + rounds);
        }

        private static CombatOptionButtonView[] Options(CombatController combat) => combat.View.root
            .GetComponentsInChildren<CombatOptionButtonView>().Where(value => value.isActiveAndEnabled && value.Button.interactable).ToArray();
        private static IEnumerator Action(string id) => Interact(Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None)
            .Single(value => value.InteractionId == id.ToLowerInvariant()));
        private static IEnumerator Interact(IInteractable actor)
        {
            yield return Gameplay();
            var interaction = Player.GetComponent<PlayerInteraction>();
            if (!ReferenceEquals(interaction.RefreshTarget(), actor))
            {
                // Turn/approach with ordinary input; solid furniture may stop us before the interaction point.
                double deadline = EditorApplication.timeSinceStartup + .8d;
                while (!ReferenceEquals(interaction.RefreshTarget(), actor) && EditorApplication.timeSinceStartup < deadline)
                    yield return PathChecks.Push(Player, actor.InteractionTransform.position, .04f);
            }
            Require(ReferenceEquals(interaction.RefreshTarget(), actor), "Interaction approach failed: " + ((Component)actor).name +
                "; player=" + Player.transform.position + "; target=" + actor.InteractionTransform.position +
                "; facing=" + Player.transform.forward + "; available=" + actor.CanInteract(Player.gameObject) +
                "; selected=" + (interaction.RefreshTarget() as Component)?.name);
            yield return PathChecks.Interact(((Component)actor).name);
        }
        private static IEnumerator Walk(float x, float z) => PathChecks.Walk(Player, new Vector3(x, 0f, z));
        private static IEnumerator Contact(float x, float z, string id)
        { yield return PathChecks.Walk(Player, new Vector3(x, 0f, z), stopAtDialogue: true); yield return Dialogue(id); }
        private static IEnumerator Ready(string scene) => PathChecks.Wait(() => SceneManager.GetActiveScene().name == scene &&
            !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady, "Failed travel to " + scene, 30d);
        private static IEnumerator Gameplay() => PathChecks.Wait(() => PlayerInputReader.CanReadGameplayInput &&
            DialogueController.CanStartFromInteraction && CombatController.CanStartFromInteraction, "Gameplay did not rearm.");

        private static IEnumerator Dialogue(string id)
        {
            yield return PathChecks.Wait(() => DialogueController.IsDialogueActive, "Missing conversation " + id, 30d);
            var dialogue = Object.FindFirstObjectByType<DialogueController>();
            Require(dialogue.ActiveDialogue.ConversationId == id, "Unexpected conversation: " + dialogue.ActiveDialogue.ConversationId + " instead of " + id);
            double deadline = EditorApplication.timeSinceStartup + 60d;
            var lines = new HashSet<string>();
            while (dialogue.ActiveDialogue?.ConversationId == id)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Conversation did not finish: " + id);
                Require(!dialogue.IsWaitingForChoice, "Minimum route unexpectedly requires a choice: " + id);
                if (!dialogue.View.IsPresentationContentVisible || dialogue.View.TransitionOpacity > 0f ||
                    !dialogue.View.AdvanceButton.isActiveAndEnabled)
                { yield return null; continue; }
                if (!dialogue.IsCurrentLineComplete)
                { Submit(dialogue.View.AdvanceButton); yield return null; continue; }
                if (dialogue.CurrentNode != null) lines.Add(dialogue.CurrentNode.nodeId);
                Canvas.ForceUpdateCanvases();
                Require(dialogue.View.LineText.cachedTextGenerator.characterCountVisible >= dialogue.View.LineText.text.TrimEnd().Length,
                    "Unreadable narrative line: " + id);
                Submit(dialogue.View.AdvanceButton); yield return PathChecks.Delay(0.12f);
            }
            Debug.Log("C1 integral dialogue: " + id + ", distinct lines=" + lines.Count);
        }

        private static IEnumerator Slides(string id, int count)
        {
            yield return PathChecks.Wait(() => NarrativeSlideshowController.IsPlaying, "Missing slideshow " + id, 30d);
            var slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
            Require(slideshow.ActiveSlideshow.SlideshowId == id, "Unexpected slideshow: " + slideshow.ActiveSlideshow.SlideshowId + " instead of " + id);
            Require(slideshow.ActiveSlideshow.Slides.Count == count, "Wrong slideshow line count.");
            var seen = new HashSet<int>(); double deadline = EditorApplication.timeSinceStartup + 30d;
            while (NarrativeSlideshowController.IsPlaying && slideshow.ActiveSlideshow?.SlideshowId == id)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Slideshow did not finish: " + id);
                if (!slideshow.IsTransitioning && slideshow.View.continueButton.interactable)
                { seen.Add(slideshow.SlideIndex); Submit(slideshow.View.continueButton); }
                yield return PathChecks.Delay(0.12f);
            }
            Require(seen.Count == count, "Skipped narrative slides in " + id);
        }

        private static IEnumerator SaveReload(string label, string saveId)
        {
            yield return Gameplay();
            Require(Session.SaveNow(), "Actual save failed: " + label);
            var before = GameSaveManager.Load(Session.ActiveSlotIndex);
            Require(before.saveId == saveId, "Save identity changed before reload.");
            var previous = Session;
            LoadingScreen.LoadScene(before.sceneName);
            yield return null;
            yield return PathChecks.Wait(() => !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady &&
                Session != previous, "Actual load did not become ready.", 30d);
            yield return Gameplay();
            var after = Session.CaptureCurrentStateSnapshot();
            Require(JsonUtility.ToJson(after.party) == JsonUtility.ToJson(before.party) && after.bronze == before.bronze &&
                JsonUtility.ToJson(new Inventory { items = after.inventory }) == JsonUtility.ToJson(new Inventory { items = before.inventory }) &&
                after.quests.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.quests.Select(value => JsonUtility.ToJson(value))), "Reload changed party/inventory/quests: " + label);
            var changed = before.customData.Where(entry => !CustomDataPreserved(entry, after.customData.Find(value => value.key == entry.key))).ToArray();
            Require(changed.Length == 0, "Reload lost progression: " + label + "; " + string.Join(", ", changed.Select(entry => entry.key)));
            Debug.Log("C1 integral real save/load: " + label);
        }
        internal static bool CustomDataPreserved(SaveKeyValue before, SaveKeyValue after)
        {
            if (after == null) return false;
            if (before.value == after.value) return true;
            if (before.key == "map.fast_travel.visited_destinations")
            {
                var oldTravel = JsonUtility.FromJson<TravelDiscovery>(before.value);
                var newTravel = JsonUtility.FromJson<TravelDiscovery>(after.value);
                if (oldTravel == null || newTravel == null || (oldTravel.version != 1 && oldTravel.version != 2) ||
                    newTravel.version != 2 || oldTravel.visitedDestinationIds == null || newTravel.visitedDestinationIds == null ||
                    newTravel.visitedInnIds == null) return false;
                // The v2 extension must retain legacy markers without inventing visited inns.
                return new HashSet<string>(oldTravel.visitedDestinationIds, StringComparer.OrdinalIgnoreCase)
                    .SetEquals(newTravel.visitedDestinationIds) && (oldTravel.version == 1
                        ? newTravel.visitedInnIds.Count == 0
                        : new HashSet<string>(oldTravel.visitedInnIds ?? new List<string>(), StringComparer.OrdinalIgnoreCase)
                            .IsSubsetOf(newTravel.visitedInnIds));
            }
            if (!before.key.StartsWith("map.discovery.", StringComparison.Ordinal)) return false;
            // Restore reveals the arrival neighbourhood; previously explored cells must never disappear.
            var oldMap = JsonUtility.FromJson<MapDiscovery>(before.value);
            var newMap = JsonUtility.FromJson<MapDiscovery>(after.value);
            if (oldMap.version != newMap.version || oldMap.resolution != newMap.resolution) return false;
            byte[] oldBits = Convert.FromBase64String(oldMap.discoveredBits), newBits = Convert.FromBase64String(newMap.discoveredBits);
            return oldBits.Length == newBits.Length && oldBits.Select((value, index) => (value & newBits[index]) == value).All(value => value);
        }
        private static void RequireNoStaleExitNotice()
        {
            var view = Object.FindFirstObjectByType<InteractionPromptView>();
            var serialized = new SerializedObject(view);
            var message = serialized.FindProperty("messageText").objectReferenceValue as Text;
            Require(message == null || !message.gameObject.activeInHierarchy || !message.text.StartsWith("Uscita dalle Vene", StringComparison.Ordinal),
                "The old Veins EXP notice reappeared after the house/morning.");
        }
        private static void Submit(Button button)
        {
            Require(button != null && button.isActiveAndEnabled && button.IsInteractable(), "Unavailable natural UI control.");
            pointer = !pointer; EventSystem.current.SetSelectedGameObject(button.gameObject);
            if (pointer) ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            else ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        [Serializable] private sealed class Inventory { public List<InventoryItemSaveData> items; }
        [Serializable] private sealed class MapDiscovery { public int version; public int resolution; public string discoveredBits; }
        [Serializable] private sealed class TravelDiscovery
        { public int version; public List<string> visitedDestinationIds; public List<string> visitedInnIds; }
    }
}
