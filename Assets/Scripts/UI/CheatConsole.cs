using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DiviniumShardana.Combat;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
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
        private const string PrefabResourcePath = "UI/CheatConsole";
        private const int MaxLogLines = 80;

        private static CheatConsole instance;

        [SerializeField] private Key toggleKey = Key.Backslash;
        [SerializeField] private bool developmentBuildOnly = true;
        [SerializeField] private CheatConsoleView sceneView;

        private readonly List<string> logLines = new List<string>();
        private readonly Dictionary<string, Action<string[]>> commands = new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase);

        private Text logText;
        private InputField inputField;
        private bool isOpen;
        private Keyboard textInputKeyboard;
        private bool backslashTextInputQueued;

        public static bool IsOpen => instance != null && instance.isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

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

            instance = FindFirstObjectByType<CheatConsole>(FindObjectsInactive.Include);
            if (instance != null)
            {
                return instance;
            }

            GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
            CheatConsole template = prefab != null ? prefab.GetComponent<CheatConsole>() : null;
            if (template == null)
            {
                Debug.LogError("CheatConsole prefab is missing from Resources/" + PrefabResourcePath + ".");
                return null;
            }

            if (template.developmentBuildOnly && !Application.isEditor && !Debug.isDebugBuild)
            {
                return null;
            }

            GameObject root = Instantiate(prefab);
            root.name = "Cheat Console";
            instance = root.GetComponent<CheatConsole>();
            return instance;
        }

        private void Awake()
        {
            if (developmentBuildOnly && !Application.isEditor && !Debug.isDebugBuild)
            {
                Destroy(gameObject);
                return;
            }

            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            if (sceneView == null)
            {
                sceneView = GetComponentInChildren<CheatConsoleView>(true);
            }

            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError("CheatConsole requires a configured CheatConsoleView prefab.");
                enabled = false;
                return;
            }

            logText = sceneView.LogText;
            inputField = sceneView.InputField;
            RegisterCommands();
            EnsureEventSystem();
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
            isOpen = false;
            HideImmediate();
            CursorStateCoordinator.Release(this);
            UnsubscribeTextInputKeyboard();
        }

        private void OnDestroy()
        {
            CursorStateCoordinator.Release(this);
            UnsubscribeTextInputKeyboard();
            if (instance == this)
            {
                instance = null;
            }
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

        public static void ToggleConsole()
        {
            CheatConsole console = EnsureInstance();
            if (console != null && console.enabled)
            {
                console.Toggle();
            }
        }

        private void Open()
        {
            if (sceneView == null ||
                !sceneView.HasCoreReferences ||
                CombatController.IsCombatActive ||
                ShopController.IsOpen ||
                GameOverController.IsOpen)
            {
                return;
            }

            isOpen = true;
            CursorStateCoordinator.RequestVisible(this);

            sceneView.SetVisibleImmediate(true);
            ActivateInput();
        }

        private void Close()
        {
            isOpen = false;
            HideImmediate();
            CursorStateCoordinator.Release(this);
        }

        private void HideImmediate()
        {
            if (sceneView != null && sceneView.HasCoreReferences)
            {
                sceneView.SetVisibleImmediate(false);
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
                "Commands: help, clear, close, echo, scene, reload, timescale, save, load, progress, unlock, give, bronze, combat, world, phase, nextphase, day, nextday, weather");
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
            commands["bronze"] = BronzeCommand;
            commands["combat"] = CombatCommand;
            commands["world"] = _ => WorldStatusCommand();
            commands["phase"] = PhaseCommand;
            commands["nextphase"] = NextPhaseCommand;
            commands["day"] = DayCommand;
            commands["nextday"] = NextDayCommand;
            commands["weather"] = WeatherCommand;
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

            GameplayTimeCoordinator.SetBaseTimeScale(value);
            WriteLine("Time scale set to " + GameplayTimeCoordinator.BaseTimeScale.ToString("0.###", CultureInfo.InvariantCulture));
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
            LoadingScreen.LoadScene(sceneName, LoadingTransitionStyle.SavedGame);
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
            if (!inventory.TryAddItem(args[1], quantity, out int accepted, out int overflow))
            {
                WriteLine("Item unavailable or stack already full: " + args[1]);
                return;
            }

            string overflowText = overflow > 0 ? "; overflow " + overflow : string.Empty;
            WriteLine("Added item: " + args[1] + " x" + accepted + overflowText);
        }

        private void BronzeCommand(string[] args)
        {
            if (args.Length < 2 ||
                !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount))
            {
                WriteLine("Usage: bronze <amount>");
                return;
            }

            InventorySaveComponent inventory = FindFirstObjectByType<InventorySaveComponent>();
            if (inventory == null)
            {
                WriteLine("No InventorySaveComponent found in this scene.");
                return;
            }

            inventory.SetBronze(amount);
            WriteLine("Bronze set to " + inventory.Bronze + ".");
        }

        private void CombatCommand(string[] args)
        {
            CombatController controller =
                FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            if (controller == null || controller.ContentCatalog == null)
            {
                WriteLine("No configured CombatController found in this scene.");
                return;
            }
            if (args.Length < 2)
            {
                var ids = new List<string>();
                for (int i = 0;
                     i < controller.ContentCatalog.Encounters.Count;
                     i++)
                {
                    EncounterDefinition encounter =
                        controller.ContentCatalog.Encounters[i];
                    if (encounter != null)
                    {
                        ids.Add(encounter.EncounterId);
                    }
                }
                WriteLine(
                    "Usage: combat <encounterId>. Available: " +
                    string.Join(", ", ids));
                return;
            }

            string encounterId = args[1];
            if (controller.ContentCatalog.FindEncounter(encounterId) == null)
            {
                WriteLine("Unknown combat encounter: " + encounterId);
                return;
            }

            Close();
            if (!CombatController.TryStartEncounter(encounterId))
            {
                WriteLine("Combat encounter could not start: " + encounterId);
            }
        }

        private void WorldStatusCommand()
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }

            string principal = environment.PrincipalWeather != null ? environment.PrincipalWeather.WeatherId : "none";
            string active = environment.ActiveWeather != null ? environment.ActiveWeather.WeatherId : "none";
            WriteLine(environment.GetStateSummary());
            WriteLine("Principal weather: " + principal + "; active: " + active + (environment.HasWeatherOverride ? " (override)" : string.Empty));
        }

        private void PhaseCommand(string[] args)
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }
            if (args.Length < 2)
            {
                WriteLine("Usage: phase <dawn|morning|afternoon|sunset|night> [transitionSeconds]");
                return;
            }

            float duration = ParseOptionalDuration(args, 2);
            if (!environment.TrySetPhase(args[1], duration))
            {
                WriteLine("Unknown or unavailable phase: " + args[1]);
                return;
            }
            WriteLine("World phase set: " + environment.CurrentPhase);
        }

        private void NextPhaseCommand(string[] args)
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }
            float duration = ParseOptionalDuration(args, 1);
            if (!environment.AdvancePhase(duration))
            {
                WriteLine("Night is the final phase. A story event must begin the next day.");
                return;
            }
            WriteLine("World phase advanced: " + environment.CurrentPhase);
        }

        private void DayCommand(string[] args)
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }
            if (args.Length < 2)
            {
                var ids = new List<string>();
                for (int i = 0; i < environment.StoryDays.Count; i++)
                {
                    if (environment.StoryDays[i] != null)
                    {
                        ids.Add(environment.StoryDays[i].DayId);
                    }
                }
                WriteLine("Usage: day <dayId> [transitionSeconds]. Available: " + string.Join(", ", ids));
                return;
            }

            float duration = ParseOptionalDuration(args, 2);
            if (!environment.BeginDay(args[1], duration))
            {
                WriteLine("Unknown story day: " + args[1]);
                return;
            }
            WriteLine("Story day started: " + environment.GetStateSummary());
        }

        private void NextDayCommand(string[] args)
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }
            float duration = ParseOptionalDuration(args, 1);
            if (!environment.BeginNextConfiguredDay(duration))
            {
                WriteLine("No configured story day is available.");
                return;
            }
            WriteLine("Story day started: " + environment.GetStateSummary());
        }

        private void WeatherCommand(string[] args)
        {
            WorldEnvironmentController environment = FindFirstObjectByType<WorldEnvironmentController>();
            if (environment == null)
            {
                WriteLine("No WorldEnvironmentController found in this scene.");
                return;
            }
            if (args.Length < 2)
            {
                WriteLine("Usage: weather <weatherId|reset|intensity> [value|transitionSeconds]");
                return;
            }

            if (args[1].Equals("reset", StringComparison.OrdinalIgnoreCase))
            {
                environment.ClearWeatherOverride(ParseOptionalDuration(args, 2));
                WriteLine("Weather override cleared. Active: " + (environment.ActiveWeather != null ? environment.ActiveWeather.WeatherId : "none"));
                return;
            }
            if (args[1].Equals("intensity", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length < 3 || !float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float intensity))
                {
                    WriteLine("Usage: weather intensity <0-1> [transitionSeconds]");
                    return;
                }
                environment.SetWeatherIntensity(intensity, ParseOptionalDuration(args, 3));
                WriteLine("Weather intensity set to " + Mathf.RoundToInt(environment.WeatherIntensity * 100f) + "%.");
                return;
            }

            float duration = ParseOptionalDuration(args, 2);
            if (!environment.SetWeatherOverride(args[1], duration))
            {
                WriteLine("Unknown weather profile: " + args[1]);
                return;
            }
            WriteLine("Weather override set: " + environment.ActiveWeather.WeatherId);
        }

        private static float ParseOptionalDuration(string[] args, int index)
        {
            if (args.Length <= index || !float.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out float duration))
            {
                return -1f;
            }
            return Mathf.Max(0f, duration);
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
