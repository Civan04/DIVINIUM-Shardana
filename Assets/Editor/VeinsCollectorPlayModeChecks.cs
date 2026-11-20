using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsCollectorPlayModeChecks
    {
        private const string Conversation = "gf01_veins_collector_view";
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World => Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static IEnumerator Walk(float x, float z) => VeinsDungeonPlayModeChecks.Walk(new Vector2(x, z));
        private static bool Completed => Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(Conversation);
        public static IEnumerator Verify()
        {
            Directory.CreateDirectory("Library/VeinsDungeon/Screenshots");
            yield return VeinsPatrolPlayModeChecks.Verify(true);
            Require(!Completed, "D06 started before entering the Collector.");
            var before = Save.CaptureCurrentStateSnapshot();
            float deadline = Time.unscaledTime + 5;
            while (!DialogueController.IsDialogueActive)
            {
                Require(Time.unscaledTime < deadline, "Native D06 did not start at the entrance.");
                Input.MoveTowards(Player, CollectorLayoutSaveMigration.Entry); yield return null;
            }
            Input.StopMovement();
            Require(DialogueController.Instance.ActiveDialogue.ConversationId == Conversation, "Wrong Collector dialogue.");
            var interrupted = Save.CaptureCurrentStateSnapshot();
            DialogueController.Instance.AbortDialogue();
            yield return Load(interrupted, false);
            yield return Input.Wait(() => DialogueController.IsDialogueActive, "Interrupted D06 did not restart at its trigger.", 5);
            Require(!Completed && DialogueController.Instance.CurrentNode.nodeId == "line_0", "Interrupted D06 was incorrectly marked complete.");
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Completed, "D06 did not commit completion.");
            var afterDialogue = Save.CaptureCurrentStateSnapshot();
            Require(SameResources(before, afterDialogue), "D06 granted resources or changed the Party.");
            yield return Walk(-3, -5.25f); yield return Input.Delay(.6f);
            var entryCamera = Camera.main.GetComponent<ZoneCameraController>();
            Require(entryCamera.CurrentCameraDistance > 2.8f, "Entrance camera is pressed into the characters: " + entryCamera.ActiveProfile.name + ", distance=" + entryCamera.CurrentCameraDistance);
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CollectorEntry" + size.x + ".png", size.x, size.y);
            yield return Reload("entry");

            yield return Walk(1, -8); yield return Walk(8, -8); yield return Push(new Vector3(8, -1.475f, -2), .8f);
            Require(Player.transform.position.z < -5, "South bank allows falling into the basin.");
            yield return Walk(19, -7); yield return Walk(19, 2); yield return Push(new Vector3(13, -1.475f, 2), .8f);
            Require(Player.transform.position.x > 17, "East bank allows falling into the basin.");
            yield return Walk(19, 11); yield return Walk(8, 11); yield return Push(new Vector3(8, -1.475f, 5), .8f);
            Require(Player.transform.position.z > 9, "North bank allows falling into the basin.");
            yield return Walk(-3, 11); yield return Walk(-3, 2); yield return Push(new Vector3(3, -1.475f, 2), .8f);
            Require(Player.transform.position.x < -1, "West bank allows falling into the basin.");

            yield return Walk(-2, -6); yield return Walk(8, 2); yield return Input.Delay(.8f);
            Require(CollectorLayoutSaveMigration.BridgeDistance(Player.transform.position.x, Player.transform.position.z) < 1.3f, "Player did not cross the diagonal bridge.");
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance > 1.5f, "Bridge camera is pushed into Kaelo.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CollectorBridge1920.png", 1920, 1080);
            yield return Reload("diagonal bridge");
            var normal = new Vector3(16, 0, -20).normalized;
            yield return Push(Player.transform.position + normal * 5, .8f);
            Require(CollectorLayoutSaveMigration.BridgeDistance(Player.transform.position.x, Player.transform.position.z) < 1.5f, "Player fell from the diagonal bridge.");
            yield return Walk(18, 10); yield return Walk(8, 2); yield return Walk(-2, -6);

            // Each retained mouth is entered and exited; the adjacent rooms are deliberately not rebuilt here.
            foreach (var point in new[] { new Vector2(-8, 4), new Vector2(0, 16), new Vector2(8, -13), new Vector2(24, -6), new Vector2(24, 8), new Vector2(16, 18) })
            {
                yield return Walk(point.x, point.y);
                Require(Player.transform.position.y > -3.2f, "A retained branch connection lost its floor.");
                yield return Walk(-3, -6);
            }
            yield return Walk(25.5f,8);yield return Walk(25.5f,20.5f);
            var shortcut = Object.FindFirstObjectByType<WorldShortcutInteractable>();
            Require(!shortcut.IsUnlocked && !shortcut.CanInteract(Player.gameObject), "The outer shortcut bypasses the Gallery requirement.");
            yield return Push(new Vector3(25.5f, 0, 26), 1.1f);
            Require(Player.transform.position.z < 22, "Closed shortcut was crossed from the Collector.");
            yield return Walk(19, 11); yield return Reload("after branch visits");
            Require(Completed && !DialogueController.IsDialogueActive, "Completed D06 replayed after reload.");
            Require(Vector3.Distance(Player.transform.position, Object.FindFirstObjectByType<CompanionFollower>().transform.position) < 4, "Jonah was stranded in the Collector.");

            foreach (var point in new[] { new Vector3(0, -1.5f, 2), new Vector3(8, -1.5f, 3.6f), new Vector3(-1.2f, -1.5f, 2) })
            {
                var legacy = Save.CaptureCurrentStateSnapshot();
                legacy.customData.RemoveAll(e => e.key == CollectorLayoutSaveMigration.VersionKey);
                legacy.player.position = new SerializableVector3(point);
                yield return Load(legacy, true);
                Require(Vector3.Distance(Player.transform.position, CollectorLayoutSaveMigration.Entry) < .4f, "Unsafe legacy basin/rail save was not recovered.");
                Require(Completed, "Legacy migration lost completed D06.");
            }
            yield return Walk(-4.7f, -5.25f); yield return Walk(-12.75f, -5.25f);
            Require(World.IsEncounterDefeated("gf01_veins_patrol"), "Return path lost the patrol victory.");
            Debug.Log("COLLECTOR VERIFIED: native D06 interruption/restart and one completion, all retained branch mouths, supported diagonal bridge both ways, four water edges, closed shortcut, follower, old/new saves and no extra rewards.");
        }

        private static IEnumerator Push(Vector3 target, float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                Input.MoveTowards(Player, target, true);
                Require(Player.transform.position.y > -2, "Fell below the Collector bank or bridge."); yield return null;
            }
            Input.StopMovement(); yield return null;
        }
        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(), "Save failed at " + label);
            var data = GameSaveManager.Load(Save.ActiveSlotIndex); yield return Load(data, true);
            Require(Vector3.Distance(Player.transform.position, data.player.position.ToVector3()) < .4f, "Valid save was repositioned at " + label);
        }
        private static IEnumerator Load(GameSaveData data, bool finish)
        {
            Require(GameSaveManager.Save(data), "Private save failed."); var old = Save;
            LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(() => Save != old && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading, "Collector reload failed.", 30);
            if (finish) yield return VeinsDungeonPlayModeChecks.FinishActivity();
            yield return Input.Delay(.2f);
            var after = Save.CaptureCurrentStateSnapshot();
            Require(SameResources(data, after) && data.quests.Select(e => JsonUtility.ToJson(e)).SequenceEqual(after.quests.Select(e => JsonUtility.ToJson(e))) &&
                data.customData.All(e => ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e, after.customData.Find(v => v.key == e.key))), "Restore altered resources, quests or progression.");
        }
        private static bool SameResources(GameSaveData a, GameSaveData b) => a.bronze == b.bronze && JsonUtility.ToJson(a.party) == JsonUtility.ToJson(b.party) &&
            a.inventory.Select(e => JsonUtility.ToJson(e)).SequenceEqual(b.inventory.Select(e => JsonUtility.ToJson(e)));
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
