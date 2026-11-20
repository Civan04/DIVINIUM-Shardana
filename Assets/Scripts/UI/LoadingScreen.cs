using System.Collections;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.UI
{
    public enum LoadingTransitionStyle
    {
        Standard,
        NewGame,
        Cinematic
    }

    public enum LoadingScreenPhase { Hidden, FadingOut, Loading, WaitingForWorld, FadingIn }

    public sealed class LoadingScreen : MonoBehaviour
    {
        private const string PrefabResourcePath = "UI/LoadingScreen";
        private const string LanguagePreferenceKey = "divinium.language";
        private const string ItalianCode = "it";

        private static readonly string[] TipsEnglish =
        {
            "Explore carefully: useful resources can hide away from the main path.",
            "Save before important choices so you can safely test different routes.",
            "Some settings are applied per page: confirm them before going back.",
            "Keep an eye on quest progress to understand what changed in the world.",
            "Controller and keyboard bindings can be adjusted from the settings menu."
        };

        private static readonly string[] TipsItalian =
        {
            "Esplora con attenzione: risorse utili possono nascondersi fuori dal percorso principale.",
            "Salva prima delle scelte importanti per provare percorsi diversi in sicurezza.",
            "Alcune impostazioni vengono applicate per pagina: confermale prima di tornare indietro.",
            "Tieni d'occhio il progresso delle quest per capire cosa cambia nel mondo.",
            "I binding di controller e tastiera possono essere regolati dal menu impostazioni."
        };

        private static LoadingScreen instance;

        [SerializeField] private float minimumDisplayTime = 1.2f;
        [SerializeField] private float progressFillSpeed = 0.75f;
        [SerializeField] private float tipInterval = 5f;
        [SerializeField, Min(0f)] private float sceneFadeDuration = 0.3f;
        [SerializeField, Min(0f)] private float cinematicFadeOutDuration = 0.8f;
        [SerializeField, Min(0f)] private float cinematicBlackHoldDuration = 2f;
        [SerializeField, Min(0f)] private float cinematicFadeInDuration = 1.2f;
        [SerializeField, Min(1f)] private float worldReadyTimeout = 20f;
        [SerializeField, Min(0f)] private float spiralDegreesPerSecond = 52f;
        [SerializeField, Min(0f)] private float newGamePreludeDuration = 0.85f;
        [SerializeField, Min(1f)] private float newGameCenterScale = 1.9f;
        [SerializeField] private LoadingScreenView sceneView;

        private Coroutine loadingRoutine;
        private int tipIndex;
        private float displayedProgress;
        private float nextTipTime;
        private float lastInputTipTime;
        private Vector2 spiralRestingPosition;
        private Vector3 spiralRestingScale = Vector3.one;
        private Quaternion spiralRestingRotation = Quaternion.identity;
        private Color spiralRestingColor = Color.white;
        private bool reduceMotion;
        private LoadingTransitionStyle activeTransitionStyle;
        private GameSaveSession departingSession;
        public LoadingScreenPhase Phase { get; private set; }
        public static LoadingScreen Instance => instance;
        public static string LastLoadError { get; private set; }
        private bool IsItalian => PlayerPrefs.GetString(LanguagePreferenceKey, string.Empty) == ItalianCode;

        public static bool IsLoading => instance != null && instance.Phase != LoadingScreenPhase.Hidden;
        // Startup presentations may prepare behind the final black frame, but cannot accept input yet.
        public static bool BlocksScenePresentation => IsLoading && instance.Phase != LoadingScreenPhase.FadingIn;
        public LoadingTransitionStyle ActiveTransitionStyle =>
            activeTransitionStyle;

        public static void LoadScene(string sceneName)
        {
            LoadScene(sceneName, LoadingTransitionStyle.Standard);
        }

        public static void LoadScene(
            string sceneName,
            LoadingTransitionStyle transitionStyle)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("Loading screen received an empty scene name.");
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                LastLoadError = "Scene is not available in the build: " + sceneName;
                Debug.LogWarning(LastLoadError);
                return;
            }

            LoadingScreen loadingScreen = EnsureInstance();
            if (loadingScreen != null)
            {
                loadingScreen.BeginLoad(sceneName, transitionStyle);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
            LastLoadError = null;
        }

        private static LoadingScreen EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<LoadingScreen>(FindObjectsInactive.Include);
            if (instance != null)
            {
                return instance;
            }

            GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab == null || prefab.GetComponent<LoadingScreen>() == null)
            {
                Debug.LogError("LoadingScreen prefab is missing from Resources/" + PrefabResourcePath + ".");
                return null;
            }

            GameObject root = Instantiate(prefab);
            root.name = "Loading Screen";
            instance = root.GetComponent<LoadingScreen>();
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
                sceneView = GetComponentInChildren<LoadingScreenView>(true);
            }

            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError("LoadingScreen requires a configured LoadingScreenView prefab.");
                enabled = false;
                return;
            }

            CaptureSpiralDefaults();
            HideImmediate();
        }

        private void OnDestroy()
        {
            ReleaseTransition();
            CursorStateCoordinator.Release(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void BeginLoad(
            string sceneName,
            LoadingTransitionStyle transitionStyle)
        {
            if (IsLoading || !enabled || sceneView == null || !sceneView.HasCoreReferences)
            {
                return;
            }

            LastLoadError = null;
            Phase = LoadingScreenPhase.FadingOut;
            loadingRoutine = StartCoroutine(
                LoadSceneRoutine(sceneName, transitionStyle));
        }

        private IEnumerator LoadSceneRoutine(
            string sceneName,
            LoadingTransitionStyle transitionStyle)
        {
            departingSession = FindFirstObjectByType<GameSaveSession>();
            string departingSceneName = SceneManager.GetActiveScene().name;
            departingSession?.SuspendSaving(this);
            GameplayTimeCoordinator.Pause(this);
            Show(transitionStyle);
            sceneView.CanvasGroup.alpha = 0f;
            SetLoadingContentVisible(false);
            yield return FadeTo(1f);
            // Never unload the source until an opaque frame has been presented.
            yield return null;
            DiviniumShardana.Story.NarrativeSlideshowController.CancelForSceneLoad();
            GameplayTimeCoordinator.ResetForSceneLoad(1f);
            GameplayTimeCoordinator.Pause(this);
            Phase = LoadingScreenPhase.Loading;
            PrepareSpiralPresentation(transitionStyle);
            if (transitionStyle == LoadingTransitionStyle.Cinematic) SetLoadingContentVisible(false);

            if (transitionStyle == LoadingTransitionStyle.NewGame)
            {
                yield return PlayNewGamePrelude();
            }

            AsyncOperation operation = TryStartLoad(sceneName);
            if (operation == null)
            {
                yield return FadeTo(0f);
                ReleaseTransition();
                HideImmediate();
                Phase = LoadingScreenPhase.Hidden;
                loadingRoutine = null;
                yield break;
            }

            float audioHold = transitionStyle == LoadingTransitionStyle.Cinematic
                ? GetComponent<DiviniumShardana.Audio.CinematicTransitionAudio>()?.PlayCoveredTransition(departingSceneName, sceneName) ?? 0 : 0;
            operation.allowSceneActivation = false;
            float startedAt = Time.unscaledTime;

            while (!operation.isDone)
            {
                if (transitionStyle != LoadingTransitionStyle.Cinematic) UpdateSpiralMotion();
                float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);
                displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, progressFillSpeed * Time.unscaledDeltaTime);
                UpdateProgress(displayedProgress);

                if (transitionStyle != LoadingTransitionStyle.Cinematic && ShouldAdvanceTip())
                {
                    ShowNextTip();
                }

                bool canActivate = operation.progress >= 0.9f
                    && displayedProgress >= 0.99f
                    && Time.unscaledTime - startedAt >= (transitionStyle == LoadingTransitionStyle.Cinematic
                        ? Mathf.Max(cinematicBlackHoldDuration, audioHold) : minimumDisplayTime);

                if (canActivate)
                {
                    UpdateProgress(1f);
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }

            UpdateProgress(1f);
            Phase = LoadingScreenPhase.WaitingForWorld;
            float waitStartedAt = Time.unscaledTime;
            yield return null;
            while (!GameSaveSession.IsGameplayReady && !HasRestoreFailure() &&
                Time.unscaledTime - waitStartedAt < worldReadyTimeout)
                yield return null;

            if (!GameSaveSession.IsGameplayReady)
            {
                LastLoadError = "The loaded world could not be restored: " + sceneName;
                Debug.LogError(LastLoadError);
                // Do not expose a partially restored world or leave a permanent black screen.
                GameSaveSession.QueueRestoreForNextScene(null);
                DiviniumShardana.Story.StorySceneTransitionService.ConsumePendingArrival();
                Phase = LoadingScreenPhase.Loading;
                AsyncOperation recovery = Application.CanStreamedLevelBeLoaded("MainMenu") ? TryStartLoad("MainMenu") : null;
                if (recovery != null)
                    while (!recovery.isDone) yield return null;
                yield return null;
            }

            SetLoadingContentVisible(false);
            Phase = LoadingScreenPhase.FadingIn;
            // Let arrival/camera LateUpdate and authored startup presentations settle under black.
            float presentationStartedAt = Time.unscaledTime;
            foreach (var starter in FindObjectsByType<DiviniumShardana.Story.StorySequenceAutoStarter>(FindObjectsSortMode.None))
                while (starter != null && starter.IsStartupPending && Time.unscaledTime - presentationStartedAt < worldReadyTimeout)
                    yield return null;
            foreach (var starter in FindObjectsByType<DiviniumShardana.World.WorldDialogueTrigger>(FindObjectsSortMode.None))
                while (starter != null && starter.IsStartupPending && Time.unscaledTime - presentationStartedAt < worldReadyTimeout)
                    yield return null;
            yield return null;
            yield return null;
            yield return FadeTo(0f);
            ReleaseTransition();
            HideImmediate();
            Phase = LoadingScreenPhase.Hidden;
            loadingRoutine = null;
        }

        private AsyncOperation TryStartLoad(string sceneName)
        {
            try { return SceneManager.LoadSceneAsync(sceneName); }
            catch (System.Exception error)
            {
                LastLoadError = "Could not load '" + sceneName + "': " + error.Message;
                Debug.LogError(LastLoadError);
                return null;
            }
        }

        private static bool HasRestoreFailure()
        {
            foreach (var session in FindObjectsByType<GameSaveSession>(FindObjectsSortMode.None))
                if (session.InitializationState == GameSaveInitializationState.Failed) return true;
            return false;
        }

        private void ReleaseTransition()
        {
            departingSession?.ResumeSaving(this);
            departingSession = null;
            GameplayTimeCoordinator.Resume(this);
        }

        private void SetLoadingContentVisible(bool visible)
        {
            sceneView.ContentGroup.alpha = visible ? 1f : 0f;
            sceneView.SpiralGroup.alpha = visible ? 1f : 0f;
        }

        private IEnumerator FadeTo(float alpha)
        {
            float from = sceneView.CanvasGroup.alpha;
            float duration = reduceMotion ? 0f : activeTransitionStyle == LoadingTransitionStyle.Cinematic
                ? (alpha > from ? cinematicFadeOutDuration : cinematicFadeInDuration) : sceneFadeDuration;
            for (float elapsed = 0f; elapsed < duration;)
            {
                elapsed += Time.unscaledDeltaTime;
                sceneView.CanvasGroup.alpha = Mathf.Lerp(from, alpha, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            sceneView.CanvasGroup.alpha = alpha;
        }

        private void Show(LoadingTransitionStyle transitionStyle)
        {
            CursorStateCoordinator.RequestHidden(this);
            activeTransitionStyle = transitionStyle;
            reduceMotion = GameSettingsStore.ReduceMotion;
            displayedProgress = 0f;
            tipIndex = Random.Range(0, TipsEnglish.Length);
            nextTipTime = Time.unscaledTime + tipInterval;
            lastInputTipTime = -1f;
            sceneView.SetVisibleImmediate(true);
            sceneView.TitleText.text = IsItalian ? "Caricamento" : "Loading";
            PrepareSpiralPresentation(transitionStyle);
            ShowCurrentTip();
            UpdateProgress(0f);
        }

        private void HideImmediate()
        {
            CursorStateCoordinator.Release(this);
            if (sceneView != null && sceneView.HasCoreReferences)
            {
                RestoreRestingPresentation();
                sceneView.SetVisibleImmediate(false);
            }
        }

        private void UpdateProgress(float progress)
        {
            float normalizedProgress = Mathf.Clamp01(progress);
            if (sceneView != null && sceneView.ProgressFill != null)
            {
                sceneView.ProgressFill.anchorMax = new Vector2(normalizedProgress, 1f);
            }

            if (sceneView != null && sceneView.ProgressText != null)
            {
                sceneView.ProgressText.text = Mathf.RoundToInt(normalizedProgress * 100f) + "%";
            }
        }

        private bool ShouldAdvanceTip()
        {
            if (Time.unscaledTime >= nextTipTime)
            {
                return true;
            }

            if (AnyButtonWasPressed() && Time.unscaledTime - lastInputTipTime > 0.2f)
            {
                lastInputTipTime = Time.unscaledTime;
                return true;
            }

            return false;
        }

        private bool AnyButtonWasPressed()
        {
            for (int i = 0; i < InputSystem.devices.Count; i++)
            {
                InputDevice device = InputSystem.devices[i];
                for (int j = 0; j < device.allControls.Count; j++)
                {
                    if (device.allControls[j] is ButtonControl button && !button.noisy && !button.synthetic && button.wasPressedThisFrame)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void ShowNextTip()
        {
            tipIndex = (tipIndex + 1) % TipsEnglish.Length;
            nextTipTime = Time.unscaledTime + tipInterval;
            ShowCurrentTip();
        }

        private void ShowCurrentTip()
        {
            string prefix = IsItalian ? "Suggerimento: " : "Tip: ";
            string[] tips = IsItalian ? TipsItalian : TipsEnglish;
            sceneView.TipText.text = prefix + tips[Mathf.Clamp(tipIndex, 0, tips.Length - 1)];
        }

        private void CaptureSpiralDefaults()
        {
            RectTransform spiral = sceneView.SpiralTransform;
            spiralRestingPosition = spiral.anchoredPosition;
            spiralRestingScale = spiral.localScale;
            spiralRestingRotation = spiral.localRotation;
            spiralRestingColor = sceneView.SpiralImage.color;
        }

        private void PrepareSpiralPresentation(
            LoadingTransitionStyle transitionStyle)
        {
            RestoreRestingPresentation();
            if (GameSettingsStore.HighContrast)
            {
                sceneView.SpiralImage.color = Color.yellow;
            }

            if (transitionStyle != LoadingTransitionStyle.NewGame ||
                reduceMotion || newGamePreludeDuration <= 0f)
            {
                return;
            }

            sceneView.ContentGroup.alpha = 0f;
            sceneView.SpiralGroup.alpha = 0f;
            sceneView.SpiralTransform.anchoredPosition = Vector2.zero;
            sceneView.SpiralTransform.localScale =
                spiralRestingScale * newGameCenterScale;
        }

        private IEnumerator PlayNewGamePrelude()
        {
            if (reduceMotion || newGamePreludeDuration <= 0f)
            {
                PrepareSpiralPresentation(
                    LoadingTransitionStyle.Standard);
                yield break;
            }

            float elapsed = 0f;
            float maximumStep = Mathf.Max(
                0.01f,
                newGamePreludeDuration / 3f);
            while (elapsed < newGamePreludeDuration)
            {
                elapsed += Mathf.Min(
                    Time.unscaledDeltaTime,
                    maximumStep);
                float progress = Mathf.Clamp01(
                    elapsed / newGamePreludeDuration);
                float reveal = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(progress / 0.38f));
                float settle = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.42f, 1f, progress));

                sceneView.SpiralGroup.alpha = reveal;
                sceneView.ContentGroup.alpha = settle;
                sceneView.SpiralTransform.anchoredPosition = Vector2.Lerp(
                    Vector2.zero,
                    spiralRestingPosition,
                    settle);
                sceneView.SpiralTransform.localScale = Vector3.Lerp(
                    spiralRestingScale * newGameCenterScale,
                    spiralRestingScale,
                    settle);
                UpdateSpiralMotion();
                yield return null;
            }

            sceneView.SpiralGroup.alpha = 1f;
            sceneView.ContentGroup.alpha = 1f;
            sceneView.SpiralTransform.anchoredPosition =
                spiralRestingPosition;
            sceneView.SpiralTransform.localScale = spiralRestingScale;
        }

        private void UpdateSpiralMotion()
        {
            if (reduceMotion || sceneView == null ||
                sceneView.SpiralTransform == null)
            {
                return;
            }

            sceneView.SpiralTransform.Rotate(
                0f,
                0f,
                -spiralDegreesPerSecond * Time.unscaledDeltaTime);
        }

        private void RestoreRestingPresentation()
        {
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                return;
            }

            sceneView.ContentGroup.alpha = 1f;
            sceneView.SpiralGroup.alpha = 1f;
            sceneView.SpiralTransform.anchoredPosition =
                spiralRestingPosition;
            sceneView.SpiralTransform.localScale = spiralRestingScale;
            sceneView.SpiralTransform.localRotation = spiralRestingRotation;
            sceneView.SpiralImage.color = spiralRestingColor;
        }

    }
}
