using System;
using System.Collections;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class NarrativeSlideshowController : MonoBehaviour
    {
        private const string PrefabResourcePath =
            "UI/NarrativeSlideshow";

        private static NarrativeSlideshowController instance;

        [SerializeField] private NarrativeSlideshowView sceneView;
        [SerializeField] private NarrativeMusicPlayer musicPlayer;
        [SerializeField, Min(0f)] private float fadeDuration = 0.28f;
        [SerializeField, Min(0f)] private float initialInputDelay = 0.18f;
        [SerializeField, Min(0f)] private float defaultAutoAdvanceDelay = 5f;
        [SerializeField, Min(0f)] private float blackHoldDuration = 0.15f;

        private NarrativeSlideshowDefinition activeSlideshow;
        private GameSaveSession saveSession;
        private Coroutine transitionRoutine;
        private Action completionCallback;
        private Func<bool> completionGuard;
        private bool completionPending;
        private int slideIndex;
        private int lastActionFrame = -1;
        private float slideStartedAt;
        private float inputAllowedAt;
        private float autoAdvanceDelayMultiplier = 1f;
        private bool inputArmed;
        private bool changingSlide;
        private bool buttonsWired;
        private bool autoAdvanceEnabled;

        public static bool IsPlaying =>
            instance != null && instance.activeSlideshow != null;
        public NarrativeSlideshowDefinition ActiveSlideshow =>
            activeSlideshow;
        public int SlideIndex => slideIndex;
        public NarrativeSlideshowView View => sceneView;
        public NarrativeMusicPlayer MusicPlayer => musicPlayer;
        public bool IsTransitioning => changingSlide;
        public bool IsAutoAdvanceEnabled => autoAdvanceEnabled;
        public bool HasCompletionError => completionPending;

        public static bool TryHandleBackInput()
        {
            if (!IsPlaying) return false;
            if (instance.inputArmed) instance.Skip();
            return true;
        }

        public void ConfigureMusicPlayer(NarrativeMusicPlayer player) => musicPlayer = player;

        public static void CancelForSceneLoad()
        {
            // The persistent view must not retain a completion callback into an unloaded story owner.
            if (instance != null && instance.activeSlideshow != null) instance.Close(false);
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static bool Play(
            NarrativeSlideshowDefinition slideshow,
            string configuredChapterTitle,
            Action onCompleted)
        {
            string validationError = slideshow == null
                ? "Slideshow is missing."
                : string.Empty;
            if (slideshow == null ||
                !slideshow.IsValid(out validationError))
            {
                Debug.LogError(
                    "Cannot play narrative slideshow: " +
                    validationError,
                    slideshow);
                return false;
            }

            NarrativeSlideshowController controller =
                EnsureInstance();
            return controller != null &&
                controller.Begin(
                    slideshow,
                    configuredChapterTitle,
                    onCompleted);
        }

        internal static bool PlayUntilCommitted(NarrativeSlideshowDefinition slideshow,
            string configuredChapterTitle, Func<bool> tryComplete)
        {
            if (!Play(slideshow, configuredChapterTitle, null)) return false;
            instance.completionGuard = tryComplete;
            return true;
        }

        private static NarrativeSlideshowController EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<
                NarrativeSlideshowController>(
                    FindObjectsInactive.Include);
            if (instance != null)
            {
                return instance;
            }

            GameObject prefab = Resources.Load<GameObject>(
                PrefabResourcePath);
            if (prefab == null ||
                prefab.GetComponent<
                    NarrativeSlideshowController>() == null)
            {
                Debug.LogError(
                    "Narrative slideshow prefab is missing from Resources/" +
                    PrefabResourcePath + ".");
                return null;
            }

            GameObject root = Instantiate(prefab);
            root.name = "Narrative Slideshow";
            instance = root.GetComponent<
                NarrativeSlideshowController>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            if (sceneView == null)
            {
                sceneView = GetComponentInChildren<
                    NarrativeSlideshowView>(true);
            }
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError(
                    "NarrativeSlideshowController requires a configured view.",
                    this);
                enabled = false;
                return;
            }

            WireButtons();
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged +=
                HandleLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -=
                HandleLocaleChanged;
            if (activeSlideshow != null)
            {
                Close(false);
            }
        }

        private void OnDestroy()
        {
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
            saveSession?.ResumeSaving(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (activeSlideshow == null)
            {
                return;
            }

            RefreshButtonInteractivity();
            if (LoadingScreen.IsLoading)
            {
                slideStartedAt = Time.unscaledTime;
                inputAllowedAt = Time.unscaledTime + initialInputDelay;
                inputArmed = false;
                return;
            }
            if (changingSlide)
            {
                return;
            }

            if (activeSlideshow.TimedBlackout && !completionPending)
            {
                if (Time.unscaledTime - slideStartedAt >= CurrentSlide.MinimumDuration) AdvanceAutomatically();
                return;
            }

            if (!inputArmed)
            {
                inputArmed = Time.unscaledTime >= inputAllowedAt &&
                    !AnyNonPointerButtonIsPressed();
            }

            NarrativeSlide slide = CurrentSlide;
            float autoAdvanceDelay = slide != null &&
                slide.AutoAdvanceDelay > 0f
                    ? slide.AutoAdvanceDelay
                    : defaultAutoAdvanceDelay;
            if (autoAdvanceEnabled && slide != null &&
                autoAdvanceDelay > 0f &&
                Time.unscaledTime - slideStartedAt >=
                    Mathf.Max(
                        slide.MinimumDuration,
                        autoAdvanceDelay *
                        autoAdvanceDelayMultiplier))
            {
                Advance();
                return;
            }

            if (inputArmed && UIInputHints.CancelPressedThisFrame)
            {
                UIInputHints.ConsumeBackInput();
                Skip();
                return;
            }
            if (inputArmed && TryHandleSelectedButtonSubmit())
            {
                return;
            }

            if (inputArmed &&
                AnyNonPointerButtonWasPressedThisFrame())
            {
                Advance();
            }
        }

        public void Configure(
            NarrativeSlideshowView configuredView,
            float configuredFadeDuration = 0.28f,
            float configuredInitialInputDelay = 0.18f,
            float configuredDefaultAutoAdvanceDelay = 5f)
        {
            sceneView = configuredView;
            fadeDuration = Mathf.Max(0f, configuredFadeDuration);
            initialInputDelay = Mathf.Max(
                0f,
                configuredInitialInputDelay);
            defaultAutoAdvanceDelay = Mathf.Max(
                0f,
                configuredDefaultAutoAdvanceDelay);
        }

        public void Advance()
        {
            TryAdvance(true);
        }

        public void AdvanceAutomatically() => TryAdvance(false);

        private void TryAdvance(bool playSound)
        {
            if (activeSlideshow == null || changingSlide || LoadingScreen.IsLoading ||
                lastActionFrame == Time.frameCount)
            {
                return;
            }

            if (completionPending)
            {
                lastActionFrame = Time.frameCount;
                Finish();
                return;
            }

            NarrativeSlide slide = CurrentSlide;
            if (slide != null &&
                Time.unscaledTime - slideStartedAt <
                    slide.MinimumDuration)
            {
                return;
            }

            lastActionFrame = Time.frameCount;
            if (playSound) UIAudioService.Play(UISound.Submit);
            if (slideIndex + 1 >= activeSlideshow.Slides.Count)
            {
                Finish();
                return;
            }

            StartTransition(ChangeSlideRoutine(slideIndex + 1));
        }

        public void Skip()
        {
            if (activeSlideshow == null ||
                LoadingScreen.IsLoading ||
                !activeSlideshow.Skippable ||
                changingSlide ||
                lastActionFrame == Time.frameCount)
            {
                return;
            }

            lastActionFrame = Time.frameCount;
            UIAudioService.Play(UISound.Back);
            Finish();
        }

        private bool Begin(
            NarrativeSlideshowDefinition slideshow,
            string configuredChapterTitle,
            Action onCompleted)
        {
            if (!enabled || activeSlideshow != null ||
                LoadingScreen.BlocksScenePresentation)
            {
                return false;
            }
            if (slideshow.WorldOverlay && sceneView.overlayLogo == null)
            {
                Debug.LogError("World overlay requires a configured logo image.", this);
                return false;
            }
            if (slideshow.MusicLoop != null && musicPlayer == null)
            {
                Debug.LogError("Slideshow music requires a configured NarrativeMusicPlayer.", this);
                return false;
            }
            if ((slideshow.FadeThroughBlack || slideshow.TimedBlackout) && (slideshow.WorldOverlay || !sceneView.HasBlackBackdrop))
            {
                Debug.LogError("Black transitions require a full-screen slideshow backdrop.", this);
                return false;
            }

            activeSlideshow = slideshow;
            completionCallback = onCompleted;
            completionGuard = null;
            completionPending = false;
            autoAdvanceEnabled =
                GameSettingsStore.AutoAdvanceNarrativeSequences;
            autoAdvanceDelayMultiplier =
                GameSettingsStore.AutoAdvanceDelayMultiplier;
            slideIndex = 0;
            inputAllowedAt = Time.unscaledTime + initialInputDelay;
            inputArmed = false;
            lastActionFrame = Time.frameCount;
            saveSession = FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            saveSession?.SuspendSaving(this);
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);

            musicPlayer?.Play(slideshow.MusicIntro, slideshow.MusicLoop,
                GameSettingsStore.ReduceMotion ? 0f : fadeDuration);

            sceneView.SetVisibleImmediate(true);
            sceneView.SetWorldOverlay(slideshow.WorldOverlay);
            sceneView.SetWorldDialogue(slideshow.DialogueOverWorld);
            sceneView.rootGroup.alpha = slideshow.FadeThroughBlack ? 1f : 0f;
            sceneView.slideGroup.alpha = slideshow.FadeThroughBlack ? 0f : 1f;
            sceneView.skipButton.gameObject.SetActive(
                slideshow.Skippable && !slideshow.FadeThroughBlack);
            sceneView.continueButton.gameObject.SetActive(!slideshow.FadeThroughBlack);
            RefreshLocalizedContent();
            RenderCurrentSlide();
            if (slideshow.TimedBlackout)
            {
                sceneView.SetTimedBlackout(true);
                sceneView.continueButton.gameObject.SetActive(false);
                sceneView.skipButton.gameObject.SetActive(false);
            }
            Select(sceneView.continueButton.gameObject);
            StartTransition(FadeInRoutine());
            RefreshButtonInteractivity();
            return true;
        }

        private void Finish()
        {
            // Release only this presentation's blocker while its synchronous completion commits.
            saveSession?.ResumeSaving(this);
            bool accepted = true;
            try { accepted = completionGuard?.Invoke() ?? true; }
            catch (Exception exception)
            {
                Debug.LogWarning("Narrative completion failed: " + exception.Message, this);
                accepted = false;
            }
            if (!accepted)
            {
                saveSession?.SuspendSaving(this);
                completionPending = true;
                autoAdvanceEnabled = false;
                RenderCompletionFailure();
                UIAudioService.Play(UISound.Error);
                Select(sceneView.continueButton.gameObject);
                return;
            }
            completionPending = false;
            saveSession?.SuspendSaving(this);
            if (activeSlideshow.TimedBlackout)
            {
                sceneView.SetTimedBlackout(true);
                sceneView.continueButton.gameObject.SetActive(false);
                sceneView.skipButton.gameObject.SetActive(false);
            }
            StartTransition(FinishRoutine());
        }

        private IEnumerator FinishRoutine()
        {
            changingSlide = true;
            float musicFade = GameSettingsStore.ReduceMotion ? 0f : fadeDuration;
            if (activeSlideshow.FadeThroughBlack)
                musicFade = musicFade * 2f + blackHoldDuration;
            musicPlayer?.Stop(musicFade);
            if (activeSlideshow.FadeThroughBlack)
            {
                sceneView.continueButton.gameObject.SetActive(false);
                sceneView.skipButton.gameObject.SetActive(false);
                sceneView.SetClosingBlack(true);
                yield return FadeCanvasRoutine(sceneView.slideGroup, sceneView.slideGroup.alpha, 0f);
                if (blackHoldDuration > 0f) yield return new WaitForSecondsRealtime(blackHoldDuration);
            }
            yield return FadeCanvasRoutine(
                sceneView.rootGroup,
                sceneView.rootGroup.alpha,
                0f);
            transitionRoutine = null;
            Close(true);
        }

        private IEnumerator FadeInRoutine()
        {
            if (activeSlideshow.FadeThroughBlack)
            {
                sceneView.SetClosingBlack(true);
                yield return FadeCanvasRoutine(sceneView.slideGroup, 0f, 1f);
                sceneView.SetClosingBlack(false);
                sceneView.continueButton.gameObject.SetActive(true);
                sceneView.skipButton.gameObject.SetActive(activeSlideshow.Skippable);
            }
            else yield return FadeCanvasRoutine(sceneView.rootGroup, 0f, 1f);
            changingSlide = false;
            transitionRoutine = null;
            RefreshButtonInteractivity();
            if (activeSlideshow.FadeThroughBlack) Select(sceneView.continueButton.gameObject);
        }

        private IEnumerator ChangeSlideRoutine(int nextIndex)
        {
            changingSlide = true;
            yield return FadeCanvasRoutine(
                sceneView.slideGroup,
                sceneView.slideGroup.alpha,
                0f);
            slideIndex = nextIndex;
            RenderCurrentSlide();
            yield return FadeCanvasRoutine(
                sceneView.slideGroup,
                0f,
                1f);
            changingSlide = false;
            transitionRoutine = null;
            RefreshButtonInteractivity();
            Select(sceneView.continueButton.gameObject);
        }

        private IEnumerator FadeCanvasRoutine(
            CanvasGroup group,
            float from,
            float to)
        {
            float duration = GameSettingsStore.ReduceMotion
                ? 0f
                : Mathf.Max(0f, fadeDuration);
            if (duration <= 0f)
            {
                group.alpha = to;
            }
            else
            {
                float elapsed = 0f;
                group.alpha = from;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Lerp(
                        from,
                        to,
                        Mathf.Clamp01(elapsed / duration));
                    yield return null;
                }
                group.alpha = to;
            }

        }

        private void Close(bool invokeCompletion)
        {
            musicPlayer?.StopImmediate();
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
                transitionRoutine = null;
            }

            Action callback = invokeCompletion
                ? completionCallback
                : null;
            activeSlideshow = null;
            completionCallback = null;
            completionGuard = null;
            completionPending = false;
            autoAdvanceEnabled = false;
            changingSlide = false;
            RefreshButtonInteractivity();
            sceneView?.SetVisibleImmediate(false);
            sceneView?.SetWorldOverlay(false);
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
            saveSession?.ResumeSaving(this);
            saveSession = null;
            callback?.Invoke();
        }

        private NarrativeSlide CurrentSlide =>
            activeSlideshow != null &&
            slideIndex >= 0 &&
            slideIndex < activeSlideshow.Slides.Count
                ? activeSlideshow.Slides[slideIndex]
                : null;

        private void RenderCurrentSlide(bool resetTiming = true)
        {
            NarrativeSlide slide = CurrentSlide;
            if (slide == null)
            {
                return;
            }

            sceneView.backgroundImage.sprite = slide.Image;
            sceneView.backgroundImage.enabled = slide.Image != null && !activeSlideshow.DialogueOverWorld;
            sceneView.SetContent(slide.SpeakerName?.Resolve(), slide.Body?.Resolve(), slide.InnerThought);
            if (activeSlideshow.WorldOverlay)
            {
                sceneView.SetWorldOverlay(true, slide.Image);
                sceneView.backgroundImage.enabled = false;
                sceneView.SetContent(string.Empty, string.Empty);
            }
            sceneView.continueLabel.text = ">";
            if (resetTiming)
            {
                slideStartedAt = Time.unscaledTime;
                inputAllowedAt = Time.unscaledTime +
                    initialInputDelay;
                inputArmed = false;
            }
            RefreshButtonInteractivity();
        }

        private void RefreshLocalizedContent()
        {
            if (sceneView == null)
            {
                return;
            }
            sceneView.skipLabel.text = StoryLocalization.Get(
                "slideshow.skip",
                "Skip",
                "Salta");
            if (completionPending) RenderCompletionFailure();
            else RenderCurrentSlide(false);
        }

        private void RenderCompletionFailure()
        {
            if (activeSlideshow?.TimedBlackout == true)
            {
                sceneView.SetTimedBlackout(false);
                sceneView.continueButton.gameObject.SetActive(true);
            }
            if (activeSlideshow?.WorldOverlay == true)
                sceneView.SetWorldOverlay(true, CurrentSlide?.Image, true);
            sceneView.SetContent(string.Empty, StoryLocalization.Get("slideshow.save_failed",
                "The story could not be saved. Retry to continue.",
                "Impossibile salvare la storia. Riprova per continuare."));
            sceneView.continueLabel.text = ">";
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (activeSlideshow != null)
            {
                RefreshLocalizedContent();
            }
        }

        private void WireButtons()
        {
            if (buttonsWired || sceneView == null)
            {
                return;
            }
            buttonsWired = true;
            sceneView.continueButton.onClick.AddListener(Advance);
            sceneView.skipButton.onClick.AddListener(Skip);
        }

        private void StartTransition(IEnumerator routine)
        {
            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }
            changingSlide = true;
            RefreshButtonInteractivity();
            transitionRoutine = StartCoroutine(routine);
        }

        private void RefreshButtonInteractivity()
        {
            if (sceneView == null)
            {
                return;
            }

            NarrativeSlide slide = CurrentSlide;
            bool canInteract = activeSlideshow != null &&
                !changingSlide && !LoadingScreen.IsLoading;
            if (sceneView.continueButton != null)
            {
                sceneView.continueButton.interactable =
                    canInteract &&
                    slide != null &&
                    Time.unscaledTime - slideStartedAt >=
                    slide.MinimumDuration;
            }
            if (sceneView.skipButton != null)
            {
                sceneView.skipButton.interactable =
                    canInteract && activeSlideshow.Skippable;
            }
        }

        private static void Select(GameObject target)
        {
            if (target != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }

        private bool TryHandleSelectedButtonSubmit()
        {
            EventSystem eventSystem = EventSystem.current;
            InputSystemUIInputModule inputModule =
                eventSystem?.currentInputModule as
                    InputSystemUIInputModule;
            InputAction submitAction = inputModule?.submit?.action;
            if (submitAction == null ||
                !submitAction.WasPressedThisFrame())
            {
                return false;
            }

            GameObject selected =
                eventSystem.currentSelectedGameObject;
            if (selected == sceneView.skipButton.gameObject)
            {
                Skip();
                return true;
            }
            if (selected == sceneView.continueButton.gameObject)
            {
                Advance();
                return true;
            }
            return false;
        }

        private static bool AnyNonPointerButtonWasPressedThisFrame()
        {
            for (int deviceIndex = 0;
                 deviceIndex < InputSystem.devices.Count;
                deviceIndex++)
            {
                InputDevice device = InputSystem.devices[deviceIndex];
                if (device is Pointer)
                {
                    continue;
                }
                for (int controlIndex = 0;
                     controlIndex < device.allControls.Count;
                     controlIndex++)
                {
                    if (device.allControls[controlIndex] is
                            ButtonControl button &&
                        !button.noisy &&
                        !button.synthetic &&
                        button.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool AnyNonPointerButtonIsPressed()
        {
            for (int deviceIndex = 0;
                 deviceIndex < InputSystem.devices.Count;
                deviceIndex++)
            {
                InputDevice device = InputSystem.devices[deviceIndex];
                if (device is Pointer)
                {
                    continue;
                }
                for (int controlIndex = 0;
                     controlIndex < device.allControls.Count;
                     controlIndex++)
                {
                    if (device.allControls[controlIndex] is
                            ButtonControl button &&
                        !button.noisy &&
                        !button.synthetic &&
                        button.isPressed)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
