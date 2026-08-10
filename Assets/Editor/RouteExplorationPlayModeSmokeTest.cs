using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class RouteExplorationPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.route_exploration_smoke.running";
        private const string ErrorKey =
            "divinium.route_exploration_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.route_exploration_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static ExplorationStateSaveComponent state;
        private static GameProgressSaveComponent progress;
        private static PartyRosterComponent party;
        private static MapSystemController mapSystem;
        private static WorldEnvironmentController environment;
        private static WorldPointOfInterestInteractable pointOfInterest;
        private static WorldShortcutInteractable shortcut;
        private static WorldRestSiteInteractable restSite;
        private static PartyCommentTrigger partyComment;
        private static Locale originalLocale;
        private static GameObject temporaryCommentObject;
        private static int frame;

        static RouteExplorationPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Gameplay/Run Route Exploration Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange playModeState)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }
            if (playModeState == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }
            if (playModeState == PlayModeStateChange.EnteredEditMode)
            {
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Route exploration smoke test passed."
                        : "Route exploration smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale =
                    LocalizationSettings.SelectedLocale;
                saveSession = Find<GameSaveSession>();
                state = Find<ExplorationStateSaveComponent>();
                progress = Find<GameProgressSaveComponent>();
                party = Find<PartyRosterComponent>();
                mapSystem = Find<MapSystemController>();
                environment = Find<WorldEnvironmentController>();
                pointOfInterest =
                    Find<WorldPointOfInterestInteractable>();
                shortcut = Find<WorldShortcutInteractable>();
                restSite = Find<WorldRestSiteInteractable>();
                partyComment = Find<PartyCommentTrigger>();

                Require(saveSession != null,
                    "GameSaveSession is missing.");
                saveGuard = new GameObject(
                    "Route Exploration Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                Require(
                    state != null &&
                    progress != null &&
                    party != null &&
                    mapSystem?.AreaDefinition != null &&
                    environment != null &&
                    pointOfInterest != null &&
                    shortcut != null &&
                    restSite != null &&
                    partyComment != null,
                    "Gameplay is missing a route exploration dependency.");

                ResetRuntimeState();
                frame = 0;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }
            try
            {
                if (++frame < 5)
                {
                    return;
                }
                RunAssertions();
                Complete();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void RunAssertions()
        {
            ValidateSceneConfiguration();
            ValidateExtendedSaveState();
            ValidatePointOfInterest();
            ValidateShortcut();
            ValidateRestSite();
            ValidatePartyComment();
        }

        private static void ValidateSceneConfiguration()
        {
            Require(
                pointOfInterest.PointOfInterestId ==
                    "cheat_room_memory_stone" &&
                shortcut.ShortcutId == "cheat_room_route_gate" &&
                restSite.RestSiteId ==
                    "cheat_room_route_rest_site" &&
                partyComment.CommentId ==
                    "cheat_room_memory_stone_approach" &&
                partyComment.RequiredPartyMemberId == "jonah",
                "Prototype route components are configured incorrectly.");
            Require(
                FindMarker("memory_stone") != null &&
                FindMarker("route_rest_site")?.Category ==
                    MapMarkerCategory.Service &&
                FindMarker("route_shortcut") != null,
                "Prototype route map markers are missing.");
        }

        private static void ValidateExtendedSaveState()
        {
            state.RestoreSave(new GameSaveData());
            Require(
                state.MarkPointOfInterestDiscovered("TEST_POI") &&
                state.MarkShortcutUnlocked("TEST_SHORTCUT") &&
                state.MarkPartyCommentHeard("TEST_COMMENT"),
                "Extended exploration state rejected valid IDs.");

            var captured = new GameSaveData();
            captured.customData.Add(new SaveKeyValue
            {
                key = "test.unrelated",
                value = "kept"
            });
            state.CaptureSave(captured);
            GameSaveData cloned = GameSaveManager.Clone(captured);
            Require(
                HasCustomValue(
                    cloned,
                    "world.exploration.poi.test_poi") &&
                HasCustomValue(
                    cloned,
                    "world.exploration.shortcut.test_shortcut") &&
                HasCustomValue(
                    cloned,
                    "world.exploration.party_comment.test_comment") &&
                HasCustomValue(cloned, "test.unrelated", "kept"),
                "Extended exploration data did not survive cloning.");

            state.RestoreSave(cloned);
            Require(
                state.IsPointOfInterestDiscovered("test_poi") &&
                state.IsShortcutUnlocked("test_shortcut") &&
                state.HasPartyCommentBeenHeard("test_comment"),
                "Extended exploration data was not restored.");
            state.RestoreSave(new GameSaveData());
        }

        private static void ValidatePointOfInterest()
        {
            progress.RestoreSave(new GameSaveData());
            mapSystem.ClearDiscovery(false);
            SetLocale("en");
            Require(
                pointOfInterest.CanInteract(null) &&
                pointOfInterest.GetPrompt().StartsWith(
                    "Inspect",
                    StringComparison.Ordinal),
                "The English POI prompt is incorrect.");
            SetLocale("it");
            Require(
                pointOfInterest.GetPrompt().StartsWith(
                    "Esamina",
                    StringComparison.Ordinal),
                "The Italian POI prompt is incorrect.");
            SetLocale("en");

            string discoveryMessage =
                pointOfInterest.Interact(null);
            Require(
                pointOfInterest.IsDiscovered &&
                progress.HasFlag(pointOfInterest.ProgressFlag) &&
                mapSystem.IsWorldPositionDiscovered(
                    pointOfInterest.transform.position) &&
                discoveryMessage.StartsWith(
                    "Point of interest discovered",
                    StringComparison.Ordinal),
                "The POI did not reveal and persist discovery.");
            progress.RestoreSave(new GameSaveData());
            Require(
                pointOfInterest.Interact(null).StartsWith(
                    "Weathered Memory Stone",
                    StringComparison.Ordinal) &&
                progress.HasFlag(pointOfInterest.ProgressFlag),
                "An already discovered POI did not restore its narrative flag.");
        }

        private static void ValidateShortcut()
        {
            state.RestoreSave(new GameSaveData());
            Transform locked = shortcut.transform.Find(
                "Locked Shortcut Visual");
            Transform opened = shortcut.transform.Find(
                "Opened Shortcut Visual");
            Collider blocker = shortcut.transform.Find(
                "Locked Shortcut Visual/Shortcut Gate")
                ?.GetComponent<Collider>();
            Collider interaction = shortcut.transform.Find(
                "Shortcut Lever")?.GetComponent<Collider>();
            Require(
                locked != null && opened != null &&
                blocker != null && interaction != null &&
                locked.gameObject.activeSelf &&
                !opened.gameObject.activeSelf &&
                blocker.enabled && interaction.enabled &&
                shortcut.CanInteract(null),
                "The shortcut did not begin locked.");

            SetLocale("it");
            Require(
                shortcut.GetPrompt().StartsWith(
                    "Apri",
                    StringComparison.Ordinal),
                "The Italian shortcut prompt is incorrect.");
            SetLocale("en");
            string message = shortcut.Interact(null);
            Require(
                shortcut.IsUnlocked &&
                message.StartsWith(
                    "Shortcut opened",
                    StringComparison.Ordinal) &&
                !locked.gameObject.activeSelf &&
                opened.gameObject.activeSelf &&
                !blocker.enabled && !interaction.enabled,
                "The shortcut did not open physically.");

            var captured = new GameSaveData();
            state.CaptureSave(captured);
            state.RestoreSave(new GameSaveData());
            Require(
                !shortcut.IsUnlocked &&
                locked.gameObject.activeSelf &&
                blocker.enabled,
                "Resetting state did not close the shortcut.");
            state.RestoreSave(GameSaveManager.Clone(captured));
            Require(
                shortcut.IsUnlocked &&
                !locked.gameObject.activeSelf &&
                opened.gameObject.activeSelf &&
                !blocker.enabled,
                "The shortcut did not reopen after loading.");
            state.RestoreSave(new GameSaveData());
        }

        private static void ValidateRestSite()
        {
            PartyMemberSaveData kaelo = party.FindMember("kaelo");
            Require(kaelo != null,
                "Kaelo is missing from the prototype Party.");
            party.SetCurrentHealth("kaelo", 1);
            party.ReplacePersistentStatuses(
                "kaelo",
                new List<PartyStatusSaveData>
                {
                    new PartyStatusSaveData
                    {
                        statusId = "bleeding",
                        strength = 1f,
                        remainingRounds = 2
                    }
                });

            StoryDayDefinition dayBefore = environment.CurrentDay;
            int dayNumberBefore = environment.CurrentDayNumber;
            TimeOfDayPhase phaseBefore = environment.CurrentPhase;
            WeatherProfile weatherBefore = environment.ActiveWeather;

            SetLocale("en");
            string message = restSite.Interact(null);
            Require(
                restSite.LastResult.Status ==
                    WorldRestSiteStatus.Rested &&
                restSite.LastResult.Recovery.RestoredMembers > 0 &&
                !restSite.LastResult.SaveAttempted &&
                kaelo.currentHealth == party.GetMaximumHealth(kaelo) &&
                kaelo.statuses.Count == 0 &&
                message.Contains(
                    "fully restored",
                    StringComparison.Ordinal),
                "The rest site did not fully recover the Party.");
            Require(
                environment.CurrentDay == dayBefore &&
                environment.CurrentDayNumber == dayNumberBefore &&
                environment.CurrentPhase == phaseBefore &&
                environment.ActiveWeather == weatherBefore,
                "Resting changed story-controlled time or weather.");
            restSite.Interact(null);
            Require(
                restSite.LastResult.Status ==
                    WorldRestSiteStatus.AlreadyRested,
                "A fully recovered Party rested again.");
        }

        private static void ValidatePartyComment()
        {
            state.RestoreSave(new GameSaveData());
            SetLocale("it");
            Require(
                partyComment.BuildFormattedComment().StartsWith(
                    "Jonah:",
                    StringComparison.Ordinal) &&
                partyComment.TryPresent() &&
                partyComment.HasBeenHeard &&
                !partyComment.TryPresent(),
                "The one-shot Party comment is incorrect.");

            state.RestoreSave(new GameSaveData());
            temporaryCommentObject = new GameObject(
                "Required Party Comment Test");
            PartyCommentTrigger requiredComment =
                temporaryCommentObject.AddComponent<
                    PartyCommentTrigger>();
            requiredComment.Configure(
                "required_comment_test",
                Text("required_comment.speaker", "Jonah", "Jonah"),
                Text(
                    "required_comment.text",
                    "The route is open.",
                    "La strada e aperta."),
                true,
                "jonah",
                new[] { "test.comment_route_open" },
                state,
                party,
                progress,
                Find<InteractionPromptView>(),
                1f);
            Require(
                !requiredComment.CanPresent(),
                "A Party comment ignored its progress requirement.");
            progress.UnlockFlag("test.comment_route_open");
            Require(
                requiredComment.TryPresent() &&
                state.HasPartyCommentBeenHeard(
                    "required_comment_test"),
                "A valid conditional Party comment was not presented.");
        }

        private static void ResetRuntimeState()
        {
            state.RestoreSave(new GameSaveData());
            progress.RestoreSave(new GameSaveData());
            party.RestoreSave(new GameSaveData
            {
                party = new PartySaveData()
            });
        }

        private static MapMarkerDefinition FindMarker(string markerId)
        {
            IReadOnlyList<MapMarkerDefinition> markers =
                mapSystem.AreaDefinition.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i] != null &&
                    string.Equals(
                        markers[i].MarkerId,
                        markerId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return markers[i];
                }
            }
            return null;
        }

        private static bool HasCustomValue(
            GameSaveData save,
            string key,
            string value = "1")
        {
            if (save?.customData == null)
            {
                return false;
            }
            for (int i = 0; i < save.customData.Count; i++)
            {
                SaveKeyValue entry = save.customData[i];
                if (entry != null &&
                    entry.key == key &&
                    entry.value == value)
                {
                    return true;
                }
            }
            return false;
        }

        private static LocalizedWorldText Text(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedWorldText();
            text.Configure(key, english, italian, string.Empty);
            return text;
        }

        private static T Find<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static void SetLocale(string code)
        {
            for (int i = 0;
                 i < LocalizationSettings.AvailableLocales.Locales.Count;
                 i++)
            {
                Locale locale =
                    LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(
                        code,
                        StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException(
                "Missing locale: " + code);
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            Cleanup();
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            Cleanup();
            SessionState.SetString(
                ErrorKey,
                exception.GetBaseException().Message);
            Debug.LogException(exception);
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(
                    1,
                    "Route exploration test failed: " +
                    exception.GetBaseException().Message);
            }
        }

        private static void Cleanup()
        {
            if (temporaryCommentObject != null)
            {
                UnityEngine.Object.Destroy(temporaryCommentObject);
                temporaryCommentObject = null;
            }
            if (originalLocale != null &&
                LocalizationSettings.SelectedLocale != originalLocale)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            if (saveGuard != null)
            {
                UnityEngine.Object.Destroy(saveGuard);
                saveGuard = null;
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(
                    ExitWhenFinishedKey,
                    false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
