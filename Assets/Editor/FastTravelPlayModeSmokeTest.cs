using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Supersedes the old local-marker teleport smoke with inn-only world-map checks.
    [InitializeOnLoad]
    public static class FastTravelPlayModeSmokeTest
    {
        private const string Key = "divinium.world_map_smoke.";
        private static readonly Stack<IEnumerator> Work = new Stack<IEnumerator>();
        private static double deadline;
        private static int lastFrame;
        static FastTravelPlayModeSmokeTest() { EditorApplication.playModeStateChanged += State; }
        [MenuItem("DIVINIUM/Map/Run World Map Play Mode Smoke Test")]
        public static void Run() => RunFromCommandLine();
        public static void RunFromCommandLine() => Start(false);
        public static void RunHomeTravelFromCommandLine() => Start(true);
        public static void RunCartographyFromCommandLine() => Start(false, true);
        public static void RunMissionsFromCommandLine() => Start(false, false, true);
        public static void RunInventoryFromCommandLine() => Start(false, false, false, true);
        public static void RunPartyFromCommandLine() => Start(false, false, false, false, true);
        public static void RunShopFromCommandLine() => Start(false, false, false, false, false, true);
        public static void RunEconomyFromCommandLine() => Start(false, false, false, false, false, false, true);
        private static void Start(bool homeTravel, bool cartography = false, bool missions = false, bool inventory = false, bool party = false, bool shop = false, bool economy = false)
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key + "run", true); SessionState.EraseString(Key + "error");
            SessionState.SetBool(Key + "home", homeTravel);
            SessionState.SetBool(Key + "cartography", cartography);
            SessionState.SetBool(Key + "missions", missions);
            SessionState.SetBool(Key + "inventory", inventory);
            SessionState.SetBool(Key + "party", party);
            SessionState.SetBool(Key + "shop", shop);
            SessionState.SetBool(Key + "economy", economy);
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var data = new SerializedObject(Object.FindFirstObjectByType<GameSaveSession>());
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" }) data.FindProperty(field).boolValue = false;
            if (economy) data.FindProperty("autoSaveIntervalSeconds").floatValue = 0;
            data.ApplyModifiedPropertiesWithoutUndo(); EditorApplication.EnterPlaymode();
        }
        private static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "run", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + (SessionState.GetBool(Key + "party", false) ? 240 : 150); lastFrame = -1;
                Work.Clear(); Work.Push(SessionState.GetBool(Key + "economy", false) ? EconomyRevisionPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "shop", false) ? ShopPresentationPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "party", false) ? JournalPartyPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "inventory", false) ? JournalInventoryPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "missions", false) ? JournalMissionsPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "cartography", false) ? WorldMapCartographyPlayModeChecks.Verify() :
                    SessionState.GetBool(Key + "home", false) ? WorldMapHomeTravelPlayModeChecks.Verify() : WorldMapPlayModeChecks.Verify());
                EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key + "run", false);
            string error = SessionState.GetString(Key + "error", "");
            string success = SessionState.GetBool(Key + "economy", false) ? "Economy revision and future-city prototypes Play Mode passed." :
                SessionState.GetBool(Key + "shop", false) ? "Shop presentation and native trade Play Mode passed." :
                SessionState.GetBool(Key + "party", false) ? "Journal eight-slot party Play Mode passed." :
                SessionState.GetBool(Key + "inventory", false) ? "Journal inventory presentation Play Mode passed." :
                SessionState.GetBool(Key + "missions", false) ? "Journal missions presentation Play Mode passed." :
                SessionState.GetBool(Key + "cartography", false) ? "Sinis cartography Play Mode passed." :
                SessionState.GetBool(Key + "home", false) ? "World map Home travel Play Mode passed." :
                "World map Play Mode passed: separate views, native input, zoom/pan, inn persistence, travel guards, IT/EN at three viewports.";
            Debug.Log(string.IsNullOrEmpty(error) ? success : error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }
        private static void Tick()
        {
            if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("World map smoke timed out.");
                while (Work.Count > 0)
                {
                    var routine = Work.Peek();
                    if (!routine.MoveNext()) { (Work.Pop() as IDisposable)?.Dispose(); continue; }
                    if (routine.Current is IEnumerator child) { Work.Push(child); continue; }
                    return;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error); SessionState.SetString(Key + "error", error.ToString());
                while (Work.Count > 0) (Work.Pop() as IDisposable)?.Dispose();
            }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
    }
}
