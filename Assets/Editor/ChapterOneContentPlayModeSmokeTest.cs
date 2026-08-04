using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneContentPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.chapter_one_content_smoke.running";
        private const string ErrorKey =
            "divinium.chapter_one_content_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.chapter_one_content_smoke.exit";

        private const string SceneFolder =
            "Assets/Scenes/Story/Chapter01/";
        private const string CellsScenePath =
            SceneFolder + "Chapter01_Cells.unity";
        private const string ArenaScenePath =
            SceneFolder + "Chapter01_Arena.unity";
        private const string VeinsScenePath =
            SceneFolder + "Chapter01_Veins.unity";
        private const string SaDomuScenePath =
            SceneFolder + "Chapter01_SaDomu.unity";
        private const string MainMenuScenePath =
            "Assets/Scenes/MainMenu.unity";

        private const string ChapterPath =
            "Assets/GameData/Story/Chapter01/" +
            "Chapter01_EscapeFromAtlantis.asset";
        private const string QuestPath =
            "Assets/GameData/Quests/Main/" +
            "gf01_escape_from_atlantis.asset";
        private const string OrdealPath =
            "Assets/GameData/Combat/Encounters/gf01_ordeal.asset";
        private const string OrdealWarriorPath =
            "Assets/GameData/Combat/Enemies/ordeal_warrior.asset";
        private const string VeinsEncounterPath =
            "Assets/GameData/Combat/Encounters/" +
            "gf01_veins_patrol.asset";
        private const string PuzzlePath =
            "Assets/GameData/Puzzles/Chapter01/" +
            "gf01_veins_flow.asset";
        private const string EyeTechniquePath =
            "Assets/GameData/Combat/Techniques/" +
            "kaelo_eye_of_the_abyss.asset";
        private const string JonahRepeatDialogueId =
            "gf01_jonah_veins_repeat";
        private const string SaDomuRepeatDialogueId =
            "gf01_sa_domu_repeat";
        private const string GeneratedRootName =
            "Chapter 01 - Generated Content";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static GameProgressSaveComponent progress;
        private static NpcDialogueInteractable jonah;
        private static PlayerMotor arenaPlayer;
        private static CombatController arenaCombat;
        private static CombatView arenaCombatView;
        private static WorldEncounterActor ordealActor;
        private static TechniqueDefinition eyeTechnique;
        private static float arenaArrivalHeight;
        private static int frame;
        private static double arenaLoadDeadline;
        private static float narrativeDeadline;
        private static RuntimePhase runtimePhase;

        static ChapterOneContentPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Content/Run Chapter I Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            try
            {
                ValidateAssets();
                ValidateBuildSettings();
                ValidateMainMenuEntryPoint();
                ValidateCellsScene();
                ValidateArenaScene();
                ValidateVeinsScene();
                ValidateSaDomuScene();
                EditorSceneManager.OpenScene(
                    VeinsScenePath,
                    OpenSceneMode.Single);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception exception)
            {
                SessionState.SetString(ErrorKey, exception.ToString());
                Finish(1, "Chapter I content smoke test failed: " +
                    exception);
            }
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginPlayModeValidation();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(
                    ErrorKey,
                    string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Chapter I content smoke test passed."
                        : "Chapter I content smoke test failed: " +
                          error);
            }
        }

        private static void BeginPlayModeValidation()
        {
            try
            {
                saveSession = FindOne<GameSaveSession>();
                progress = FindOne<GameProgressSaveComponent>();
                jonah = GameObject.Find("Jonah")
                    ?.GetComponent<NpcDialogueInteractable>();

                Require(saveSession != null,
                    "Veins has no GameSaveSession in Play Mode.");
                saveGuard = new GameObject(
                    "Chapter I Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                Require(progress != null,
                    "Veins has no GameProgressSaveComponent.");
                Require(jonah != null,
                    "Jonah's dialogue interaction is missing.");

                progress.RestoreSave(new GameSaveData());
                Require(
                    jonah.ResolveDialogue()?.ConversationId ==
                    ChapterOneContentBuilder
                        .JonahIntroductionDialogueId,
                    "Jonah does not begin with his introduction.");
                Require(!progress.HasFlag(
                        GameProgressFlags.JonahJoined),
                    "A fresh save already contains Jonah's join flag.");

                progress.UnlockFlag(GameProgressFlags.JonahJoined);
                Require(
                    jonah.ResolveDialogue()?.ConversationId ==
                    JonahRepeatDialogueId,
                    "Jonah does not switch to his repeat dialogue.");

                GameSaveData captured = new GameSaveData();
                progress.CaptureSave(captured);
                progress.RestoreSave(new GameSaveData());
                Require(
                    jonah.ResolveDialogue()?.ConversationId ==
                    ChapterOneContentBuilder
                        .JonahIntroductionDialogueId,
                    "Clearing progress did not restore Jonah's intro.");
                progress.RestoreSave(captured);
                Require(
                    progress.HasFlag(GameProgressFlags.JonahJoined) &&
                    jonah.ResolveDialogue()?.ConversationId ==
                    JonahRepeatDialogueId,
                    "Jonah's conditional dialogue did not survive a " +
                    "save round trip.");

                runtimePhase = RuntimePhase.VeinsValidation;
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
                switch (runtimePhase)
                {
                    case RuntimePhase.VeinsValidation:
                        ValidateVeinsRuntime();
                        break;
                    case RuntimePhase.ArenaLoading:
                        WaitForArenaLoad();
                        break;
                    case RuntimePhase.ArenaGrounding:
                        ValidateArenaGrounding();
                        break;
                    case RuntimePhase.WaitPact:
                        WaitForPactSequence();
                        break;
                    case RuntimePhase.WaitRequiredTechnique:
                        WaitForRequiredTechnique();
                        break;
                    case RuntimePhase.WaitArenaFall:
                        WaitForArenaFall();
                        break;
                    case RuntimePhase.WaitVeinsReturn:
                        WaitForVeinsReturn();
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void ValidateVeinsRuntime()
        {
            if (++frame < 8)
            {
                return;
            }
            Require(
                FindAll<StorySequenceAutoStarter>().Length == 0,
                "Veins unexpectedly contains an automatic sequence.");
            Require(
                FindOne<WorldPuzzleController>()?.Definition
                    ?.PuzzleId ==
                ChapterOneContentBuilder.VeinsPuzzleId,
                "The Veins puzzle is unavailable at runtime.");
            BeginArenaGroundValidation();
        }

        private static void BeginArenaGroundValidation()
        {
            GameSaveSession.QueueRestoreForNextScene(
                new GameSaveData
                {
                    slotIndex = -1,
                    sceneName =
                        ChapterOneContentBuilder.ArenaSceneName,
                    location = "Chapter I Arena Smoke"
                });
            SceneManager.LoadSceneAsync(
                ChapterOneContentBuilder.ArenaSceneName,
                LoadSceneMode.Single);
            runtimePhase = RuntimePhase.ArenaLoading;
            arenaLoadDeadline =
                EditorApplication.timeSinceStartup + 10d;
            frame = 0;
        }

        private static void WaitForArenaLoad()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            SceneArrivalPoint arrival = FindOne<SceneArrivalPoint>();
            if (activeScene.name !=
                    ChapterOneContentBuilder.ArenaSceneName ||
                arrival?.ArrivalId != "arena_entry")
            {
                Require(
                    EditorApplication.timeSinceStartup <
                    arenaLoadDeadline,
                    "Arena did not finish loading for the grounding " +
                    "test.");
                return;
            }

            saveSession = FindOne<GameSaveSession>();
            if (saveSession != null)
            {
                saveGuard = new GameObject(
                    "Chapter I Arena Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
            }

            arenaPlayer = FindOne<PlayerMotor>();
            CharacterController controller = arenaPlayer != null
                ? arenaPlayer.GetComponent<CharacterController>()
                : null;
            Require(arenaPlayer != null && controller != null,
                "Arena player is unavailable in Play Mode.");
            Require(arrival?.ArrivalId == "arena_entry",
                "Arena entry point is unavailable in Play Mode.");

            controller.enabled = false;
            arenaPlayer.transform.SetPositionAndRotation(
                arrival.ArrivalPosition,
                arrival.ArrivalRotation);
            controller.enabled = true;
            arenaArrivalHeight = arrival.ArrivalPosition.y;
            Physics.SyncTransforms();
            runtimePhase = RuntimePhase.ArenaGrounding;
            frame = 0;
        }

        private static void ValidateArenaGrounding()
        {
            if (++frame < 45)
            {
                return;
            }
            Require(arenaPlayer != null,
                "Arena player was destroyed during grounding.");
            Require(
                Mathf.Abs(
                    arenaPlayer.transform.position.y -
                    arenaArrivalHeight) < 0.3f,
                "The player fell or was displaced from arena_entry. " +
                "Current Y: " +
                arenaPlayer.transform.position.y.ToString("0.00"));
            BeginArenaNarrativeRuntime();
        }

        private static void BeginArenaNarrativeRuntime()
        {
            ordealActor = FindOne<WorldEncounterActor>();
            CombatNarrativeDirector director =
                ordealActor?.GetComponent<CombatNarrativeDirector>();
            arenaCombat = FindOne<CombatController>();
            arenaCombatView = arenaCombat?.View;
            eyeTechnique = RequireAsset<TechniqueDefinition>(
                EyeTechniquePath);
            progress = FindOne<GameProgressSaveComponent>();
            Require(ordealActor != null &&
                    director != null &&
                    arenaCombat != null &&
                    arenaCombatView != null &&
                    progress != null,
                "Arena narrative runtime references are missing.");
            Require(!progress.HasFlag(GameProgressFlags.PactActive),
                "Arena smoke state already contains the Pact flag.");
            arenaCombat.ActionPresentationDelay = 0.01f;
            Require(ordealActor.TryBeginEncounter(),
                "The Ordeal encounter could not start in Play Mode.");

            CombatSession session = arenaCombat.Session;
            CombatantState kaelo = session?.Party.Count == 1
                ? session.Party[0]
                : null;
            Require(kaelo != null && session.Enemies.Count == 1,
                "The Ordeal must remain a one-versus-one encounter.");
            Require(!session.IsTechniqueAvailable(
                    kaelo,
                    eyeTechnique),
                "Eye of the Abyss is available before the Pact.");

            int targetHealth = Mathf.Max(
                1,
                Mathf.FloorToInt(kaelo.MaximumHealth * 0.5f));
            kaelo.ApplyDamage(
                Mathf.Max(0, kaelo.CurrentHealth - targetHealth));
            ClickCombatOption("Defend", "Difendi");
            Require(session.Phase == CombatPhase.RoundPreview,
                "The Ordeal tutorial did not reach round preview.");
            arenaCombatView.confirmButton.onClick.Invoke();
            runtimePhase = RuntimePhase.WaitPact;
            narrativeDeadline = Time.unscaledTime + 10f;
            frame = 0;
        }

        private static void WaitForPactSequence()
        {
            Require(Time.unscaledTime < narrativeDeadline,
                "The Pact sequence did not start in time.");
            if (!NarrativeSlideshowController.IsPlaying)
            {
                return;
            }

            NarrativeSlideshowController slideshow =
                FindOne<NarrativeSlideshowController>();
            Require(slideshow?.ActiveSlideshow?.SlideshowId ==
                    "gf01_arena_pact" &&
                    CombatController.IsCombatActive,
                "The Pact did not interrupt the active combat.");
            slideshow.Advance();
            runtimePhase = RuntimePhase.WaitRequiredTechnique;
            narrativeDeadline = Time.unscaledTime + 10f;
        }

        private static void WaitForRequiredTechnique()
        {
            Require(Time.unscaledTime < narrativeDeadline,
                "Combat did not resume with Eye of the Abyss.");
            if (NarrativeSlideshowController.IsPlaying)
            {
                FindOne<NarrativeSlideshowController>()?.Advance();
                return;
            }
            if (arenaCombat?.Session?.Phase !=
                    CombatPhase.PlayerSelection ||
                arenaCombat.CurrentSelectionMode != "Techniques" ||
                arenaCombatView.presentationPlayer.IsPresenting)
            {
                return;
            }

            CombatantState kaelo = arenaCombat.Session.Party[0];
            Require(progress.HasFlag(GameProgressFlags.PactActive) &&
                    arenaCombat.Session.IsTechniqueAvailable(
                        kaelo,
                        eyeTechnique),
                "The Pact did not unlock Eye of the Abyss.");
            ClickCombatOption(
                eyeTechnique.DisplayName.Resolve());
            ClickFirstCombatOption();
            Require(arenaCombat.Session.Phase ==
                    CombatPhase.RoundPreview,
                "Eye of the Abyss did not reach round preview.");
            arenaCombatView.confirmButton.onClick.Invoke();
            runtimePhase = RuntimePhase.WaitArenaFall;
            narrativeDeadline = Time.unscaledTime + 15f;
        }

        private static void WaitForArenaFall()
        {
            Require(Time.unscaledTime < narrativeDeadline,
                "The scripted Arena fall did not occur in time.");
            if (NarrativeSlideshowController.IsPlaying)
            {
                NarrativeSlideshowController slideshow =
                    FindOne<NarrativeSlideshowController>();
                Require(slideshow?.ActiveSlideshow?.SlideshowId ==
                        "gf01_arena_fall",
                    "An unexpected slideshow replaced the Arena fall.");
                ValidateScriptedOrdealOutcome();
                slideshow.Advance();
                runtimePhase = RuntimePhase.WaitVeinsReturn;
                arenaLoadDeadline =
                    EditorApplication.timeSinceStartup + 12d;
                return;
            }

            CombatSession session = arenaCombat?.Session;
            if (session == null)
            {
                return;
            }
            Require(session.Outcome == CombatOutcome.None,
                "The Ordeal reached a normal combat result instead of " +
                "the scripted fall.");
            if (session.Phase == CombatPhase.PlayerSelection &&
                arenaCombat.CurrentSelectionMode == "Commands" &&
                !arenaCombatView.presentationPlayer.IsPresenting)
            {
                ClickCombatOption("Defend", "Difendi");
                Require(session.Phase == CombatPhase.RoundPreview,
                    "The fallback Ordeal round is incomplete.");
                arenaCombatView.confirmButton.onClick.Invoke();
            }
        }

        private static void ValidateScriptedOrdealOutcome()
        {
            CombatOutcomeCommitResult result =
                arenaCombat.LastOutcomeResult;
            PartyRosterComponent party =
                FindOne<PartyRosterComponent>();
            PartyMemberSaveData kaelo = party?.FindMember("kaelo");
            Require(!CombatController.IsCombatActive &&
                    result != null &&
                    result.Outcome == CombatOutcome.Scripted &&
                    result.BronzeGained == 0 &&
                    result.Members.Count == 0 &&
                    result.Items.Count == 0,
                "The scripted Ordeal granted normal victory rewards.");
            Require(ContainsQuestChange(
                    result.QuestProgress,
                    "gf01_defeat_ordeal") &&
                    ordealActor.IsDefeated,
                "The scripted Ordeal did not persist encounter and " +
                "quest completion.");
            Require(kaelo != null &&
                    kaelo.currentHealth ==
                    party.GetMaximumHealth(kaelo) &&
                    (kaelo.statuses == null ||
                     kaelo.statuses.Count == 0),
                "Kaelo was not fully recovered after the Ordeal.");
        }

        private static void WaitForVeinsReturn()
        {
            if (NarrativeSlideshowController.IsPlaying)
            {
                FindOne<NarrativeSlideshowController>()?.Advance();
                return;
            }
            Require(
                EditorApplication.timeSinceStartup <
                arenaLoadDeadline,
                "The Arena fall did not load the Veins.");
            if (SceneManager.GetActiveScene().name !=
                    ChapterOneContentBuilder.VeinsSceneName ||
                LoadingScreen.IsLoading)
            {
                return;
            }

            Require(FindOne<SceneArrivalPoint>()?.ArrivalId ==
                    "veins_entry",
                "The Arena fall reached the wrong Veins arrival.");
            Complete();
        }

        private static void ValidateAssets()
        {
            StoryChapterDefinition chapter = RequireAsset<
                StoryChapterDefinition>(ChapterPath);
            Require(chapter.ChapterId ==
                    ChapterOneContentBuilder.ChapterId,
                "Chapter I has an unexpected ID.");
            Require(chapter.ChapterNumber == 1 &&
                    chapter.Sequences.Count == 5,
                "Chapter I must contain its five opening sequences.");
            Require(chapter.IsValid(out string chapterError),
                "Chapter I is invalid: " + chapterError);

            ValidateSequenceTransition(
                chapter,
                ChapterOneContentBuilder.CellsSequenceId,
                ChapterOneContentBuilder.ArenaSceneName,
                "arena_entry");
            ValidateSequenceTransition(
                chapter,
                ChapterOneContentBuilder.ArenaFallSequenceId,
                ChapterOneContentBuilder.VeinsSceneName,
                "veins_entry");
            ValidateSequenceTransition(
                chapter,
                ChapterOneContentBuilder.VeinsExitSequenceId,
                ChapterOneContentBuilder.SaDomuSceneName,
                "sa_domu_entry");

            StorySequenceDefinition prologue = chapter.FindSequence(
                ChapterOneContentBuilder.PrologueSequenceId);
            Require(prologue?.Slideshow?.Slides.Count == 12,
                "The canonical prologue must contain twelve slides.");
            StorySequenceDefinition pact = chapter.FindSequence(
                ChapterOneContentBuilder.PactSequenceId);
            Require(pact != null &&
                    !pact.HasSceneTransition &&
                    pact.Slideshow?.Slides.Count == 1 &&
                    ContainsId(
                        pact.UnlockFlags,
                        GameProgressFlags.PactActive),
                "The in-combat Pact sequence is not configured correctly.");

            QuestDefinition quest = RequireAsset<QuestDefinition>(
                QuestPath);
            Require(quest.QuestId == ChapterOneContentBuilder.QuestId &&
                    quest.Category == QuestCategory.Main &&
                    quest.Objectives.Count == 11,
                "The Chapter I main quest is incomplete.");
            Require(
                quest.FindObjective("gf01_defeat_ordeal")
                    ?.TargetId ==
                ChapterOneContentBuilder.OrdealEncounterId &&
                quest.FindObjective("gf01_meet_jonah")
                    ?.TargetId ==
                ChapterOneContentBuilder
                    .JonahIntroductionDialogueId &&
                quest.FindObjective("gf01_balance_flows")
                    ?.TargetId ==
                ChapterOneContentBuilder.VeinsPuzzleId &&
                quest.FindObjective("gf01_accept_pact")
                    ?.TargetId ==
                ChapterOneContentBuilder.ArenaFallSequenceId,
                "Chapter I quest targets are not wired correctly.");

            TechniqueDefinition eye = RequireAsset<
                TechniqueDefinition>(EyeTechniquePath);
            Require(eye.TechniqueId ==
                    ChapterOneContentBuilder
                        .EyeOfTheAbyssTechniqueId &&
                    string.Equals(
                        eye.RequiredProgressFlag,
                        GameProgressFlags.PactActive,
                        StringComparison.OrdinalIgnoreCase),
                "Eye of the Abyss must unlock through the Pact flag.");

            ValidateEncounter(
                RequireAsset<EncounterDefinition>(OrdealPath),
                ChapterOneContentBuilder.OrdealEncounterId,
                1);
            Require(RequireAsset<EnemyDefinition>(
                        OrdealWarriorPath).Stats.maxHealth >= 180,
                "The Ordeal Warrior can be defeated before the Pact " +
                "tutorial reaches its Health threshold.");
            ValidateEncounter(
                RequireAsset<EncounterDefinition>(VeinsEncounterPath),
                ChapterOneContentBuilder.VeinsEncounterId,
                2);

            PuzzleDefinition puzzle = RequireAsset<PuzzleDefinition>(
                PuzzlePath);
            Require(puzzle.PuzzleId ==
                    ChapterOneContentBuilder.VeinsPuzzleId &&
                    puzzle.Mechanisms.Count == 3,
                "The Three Currents puzzle is incomplete.");
            Require(puzzle.IsValid(out string puzzleError),
                "The Three Currents puzzle is invalid: " +
                puzzleError);

            ValidateDialogueAsset(
                "Assets/Dialogue/Chapter01/Data/" +
                "JonahIntroduction.asset",
                ChapterOneContentBuilder
                    .JonahIntroductionDialogueId);
            ValidateDialogueAsset(
                "Assets/Dialogue/Chapter01/Data/" +
                "JonahVeinsRepeat.asset",
                JonahRepeatDialogueId);
            ValidateDialogueAsset(
                "Assets/Dialogue/Chapter01/Data/SaDomuEvening.asset",
                ChapterOneContentBuilder.SaDomuEveningDialogueId);
            ValidateDialogueAsset(
                "Assets/Dialogue/Chapter01/Data/SaDomuRepeat.asset",
                SaDomuRepeatDialogueId);
        }

        private static void ValidateCellsScene()
        {
            Scene scene = ValidateSceneCore(
                CellsScenePath,
                "chapter01_cells",
                "cells_start",
                1);
            Require(FindAll<WorldPointOfInterestInteractable>()
                    .Length == 4,
                "Cells must contain four examinable details.");
            StorySequenceAutoStarter starter =
                FindOne<StorySequenceAutoStarter>();
            Require(starter?.SequenceId ==
                    ChapterOneContentBuilder.PrologueSequenceId,
                "Cells does not auto-start the prologue.");
            Require(FindSequenceInteractable(
                        ChapterOneContentBuilder.CellsSequenceId) != null,
                "Cells has no departure sequence for the Arena.");
            Require(scene.name == ChapterOneContentBuilder.CellsSceneName,
                "Cells scene name is not canonical.");
        }

        private static void ValidateArenaScene()
        {
            ValidateSceneCore(
                ArenaScenePath,
                "chapter01_arena",
                "arena_entry",
                1);
            WorldEncounterActor encounter = FindOne<WorldEncounterActor>();
            Require(encounter != null &&
                    encounter.WorldEncounterId ==
                    "gf01_arena_ordeal" &&
                    encounter.Encounter?.EncounterId ==
                    ChapterOneContentBuilder.OrdealEncounterId,
                "Arena Ordeal encounter is not wired correctly.");
            CombatNarrativeDirector director =
                encounter.GetComponent<CombatNarrativeDirector>();
            Require(director != null &&
                    director.Encounter == encounter.Encounter &&
                    director.Beats.Count == 2,
                "Arena has no two-stage combat narrative director.");
            CombatNarrativeBeat pact = director.Beats[0];
            CombatNarrativeBeat fall = director.Beats[1];
            Require(pact.SequenceId ==
                    ChapterOneContentBuilder.PactSequenceId &&
                    pact.Flow == CombatNarrativeFlow.ResumeCombat &&
                    pact.TriggerKind ==
                    CombatNarrativeTriggerKind
                        .CombatantHealthAtOrBelow &&
                    pact.ActorSide == CombatSide.Party &&
                    pact.ActorDefinitionId == "kaelo" &&
                    Mathf.Approximately(
                        pact.HealthThreshold,
                        0.5f),
                "The Arena Pact beat has invalid trigger settings.");
            Require(fall.SequenceId ==
                    ChapterOneContentBuilder.ArenaFallSequenceId &&
                    fall.Flow ==
                    CombatNarrativeFlow.CompleteEncounter &&
                    fall.TriggerKind ==
                    CombatNarrativeTriggerKind.OffensiveAction &&
                    fall.ActorSide == CombatSide.Enemy &&
                    fall.ActorDefinitionId == "ordeal_warrior" &&
                    fall.RequiredObservedTechniqueId ==
                    ChapterOneContentBuilder
                        .EyeOfTheAbyssTechniqueId &&
                    fall.FullyRecoverPartyOnCompletion,
                "The Arena fall beat has invalid trigger settings.");
            Require(FindAll<StorySequenceInteractable>().Length == 0,
                "Arena narrative beats must not require a world interaction.");
        }

        private static void ValidateVeinsScene()
        {
            ValidateSceneCore(
                VeinsScenePath,
                "chapter01_veins",
                "veins_entry",
                1);
            NpcDialogueInteractable npc = GameObject.Find("Jonah")
                ?.GetComponent<NpcDialogueInteractable>();
            Require(npc != null &&
                    npc.DefaultDialogue?.ConversationId ==
                    ChapterOneContentBuilder
                        .JonahIntroductionDialogueId &&
                    npc.Variants.Count == 1 &&
                    npc.Variants[0].Dialogue?.ConversationId ==
                    JonahRepeatDialogueId,
                "Jonah's conditional dialogue is incomplete.");
            Require(
                npc.Variants[0].Conditions.Conditions.Count == 1 &&
                npc.Variants[0].Conditions.Conditions[0].Kind ==
                StoryConditionKind.ProgressFlag,
                "Jonah's repeat dialogue has the wrong condition.");

            WorldEncounterActor encounter = FindOne<WorldEncounterActor>();
            Require(encounter?.Encounter?.EncounterId ==
                    ChapterOneContentBuilder.VeinsEncounterId,
                "Veins patrol encounter is missing.");
            WorldPickupInteractable pickup =
                FindOne<WorldPickupInteractable>();
            Require(pickup?.PickupId == "gf01_vein_core_pickup" &&
                    pickup.ItemId == "vein_core" &&
                    pickup.ItemQuantity == 1,
                "Veins core pickup is not configured.");
            WorldPuzzleController puzzle =
                FindOne<WorldPuzzleController>();
            Require(puzzle?.Definition?.PuzzleId ==
                    ChapterOneContentBuilder.VeinsPuzzleId &&
                    puzzle.Mechanisms.Count == 3,
                "The Three Currents world puzzle is incomplete.");
            Require(FindOne<WorldShortcutInteractable>()
                    ?.ShortcutId == "gf01_veins_shortcut",
                "Veins maintenance shortcut is missing.");
            Require(FindSequenceInteractable(
                        ChapterOneContentBuilder
                            .VeinsExitSequenceId) != null,
                "Veins has no final dam sequence.");
        }

        private static void ValidateSaDomuScene()
        {
            ValidateSceneCore(
                SaDomuScenePath,
                "chapter01_sa_domu",
                "sa_domu_entry",
                2);
            Require(FindOne<WorldRestSiteInteractable>()
                    ?.RestSiteId == "gf01_sa_domu_rest",
                "Sa domu rest site is missing.");
            NpcDialogueInteractable npc =
                GameObject.Find("Jonah at Sa Domu")
                    ?.GetComponent<NpcDialogueInteractable>();
            Require(npc != null &&
                    npc.DefaultDialogue?.ConversationId ==
                    ChapterOneContentBuilder
                        .SaDomuEveningDialogueId &&
                    npc.Variants.Count == 1 &&
                    npc.Variants[0].Dialogue?.ConversationId ==
                    SaDomuRepeatDialogueId,
                "Sa domu evening dialogue is incomplete.");
            Require(
                npc.Variants[0].Conditions.Conditions.Count == 1 &&
                npc.Variants[0].Conditions.Conditions[0].Kind ==
                StoryConditionKind.DialogueCompleted,
                "Sa domu repeat dialogue has the wrong condition.");
            Require(FindAll<WorldPointOfInterestInteractable>()
                    .Length == 1,
                "Sa domu must contain its abandoned-house POI.");
        }

        private static Scene ValidateSceneCore(
            string path,
            string expectedAreaId,
            string expectedArrivalId,
            int expectedPartySize)
        {
            Scene scene = EditorSceneManager.OpenScene(
                path,
                OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded,
                "Could not load scene: " + path);
            Require(FindRoot(scene, GeneratedRootName) != null,
                scene.name + " has no generated Chapter I root.");
            Require(!ContainsPrototypeRoot(scene),
                scene.name + " still contains cheat-room content.");
            Require(FindAll<PlayerMotor>().Length == 1,
                scene.name + " must contain exactly one player.");
            Require(FindAll<GameSaveSession>().Length == 1,
                scene.name + " must contain one save session.");
            Require(FindAll<StoryFlowController>().Length == 1,
                scene.name + " must contain one story controller.");
            Require(FindAll<MapSystemController>().Length == 1,
                scene.name + " must contain one map controller.");
            Require(FindAll<CombatController>().Length == 1,
                scene.name + " must contain one combat controller.");

            GameSaveSession session = FindOne<GameSaveSession>();
            SerializedObject serializedSession =
                new SerializedObject(session);
            Require(!serializedSession.FindProperty(
                        "createDebugSaveIfMissing").boolValue,
                scene.name + " still permits debug-save creation.");

            StoryFlowController story = FindOne<StoryFlowController>();
            Require(story.Chapters.Count == 1 &&
                    story.Chapters[0]?.ChapterId ==
                    ChapterOneContentBuilder.ChapterId,
                scene.name + " is not connected to Chapter I.");
            MapSystemController map = FindOne<MapSystemController>();
            Require(map.AreaDefinition?.AreaId == expectedAreaId,
                scene.name + " has the wrong map definition.");
            SceneArrivalPoint[] arrivals = FindAll<SceneArrivalPoint>();
            Require(arrivals.Length == 1 &&
                    arrivals[0].ArrivalId == expectedArrivalId,
                scene.name + " has an invalid arrival point.");
            Require(HasGroundBelow(arrivals[0]),
                scene.name + " arrival point has no walkable ground " +
                "below it.");

            QuestLogSaveComponent quests =
                FindOne<QuestLogSaveComponent>();
            Require(quests != null &&
                    quests.StartingQuestIds.Count == 1 &&
                    quests.StartingQuestIds[0] ==
                    ChapterOneContentBuilder.QuestId,
                scene.name + " does not start with the Chapter I quest.");

            Object party = FindOne<DiviniumShardana.Party
                .PartyRosterComponent>();
            SerializedProperty startingParty =
                new SerializedObject(party)
                    .FindProperty("startingParty");
            Require(startingParty.arraySize == expectedPartySize,
                scene.name + " has the wrong starting party size.");
            return scene;
        }

        private static bool HasGroundBelow(
            SceneArrivalPoint arrival)
        {
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(
                arrival.ArrivalPosition + Vector3.up * 2f,
                Vector3.down,
                5f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider != null &&
                    collider.GetComponentInParent<PlayerMotor>() == null &&
                    hits[i].point.y <= arrival.ArrivalPosition.y + 0.1f)
                {
                    return true;
                }
            }
            return false;
        }

        private static void ValidateMainMenuEntryPoint()
        {
            EditorSceneManager.OpenScene(
                MainMenuScenePath,
                OpenSceneMode.Single);
            DiviniumShardana.UI.MainMenuController menu =
                FindOne<DiviniumShardana.UI.MainMenuController>();
            Require(menu != null,
                "MainMenuController is missing from MainMenu.");
            SerializedObject serialized = new SerializedObject(menu);
            Require(serialized.FindProperty("newGameSceneName")
                    .stringValue ==
                    ChapterOneContentBuilder.CellsSceneName &&
                    serialized.FindProperty("loadGameSceneName")
                    .stringValue ==
                    ChapterOneContentBuilder.CellsSceneName,
                "Main menu does not enter Chapter I through Cells.");
        }

        private static void ValidateBuildSettings()
        {
            var enabledPaths = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            EditorBuildSettingsScene[] scenes =
                EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    enabledPaths.Add(scenes[i].path);
                }
            }
            Require(enabledPaths.Contains(CellsScenePath) &&
                    enabledPaths.Contains(ArenaScenePath) &&
                    enabledPaths.Contains(VeinsScenePath) &&
                    enabledPaths.Contains(SaDomuScenePath),
                "One or more Chapter I scenes are disabled in " +
                "Build Settings.");
        }

        private static void ValidateSequenceTransition(
            StoryChapterDefinition chapter,
            string sequenceId,
            string destinationScene,
            string destinationArrival)
        {
            StorySequenceDefinition sequence =
                chapter.FindSequence(sequenceId);
            Require(sequence != null &&
                    sequence.DestinationSceneName ==
                    destinationScene &&
                    sequence.DestinationArrivalId ==
                    destinationArrival,
                "Story sequence '" + sequenceId +
                "' has an invalid scene transition.");
        }

        private static void ValidateEncounter(
            EncounterDefinition encounter,
            string expectedId,
            int expectedEnemies)
        {
            Require(encounter.EncounterId == expectedId &&
                    encounter.TotalEnemyCount == expectedEnemies,
                "Encounter '" + expectedId +
                "' has an unexpected roster.");
            Require(encounter.IsValid(out string error),
                "Encounter '" + expectedId +
                "' is invalid: " + error);
        }

        private static void ValidateDialogueAsset(
            string path,
            string expectedId)
        {
            DialogueAsset dialogue = RequireAsset<DialogueAsset>(path);
            Require(dialogue.ConversationId == expectedId,
                "Dialogue at '" + path + "' has the wrong ID.");
            Require(dialogue.IsValid(out string error),
                "Dialogue '" + expectedId +
                "' is invalid: " + error);
        }

        private static StorySequenceInteractable
            FindSequenceInteractable(string sequenceId)
        {
            StorySequenceInteractable[] values =
                FindAll<StorySequenceInteractable>();
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i].Sequence?.SequenceId == sequenceId)
                {
                    return values[i];
                }
            }
            return null;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    return roots[i];
                }
            }
            return null;
        }

        private static bool ContainsPrototypeRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name.StartsWith(
                        "Prototype ",
                        StringComparison.Ordinal) ||
                    roots[i].name == "Combat Trial Console")
                {
                    return true;
                }
            }
            return false;
        }

        private static T RequireAsset<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Require(asset != null, "Required asset is missing: " + path);
            return asset;
        }

        private static T FindOne<T>() where T : Object
        {
            return Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static T[] FindAll<T>() where T : Object
        {
            return Object.FindObjectsByType<T>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
        }

        private static void ClickCombatOption(
            params string[] expectedTitles)
        {
            CombatOptionButtonView[] options =
                FindAll<CombatOptionButtonView>();
            for (int i = 0; i < options.Length; i++)
            {
                CombatOptionButtonView option = options[i];
                if (!IsVisibleCombatOption(option))
                {
                    continue;
                }
                for (int titleIndex = 0;
                    titleIndex < expectedTitles.Length;
                    titleIndex++)
                {
                    if (!string.Equals(
                            option.Title,
                            expectedTitles[titleIndex],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Require(option.Button.interactable,
                        "Combat option is disabled: " + option.Title);
                    option.Button.onClick.Invoke();
                    return;
                }
            }

            throw new InvalidOperationException(
                "Visible combat option not found: " +
                string.Join(", ", expectedTitles));
        }

        private static void ClickFirstCombatOption()
        {
            CombatOptionButtonView[] options =
                FindAll<CombatOptionButtonView>();
            for (int i = 0; i < options.Length; i++)
            {
                CombatOptionButtonView option = options[i];
                if (!IsVisibleCombatOption(option) ||
                    !option.Button.interactable)
                {
                    continue;
                }

                option.Button.onClick.Invoke();
                return;
            }

            throw new InvalidOperationException(
                "No visible combat option is available.");
        }

        private static bool IsVisibleCombatOption(
            CombatOptionButtonView option)
        {
            return option != null &&
                option != arenaCombatView?.optionTemplate &&
                option.gameObject.activeInHierarchy &&
                option.Button != null;
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            if (saveSession != null && saveGuard != null)
            {
                saveSession.ResumeSaving(saveGuard);
            }
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(1, "Chapter I content smoke test failed: " +
                    exception);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static bool ContainsId(
            IReadOnlyList<string> values,
            string expected)
        {
            if (values == null)
            {
                return false;
            }
            for (int i = 0; i < values.Count; i++)
            {
                if (string.Equals(
                        values[i],
                        expected,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsQuestChange(
            IReadOnlyList<QuestObjectiveProgressChange> changes,
            string objectiveId)
        {
            if (changes == null)
            {
                return false;
            }
            for (int i = 0; i < changes.Count; i++)
            {
                if (string.Equals(
                        changes[i]?.ObjectiveId,
                        objectiveId,
                        StringComparison.OrdinalIgnoreCase) &&
                    changes[i].ObjectiveCompleted)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished = SessionState.GetBool(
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

        private enum RuntimePhase
        {
            VeinsValidation,
            ArenaLoading,
            ArenaGrounding,
            WaitPact,
            WaitRequiredTechnique,
            WaitArenaFall,
            WaitVeinsReturn
        }
    }
}
