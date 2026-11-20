using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Input = DiviniumShardana.Editor.ChapterOneCrossroadsPlayModeChecks;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class VeinsArrivalRoomPlayModeChecks
    {
        private const string Key = "divinium.veins_arrival.check.";
        private static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private static readonly FieldInfo Storage = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);
        private static double deadline;
        private static bool started;
        private static PlayerMotor Player => Object.FindFirstObjectByType<PlayerMotor>();
        private static GameSaveSession Save => Object.FindFirstObjectByType<GameSaveSession>();
        static VeinsArrivalRoomPlayModeChecks() => EditorApplication.playModeStateChanged += Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestoreStorage()
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            Storage.SetValue(null, new GameSaveStorage(SessionState.GetString(Key + "directory", "")));
            GameSaveManager.ActiveSlotIndex = 0;
        }

        public static void Run() => RunInternal(false);
        public static void RunChannelOnly() => RunInternal(true);
        public static void RunFirstGallery()
        {
            SessionState.SetBool(Key+"skip_channel",false);
            SessionState.SetBool(Key+"first_gallery",true);
            RunInternal(true);
        }
        public static void RunFirstGalleryOnly()
        {
            SessionState.SetBool(Key+"skip_channel",true);SessionState.SetBool(Key+"first_gallery",true);RunInternal(true);
        }
        public static void RunFirstGalleryReturn()
        {SessionState.SetBool(Key+"return_only",true);SessionState.SetBool(Key+"first_gallery",true);RunInternal(true);}
        public static void RunCameraReturnReview()
        {SessionState.SetBool(Key+"camera_return_review",true);RunFirstGalleryReturn();}
        public static void RunMap()
        {
            SessionState.SetBool(Key + "map_only", true);
            SessionState.SetBool(Key + "skip_channel", true);
            RunInternal(true);
        }
        public static void RunPatrol()
        {
            SessionState.SetBool(Key + "patrol_only", true);
            SessionState.SetBool(Key + "skip_channel", true);
            RunInternal(true);
        }

        public static void RunCollector()
        {
            SessionState.SetBool(Key + "collector_only", true);
            SessionState.SetBool(Key + "skip_channel", true);
            RunInternal(true);
        }
        public static void RunColony()
        {
            SessionState.SetBool(Key + "colony_only", true);
            SessionState.SetBool(Key + "skip_channel", true);
            RunInternal(true);
        }
        public static void RunColonyFromCheckpoint()
        {
            SessionState.SetBool(Key + "colony_checkpoint", true);
            RunColony();
        }
        public static void RunNotifications()
        {
            SessionState.SetBool(Key + "notification_only", true);
            SessionState.SetBool(Key + "colony_checkpoint", true);
            RunInternal(true);
        }
        public static void RunBranches()
        {
            SessionState.SetBool(Key + "branches_only", true);
            SessionState.SetBool(Key + "colony_checkpoint", true);
            RunInternal(true);
        }
        public static void RunPressureGallery()
        {
            SessionState.SetBool(Key + "pressure_gallery_only", true);
            SessionState.SetBool(Key + "colony_checkpoint", true);
            RunInternal(true);
        }
        public static void RunCollectorSeams()
        {
            SessionState.SetBool(Key + "collector_seams_only", true);
            SessionState.SetBool(Key + "colony_checkpoint", true);
            RunInternal(true);
        }
        public static void RunFinalSectors(){SessionState.SetBool(Key+"final_only",true);RunInternal(true);}
        public static void RunClosureMatrix(){SessionState.SetBool(Key+"closure_matrix",true);RunFinalSectors();}
        public static void RunClosureAudio(){SessionState.SetBool(Key+"closure_audio",true);RunFinalSectors();}
        public static void RunFinalTail(){SessionState.SetBool(Key+"final_tail",true);RunFinalSectors();}
        public static void RunFinalThreshold(){SessionState.SetBool(Key+"final_threshold",true);RunFinalTail();}
        public static void RunFinalFromArrival(){SessionState.SetBool(Key+"final_integral",true);SessionState.SetBool(Key+"skip_channel",true);RunInternal(true);}

        private static void RunInternal(bool channelOnly)
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key + "channel_only", channelOnly);
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            SessionState.SetInt(Key + "old_slot", GameSaveManager.ActiveSlotIndex);
            string directory = Path.Combine(Path.GetTempPath(), "divinium-arrival-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory); SessionState.SetString(Key + "directory", directory);
            Storage.SetValue(null, new GameSaveStorage(directory));
            bool colonyCheckpoint = SessionState.GetBool(Key + "colony_checkpoint", false);
            bool finalOnly=SessionState.GetBool(Key+"final_only",false);
            var data = finalOnly?JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SessionState.GetBool(Key+"final_tail",false)?"Library/FinalSectorsChecks/Resume.save.json":"Library/PressureGalleryAfter.json")):colonyCheckpoint ? JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/ColonyApproach.json")) :
                SessionState.GetBool(Key+"return_only",false)?JsonUtility.FromJson<GameSaveData>(File.ReadAllText("Library/FirstGalleryAfterPatrol.json")):
                GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene di Atlantide");
            if(!SessionState.GetBool(Key+"return_only",false) && !colonyCheckpoint && !finalOnly)
            {data.unlockedFlags.Add(GameProgressFlags.PactActive);data.customData.Add(new SaveKeyValue { key = "world.veins.layout", value = "2" });SceneArrivalCoordinator.SetPendingArrival(data, "veins_entry");}
            Require(GameSaveManager.Save(data), "Could not create private post-Ordalia fixture.");
            EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
            var settings = new SerializedObject(Save);
            foreach (string field in new[] { "autoSaveOnPause", "autoSaveOnQuit" }) settings.FindProperty(field).boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.EnterPlaymode();
        }

        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                started = false; deadline = EditorApplication.timeSinceStartup +
                    (SessionState.GetBool(Key+"final_only",false)||SessionState.GetBool(Key+"final_integral",false)?2400:SessionState.GetBool(Key+"colony_only",false) || SessionState.GetBool(Key+"pressure_gallery_only",false) ? 1800 :
                    SessionState.GetBool(Key+"first_gallery",false) || SessionState.GetBool(Key+"collector_only",false) ? 1200 : 600);
                stack.Clear(); EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick; Storage.SetValue(null, null);
                GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "old_slot", -1);
                string directory = SessionState.GetString(Key + "directory", "");
                if (directory.Contains("divinium-arrival-") && Directory.Exists(directory)) Directory.Delete(directory, true);
                string error = SessionState.GetString(Key + "error", "");
                SessionState.SetBool(Key + "running", false);
                bool gallery=SessionState.GetBool(Key+"first_gallery",false),returnOnly=SessionState.GetBool(Key+"return_only",false);SessionState.EraseBool(Key+"first_gallery");
                SessionState.EraseBool(Key+"skip_channel");
                SessionState.EraseBool(Key+"return_only");
                bool mapOnly = SessionState.GetBool(Key + "map_only", false);
                SessionState.EraseBool(Key + "map_only");
                bool patrolOnly = SessionState.GetBool(Key + "patrol_only", false);
                SessionState.EraseBool(Key + "patrol_only");
                bool collectorOnly = SessionState.GetBool(Key + "collector_only", false);
                SessionState.EraseBool(Key + "collector_only");
                bool colonyOnly = SessionState.GetBool(Key + "colony_only", false);
                SessionState.EraseBool(Key + "colony_only");
                SessionState.EraseBool(Key + "colony_checkpoint");
                bool notificationOnly = SessionState.GetBool(Key + "notification_only", false);
                SessionState.EraseBool(Key + "notification_only");
                bool branchesOnly = SessionState.GetBool(Key + "branches_only", false);
                SessionState.EraseBool(Key + "branches_only");
                bool pressureOnly=SessionState.GetBool(Key+"pressure_gallery_only",false);SessionState.EraseBool(Key+"pressure_gallery_only");
                bool cameraReturn=SessionState.GetBool(Key+"camera_return_review",false);SessionState.EraseBool(Key+"camera_return_review");
                bool collectorSeams=SessionState.GetBool(Key+"collector_seams_only",false);SessionState.EraseBool(Key+"collector_seams_only");
                bool finalOnly=SessionState.GetBool(Key+"final_only",false),finalIntegral=SessionState.GetBool(Key+"final_integral",false);SessionState.EraseBool(Key+"final_only");SessionState.EraseBool(Key+"final_integral");
                bool finalTail=SessionState.GetBool(Key+"final_tail",false);SessionState.EraseBool(Key+"final_tail");
                bool finalThreshold=SessionState.GetBool(Key+"final_threshold",false);SessionState.EraseBool(Key+"final_threshold");
                bool closureMatrix=SessionState.GetBool(Key+"closure_matrix",false);SessionState.EraseBool(Key+"closure_matrix");
                bool closureAudio=SessionState.GetBool(Key+"closure_audio",false);SessionState.EraseBool(Key+"closure_audio");
                string passed=closureAudio?"VEINS WORLD AUDIO PLAY MODE PASSED: earned fixture, both walkers, B4 refusal/escape/victory, restores and music handoff.":closureMatrix?"VEINS CLOSURE VISUAL PLAY MODE PASSED: 16 native-stage preview formations, three viewports, no gameplay rewards or victories forced.":finalThreshold?"VEINS FINAL THRESHOLD PASSED: failed write, deliberate retry, unique grant, exterior and logo save/load.":finalIntegral?"VEINS FINAL INTEGRAL PASSED: native arrival to exterior, mandatory route, actual interactions/battles and unique exit grant.":
                    finalTail?"VEINS FINAL TAIL PASSED: earned Node snapshot, native guard, dam/threshold, return and durable saves.":
                    finalOnly?"VEINS FINAL SECTORS PASSED: native M-R, chest refusal/escape/victory, supports, rearm, guard, dam/threshold, return and durable saves.":
                    collectorSeams?"COLLECTOR SEAMS PLAY MODE PASSED: seven native corridor joins, sealed old entrance, follower, camera and save/load.":
                    cameraReturn?"VEINS CAMERA RETURN REVIEW PASSED: earned post-patrol return, canal/bend in both directions and non-clipped inlet framing.":
                    pressureOnly?"VEINS PRESSURE GALLERY PLAY MODE PASSED: native I/J/K/L route, mechanisms, return, checkpoint and durable saves.":
                    branchesOnly?"VEINS BRANCHES PLAY MODE PASSED: native G/H/S, both drain orders, unique/pending chests, storage retry and save/load.":
                    notificationOnly?"NOTIFICATION HUD PLAY MODE PASSED: IT/EN, four viewports, no overlap/clipping, authored layout restored and game data unchanged.":
                    colonyOnly?"VEINS COLONY PLAY MODE PASSED: native approach, optional loop, both quest orders, local flow, recovery, old/new saves and no repeated rewards.":
                    collectorOnly?"VEINS COLLECTOR PLAY MODE PASSED: native approach, D06 interruption and completion, perimeter/bridge/branches, anti-fall, shortcut and old/new saves.":
                    patrolOnly?"VEINS PATROL PLAY MODE PASSED: native arrival and first seal, lateral B1, anti-fall edges, native 2v2, grate, Collector link, return and old/new saves.":
                    mapOnly?"VEINS MAP PLAY MODE PASSED: native arrival/path, indoor map pixels, opaque unseen room, Perception/support, explored room, zone map, descent and save/load.":
                    returnOnly?"FIRST GALLERY RETURN DIAGNOSTIC PASSED: return from the previously earned native post-patrol snapshot; not a full gallery run.":
                    gallery?"VEINS FIRST GALLERY PLAY MODE PASSED: native arrival, discovery, independent support, seal/water, native patrol, legacy/reduced-motion paths and durable saves.":
                    SessionState.GetBool(Key+"channel_only",false)?"VEINS CHANNEL PLAY MODE PASSED: arrival dialogue, native bridge and both banks, follower, anti-fall edges, route and save/load.":
                    "VEINS ARRIVAL PLAY MODE PASSED: black/reveal, interruption, recruitment retry, reduced motion, Arena escape transition, camera/collision/follower and save/load.";
                Debug.Log(string.IsNullOrEmpty(error)?passed:"VEINS ARRIVAL PLAY MODE FAILED: "+error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Arrival test timed out.");
                if (!started)
                {
                    if (Save == null || !Save.IsReady) return;
                    started = true;
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("it");
                    stack.Push(Input.WithInput(Flow()));
                }
                if (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (!top.MoveNext()) { (top as IDisposable)?.Dispose(); stack.Pop(); }
                    else if (top.Current is IEnumerator nested) stack.Push(nested);
                    return;
                }
            }
            catch (Exception error)
            {
                SessionState.SetString(Key + "error", error + "; position=" + Player?.transform.position);
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            }
            VeinsCameraMotionProbe.WriteReport(SessionState.GetBool(Key+"final_only",false)||SessionState.GetBool(Key+"final_integral",false)?"FinalSectors":SessionState.GetBool(Key+"collector_seams_only",false)?"CollectorSeams":SessionState.GetBool(Key+"camera_return_review",false)?"CameraReturn":SessionState.GetBool(Key+"pressure_gallery_only",false)?"PressureGallery":SessionState.GetBool(Key+"branches_only",false)?"Branches":SessionState.GetBool(Key+"colony_checkpoint",false)?"Colony":"FirstGallery");
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Flow()
        {
            var commonSettings=GameSettingsStore.Load();commonSettings.reduceMotion=false;
            // Input.WithInput restores these private preferences, including after failed checks.
            if(SessionState.GetBool(Key+"branches_only",false)||SessionState.GetBool(Key+"closure_audio",false))commonSettings.muteAudioWhenUnfocused=false;
            GameSettingsStore.Save(commonSettings);
            if(SessionState.GetBool(Key+"closure_audio",false)){yield return VeinsClosurePlayModeChecks.VerifyOptionalBattleAudio();yield break;}
            if(SessionState.GetBool(Key+"closure_matrix",false)){yield return VeinsClosurePlayModeChecks.VerifyMatrix();yield break;}
            if(SessionState.GetBool(Key+"final_only",false)){yield return SessionState.GetBool(Key+"final_threshold",false)?VeinsFinalSectorPlayModeChecks.VerifyThresholdOnly():VeinsFinalSectorPlayModeChecks.Verify(true,SessionState.GetBool(Key+"final_tail",false));yield break;}
            if(SessionState.GetBool(Key+"collector_seams_only",false)){yield return VeinsCollectorSeamPlayModeChecks.Verify();yield break;}
            if(SessionState.GetBool(Key+"pressure_gallery_only",false)){yield return VeinsPressureGalleryPlayModeChecks.Verify();yield break;}
            if(SessionState.GetBool(Key+"branches_only",false)){yield return VeinsBranchesPlayModeChecks.Verify();yield break;}
            if(SessionState.GetBool(Key+"notification_only",false)){yield return InteractionMessagePlayModeChecks.Verify();yield break;}
            if(SessionState.GetBool(Key+"camera_return_review",false)){yield return VeinsFirstGalleryPlayModeChecks.VerifyReturn();yield return VeinsChannelPlayModeChecks.Verify();yield break;}
            if(SessionState.GetBool(Key+"return_only",false)){yield return VeinsFirstGalleryPlayModeChecks.VerifyReturn();yield break;}
            if(SessionState.GetBool(Key+"colony_checkpoint",false)){yield return VeinsColonyPlayModeChecks.Verify(true);yield break;}
            var settings = GameSettingsStore.Load(); settings.reduceMotion = false; GameSettingsStore.Save(settings);
            yield return OpeningOnBlack("ArrivalFirstLineDirect.png");
            var initial = GameSaveManager.Load(Save.ActiveSlotIndex);
            // Interrupt before recruitment, then exercise the actual cinematic loader, not a synthetic curtain.
            DialogueController.Instance.AbortDialogue();
            var interruptedSession = Save;
            Require(GameSaveSession.QueueRestoreForNextScene(initial), "Could not queue interrupted arrival.");
            LoadingScreen.LoadScene(initial.sceneName, LoadingTransitionStyle.Cinematic);
            yield return Input.Wait(() => Save != interruptedSession && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading,
                "Cinematic arrival did not restore.", 30);
            yield return OpeningOnBlack("ArrivalFirstLineCinematic.png");
            var dialogue = DialogueController.Instance;
            Input.Submit(dialogue.View.AdvanceButton);
            yield return Input.Delay(.15f);
            Require(dialogue.IsBackgroundTransitioning && !PlayerInputReader.CanReadGameplayInput,
                "World reveal did not block progression and gameplay.");
            // Interrupt a second time during the reveal: neither old coroutine may affect the next view.
            dialogue.AbortDialogue();
            Require(!dialogue.IsBackgroundTransitioning, "Aborted reveal retained its transition.");
            Require(GameSaveSession.QueueRestoreForNextScene(initial), "Could not queue interrupted reveal.");
            interruptedSession = Save;
            LoadingScreen.LoadScene(initial.sceneName, LoadingTransitionStyle.Cinematic);
            yield return Input.Wait(() => Save != interruptedSession && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading,
                "Interrupted reveal reload failed.", 30);
            yield return OpeningOnBlack("ArrivalFirstLine1920.png");
            dialogue = DialogueController.Instance;
            double revealStarted = EditorApplication.timeSinceStartup;
            Input.Submit(dialogue.View.AdvanceButton);
            yield return Input.Wait(() => dialogue.CurrentNode?.nodeId == "line_1" && !dialogue.IsBackgroundTransitioning,
                "World did not reveal at Kaelo's reply.", 5);
            Require(EditorApplication.timeSinceStartup - revealStarted >= 1 &&
                !dialogue.View.BackgroundImage.gameObject.activeSelf && !PlayerInputReader.CanReadGameplayInput,
                "Reveal was abrupt, stayed black or released controls before the dialogue finished.");
            Require(Vector3.Distance(Player.transform.position, VeinsArrivalRoomBuilder.Arrival) < .3f, "Named arrival missed the new room.");
            var follower = Object.FindFirstObjectByType<CompanionFollower>();
            Require(Vector3.Distance(follower.transform.position, Player.transform.position) < 2.8f, "Jonah was not staged beside Kaelo.");
            yield return Input.Delay(.6f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance > 1.5f, "Camera pressed into Kaelo at the arrival.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ArrivalDialogue1920.png", 1920, 1080);
            dialogue.ToggleFastForward();
            yield return Input.Wait(() => dialogue.IsWaitingForChoice, "Fast-forward did not stop at the introduction choices.", 10);
            Require(dialogue.VisibleChoiceCount == 3, "Arrival lost its three converging choices.");
            var gate=Object.FindObjectsByType<StoryRouteGateInteractable>(FindObjectsSortMode.None).Single(g=>g.name=="Passaggio dopo il reclutamento");
            Physics.SyncTransforms();var front=gate.transform.position-gate.transform.forward;
            Require(!gate.IsOpen&&Physics.CapsuleCastAll(front+Vector3.up*.4f,front+Vector3.up*1.55f,.25f,gate.transform.forward,2,~0,QueryTriggerInteraction.Ignore)
                .Any(h=>h.collider.GetComponentInParent<StoryRouteGateInteractable>()==gate),"Unrecruited party can pass the relocated gate.");
            dialogue.ToggleFastForward(); dialogue.SelectChoice(0);
            yield return FinishWithRecruitmentRetry(dialogue);
            Require(follower.IsAvailable && Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length == 1, "Recruitment did not retain a single follower.");
            Require(PlayerInputReader.CanReadGameplayInput && !dialogue.IsBackgroundTransitioning, "Dialogue left gameplay paused.");
            if(SessionState.GetBool(Key+"final_integral",false)){yield return VeinsFinalSectorPlayModeChecks.VerifyFromArrival();yield break;}
            if (SessionState.GetBool(Key + "colony_only", false))
            {
                yield return VeinsColonyPlayModeChecks.Verify();
                yield break;
            }
            if (SessionState.GetBool(Key + "collector_only", false))
            {
                yield return VeinsCollectorPlayModeChecks.Verify();
                yield break;
            }
            if (SessionState.GetBool(Key + "patrol_only", false))
            {
                yield return VeinsPatrolPlayModeChecks.Verify();
                yield break;
            }
            if (SessionState.GetBool(Key + "map_only", false))
            {
                yield return VeinsMapPlayModeChecks.Verify();
                yield break;
            }
            if(!SessionState.GetBool(Key+"skip_channel",false))yield return VeinsChannelPlayModeChecks.Verify();
            if(SessionState.GetBool(Key+"first_gallery",false))yield return VeinsFirstGalleryPlayModeChecks.Verify();
            if (SessionState.GetBool(Key + "channel_only", false)) yield break;
            follower = Object.FindFirstObjectByType<CompanionFollower>();
            dialogue = DialogueController.Instance;
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-43, -45));
            yield return Input.Delay(.6f);
            var camera = Camera.main.GetComponent<ZoneCameraController>();
            Require(camera.ActiveProfile.WorldOffset.y < 4, "Old overhead profile still active in the room.");
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(640, 480), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ArrivalRoom" + size.x + ".png", size.x, size.y);

            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-44, -44));
            double approach = EditorApplication.timeSinceStartup + .5;
            while (EditorApplication.timeSinceStartup < approach)
            { Input.MoveTowards(Player, VeinsArrivalRoomBuilder.DoorInteraction); yield return null; }
            Input.StopMovement();
            yield return Input.Delay(.6f);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ArrivalServiceDoor1920.png", 1920, 1080);
            yield return VeinsDungeonPlayModeChecks.Interact("gf01_veins_service_door_inspection");
            double stop = EditorApplication.timeSinceStartup + 1.2;
            while (EditorApplication.timeSinceStartup < stop) { Input.MoveTowards(Player, new Vector3(-49, 0, -44.5f), true); yield return null; }
            Input.StopMovement();
            Require(Player.transform.position.x > -46.1f, "Player passed through the closed service door.");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-43, -46));
            stop = EditorApplication.timeSinceStartup + 1;
            while (EditorApplication.timeSinceStartup < stop) { Input.MoveTowards(Player, new Vector3(-43, 0, -51), true); yield return null; }
            Input.StopMovement();
            Require(Player.transform.position.z > -47.7f, "Player passed through the south wall.");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-42, -44));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-37, -44));
            Require(Player.transform.position.y > -.1f && follower.transform.position.x > -40.5f, "Dry connector or follower blocked.");
            yield return Input.Delay(.6f);
            Require(Camera.main.GetComponent<ZoneCameraController>().CurrentCameraDistance > 2, "Connector camera pressed into Kaelo.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("ArrivalConnector1920.png", 1920, 1080);
            Require(Save.SaveNow(), "Could not save at connector.");
            var saved = GameSaveManager.Load(Save.ActiveSlotIndex);
            var before = Save;
            LoadingScreen.LoadScene(saved.sceneName);
            yield return Input.Wait(() => Save != before && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading, "Reload failed.", 30);
            Require(!DialogueController.IsDialogueActive, "Completed arrival replayed on reload.");
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Vector3.Distance(Player.transform.position, saved.player.position.ToVector3()) < .4f, "Reload moved the player unnecessarily.");
            Require(JsonUtility.ToJson(Save.CaptureCurrentStateSnapshot().party) == JsonUtility.ToJson(saved.party), "Reload changed party resources.");
            Require(Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length == 1, "Reload duplicated Jonah.");
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-42, -44));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-34, -44));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-34, -31));
            yield return VeinsDungeonPlayModeChecks.Walk(new Vector2(-38, -24));
            Require(Player.transform.position.y > -.1f, "Could not reach the preserved next sector.");
            var legacy = Save.CaptureCurrentStateSnapshot();
            legacy.player.position = new SerializableVector3(new Vector3(-39, .03f, -47));
            Require(GameSaveManager.Save(legacy), "Could not prepare the legacy-position fixture.");
            before = Save; LoadingScreen.LoadScene(legacy.sceneName);
            yield return Input.Wait(() => Save != before && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading, "Legacy reload failed.", 30);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(Vector3.Distance(Player.transform.position, VeinsArrivalRoomBuilder.Arrival) < .4f, "Legacy position embedded in a new wall was not recovered.");
            var restored = Save.CaptureCurrentStateSnapshot();
            Require(JsonUtility.ToJson(restored.party) == JsonUtility.ToJson(legacy.party) && restored.bronze == legacy.bronze,
                "Legacy placement recovery changed party or currency.");
            Require(restored.inventory.Select(e => JsonUtility.ToJson(e)).SequenceEqual(legacy.inventory.Select(e => JsonUtility.ToJson(e))) &&
                restored.quests.Select(e => JsonUtility.ToJson(e)).SequenceEqual(legacy.quests.Select(e => JsonUtility.ToJson(e))),
                "Legacy placement recovery changed items or quests.");

            settings = GameSettingsStore.Load(); settings.reduceMotion = true; GameSettingsStore.Save(settings);
            Require(GameSaveManager.Save(initial) && GameSaveSession.QueueRestoreForNextScene(initial), "Could not queue reduced-motion opening.");
            before = Save; LoadingScreen.LoadScene(initial.sceneName, LoadingTransitionStyle.Cinematic);
            yield return Input.Wait(() => Save != before && GameSaveSession.IsGameplayReady && !LoadingScreen.IsLoading,
                "Reduced-motion reload failed.", 30);
            yield return OpeningOnBlack("ArrivalReducedMotion.png");
            dialogue = DialogueController.Instance;
            Input.Submit(dialogue.View.AdvanceButton);
            yield return Input.Wait(() => dialogue.CurrentNode?.nodeId == "line_1" && !dialogue.IsBackgroundTransitioning,
                "Reduced motion left a stale reveal coroutine.", 3);
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(PlayerInputReader.CanReadGameplayInput && !dialogue.IsBackgroundTransitioning, "Reduced motion did not release controls.");

            // Fixture starts after the Ordalia: the escape dialogue and subsequent scene handoff are native.
            settings = GameSettingsStore.Load(); settings.reduceMotion = false; GameSettingsStore.Save(settings);
            var arena = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(initial));
            arena.sceneName = "Chapter01_Arena";
            SceneArrivalCoordinator.SetPendingArrival(arena, "arena_entry");
            arena.customData.RemoveAll(e => e.key.StartsWith("story.flow."));
            arena.customData.Add(new SaveKeyValue { key = "story.flow.current_chapter", value = ChapterOneContentBuilder.ChapterId });
            arena.customData.Add(new SaveKeyValue { key = "story.flow.active_sequence", value = ArenaOpeningDirector.FallId });
            arena.customData.Add(new SaveKeyValue { key = "story.flow.completed." + ArenaOpeningDirector.IntroductionId, value = "1" });
            arena.customData.Add(new SaveKeyValue { key = "story.flow.completed.gf01_arena_pact", value = "1" });
            arena.customData.Add(new SaveKeyValue { key = "world.exploration.encounter.gf01_arena_ordeal", value = "1" });
            Require(GameSaveManager.Save(arena) && GameSaveSession.QueueRestoreForNextScene(arena), "Could not queue post-Ordalia escape fixture.");
            LoadingScreen.LoadScene(arena.sceneName);
            yield return Input.Wait(() => SceneManager.GetActiveScene().name == arena.sceneName && !LoadingScreen.IsLoading &&
                DialogueController.Instance?.CurrentNode != null, "Saved Arena escape did not resume.", 30);
            dialogue = DialogueController.Instance;
            Require(dialogue.ActiveDialogue.ConversationId == ArenaOpeningDirector.FallId, "Fixture repeated the Ordalia or its introduction.");
            while (dialogue != null && dialogue.ActiveDialogue?.ConversationId == ArenaOpeningDirector.FallId)
            {
                if (dialogue.CurrentNode != null && !dialogue.IsBackgroundTransitioning) Input.Submit(dialogue.View.AdvanceButton);
                yield return Input.Delay(.15f);
            }
            yield return Input.Wait(() => SceneManager.GetActiveScene().name == "Chapter01_Veins" && !LoadingScreen.IsLoading &&
                DialogueController.Instance?.CurrentNode != null, "Arena escape did not reach Veins opening.", 30);
            Require(LoadingScreen.Instance.ActiveTransitionStyle == LoadingTransitionStyle.Cinematic,
                "Arena escape used a progress/tips loading screen instead of its black transition.");
            yield return OpeningOnBlack("ArrivalFromArena1920.png");
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
            Require(PlayerInputReader.CanReadGameplayInput && Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length == 1,
                "Arena handoff lost control or duplicated Jonah.");
        }

        private static IEnumerator FinishWithRecruitmentRetry(DialogueController dialogue)
        {
            double limit = EditorApplication.timeSinceStartup + 20;
            bool mouse = true;
            void Submit()
            {
                Button button = dialogue.View.AdvanceButton;
                if (mouse) ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                else Input.Submit(button);
                mouse = !mouse;
            }
            while (dialogue.CurrentNode?.nextNodeId != "end")
            {
                Require(EditorApplication.timeSinceStartup < limit, "Introduction did not reach recruitment.");
                Submit(); yield return Input.Delay(.12f);
            }
            if (!dialogue.IsCurrentLineComplete) { Submit(); yield return Input.Delay(.15f); }
            string temporary = GameSaveManager.GetSaveSlotPath(Save.ActiveSlotIndex) + ".tmp";
            Directory.CreateDirectory(temporary);
            try
            {
                Submit(); yield return Input.Delay(.15f);
                Require(dialogue.LastCommitError != null && DialogueController.IsDialogueActive &&
                    !Object.FindFirstObjectByType<CompanionFollower>().IsAvailable && !PlayerInputReader.CanReadGameplayInput,
                    "Failed recruitment escaped rollback or released control.");
            }
            finally { Directory.Delete(temporary); }
            Submit(); yield return Input.Delay(.15f);
            Require(Object.FindFirstObjectByType<CompanionFollower>().IsAvailable, "Recruitment retry failed.");
            yield return VeinsDungeonPlayModeChecks.FinishActivity();
        }

        private static IEnumerator OpeningOnBlack(string capture)
        {
            yield return Input.Wait(() => DialogueController.Instance?.CurrentNode?.nodeId == "line_0" &&
                !DialogueController.Instance.IsBackgroundTransitioning, "First Jonah line did not appear on black.", 15);
            var dialogue = DialogueController.Instance;
            Require(!PlayerInputReader.CanReadGameplayInput && dialogue.View.BackgroundImage.color.a > .99f,
                "First line exposed the world or allowed movement.");
            Require(dialogue.CurrentNode.speaker.DisplayName.Resolve() == "Sconosciuto", "Jonah's identity was revealed early.");
            Input.Submit(dialogue.View.AdvanceButton);
            yield return Input.Delay(.15f);
            // Finish the typewriter only, leaving the first line available for the capture and next input.
            Require(dialogue.CurrentNode.nodeId == "line_0", "First input skipped the first line.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture(capture, 1920, 1080, afterRead: texture =>
            {
                for (int y = texture.height / 2; y < texture.height * 9 / 10; y += 31)
                    for (int x = texture.width / 4; x < texture.width * 3 / 4; x += 31)
                    {
                        var pixel = texture.GetPixel(x, y);
                        Require(pixel.maxColorComponent < .015f, "World flashed through the arrival black frame.");
                    }
            });
        }

        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
