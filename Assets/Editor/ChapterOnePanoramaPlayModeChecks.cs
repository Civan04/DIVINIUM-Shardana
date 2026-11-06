using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOnePanoramaPlayModeChecks
    {
        public static IEnumerator Verify(GameSaveSession session, bool checkThreshold = true) => Flatten(VerifyPath(session, checkThreshold));

        private static IEnumerator VerifyPath(GameSaveSession session, bool checkThreshold)
        {
            if (checkThreshold) yield return ChapterOneOpeningPlayModeChecks.VerifyVeinsExit(session);
            session = Object.FindFirstObjectByType<GameSaveSession>();
            var pendingExit = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(pendingExit.unlockedFlags.Contains(GameProgressFlags.VeinsCleared.ToLowerInvariant()) &&
                !pendingExit.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()), "Panorama requires a pending committed exit.");
            var original = GameSettingsStore.Load(); var settings = original.Clone();
            settings.autoAdvanceDialogues = false; settings.autoAdvanceNarrativeSequences = false;
            GameSettingsStore.Save(settings);
            string path = GameSaveManager.GetSaveSlotPath(session.ActiveSlotIndex), temporary = path + ".tmp";
            try
            {
                yield return Wait(() => DialogueController.IsDialogueActive, "Panorama dialogue did not start.");
                var presentation = Object.FindFirstObjectByType<WorldStoryPresentation>();
                var dialogue = Object.FindFirstObjectByType<DialogueController>();
                Require(presentation.CompanionVisual.activeSelf && !PlayerInputReader.CanReadGameplayInput && session.SaveNow() &&
                    !Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOnePanoramaContentBuilder.DialogueId),
                    "Panorama lost Jonah/world pause or saved a premature dialogue completion.");
                // The historical fixture predates two C1 objectives. Compare against its restored, migrated snapshot.
                pendingExit = GameSaveManager.Load(session.ActiveSlotIndex);
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PanoramaPendingFixture.json")), JsonUtility.ToJson(pendingExit, true));
                var camera = Camera.main;
                Require(camera.GetComponent<ZoneCameraController>().ActiveProfile == AssetDatabase.LoadAssetAtPath<CameraProfile>(ChapterOnePanoramaContentBuilder.CameraPath),
                    "Exterior camera did not select the panorama profile.");
                dialogue.AbortDialogue();
                yield return Restore(pendingExit);
                session = Object.FindFirstObjectByType<GameSaveSession>();
                yield return Wait(() => DialogueController.IsDialogueActive, "Interrupted panorama did not resume.");
                dialogue = Object.FindFirstObjectByType<DialogueController>();
                Require(dialogue.CurrentNode?.nodeId == "TXT_ND_C1_016_DESC_01", "Interrupted panorama resumed with missing description.");
                for (int i = 0; i < 5; i++)
                {
                    Require(dialogue.CurrentNode?.nodeId == (i == 0 ? "TXT_ND_C1_016_DESC_01" : "TXT_ND_C1_016_" + i.ToString("00")), "Panorama line order changed.");
                    if (!dialogue.IsCurrentLineComplete) Submit(dialogue.View.AdvanceButton, false);
                    Canvas.ForceUpdateCanvases();
                    Require(dialogue.View.LineText.cachedTextGenerator.characterCountVisible >= dialogue.View.LineText.text.TrimEnd().Length,
                        "Panorama text is clipped at " + Screen.width + "x" + Screen.height);
                    Require(dialogue.View.SpeakerNameText.text == (i == 0 ? "" : i % 2 == 1 ? "Kaelo" : "Jonah"),
                        "Description was spoken or panorama speaker was incorrect.");
                    if (i == 2)
                    {
                        Submit(dialogue.View.AdvanceButton, false);
                        Require(dialogue.CurrentNode.nodeId == "TXT_ND_C1_016_02", "The staging pause was skipped by manual input.");
                        yield return Delay(0.65f);
                    }
                    if (i == 4) Directory.CreateDirectory(temporary);
                    Submit(dialogue.View.AdvanceButton, i % 2 == 0); yield return null;
                }
                Require(DialogueController.IsDialogueActive && dialogue.LastCommitError != null &&
                    !Object.FindFirstObjectByType<DialogueSaveComponent>().HasCompleted(ChapterOnePanoramaContentBuilder.DialogueId) &&
                    !StoryFlowController.Instance.HasActiveSequence, "Failed dialogue End leaked completion or pending logo.");
                RequireUnchangedProgress(pendingExit, GameSaveManager.Load(session.ActiveSlotIndex));
                Directory.Delete(temporary); Submit(dialogue.View.AdvanceButton, false);
                yield return Wait(() => NarrativeSlideshowController.IsPlaying, "Dialogue retry did not open logo.");
                var pendingLogo = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(pendingLogo.customData.Any(value => value.key == "dialogue.completed." + ChapterOnePanoramaContentBuilder.DialogueId) &&
                    !pendingLogo.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()), "Dialogue and logo pending state were not saved separately.");
                var slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                yield return Wait(() => !slideshow.IsTransitioning && slideshow.View.continueButton.interactable, "Logo did not become interactive.");
                VerifyLogo(slideshow);
                yield return Capture("PanoramaLogo.png");
                yield return Capture("PanoramaLogoLow.png", 640, 480);
                yield return Capture("PanoramaLogoUltrawide.png", 2560, 1080);
                Directory.CreateDirectory(temporary); Submit(slideshow.View.skipButton, true); yield return null;
                Require(NarrativeSlideshowController.IsPlaying && StoryFlowController.Instance.LastCommitError != null &&
                    !Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown) &&
                    slideshow.View.bodyText.enabled && !string.IsNullOrWhiteSpace(slideshow.View.bodyText.text) &&
                    (slideshow.View.continueLabel.text == "Riprova" || slideshow.View.continueLabel.text == "Retry"),
                    "Failed skip closed the logo or lost retry feedback.");
                RequireUnchangedProgress(pendingExit, GameSaveManager.Load(session.ActiveSlotIndex));
                Directory.Delete(temporary); Submit(slideshow.View.continueButton, false);
                yield return Wait(() => !NarrativeSlideshowController.IsPlaying && PlayerInputReader.CanReadGameplayInput, "Logo retry did not return control.");
                var completed = GameSaveManager.Load(session.ActiveSlotIndex);
                Require(completed.unlockedFlags.Contains(GameProgressFlags.LogoShown.ToLowerInvariant()), "Logo completion flag not saved.");
                RequireUnchangedProgress(pendingExit, completed);
                yield return null;
                var message = (Text)typeof(InteractionPromptView).GetField("messageText", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(Object.FindFirstObjectByType<InteractionPromptView>());
                Canvas.ForceUpdateCanvases();
                Require(message.isActiveAndEnabled && message.text.Contains("Kaelo: +122 EXP") &&
                    message.cachedTextGenerator.characterCountVisible >= message.text.Length, "Deferred recorded reward was missing or clipped.");
                Require(!Object.FindFirstObjectByType<WorldStoryPresentation>().CompanionVisual.activeSelf, "Staged Jonah became a permanent exploration companion.");

                yield return Restore(pendingLogo);
                yield return Wait(() => NarrativeSlideshowController.IsPlaying, "Pending logo did not resume from save.");
                Require(!DialogueController.IsDialogueActive, "Saved pending logo replayed the conversation.");
                slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                yield return Wait(() => !slideshow.IsTransitioning && slideshow.View.continueButton.interactable, "Resumed logo not interactive.");
                Submit(slideshow.View.continueButton, true);
                yield return Wait(() => !NarrativeSlideshowController.IsPlaying && PlayerInputReader.CanReadGameplayInput, "Continue did not complete resumed logo.");
                RequireUnchangedProgress(pendingExit, GameSaveManager.Load(pendingExit.slotIndex));
                yield return Restore(completed);
                yield return Delay(1.2f);
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && PlayerInputReader.CanReadGameplayInput &&
                    Object.FindFirstObjectByType<PlayerMotor>().transform.position.z > 35.8f, "Completed logo replayed or returned inside.");

                settings.reduceMotion = true; settings.reduceFlashes = true; settings.masterVolume = 0f;
                GameSettingsStore.Save(settings);
                yield return Restore(pendingLogo);
                yield return Wait(() => NarrativeSlideshowController.IsPlaying, "Reduced-motion logo did not resume.");
                slideshow = Object.FindFirstObjectByType<NarrativeSlideshowController>();
                yield return Wait(() => !slideshow.IsTransitioning && slideshow.View.continueButton.interactable, "Reduced-motion logo blocked input.");
                VerifyLogo(slideshow); Submit(slideshow.View.skipButton, false);
                yield return Wait(() => !NarrativeSlideshowController.IsPlaying && PlayerInputReader.CanReadGameplayInput, "Muted reduced-motion skip failed.");
                RequireUnchangedProgress(pendingExit, GameSaveManager.Load(pendingExit.slotIndex));
                settings.autoAdvanceDialogues = true; settings.autoAdvanceNarrativeSequences = true;
                GameSettingsStore.Save(settings);
                yield return Restore(pendingExit);
                yield return Wait(() => DialogueController.IsDialogueActive, "Automatic panorama did not start.");
                yield return Capture("PanoramaDialogue.png");
                yield return Wait(() => Object.FindFirstObjectByType<GameProgressSaveComponent>().HasFlag(GameProgressFlags.LogoShown) &&
                    !NarrativeSlideshowController.IsPlaying && !DialogueController.IsDialogueActive && PlayerInputReader.CanReadGameplayInput,
                    "Automatic panorama/title did not finish.", 90d);
                RequireUnchangedProgress(pendingExit, GameSaveManager.Load(pendingExit.slotIndex));
                Require(Object.FindFirstObjectByType<GameSaveSession>().SaveNow(), "Save after panorama did not resume.");
                Debug.Log("C1 panorama passed: interrupted exit resume, unspoken description/four approved speakers, scene Jonah/camera, End rollback/retry, pending logo reload without dialogue, continue/skip/save-error retry, completed reload without replay, deferred grant notice, unchanged XP/HP/loot/quest, muted reduced-motion and automatic presentation. Diagnostic pre-exit fixture derives from the previously verified natural New Game route.");
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                GameSettingsStore.Save(original);
            }
        }

        private static void VerifyLogo(NarrativeSlideshowController slideshow)
        {
            Require(slideshow.ActiveSlideshow.SlideshowId == ChapterOnePanoramaContentBuilder.LogoSequenceId &&
                slideshow.View.overlayLogo.isActiveAndEnabled && slideshow.View.overlayHiddenGraphics.All(value => !value.enabled) &&
                !slideshow.View.bodyText.enabled && string.IsNullOrEmpty(slideshow.View.speakerNameText.text) &&
                !slideshow.View.speakerNameText.gameObject.activeSelf &&
                !DialogueController.IsDialogueActive, "Logo obscured world or mixed dialogue/chapter/slogan.");
            var prompt = Object.FindFirstObjectByType<InteractionPromptView>();
            var message = (Text)typeof(InteractionPromptView).GetField("messageText", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(prompt);
            Require(!message.isActiveAndEnabled || !message.text.Contains("Kaelo: +122 EXP"), "Reward notice covered the title.");
        }
        private static void RequireUnchangedProgress(GameSaveData before, GameSaveData after)
        {
            Require(after != null && after.sceneName == "Chapter01_Veins", "Panorama/logo changed destination.");
            Require(after.bronze == before.bronze, "Panorama/logo changed Bronze.");
            Require(JsonUtility.ToJson(after.party) == JsonUtility.ToJson(before.party), "Panorama/logo changed party: " +
                JsonUtility.ToJson(before.party) + " -> " + JsonUtility.ToJson(after.party));
            Require(after.customData.Where(value => value.key.StartsWith("world.environment.")).Select(value => value.key + "=" + value.value)
                    .OrderBy(value => value).SequenceEqual(before.customData.Where(value => value.key.StartsWith("world.environment."))
                        .Select(value => value.key + "=" + value.value).OrderBy(value => value)),
                "Panorama/logo changed environment: " + string.Join(",", before.customData.Where(value => value.key.StartsWith("world.environment.")).Select(value => value.key + "=" + value.value)) +
                " -> " + string.Join(",", after.customData.Where(value => value.key.StartsWith("world.environment.")).Select(value => value.key + "=" + value.value)));
            bool questsUnchanged = after.quests.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.quests.Select(value => JsonUtility.ToJson(value)));
            if (!questsUnchanged)
            {
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PanoramaProgressBefore.json")), JsonUtility.ToJson(before, true));
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PanoramaProgressAfter.json")), JsonUtility.ToJson(after, true));
            }
            Require(questsUnchanged, "Panorama/logo changed quests.");
            Require(after.inventory.Select(value => JsonUtility.ToJson(value)).SequenceEqual(before.inventory.Select(value => JsonUtility.ToJson(value))), "Panorama/logo changed inventory.");
        }
        private static IEnumerator Restore(GameSaveData snapshot)
        {
            var previous = Object.FindFirstObjectByType<GameSaveSession>();
            Require(GameSaveManager.Save(snapshot) && GameSaveSession.QueueRestoreForNextScene(snapshot), "Could not stage panorama restore.");
            LoadingScreen.LoadScene("Chapter01_Veins"); yield return null;
            yield return Wait(() => !LoadingScreen.IsLoading && GameSaveSession.IsGameplayReady &&
                Object.FindFirstObjectByType<GameSaveSession>() != previous, "Panorama restore timed out.", 25d);
        }
        public static IEnumerator Capture(string filename, int width = 1280, int height = 720, Action beforeRead = null,
            Action<Texture2D> afterRead = null)
        {
            var camera = Camera.main;
            var previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(value => value.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var previousCameras = canvases.Select(value => value.worldCamera).ToArray();
            var distances = canvases.Select(value => value.planeDistance).ToArray();
            var target = new RenderTexture(width, height, 24); target.Create();
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width / height;
                foreach (var canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                    canvas.planeDistance = camera.nearClipPlane + 0.1f;
                }
                yield return Delay(0.35f);
                beforeRead?.Invoke();
                if (afterRead != null) yield return Delay(.05f);
                foreach (var label in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                    .Where(value => value.isActiveAndEnabled && !value.canvasRenderer.cull && value.GetComponentInParent<Canvas>()?.worldCamera == camera))
                    Require(label.cachedTextGenerator.characterCountVisible >= label.text.TrimEnd().Length,
                        "Presentation text clipped at " + width + "x" + height + ": " + label.name +
                        ", parent=" + label.transform.parent.name + ", font=" + label.fontSize +
                        ", rect=" + label.rectTransform.rect + ", text=" + label.text);
                Canvas.ForceUpdateCanvases(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                Require(texture.GetPixels32().Select(value => ((int)value.r << 16) | ((int)value.g << 8) | value.b).Distinct().Take(40).Count() == 40,
                    "Panorama render is blank.");
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", filename)), texture.EncodeToPNG());
                afterRead?.Invoke(texture);
            }
            finally
            {
                camera.targetTexture = previousTarget; camera.aspect = previousAspect; RenderTexture.active = previousActive;
                for (int i = 0; i < canvases.Length; i++)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceOverlay; canvases[i].worldCamera = previousCameras[i];
                    canvases[i].planeDistance = distances[i];
                }
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture);
            }
        }
        private static IEnumerator Delay(float seconds)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
        }
        private static IEnumerator Wait(Func<bool> condition, string error, double seconds = 15d)
        {
            double deadline = EditorApplication.timeSinceStartup + seconds;
            while (!condition()) { Require(EditorApplication.timeSinceStartup < deadline, error); yield return null; }
        }
        private static void Submit(Button button, bool pointer)
        {
            Require(button != null && button.isActiveAndEnabled && button.interactable, "Presentation control is unavailable.");
            if (pointer) ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            else { EventSystem.current.SetSelectedGameObject(button.gameObject); ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); }
        }
        private static void Require(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
        private static IEnumerator Flatten(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    var current = stack.Peek();
                    if (!current.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if (current.Current is IEnumerator child) stack.Push(child); else yield return current.Current;
                }
            }
            finally { while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
        }
    }
}
