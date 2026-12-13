using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneFunctionalChecks
    {
        private const string Key = "divinium.c1.functional.full";
        public static bool Enabled => SessionState.GetBool(Key, false);
        public static void Run()
        {
            VeinsRefinementBuilder.Guard();
            SessionState.SetBool(Key, true);
            NewGameSavePlayModeSmokeTest.RunIntegralChapterOneFromCommandLine();
        }

        [Serializable] private sealed class Resources
        { public PartySaveData party; public int bronze; public List<InventoryItemSaveData> items; }
        internal static string ResourceState(GameSaveData data) => JsonUtility.ToJson(new Resources
        { party = data.party, bronze = data.bronze, items = data.inventory });
        internal static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }

        internal static IEnumerator Record(string name, bool reload = false)
        {
            if (!Enabled) yield break;
            double until = EditorApplication.timeSinceStartup + 60;
            while (!PlayerInputReader.CanReadGameplayInput || DialogueController.IsDialogueActive)
            {
                Require(EditorApplication.timeSinceStartup < until, "Cannot record an earned save during an activity: " + name + "/" + DialogueController.Instance?.ActiveDialogue?.ConversationId);
                Require(!CombatController.IsCombatActive, "An unexpected battle interrupted save capture: " + name);
                if (DialogueController.IsDialogueActive) yield return VeinsApprovedLayoutChecks.FinishDialogue();
                else yield return null;
            }
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var before = CaptureEarnedPair(name);
            if (name == "BeforeMimic") Require(before.checkpoint?.IsValid == true, "The earned L checkpoint is missing.");
            if (reload)
            {
                Require(GameSaveSession.QueueRestoreForNextScene(before), "Cannot queue the actual earned save.");
                LoadingScreen.LoadScene(before.sceneName, LoadingTransitionStyle.SavedGame);
                yield return null;
                yield return Input.Wait(() => !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady &&
                    Object.FindFirstObjectByType<GameSaveSession>() != session, "Earned reload failed: " + name, 45);
                yield return Input.Wait(() => PlayerInputReader.CanReadGameplayInput, "Reload did not release input: " + name, 30);
                AssertPersistent(before, Object.FindFirstObjectByType<GameSaveSession>().CaptureCurrentStateSnapshot(), name);
            }
            Debug.Log("C1 EARNED SAVE: " + name + ", reloaded=" + reload + ", identity=" + before.saveId);
        }

        internal static GameSaveData CaptureEarnedPair(string name)
        {
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            Require(PlayerInputReader.CanReadGameplayInput && !CombatController.IsCombatActive && session.SaveNow(), "Earned save failed: " + name);
            var before = GameSaveManager.Load(session.ActiveSlotIndex);
            string folder = ChapterOneAlphaClosureBuilder.Evidence + "/EarnedSaves";
            Directory.CreateDirectory(folder); Directory.CreateDirectory("Library/ApprovedVeinsChecks");
            string source = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex);
            File.Copy(source, folder + "/" + name + ".json", true);
            File.Copy(source, "Library/ApprovedVeinsChecks/" + name + ".json", true);
            string checkpoint = GameSaveManager.GetCheckpointSlotPath(session.ActiveSlotIndex);
            if (GameSaveManager.HasCheckpointSnapshot(session.ActiveSlotIndex))
            {
                File.Copy(checkpoint, folder + "/" + name + ".checkpoint.json", true);
                File.Copy(checkpoint, "Library/ApprovedVeinsChecks/" + name + ".checkpoint.json", true);
            }
            return before;
        }

        internal static void AssertPersistent(GameSaveData expected, GameSaveData actual, string label)
        {
            Require(actual.saveId == expected.saveId && actual.sceneName == expected.sceneName,
                "Recovery changed save identity/scene: " + label);
            Require(ResourceState(actual) == ResourceState(expected), "Recovery changed party, EXP, HP, statuses, inventory or Bronze: " + label);
            Require(expected.quests.Select(q => JsonUtility.ToJson(q)).SequenceEqual(actual.quests.Select(q => JsonUtility.ToJson(q))),
                "Recovery changed quests: " + label);
            Require(new HashSet<string>(expected.unlockedFlags).SetEquals(actual.unlockedFlags), "Recovery changed story flags: " + label);
            foreach (var item in expected.customData)
                Require(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(item, actual.customData.Find(v => v.key == item.key)),
                    "Recovery lost durable progression: " + label + "/" + item.key);
        }
    }
}
