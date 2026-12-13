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
    public static partial class VeinsApprovedLayoutChecks
    {
        private static IEnumerator FunctionalColony()
        {
            foreach (var p in new[] { new Vector2(68,126),new Vector2(75.5f,126),new Vector2(75.5f,116.5f),new Vector2(63.5f,116.5f),
                new Vector2(63.5f,119.5f),new Vector2(52.5f,119.5f),new Vector2(52.5f,114.5f),new Vector2(52.5f,108.5f),
                new Vector2(63.5f,108.5f),new Vector2(63.5f,111.5f),new Vector2(88,111.5f),new Vector2(98,111.5f),new Vector2(98,116.5f),new Vector2(98,119) })
                yield return Walk(p.x,p.y);
            Require(World.IsEncounterDefeated("gf01_veins_colony") && World.IsEncounterDefeated("gf01_veins_blob"), "Optional creature encounters did not both complete.");
            yield return ChapterOneFunctionalChecks.Record("AfterBlob", true);
            foreach (var p in new[] { new Vector2(98,111.5f),new Vector2(63.5f,111.5f),new Vector2(63.5f,108.5f),new Vector2(52.5f,108.5f),new Vector2(52.5f,114.5f) })
                yield return Walk(p.x,p.y);
            var colony = Object.FindFirstObjectByType<VeinsColonyService>();
            Require(colony.CanInteract(Player.gameObject), "Colony recovery is unavailable after the blob.");
            yield return FunctionalColonyService(colony);
            Require(!PartyRecoveryUtility.EvaluateActiveParty(Object.FindFirstObjectByType<PartyRosterComponent>()).NeedsRecovery,
                "Accepted colony recovery did not restore the actual battle injuries.");
            string resources = ChapterOneFunctionalChecks.ResourceState(Save.CaptureCurrentStateSnapshot());
            yield return FunctionalColonyService(colony);
            Require(ChapterOneFunctionalChecks.ResourceState(Save.CaptureCurrentStateSnapshot()) == resources,
                "Repeated colony recovery granted duplicate resources or experience.");
            yield return ChapterOneFunctionalChecks.Record("AfterColony", true);
            foreach (var p in new[] { new Vector2(52.5f,119.5f),new Vector2(63.5f,119.5f),new Vector2(63.5f,116.5f),new Vector2(75.5f,116.5f),new Vector2(75.5f,126) })
                yield return Walk(p.x,p.y);
            Debug.Log("C1 OPTIONAL COLONY PASSED: actual slime/blob battles, real reloads, accepted recovery and no repeated rewards.");
        }

        private static IEnumerator FunctionalColonyService(VeinsColonyService colony)
        {
            colony.Interact(Player.gameObject);
            yield return null;
            double until = UnityEditor.EditorApplication.timeSinceStartup + 60;
            while (!colony.CanInteract(Player.gameObject))
            {
                Require(UnityEditor.EditorApplication.timeSinceStartup < until, "Colony welcome/recovery did not finish.");
                if (DialogueController.IsDialogueActive) yield return FinishDialogue();
                else yield return null;
            }
        }

        private static IEnumerator FunctionalReservoir()
        {
            foreach (var p in new[] { new Vector2(89,126),new Vector2(89,149.5f),new Vector2(80.5f,149.5f),new Vector2(80.5f,159.5f),new Vector2(92.5f,159.5f),new Vector2(92.5f,157) })
                yield return Walk(p.x,p.y);
            yield return CampaignAbility(0); yield return Action(ChapterOneVeinsContentBuilder.DrainId);
            foreach (var p in new[] { new Vector2(95,156.5f),new Vector2(95,162.5f),new Vector2(98,163) }) yield return Walk(p.x,p.y);
            yield return FunctionalPickup(ChapterOneVeinsContentBuilder.CorePickupId);
            yield return ChapterOneFunctionalChecks.Record("AfterReserveChest", true);
            foreach (var p in new[] { new Vector2(95,162.5f),new Vector2(95,156.5f),new Vector2(103.5f,156.5f),new Vector2(103.5f,167.5f),
                new Vector2(92.5f,167.5f),new Vector2(92.5f,164.5f),new Vector2(68,164.5f),new Vector2(53,162) }) yield return Walk(p.x,p.y);
            var chest = Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None)
                .Single(p => p.PickupId != ChapterOneVeinsContentBuilder.BandageReserveId && p.PickupId != ChapterOneVeinsContentBuilder.CorePickupId);
            yield return FunctionalPickup(chest.PickupId);
            foreach (var p in new[] { new Vector2(63.5f,159.5f),new Vector2(75.5f,159.5f),new Vector2(75.5f,149.5f),new Vector2(89,149.5f),new Vector2(89,135.5f) })
                yield return Walk(p.x,p.y);
            yield return ChapterOneFunctionalChecks.Record("AfterBranches", true);
            Debug.Log("C1 OPTIONAL G/H PASSED: real local drain and both chest rewards, reload and repeat protection.");
        }

        private static IEnumerator FunctionalPickup(string id)
        {
            Require(!World.IsPickupCollected(id), "Optional chest is already collected: " + id);
            yield return Pickup(id);
            Require(World.IsPickupCollected(id), "Optional chest receipt is missing: " + id);
            string resources = ChapterOneFunctionalChecks.ResourceState(Save.CaptureCurrentStateSnapshot());
            yield return Pickup(id);
            Require(ChapterOneFunctionalChecks.ResourceState(Save.CaptureCurrentStateSnapshot()) == resources, "Chest duplicated its reward: " + id);
        }

        private static IEnumerator FunctionalMimic()
        {
            yield return ChapterOneFunctionalChecks.Record("BeforeMimic");
            yield return Walk(112,108); yield return Walk(112,114.5f);
            var mimic = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a => a.WorldEncounterId == "gf01_veins_maintenance_elite");
            Require(mimic.CanInteract(Player.gameObject), "Earned mimic battle is unavailable.");
            mimic.Interact(Player.gameObject); yield return Settle();
            Require(World.IsEncounterDefeated(mimic.WorldEncounterId) && !mimic.CanInteract(Player.gameObject), "Mimic can repeat its reward battle.");
            yield return ChapterOneFunctionalChecks.Record("AfterMimic", true);
            yield return Walk(112,108); yield return Walk(112,103); yield return Walk(109.5f,103); yield return Walk(109.5f,90); yield return Walk(112,90);
            Debug.Log("C1 OPTIONAL MIMIC PASSED: actual encounter, reward, reload and no repeat.");
        }

        private static IEnumerator FunctionalDefeat(bool checkpoint)
        {
            yield return Walk(112,108); yield return Walk(112,114.5f);
            var mimic = Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a => a.WorldEncounterId == "gf01_veins_maintenance_elite");
            Require(mimic.CanInteract(Player.gameObject), "Earned defeat scenario has no available mimic.");
            mimic.Interact(Player.gameObject);
            yield return Input.Wait(() => CombatController.IsCombatActive || DialogueController.IsDialogueActive, "Mimic did not engage.", 30);
            if (DialogueController.IsDialogueActive) yield return FinishDialogue();
            yield return Input.Wait(() => CombatController.IsCombatActive, "Mimic battle did not open.", 30);
            var combat = Object.FindFirstObjectByType<CombatController>();
            string path = GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex);
            byte[] healthy = File.ReadAllBytes(path);
            double until = UnityEditor.EditorApplication.timeSinceStartup + 360;
            while (CombatController.IsCombatActive)
            {
                Require(UnityEditor.EditorApplication.timeSinceStartup < until, "Natural defeat did not resolve.");
                if (combat.View.presentationPlayer.IsPresenting || combat.View.presentationPlayer.IsOpening || combat.View.presentationPlayer.IsClosing || combat.View.panels.IsTransitioning)
                { yield return null; continue; }
                var options = combat.View.root.GetComponentsInChildren<CombatOptionButtonView>().Where(v => v.isActiveAndEnabled && v.Button.interactable).ToArray();
                if (combat.CurrentSelectionMode == "Commands")
                    Input.Submit(options.Single(v => combat.IsActionMenuOpen ? v.Title == "Difendi" || v.Title == "Defend" : v.Title == "Azione" || v.Title == "Action").Button);
                else if (combat.CurrentSelectionMode == "Result")
                {
                    Require(combat.Session.Outcome == CombatOutcome.Defeat, "The defeat scenario did not lose naturally.");
                    Input.Submit(combat.View.resultContinueButton);
                }
                yield return null;
            }
            yield return Input.Wait(() => GameOverController.IsOpen && !Object.FindFirstObjectByType<GameOverController>().IsTransitioning, "Defeat has no usable recovery panel.", 30);
            Require(healthy.SequenceEqual(File.ReadAllBytes(path)), "Actual defeat overwrote the healthy primary save.");
            Require(!Save.SaveNow(), "The defeated party can overwrite a healthy save.");
            var over = Object.FindFirstObjectByType<GameOverController>();
            GameSaveData expected;
            bool available = checkpoint ? over.TryGetCheckpointRecovery(out expected) : over.TryGetLastSaveRecovery(out expected);
            Require(available, "Missing actual earned recovery snapshot.");
            var previous = Save;
            Input.Submit(checkpoint ? over.View.retryCheckpointButton : over.View.loadLastSaveButton);
            yield return Input.Wait(() => !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady && Save != previous, "Recovery did not load a fresh scene session.", 45);
            yield return Input.Wait(() => PlayerInputReader.CanReadGameplayInput, "Recovery left gameplay paused.", 30);
            ChapterOneFunctionalChecks.AssertPersistent(expected, Save.CaptureCurrentStateSnapshot(), checkpoint ? "checkpoint" : "last-save");
            Require(Vector3.Distance(Player.transform.position, expected.player.position.ToVector3()) < .35f, "Recovery did not use the selected snapshot's position.");
            Require(!GameOverController.IsOpen && !CombatController.IsCombatActive && healthy.SequenceEqual(File.ReadAllBytes(path)), "Recovery replayed defeat or rewrote the primary save.");
            Require(!World.IsEncounterDefeated("gf01_veins_maintenance_elite"), "Defeat or recovery granted the mimic victory.");
            Debug.Log(checkpoint ? "C1 EARNED DEFEAT CHECKPOINT PASSED" : "C1 EARNED DEFEAT SAVE PASSED");
        }

        private static IEnumerator FunctionalLegacyCheckpoint()
        {
            var expected=JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ApprovedVeinsChecks/AfterMimic.checkpoint.json"));
            Require(!expected.customData.Any(v=>v.key=="world.exploration.encounter.gf01_veins_maintenance_elite"&&v.value=="1"),
                "Legacy recovery must test a real attempt checkpoint, not a victory snapshot.");
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Legacy recovery did not release input.",30);
            var safe=new Vector3(66.5f,-4.47f,25.5f);
            var actual=Save.CaptureCurrentStateSnapshot();
            ChapterOneFunctionalChecks.AssertPersistent(expected,actual,"legacy mimic attempt");
            Require(Vector3.Distance(Player.transform.position,safe)<.35f&&Vector3.Distance(actual.checkpoint.position.ToVector3(),safe)<.01f,
                "The actual restore pipeline did not repair the rotated M anchor.");
            Require(!World.IsEncounterDefeated("gf01_veins_maintenance_elite")&&Save.SaveNow(),"Legacy repair granted a victory or failed to persist.");
            var updated=GameSaveManager.Load(Save.ActiveSlotIndex);
            yield return Input.Restore(updated);
            yield return Input.Wait(()=>PlayerInputReader.CanReadGameplayInput,"Repaired checkpoint reload did not release input.",30);
            ChapterOneFunctionalChecks.AssertPersistent(updated,Save.CaptureCurrentStateSnapshot(),"repaired attempt reload");
            Require(Vector3.Distance(Player.transform.position,safe)<.35f,"The repaired checkpoint was not stable across reload.");
            Debug.Log("C1 LEGACY MIMIC CHECKPOINT PASSED: actual earned pre-battle snapshot with only the old coordinate defect reproduced, normal restore/save/reload, no invented victory or resources.");
        }
    }
}
