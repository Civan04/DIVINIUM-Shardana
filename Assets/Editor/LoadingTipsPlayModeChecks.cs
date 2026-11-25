using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Waits = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class LoadingTipsPlayModeChecks
    {
        private const string Key = "divinium.loading_tips.";
        private static readonly Stack<IEnumerator> work = new Stack<IEnumerator>();
        private static readonly HashSet<LoadingTransitionStyle> contentSeen = new HashSet<LoadingTransitionStyle>();
        private static readonly HashSet<LoadingTransitionStyle> blackSeen = new HashSet<LoadingTransitionStyle>();
        private static readonly FieldInfo storage = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.NonPublic | BindingFlags.Static);
        private static double deadline;
        private static int lastFrame;
        private static float progress;
        private static float cinematicStarted;
        static LoadingTipsPlayModeChecks() => EditorApplication.playModeStateChanged += Changed;

        public static void RunFromCommandLine()
        {
            Require(Application.companyName == "Divinium Save Verification" && (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-loading-real")), "Use the isolated verification checkout.");
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            SessionState.SetString(Key + "locale", LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en");
            SessionState.SetString(Key + "directory", Path.Combine(Path.GetTempPath(), "divinium-loading-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity"); EditorApplication.EnterPlaymode();
        }

        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                storage.SetValue(null, new GameSaveStorage(SessionState.GetString(Key + "directory", "")));
                Directory.CreateDirectory(SessionState.GetString(Key + "directory", ""));
                var settings = GameSettingsStore.Load(); settings.reduceMotion = false; GameSettingsStore.Save(settings);
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en");
                deadline = EditorApplication.timeSinceStartup + 240; lastFrame = -1; progress = -1; cinematicStarted = -1;
                contentSeen.Clear(); blackSeen.Clear(); work.Clear(); work.Push(Verify());
                LoadingFadePlayModeObserver.Begin(); EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick; LoadingFadePlayModeObserver.End(); SessionState.SetBool(Key + "running", false);
            storage.SetValue(null, null); GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + "settings", "")));
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(SessionState.GetString(Key + "locale", "en"));
            string directory = SessionState.GetString(Key + "directory", ""); if (Directory.Exists(directory)) Directory.Delete(directory, true);
            string error = SessionState.GetString(Key + "error", "");
            Debug.Log(string.IsNullOrEmpty(error) ? "LOADING TIPS PLAY MODE PASS: menu save load/new game, adjacent story travel, inn discovery, world fast travel, black menu return/cinematic, contextual tips and resource preservation; isolated fixtures, not an integral C1 run." : "LOADING TIPS PLAY MODE FAILED: " + error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return; lastFrame = Time.frameCount;
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Loading checks timed out.");
                LoadingFadePlayModeObserver.CheckFrame(); ObserveContent();
                while (work.Count > 0)
                {
                    var next = work.Peek(); if (!next.MoveNext()) { (work.Pop() as IDisposable)?.Dispose(); continue; }
                    if (next.Current is IEnumerator child) { work.Push(child); continue; } return;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetString(Key + "error", error.ToString());
                while (work.Count > 0) (work.Pop() as IDisposable)?.Dispose();
            }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static void ObserveContent()
        {
            if (!LoadingScreen.IsLoading) return;
            var loading = LoadingScreen.Instance; var view = loading.GetComponentInChildren<LoadingScreenView>(true);
            if (loading.Phase == LoadingScreenPhase.FadingOut) { progress = -1; cinematicStarted = -1; }
            if (!LoadingScreen.ShowsLoadingContent(loading.ActiveTransitionStyle))
            {
                blackSeen.Add(loading.ActiveTransitionStyle);
                Require(view.ContentGroup.alpha == 0 && view.SpiralGroup.alpha == 0 && loading.ActiveTipId == "", "Ordinary travel exposed a loading panel.");
                if (loading.ActiveTransitionStyle == LoadingTransitionStyle.Cinematic)
                {
                    if (loading.Phase == LoadingScreenPhase.Loading && cinematicStarted < 0) cinematicStarted = Time.unscaledTime;
                    if (loading.Phase == LoadingScreenPhase.FadingIn && cinematicStarted >= 0)
                        Require(Time.unscaledTime - cinematicStarted >= 1.8f, "The authored cinematic black hold was removed.");
                }
            }
            else if (view.ContentGroup.alpha > .1f && loading.Phase == LoadingScreenPhase.Loading)
            {
                contentSeen.Add(loading.ActiveTransitionStyle);
                var tip = LoadingTipCatalog.All.Single(t => t.Id == loading.ActiveTipId);
                if (loading.ActiveTransitionStyle == LoadingTransitionStyle.NewGame)
                    Require(tip.Unlock == LoadingTipUnlock.Always, "New Game leaked a previous party's discoveries.");
                Require(view.ProgressFill.anchorMax.x >= progress, "Visible progress moved backwards."); progress = view.ProgressFill.anchorMax.x;
            }
        }

        private static IEnumerator Verify()
        {
            yield return Waits.Delay(.4f);
            var source = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(ChapterOneIntegralPlayModeChecks.CompletedSavePath));
            source.slotIndex = 0; source.sceneName = "CheatRoom"; source.player.position = new SerializableVector3(Vector3.zero);
            source.unlockedFlags.Add(GameProgressFlags.FastTravelUnlocked); source.EnsureDefaults();
            Require(GameSaveManager.Save(source), "Cannot stage private earned C1 fixture.");
            MenuCommand("LoadGameFromSlot", 0); yield return Arrive("CheatRoom");
            Require(LoadingScreen.Instance.ActiveTransitionStyle == LoadingTransitionStyle.SavedGame, "Menu load used a scene-boundary presentation.");
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var home = Object.FindFirstObjectByType<GameMenuController>().View.worldMapView.definition.Find("ft_sa_domu");
            var inn = Object.FindObjectsByType<InnInteractable>(FindObjectsSortMode.None).First(i => i.RegistersFastTravelVisit && i.City != null);
            var player = Object.FindFirstObjectByType<PlayerMotor>(); var body = player.GetComponent<CharacterController>();
            body.enabled = false; player.transform.position = inn.InteractionTransform.position; body.enabled = true; player.StopMotion(); Physics.SyncTransforms();
            var travel = Object.FindFirstObjectByType<FastTravelService>(); travel.RegisterInnVisited(inn);
            Require(travel.IsInnVisited(inn.City.CityId), "Actual inn visit did not register.");
            source = session.CaptureCurrentStateSnapshot();
            Require(GameSaveManager.Save(source), "Cannot preserve source resources and inn discovery.");
            Require(StorySceneTransitionService.TryTravel("Chapter01_SaDomu", "sa_domu_entry", session), "Ordinary scene travel failed.");
            yield return Arrive("Chapter01_SaDomu");
            Require(LoadingScreen.Instance.ActiveTransitionStyle == LoadingTransitionStyle.Standard, "Ordinary travel used the fast-travel screen.");
            Require(GameSaveSession.QueueRestoreForNextScene(source), "Cannot stage the source restore.");
            LoadingScreen.LoadScene("CheatRoom", LoadingTransitionStyle.SavedGame); yield return Arrive("CheatRoom");
            travel = Object.FindFirstObjectByType<FastTravelService>();
            Require(travel.GetAvailability(home) == FastTravelAvailability.Available && travel.TryFastTravel(home), "Native world fast travel was rejected.");
            yield return Arrive("Chapter01_SaDomu");
            Require(LoadingScreen.Instance.ActiveTransitionStyle == LoadingTransitionStyle.FastTravel, "Fast travel did not request its loading panel.");
            var arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None).Single(a => a.ArrivalId == "sa_domu_entry");
            Require(Vector3.Distance(Object.FindFirstObjectByType<PlayerMotor>().transform.position, arrival.ArrivalPosition) < .25f, "Fast travel missed its validated arrival.");
            session = Object.FindFirstObjectByType<GameSaveSession>(); Require(session.SaveNow(), "Cannot persist travel arrival.");
            var after = GameSaveManager.Load(0);
            Require(after.bronze == source.bronze && JsonUtility.ToJson(after.party) == JsonUtility.ToJson(source.party), "Travel changed party resources.");
            LoadingScreen.LoadScene("MainMenu"); yield return Arrive("MainMenu");
            MenuCommand("StartNewGameInSlot", 1); yield return Arrive("Chapter01_Cells");
            Require(LoadingScreen.Instance.ActiveTransitionStyle == LoadingTransitionStyle.NewGame, "New Game lost its presentation.");
            LoadingScreen.LoadScene("MainMenu"); yield return Arrive("MainMenu");
            MenuCommand("LoadGameFromSlot", 0); yield return Arrive("Chapter01_SaDomu");
            Require(GameSaveSession.QueueRestoreForNextScene(GameSaveManager.Load(0)), "Cannot stage cinematic fixture.");
            LoadingScreen.LoadScene("Chapter01_SaDomu", LoadingTransitionStyle.Cinematic); yield return Arrive("Chapter01_SaDomu");
            Require(contentSeen.IsSupersetOf(new[] { LoadingTransitionStyle.NewGame, LoadingTransitionStyle.SavedGame, LoadingTransitionStyle.FastTravel }), "An approved loading panel never appeared.");
            Require(blackSeen.IsSupersetOf(new[] { LoadingTransitionStyle.Standard, LoadingTransitionStyle.Cinematic }), "A black-only transfer was not observed.");
            if (!Application.isBatchMode) yield return CapturePreviews();
        }

        private static void MenuCommand(string name, int slot)
        {
            var menu = Object.FindFirstObjectByType<MainMenuController>(); Require(menu != null, "No main menu callback target.");
            typeof(MainMenuController).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(menu, new object[] { slot });
            Require(LoadingScreen.IsLoading, "The menu callback did not start loading.");
        }

        private static IEnumerator Arrive(string name) => Waits.Wait(() => SceneManager.GetActiveScene().name == name && !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady, "Transfer did not finish: " + name, 40);

        private static IEnumerator CapturePreviews()
        {
            var prefab = Resources.Load<GameObject>("UI/LoadingScreen");
            var root = Object.Instantiate(prefab.GetComponentInChildren<LoadingScreenView>(true).gameObject);
            try
            {
                var view = root.GetComponent<LoadingScreenView>(); view.SetVisibleImmediate(true); view.ContentGroup.alpha = view.SpiralGroup.alpha = 1;
                view.ProgressText.text = "67%"; view.ProgressFill.anchorMax = new Vector2(.67f, 1);
                foreach (string language in new[] { "en", "it" })
                foreach (var size in new[] { new Vector2Int(640, 360), new Vector2Int(1920, 1080), new Vector2Int(3440, 1440) })
                {
                    view.TitleText.text = language == "it" ? "Caricamento" : "Loading";
                    var tip = LoadingTipCatalog.All.OrderByDescending(t => language == "it" ? t.Italian.Length : t.English.Length).First();
                    view.TipText.text = (language == "it" ? "Suggerimento: " + tip.Italian : "Tip: " + tip.English);
                    var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"); var window = EditorWindow.GetWindow(type);
                    type.GetMethod("SetCustomResolution", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(window, new object[] { new Vector2(size.x, size.y), "DIVINIUM Loading Verification" }); window.Repaint();
                    yield return Waits.Wait(() => Screen.width == size.x && Screen.height == size.y, "Game View size did not settle.", 15);
                    yield return Waits.Delay(.3f); view.RefreshTipLayout(); Canvas.ForceUpdateCanvases();
                    Require(view.TipText.cachedTextGenerator.characterCountVisible >= view.TipText.text.Length, "Loading preview clipped text.");
                    string directory = "Library/LoadingTipsChecks"; Directory.CreateDirectory(directory);
                    string file = Path.GetFullPath(directory + "/Loading_" + language + "_" + size.x + ".png");
                    if (File.Exists(file)) File.Delete(file); ScreenCapture.CaptureScreenshot(file);
                    yield return Waits.Wait(() => File.Exists(file), "Loading screenshot did not finish.", 15);
                }
            }
            finally { Object.Destroy(root); }
        }

        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
