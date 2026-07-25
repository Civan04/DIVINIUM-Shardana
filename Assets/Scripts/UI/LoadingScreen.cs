using System.Collections;
using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.UI
{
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
        [SerializeField] private LoadingScreenView sceneView;

        private Coroutine loadingRoutine;
        private int tipIndex;
        private float displayedProgress;
        private float nextTipTime;
        private float lastInputTipTime;
        private bool IsItalian => PlayerPrefs.GetString(LanguagePreferenceKey, string.Empty) == ItalianCode;

        public static bool IsLoading => instance != null && instance.loadingRoutine != null;

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("Loading screen received an empty scene name.");
                return;
            }

            LoadingScreen loadingScreen = EnsureInstance();
            if (loadingScreen != null)
            {
                loadingScreen.BeginLoad(sceneName);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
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

            HideImmediate();
        }

        private void OnDestroy()
        {
            CursorStateCoordinator.Release(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void BeginLoad(string sceneName)
        {
            if (loadingRoutine != null)
            {
                return;
            }

            loadingRoutine = StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            GameplayTimeCoordinator.ResetForSceneLoad(1f);
            Show();

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                Debug.LogWarning("Could not start async scene load for '" + sceneName + "'.");
                HideImmediate();
                loadingRoutine = null;
                yield break;
            }

            operation.allowSceneActivation = false;
            float startedAt = Time.unscaledTime;

            while (!operation.isDone)
            {
                float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);
                displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, progressFillSpeed * Time.unscaledDeltaTime);
                UpdateProgress(displayedProgress);

                if (ShouldAdvanceTip())
                {
                    ShowNextTip();
                }

                bool canActivate = operation.progress >= 0.9f
                    && displayedProgress >= 0.99f
                    && Time.unscaledTime - startedAt >= minimumDisplayTime;

                if (canActivate)
                {
                    UpdateProgress(1f);
                    operation.allowSceneActivation = true;
                }

                yield return null;
            }

            UpdateProgress(1f);
            yield return null;
            HideImmediate();
            loadingRoutine = null;
        }

        private void Show()
        {
            CursorStateCoordinator.RequestHidden(this);
            displayedProgress = 0f;
            tipIndex = Random.Range(0, TipsEnglish.Length);
            nextTipTime = Time.unscaledTime + tipInterval;
            lastInputTipTime = -1f;
            sceneView.SetVisibleImmediate(true);
            sceneView.TitleText.text = IsItalian ? "Caricamento" : "Loading";
            ShowCurrentTip();
            UpdateProgress(0f);
        }

        private void HideImmediate()
        {
            CursorStateCoordinator.Release(this);
            if (sceneView != null && sceneView.HasCoreReferences)
            {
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

    }
}
