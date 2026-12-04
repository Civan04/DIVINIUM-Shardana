using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatTransitionPlayModeSmokeTest
    {
        private const string Key = "divinium.combat_transition_smoke";
        private static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private static readonly List<Object> temporary = new List<Object>();
        private static CombatController combat;
        private static DialogueController dialogue;
        private static string failure;
        private static double deadline;

        static CombatTransitionPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged += StateChanged;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type == LogType.Exception && SessionState.GetBool(Key, false) && trace.Contains("UnityEditor.Search.SearchDatabase"))
                    SessionState.SetBool(Key + ".indexingError", true);
            };
        }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".indexingError", false);
            SessionState.SetString(Key + ".settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var data = new SerializedObject(session);
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" }) data.FindProperty(field).boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.EnterPlaymode();
        }

        private static void StateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                routines.Clear(); routines.Push(Check()); deadline = EditorApplication.timeSinceStartup + 100;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + ".settings", "{}")));
                SessionState.SetBool(Key, false);
                Debug.Log(failure == null ? "Combat transition Play Mode smoke test passed." : "Combat transition Play Mode smoke test failed: " + failure);
                EditorApplication.Exit(failure == null ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                if (SessionState.GetBool(Key + ".indexingError", false))
                {
                    SessionState.SetBool(Key + ".indexingError", false);
                    if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                }
                Require(EditorApplication.timeSinceStartup < deadline, "Transition test timed out.");
                if (routines.Count > 0)
                {
                    var current = routines.Peek();
                    if (!current.MoveNext()) routines.Pop();
                    else if (current.Current is IEnumerator child) routines.Push(child);
                    return;
                }
            }
            catch (Exception error) { failure = error.ToString(); Debug.LogException(error); }
            EditorApplication.update -= Tick;
            dialogue?.AbortDialogue();
            combat?.View?.presentationPlayer.ResetImmediate(Array.Empty<CombatantCardView>());
            foreach (var item in temporary) if (item != null) Object.Destroy(item);
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            while (!GameSaveSession.IsGameplayReady) yield return null;
            combat = Object.FindFirstObjectByType<CombatController>();
            dialogue = Object.FindFirstObjectByType<DialogueController>();
            var view = combat.View; var player = view.presentationPlayer;
            var settings = GameSettingsStore.Load();
            settings.autoAdvanceDialogues = false;
            var curtain = player.OpeningMask.GetComponent<CanvasGroup>();
            view.SetVisibleImmediate(true);
            view.SetCommandLayout(true, false);
            for (int mode = 0; mode < 3; mode++)
            {
                settings.reduceMotion = mode == 1; settings.reduceFlashes = mode == 2; GameSettingsStore.Save(settings);
                bool covered = false;
                player.PrepareForEncounter(Array.Empty<CombatantCardView>(), false, () =>
                {
                    Require(player.OpeningMask.Coverage == 1 && player.OpeningCurtainAlpha == 1, "Scene switched before complete black coverage.");
                    covered = true;
                });
                Require(player.IsOpening, "Opening did not block input.");
                while (player.IsOpening) yield return null;
                Require(covered && player.CombatCanvasAlpha == 1 && !curtain.gameObject.activeSelf, "Opening did not restore the UI.");
                covered = false;
                yield return player.PlayClosing(() => { Require(player.OpeningCurtainAlpha == 1, "Exit switched before black."); covered = true; });
                Require(covered && !player.IsClosing && player.OpeningCurtainAlpha == 0, "Exit left a black screen.");
                player.ResetImmediate(Array.Empty<CombatantCardView>());
            }
            player.PrepareForEncounter(Array.Empty<CombatantCardView>(), false);
            player.ResetImmediate(Array.Empty<CombatantCardView>());
            Require(!player.IsOpening && !curtain.gameObject.activeSelf && !curtain.blocksRaycasts, "Interrupted opening retained input blocking.");
            foreach (int width in new[] { 640, 1920, 2560 })
            {
                curtain.gameObject.SetActive(true); curtain.ignoreParentGroups = true; curtain.alpha = 1;
                player.OpeningMask.SetCoverage(.5f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatTransition_Bands_" + width + ".png", width, width == 640 ? 480 : 1080,
                    afterRead: image => Require(BlackFraction(image) > .25f && BlackFraction(image) < .8f, "Pixel bands are missing or cover the whole viewport prematurely."));
                player.ResetImmediate(Array.Empty<CombatantCardView>());
            }
            settings.reduceMotion = false; settings.reduceFlashes = false; GameSettingsStore.Save(settings);
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            party.RestoreSave(new GameSaveData { party = new PartySaveData() });
            Require(party.Recruit("kaelo", 1, true), "Fixture could not recruit Kaelo.");
            party.SetActiveParty(new[] { "kaelo" });
            combat.ActionPresentationDelay = .01f;
            Require(combat.StartEncounter(Object.FindFirstObjectByType<CombatEncounterInteractable>().Encounter), "Fixture battle could not start.");
            typeof(CombatController).GetField("narrativePresentationActive", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(combat, true);
            view.SetCommandLayout(true, false);
            var actor = combat.Session.Party[0]; int hp = actor.CurrentHealth, energy = actor.Energy, round = combat.Session.RoundNumber;
            var background = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneArenaDialogueBuilder.Folder + "ArenaPact.asset").VisualNovelBackground;
            var alternative = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f); temporary.Add(alternative);
            var asset = Conversation("transition.background", background, alternative);
            bool commit = false;
            Require(DialogueController.PlayStoryDialogue(asset, apply => commit && apply(), () => "Fixture write failure"), "Background dialogue refused.");
            Require(dialogue.IsBackgroundTransitioning && dialogue.CurrentNode == null, "Background was shown without a transition.");
            dialogue.AdvanceDialogue(); dialogue.OpenLog();
            Require(!dialogue.IsLogOpen && dialogue.CurrentNode == null, "Input bypassed the initial fade.");
            while (dialogue.IsBackgroundTransitioning) yield return null;
            Require(view.root.activeInHierarchy && dialogue.View.BackgroundImage.sprite == background, "Battle or background disappeared.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatTransition_Dialogue_640.png", 640, 480);
            yield return AdvanceTo("line_1");
            Require(!dialogue.IsBackgroundTransitioning, "Same-background speaker change triggered black.");
            yield return AdvanceTo("line_2");
            Require(dialogue.IsBackgroundTransitioning, "Background override did not fade.");
            while (dialogue.IsBackgroundTransitioning) yield return null;
            Require(dialogue.View.BackgroundImage.sprite == alternative, "Override not installed.");
            yield return AdvanceTo("line_3");
            while (dialogue.IsBackgroundTransitioning) yield return null;
            Require(dialogue.View.BackgroundImage.sprite == background, "Default background not restored.");
            yield return AdvanceTo("end");
            Require(DialogueController.IsDialogueActive && !dialogue.IsBackgroundTransitioning && dialogue.LastCommitError != null, "Failed completion faded out or skipped retry.");
            commit = true; yield return null; dialogue.AdvanceDialogue();
            Require(dialogue.IsBackgroundTransitioning, "Successful retry did not fade back to battle.");
            while (DialogueController.IsDialogueActive) yield return null;
            Require(dialogue.View.TransitionOpacity == 0 && view.root.activeInHierarchy, "Battle did not resume cleanly.");
            var plain = Conversation("transition.plain", null, null);
            Require(DialogueController.PlayStoryDialogue(plain, apply => apply(), () => ""), "Plain dialogue refused.");
            Require(!dialogue.IsBackgroundTransitioning && dialogue.CurrentNode.nodeId == "line_0" && view.root.activeInHierarchy, "Plain dialogue hid battle or used black.");
            for (int i = 1; i < 4; i++) yield return AdvanceTo("line_" + i);
            yield return AdvanceTo("end");
            Require(!DialogueController.IsDialogueActive && !dialogue.IsBackgroundTransitioning, "Plain dialogue used an exit fade.");
            settings.reduceMotion = true; GameSettingsStore.Save(settings);
            Require(DialogueController.PlayStoryDialogue(asset, apply => apply(), () => ""), "Abort fixture refused.");
            Require(dialogue.IsBackgroundTransitioning, "Reduced motion removed the simple dialogue fade.");
            yield return null; dialogue.AbortDialogue(); yield return null;
            Require(!DialogueController.IsDialogueActive && dialogue.View.TransitionOpacity == 0, "Abort left a curtain or active dialogue.");
            var overrideOnly = Conversation("transition.override_only", null, alternative);
            overrideOnly.Nodes[0].backgroundOverride = alternative;
            Require(DialogueController.PlayStoryDialogue(overrideOnly, apply => apply(), () => ""), "Initial override fixture refused.");
            Require(dialogue.IsBackgroundTransitioning && !dialogue.View.IsPresentationContentVisible,
                "Initial node override exposed stale dialogue content before black.");
            dialogue.AbortDialogue();
            Require(actor.CurrentHealth == hp && actor.Energy == energy && combat.Session.RoundNumber == round && combat.Session.PlayerActions.Count == 0,
                "Presentation changed battle state.");
            Debug.Log("Transitions verified: pixel/fade accessibility, covered callbacks, three viewport GPU captures, background entry/override/return, no fade on same/absent background, input guards, commit retry and abort; HP/EN/round/queue unchanged.");
        }

        private static DialogueAsset Conversation(string id, Sprite background, Sprite alternative)
        {
            var asset = ScriptableObject.CreateInstance<DialogueAsset>(); temporary.Add(asset);
            var nodes = new List<DialogueNodeData>();
            var speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            for (int i = 0; i < 4; i++)
            {
                var text = new LocalizedDialogueText(); text.Configure("", "Test", "Test");
                nodes.Add(new DialogueNodeData { nodeId = "line_" + i, type = DialogueNodeType.Line, speaker = speaker, text = text,
                    minimumAdvanceDelay = 0, nextNodeId = i == 3 ? "end" : "line_" + (i + 1), backgroundOverride = i == 2 ? alternative : null });
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            asset.Configure(id, DialoguePresentationMode.VisualNovel, speaker, background, "line_0", nodes);
            return asset;
        }

        private static IEnumerator AdvanceTo(string id)
        {
            while (!dialogue.IsCurrentLineComplete || dialogue.IsBackgroundTransitioning) yield return null;
            float wait = Time.unscaledTime + .2f; while (Time.unscaledTime < wait) yield return null;
            dialogue.AdvanceDialogue(); yield return null;
            if (id != "end")
                while (dialogue.CurrentNode?.nodeId != id && dialogue.IsBackgroundTransitioning) yield return null;
            Require(dialogue.CurrentNode?.nodeId == id || id == "end" && !DialogueController.IsDialogueActive, "Did not advance to " + id);
        }

        private static float BlackFraction(Texture2D texture)
        {
            int dark = 0; var pixels = texture.GetPixels32();
            foreach (var pixel in pixels) if (pixel.r < 4 && pixel.g < 4 && pixel.b < 4) dark++;
            return dark / (float)pixels.Length;
        }
        private static void Require(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
    }
}
