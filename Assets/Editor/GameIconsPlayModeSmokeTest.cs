using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameIconsPlayModeSmokeTest
    {
        private const string Key = "divinium.game_icons_smoke.";
        private static readonly Stack<IEnumerator> Work = new Stack<IEnumerator>();
        private static double deadline;
        private static int lastFrame;
        static GameIconsPlayModeSmokeTest() { EditorApplication.playModeStateChanged += State; }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key + "run", true); SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var data = new SerializedObject(session);
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                data.FindProperty(field).boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo(); EditorApplication.EnterPlaymode();
        }

        private static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "run", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                deadline = EditorApplication.timeSinceStartup + 90; lastFrame = -1;
                Work.Clear(); Work.Push(Check()); EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick;
            string error = SessionState.GetString(Key + "error", ""); SessionState.SetBool(Key + "run", false);
            Debug.Log(string.IsNullOrEmpty(error) ? "Game icons Play Mode passed: native IT/EN Party and Inventory renders, three viewports, no identity overlap." : error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Game icons smoke timed out.");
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
                SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error);
                while (Work.Count > 0) (Work.Pop() as IDisposable)?.Dispose();
            }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            while (!GameSaveSession.IsGameplayReady || !LocalizationSettings.InitializationOperation.IsDone) yield return null;
            var menu = Object.FindFirstObjectByType<GameMenuController>();
            var view = Object.FindFirstObjectByType<GameMenuView>(FindObjectsInactive.Include);
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var items = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            foreach (var item in items.Items) inventory.AddItem(item.ItemId, 1);
            foreach (string id in new[] { "kaelo", "jonah", "arua", "silar", "tiria" }) party.Recruit(id, 5);
            party.SetActiveParty(new[] { "kaelo", "jonah", "arua", "silar" });
            yield return GameMenuPresentationPlayModeChecks.Verify(menu, view);
            var previousLocale = LocalizationSettings.SelectedLocale;
            try
            {
                menu.OpenGameMenu();
                foreach (string language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.First(locale => locale.Identifier.Code == language);
                    menu.ShowPartyPanel(); yield return null;
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("GameIcons_Party_" + language + "_" + size.x + ".png", size.x, size.y, () => {
                            Canvas.ForceUpdateCanvases();
                            var icons = view.partyIdentityIcons;
                            var label = view.partyRoleText.rectTransform;
                            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(label.parent, label);
                            foreach (var image in new[] { icons.NatureIcon, icons.ElementIcon })
                            {
                                if (image.sprite == null || !image.gameObject.activeInHierarchy) throw new InvalidOperationException("Missing Party identity icon.");
                                var iconBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(label.parent, image.rectTransform);
                                if (iconBounds.max.x > bounds.min.x + .1f) throw new InvalidOperationException("Party identity icons overlap their accessible label.");
                            }
                        });
                    menu.ShowInventoryPanel(); yield return null;
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("GameIcons_Inventory_" + language + "_" + size.x + ".png", size.x, size.y);
                }
            }
            finally { LocalizationSettings.SelectedLocale = previousLocale; menu.CloseGameMenu(); }
        }
    }
}
