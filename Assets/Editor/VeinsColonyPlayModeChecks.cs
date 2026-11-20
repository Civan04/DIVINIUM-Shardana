using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    public static class VeinsColonyPlayModeChecks
    {
        private const string Colony = "gf01_veins_colony";
        private const string Blob = "gf01_veins_blob";
        private const string Heal = "gf01_veins_colony_heal";
        private const string Pictures = "Library/VeinsDungeon/Screenshots/";
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        private static ExplorationStateSaveComponent World => Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
        private static PartyRosterComponent Party => Object.FindFirstObjectByType<PartyRosterComponent>();
        private static DialogueController Dialogue => DialogueController.Instance;
        private static DialogueSaveComponent History => Object.FindFirstObjectByType<DialogueSaveComponent>();
        private static Transform Root => Object.FindFirstObjectByType<ColonyLayoutSaveMigration>().transform;
        private static bool QuestCompleted => Object.FindFirstObjectByType<QuestLogSaveComponent>().FindQuest(VeinsDungeonDialogueBuilder.QuestId)?.state == QuestSaveState.Completed;
        private static WorldEncounterActor Actor(string id) => Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None).Single(a => a.WorldEncounterId == id);

        public static IEnumerator Verify(bool resumeEarnedBaseline = false)
        {
            Directory.CreateDirectory(Pictures);
            if (resumeEarnedBaseline) yield return Load(JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ColonyApproach.json")));
            else
            {
                yield return VeinsPatrolPlayModeChecks.Verify(true);
                yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-3, -6));
                yield return VeinsDungeonPlayModeChecks.FinishActivity();
            }
            Require(History.HasCompleted("gf01_veins_collector_view"), "D06 did not complete natively before the E/F baseline.");
            Require(World.IsEncounterDefeated("gf01_veins_patrol") && !World.IsEncounterDefeated(Colony) && !World.IsEncounterDefeated(Blob), "The earned baseline already contains sidequest victories.");
            Require(!QuestCompleted, "The optional quest was completed before either native route.");
            Require(Save.SaveNow(), "Could not persist the earned post-patrol, post-D06 baseline.");
            var baseline = GameSaveManager.Load(Save.ActiveSlotIndex);
            Require(baseline != null, "Earned baseline could not be read back.");
            if (!resumeEarnedBaseline) File.WriteAllText("Library/ColonyApproach.json", JsonUtility.ToJson(baseline));
            CheckWater(false);

            // Strict movement fails on an unexpected trigger instead of silently finishing it.
            yield return Move(-3, 4); yield return Move(-20, 4);
            yield return Capture("ColonyEntry");
            yield return Reload("before either optional encounter");
            yield return Move(-20, 9); yield return Move(-23.5f, 9); yield return Move(-23.5f, 20.5f);
            CheckWater(false);
            Require(!World.IsEncounterDefeated(Colony) && !World.IsEncounterDefeated(Blob), "Free east/north transit forced an encounter.");
            Require(SameResources(baseline, Snapshot()), "Free E/F transit altered resources.");
            Require(!History.HasCompleted("gf01_veins_colony_defense") && !History.HasCompleted("gf01_veins_blob_approach"), "Free transit discovered an avoidable encounter.");
            yield return Capture("ColonyChannel");
            yield return Move(-23.5f, 21.7f); yield return Move(-28.8f, 21.7f);
            yield return Capture("ColonyWoodBridge");
            yield return Move(-23.5f, 21.7f); yield return Move(-20, 22);
            yield return Move(0, 22); yield return Move(0, 16); yield return Move(0, 11);
            yield return Move(-3, 11); yield return Move(-3, 4); yield return Move(-20, 4);
            yield return Reload("native north return and west ramp");
            CheckWater(false);

            yield return Move(-20, 2.1f); yield return Move(-29.4f, 2.1f);
            yield return Reload("before native slime defense");
            yield return Fight(new Vector2(-29.4f, 3.7f), Colony, "gf01_veins_colony_defense", 2, 30);
            Require(World.IsEncounterDefeated(Colony) && !World.IsEncounterDefeated(Blob), "Native slime defense did not persist independently.");
            CheckWater(false);
            yield return Move(-29.4f, 2.1f); yield return Move(-20, 2.1f);
            yield return Reload("after native slime defense");
            yield return Move(-20, 9); yield return Move(-23.5f, 9); yield return Move(-23.5f, 21.5f);
            yield return Reload("before native blob after slime defense");
            yield return Fight(new Vector2(-23.5f, 24), Blob, "gf01_veins_blob_approach", 1, 45);
            yield return Input.Delay(.7f); CheckWater(true);
            Require(!QuestCompleted, "Blob victory completed the quest before the welcome.");
            yield return Move(-23.5f, 21.5f);
            yield return Reload("after native blob before welcome or healing");
            yield return Capture("ColonyPantry");
            yield return ReturnToService();
            yield return Service(true, false, true);
            Require(QuestCompleted, "D09 did not complete the colony-first quest.");
            yield return Reload("after welcome before explicit healing");
            Require(PartyRecoveryUtility.EvaluateActiveParty(Party).NeedsRecovery, "Native battles left no injury with which to verify actual recovery; HP was not fabricated.");
            VerifyFailedRecovery();
            yield return Service(false, true, true);
            yield return Reload("after explicitly accepted actual healing");
            yield return Service(false, true, true);
            yield return Reload("after repeated no-reward service");

            // The second order starts from the exact earned snapshot, not fabricated flags or HP.
            yield return Load(Clone(baseline));
            CheckWater(false);
            Require(!World.IsEncounterDefeated(Colony) && !World.IsEncounterDefeated(Blob), "Earned baseline reload retained the previous route.");
            yield return Move(-3, 11); yield return Move(0, 11);
            yield return Move(0, 16); yield return Move(0, 22); yield return Move(-20, 22);
            yield return Reload("blob-first north approach");
            yield return Fight(new Vector2(-23.5f, 24), Blob, "gf01_veins_blob_approach", 1, 45);
            yield return Input.Delay(.7f); CheckWater(true);
            Require(!World.IsEncounterDefeated(Colony) && !History.HasCompleted("gf01_veins_colony_defense"), "Blob-first fought or completed the slime defense.");
            Require(!QuestCompleted, "Blob-first completed the unknown colony quest before its welcome.");
            CheckPeacefulPopulation();
            yield return Move(-23.5f, 21.5f);
            yield return Reload("blob-first victory before discovering the colony");
            CheckPeacefulPopulation();
            yield return ReturnToService();
            var beforeWelcome = Snapshot();
            yield return Service(true, false, false);
            Require(QuestCompleted && !World.IsEncounterDefeated(Colony), "Blob-first welcome did not complete peacefully.");
            Require(Rewards(beforeWelcome) == Rewards(Snapshot()), "Peaceful welcome substituted slime EXP or another reward.");
            yield return Reload("blob-first peaceful welcome without automatic healing");
            yield return Service(false, true, false);
            yield return Reload("blob-first explicit recovery");
            yield return Service(false, true, false);
            CheckPeacefulPopulation();
            yield return Capture("ColonyPeaceful");
            yield return VerifyWaterEdges();

            var completed = Snapshot();
            foreach (var point in new[] { new Vector3(-25.5f, -3, 5.5f), new Vector3(-26.5f, -3, 15), new Vector3(-26.5f, -3, 24) })
            {
                var legacy = Clone(completed);
                legacy.customData.RemoveAll(e => e.key == ColonyLayoutSaveMigration.VersionKey);
                legacy.player.position = new SerializableVector3(point);
                legacy.checkpoint = new CheckpointSaveData { valid = true, checkpointId = "colony_legacy_check", sceneName = legacy.sceneName, position = legacy.player.position };
                yield return Load(legacy, false);
                var expected = point.z >= 19 ? ColonyLayoutSaveMigration.SafePantry : ColonyLayoutSaveMigration.SafeColony;
                Require(Vector3.Distance(Player.transform.position, expected) < .4f, "Earned patrol victory did not recover the unsafe E/F legacy position.");
                Require(Vector3.Distance(Snapshot().checkpoint.position.ToVector3(), expected) < .01f, "Legacy E/F checkpoint was not recovered.");
                CheckWater(true); CheckPeacefulPopulation();
            }
            yield return Load(Clone(completed));
            Debug.Log("COLONY VERIFIED: earned patrol/D06 baseline; avoidable west and north traversal, wood bridge and follower; native 2v2 then 2v1 and independent blob-first 2v1; explicit welcome/decline/actual recovery/repeat without rewards; failed recovery storage rolls back before native UI retry; four pool edges, feeder and bridge anti-fall; blob-only local flow, persistent reserve, native and legacy save/load, three picture widths. Full post-Dam traversal is not covered by this coroutine.");
        }

        private static IEnumerator Move(float x, float z)
        {
            var target = new Vector3(x, 0, z);
            float deadline = Time.unscaledTime + 25;
            try
            {
                while (Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(x, z)) > .22f)
                {
                    Require(Time.unscaledTime < deadline, "Colony movement blocked at " + Player.transform.position + " toward " + target);
                    Require(!CombatController.IsCombatActive && !DialogueController.IsDialogueActive, "Avoidable E/F transit triggered an activity at " + Player.transform.position);
                    VeinsCameraMotionProbe.SampleFrame(Player);
                    Input.MoveTowards(Player, target, true);
                    Require(Player.transform.position.y > -3.6f, "Player fell below the E/F dry floor.");
                    yield return null;
                }
            }
            finally { Input.StopMovement(); }
            yield return Input.Delay(.25f);
            Require(!CombatController.IsCombatActive && !DialogueController.IsDialogueActive, "An encounter started after stopping on the free E/F route.");
            var follower = Object.FindFirstObjectByType<CompanionFollower>();
            Require(follower != null && Vector3.Distance(Player.transform.position, follower.transform.position) < 4, "Jonah was stranded along E/F at " + Player.transform.position);
        }

        private static IEnumerator Fight(Vector2 goal, string encounter, string introduction, int enemyCount, int baseExperience)
        {
            var before = Snapshot();
            float deadline = Time.unscaledTime + 15;
            try
            {
                while (!DialogueController.IsDialogueActive && !CombatController.IsCombatActive)
                {
                    Require(Time.unscaledTime < deadline, "Native approach did not engage " + encounter);
                    Input.MoveTowards(Player, new Vector3(goal.x, 0, goal.y), true); yield return null;
                }
            }
            finally { Input.StopMovement(); }
            Require(DialogueController.IsDialogueActive && Dialogue.ActiveDialogue.ConversationId == introduction, "Native approach skipped its first dialogue: " + encounter);
            yield return CompleteDialogue(introduction, 0);
            yield return Input.Wait(() => CombatController.IsCombatActive, "Native battle did not follow the approach dialogue.", 15);
            var combat = Object.FindFirstObjectByType<CombatController>();
            var session = combat.Session;
            Require(session.Encounter.EncounterId == encounter && session.Party.Count == 2 && session.Enemies.Count == enemyCount, "Native encounter has the wrong 2v2/2v1 composition.");
            Require(session.BaseExperienceReward == baseExperience && session.BronzeReward == 0 && session.Encounter.ItemRewards.Count == 0, "Native optional encounter rewards differ from the kit.");
            CheckWater(false);
            yield return ChapterOneIntegralPlayModeChecks.Battle(false);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            var result = combat.LastOutcomeResult;
            Require(result != null && result.CommitSucceeded && result.SaveSucceeded && result.Outcome == CombatOutcome.Victory && World.IsEncounterDefeated(encounter), "Native battle did not commit a real victory.");
            Require(result.BronzeGained == 0 && result.Items.Count == 0 && result.QuestRewards.All(r => r.ExperiencePerMember == 0), "Optional encounter paid extra rewards.");
            foreach (var reward in result.Members)
                Require(reward.Experience == session.CalculateExperienceReward(reward.PreviousLevel), "Native battle granted extra EXP.");
            var after = Snapshot();
            Require(before.bronze == after.bronze && Inventory(before) == Inventory(after), "Optional native battle altered currency or inventory.");
        }

        private static IEnumerator VerifyWaterEdges()
        {
            yield return Push(new Vector3(-25.5f, -3, 5.5f));
            Require(Player.transform.position.x < -28, "The west pool edge permits falling into water.");
            yield return Move(-28.65f, 2.1f); yield return Move(-20, 2.1f); yield return Move(-20, 5.5f);
            yield return Push(new Vector3(-25.5f, -3, 5.5f));
            Require(Player.transform.position.x > -23, "The east pool edge permits falling into water.");
            yield return Move(-20, 9); yield return Move(-25.5f, 9);
            yield return Push(new Vector3(-25.5f, -3, 5.5f));
            Require(Player.transform.position.z > 7.5f, "The north pool edge permits falling into water.");
            yield return Move(-25.5f, 9); yield return Move(-20, 9); yield return Move(-20, 2.1f); yield return Move(-25.5f, 2.1f);
            yield return Push(new Vector3(-25.5f, -3, 5.5f));
            Require(Player.transform.position.z < 3.5f, "The south pool edge permits falling into water.");
            yield return Move(-25.5f, 2.1f); yield return Move(-20, 2.1f); yield return Move(-20, 9);
            yield return Move(-23.5f, 9); yield return Move(-23.5f, 15);
            yield return Push(new Vector3(-27, -3, 15));
            Require(Player.transform.position.x > -25.5f, "The feeder edge permits falling into water.");
            yield return Move(-23.5f, 15); yield return Move(-23.5f, 21.7f); yield return Move(-26.5f, 21.7f);
            yield return Reload("standing on the wooden bridge");
            yield return Push(new Vector3(-26.5f, -3, 25));
            Require(Player.transform.position.z < 23, "The bridge rail permits leaving its floor over the feeder.");
            yield return Move(-26.5f, 21.7f); yield return Move(-23.5f, 21.7f);
        }

        private static IEnumerator Push(Vector3 target)
        {
            float end = Time.unscaledTime + .8f;
            try
            {
                while(Time.unscaledTime < end)
                {
                    Input.MoveTowards(Player, target, true);
                    Require(Player.transform.position.y > -3.3f, "Player fell below the dry E/F bank during an edge probe.");
                    yield return null;
                }
            }
            finally { Input.StopMovement(); }
            yield return Input.Delay(.2f);
        }

        private static IEnumerator ReturnToService()
        {
            yield return Move(-23.5f, 21.5f); yield return Move(-23.5f, 9);
            yield return Move(-20, 9); yield return Move(-20, 2.1f);
            yield return Move(-28.65f, 2.1f); yield return Move(-28.65f, 5.5f);
        }

        private static IEnumerator Service(bool firstWelcome, bool accept, bool defended)
        {
            var service = Object.FindFirstObjectByType<VeinsColonyService>();
            var rest = service.GetComponentInChildren<WorldRestSiteInteractable>(true);
            var before = Snapshot(); string partyBefore = PartyJson();
            string welcome = defended ? "gf01_veins_peace_defended" : "gf01_veins_peace_first";
            int calls = 0; WorldRestSiteResult actual = default;
            Action<WorldRestSiteResult> onRest = value => { calls++; actual = value; };
            rest.RestCompleted += onRest;
            try
            {
                Require(firstWelcome != History.HasCompleted(welcome), "Unexpected welcome completion state.");
                yield return VeinsDungeonPlayModeChecks.Activate(service);
                yield return Input.Wait(() => DialogueController.IsDialogueActive, "UI interaction did not open the colony service.", 5);
                Require(Dialogue.ActiveDialogue.ConversationId == (firstWelcome ? welcome : Heal), "Wrong welcome variant or repeated full D09.");
                if (firstWelcome)
                {
                    Require(!QuestCompleted, "Quest completed before D09.");
                    yield return CompleteDialogue(welcome, defended ? 0 : 2);
                    yield return Input.Wait(() => DialogueController.IsDialogueActive && Dialogue.ActiveDialogue.ConversationId == Heal, "Welcome did not open separate operational confirmation.", 5);
                    Require(QuestCompleted, "Welcome did not complete its quest.");
                }
                Require(PartyJson() == partyBefore && calls == 0, "Welcome or blob victory healed automatically.");
                yield return CompleteDialogue(Heal, accept ? 0 : 1);
                yield return Input.Wait(() => service.CanInteract(Player.gameObject), "Colony service did not release interaction.", 5);
                if (accept)
                {
                    bool needed = before.party.members.Any(m => m.activeSlotIndex >= 0 && (m.currentHealth < Party.GetMaximumHealth(Party.FindMember(m.characterId)) || m.statuses.Count > 0));
                    Require(calls == 1 && actual.Status == (needed ? WorldRestSiteStatus.Rested : WorldRestSiteStatus.AlreadyRested), "Service did not report its actual recovery result.");
                    Require(!PartyRecoveryUtility.EvaluateActiveParty(Party).NeedsRecovery, "Accepted service did not recover the actual party.");
                    if (needed) Require(actual.SaveSucceeded && actual.Recovery.RecoveredAnything, "Recovery was announced without a committed real change.");
                }
                else Require(calls == 0 && PartyJson() == partyBefore, "Declining operational recovery changed HP/statuses.");
                Require(Rewards(before) == Rewards(Snapshot()), "Welcome/healing/repetition granted EXP, items or Bronze.");
                Require(World.IsEncounterDefeated(Colony) == defended, "Service invented or reset the slime victory.");
                CheckWater(true);
            }
            finally { rest.RestCompleted -= onRest; }
        }

        private static IEnumerator CompleteDialogue(string id, int choice)
        {
            float deadline = Time.unscaledTime + 30;
            while (DialogueController.IsDialogueActive && Dialogue.ActiveDialogue.ConversationId == id)
            {
                Require(Time.unscaledTime < deadline, "Dialogue did not complete: " + id);
                if (Dialogue.IsWaitingForChoice) Dialogue.SelectChoice(choice); else Dialogue.AdvanceDialogue();
                yield return Input.Delay(.08f);
            }
            Require(History.HasCompleted(id), "Dialogue completion was not persisted: " + id);
        }

        private static void CheckWater(bool flowing)
        {
            var flow = Root.GetComponent<WorldWaterFlowPresentation>();
            Require(flow != null && (flowing ? flow.CurrentSpeed > 0 : Mathf.Abs(flow.CurrentSpeed) < .0001f), "Colony feeder flow does not match the blob victory alone.");
            var pool = Root.Find("Acqua della colonia"); var renderer = pool.GetComponent<Renderer>();
            Require(pool.gameObject.activeInHierarchy && renderer.enabled && pool.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0, "The colony reserve was drained or hidden by main progression.");
        }

        private static void CheckPeacefulPopulation()
        {
            var hostile = Actor(Colony);
            var peaceful = Root.Find("Colonia viva - nessun respawn");
            int Visible(Transform t) => t.GetComponentsInChildren<SpriteRenderer>(true).Count(r => r.enabled && r.gameObject.activeInHierarchy && r.sprite != null);
            Require(Visible(hostile.transform) == 0 && Visible(peaceful) == 2, "Blob-first colony shows duplicate hostile/peaceful mannequins instead of two NPCs.");
            Require(hostile.enabled && hostile.gameObject.activeInHierarchy, "Visibility opt-in disabled the encounter actor itself.");
            Require(hostile.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "Blob-first hostile collider remains enabled.");
            Require(!World.IsEncounterDefeated(Colony) && !CombatController.IsCombatActive, "Peaceful colony started or forged a slime fight.");
        }

        private static IEnumerator Capture(string name)
        {
            yield return Input.Delay(.5f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance > 1.5f, "E/F camera is pressed into the party.");
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture(Pictures + name + size.x + ".png", size.x, size.y);
        }

        private static void VerifyFailedRecovery()
        {
            Require(Save.SaveNow(), "Could not save the naturally injured pre-recovery state.");
            string file = GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex), temporary = file + ".tmp";
            string disk = File.ReadAllText(file), party = PartyJson(), rewards = Rewards(Snapshot());
            var rest = Object.FindFirstObjectByType<VeinsColonyService>().GetComponentInChildren<WorldRestSiteInteractable>(true);
            Directory.CreateDirectory(temporary);
            try
            {
                rest.Interact(Player.gameObject);
                Require(rest.LastResult.Status == WorldRestSiteStatus.SaveFailed && !rest.LastResult.SaveSucceeded,
                    "The isolated storage-failure probe announced a successful recovery.");
                Require(File.ReadAllText(file) == disk && PartyJson() == party && Rewards(Snapshot()) == rewards,
                    "Failed recovery left partial healing or rewards.");
            }
            finally { Directory.Delete(temporary); }
            Debug.Log("COLONY RECOVERY STORAGE PROBE: actual injury retained and private save unchanged on write failure; next recovery uses the native dialogue UI.");
        }

        private static IEnumerator Reload(string label)
        {
            Require(Save.SaveNow(), "Colony save failed: " + label);
            yield return Load(GameSaveManager.Load(Save.ActiveSlotIndex));
            Debug.Log("COLONY SAVE/LOAD VERIFIED: " + label);
        }

        private static IEnumerator Load(GameSaveData data, bool validPosition = true)
        {
            Require(data != null && GameSaveManager.Save(data), "Private colony snapshot could not be saved.");
            var before = Clone(data); var old = Save;
            LoadingScreen.LoadScene(data.sceneName);
            yield return Input.Wait(() => Save != old && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading, "Colony scene reload failed.", 30);
            yield return VeinsDungeonPlayModeChecks.FinishActivity(); yield return Input.Delay(.3f);
            var after = Snapshot();
            Require(SameResources(before, after) && JsonUtility.ToJson(before.party) == JsonUtility.ToJson(after.party), "Reload altered earned party/resources.");
            Require(before.quests.Select(e => JsonUtility.ToJson(e)).SequenceEqual(after.quests.Select(e => JsonUtility.ToJson(e))) &&
                before.unlockedFlags.SequenceEqual(after.unlockedFlags) && before.customData.All(e => ChapterOneIntegralPlayModeChecks.CustomDataPreserved(e, after.customData.Find(v => v.key == e.key))), "Reload altered quests/progression or duplicated completion.");
            if (validPosition) Require(Vector3.Distance(Player.transform.position, before.player.position.ToVector3()) < .4f, "Valid E/F position was moved by reload.");
        }

        private static GameSaveData Snapshot() => Save.CaptureCurrentStateSnapshot() ?? throw new InvalidOperationException("No stable colony snapshot is available.");
        private static GameSaveData Clone(GameSaveData data) => JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
        private static string PartyJson() { var data = new GameSaveData(); Party.CaptureSave(data); return JsonUtility.ToJson(data.party); }
        private static string Inventory(GameSaveData data) => string.Join("|", data.inventory.Select(e => JsonUtility.ToJson(e)));
        private static string Rewards(GameSaveData data) => data.bronze + "|" + Inventory(data) + "|" + string.Join("|", data.party.members.Select(m => m.characterId + ":" + m.level + ":" + m.experience)) + "|" +
            string.Join("|", data.customData.Where(e => e.key.StartsWith("inventory.pending_reward.")).Select(e => JsonUtility.ToJson(e)));
        private static bool SameResources(GameSaveData a, GameSaveData b) => Rewards(a) == Rewards(b);
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
