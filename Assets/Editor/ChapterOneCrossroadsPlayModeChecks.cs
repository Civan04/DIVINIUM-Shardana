using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneCrossroadsPlayModeChecks
    {
        private static Keyboard keyboard;
        public static IEnumerator Verify(GameSaveSession session, bool includeShelter = false) => Flatten(VerifyPath(session, includeShelter));
        public static IEnumerator VerifyShelterOnly(GameSaveSession session) => Flatten(ShelterOnly(session));
        public static IEnumerator VerifyMorningOnly(GameSaveSession session) => Flatten(ShelterOnly(session, true));

        internal static IEnumerator WithInput(IEnumerator routine) => Flatten(InputScope(routine));

        private static IEnumerator InputScope(IEnumerator routine)
        {
            var original = GameSettingsStore.Load(); var settings = original.Clone();
            settings.autoAdvanceDialogues = false; settings.autoAdvanceNarrativeSequences = false;
            settings.rememberPreviousCombatCommands = false; settings.rememberLastCombatTarget = false;
            GameSettingsStore.Save(settings);
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            try { yield return routine; }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard); keyboard = null;
                InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                GameSettingsStore.Save(original);
            }
        }

        private static IEnumerator ShelterOnly(GameSaveSession session, bool morning = false)
        {
            var original = GameSettingsStore.Load(); var settings = original.Clone(); settings.autoAdvanceDialogues = false;
            GameSettingsStore.Save(settings);
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            try { yield return morning ? ChapterOneMorningPlayModeChecks.Verify(session) : ChapterOneShelterPlayModeChecks.Verify(session, keyboard); }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard); keyboard = null;
                InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                GameSettingsStore.Save(original);
            }
        }

        private static IEnumerator VerifyPath(GameSaveSession session, bool includeShelter)
        {
            var original = GameSettingsStore.Load(); var settings = original.Clone(); settings.autoAdvanceDialogues = false;
            GameSettingsStore.Save(settings);
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            var before = GameSaveManager.Load(session.ActiveSlotIndex);
            string temporary = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex) + ".tmp";
            try
            {
                Require(before.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()) &&
                    !before.unlockedFlags.Contains(GameProgressFlags.SaDomuFound.ToLowerInvariant()), "Crossroads needs a completed natural panorama, not house progress.");
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "CrossroadsNaturalFixture.json")), JsonUtility.ToJson(before, true));
                var player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return Walk(player, new Vector3(0f, 0f, 41.7f), ChapterOneCrossroadsContentBuilder.ObjectiveId);
                yield return Walk(player, new Vector3(0f, 0f, 46f));
                yield return Walk(player, new Vector3(6.7f, 0f, 46f));
                yield return Interact("Strada per Maimoni chiusa");
                yield return FinishDialogue("gf01_maimoni_closed");
                yield return Push(player, new Vector3(12f, 0f, 46f), 1f);
                Require(player.transform.position.x < 7.8f, "Closed Maimoni was bypassable.");
                yield return Walk(player, new Vector3(-27f, 0f, 46f));
                yield return Walk(player, new Vector3(-31f, 0f, 46f), ChapterOneCrossroadsContentBuilder.SightId);
                Require(!Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOneCrossroadsContentBuilder.FlockId),
                    "Direct house route required the flock inspection.");
                yield return Walk(player, new Vector3(-36.6f, 0f, 46f));
                Directory.CreateDirectory(temporary);
                yield return Interact("Ingresso a Sa domu");
                Require(!LoadingScreen.IsLoading && SceneManager.GetActiveScene().name == "Chapter01_Veins", "Failed travel entered the house.");
                RequireUnchanged(before, GameSaveManager.Load(session.ActiveSlotIndex));
                Directory.Delete(temporary);
                yield return Interact("Ingresso a Sa domu");
                yield return Ready("Chapter01_SaDomu");
                player = Object.FindFirstObjectByType<PlayerMotor>(); session = Object.FindFirstObjectByType<GameSaveSession>();
                Require(Vector3.Distance(player.transform.position, new Vector3(3f, 0f, -4f)) < 0.3f && !Has(GameProgressFlags.SaDomuFound),
                    "Travel had an unsafe arrival or marked discovery before reaching the threshold.");
                var arrival = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(arrival)), "House arrival was not durably cleared.");
                yield return Walk(player, new Vector3(3f, 0f, -1.5f), stopAtDialogue: true);
                yield return Wait(() => DialogueController.IsDialogueActive, "House threshold dialogue did not start.");
                var dialogue = Object.FindFirstObjectByType<DialogueController>();
                Require(dialogue.ActiveDialogue.ConversationId == ChapterOneCrossroadsContentBuilder.DiscoveryId, "Threshold opened the legacy evening.");
                dialogue.AbortDialogue(); yield return Restore(arrival);
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return Walk(player, new Vector3(3f, 0f, -1.5f), stopAtDialogue: true);
                yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.DiscoveryId, temporary);
                Require(Has(GameProgressFlags.SaDomuFound), "Discovery retry did not commit the house flag.");
                session = Object.FindFirstObjectByType<GameSaveSession>();
                var discovered = GameSaveManager.Load(session.ActiveSlotIndex);
                RequireUnchanged(before, discovered);
                Require(Object.FindObjectsByType<WorldRestSiteInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None).All(value => !value.CanInteract(player.gameObject)),
                    "Discovery enabled premature healing.");
                Require(Object.FindObjectsByType<NpcDialogueInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(value => value.DefaultDialogue?.ConversationId == ChapterOneContentBuilder.SaDomuEveningDialogueId)
                    .All(value => !value.gameObject.activeSelf), "Legacy 3D Jonah is still visible at the house.");
                yield return Restore(discovered); yield return Delay(0.8f);
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying, "Discovered house replayed first visit or evening.");
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return Walk(player, new Vector3(3f, 0f, -5.6f));
                yield return Interact("Ritorno al Sentiero degli Stagni"); yield return Ready("Chapter01_Veins");
                player = Object.FindFirstObjectByType<PlayerMotor>();
                Require(Vector3.Distance(player.transform.position, new Vector3(-36f, 0f, 46f)) < 0.3f, "Return from house used the irreversible Veins arrival.");
                yield return Walk(player, new Vector3(-18f, 0f, 46f));
                yield return Walk(player, new Vector3(-18f, 0f, 53f));
                Require(!DialogueController.IsDialogueActive && !Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOneCrossroadsContentBuilder.FlockId),
                    "Skipped flock dialogue was replayed after house discovery.");
                yield return Push(player, new Vector3(-18f, 0f, 56f), 1f);
                Require(player.transform.position.z < 53.8f && !Has(GameProgressFlags.SalinasRouteOpen), "Returning from house removed the flock or opened C2.");
                Require(Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(value => value.GateId == "gf01_salinas_flock").Interact(player.gameObject)
                    == "Il gregge occupa il passaggio per Salinas. Per ora non si passa.",
                    "Flock has no inspectable description.");

                // Separate alternate-order fixture: same natural post-logo save, no injected story outcome.
                yield return Restore(before); player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return Walk(player, new Vector3(0f, 0f, 41.7f), ChapterOneCrossroadsContentBuilder.ObjectiveId);
                yield return Walk(player, new Vector3(0f, 0f, 46f));
                yield return Walk(player, new Vector3(-18f, 0f, 46f));
                yield return Walk(player, new Vector3(-18f, 0f, 52f), stopAtDialogue: true);
                var flockDialogue = Object.FindFirstObjectByType<DialogueController>();
                if (!flockDialogue.IsCurrentLineComplete) Submit(flockDialogue.View.AdvanceButton);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CrossroadsFlockLow.png", 640, 480);
                yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.FlockId);
                session = Object.FindFirstObjectByType<GameSaveSession>(); Require(session.SaveNow(), "Could not save inspected flock.");
                var flockDone = GameSaveManager.Load(session.ActiveSlotIndex); yield return Restore(flockDone); yield return Delay(0.8f);
                Require(!DialogueController.IsDialogueActive, "Completed flock dialogue repeated on reload.");
                player = Object.FindFirstObjectByType<PlayerMotor>();
                yield return Walk(player, new Vector3(-18f, 0f, 46f));
                yield return Walk(player, new Vector3(6.7f, 0f, 46f));
                yield return Interact("Strada per Maimoni chiusa"); yield return FinishDialogue("gf01_maimoni_closed");
                yield return Walk(player, new Vector3(-27f, 0f, 46f));
                yield return Walk(player, new Vector3(-31f, 0f, 46f), stopAtDialogue: true);
                yield return Delay(0.6f);
                var house = GameObject.Find("Casa sullo stagno - esterno provvisorio");
                var visible = Camera.main.WorldToViewportPoint(house.transform.position + Vector3.up);
                var rig = Camera.main.GetComponent<ZoneCameraController>();
                Debug.Log("House sight camera: viewport=" + visible + ", camera=" + Camera.main.transform.position +
                    ", profile=" + rig.ActiveProfile.name + ", obstructed=" + rig.IsViewObstructed);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CrossroadsHouseSightDiagnostic.png");
                Require(visible.z > 0f && visible.x > 0.05f && visible.x < 0.95f && visible.y > 0.1f && visible.y < 0.95f,
                    "House sight dialogue started outside the camera view.");
                var sightDialogue = Object.FindFirstObjectByType<DialogueController>();
                Require(sightDialogue.ActiveDialogue?.ConversationId == ChapterOneCrossroadsContentBuilder.SightId, "Wrong sight trigger.");
                if (!sightDialogue.IsCurrentLineComplete) Submit(sightDialogue.View.AdvanceButton);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CrossroadsHouseSight.png");
                yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.SightId);
                yield return Walk(player, new Vector3(-36.6f, 0f, 46f));
                yield return Interact("Ingresso a Sa domu"); yield return Ready("Chapter01_SaDomu");
                yield return Walk(Object.FindFirstObjectByType<PlayerMotor>(), new Vector3(3f, 0f, -1.5f), stopAtDialogue: true);
                yield return FinishDialogue(ChapterOneCrossroadsContentBuilder.DiscoveryId);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CrossroadsHouseArrival.png");
                RequireUnchanged(before, GameSaveManager.Load(before.slotIndex));
                Require(Has(GameProgressFlags.SaDomuFound) && !Has(GameProgressFlags.FastTravelUnlocked) && !Has(GameProgressFlags.SalinasRouteOpen),
                    "Alternate order skipped discovery or advanced morning/fast travel.");
                Debug.Log("C1 crossroads passed: natural post-logo fixture, WASD/collisions, Maimoni closed, direct house without flock, actual sight trigger, failed travel/retry, safe arrivals/return, interrupted discovery/load, End rollback/retry, no repeat visit or late flock, alternate inspection order, unchanged HP/EXP/inventory/Bronze/day/quests and no evening/C2/fast travel.");
                if (includeShelter)
                    yield return ChapterOneShelterPlayModeChecks.Verify(Object.FindFirstObjectByType<GameSaveSession>(), keyboard);
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (keyboard != null) InputSystem.RemoveDevice(keyboard); keyboard = null;
                InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                GameSettingsStore.Save(original);
            }
        }

        private static bool Has(string flag) => Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(flag);
        private static void RequireUnchanged(GameSaveData before, GameSaveData after)
        {
            Require(after != null && after.bronze == before.bronze && JsonUtility.ToJson(after.party) == JsonUtility.ToJson(before.party) &&
                after.inventory.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.inventory.Select(value => JsonUtility.ToJson(value))) &&
                after.quests.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.quests.Select(value => JsonUtility.ToJson(value))) &&
                after.customData.Where(value => value.key.StartsWith("world.environment.")).Select(value => value.key + "=" + value.value).OrderBy(value => value)
                    .SequenceEqual(before.customData.Where(value => value.key.StartsWith("world.environment.")).Select(value => value.key + "=" + value.value).OrderBy(value => value)),
                "Crossroads/discovery changed HP, rewards, quest or story day.");
        }
        internal static IEnumerator Interact(string name)
        {
            var interaction = Object.FindFirstObjectByType<PlayerInteraction>();
            yield return Delay(0.15f);
            Require((interaction.RefreshTarget() as Component)?.name == name, "Wrong interaction target: " + (interaction.CurrentTarget as Component)?.name + " instead of " + name);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Delay(0.2f);
        }
        private static IEnumerator FinishDialogue(string id, string blockedTemporary = null)
        {
            yield return Wait(() => DialogueController.IsDialogueActive, "Expected dialogue did not start: " + id);
            var controller = Object.FindFirstObjectByType<DialogueController>();
            Require(controller.ActiveDialogue.ConversationId == id, "Wrong conversation instead of " + id);
            bool failed = false;
            double deadline = EditorApplication.timeSinceStartup + 25d;
            while (DialogueController.IsDialogueActive)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Dialogue did not finish: " + id);
                if (!controller.IsCurrentLineComplete) Submit(controller.View.AdvanceButton);
                Canvas.ForceUpdateCanvases();
                Require(controller.View.LineText.cachedTextGenerator.characterCountVisible >= controller.View.LineText.text.TrimEnd().Length,
                    "Clipped crossroads line.");
                bool last = controller.CurrentNode?.nextNodeId == "end";
                if (last && blockedTemporary != null && !failed) Directory.CreateDirectory(blockedTemporary);
                Submit(controller.View.AdvanceButton); yield return Delay(0.12f);
                if (controller.LastCommitError != null && blockedTemporary != null && !failed)
                {
                    Require(!Has(GameProgressFlags.SaDomuFound) && !GameSaveManager.Load(Object.FindFirstObjectByType<GameSaveSession>().ActiveSlotIndex)
                        .unlockedFlags.Contains(GameProgressFlags.SaDomuFound.ToLowerInvariant()), "Failed End leaked discovery.");
                    Require(DialogueController.IsDialogueActive, "Failed discovery closed its retry UI.");
                    Directory.Delete(blockedTemporary); failed = true;
                }
            }
            Require(blockedTemporary == null || failed, "Discovery I/O failure was not exercised.");
            yield return Wait(() => PlayerInputReader.CanReadGameplayInput, "Dialogue did not return control.");
        }
        internal static IEnumerator Walk(PlayerMotor player, Vector3 destination, string expectedDialogue = null, bool stopAtDialogue = false)
        {
            double deadline = EditorApplication.timeSinceStartup + 30d;
            while (Vector3.ProjectOnPlane(destination - player.transform.position, Vector3.up).magnitude > 0.18f)
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Blocked walking to " + destination + "; actual " + player.transform.position);
                if (DialogueController.IsDialogueActive)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    if (stopAtDialogue) yield break;
                    Require(expectedDialogue != null, "Unexpected dialogue on route.");
                    yield return FinishDialogue(expectedDialogue); expectedDialogue = null; continue;
                }
                MoveTowards(player, destination); Require(player.transform.position.y > destination.y - 0.4f, "Player fell from crossroads/house ground."); yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            if (expectedDialogue != null) yield return FinishDialogue(expectedDialogue);
        }
        internal static IEnumerator Push(PlayerMotor player, Vector3 destination, float seconds)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < deadline) { MoveTowards(player, destination); yield return null; }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
        }
        internal static void MoveTowards(PlayerMotor player, Vector3 destination, bool running = false)
        {
            var direction = Vector3.ProjectOnPlane(destination - player.transform.position, Vector3.up).normalized;
            var keys = new List<Key>();
            float horizontal = Vector3.Dot(direction, player.MovementInputRight);
            float vertical = Vector3.Dot(direction, player.MovementInputForward);
            if (horizontal > 0.35f) keys.Add(Key.D); if (horizontal < -0.35f) keys.Add(Key.A);
            if (vertical > 0.35f) keys.Add(Key.W); if (vertical < -0.35f) keys.Add(Key.S);
            if (running) keys.Add(Key.LeftShift);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
        }
        internal static void StopMovement() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        internal static IEnumerator AdvanceDialogueInput()
        {
            var action=InputSystem.actions.FindAction("Player/Interact",true);
            var control=System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<UnityEngine.InputSystem.Controls.KeyControl>(action.controls),c=>c.device==keyboard);
            Require(control!=null,"The test keyboard has no bound dialogue advance control.");
            int frame=Time.frameCount;InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Wait(()=>Time.frameCount>frame,"Player loop stalled before dialogue input.");
            frame=Time.frameCount;InputSystem.QueueStateEvent(keyboard,new KeyboardState(control.keyCode));
            yield return Wait(()=>Time.frameCount>frame,"Player loop stalled during dialogue input.");
            frame=Time.frameCount;InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Wait(()=>Time.frameCount>frame,"Player loop stalled after dialogue input.");yield return Delay(.12f);
        }
        internal static IEnumerator Restore(GameSaveData snapshot)
        {
            var previous = Object.FindFirstObjectByType<GameSaveSession>();
            Require(GameSaveManager.Save(snapshot) && GameSaveSession.QueueRestoreForNextScene(snapshot), "Cannot restore crossroads fixture.");
            LoadingScreen.LoadScene(snapshot.sceneName); yield return null;
            yield return Wait(() => !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady && Object.FindFirstObjectByType<GameSaveSession>() != previous, "Restore timed out.", 30d);
        }
        private static IEnumerator Ready(string scene) => Wait(() => SceneManager.GetActiveScene().name == scene &&
            !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady, "Travel did not arrive at " + scene, 30d);
        internal static void Submit(Button button)
        {
            Require(button.isActiveAndEnabled && button.interactable, "Dialogue control is unavailable.");
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }
        internal static IEnumerator Delay(float seconds)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
        }
        internal static IEnumerator Wait(Func<bool> condition, string message, double seconds = 15d)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (!condition()) { Require(EditorApplication.timeSinceStartup < deadline, message); yield return null; }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static IEnumerator Flatten(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    var current = stack.Peek();
                    if (!current.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current.Current is IEnumerator child) stack.Push(child); else yield return current.Current;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
        }
    }
}
