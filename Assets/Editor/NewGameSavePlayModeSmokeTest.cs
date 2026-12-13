using System;
using DiviniumShardana.Dialogue;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class NewGameSavePlayModeSmokeTest
    {
        private const string Prefix = "divinium.new_game_save_smoke.";
        private const string MenuPath = "Assets/Scenes/MainMenu.unity";
        private const string CellsScene = "Chapter01_Cells";
        private static string VeinsExitFixturePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "VeinsExitNaturalFixture.json"));
        private static string PanoramaFixturePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PanoramaPendingFixture.json"));
        private static readonly FieldInfo StorageOverride = typeof(GameSaveManager)
            .GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);
        private static GameSaveStorage storage;
        private static GameSaveData expected;
        private static MainMenuController controller;
        private static MainMenuView view;
        private static int stage;
        private static int newGameEvents;
        private static double deadline;
        private static double readyAt;
        private static IEnumerator narrativeChecks;
        private static readonly System.Collections.Generic.HashSet<int> prologueSlides = new System.Collections.Generic.HashSet<int>();
        private static readonly System.Collections.Generic.HashSet<int> wakeSlides = new System.Collections.Generic.HashSet<int>();
        private static bool wakeFailureInjected;
        private static bool standObserved;
        private static bool standPauseChecked;
        private static bool standResumed;
        private static float pausedStandProgress;
        private static double standResumeAt;
        private static readonly System.Collections.Generic.HashSet<string> standFrames = new System.Collections.Generic.HashSet<string>();

        public static void RunIntegralChapterOneFromCommandLine()
        {
            Run(false, checkIntegral: true);
        }

        public static void RunCompletedChapterOneLoadFromCommandLine()
        {
            Run(false, checkCompletedChapter: true);
        }

        static NewGameSavePlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged += HandlePlayMode;
        }

        // Command-line only: the separate project profile also isolates runtime preferences.
        public static void RunFromCommandLine()
        {
            Run(false);
        }

        public static void RunPrologueFromCommandLine()
        {
            Run(false, checkPrologue: true);
        }

        public static void RunRestoreFromCommandLine()
        {
            Run(true);
        }

        public static void RunCommitFromCommandLine()
        {
            Run(true, true);
        }

        public static void RunNarrativeFromCommandLine()
        {
            Run(true, true, true);
        }

        public static void RunCellsOpeningFromCommandLine()
        {
            Run(false, checkCellsOpening: true);
        }

        public static void RunWakeupResumeFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkWakeResume: true);
        }

        public static void RunCellsWithoutOptionalInspectionsFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkCellsMinimum: true);
        }

        public static void RunOrdealFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true);
        }

        public static void RunJonahFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true);
        }

        public static void RunFirstBattitoFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true, checkFirstBattito: true);
        }

        public static void RunOutletAndGalleryFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true, checkFirstBattito: true, checkOutletGallery: true);
        }

        public static void RunReturnAndCheckpointFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true);
        }

        public static void RunThreeCurrentsFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true, checkThreeCurrents: true);
        }

        public static void RunOutletGuardFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true, checkThreeCurrents: true, checkOutletGuard: true);
        }

        public static void RunDamFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true,
                checkThreeCurrents: true, checkOutletGuard: true, checkDam: true);
        }

        public static void RunMaintenanceEliteFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true,
                checkThreeCurrents: true, checkOutletGuard: true, checkDam: true, checkMaintenanceElite: true);
        }

        public static void RunVeinsExitFromCommandLine()
        {
            Run(false, checkCellsOpening: true, checkOrdeal: true, checkJonah: true,
                checkFirstBattito: true, checkOutletGallery: true, checkReturnCheckpoint: true,
                checkThreeCurrents: true, checkOutletGuard: true, checkDam: true, checkVeinsExit: true);
        }

        public static void RunVeinsExitFixtureFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true);
        }

        public static void RunMaintenanceEliteFixtureFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkMaintenanceElite: true);
        }

        public static void RunPanoramaFixtureFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkPanorama: true);
        }

        public static void RunPanoramaPresentationFixtureFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkPanorama: true, checkPanoramaOnly: true);
        }

        public static void RunCrossroadsFixtureFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkPanorama: true, checkPanoramaOnly: true, checkCrossroads: true);
        }

        public static void RunCrossroadsOnlyFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkCrossroads: true, checkCrossroadsOnly: true);
        }

        public static void RunShelterFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkCrossroads: true, checkCrossroadsOnly: true, checkShelter: true);
        }

        public static void RunShelterOnlyFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkShelterOnly: true);
        }

        public static void RunMorningOnlyFromCommandLine()
        {
            Run(false, checkVeinsExitOnly: true, checkMorningOnly: true);
        }

        private static void Run(bool checkRestore, bool checkCommits = false, bool checkNarrative = false,
            bool checkCellsOpening = false, bool checkOrdeal = false, bool checkJonah = false, bool checkFirstBattito = false,
            bool checkOutletGallery = false, bool checkReturnCheckpoint = false, bool checkThreeCurrents = false, bool checkOutletGuard = false,
            bool checkDam = false, bool checkMaintenanceElite = false, bool checkVeinsExit = false, bool checkVeinsExitOnly = false,
            bool checkPanorama = false, bool checkPanoramaOnly = false, bool checkCrossroads = false, bool checkCrossroadsOnly = false, bool checkShelter = false, bool checkShelterOnly = false, bool checkMorningOnly = false, bool checkCellsMinimum = false, bool checkIntegral = false, bool checkCompletedChapter = false, bool checkPrologue = false, bool checkWakeResume = false)
        {
            if (!Application.isBatchMode ||
                Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Run this smoke test in an isolated batch project.");
            SessionState.SetBool(Prefix + "running", true);
            SessionState.SetBool(Prefix + "checkWakeResume", checkWakeResume);
            SessionState.SetBool(Prefix + "wakeResumeQueued", false);
            SessionState.SetBool(Prefix + "wakeResumed", false);
            SessionState.SetBool(Prefix + "checkIntegral", checkIntegral);
            SessionState.SetBool(Prefix + "checkPrologue", checkPrologue);
            SessionState.SetBool(Prefix + "sawPrologueEndBlack", false);
            SessionState.SetBool(Prefix + "checkCompletedChapter", checkCompletedChapter);
            if (checkIntegral || checkPrologue || checkCellsOpening)
            {
                SessionState.SetBool(Prefix + "hadLanguage", PlayerPrefs.HasKey("divinium.language"));
                SessionState.SetString(Prefix + "previousLanguage", PlayerPrefs.GetString("divinium.language", "en"));
                PlayerPrefs.SetString("divinium.language", "it"); PlayerPrefs.Save();
                var settings = GameSettingsStore.Load();
                SessionState.SetString(Prefix + "integralSettings", JsonUtility.ToJson(settings));
                settings.autoAdvanceNarrativeSequences = false;
                settings.autoAdvanceDialogues = false;
                settings.reduceMotion = false;
                // Batch mode is unfocused; music checks need an advancing DSP clock.
                if (checkOrdeal || checkIntegral) settings.muteAudioWhenUnfocused = false;
                GameSettingsStore.Save(settings);
            }
            SessionState.SetBool(Prefix + "checkRestore", checkRestore);
            SessionState.SetBool(Prefix + "checkCommits", checkCommits);
            SessionState.SetBool(Prefix + "checkNarrative", checkNarrative);
            SessionState.SetBool(Prefix + "checkCellsOpening", checkCellsOpening);
            SessionState.SetBool(Prefix + "checkCellsMinimum", checkCellsMinimum);
            SessionState.SetBool(Prefix + "checkOrdeal", checkOrdeal);
            SessionState.SetBool(Prefix + "checkJonah", checkJonah);
            SessionState.SetBool(Prefix + "checkFirstBattito", checkFirstBattito);
            SessionState.SetBool(Prefix + "checkOutletGallery", checkOutletGallery);
            SessionState.SetBool(Prefix + "checkReturnCheckpoint", checkReturnCheckpoint);
            SessionState.SetBool(Prefix + "checkThreeCurrents", checkThreeCurrents);
            SessionState.SetBool(Prefix + "checkOutletGuard", checkOutletGuard);
            SessionState.SetBool(Prefix + "checkDam", checkDam);
            SessionState.SetBool(Prefix + "checkMaintenanceElite", checkMaintenanceElite);
            SessionState.SetBool(Prefix + "checkVeinsExit", checkVeinsExit);
            SessionState.SetBool(Prefix + "checkVeinsExitOnly", checkVeinsExitOnly);
            SessionState.SetBool(Prefix + "checkPanorama", checkPanorama);
            SessionState.SetBool(Prefix + "checkPanoramaOnly", checkPanoramaOnly);
            SessionState.SetBool(Prefix + "checkCrossroads", checkCrossroads);
            SessionState.SetBool(Prefix + "checkCrossroadsOnly", checkCrossroadsOnly);
            SessionState.SetBool(Prefix + "checkShelter", checkShelter);
            SessionState.SetBool(Prefix + "checkShelterOnly", checkShelterOnly);
            SessionState.SetBool(Prefix + "checkMorningOnly", checkMorningOnly);
            SessionState.SetBool(Prefix + "hadSlot", PlayerPrefs.HasKey(GameSaveManager.ActiveSlotPreferenceKey));
            SessionState.SetInt(Prefix + "previousSlot", GameSaveManager.ActiveSlotIndex);
            SessionState.EraseString(Prefix + "error");
            string directory = Path.Combine(checkIntegral||checkCompletedChapter?ChapterOneAlphaClosureBuilder.Evidence:Path.GetTempPath(), "divinium-new-game-" + Guid.NewGuid().ToString("N"));
            SessionState.SetString(Prefix + "directory", directory);
            storage = new GameSaveStorage(directory);
            object previous = StorageOverride.GetValue(null);
            try
            {
                StorageOverride.SetValue(null, storage);
                if (checkRestore) GameSaveRestorePlayModeChecks.ValidateSceneServices();
                if (checkCompletedChapter)
                {
                    Directory.CreateDirectory(directory);
                    File.Copy(ChapterOneIntegralPlayModeChecks.CompletedSavePath, storage.GetPath(0), true);
                    var completed = storage.Read(0);
                    Require(completed.CanLoad, "The completed integral save cannot be read.");
                    SessionState.SetString(Prefix + "completedExpected", JsonUtility.ToJson(completed.Data));
                }
                else
                {
                    GameSaveData old = GameSaveManager.CreateNewGame(0, CellsScene, "Celle");
                    Require(old != null, "Could not prepare the isolated slot.");
                    old.checkpoint.valid = true;
                    old.checkpoint.checkpointId = "old_cells";
                    old.checkpoint.sceneName = CellsScene;
                    Require(GameSaveManager.SaveCheckpointSnapshot(old), "Could not prepare the old checkpoint.");
                    SessionState.SetString(Prefix + "primary", File.ReadAllText(storage.GetPath(0)));
                    SessionState.SetString(Prefix + "checkpoint", File.ReadAllText(storage.GetPath(0, true)));
                    Directory.CreateDirectory(storage.GetPath(0) + ".tmp");
                }
                GameSaveManager.ActiveSlotIndex = 2;
                EditorSceneManager.OpenScene(MenuPath);
                readyAt = EditorApplication.timeSinceStartup + 5d;
                EditorApplication.update += StartPlayWhenReady;
            }
            catch (Exception exception)
            {
                SessionState.SetString(Prefix + "error", exception.ToString());
                Finish();
            }
            finally
            {
                StorageOverride.SetValue(null, previous);
            }
        }

        private static void StartPlayWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.timeSinceStartup < readyAt) return;
            EditorApplication.update -= StartPlayWhenReady;
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Prefix + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                storage = new GameSaveStorage(SessionState.GetString(Prefix + "directory", ""));
                StorageOverride.SetValue(null, storage);
                stage = SessionState.GetBool(Prefix + "checkCompletedChapter", false) ? 9 : SessionState.GetBool(Prefix + "checkVeinsExitOnly", false) ? 32 : 0;
                if (SessionState.GetBool(Prefix + "checkCompletedChapter", false))
                    expected = JsonUtility.FromJson<GameSaveData>(SessionState.GetString(Prefix + "completedExpected", ""));
                newGameEvents = 0;
                prologueSlides.Clear();
                wakeSlides.Clear(); wakeFailureInjected = false;
                standObserved = standPauseChecked = standResumed = false; standFrames.Clear();
                deadline = EditorApplication.timeSinceStartup + (SessionState.GetBool(Prefix + "checkIntegral", false) ? ChapterOneFunctionalChecks.Enabled ? 2400d : 1500d : SessionState.GetBool(Prefix + "checkMaintenanceElite", false) ||
                    SessionState.GetBool(Prefix + "checkPanorama", false) ||
                    SessionState.GetBool(Prefix + "checkVeinsExit", false) ? 1200d :
                    SessionState.GetBool(Prefix + "checkOutletGuard", false) ? 900d :
                    SessionState.GetBool(Prefix + "checkReturnCheckpoint", false) ? 600d : 360d);
                readyAt = EditorApplication.timeSinceStartup + 1d;
                EditorApplication.update += Tick;
                Application.logMessageReceived += HandleLog;
                LoadingFadePlayModeObserver.Begin();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                Finish();
            }
        }

        private static void HandleLog(string message, string trace, LogType type)
        {
            if(trace.Contains("UnityEditor.Search.SearchDatabase"))return;
            if (GameSaveRestorePlayModeChecks.AcceptExpectedError(message, type)) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                SessionState.SetString(Prefix + "error", message + "\n" + trace);
        }

        private static void Tick()
        {
            if(EditorApplication.isPlaying)EditorApplication.isPaused=false;
            try
            {
                Require(string.IsNullOrEmpty(SessionState.GetString(Prefix + "error", "")),
                    SessionState.GetString(Prefix + "error", ""));
                Require(EditorApplication.timeSinceStartup < deadline,
                    "Timed out in stage " + stage + ", scene " + SceneManager.GetActiveScene().name);
                LoadingFadePlayModeObserver.CheckFrame();
                if (EditorApplication.timeSinceStartup < readyAt) return;
                switch (stage)
                {
                    case 0:
                        if (!FindMenu()) return;
                        CheckMenuMusic();
                        controller.NewGameRequested.AddListener(() => newGameEvents++);
                        ShowMenu();
                        Next();
                        break;
                    case 1:
                        if (!Visible(view.mainMenuGroup)) return;
                        Click(view.newGameButton);
                        Next();
                        break;
                    case 2:
                        if (!Visible(view.loadGameGroup)) return;
                        Click(view.saveSlots[0].button);
                        Next();
                        break;
                    case 3:
                        if (!Visible(view.confirmationDialogGroup)) return;
                        Click(view.confirmationConfirmButton);
                        Next();
                        break;
                    case 4:
                        if (!Visible(view.confirmationDialogGroup)) return;
                        Require(SceneManager.GetActiveScene().name == "MainMenu" && !LoadingScreen.IsLoading,
                            "A failed new-game write launched a scene.");
                        Require(newGameEvents == 0 && GameSaveManager.ActiveSlotIndex == 2,
                            "A failed write published NewGameRequested or changed the active slot.");
                        Require(File.ReadAllText(storage.GetPath(0)) == SessionState.GetString(Prefix + "primary", ""),
                            "A failed write damaged the old slot.");
                        Require(File.ReadAllText(storage.GetPath(0, true)) == SessionState.GetString(Prefix + "checkpoint", ""),
                            "A failed write damaged the old checkpoint.");
                        Require(view.confirmationBodyText.gameObject.activeInHierarchy &&
                            !string.IsNullOrWhiteSpace(view.confirmationBodyText.text) &&
                            view.confirmationBodyText.text == view.statusText.text,
                            "The failed write has no visible error message.");
                        Directory.Delete(storage.GetPath(0) + ".tmp");
                        Click(view.confirmationConfirmButton);
                        Next();
                        break;
                    case 5:
                        if (!Visible(view.loadGameGroup)) return;
                        Click(view.saveSlots[0].button);
                        Next();
                        break;
                    case 6:
                        if (!Visible(view.confirmationDialogGroup)) return;
                        Click(view.confirmationConfirmButton);
                        Require(newGameEvents == 1, "Successful new game did not publish its event.");
                        Require(!File.Exists(storage.GetPath(0, true)), "Old checkpoint survived a successful new game.");
                        Next();
                        break;
                    case 7:
                        if (SceneManager.GetActiveScene().name != CellsScene || LoadingScreen.IsLoading) return;
                        GameSaveSession initial = Object.FindFirstObjectByType<GameSaveSession>();
                        if (initial == null || initial.CurrentSave == null || !NarrativeSlideshowController.IsPlaying) return;
                        var playingSlideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                        var storyMusic = playingSlideshow.MusicPlayer;
                        Require(storyMusic != null && storyMusic.IntroSource.clip == playingSlideshow.ActiveSlideshow.MusicIntro &&
                            storyMusic.LoopStartsAt > 0 && (AudioListener.pause || storyMusic.IntroSource.isPlaying),
                            "New Game did not schedule the prologue music (listener paused=" + AudioListener.pause + ").");
                        var oldMenuClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MainMenuMusicBuilder.ClipPath);
                        Require(!Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
                            .Any(source => source.clip == oldMenuClip && source.isPlaying), "Menu music leaked into the prologue.");
                        Next();
                        break;
                    case 8:
                        if (DialogueController.IsDialogueActive && DialogueController.Instance.ActiveDialogue.ConversationId == CellsOpeningDirector.WakeSequenceId)
                        {
                            VerifyWakeupFrame(DialogueController.Instance);
                            return;
                        }
                        if (NarrativeSlideshowController.IsPlaying)
                        {
                            NarrativeSlideshowController slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                            if (SessionState.GetBool(Prefix + "checkPrologue", false) && slideshow.IsTransitioning &&
                                slideshow.SlideIndex == 11 && slideshow.View.rootGroup.alpha >= .99f &&
                                slideshow.View.slideGroup.alpha <= .001f && slideshow.View.root.GetComponent<Image>().color == Color.black)
                            {
                                Require(!slideshow.View.continueButton.gameObject.activeInHierarchy &&
                                    !slideshow.View.skipButton.gameObject.activeInHierarchy, "Commands remained visible over black.");
                                if (!SessionState.GetBool(Prefix + "sawPrologueEndBlack", false))
                                    CapturePrologueFrame(slideshow, true);
                                SessionState.SetBool(Prefix + "sawPrologueEndBlack", true);
                            }
                            if (!slideshow.IsTransitioning)
                            {
                                if (SessionState.GetBool(Prefix + "checkIntegral", false))
                                { prologueSlides.Add(slideshow.SlideIndex); slideshow.Advance(); }
                                else if (SessionState.GetBool(Prefix + "checkPrologue", false))
                                {
                                    if (prologueSlides.Add(slideshow.SlideIndex))
                                    {
                                        Require(EventSystem.current.currentSelectedGameObject == slideshow.View.continueButton.gameObject,
                                            "The prologue did not restore keyboard/controller focus after fading in.");
                                        CapturePrologueFrame(slideshow);
                                        readyAt = EditorApplication.timeSinceStartup + .2;
                                    }
                                    else if (slideshow.View.continueButton.IsInteractable())
                                    {
                                        if (slideshow.SlideIndex % 2 == 0) Click(slideshow.View.continueButton);
                                        else
                                        {
                                            EventSystem.current.SetSelectedGameObject(slideshow.View.continueButton.gameObject);
                                            ExecuteEvents.Execute(slideshow.View.continueButton.gameObject,
                                                new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                                        }
                                    }
                                }
                                else slideshow.Skip();
                            }
                            return;
                        }
                        var standingDirector = Object.FindFirstObjectByType<CellsOpeningDirector>();
                        if (standingDirector != null && standingDirector.IsStandingUp)
                        { VerifyStandUpFrame(standingDirector); return; }
                        if (SessionState.GetBool(Prefix + "checkIntegral", false))
                            Require(prologueSlides.Count == 12, "Integral route skipped prologue slides.");
                        if (SessionState.GetBool(Prefix + "checkPrologue", false))
                        {
                            Require(prologueSlides.Count == 12, "Prologue reader skipped a slide.");
                            Require(SessionState.GetBool(Prefix + "sawPrologueEndBlack", false), "Prologue did not close through opaque black.");
                            Debug.Log("PROLOGUE READER PASSED: 12 Italian slides, alternating UI click/Submit, text bounds, opaque black before reveal, followed by Cells save/load without replay.");
                        }
                        var closedMusic = Object.FindFirstObjectByType<NarrativeSlideshowController>()?.MusicPlayer;
                        Require(closedMusic == null || (closedMusic.IntroSource.clip == null && closedMusic.LoopSource.clip == null),
                            "Prologue music remained scheduled after revealing Cells.");
                        GameSaveSession session = Object.FindFirstObjectByType<GameSaveSession>();
                        if (session == null || session.IsSavingSuspended) return;
                        Require(standObserved && standResumed && standFrames.Any(name => name.EndsWith("_04_64x64")) &&
                            standFrames.Any(name => name.EndsWith("_01_64x64")), "The one-shot stand-up did not finish before gameplay.");
                        Require(wakeSlides.Count == 2 && Object.FindFirstObjectByType<StoryFlowStateSaveComponent>()
                            .IsSequenceCompleted(CellsOpeningDirector.WakeSequenceId), "New Game did not complete both approved waking thoughts: visited=" +
                            wakeSlides.Count + ", active=" + Object.FindFirstObjectByType<StoryFlowStateSaveComponent>().ActiveSequenceId +
                            ", opening=" + Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(CellsOpeningDirector.OpeningFlag));
                        if (SessionState.GetBool(Prefix + "checkCellsOpening", false))
                            ChapterOneOpeningPlayModeChecks.VerifyInitialArrival(session);
                        Require(session.SaveNow(), "Could not save the real Cells runtime state.");
                        expected = GameSaveManager.Load(0);
                        Require(expected != null && expected.sceneName == CellsScene, "Cells was not saved.");
                        Require(expected.party.activeCharacterIds.SequenceEqual(new[] { "kaelo" }),
                            "New game does not start with Kaelo alone.");
                        Require(expected.quests.Any(quest => quest.questId == "gf01_escape_from_atlantis"),
                            "The starting quest was not captured.");
                        Require(expected.customData.Any(entry => entry.key == "story.flow.completed.gf01_prologue"),
                            "The completed prologue was not captured.");
                        LoadingScreen.LoadScene("MainMenu");
                        Next();
                        break;
                    case 9:
                        if (SceneManager.GetActiveScene().name != "MainMenu" || LoadingScreen.IsLoading || !FindMenu()) return;
                        ShowMenu();
                        Next();
                        break;
                    case 10:
                        if (!Visible(view.mainMenuGroup)) return;
                        Click(view.loadGameButton);
                        Next();
                        break;
                    case 11:
                        if (!Visible(view.loadGameGroup)) return;
                        Click(view.saveSlots[0].button);
                        Next();
                        break;
                    case 12:
                        if (SceneManager.GetActiveScene().name != (SessionState.GetBool(Prefix + "checkCompletedChapter", false) ? expected.sceneName : CellsScene) || LoadingScreen.IsLoading) return;
                        GameSaveSession restored = Object.FindFirstObjectByType<GameSaveSession>();
                        if (restored == null || restored.CurrentSave == null) return;
                        if (SessionState.GetBool(Prefix + "wakeResumeQueued", false) && !SessionState.GetBool(Prefix + "wakeResumed", false))
                        {
                            var wakeResumeView = DialogueController.Instance;
                            if (wakeResumeView == null || !DialogueController.IsDialogueActive) return;
                            Require(wakeResumeView.ActiveDialogue.ConversationId == CellsOpeningDirector.WakeSequenceId &&
                                restored.CurrentSave.saveId == expected.saveId, "Pending waking load replayed the prologue or changed the save identity.");
                            wakeSlides.Clear(); SessionState.SetBool(Prefix + "wakeResumed", true); stage = 8;
                            Debug.Log("CELLS WAKE RESUME: loaded the durable prologue-to-wakeup handoff through Main Menu/Load without replaying the prologue.");
                            break;
                        }
                        Require(!NarrativeSlideshowController.IsPlaying, "Loading replayed the completed prologue.");
                        GameSaveData actual = restored.CaptureCurrentStateSnapshot();
                        Require(actual.saveId == expected.saveId, "Load changed the save identity.");
                        Require(JsonUtility.ToJson(actual.party) == JsonUtility.ToJson(expected.party), "Party did not round-trip.");
                        Require(JsonUtility.ToJson(new QuestList { values = actual.quests }) ==
                            JsonUtility.ToJson(new QuestList { values = expected.quests }), "Quests did not round-trip.");
                        Require(actual.bronze == expected.bronze &&
                            JsonUtility.ToJson(new InventoryList { values = actual.inventory }) ==
                            JsonUtility.ToJson(new InventoryList { values = expected.inventory }),
                            "Inventory or currency did not round-trip.");
                        Require(expected.unlockedFlags.All(flag => actual.unlockedFlags.Contains(flag)), "Flags were lost.");
                        Require(expected.customData.All(entry => SessionState.GetBool(Prefix + "checkCompletedChapter", false)
                            ? ChapterOneIntegralPlayModeChecks.CustomDataPreserved(entry, actual.customData.Find(item => item.key == entry.key))
                            : actual.customData.Any(item => item.key == entry.key && item.value == entry.value)), "Custom progression data was lost.");
                        Require(Vector3.Distance(actual.player.position.ToVector3(), expected.player.position.ToVector3()) < 0.15f,
                            "Player position did not round-trip.");
                        Require(actual.playtimeSeconds >= expected.playtimeSeconds, "Playtime went backwards.");
                        if (SessionState.GetBool(Prefix + "checkCompletedChapter", false))
                        {
                            narrativeChecks = ChapterOneIntegralPlayModeChecks.VerifyResumedCompletion(); stage = 34;
                        }
                        else if (SessionState.GetBool(Prefix + "checkIntegral", false))
                        {
                            narrativeChecks = ChapterOneIntegralPlayModeChecks.Verify(CellsNpcCameraPlayModeChecks.FocusedRequested);
                            stage = 34;
                        }
                        else if (SessionState.GetBool(Prefix + "checkCellsOpening", false))
                        {
                            narrativeChecks = SessionState.GetBool(Prefix + "checkCellsMinimum", false)
                                ? ChapterOneOpeningPlayModeChecks.VerifyWithoutOptionalInspections(restored)
                                : ChapterOneOpeningPlayModeChecks.Verify(restored);
                            stage = 15;
                        }
                        else if (SessionState.GetBool(Prefix + "checkRestore", false))
                        {
                            if (SessionState.GetBool(Prefix + "checkCommits", false))
                                GameSaveCommitPlayModeChecks.VerifyCommits(restored);
                            GameSaveRestorePlayModeChecks.VerifyFailuresAndTravel(restored);
                            Next();
                        }
                        else Stop();
                        break;
                    case 34:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null; Stop();
                        break;
                    case 13:
                        if (SceneManager.GetActiveScene().name != "Chapter01_Arena" || LoadingScreen.IsLoading) return;
                        GameSaveRestorePlayModeChecks.VerifyArrival();
                        if (SessionState.GetBool(Prefix + "checkNarrative", false))
                        {
                            narrativeChecks = GameSaveNarrativePlayModeChecks.Verify(
                                Object.FindFirstObjectByType<GameSaveSession>());
                            Next();
                        }
                        else Stop();
                        break;
                    case 14:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        Stop();
                        break;
                    case 15:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        stage = 16;
                        break;
                    case 16:
                        if (SceneManager.GetActiveScene().name != "Chapter01_Arena" || LoadingScreen.IsLoading) return;
                        GameSaveSession arrival = Object.FindFirstObjectByType<GameSaveSession>();
                        if (arrival == null || !arrival.IsReady) return;
                        ChapterOneOpeningPlayModeChecks.VerifyArrival(arrival);
                        if (SessionState.GetBool(Prefix + "checkOrdeal", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyOrdeal(arrival);
                            stage = 17;
                            break;
                        }
                        Stop();
                        break;
                    case 17:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        stage = 18;
                        break;
                    case 18:
                        if (SceneManager.GetActiveScene().name != "Chapter01_Veins" || LoadingScreen.IsLoading) return;
                        var veins = Object.FindFirstObjectByType<GameSaveSession>();
                        if (veins == null || !veins.IsReady) return;
                        ChapterOneOpeningPlayModeChecks.VerifyVeinsArrival(veins);
                        ChapterOneOpeningPlayModeChecks.RestartFromSavedArenaContinuation(veins);
                        stage = 19;
                        break;
                    case 19:
                        if (SceneManager.GetActiveScene().name != "Chapter01_Arena" || LoadingScreen.IsLoading) return;
                        var resumed = Object.FindFirstObjectByType<GameSaveSession>();
                        if (resumed == null || !resumed.IsReady) return;
                        narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyResumedEscape(resumed);
                        stage = 20;
                        break;
                    case 20:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        stage = 21;
                        break;
                    case 21:
                        if (SceneManager.GetActiveScene().name != "Chapter01_Veins" || LoadingScreen.IsLoading) return;
                        var restoredVeins = Object.FindFirstObjectByType<GameSaveSession>();
                        if (restoredVeins == null || !restoredVeins.IsReady) return;
                        ChapterOneOpeningPlayModeChecks.VerifyResumedVeinsArrival(restoredVeins);
                        SessionState.SetBool(Prefix + "checkOrdeal", false);
                        if (SessionState.GetBool(Prefix + "checkJonah", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyJonah(restoredVeins);
                            stage = 22;
                            break;
                        }
                        Stop();
                        break;
                    case 22:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkFirstBattito", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyFirstBattito(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 23;
                            break;
                        }
                        Stop();
                        break;
                    case 23:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkOutletGallery", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyOutletAndGallery(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 24;
                            break;
                        }
                        Stop();
                        break;
                    case 24:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkReturnCheckpoint", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyReturnAndCheckpoint(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 25;
                            break;
                        }
                        Stop();
                        break;
                    case 25:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkThreeCurrents", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyThreeCurrents(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 26;
                            break;
                        }
                        Stop();
                        break;
                    case 26:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkOutletGuard", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyOutletGuard(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 27;
                            break;
                        }
                        Stop();
                        break;
                    case 27:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkDam", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyDam(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 28;
                            break;
                        }
                        Stop();
                        break;
                    case 28:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkVeinsExit", false))
                        {
                            var fixture = Object.FindFirstObjectByType<GameSaveSession>().CaptureCurrentStateSnapshot();
                            Require(fixture != null && fixture.sceneName == "Chapter01_Veins" &&
                                !fixture.unlockedFlags.Contains(GameProgressFlags.VeinsCleared.ToLowerInvariant()), "Natural exit fixture is not a pre-exit state.");
                            File.WriteAllText(VeinsExitFixturePath, JsonUtility.ToJson(fixture, true));
                            Debug.Log("Captured a diagnostic pre-exit fixture from the natural New Game path, not a forced combat result.");
                        }
                        if (SessionState.GetBool(Prefix + "checkMaintenanceElite", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyMaintenanceElite(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 29;
                            break;
                        }
                        goto case 30;
                    case 29:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        goto case 30;
                    case 30:
                        if (SessionState.GetBool(Prefix + "checkVeinsExit", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyVeinsExit(Object.FindFirstObjectByType<GameSaveSession>());
                            stage = 31;
                            break;
                        }
                        Stop();
                        break;
                    case 31:
                        if (narrativeChecks.MoveNext()) return;
                        narrativeChecks = null;
                        if (SessionState.GetBool(Prefix + "checkCrossroads", false))
                        {
                            SessionState.SetBool(Prefix + "checkCrossroads", false);
                            narrativeChecks = ChapterOneCrossroadsPlayModeChecks.Verify(Object.FindFirstObjectByType<GameSaveSession>());
                            break;
                        }
                        Stop();
                        break;
                    case 32:
                        bool panoramaOnly = SessionState.GetBool(Prefix + "checkPanoramaOnly", false);
                        bool crossroadsOnly = SessionState.GetBool(Prefix + "checkCrossroadsOnly", false);
                        bool shelterOnly = SessionState.GetBool(Prefix + "checkShelterOnly", false);
                        bool morningOnly = SessionState.GetBool(Prefix + "checkMorningOnly", false);
                        string fixturePath = morningOnly ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ShelterClosedNaturalFixture.json"))
                            : shelterOnly ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ShelterDiscoveredFixture.json"))
                            : crossroadsOnly ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "CrossroadsNaturalFixture.json"))
                            : panoramaOnly ? PanoramaFixturePath : VeinsExitFixturePath;
                        Require(File.Exists(fixturePath), "Run the natural route/threshold diagnostics before focused presentation diagnostics.");
                        var exitFixture = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(fixturePath));
                        Require(exitFixture != null && exitFixture.sceneName == (shelterOnly || morningOnly ? "Chapter01_SaDomu" : "Chapter01_Veins") &&
                            exitFixture.unlockedFlags.Contains(GameProgressFlags.VeinsCleared.ToLowerInvariant()) == (panoramaOnly || crossroadsOnly || shelterOnly || morningOnly) &&
                            exitFixture.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()) == (crossroadsOnly || shelterOnly || morningOnly) &&
                            exitFixture.unlockedFlags.Contains(GameProgressFlags.SaDomuFound.ToLowerInvariant()) == (shelterOnly || morningOnly), "Invalid exit/panorama/crossroads/shelter diagnostic fixture.");
                        // Slot zero belongs to the New Game overwrite fixture; do not replace its save identity.
                        exitFixture.slotIndex = 1;
                        Require(GameSaveManager.Save(exitFixture) && GameSaveSession.QueueRestoreForNextScene(exitFixture), "Could not stage the focused exit fixture.");
                        if (morningOnly) ChapterOneMorningPlayModeChecks.IsolateFixtureLoad();
                        LoadingScreen.LoadScene(exitFixture.sceneName);
                        stage = 33;
                        break;
                    case 33:
                        if (SceneManager.GetActiveScene().name != (SessionState.GetBool(Prefix + "checkShelterOnly", false) || SessionState.GetBool(Prefix + "checkMorningOnly", false) ? "Chapter01_SaDomu" : "Chapter01_Veins") || LoadingScreen.IsLoading || !GameSaveSession.IsGameplayReady) return;
                        var fixtureSession = Object.FindFirstObjectByType<GameSaveSession>();
                        if (fixtureSession == null || !fixtureSession.IsReady) return;
                        if (SessionState.GetBool(Prefix + "checkMorningOnly", false))
                        {
                            narrativeChecks = ChapterOneCrossroadsPlayModeChecks.VerifyMorningOnly(fixtureSession);
                            stage = 31;
                            break;
                        }
                        if (SessionState.GetBool(Prefix + "checkShelterOnly", false))
                        {
                            narrativeChecks = ChapterOneCrossroadsPlayModeChecks.VerifyShelterOnly(fixtureSession);
                            stage = 31;
                            break;
                        }
                        if (SessionState.GetBool(Prefix + "checkCrossroadsOnly", false))
                        {
                            SessionState.SetBool(Prefix + "checkCrossroads", false);
                            narrativeChecks = ChapterOneCrossroadsPlayModeChecks.Verify(fixtureSession, SessionState.GetBool(Prefix + "checkShelter", false));
                            stage = 31;
                            break;
                        }
                        if (SessionState.GetBool(Prefix + "checkMaintenanceElite", false))
                        {
                            narrativeChecks = ChapterOneOpeningPlayModeChecks.VerifyMaintenanceElite(fixtureSession);
                            stage = 29;
                            break;
                        }
                        narrativeChecks = SessionState.GetBool(Prefix + "checkPanorama", false)
                            ? ChapterOnePanoramaPlayModeChecks.Verify(fixtureSession, !SessionState.GetBool(Prefix + "checkPanoramaOnly", false))
                            : ChapterOneOpeningPlayModeChecks.VerifyVeinsExit(fixtureSession);
                        stage = 31;
                        break;
                }
            }
            catch (Exception exception)
            {
                SessionState.SetString(Prefix + "error", exception.ToString());
                Stop();
            }
        }

        private static bool FindMenu()
        {
            controller = Object.FindFirstObjectByType<MainMenuController>();
            view = Object.FindFirstObjectByType<MainMenuView>();
            return controller != null && view != null;
        }

        private static void VerifyWakeupFrame(DialogueController dialogue)
        {
            var director = Object.FindFirstObjectByType<CellsOpeningDirector>();
            var flow = Object.FindFirstObjectByType<StoryFlowController>();
            Require(director != null && director.IsSeated && Time.timeScale == 0f,
                "Waking dialogue did not keep Kaelo seated and gameplay suspended.");
            var sprite = Object.FindFirstObjectByType<DiviniumShardana.Gameplay.PlayerMotor>().GetComponentInChildren<DiviniumShardana.Gameplay.PlayerSpritePresenter>();
            Require(sprite.ActivePose == DiviniumShardana.Gameplay.PlayerSpritePose.Seated && sprite.Renderer.sprite.name.Contains("seduto_rialzato"),
                "Waking dialogue has a staging flag but does not actually render the seated author sprite.");
            Require(sprite.Renderer.sprite.name.EndsWith("_03_64x64"), "Kaelo animated a standing frame during his seated thoughts.");
            if (wakeFailureInjected && flow.LastCommitError != null)
            { Click(dialogue.View.AdvanceButton); return; }
            if (!dialogue.IsCurrentLineComplete) { Click(dialogue.View.AdvanceButton); return; }
            int index = dialogue.CurrentNode.nodeId == "line_0" ? 0 : 1;
            Require(!NarrativeSlideshowController.IsPlaying && dialogue.View.SpeakerNameText.text == "Kaelo" && dialogue.CurrentNode.innerThought &&
                dialogue.View.LineText.fontStyle == FontStyle.Italic && dialogue.View.LineText.text ==
                ChapterOneCellsOpeningBuilder.Thoughts[index], "Waking thoughts changed or were attributed to an external speaker.");
            if (wakeSlides.Add(index))
            {
                readyAt = EditorApplication.timeSinceStartup + (index == 0 ? 2.6 : .2);
                return;
            }
            if (index == 1 && !wakeFailureInjected)
            {
                var session = Object.FindFirstObjectByType<GameSaveSession>();
                string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
                string before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                Click(dialogue.View.AdvanceButton);
                if (flow.LastCommitError != null)
                {
                    Require(!flow.State.IsSequenceCompleted(CellsOpeningDirector.WakeSequenceId) &&
                        director.IsSeated && !session.SaveNow() && File.ReadAllText(path) == before,
                        "Failed waking completion exposed gameplay or partially changed the save.");
                    File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "CellsWakeupPendingFixture.json")), before);
                    Directory.Delete(temporary); wakeFailureInjected = true;
                    if (SessionState.GetBool(Prefix + "checkWakeResume", false) && !SessionState.GetBool(Prefix + "wakeResumeQueued", false))
                    {
                        expected = GameSaveManager.Load(session.ActiveSlotIndex);
                        SessionState.SetBool(Prefix + "wakeResumeQueued", true);
                        LoadingScreen.LoadScene("MainMenu"); stage = 9;
                    }
                }
                return;
            }
            EventSystem.current.SetSelectedGameObject(dialogue.View.AdvanceButton.gameObject);
            ExecuteEvents.Execute(dialogue.View.AdvanceButton.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        private static void VerifyStandUpFrame(CellsOpeningDirector director)
        {
            standObserved = true;
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var sprite = Object.FindFirstObjectByType<DiviniumShardana.Gameplay.PlayerMotor>().GetComponentInChildren<DiviniumShardana.Gameplay.PlayerSpritePresenter>();
            Require(!DialogueController.IsDialogueActive && !DialogueController.Instance.View.gameObject.activeInHierarchy &&
                Time.timeScale == 0 && session.IsSavingSuspended && !session.SaveNow() &&
                !DiviniumShardana.Gameplay.PlayerInputReader.CanReadGameplayInput && !director.View.panel.gameObject.activeInHierarchy,
                "Stand-up began before dialogue closed, exposed the tutorial, or released input/saving early.");
            standFrames.Add(sprite.Renderer.sprite.name);
            var pause = Object.FindFirstObjectByType<PauseMenuController>();
            if (!standPauseChecked && director.StandUpProgress > .15f)
            {
                standPauseChecked = true; pausedStandProgress = director.StandUpProgress;
                pause.OpenPauseMenu(); standResumeAt = EditorApplication.timeSinceStartup + .3d;
            }
            else if (standPauseChecked && !standResumed)
            {
                Require(Mathf.Abs(director.StandUpProgress - pausedStandProgress) < .001f, "Stand-up progressed under the pause menu.");
                if (EditorApplication.timeSinceStartup >= standResumeAt) { pause.ResumeGame(); standResumed = true; }
            }
        }

        private static void ShowMenu()
        {
            typeof(MainMenuController).GetMethod("ShowMainMenu", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, null);
        }

        private static bool Visible(CanvasGroup group) => group != null &&
            group.gameObject.activeInHierarchy && group.alpha >= 0.99f && group.interactable;

        private static void Click(Button button)
        {
            Require(button != null && button.gameObject.activeInHierarchy && button.IsInteractable(),
                "The menu command is not available.");
            button.onClick.Invoke();
        }

        private static void CapturePrologueFrame(NarrativeSlideshowController slideshow, bool black = false)
        {
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(640, 480), new Vector2Int(1720, 720) })
                for (int subtitleSize = 0; subtitleSize <= (black ? 0 : 2); subtitleSize++)
                    CapturePrologueViewport(slideshow, size.x, size.y, black, subtitleSize);
        }

        private static void CapturePrologueViewport(NarrativeSlideshowController slideshow, int width, int height, bool black, int subtitleSize)
        {
            Camera camera = Camera.main;
            Require(camera != null, "Prologue has no capture camera.");
            Canvas canvas = slideshow.View.canvas;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            float previousScale = canvas.scaleFactor;
            bool previousScalerEnabled = scaler.enabled;
            float previousAspect = camera.aspect;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            GameSettingsData previousSettings = GameSettingsStore.Load();
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                target.Create();
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .1f;
                // Batch GameView remains 640x480; emulate this canvas's authored screen-size scaling for each render target.
                Require(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                    scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, "Unsupported prologue capture scaling.");
                scaler.enabled = false;
                canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(
                    Mathf.Log((float)width / scaler.referenceResolution.x, 2f),
                    Mathf.Log((float)height / scaler.referenceResolution.y, 2f), scaler.matchWidthOrHeight));
                var settings = previousSettings.Clone();
                settings.subtitleSizeIndex = subtitleSize;
                settings.highContrast = subtitleSize == 2;
                settings.subtitleBackgroundIndex = subtitleSize == 2 ? 2 : 1;
                slideshow.View.ApplySubtitleAccessibility(settings);
                slideshow.View.RefreshResponsiveLayout();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Canvas.ForceUpdateCanvases();
                Require(Mathf.Abs(canvas.pixelRect.width - width) < 1f && Mathf.Abs(canvas.pixelRect.height - height) < 1f,
                    "Prologue canvas did not adopt the requested capture viewport.");
                if (!black)
                {
                    foreach (Text text in new[] { slideshow.View.bodyText, slideshow.View.speakerNameText,
                        slideshow.View.continueLabel, slideshow.View.skipLabel })
                    {
                        if (!text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) continue;
                        var rect = text.rectTransform.rect;
                        float overhang = Mathf.Max(2f, text.fontSize * .5f);
                        Require(text.cachedTextGenerator.characterCountVisible >= text.text.TrimEnd().Length,
                            "Prologue text was truncated at " + width + "x" + height + ": " + text.name);
                        foreach (var vertex in text.cachedTextGenerator.verts)
                        {
                            Vector3 local = vertex.position / text.pixelsPerUnit;
                            Require(local.x >= rect.xMin - overhang && local.x <= rect.xMax + overhang &&
                                local.y >= rect.yMin - overhang && local.y <= rect.yMax + overhang,
                                "Prologue text exceeds its bounds at " + width + "x" + height + ": " + text.name);
                        }
                        float minimum = text == slideshow.View.bodyText
                            ? slideshow.View.minimumBodyPixels * GameSettingsStore.GetSubtitleScale(subtitleSize)
                            : slideshow.View.minimumLabelPixels;
                        float pixels = text.resizeTextForBestFit ? text.cachedTextGenerator.fontSizeUsedForBestFit
                            : text.fontSize * canvas.scaleFactor;
                        Require(pixels >= Mathf.Floor(minimum), "Prologue font is too small at " + width + "x" + height +
                            ": " + text.name + " (" + pixels + " pixels).");
                    }
                    UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(slideshow.View, "Prologue " + width + "x" + height);
                    if (width < slideshow.View.compactBelowWidth || height < slideshow.View.compactBelowHeight)
                        Require(slideshow.View.backgroundImage.rectTransform.anchorMin.y >= slideshow.View.subtitleBackground.rectTransform.anchorMax.y,
                            "Compact subtitles still cover the prologue illustration.");
                }
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                if (black)
                    Require(texture.GetPixels32().All(pixel => pixel.r <= 2 && pixel.g <= 2 && pixel.b <= 2),
                        "The prologue black frame still contains visible UI or world pixels.");
                else
                {
                    Require(texture.GetPixels32().Select(pixel => ((int)pixel.r << 16) | ((int)pixel.g << 8) | pixel.b)
                        .Distinct().Take(40).Count() == 40, "Prologue image capture is blank.");
                    Require(slideshow.View.backgroundImage.color == Color.white && slideshow.View.illustrationVeil.color.a == 0,
                        "Slideshow illustration is still tinted or darkened.");
                    if (subtitleSize == 0) VerifyUnfilteredIllustration(slideshow, camera, texture, width, height);
                }
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                    (slideshow.ActiveSlideshow.SlideshowId == CellsOpeningDirector.WakeSequenceId ? "CellsWakeupReadable_" : "PrologueReadable_") +
                    width + "x" + height + "_Size" + subtitleSize));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, black ? "EndBlack.png" : (slideshow.SlideIndex + 1).ToString("00") + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousDistance;
                canvas.scaleFactor = previousScale;
                scaler.enabled = previousScalerEnabled;
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                slideshow.View.ApplySubtitleAccessibility(previousSettings);
                slideshow.View.RefreshResponsiveLayout();
                RenderTexture.active = previousActive;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
                Canvas.ForceUpdateCanvases();
            }
        }

        private static void VerifyUnfilteredIllustration(NarrativeSlideshowController slideshow, Camera camera,
            Texture2D texture, int width, int height)
        {
            var actual = texture.GetPixels32();
            var veil = slideshow.View.illustrationVeil;
            bool wasEnabled = veil.enabled;
            try
            {
                veil.enabled = false;
                Canvas.ForceUpdateCanvases(); camera.Render();
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                var unfiltered = texture.GetPixels32();
                for (int y = 45; y <= 85; y += 10)
                    for (int x = 10; x <= 90; x += 10)
                    {
                        int index = (height * y / 100) * width + width * x / 100;
                        var a = actual[index]; var b = unfiltered[index];
                        Require(Mathf.Abs(a.r - b.r) <= 2 && Mathf.Abs(a.g - b.g) <= 2 && Mathf.Abs(a.b - b.b) <= 2,
                            "Slideshow differs from its unfiltered rendering: slide " + slideshow.SlideIndex + ", " + width + "x" + height);
                    }
            }
            finally
            {
                veil.enabled = wasEnabled;
                texture.SetPixels32(actual); texture.Apply();
            }
        }

        private static void Next()
        {
            Debug.Log("New-game/save smoke completed stage " + stage);
            stage++;
            readyAt = EditorApplication.timeSinceStartup + 1d;
        }

        private static void Stop()
        {
            ChapterOneMorningPlayModeChecks.ReleaseFixtureIsolation();
            (narrativeChecks as IDisposable)?.Dispose();
            narrativeChecks = null;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= HandleLog;
            EditorApplication.ExitPlaymode();
        }

        private static void Finish()
        {
            LoadingFadePlayModeObserver.End();
            if (SessionState.GetBool(Prefix + "checkIntegral", false) || SessionState.GetBool(Prefix + "checkPrologue", false) ||
                SessionState.GetBool(Prefix + "checkCellsOpening", false))
            {
                GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Prefix + "integralSettings", "")));
                if (SessionState.GetBool(Prefix + "hadLanguage", false))
                    PlayerPrefs.SetString("divinium.language", SessionState.GetString(Prefix + "previousLanguage", "en"));
                else PlayerPrefs.DeleteKey("divinium.language");
                PlayerPrefs.Save();
            }
            SessionState.SetBool(Prefix + "running", false);
            StorageOverride.SetValue(null, null);
            if (SessionState.GetBool(Prefix + "hadSlot", false))
                GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Prefix + "previousSlot", -1);
            else
            {
                PlayerPrefs.DeleteKey(GameSaveManager.ActiveSlotPreferenceKey);
                PlayerPrefs.Save();
            }
            string directory = SessionState.GetString(Prefix + "directory", "");
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory)) Directory.Delete(directory, true);
            string error = SessionState.GetString(Prefix + "error", "");
            error = ChapterOneWorldAudioPlayModeChecks.Complete(error);
            error = CellsNpcCameraPlayModeChecks.Complete(error);
            if (string.IsNullOrEmpty(error)) Debug.Log("New-game/save Play Mode smoke test passed.");
            else Debug.LogError("New-game/save Play Mode smoke test failed: " + error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        private static void CheckMenuMusic()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MainMenuMusicBuilder.ClipPath);
            var source = controller.GetComponents<AudioSource>().SingleOrDefault(candidate => candidate.clip == clip);
            Require(source != null && source.isPlaying && source.loop, "Approved menu theme is not playing in a loop.");
            Require(source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == "Music",
                "Menu music bypasses the Music mixer.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        [Serializable]
        private sealed class QuestList
        {
            public System.Collections.Generic.List<QuestSaveData> values;
        }

        [Serializable]
        private sealed class InventoryList
        {
            public System.Collections.Generic.List<InventoryItemSaveData> values;
        }
    }
}
