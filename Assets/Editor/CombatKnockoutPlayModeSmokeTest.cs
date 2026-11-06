using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatKnockoutPlayModeSmokeTest
    {
        const string Key = "divinium.knockout_smoke.";
        static readonly Stack<IEnumerator> work = new Stack<IEnumerator>();
        static int lastFrame;
        static double deadline;
        static CombatKnockoutPlayModeSmokeTest() { EditorApplication.playModeStateChanged += State; }

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" || Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetBool(Key + "run", true); SessionState.EraseString(Key + "error");
            SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour is ArenaOpeningDirector) behaviour.enabled = false;
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var data = new SerializedObject(session);
            foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" }) data.FindProperty(field).boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo(); EditorApplication.EnterPlaymode();
        }

        static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "run", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                work.Clear(); work.Push(Check()); lastFrame = -1; deadline = EditorApplication.timeSinceStartup + 65;
                EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key + "run", false);
            GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + "settings", "")));
            string error = SessionState.GetString(Key + "error", "");
            Debug.Log(string.IsNullOrEmpty(error) ? "KO Play Mode passed: animated world and UI fallback presentation, ground clipping, stable transforms/framing, hidden sprite/shadow, persistent HUD, recovery and reduced motion. Presentation fixture, not a played victory." : "KO Play Mode failed: " + error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "KO fixture timed out.");
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                while (work.Count > 0)
                {
                    var task = work.Peek();
                    if (!task.MoveNext()) { work.Pop(); continue; }
                    if (task.Current is IEnumerator child) { work.Push(child); continue; }
                    return;
                }
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        static IEnumerator Check()
        {
            var settings = GameSettingsStore.Load(); settings.reduceMotion = false; settings.combatPresentationSpeedIndex = 1; GameSettingsStore.Save(settings);
            yield return Wait(() => GameSaveSession.IsGameplayReady);
            yield return Delay(.5f);
            var controller = Object.FindFirstObjectByType<CombatController>();
            Require(CombatController.TryStartEncounter("prototype_combat_trial"), "Could not start the isolated arena fixture.");
            yield return Wait(() => controller.Session != null && !controller.View.presentationPlayer.IsOpening && controller.CurrentSelectionMode == "Commands");
            var view = controller.View;
            Require(view.UsesWorldStage, "Fixture did not select native 3D battle presentation.");
            var actor = controller.Session.Enemies[0];
            var fighter = view.ActiveStageSlots.Single(value => value.RuntimeId == actor.RuntimeId);
            var cards = view.enemyContent.GetComponentsInChildren<CombatantCardView>().Concat(view.partyContent.GetComponentsInChildren<CombatantCardView>()).ToArray();
            Vector3 position = fighter.transform.position;
            yield return ChapterOnePanoramaPlayModeChecks.Capture("KO_World_Before.png", 1920, 1080);
            Bounds localBounds = fighter.worldPresenter.Renderer.localBounds;
            actor.ApplyDamage(int.MaxValue); Refresh(controller);
            Require(!fighter.IsKnockoutHidden, "Sprite disappeared before its KO cue.");
            var timing = new SerializedObject(view.presentationPlayer); timing.FindProperty("knockoutDuration").floatValue = 4; timing.ApplyModifiedPropertiesWithoutUndo();
            var events = new[] { new CombatEvent(CombatEventKind.Knockout, actor.RuntimeId, actor.RuntimeId, 0, "") };
            view.presentationPlayer.StartCoroutine(view.presentationPlayer.PlayEvents(events, cards, _ => "K.O.", .1f));
            yield return Wait(() => fighter.KnockoutProgress > .2f);
            yield return ChapterOnePanoramaPlayModeChecks.Capture("KO_World_Mid.png", 1920, 1080, beforeRead: () =>
            {
                Require(fighter.KnockoutProgress > 0 && fighter.KnockoutProgress < 1 && fighter.worldPresenter.Renderer.enabled,
                    "Mid-animation capture did not contain a live KO transition.");
                // RenderTexture aspect changes legitimately rotate billboards; their local geometry must not sink.
                Require(fighter.transform.position == position && fighter.worldPresenter.Renderer.localBounds == localBounds,
                    "KO moved the actor or its local framing bounds.");
                Require(!ShaderUtil.ShaderHasError(fighter.worldPresenter.Renderer.sharedMaterial.shader), "World KO shader has compiler errors.");
            });
            yield return Wait(() => !view.presentationPlayer.IsPresenting); yield return null;
            Refresh(controller); Refresh(controller);
            var shadow = fighter.worldPresenter.GetComponentInChildren<CharacterGroundShadow>(true);
            Require(fighter.IsKnockoutHidden && !fighter.worldPresenter.Renderer.enabled && !shadow.ShadowRenderer.enabled,
                "KO sprite or shadow returned after HUD refresh.");
            Require(cards.Single(card => card.RuntimeId == actor.RuntimeId).gameObject.activeInHierarchy && actor.CurrentHealth == 0,
                "KO removed the HUD card or healed the actor.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("KO_World_After.png", 1920, 1080);
            actor.Revive(1); Refresh(controller);
            Require(fighter.KnockoutProgress == 0 && fighter.worldPresenter.Renderer.enabled, "Recovery did not restore the world visual.");
            yield return ChapterOnePanoramaPlayModeChecks.Capture("KO_World_Recovery.png", 1920, 1080);

            settings.reduceMotion = true; GameSettingsStore.Save(settings);
            actor.ApplyDamage(int.MaxValue); Refresh(controller);
            yield return view.presentationPlayer.PlayEvents(events, cards, _ => "K.O.", .1f);
            Require(fighter.IsKnockoutHidden, "Reduced motion left a defeated fighter visible.");

            // Verify the fallback UI shader too, without changing any native battle prefab.
            actor.Revive(1); var ui = view.enemyStageSlots[0]; ui.Apply(actor, view.fallbackFighterSprite, false);
            actor.ApplyDamage(int.MaxValue); ui.Apply(actor, view.fallbackFighterSprite, false); Require(ui.BeginKnockout(), "UI KO did not start.");
            ui.SetKnockoutProgress(.5f);
            Require(ui.canvasGroup.alpha > 0 && ui.canvasGroup.alpha < 1 && !ShaderUtil.ShaderHasError(ui.spriteImage.material.shader),
                "UI KO did not fade or compile.");
            ui.SetKnockoutProgress(1); ui.SetFrame(Color.clear, 0, 1, 0, 1);
            Require(ui.canvasGroup.alpha == 0, "UI KO returned during presentation reset.");
        }

        static void Refresh(CombatController controller) => typeof(CombatController).GetMethod("RefreshAllState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controller, null);
        static IEnumerator Wait(Func<bool> condition) { while (!condition()) yield return null; }
        static IEnumerator Delay(float seconds) { double end = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < end) yield return null; }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
