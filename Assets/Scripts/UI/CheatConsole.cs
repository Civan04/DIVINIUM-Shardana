using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    public sealed class CheatConsole : MonoBehaviour
    {
        private const int MaxLogLines = 80;

        private static CheatConsole instance;

        [SerializeField] private Key toggleKey = Key.Backslash;

        private readonly List<string> logLines = new List<string>();
        private readonly Dictionary<string, Action<string[]>> commands = new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase);

        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private Text logText;
        private Text promptText;
        private InputField inputField;
        private bool isOpen;
        private Keyboard textInputKeyboard;
        private bool backslashTextInputQueued;
        private CursorLockMode previousCursorLockMode;
        private bool previousCursorVisible;

        public static bool IsOpen => instance != null && instance.isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        private static CheatConsole EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }

            GameObject root = new GameObject("Cheat Console");
            instance = root.AddComponent<CheatConsole>();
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
            RegisterCommands();
            EnsureEventSystem();
            BuildInterface();
            HideImmediate();
            WriteLine("Cheat console ready. Type 'help' for commands.");
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            TrackTextInputKeyboard(keyboard);
            if (keyboard == null)
            {
                backslashTextInputQueued = false;
                return;
            }

            bool shouldToggle = WasTogglePressed(keyboard) || (!isOpen && backslashTextInputQueued);
            backslashTextInputQueued = false;

            if (shouldToggle)
            {
                Toggle();
                return;
            }

            if (!isOpen)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                SubmitInput();
            }
        }

        private void OnDisable()
        {
            UnsubscribeTextInputKeyboard();
        }

        private void TrackTextInputKeyboard(Keyboard keyboard)
        {
            if (textInputKeyboard == keyboard)
            {
                return;
            }

            UnsubscribeTextInputKeyboard();
            textInputKeyboard = keyboard;
            if (textInputKeyboard != null)
            {
                textInputKeyboard.onTextInput += HandleKeyboardTextInput;
            }
        }

        private void UnsubscribeTextInputKeyboard()
        {
            if (textInputKeyboard != null)
            {
                textInputKeyboard.onTextInput -= HandleKeyboardTextInput;
                textInputKeyboard = null;
            }
        }

        private void HandleKeyboardTextInput(char character)
        {
            if (character == '\\')
            {
                backslashTextInputQueued = true;
            }
        }

        private bool WasTogglePressed(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return false;
            }

            KeyControl control = keyboard[toggleKey];
            return control != null && control.wasPressedThisFrame;
        }

        private void Toggle()
        {
            if (isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void Open()
        {
            isOpen = true;
            previousCursorLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            canvas.enabled = true;
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            ActivateInput();
        }

        private void Close()
        {
            isOpen = false;
            HideImmediate();
            Cursor.lockState = previousCursorLockMode;
            Cursor.visible = previousCursorVisible;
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

        private void SubmitInput()
        {
            string input = inputField != null ? inputField.text : string.Empty;
            if (inputField != null)
            {
                inputField.text = string.Empty;
            }

            Execute(input);
            ActivateInput();
        }

        private void Execute(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return;
            }

            WriteLine("> " + input);
            string[] args = SplitArguments(input.Trim());
            if (args.Length == 0)
            {
                return;
            }

            if (commands.TryGetValue(args[0], out Action<string[]> command))
            {
                try
                {
                    command(args);
                }
                catch (Exception exception)
                {
                    WriteLine("Command failed: " + exception.Message);
                }
            }
            else
            {
                WriteLine("Unknown command '" + args[0] + "'. Type 'help'.");
            }
        }

        private void RegisterCommands()
        {
            commands.Clear();
            commands["help"] = _ => WriteLine(
                "Commands: help, clear, close, echo <text>, scene <name>, reload, timescale <value>, save, load <slot>, progress <0-100>, unlock <flag>, give <itemId> [qty]");
            commands["clear"] = _ =>
            {
                logLines.Clear();
                RefreshLogText();
            };
            commands["close"] = _ => Close();
            commands["echo"] = args => WriteLine(JoinArgs(args, 1));
            commands["scene"] = LoadSceneCommand;
            commands["reload"] = _ => LoadingScreen.LoadScene(SceneManager.GetActiveScene().name);
            commands["timescale"] = SetTimeScaleCommand;
            commands["save"] = _ => SaveCommand();
            commands["load"] = LoadSaveCommand;
            commands["progress"] = ProgressCommand;
            commands["unlock"] = UnlockFlagCommand;
            commands["give"] = GiveItemCommand;
        }

        private void LoadSceneCommand(string[] args)
        {
            if (args.Length < 2)
            {
                WriteLine("Usage: scene <sceneName>");
                return;
            }

            string sceneName = args[1];
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                WriteLine("Scene is not in Build Settings: " + sceneName);
                return;
            }

            WriteLine("Loading scene " + sceneName + "...");
            Close();
            LoadingScreen.LoadScene(sceneName);
        }

        private void SetTimeScaleCommand(string[] args)
        {
            if (args.Length < 2 || !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
            {
                WriteLine("Usage: timescale <value>");
                return;
            }

            Time.timeScale = Mathf.Clamp(value, 0f, 5f);
            WriteLine("Time scale set to " + Time.timeScale.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private void SaveCommand()
        {
            GameSaveSession session = FindFirstObjectByType<GameSaveSession>();
            if (session == null)
            {
                WriteLine("No GameSaveSession found in this scene.");
                return;
            }

            WriteLine(session.SaveNow() ? "Game saved." : "Save failed.");
        }

        private void LoadSaveCommand(string[] args)
        {
            if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int userSlot))
            {
                WriteLine("Usage: load <slot 1-" + GameSaveManager.SaveSlotCount + ">");
                return;
            }

            int slotIndex = userSlot - 1;
            GameSaveData data = GameSaveManager.Load(slotIndex);
            if (data == null)
            {
                WriteLine("Save slot unavailable: " + userSlot);
                return;
            }

            GameSaveManager.SetActiveSlot(slotIndex);
            string sceneName = string.IsNullOrEmpty(data.sceneName) ? SceneManager.GetActiveScene().name : data.sceneName;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                WriteLine("Saved scene is not in Build Settings: " + sceneName);
                return;
            }

            WriteLine("Loading slot " + userSlot + "...");
            Close();
            LoadingScreen.LoadScene(sceneName);
        }

        private void ProgressCommand(string[] args)
        {
            if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int progress))
            {
                WriteLine("Usage: progress <0-100>");
                return;
            }

            GameProgressSaveComponent progressComponent = FindFirstObjectByType<GameProgressSaveComponent>();
            if (progressComponent == null)
            {
                WriteLine("No GameProgressSaveComponent found in this scene.");
                return;
            }

            progressComponent.ProgressPercent = progress;
            WriteLine("Progress set to " + progressComponent.ProgressPercent + "%.");
        }

        private void UnlockFlagCommand(string[] args)
        {
            if (args.Length < 2)
            {
                WriteLine("Usage: unlock <flag>");
                return;
            }

            GameProgressSaveComponent progressComponent = FindFirstObjectByType<GameProgressSaveComponent>();
            if (progressComponent == null)
            {
                WriteLine("No GameProgressSaveComponent found in this scene.");
                return;
            }

            progressComponent.UnlockFlag(args[1]);
            WriteLine("Unlocked flag: " + args[1]);
        }

        private void GiveItemCommand(string[] args)
        {
            if (args.Length < 2)
            {
                WriteLine("Usage: give <itemId> [quantity]");
                return;
            }

            int quantity = 1;
            if (args.Length >= 3)
            {
                int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity);
            }

            InventorySaveComponent inventory = FindFirstObjectByType<InventorySaveComponent>();
            if (inventory == null)
            {
                WriteLine("No InventorySaveComponent found in this scene.");
                return;
            }

            quantity = Mathf.Max(1, quantity);
            inventory.AddItem(args[1], quantity);
            WriteLine("Added item: " + args[1] + " x" + quantity);
        }

        private void WriteLine(string line)
        {
            logLines.Add(line);
            while (logLines.Count > MaxLogLines)
            {
                logLines.RemoveAt(0);
            }

            RefreshLogText();
        }

        private void RefreshLogText()
        {
            if (logText == null)
            {
                return;
            }

            logText.text = string.Join(Environment.NewLine, logLines);
        }

        private void ActivateInput()
        {
            if (inputField == null)
            {
                return;
            }

            inputField.ActivateInputField();
            inputField.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(inputField.gameObject);
            }
        }

        private void BuildInterface()
        {
            GameObject canvasObject = new GameObject("Cheat Console Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGroup = canvasObject.GetComponent<CanvasGroup>();
            StretchToParent(canvasObject.GetComponent<RectTransform>());

            RectTransform panel = CreatePanel("Panel", canvasObject.transform, MenuVisualStyle.PanelColor);
            panel.anchorMin = new Vector2(0f, 0.55f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            RectTransform leftAccent = CreatePanel("Shardana Accent", panel, MenuVisualStyle.TealColor);
            leftAccent.anchorMin = new Vector2(0f, 0f);
            leftAccent.anchorMax = new Vector2(0f, 1f);
            leftAccent.offsetMin = Vector2.zero;
            leftAccent.offsetMax = new Vector2(5f, 0f);

            RectTransform topRule = CreatePanel("Gold Rule", panel, MenuVisualStyle.GoldColor);
            topRule.anchorMin = new Vector2(0f, 1f);
            topRule.anchorMax = new Vector2(1f, 1f);
            topRule.offsetMin = new Vector2(24f, -54f);
            topRule.offsetMax = new Vector2(-24f, -52f);

            Text brand = CreateText("Brand", panel, "DIVINIUM SHARDANA", 18, MenuVisualStyle.TealColor, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            SetAnchoredRect(brand.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-48f, 28f), new Vector2(24f, -22f));

            Text title = CreateText("Title", panel, "CHEAT CONSOLE", 24, MenuVisualStyle.GoldColor, TextAnchor.MiddleRight, FontStyle.Bold, true);
            SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-48f, 32f), new Vector2(24f, -22f));

            logText = CreateText("Log", panel, string.Empty, 18, MenuVisualStyle.PaleTextColor, TextAnchor.LowerLeft, FontStyle.Normal);
            logText.verticalOverflow = VerticalWrapMode.Truncate;
            SetAnchoredRect(logText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(-48f, -110f), new Vector2(24f, 58f));

            RectTransform inputFrame = CreatePanel("Input Frame", panel, MenuVisualStyle.RowColor);
            inputFrame.anchorMin = new Vector2(0f, 0f);
            inputFrame.anchorMax = new Vector2(1f, 0f);
            inputFrame.offsetMin = new Vector2(24f, 18f);
            inputFrame.offsetMax = new Vector2(-24f, 58f);

            promptText = CreateText("Prompt", inputFrame, ">", 20, MenuVisualStyle.GoldColor, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            SetAnchoredRect(promptText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(24f, 0f), new Vector2(18f, 0f));

            inputField = inputFrame.gameObject.AddComponent<InputField>();
            inputField.targetGraphic = inputFrame.GetComponent<Image>();
            inputField.customCaretColor = true;
            inputField.caretColor = MenuVisualStyle.GoldColor;
            inputField.selectionColor = new Color(MenuVisualStyle.TealColor.r, MenuVisualStyle.TealColor.g, MenuVisualStyle.TealColor.b, 0.35f);

            Text inputText = CreateText("Input Text", inputFrame, string.Empty, 20, MenuVisualStyle.PaleTextColor, TextAnchor.MiddleLeft, FontStyle.Normal);
            inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            inputText.verticalOverflow = VerticalWrapMode.Truncate;
            inputText.rectTransform.anchorMin = new Vector2(0f, 0f);
            inputText.rectTransform.anchorMax = new Vector2(1f, 1f);
            inputText.rectTransform.offsetMin = new Vector2(48f, 0f);
            inputText.rectTransform.offsetMax = new Vector2(-16f, 0f);

            Text placeholder = CreateText("Placeholder", inputFrame, "type a command...", 20, MenuVisualStyle.MutedTextColor, TextAnchor.MiddleLeft, FontStyle.Italic);
            placeholder.color = new Color(placeholder.color.r, placeholder.color.g, placeholder.color.b, 0.72f);
            placeholder.rectTransform.anchorMin = new Vector2(0f, 0f);
            placeholder.rectTransform.anchorMax = new Vector2(1f, 1f);
            placeholder.rectTransform.offsetMin = new Vector2(48f, 0f);
            placeholder.rectTransform.offsetMax = new Vector2(-16f, 0f);

            inputField.textComponent = inputText;
            inputField.placeholder = placeholder;
            inputField.lineType = InputField.LineType.SingleLine;
            inputField.shouldHideMobileInput = true;
        }

        private static string[] SplitArguments(string input)
        {
            var args = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < input.Length; i++)
            {
                char character = input[i];
                if (character == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (char.IsWhiteSpace(character) && !inQuotes)
                {
                    if (current.Length > 0)
                    {
                        args.Add(current.ToString());
                        current.Length = 0;
                    }

                    continue;
                }

                current.Append(character);
            }

            if (current.Length > 0)
            {
                args.Add(current.ToString());
            }

            return args.ToArray();
        }

        private static string JoinArgs(string[] args, int startIndex)
        {
            if (args == null || args.Length <= startIndex)
            {
                return string.Empty;
            }

            return string.Join(" ", args, startIndex, args.Length - startIndex);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            GameObject panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            return panelObject.GetComponent<RectTransform>();
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, Color color, TextAnchor alignment, FontStyle style, bool useDisplayFont = false)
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

        private static void SetAnchoredRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta, Vector2 anchoredPosition)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.sizeDelta = sizeDelta;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.localScale = Vector3.one;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                InputSystemUIInputModule currentInputModule = EventSystem.current.GetComponent<InputSystemUIInputModule>();
                if (currentInputModule != null)
                {
                    currentInputModule.AssignDefaultActions();
                }

                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }
}
