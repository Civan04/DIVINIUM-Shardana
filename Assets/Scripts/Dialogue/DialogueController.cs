using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Settings;
using DiviniumShardana.Investigation;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Dialogue
{
    [DefaultExecutionOrder(-10)]
    [DisallowMultipleComponent]
    public sealed class DialogueController : MonoBehaviour
    {
        private const int MaximumAutomaticNodeHops = 100;

        private sealed class LogEntry
        {
            public DialogueSpeakerProfile speaker;
            public LocalizedDialogueText text;
            public bool isChoice;
        }

        private static DialogueController instance;

        [Header("Scene-Driven UI")]
        [SerializeField] private DialogueView sceneView;
        [SerializeField] private DialogueSaveComponent saveState;

        [Header("Pacing")]
        [SerializeField, Min(1f)] private float charactersPerSecond = 42f;
        [SerializeField, Min(1f)] private float fastForwardCharactersPerSecond = 260f;
        [SerializeField, Min(0f)] private float fastForwardAdvanceDelay = 0.08f;
        [SerializeField, Min(0f)] private float initialInputDelay = 0.12f;
        [SerializeField, Min(0f)] private float interactionRestartDelay = 0.25f;
        [SerializeField, Min(0f)] private float combatBackgroundFadeDuration = .28f;
        private bool combatBackgroundTransitions;
        private Coroutine backgroundTransition;
        public bool IsBackgroundTransitioning => backgroundTransition != null || presentingBackdrop;

        private readonly List<LogEntry> logEntries = new List<LogEntry>();
        private DialogueAsset activeDialogue;
        private DialogueNodeData currentNode;
        private DialogueSpeakerProfile currentLeftSpeaker;
        private DialogueSpeakerProfile lastDisplayedSpeaker;
        private LocalizedDialogueText lastDisplayedText;
        private GameObject dialogueOwner;
        private InputAction interactAction;
        private InputAction autoPlayAction;
        private InputAction fastForwardAction;
        private InputAction logAction;
        private Func<Func<bool>, bool> storyCompletion;
        private Func<string> storyCompletionError;
        private int lastAdvanceFrame = -1;
        private PauseMenuController pauseMenu;
        private string currentLine = string.Empty;
        private float visibleCharacters;
        private float completedLineTime;
        private float lineCompletedAt;
        private float inputAllowedAt;
        private float dialogueTextSpeedMultiplier = 1f;
        private float autoAdvanceDelayMultiplier = 1f;
        private bool inputArmed;
        private bool lineComplete;
        private Action pendingCommitRetry;
        private Action pendingSaveContext;
        private int completionMessageIndex = -1;
        public string LastCommitError { get; private set; }
        public DialogueAsset LastCompletedDialogue { get; private set; }
        public string LastCompletedEndNodeId { get; private set; }
        private bool waitingForChoice;
        private bool autoPlayEnabled;
        private bool fastForwardEnabled;
        private bool fastForwardReadLinesOnly;
        private bool currentLineWasRead;
        private bool logOpen;
        private bool buttonsWired;
        private bool waitForInteractionRelease;
        private float interactionBlockedUntil;

        public static bool IsDialogueActive => instance != null && instance.activeDialogue != null;
        public static DialogueController Instance => instance;
        public static bool CanStartFromInteraction => instance == null || instance.CanAcceptWorldInteraction();
        public DialogueAsset ActiveDialogue => activeDialogue;
        public DialogueNodeData CurrentNode => currentNode;
        public DialogueView View => sceneView;
        public DialogueSaveComponent SaveState => saveState;
        public bool IsWaitingForChoice => waitingForChoice;
        public bool IsCurrentLineComplete => lineComplete;
        public bool IsAutoPlayEnabled => autoPlayEnabled;
        public bool IsFastForwardEnabled => fastForwardEnabled;
        public bool IsFastForwardingCurrentLine =>
            ShouldFastForwardCurrentLine;
        public bool IsLogOpen => logOpen;
        public int VisibleChoiceCount => pendingCommitRetry == null && waitingForChoice && currentNode?.choices != null ? Mathf.Min(3, currentNode.choices.Count) : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static bool TryStartDialogue(DialogueAsset dialogue, GameObject owner = null)
        {
            if (dialogue == null)
            {
                return false;
            }

            if (instance == null)
            {
                instance = FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
            }

            return instance != null && instance.CanAcceptWorldInteraction() && instance.StartDialogue(dialogue, owner);
        }

        public static bool TryHandleBackInput()
        {
            if (!IsDialogueActive || !instance.logOpen)
            {
                return false;
            }

            instance.CloseLog();
            return true;
        }

        // Authored scene openings may prepare under the loader's final black frame.
        public static bool TryStartSceneDialogue(DialogueAsset dialogue, GameObject owner)
        {
            if (instance == null) instance = FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
            return instance != null && instance.StartDialogueInternal(dialogue, owner, null, null,
                restoreOnBlack: LoadingScreen.IsLoading, sceneStartup: true);
        }

        public static bool PlayStoryDialogue(DialogueAsset dialogue, Func<Func<bool>, bool> completion, Func<string> error,
            bool restoreOnBlack = false)
        {
            if (instance == null) instance = FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
            if (instance == null || completion == null) return false;
            return instance.StartDialogueInternal(dialogue, null, completion, error, restoreOnBlack);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError("Gameplay contains more than one DialogueController.", this);
                enabled = false;
                return;
            }

            instance = this;
            if (sceneView == null)
            {
                sceneView = GetComponentInChildren<DialogueView>(true);
            }
            if (saveState == null)
            {
                saveState = FindFirstObjectByType<DialogueSaveComponent>(FindObjectsInactive.Include);
            }

            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError("DialogueController requires a fully configured DialogueView.", this);
                enabled = false;
                return;
            }

            ResolveInputAction();
            WireButtons();
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            if (activeDialogue != null)
            {
                ReleaseDialogue(false);
            }
        }

        private void OnDestroy()
        {
            CursorStateCoordinator.Release(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (activeDialogue != null && logOpen && UIInputHints.CancelPressedThisFrame)
            {
                UIInputHints.ConsumeBackInput();
                CloseLog();
                return;
            }
            if (activeDialogue != null)
            {
                sceneView.SetToolBindings(autoPlayAction, fastForwardAction, logAction,
                    PlayerInputReader.LastInputWasGamepadGlobally);
            }
            if (activeDialogue == null || IsProgressionBlocked())
            {
                return;
            }

            if (pendingSaveContext != null)
            {
                Action continuation = pendingSaveContext;
                pendingSaveContext = null;
                continuation();
                return;
            }

            if (!inputArmed)
            {
                inputArmed = Time.unscaledTime >= inputAllowedAt && !IsAdvanceInputHeld();
            }

            if (inputArmed)
            {
                if (autoPlayAction?.WasPressedThisFrame() == true) ToggleAutoPlay();
                if (fastForwardAction?.WasPressedThisFrame() == true) ToggleFastForward();
                if (logAction?.WasPressedThisFrame() == true)
                {
                    if (logOpen) CloseLog(); else OpenLog();
                    return;
                }
            }

            if (pendingCommitRetry != null)
            {
                if (inputArmed && !logOpen && WasAdvancePressedThisFrame()) AdvanceDialogue();
                return;
            }

            if (logOpen || waitingForChoice)
            {
                return;
            }

            if (currentNode != null && currentNode.type == DialogueNodeType.Line && !lineComplete)
            {
                UpdateTypewriter();
            }

            if (inputArmed && WasAdvancePressedThisFrame())
            {
                AdvanceDialogue();
                return;
            }

            if (currentNode == null || currentNode.type != DialogueNodeType.Line || !lineComplete)
            {
                return;
            }

            float delay = ShouldFastForwardCurrentLine
                ? fastForwardAdvanceDelay
                : autoPlayEnabled
                    ? Mathf.Max(
                        0f,
                        currentNode.autoAdvanceDelay *
                        autoAdvanceDelayMultiplier)
                    : -1f;
            if (delay < 0f)
            {
                return;
            }
            delay = Mathf.Max(delay, currentNode.minimumAdvanceDelay);

            completedLineTime += Time.unscaledDeltaTime;
            if (completedLineTime >= delay)
            {
                EnterNode(currentNode.nextNodeId);
            }
        }

        public void Configure(DialogueView view, DialogueSaveComponent dialogueSaveState)
        {
            sceneView = view;
            saveState = dialogueSaveState;
        }

        private void LateUpdate()
        {
            if (activeDialogue != null)
                sceneView.SetAdvanceReady(!IsProgressionBlocked() && !logOpen && !waitingForChoice &&
                    (lineComplete || pendingCommitRetry != null), GameSettingsStore.ReduceMotion);
        }

        public bool StartDialogue(DialogueAsset dialogue, GameObject owner = null)
        {
            return StartDialogueInternal(dialogue, owner, null, null);
        }

        private bool StartDialogueInternal(DialogueAsset dialogue, GameObject owner,
            Func<Func<bool>, bool> completion, Func<string> completionError, bool restoreOnBlack = false,
            bool sceneStartup = false)
        {
            if (!enabled ||
                dialogue == null ||
                activeDialogue != null ||
                (CombatController.IsCombatActive && (completion == null || !CombatController.IsNarrativePresentationActive)) ||
                InvestigationController.IsOpen ||
                NarrativeSlideshowController.IsPlaying ||
                (completion == null && !sceneStartup ? LoadingScreen.IsLoading : LoadingScreen.BlocksScenePresentation))
            {
                return false;
            }
            if (!dialogue.IsValid(out string validationError))
            {
                Debug.LogError("Cannot start dialogue '" + dialogue.name + "': " + validationError, dialogue);
                UIAudioService.Play(UISound.Error);
                return false;
            }

            if (saveState == null)
            {
                saveState = FindFirstObjectByType<DialogueSaveComponent>(FindObjectsInactive.Include);
            }

            activeDialogue = dialogue;
            storyCompletion = completion;
            storyCompletionError = completionError;
            if (completion != null && !CombatController.IsCombatActive) FindFirstObjectByType<GameSaveSession>()?.SuspendSaving(this);
            lastAdvanceFrame = -1;
            LastCompletedDialogue = null;
            LastCompletedEndNodeId = null;
            completionMessageIndex = -1;
            pendingCommitRetry = null;
            pendingSaveContext = null;
            LastCommitError = null;
            dialogueOwner = owner;
            currentNode = null;
            openingWorldRevealed = false;
            currentLeftSpeaker = null;
            lastDisplayedSpeaker = null;
            lastDisplayedText = null;
            logEntries.Clear();
            currentLine = string.Empty;
            visibleCharacters = 0f;
            completedLineTime = 0f;
            waitingForChoice = false;
            lineComplete = false;
            logOpen = false;
            autoPlayEnabled = GameSettingsStore.AutoAdvanceDialogues;
            fastForwardEnabled = false;
            dialogueTextSpeedMultiplier =
                GameSettingsStore.DialogueTextSpeedMultiplier;
            autoAdvanceDelayMultiplier =
                GameSettingsStore.AutoAdvanceDelayMultiplier;
            fastForwardReadLinesOnly =
                GameSettingsStore.FastForwardReadLinesOnly;
            currentLineWasRead = false;
            inputAllowedAt = Time.unscaledTime + initialInputDelay;
            inputArmed = false;

            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            sceneView.SetVisibleImmediate(true);
            combatBackgroundTransitions = CombatController.IsNarrativePresentationActive && !dialogue.BlackBackdrop &&
                dialogue.PresentationMode == DialoguePresentationMode.VisualNovel && sceneView.TransitionCurtain != null;
            sceneView.SetTransitionOpacity(0);
            sceneView.SetPresentation(dialogue.PresentationMode, combatBackgroundTransitions ? null : dialogue.VisualNovelBackground);
            if (combatBackgroundTransitions && dialogue.VisualNovelBackground != null) sceneView.SetPresentationContentVisible(false);
            sceneView.HideChoices();
            sceneView.SetLogVisible(false, string.Empty, string.Empty, string.Empty);
            RefreshToolLabels();
            if (dialogue.BlackBackdrop) backgroundTransition = StartCoroutine(PresentOnBlack(dialogue, restoreOnBlack));
            else EnterNode(dialogue.StartNodeId);
            return activeDialogue != null;
        }

        private bool presentingBackdrop;
        private bool openingWorldRevealed;

        private bool NeedsBackgroundTransition(DialogueNodeData node)
        {
            if (!combatBackgroundTransitions || sceneView.TransitionCurtain == null ||
                activeDialogue.PresentationMode != DialoguePresentationMode.VisualNovel) return false;
            var next = node.backgroundOverride != null ? node.backgroundOverride : activeDialogue.VisualNovelBackground;
            return sceneView.BackgroundImage.sprite != next;
        }

        private void TransitionBackground(Sprite background, Action present)
        {
            if (lastDisplayedText == null)
            {
                sceneView.SetPresentationContentVisible(false);
                sceneView.SetPortraits(null, null, false, false);
            }
            presentingBackdrop = true;
            backgroundTransition = StartCoroutine(ChangeCombatBackground(background, present));
        }

        private IEnumerator ChangeCombatBackground(Sprite background, Action present)
        {
            yield return FadeCombatBackdrop(0, 1);
            // Replace artwork and render the pending node only while the screen is covered.
            sceneView.SetBackground(background);
            sceneView.SetPresentationContentVisible(true);
            present();
            yield return null;
            yield return FadeCombatBackdrop(1, 0);
            backgroundTransition = null;
            presentingBackdrop = false;
            inputArmed = false;
            inputAllowedAt = Time.unscaledTime + initialInputDelay;
        }

        private IEnumerator FadeCombatBackdrop(float from, float to)
        {
            float duration = combatBackgroundFadeDuration;
            float elapsed = 0;
            sceneView.SetTransitionOpacity(from);
            while (elapsed < duration)
            {
                if (!IsPresentationPaused()) elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                sceneView.SetTransitionOpacity(Mathf.Lerp(from, to, progress * progress * (3 - 2 * progress)));
                yield return null;
            }
            sceneView.SetTransitionOpacity(to);
        }

        private IEnumerator FinishCombatBackground()
        {
            yield return FadeCombatBackdrop(0, 1);
            sceneView.HideContentForBattleReturn();
            yield return null;
            yield return FadeCombatBackdrop(1, 0);
            backgroundTransition = null;
            presentingBackdrop = false;
            combatBackgroundTransitions = false;
            ReleaseDialogue(true);
        }

        private IEnumerator PresentOnBlack(DialogueAsset dialogue, bool restoreOnBlack)
        {
            presentingBackdrop = true;
            sceneView.SetPortraits(null, null, false, false);
            sceneView.SetPresentationContentVisible(false);
            sceneView.SetBlackBackdrop(restoreOnBlack ? 1f : 0f);
            float elapsed = 0f;
            float duration = restoreOnBlack || GameSettingsStore.ReduceMotion ? 0f : dialogue.BlackFadeDuration;
            while (activeDialogue == dialogue && elapsed < duration)
            {
                if (!IsPresentationPaused()) elapsed += Time.unscaledDeltaTime;
                sceneView.SetBlackBackdrop(duration > 0f ? elapsed / duration : 1f);
                yield return null;
            }
            if (activeDialogue != dialogue) yield break;
            sceneView.SetBlackBackdrop(1f);
            // Scene loading already supplied the black hold. Never advance an unseen first line.
            while (activeDialogue == dialogue && LoadingScreen.IsLoading) yield return null;
            float hold = restoreOnBlack ? 0f : dialogue.BlackOpeningHoldDuration;
            for (float held = 0f; activeDialogue == dialogue && held < hold;)
            {
                if (!IsPresentationPaused()) held += Time.unscaledDeltaTime;
                yield return null;
            }
            if (activeDialogue != dialogue) yield break;
            yield return null;
            if (activeDialogue != dialogue) yield break;
            sceneView.SetPresentationContentVisible(true);
            presentingBackdrop = false;
            backgroundTransition = null;
            inputArmed = false; inputAllowedAt = Time.unscaledTime + initialInputDelay;
            EnterNode(dialogue.StartNodeId);
        }

        private IEnumerator RevealOpeningWorld(string nodeId)
        {
            // Also yield with reduced motion, so the coroutine handle can be cleared reliably.
            yield return null;
            float duration = GameSettingsStore.ReduceMotion ? 0f : activeDialogue.BlackFadeDuration;
            for (float elapsed = 0f; elapsed < duration;)
            {
                if (!IsPresentationPaused()) elapsed += Time.unscaledDeltaTime;
                sceneView.SetBlackBackdrop(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            openingWorldRevealed = true;
            sceneView.SetPresentation(activeDialogue.PresentationMode, activeDialogue.VisualNovelBackground);
            backgroundTransition = null;
            presentingBackdrop = false;
            inputArmed = false;
            inputAllowedAt = Time.unscaledTime + initialInputDelay;
            EnterNode(nodeId);
        }

        public void AdvanceDialogue()
        {
            if (pendingSaveContext != null) return;
            // Submit and the rebound advance action can refer to the same physical control.
            if (lastAdvanceFrame == Time.frameCount) return;
            lastAdvanceFrame = Time.frameCount;
            if (pendingCommitRetry != null && !logOpen && !IsProgressionBlocked())
            {
                Action retry = pendingCommitRetry;
                pendingCommitRetry = null;
                retry();
                return;
            }
            if (activeDialogue == null || logOpen || waitingForChoice || IsProgressionBlocked())
            {
                return;
            }

            if (completionMessageIndex >= 0)
            {
                completionMessageIndex++;
                if (completionMessageIndex < activeDialogue.CompletionMessages.Count)
                    PresentCompletionMessage();
                else ReleaseDialogue(true);
                return;
            }

            if (currentNode == null)
            {
                CompleteDialogue();
                return;
            }

            if (currentNode.type == DialogueNodeType.Line)
            {
                if (!lineComplete)
                {
                    CompleteCurrentLine();
                }
                else if (Time.unscaledTime - lineCompletedAt >= currentNode.minimumAdvanceDelay)
                {
                    EnterNode(currentNode.nextNodeId);
                }
            }
        }

        public void SelectChoice(int choiceIndex)
        {
            if (activeDialogue == null || !waitingForChoice || logOpen || IsProgressionBlocked() ||
                currentNode?.choices == null || choiceIndex < 0 || choiceIndex >= currentNode.choices.Count || choiceIndex >= 3)
            {
                return;
            }

            DialogueNodeData choiceNode = currentNode;
            DialogueChoiceData choice = choiceNode.choices[choiceIndex];
            if (!ExecuteEvents(choice.events, choiceNode.nodeId + ".choice." + choiceIndex,
                    () => saveState.RecordChoice(activeDialogue.ConversationId, choiceNode.nodeId, choiceIndex)))
            {
                ShowCommitFailure(() => SelectChoice(choiceIndex));
                return;
            }
            AppendLog(activeDialogue.ProtagonistProfile, choice.text, true);

            waitingForChoice = false;
            sceneView.HideChoices();
            EnterNode(choice.nextNodeId);
        }

        public void PreviewChoice(int choiceIndex)
        {
            if (activeDialogue == null || !waitingForChoice || currentNode?.choices == null ||
                choiceIndex < 0 || choiceIndex >= currentNode.choices.Count)
            {
                return;
            }

            if (activeDialogue.PresentationMode == DialoguePresentationMode.VisualNovel)
            {
                DialogueSpeakerProfile protagonist = activeDialogue.ProtagonistProfile;
                sceneView.SetRightPortrait(protagonist?.GetPortrait(currentNode.choices[choiceIndex].protagonistEmotion), true);
            }
        }

        public void ToggleAutoPlay()
        {
            if (activeDialogue == null)
            {
                return;
            }

            autoPlayEnabled = !autoPlayEnabled;
            completedLineTime = 0f;
            UIAudioService.Play(UISound.Submit);
            RefreshToolLabels();
            RestoreDialogueSelection();
        }

        public void ToggleFastForward()
        {
            if (activeDialogue == null)
            {
                return;
            }

            fastForwardEnabled = !fastForwardEnabled;
            completedLineTime = 0f;
            UIAudioService.Play(UISound.Submit);
            RefreshToolLabels();
            RestoreDialogueSelection();
        }

        public void OpenLog()
        {
            if (activeDialogue == null || logOpen || IsProgressionBlocked())
            {
                return;
            }

            logOpen = true;
            UIAudioService.Play(UISound.Submit);
            RefreshLogView();
            Select(sceneView.CloseLogButton?.gameObject);
        }

        public void CloseLog()
        {
            if (!logOpen)
            {
                return;
            }

            logOpen = false;
            UIAudioService.Play(UISound.Back);
            sceneView.SetLogVisible(false, string.Empty, string.Empty, string.Empty);
            RestoreDialogueSelection();
        }

        public void AbortDialogue()
        {
            ReleaseDialogue(false);
        }

        private void EnterNode(string nodeId)
        {
            if (activeDialogue == null)
            {
                return;
            }

            for (int hop = 0; hop < MaximumAutomaticNodeHops; hop++)
            {
                // An earlier event may have started a mechanism which temporarily owns the save.
                if (IsSaveContextBlocked())
                {
                    pendingSaveContext = () => EnterNode(nodeId);
                    return;
                }
                if (string.IsNullOrEmpty(nodeId))
                {
                    CompleteDialogue();
                    return;
                }

                DialogueNodeData node = activeDialogue.FindNode(nodeId);
                if (node == null)
                {
                    Debug.LogError("Dialogue '" + activeDialogue.name + "' points to missing node '" + nodeId + "'.", activeDialogue);
                    ReleaseDialogue(false);
                    return;
                }

                if (!openingWorldRevealed && activeDialogue.BlackBackdrop &&
                    activeDialogue.BlackRevealNodeId == nodeId)
                {
                    presentingBackdrop = true;
                    backgroundTransition = StartCoroutine(RevealOpeningWorld(nodeId));
                    return;
                }

                if ((node.type == DialogueNodeType.Line || node.type == DialogueNodeType.Choice) && NeedsBackgroundTransition(node))
                {
                    string pendingNode = node.nodeId;
                    var background = node.backgroundOverride != null ? node.backgroundOverride : activeDialogue.VisualNovelBackground;
                    TransitionBackground(background, () => EnterNode(pendingNode));
                    return;
                }
                currentNode = node;
                if (node.type == DialogueNodeType.End)
                {
                    CompleteDialogue(node.events, node.nodeId);
                    return;
                }
                if (!ExecuteEvents(node.events, node.nodeId))
                {
                    string retryNode = node.nodeId;
                    ShowCommitFailure(() => EnterNode(retryNode));
                    return;
                }
                if (node.type == DialogueNodeType.Event)
                {
                    nodeId = node.nextNodeId;
                    continue;
                }
                if (node.type == DialogueNodeType.Choice)
                {
                    PresentChoiceNode(node);
                    return;
                }

                PresentLineNode(node);
                return;
            }

            Debug.LogError("Dialogue '" + activeDialogue.name + "' exceeded the automatic node-hop limit. Check for an Event-node loop.", activeDialogue);
            ReleaseDialogue(false);
        }

        private void PresentLineNode(DialogueNodeData node)
        {
            waitingForChoice = false;
            sceneView.HideChoices();
            currentLineWasRead = saveState != null &&
                saveState.HasReadLine(
                    activeDialogue.ConversationId,
                    node.nodeId);
            currentLine = node.text?.Resolve() ?? string.Empty;
            visibleCharacters = 0f;
            completedLineTime = 0f;
            lineComplete = currentLine.Length == 0;
            lineCompletedAt = Time.unscaledTime;
            sceneView.SetDialogueText(ResolveSpeakerName(node.speaker), lineComplete ? currentLine : string.Empty);
            sceneView.SetInnerThought(node.innerThought);
            lastDisplayedSpeaker = node.speaker;
            lastDisplayedText = node.text;
            AppendLog(node.speaker, node.text, false);
            ApplyVisualNovelLineState(node);
            if (lineComplete)
            {
                CompleteCurrentLine();
            }
            Select(sceneView.AdvanceButton?.gameObject);
        }

        private void PresentChoiceNode(DialogueNodeData node, bool appendPromptToLog = true)
        {
            waitingForChoice = true;
            currentLineWasRead = false;
            lineComplete = true;
            completedLineTime = 0f;
            bool hasOwnPrompt = node.text != null && !node.text.IsEmpty;
            LocalizedDialogueText displayedText = hasOwnPrompt ? node.text : lastDisplayedText;
            DialogueSpeakerProfile displayedSpeaker = node.speaker != null ? node.speaker : lastDisplayedSpeaker;
            currentLine = displayedText?.Resolve() ?? string.Empty;
            sceneView.SetDialogueText(ResolveSpeakerName(displayedSpeaker), currentLine);
            sceneView.SetInnerThought(node.innerThought);
            if (hasOwnPrompt)
            {
                lastDisplayedSpeaker = displayedSpeaker;
                lastDisplayedText = node.text;
                if (appendPromptToLog)
                {
                    AppendLog(displayedSpeaker, node.text, false);
                }
            }
            ApplyVisualNovelChoiceState(node);

            int choiceCount = Mathf.Min(3, node.choices?.Count ?? 0);
            sceneView.ShowChoices(choiceCount);
            for (int i = 0; i < choiceCount; i++)
            {
                DialogueChoiceData choice = node.choices[i];
                sceneView.Choices[i].Bind(i, choice.text?.Resolve() ?? string.Empty, SelectChoice, PreviewChoice);
            }
            Select(choiceCount > 0 ? sceneView.Choices[0].Button?.gameObject : null);
            if (choiceCount > 0)
            {
                PreviewChoice(0);
            }
        }

        private void UpdateTypewriter()
        {
            float speed = ShouldFastForwardCurrentLine
                ? fastForwardCharactersPerSecond
                : charactersPerSecond * dialogueTextSpeedMultiplier;
            visibleCharacters += Mathf.Max(1f, speed) * Time.unscaledDeltaTime;
            int count = Mathf.Clamp(Mathf.FloorToInt(visibleCharacters), 0, currentLine.Length);
            sceneView.LineText.text = currentLine.Substring(0, count);
            if (count >= currentLine.Length)
            {
                CompleteCurrentLine();
            }
        }

        private void CompleteCurrentLine()
        {
            lineComplete = true;
            lineCompletedAt = Time.unscaledTime;
            visibleCharacters = currentLine.Length;
            completedLineTime = 0f;
            sceneView.LineText.text = currentLine;
            if (currentNode != null &&
                currentNode.type == DialogueNodeType.Line)
            {
                saveState?.MarkLineRead(
                    activeDialogue?.ConversationId,
                    currentNode.nodeId);
            }
        }

        private bool ShouldFastForwardCurrentLine =>
            fastForwardEnabled &&
            (!fastForwardReadLinesOnly || currentLineWasRead);

        private void ApplyVisualNovelLineState(DialogueNodeData node)
        {
            if (activeDialogue.BlackBackdrop && !string.IsNullOrEmpty(activeDialogue.BlackRevealNodeId) && !openingWorldRevealed)
            {
                sceneView.SetPortraits(null, null, false, false);
                return;
            }
            if (activeDialogue.PresentationMode != DialoguePresentationMode.VisualNovel)
            {
                return;
            }

            sceneView.SetBackground(node.backgroundOverride != null ? node.backgroundOverride : activeDialogue.VisualNovelBackground);
            DialogueSpeakerProfile protagonist = activeDialogue.ProtagonistProfile;
            if (node.speaker != null && node.speaker.IsProtagonist)
            {
                sceneView.SetPortraits(
                    currentLeftSpeaker?.GetPortrait(DialogueEmotion.Neutral),
                    protagonist?.GetPortrait(node.speakerEmotion),
                    false,
                    true);
                return;
            }

            if (node.speaker != null)
            {
                currentLeftSpeaker = node.speaker;
            }
            sceneView.SetPortraits(
                currentLeftSpeaker?.GetPortrait(node.speakerEmotion),
                protagonist?.GetPortrait(node.protagonistEmotion),
                true,
                false);
        }

        private void ApplyVisualNovelChoiceState(DialogueNodeData node)
        {
            if (activeDialogue.PresentationMode != DialoguePresentationMode.VisualNovel)
            {
                return;
            }

            sceneView.SetBackground(node.backgroundOverride != null ? node.backgroundOverride : activeDialogue.VisualNovelBackground);
            if (node.speaker != null && !node.speaker.IsProtagonist)
            {
                currentLeftSpeaker = node.speaker;
            }
            DialogueSpeakerProfile protagonist = activeDialogue.ProtagonistProfile;
            sceneView.SetPortraits(
                currentLeftSpeaker?.GetPortrait(node.speakerEmotion),
                protagonist?.GetPortrait(node.protagonistEmotion),
                false,
                true);
        }

        private void CompleteDialogue(IReadOnlyList<DialogueEventData> events = null, string sourceId = "complete")
        {
            string conversationId = activeDialogue.ConversationId;
            bool firstCompletion = saveState == null || !saveState.HasCompleted(conversationId);
            // End-node effects and completion must share a snapshot and rollback boundary.
            if (!ExecuteEvents(events, sourceId, () =>
                {
                    if (saveState.HasCompleted(conversationId)) return;
                    saveState.MarkCompleted(conversationId);
                    FindFirstObjectByType<QuestLogSaveComponent>()?.ApplyObjectiveEvent(
                        QuestObjectiveKind.CompleteDialogue, conversationId);
                }, completesDialogue: true))
            {
                ShowCommitFailure(() => CompleteDialogue(events, sourceId));
                return;
            }
            LastCompletedDialogue = activeDialogue;
            LastCompletedEndNodeId = sourceId;
            if (firstCompletion && activeDialogue.CompletionMessages?.Count > 0)
            {
                completionMessageIndex = 0;
                PresentCompletionMessage();
                return;
            }
            ReleaseDialogue(true);
        }

        private void PresentCompletionMessage()
        {
            if (combatBackgroundTransitions && sceneView.BackgroundImage.sprite != null && sceneView.TransitionCurtain != null)
            {
                TransitionBackground(null, PresentCompletionMessage);
                return;
            }
            currentNode = null;
            lineComplete = true;
            waitingForChoice = false;
            currentLine = activeDialogue.CompletionMessages[completionMessageIndex]?.Resolve() ?? string.Empty;
            sceneView.SetPresentation(DialoguePresentationMode.Standard, null);
            sceneView.HideChoices();
            sceneView.SetDialogueText(string.Empty, currentLine);
            sceneView.SetInnerThought(false);
            Select(sceneView.AdvanceButton?.gameObject);
        }

        private void ShowCommitFailure(Action retry)
        {
            pendingCommitRetry = retry;
            RenderCommitFailure();
            UIAudioService.Play(UISound.Error);
            Select(sceneView.AdvanceButton?.gameObject);
        }

        private void RenderCommitFailure()
        {
            sceneView.HideChoices();
            sceneView.SetInnerThought(false);
            sceneView.SetDialogueText(string.Empty, DialogueLocalization.ResolveUi("dialogue.save_failed",
                "Unable to save. Advance to retry.",
                "Impossibile salvare. Avanza per riprovare."));
        }

        private void ReleaseDialogue(bool completed)
        {
            if (activeDialogue == null)
            {
                return;
            }

            if (completed && combatBackgroundTransitions && !presentingBackdrop &&
                sceneView.TransitionCurtain != null && sceneView.BackgroundImage.sprite != null)
            {
                presentingBackdrop = true;
                backgroundTransition = StartCoroutine(FinishCombatBackground());
                return;
            }
            if (backgroundTransition != null) StopCoroutine(backgroundTransition);
            backgroundTransition = null;
            combatBackgroundTransitions = false;

            DialogueAsset finishedDialogue = activeDialogue;
            if (!completed)
            {
                LastCompletedDialogue = null;
                LastCompletedEndNodeId = null;
            }
            GameObject finishedOwner = dialogueOwner;
            waitForInteractionRelease = true;
            interactionBlockedUntil = Time.unscaledTime + interactionRestartDelay;
            activeDialogue = null;
            storyCompletion = null;
            storyCompletionError = null;
            completionMessageIndex = -1;
            pendingCommitRetry = null;
            pendingSaveContext = null;
            currentNode = null;
            currentLeftSpeaker = null;
            lastDisplayedSpeaker = null;
            lastDisplayedText = null;
            dialogueOwner = null;
            waitingForChoice = false;
            lineComplete = false;
            logOpen = false;
            logEntries.Clear();
            presentingBackdrop = false;
            if (completed && finishedDialogue.BlackBackdrop && StoryFlowController.Instance?.IsTransitionPending == true)
                sceneView?.SetPresentationContentVisible(false);
            else sceneView?.SetVisibleImmediate(false);
            FindFirstObjectByType<GameSaveSession>()?.ResumeSaving(this);
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);

            if (completed)
            {
                Debug.Log("Completed dialogue '" + finishedDialogue.ConversationId + "'.", finishedOwner);
            }
        }

        private bool ExecuteEvents(IReadOnlyList<DialogueEventData> events, string sourceId,
            Action additionalEffect = null, bool completesDialogue = false)
        {
            if ((events == null || events.Count == 0) && additionalEffect == null) return true;
            return CommitDialogueEffects(sourceId, () =>
            {
                for (int i = 0; i < (events?.Count ?? 0); i++)
                {
                    DialogueEventData dialogueEvent = events[i];
                    if (dialogueEvent == null) return false;

                    string eventId = !string.IsNullOrWhiteSpace(dialogueEvent.eventId)
                        ? dialogueEvent.eventId
                        : activeDialogue.ConversationId + "." + sourceId + "." + i;
                    if (dialogueEvent.execution == DialogueEventExecution.OncePerSave && saveState.HasExecutedEvent(eventId))
                        continue;

                    if (!ExecuteEvent(dialogueEvent)) return false;
                    if (dialogueEvent.execution == DialogueEventExecution.OncePerSave)
                        saveState.MarkEventExecuted(eventId);
                    GameSaveCommitCoordinator.Publish(() => DialogueEventBus.Raise(dialogueEvent));
                }
                additionalEffect?.Invoke();
                return true;
            }, completesDialogue);
        }

        private bool CommitDialogueEffects(string sourceId, Func<bool> apply, bool completesDialogue = false)
        {
            if (completesDialogue && storyCompletion != null)
            {
                bool committed = saveState != null && storyCompletion(apply);
                LastCommitError = committed ? null : storyCompletionError?.Invoke() ?? "Story dialogue could not be saved.";
                return committed;
            }
            var session = FindFirstObjectByType<GameSaveSession>();
            var rewards = FindFirstObjectByType<QuestRewardCoordinator>();
            var owners = new IGameSaveParticipant[] { saveState,
                FindFirstObjectByType<GameProgressSaveComponent>(), FindFirstObjectByType<QuestLogSaveComponent>(),
                FindFirstObjectByType<InventorySaveComponent>(), FindFirstObjectByType<PartyRosterComponent>(),
                FindFirstObjectByType<WorldEnvironmentSaveComponent>(), FindFirstObjectByType<StoryFlowStateSaveComponent>(),
                FindFirstObjectByType<InvestigationStateSaveComponent>() };
            string error = null;
            if (storyCompletion != null && CombatController.IsCombatActive)
            {
                bool staged = saveState != null && GameSaveCommitCoordinator.TryStageDuringCombat(session,
                    FindFirstObjectByType<CombatController>(), owners, apply, out error);
                LastCommitError = staged ? null : error ?? "Dialogue save state is missing.";
                return staged;
            }
            bool succeeded = saveState != null && GameSaveCommitCoordinator.TryExecute(session,
                "dialogue." + activeDialogue.ConversationId + "." + sourceId, owners,
                () => apply() && (rewards == null ||
                    rewards.ApplyPendingRewardsForCommit(new List<QuestRewardGrantResult>())),
                out error, savingOwner: storyCompletion != null ? this : null, recordReceipt: false);
            LastCommitError = saveState == null ? "Dialogue save state is missing." : error;
            return succeeded;
        }

        private bool ExecuteEvent(DialogueEventData dialogueEvent)
        {
            switch (dialogueEvent.type)
            {
                case DialogueEventType.Signal:
                    return true;
                case DialogueEventType.UnlockFlag:
                    GameProgressSaveComponent progress =
                        FindFirstObjectByType<GameProgressSaveComponent>(
                            FindObjectsInactive.Include);
                    if (progress == null ||
                        string.IsNullOrWhiteSpace(dialogueEvent.key))
                    {
                        return false;
                    }
                    progress.UnlockFlag(dialogueEvent.key);
                    return progress.HasFlag(dialogueEvent.key);
                case DialogueEventType.SetVariable:
                    if (saveState == null ||
                        string.IsNullOrWhiteSpace(dialogueEvent.key))
                    {
                        return false;
                    }
                    saveState.SetVariable(
                        dialogueEvent.key,
                        dialogueEvent.value);
                    return string.Equals(
                        saveState.GetVariable(dialogueEvent.key),
                        dialogueEvent.value ?? string.Empty,
                        StringComparison.Ordinal);
                case DialogueEventType.GiveItem:
                    InventorySaveComponent inventory =
                        FindFirstObjectByType<InventorySaveComponent>(
                            FindObjectsInactive.Include);
                    if (inventory == null || !inventory.TryGrantReward(
                            dialogueEvent.key,
                            Mathf.Max(1, dialogueEvent.amount),
                            out int obtained,
                            out _)) return false;
                    if (obtained > 0) FindFirstObjectByType<QuestLogSaveComponent>()?.ApplyObjectiveEvent(
                        QuestObjectiveKind.ObtainItem, dialogueEvent.key, obtained);
                    return true;
                case DialogueEventType.SetQuestState:
                    var questLog = FindFirstObjectByType<QuestLogSaveComponent>(FindObjectsInactive.Include);
                    return questLog?.FindDefinition(dialogueEvent.key) != null &&
                        questLog.SetQuestState(dialogueEvent.key, dialogueEvent.questState);
                case DialogueEventType.TrackQuest:
                    return FindFirstObjectByType<QuestLogSaveComponent>(
                        FindObjectsInactive.Include)?.TrackQuest(
                        dialogueEvent.key) == true;
                case DialogueEventType.AddQuestObjectiveProgress:
                    return FindFirstObjectByType<QuestLogSaveComponent>(
                        FindObjectsInactive.Include)?.AddObjectiveProgress(
                        dialogueEvent.key,
                        dialogueEvent.value,
                        Mathf.Max(1, dialogueEvent.amount)) == true;
                case DialogueEventType.RecruitPartyMember:
                    bool addToActiveParty =
                        !bool.TryParse(
                            dialogueEvent.value,
                            out bool parsedAddToActiveParty) ||
                        parsedAddToActiveParty;
                    return FindFirstObjectByType<PartyRosterComponent>(
                        FindObjectsInactive.Include)?.Recruit(
                        dialogueEvent.key,
                        Mathf.Max(1, dialogueEvent.amount),
                        addToActiveParty) == true;
                case DialogueEventType.SetPartyMemberAvailability:
                    return bool.TryParse(
                            dialogueEvent.value,
                            out bool available) &&
                        FindFirstObjectByType<PartyRosterComponent>(
                            FindObjectsInactive.Include)
                            ?.SetMemberAvailability(
                                dialogueEvent.key,
                                available) == true;
                case DialogueEventType.BeginStoryDay:
                    return FindFirstObjectByType<WorldEnvironmentController>(
                        FindObjectsInactive.Include)?.BeginDay(
                        dialogueEvent.key) == true;
                case DialogueEventType.SetWeatherOverride:
                    return FindFirstObjectByType<WorldEnvironmentController>(
                        FindObjectsInactive.Include)?.SetWeatherOverride(
                        dialogueEvent.key) == true;
                case DialogueEventType.ClearWeatherOverride:
                    WorldEnvironmentController environment =
                        FindFirstObjectByType<WorldEnvironmentController>(
                            FindObjectsInactive.Include);
                    if (environment == null)
                    {
                        return false;
                    }
                    environment.ClearWeatherOverride();
                    return true;
                case DialogueEventType.BeginStorySequence:
                    return StoryFlowController.Instance != null &&
                        StoryFlowController.Instance.BeginSequenceForCommit(dialogueEvent.key);
                case DialogueEventType.DiscoverInvestigationClue:
                    InvestigationStateSaveComponent investigation =
                        FindFirstObjectByType<
                            InvestigationStateSaveComponent>(
                                FindObjectsInactive.Include);
                    if (investigation == null ||
                        string.IsNullOrWhiteSpace(dialogueEvent.key) ||
                        string.IsNullOrWhiteSpace(dialogueEvent.value))
                    {
                        return false;
                    }
                    bool discovered = investigation.DiscoverClue(
                        dialogueEvent.key,
                        dialogueEvent.value);
                    if (discovered)
                    {
                        FindFirstObjectByType<QuestLogSaveComponent>(
                            FindObjectsInactive.Include)
                            ?.ApplyObjectiveEvent(
                                QuestObjectiveKind.DiscoverClue,
                                WorldClueInteractable
                                    .BuildObjectiveTarget(
                                        dialogueEvent.key,
                                        dialogueEvent.value));
                    }
                    return discovered ||
                        investigation.IsClueDiscovered(
                            dialogueEvent.key,
                            dialogueEvent.value);
                default:
                    return false;
            }
        }

        private void AppendLog(DialogueSpeakerProfile speaker, LocalizedDialogueText text, bool isChoice)
        {
            if (text == null || text.IsEmpty)
            {
                return;
            }

            logEntries.Add(new LogEntry { speaker = speaker, text = text, isChoice = isChoice });
            if (logOpen)
            {
                RefreshLogView();
            }
        }

        private string BuildLogText()
        {
            var builder = new StringBuilder();
            for (int i = 0; i < logEntries.Count; i++)
            {
                LogEntry entry = logEntries[i];
                if (i > 0)
                {
                    builder.AppendLine().AppendLine();
                }
                string speaker = ResolveSpeakerName(entry.speaker);
                if (!string.IsNullOrEmpty(speaker))
                {
                    builder.Append(speaker).AppendLine();
                }
                if (entry.isChoice)
                {
                    builder.Append("> ");
                }
                builder.Append(entry.text?.Resolve() ?? string.Empty);
            }
            return builder.ToString();
        }

        private void RefreshLogView()
        {
            sceneView.SetLogVisible(
                true,
                DialogueLocalization.ResolveUi("dialogue.log.title", "Conversation log", "Registro conversazione"),
                DialogueLocalization.ResolveUi("dialogue.log.close", "Close", "Chiudi"),
                BuildLogText());
            Select(sceneView.CloseLogButton?.gameObject);
        }

        private void RefreshToolLabels()
        {
            string autoLabel = DialogueLocalization.ResolveUi("dialogue.autoplay.label", "Auto advance", "Avanzamento automatico");
            string fastLabel = DialogueLocalization.ResolveUi("dialogue.fast.label", "Fast forward", "Avanti veloce");
            string logLabel = DialogueLocalization.ResolveUi("dialogue.log.label", "Log", "Registro");
            sceneView.SetToolLabels(autoLabel, fastLabel, logLabel);
            sceneView.SetToolStates(autoPlayEnabled, fastForwardEnabled);
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (activeDialogue == null)
            {
                return;
            }

            RefreshToolLabels();
            if (pendingCommitRetry != null)
            {
                RenderCommitFailure();
            }
            else if (completionMessageIndex >= 0)
            {
                PresentCompletionMessage();
            }
            else if (waitingForChoice)
            {
                PresentChoiceNode(currentNode, false);
            }
            else if (currentNode != null && currentNode.type == DialogueNodeType.Line)
            {
                bool wasComplete = lineComplete;
                float progress = currentLine.Length > 0 ? visibleCharacters / currentLine.Length : 1f;
                currentLine = currentNode.text?.Resolve() ?? string.Empty;
                visibleCharacters = wasComplete ? currentLine.Length : Mathf.Clamp01(progress) * currentLine.Length;
                lineComplete = wasComplete || currentLine.Length == 0;
                int visibleCount = lineComplete ? currentLine.Length : Mathf.Clamp(Mathf.FloorToInt(visibleCharacters), 0, currentLine.Length);
                sceneView.SetDialogueText(ResolveSpeakerName(currentNode.speaker), currentLine.Substring(0, visibleCount));
            }
            if (logOpen)
            {
                RefreshLogView();
            }
        }

        private string ResolveSpeakerName(DialogueSpeakerProfile speaker)
        {
            if (speaker != null)
            {
                return speaker.DisplayName?.Resolve() ?? string.Empty;
            }
            return string.Empty;
        }

        private bool IsProgressionBlocked()
        {
            if (presentingBackdrop || (CombatController.IsCombatActive &&
                (storyCompletion == null || !CombatController.IsNarrativePresentationActive)) ||
                LoadingScreen.IsLoading ||
                CheatConsole.IsOpen ||
                NarrativeSlideshowController.IsPlaying || IsSaveContextBlocked())
            {
                return true;
            }
            return IsPresentationPaused();
        }

        private bool IsSaveContextBlocked()
        {
            if (completionMessageIndex >= 0) return false;
            var session = FindFirstObjectByType<GameSaveSession>();
            UnityEngine.Object owner = storyCompletion == null ? null :
                CombatController.IsNarrativePresentationActive
                    ? FindFirstObjectByType<CombatController>() : this;
            return session != null && !session.CanCommit(owner);
        }

        private bool IsPresentationPaused()
        {
            if (LoadingScreen.IsLoading || CheatConsole.IsOpen) return true;
            if (pauseMenu == null)
            {
                pauseMenu = FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            }
            return pauseMenu != null && pauseMenu.IsPaused;
        }

        private void ResolveInputAction()
        {
            InputActionMap playerMap = InputSystem.actions?.FindActionMap("Player", false);
            interactAction = playerMap?.FindAction("Interact", false);
            autoPlayAction = playerMap?.FindAction("DialogueAuto", false);
            fastForwardAction = playerMap?.FindAction("DialogueFastForward", false);
            logAction = playerMap?.FindAction("DialogueLog", false);
        }

        private bool WasAdvancePressedThisFrame()
        {
            if (interactAction != null) return interactAction.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        private bool IsAdvanceInputHeld()
        {
            if (interactAction != null) return interactAction.IsPressed();
            if (Keyboard.current != null && Keyboard.current.eKey.isPressed)
            {
                return true;
            }
            return Gamepad.current != null && Gamepad.current.buttonNorth.isPressed;
        }

        private bool CanAcceptWorldInteraction()
        {
            if (activeDialogue != null ||
                CombatController.IsCombatActive ||
                InvestigationController.IsOpen ||
                NarrativeSlideshowController.IsPlaying)
            {
                return false;
            }

            if (waitForInteractionRelease)
            {
                if (IsAdvanceInputHeld())
                {
                    return false;
                }
                waitForInteractionRelease = false;
            }

            return Time.unscaledTime >= interactionBlockedUntil;
        }

        private void WireButtons()
        {
            if (buttonsWired || sceneView == null)
            {
                return;
            }

            buttonsWired = true;
            sceneView.AdvanceButton.onClick.AddListener(HandleAdvanceButton);
            sceneView.AutoPlayButton.onClick.AddListener(ToggleAutoPlay);
            sceneView.FastForwardButton.onClick.AddListener(ToggleFastForward);
            sceneView.LogButton.onClick.AddListener(OpenLog);
            sceneView.CloseLogButton.onClick.AddListener(CloseLog);
        }

        private void HandleAdvanceButton()
        {
            UIAudioService.Play(UISound.Submit);
            AdvanceDialogue();
        }

        private void RestoreDialogueSelection()
        {
            if (logOpen)
            {
                Select(sceneView.CloseLogButton?.gameObject);
            }
            else if (pendingCommitRetry == null && waitingForChoice && VisibleChoiceCount > 0)
            {
                Select(sceneView.Choices[0].Button?.gameObject);
                PreviewChoice(0);
            }
            else
            {
                Select(sceneView.AdvanceButton?.gameObject);
            }
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null && target != null && target.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(target);
            }
        }
    }
}
