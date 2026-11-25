using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatRewardsPlayModeSmokeTest
    {
        private const string Key = "divinium.combat_rewards_smoke";
        private static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private static string failure;
        private static double deadline;
        static CombatRewardsPlayModeSmokeTest() { EditorApplication.playModeStateChanged += StateChanged; }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var data = new SerializedObject(Object.FindFirstObjectByType<GameSaveSession>());
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" }) data.FindProperty(field).boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo(); EditorApplication.EnterPlaymode();
        }
        private static void StateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                routines.Clear(); routines.Push(Check()); deadline = EditorApplication.timeSinceStartup + 90;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
                Debug.Log(failure == null ? "Combat rewards Play Mode smoke test passed." : "Combat rewards Play Mode smoke test failed: " + failure);
                EditorApplication.Exit(failure == null ? 0 : 1);
            }
        }
        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Rewards test timed out.");
                if (routines.Count > 0)
                {
                    var current = routines.Peek();
                    if (!current.MoveNext()) routines.Pop();
                    else if (current.Current is IEnumerator child) routines.Push(child);
                    return;
                }
            }
            catch (Exception error) { failure = error.ToString(); Debug.LogException(error); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            while (!GameSaveSession.IsGameplayReady) yield return null;
            var combat = Object.FindFirstObjectByType<CombatController>(); var battle = combat.View; var view = battle.rewardsView;
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var state = new GameSaveData(); party.CaptureSave(state); inventory.CaptureSave(state);
            string before = JsonUtility.ToJson(state);
            battle.SetVisibleImmediate(true); battle.SetCommandLayout(false, true);
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas != battle.GetComponent<Canvas>()) canvas.enabled = false;
            battle.resultRoot.SetActive(true); battle.selectionRoot.SetActive(false);
            battle.resultTitleText.text = "Vittoria"; battle.resultBodyText.text = "La formazione nemica \u00e8 stata sconfitta.";
            battle.resultContinueLabel.text = "Continua";
            view.Clear();
            view.experienceTitle.text = "Esperienza dello scontro"; view.itemsTitle.text = "Oggetti dello scontro"; view.questsTitle.text = "Missioni";
            foreach (string id in new[] { "kaelo", "jonah", "arua", "silar", "tiria", "soria", "coren", "meris" })
            {
                var profile = battle.fighterVisuals.FirstOrDefault(entry => entry.characterId == id)?.sprites;
                view.AddExperience(id, id == "jonah" ? "Livello " + party.MaximumLevel + " (MAX)" : "Livello 3 -> 5\nLivello dopo tutte le ricompense",
                    id == "jonah" ? "+0 ESP" : "+500 ESP", profile?.Sample(PlayerSpriteDirection.Front, false, false, 0));
            }
            view.SetBronze("Bronzo dello scontro", "+120");
            for (int i = 0; i < 8; i++)
                view.AddItem("Oggetto con un nome particolarmente lungo " + i,
                    "Ricevuti: " + i + "\nIn attesa di spazio: " + (8 - i), "x8", null);
            view.SetQuests(string.Join("\n\n", Enumerable.Range(0, 5).Select(i =>
                "Missione completata: ricompensa " + i + ". Ricompense missione: +20 ESP ciascuno, +30 Bronzo, oggetto conservato in attesa di spazio.")));
            foreach (int width in new[] { 640, 1920, 2560 })
            {
                view.RefreshLayout(true); yield return null;
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatRewards_Top_" + width + ".png", width, width == 640 ? 480 : 1080,
                    beforeRead: () => { view.RefreshLayout(true); Validate(view, battle); });
                float beforeWheel = view.scroll.verticalNormalizedPosition;
                ExecuteEvents.ExecuteHierarchy(view.scroll.viewport.gameObject,
                    new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, -3) }, ExecuteEvents.scrollHandler);
                yield return null;
                Require(view.scroll.verticalNormalizedPosition < beforeWheel, "Mouse wheel did not move reward rows.");
                view.scroll.verticalNormalizedPosition = 1;
                EventSystem.current.SetSelectedGameObject(view.scroll.verticalScrollbar.gameObject);
                ExecuteEvents.Execute(view.scroll.verticalScrollbar.gameObject,
                    new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down, moveVector = Vector2.down }, ExecuteEvents.moveHandler);
                yield return null;
                Require(view.scroll.verticalNormalizedPosition < 1 && battle.resultContinueButton.navigation.selectOnUp == view.scroll.verticalScrollbar,
                    "Keyboard/controller cannot reach and scroll reward details.");
                ExecuteEvents.Execute(view.scroll.verticalScrollbar.gameObject,
                    new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Right, moveVector = Vector2.right }, ExecuteEvents.moveHandler);
                Require(EventSystem.current.currentSelectedGameObject == battle.resultContinueButton.gameObject, "Cannot return from scrollbar to Continue.");
                view.scroll.verticalNormalizedPosition = 0;
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatRewards_Bottom_" + width + ".png", width, width == 640 ? 480 : 1080,
                    beforeRead: () => Validate(view, battle));
            }
            view.Clear();
            battle.resultTitleText.text = "Esito non salvato";
            battle.resultBodyText.text = "Non \u00e8 stato possibile applicare o salvare l'esito. Le ricompense non sono state applicate. Riprova prima di continuare.";
            battle.resultContinueLabel.text = "Riprova"; view.RefreshLayout(true);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatRewards_Retry_640.png", 640, 480);
            Require(view.Rows.Count == 0 && !view.bronzeSection.activeSelf && !view.scroll.gameObject.activeSelf, "Retry displayed stale rewards.");
            view.SetBronze("Bronzo perso", "-100"); view.RefreshLayout(true);
            Require(view.Rows.Count == 0 && view.continueButton.navigation.selectOnUp == null, "Penalty fabricated rewards or retained an invisible navigation target.");
            var after = new GameSaveData(); party.CaptureSave(after); inventory.CaptureSave(after);
            Require(JsonUtility.ToJson(after) == before, "Reward UI changed Party/Inventory state.");
            Debug.Log("Rewards verified: eight members/multiple levels/cap, eight pending item rows, long quest details, native layouts at three viewports, mouse wheel and directional scrollbar, fixed Continue, clear/retry/penalty, no data mutation.");
        }

        private static void Validate(CombatRewardsView view, CombatView battle)
        {
            Require(view.scroll.content.rect.height > view.scroll.viewport.rect.height, "Long rewards did not become scrollable.");
            var panel = (RectTransform)battle.resultRoot.transform;
            var corners = new Vector3[4];
            foreach (var target in new[] { battle.resultTitleText.rectTransform, battle.resultBodyText.rectTransform, (RectTransform)battle.resultContinueButton.transform })
            {
                target.GetWorldCorners(corners);
                foreach (var point in corners)
                {
                    var local = panel.InverseTransformPoint(point);
                    Require(local.y >= panel.rect.yMin - 1 && local.y <= panel.rect.yMax + 1, "Fixed result control left its panel: " + target.name);
                }
            }
            ((RectTransform)battle.resultContinueButton.transform).GetWorldCorners(corners);
            Require(panel.InverseTransformPoint(corners[0]).y < panel.rect.yMin + 30, "Continue is not fixed at the bottom of the result panel.");
            foreach (var row in view.Rows)
            {
                foreach (var label in new[] { row.nameText, row.detailText, row.amountText })
                    Require(label.rectTransform.rect.height >= label.preferredHeight - 1,
                        "Reward label is smaller than its text: " + label.name + ", actual=" + label.rectTransform.rect.height + ", expected=" + label.preferredHeight);
                var parent = (RectTransform)row.transform;
                var name = row.nameText.rectTransform; var detail = row.detailText.rectTransform;
                name.GetWorldCorners(corners); float nameBottom = parent.InverseTransformPoint(corners[0]).y;
                detail.GetWorldCorners(corners); float detailTop = parent.InverseTransformPoint(corners[1]).y;
                Require(nameBottom >= detailTop - 1, "Reward name overlaps its detail.");
            }
        }
        private static void Require(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
    }
}
