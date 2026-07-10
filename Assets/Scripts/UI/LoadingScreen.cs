using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    public sealed class LoadingScreen : MonoBehaviour
    {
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

        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private Text titleText;
        private Text progressText;
        private Text tipText;
        private RectTransform progressFill;
        private Coroutine loadingRoutine;
        private int tipIndex;
        private float displayedProgress;
        private float nextTipTime;
        private float lastInputTipTime;
        private bool interfaceBuilt;

        private bool IsItalian => PlayerPrefs.GetString(LanguagePreferenceKey, string.Empty) == ItalianCode;

        public static bool IsLoading => instance != null && instance.loadingRoutine != null;

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogWarning("Loading screen received an empty scene name.");
                return;
            }

            EnsureInstance().BeginLoad(sceneName);
        }

        private static LoadingScreen EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject root = new GameObject("Loading Screen", typeof(RectTransform));
            instance = root.AddComponent<LoadingScreen>();
            DontDestroyOnLoad(root);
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
            if (canvas == null)
            {
                BuildInterface();
                HideImmediate();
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
            Time.timeScale = 1f;
            Show(sceneName);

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

        private void BuildInterface()
        {
            if (interfaceBuilt)
            {
                return;
            }

            interfaceBuilt = true;
            gameObject.layer = 0;

            canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (transform is RectTransform rootRect)
            {
                StretchToParent(rootRect);
            }

            RectTransform background = CreatePanel("Background", transform, MenuVisualStyle.BackgroundColor);
            StretchToParent(background);

            RectTransform panel = CreatePanel("Loading Frame", transform, MenuVisualStyle.PanelColor);
            SetAnchoredRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(980f, 390f), Vector2.zero);

            RectTransform leftAccent = CreatePanel("Shardana Accent", panel, MenuVisualStyle.TealColor);
            SetAnchoredRect(leftAccent, new Vector2(0.06f, 0.5f), new Vector2(0.06f, 0.5f), new Vector2(5f, 270f), Vector2.zero);

            RectTransform topRule = CreatePanel("Gold Rule", panel, MenuVisualStyle.GoldColor);
            SetAnchoredRect(topRule, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(620f, 2f), Vector2.zero);

            Text brandText = CreateText("Brand", panel, "DIVINIUM SHARDANA", 24, MenuVisualStyle.TealColor, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            SetAnchoredRect(brandText.rectTransform, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), new Vector2(720f, 44f), Vector2.zero);

            titleText = CreateText("Title", panel, string.Empty, 48, MenuVisualStyle.GoldColor, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            SetAnchoredRect(titleText.rectTransform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(760f, 76f), Vector2.zero);

            RectTransform progressFrame = CreatePanel("Progress Frame", panel, MenuVisualStyle.RowColor);
            SetAnchoredRect(progressFrame, new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), new Vector2(760f, 34f), Vector2.zero);

            RectTransform progressTrack = CreatePanel("Progress Track", progressFrame, MenuVisualStyle.SurfaceColor);
            StretchToParent(progressTrack);
            progressTrack.offsetMin = new Vector2(3f, 3f);
            progressTrack.offsetMax = new Vector2(-3f, -3f);

            progressFill = CreatePanel("Progress Fill", progressTrack, MenuVisualStyle.GoldColor);
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0f, 1f);
            progressFill.offsetMin = Vector2.zero;
            progressFill.offsetMax = Vector2.zero;
            progressFill.pivot = new Vector2(0f, 0.5f);

            progressText = CreateText("Progress", panel, string.Empty, 22, MenuVisualStyle.PaleTextColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetAnchoredRect(progressText.rectTransform, new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f), new Vector2(300f, 42f), Vector2.zero);

            tipText = CreateText("Tip", panel, string.Empty, 24, MenuVisualStyle.MutedTextColor, TextAnchor.MiddleCenter, FontStyle.Normal);
            SetAnchoredRect(tipText.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(820f, 84f), Vector2.zero);
        }

        private void Show(string sceneName)
        {
            displayedProgress = 0f;
            tipIndex = Random.Range(0, TipsEnglish.Length);
            nextTipTime = Time.unscaledTime + tipInterval;
            lastInputTipTime = -1f;
            canvas.enabled = true;
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = true;
            titleText.text = IsItalian ? "Caricamento" : "Loading";
            ShowCurrentTip();
            UpdateProgress(0f);
        }

        private void HideImmediate()
        {
            if (canvas != null)
            {
                canvas.enabled = false;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void UpdateProgress(float progress)
        {
            float normalizedProgress = Mathf.Clamp01(progress);
            if (progressFill != null)
            {
                progressFill.anchorMax = new Vector2(normalizedProgress, 1f);
            }

            if (progressText != null)
            {
                progressText.text = Mathf.RoundToInt(normalizedProgress * 100f) + "%";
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
            tipText.text = prefix + tips[Mathf.Clamp(tipIndex, 0, tips.Length - 1)];
        }

        private RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            GameObject panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            return panelObject.GetComponent<RectTransform>();
        }

        private Text CreateText(string name, Transform parent, string content, int fontSize, Color color, TextAnchor alignment, FontStyle style, bool useDisplayFont = false)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = MenuVisualStyle.GetFont(useDisplayFont);
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, fontSize - 10);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private static void StretchToParent(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
        }

        private static void SetAnchoredRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.sizeDelta = size;
            rectTransform.anchoredPosition = position;
            rectTransform.localScale = Vector3.one;
        }

    }
}
