using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsPressureGalleryPlayModeChecks
    {
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World => Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static DialogueSaveComponent History => Object.FindFirstObjectByType<DialogueSaveComponent>();
        private static bool Ready => World.IsInteractionCompleted(PressureGalleryLayoutSaveMigration.GalleryId);
        private static IEnumerator Finish() => VeinsDungeonPlayModeChecks.FinishActivity();
        public static IEnumerator Verify()
        {
            Directory.CreateDirectory("Library/PressureGalleryChecks"); yield return Input.Delay(.5f);
            Require(World.IsEncounterDefeated("gf01_veins_patrol") && History.HasCompleted("gf01_veins_collector_view"), "Not an earned post-patrol/D06 fixture.");
            Require(!Ready && !World.IsShortcutUnlocked(PressureGalleryLayoutSaveMigration.ShortcutId), "Fixture already crossed I/K.");
            yield return Move(19, 8);yield return Move(25.5f,8);yield return Move(25.5f,20.5f);
            yield return Push(new Vector3(25.5f, 0, 26)); Require(Player.transform.position.z < 22, "Return gate bypassed from the initial corridor.");
            yield return Move(25.5f,8);
            yield return Move(25, 8); yield return Move(29.5f, 8); yield return Move(29.5f, 12); yield return Move(35.3f, 12);
            yield return Capture("GalleryEntry"); yield return Reload("before rearm"); var beforeSupport = GameSaveManager.Load(Save.ActiveSlotIndex);
            Require(Object.FindObjectsByType<CompanionSupportInteractable>(FindObjectsSortMode.None).Length==3,"Expected first-seal support and two final service slabs, not a redundant Gallery obstacle.");
            yield return Move(35.5f, 12); yield return Push(new Vector3(35.5f, -3, 7)); Require(Player.transform.position.z > 9.8f, "The water edge does not stop Kaelo.");
            yield return Move(42, 12); yield return Capture("GalleryUnobstructed"); yield return Move(46, 12.7f);
            var command = Object.FindObjectsByType<ContextualWorldInteractable>(FindObjectsSortMode.None).Single(a => a.InteractionId == PressureGalleryLayoutSaveMigration.GalleryId);
            yield return FailedWrite(command, () => !Ready, "paratie");
            yield return VeinsDungeonPlayModeChecks.Activate(command); yield return Finish(); Require(Ready, "Gallery rearm failed.");
            yield return Capture("ParatieOpen"); yield return Reload("paratie open"); var afterRearm = GameSaveManager.Load(Save.ActiveSlotIndex);
            yield return Move(54, 12); yield return Move(54, 20); yield return Move(54, 26); Require(Player.transform.position.y > -.1f, "Stair failed to reach J.");
            yield return Capture("Junction"); yield return Reload("Junction");
            yield return Move(40, 26); yield return Move(35, 26); yield return Move(35, 28.2f);
            var shortcut = Object.FindObjectsByType<WorldShortcutInteractable>(FindObjectsSortMode.None).Single(s => s.ShortcutId == PressureGalleryLayoutSaveMigration.ShortcutId);
            yield return FailedWrite(shortcut, () => !shortcut.IsUnlocked, "argano");
            yield return VeinsDungeonPlayModeChecks.Activate(shortcut); yield return Finish(); Require(shortcut.IsUnlocked, "Internal winch failed.");
            yield return Capture("ReturnWinch"); yield return Reload("return unlocked");
            yield return Move(25.5f, 26); yield return Move(25.5f, 8);yield return Capture("ReturnCorridor"); Require(Player.transform.position.y < -1.2f, "Return ramp did not reach the D/I corridor.");
            yield return Move(19,8);yield return Move(25.5f,8);yield return Move(25.5f,26);yield return Move(36,26);yield return Move(54,26);yield return Move(54,34);
            Require(!CombatController.IsCombatActive && !World.IsEncounterDefeated(PressureGalleryLayoutSaveMigration.CheckpointId), "Safe corridor starts battle prematurely.");
            yield return Capture("CheckpointApproach"); yield return Reload("safe before guards");
            yield return Move(54, 41); yield return Finish(); Require(World.IsEncounterDefeated(PressureGalleryLayoutSaveMigration.CheckpointId), "Native checkpoint battle did not complete.");
            yield return Move(54, 48); yield return Capture("AfterCheckpoint"); yield return Reload("checkpoint won");
            Require(World.IsEncounterDefeated(PressureGalleryLayoutSaveMigration.CheckpointId), "Checkpoint victory lost after reload.");
            yield return Move(66,48);yield return Move(54,48);yield return Move(44,48);yield return Move(44,60);
            Require(Player.transform.position.y < -1.2f && !CombatController.IsCombatActive, "Final M/N joins are unreachable or repeat guards.");
            Require(Save.SaveNow(), "Final gallery save failed."); var afterBattle = GameSaveManager.Load(Save.ActiveSlotIndex); File.WriteAllText("Library/PressureGalleryAfter.json", JsonUtility.ToJson(afterBattle, true));
            yield return LegacyLoad(beforeSupport, PressureGalleryLayoutSaveMigration.SafeBefore);
            yield return LegacyLoad(afterRearm, PressureGalleryLayoutSaveMigration.SafeJunction);
            yield return LegacyLoad(afterBattle, PressureGalleryLayoutSaveMigration.SafeAfter);
        }
        private static IEnumerator Move(float x, float z)
        {
            float deadline = Time.unscaledTime + 35;
            try
            {
                while (Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(x, z)) > .22f)
                {
                    Require(Time.unscaledTime < deadline, "Movement blocked at " + Player.transform.position + " toward " + x + "," + z);
                    if (DialogueController.IsDialogueActive || CombatController.IsCombatActive) { Input.StopMovement(); yield return Finish(); deadline=Time.unscaledTime+35; }
                    else { VeinsCameraMotionProbe.SampleFrame(Player);Input.MoveTowards(Player, new Vector3(x, 0, z), true); yield return null; }
                    Require(Player.transform.position.y > -3.5f, "Player fell below gallery floor.");
                }
            }
            finally { Input.StopMovement(); }
            yield return Input.Delay(.35f);
            var follower = Object.FindFirstObjectByType<CompanionFollower>(); Require(Vector3.Distance(Player.transform.position, follower.transform.position) < 5, "Jonah stranded at " + follower.transform.position);
        }
        private static IEnumerator Push(Vector3 p) { float end = Time.unscaledTime + .8f; try { while (Time.unscaledTime < end) { Input.MoveTowards(Player, p, true); yield return null; } } finally { Input.StopMovement(); } yield return Input.Delay(.2f); }
        private static IEnumerator FailedWrite(IInteractable action, Func<bool> unchanged, string label)
        {
            Require(Save.SaveNow(), "Could not save before " + label); string path = GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex), temp = path + ".tmp", disk = File.ReadAllText(path), resources = Resources(Snapshot());
            Directory.CreateDirectory(temp); try { yield return VeinsDungeonPlayModeChecks.Activate(action); yield return Input.Delay(.2f); Require(unchanged() && File.ReadAllText(path) == disk && Resources(Snapshot()) == resources, "Failed write leaked " + label); } finally { Directory.Delete(temp); }
        }
        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(), "Save failed " + label); var before = GameSaveManager.Load(Save.ActiveSlotIndex); string resources = Resources(before); var previous = Save; LoadingScreen.LoadScene(before.sceneName);
            yield return Input.Wait(() => Save != previous && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading, "Load failed " + label, 30); yield return Finish(); yield return Input.Delay(.3f);
            Require(Resources(Snapshot()) == resources && Vector3.Distance(Player.transform.position, before.player.position.ToVector3()) < .4f, "Load altered resources/position " + label); Debug.Log("PRESSURE GALLERY SAVE/LOAD VERIFIED: " + label);
        }
        private static IEnumerator Capture(string name)
        {
            yield return Input.Delay(.65f);
            foreach (var s in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("Library/PressureGalleryChecks/" + name + s.x + ".png", s.x, s.y,beforeRead:()=>
                {
                    var foot=Camera.main.WorldToViewportPoint(Player.transform.position);
                    Require(foot.z>0&&foot.x>.02f&&foot.x<.98f&&foot.y>.02f&&foot.y<.95f,"Framing clips Kaelo's feet at "+name+" "+s+": "+foot);
                });
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance > 1.5f, "Camera too close at " + name);
        }
        private static IEnumerator LegacyLoad(GameSaveData source, Vector3 expected)
        {
            var data=JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(source));data.customData.RemoveAll(e=>e.key==PressureGalleryLayoutSaveMigration.VersionKey);
            data.player.position=new SerializableVector3(new Vector3(40,-1.5f,8));
            data.checkpoint=new CheckpointSaveData{valid=true,checkpointId="gallery_legacy",sceneName=data.sceneName,position=data.player.position};
            string resources=Resources(data);Require(GameSaveManager.Save(data),"Could not stage legacy gallery fixture.");var previous=Save;LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(()=>Save!=previous&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Legacy gallery load timed out.",30);yield return Finish();yield return Input.Delay(.3f);
            Require(Vector3.Distance(Player.transform.position,expected)<.4f&&Vector3.Distance(Snapshot().checkpoint.position.ToVector3(),expected)<.01f,"Legacy gallery position/checkpoint was not recovered.");
            Require(Resources(Snapshot())==resources,"Legacy gallery migration changed resources.");Debug.Log("PRESSURE GALLERY LEGACY VERIFIED: "+expected);
        }
        private static GameSaveData Snapshot() => Save.CaptureCurrentStateSnapshot() ?? throw new InvalidOperationException("No stable gallery snapshot.");
        private static string Resources(GameSaveData d) => d.bronze + "|" + JsonUtility.ToJson(d.party) + "|" + string.Join("|", d.inventory.Select(i => JsonUtility.ToJson(i)));
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
