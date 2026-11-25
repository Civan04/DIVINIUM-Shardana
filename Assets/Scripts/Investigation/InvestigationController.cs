using System;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Investigation
{
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class InvestigationController : MonoBehaviour
    {
        private const string PrefabResourcePath =
            "UI/InvestigationBoard";

        private static InvestigationController instance;
        private static int backInputConsumedFrame = -1;

        [SerializeField] private InvestigationView sceneView;
        [SerializeField] private InvestigationStateSaveComponent state;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private QuestLogSaveComponent quests;
        [SerializeField] private GameSaveSession saveSession;

        private readonly List<InvestigationListButtonView> clueRows =
            new List<InvestigationListButtonView>();
        private readonly List<InvestigationListButtonView>
            hypothesisRows =
                new List<InvestigationListButtonView>();
        private InvestigationCaseDefinition activeCase;
        private InvestigationClueDefinition selectedClue;
        private GameObject boardOwner;
        private string feedback = string.Empty;
        private bool feedbackIsError;
        private bool buttonsWired;

        public static bool IsOpen =>
            instance != null && instance.activeCase != null;
        public static bool CanOpenFromInteraction =>
            !IsOpen &&
            !CombatController.IsCombatActive &&
            !DialogueController.IsDialogueActive &&
            !ShopController.IsOpen &&
            !GameMenuController.IsAnyOpen &&
            !NarrativeSlideshowController.IsPlaying &&
            !CheatConsole.IsOpen &&
            !LoadingScreen.IsLoading &&
            !GameplayTimeCoordinator.IsPaused;
        public InvestigationCaseDefinition ActiveCase => activeCase;
        public InvestigationView View => sceneView;
        public InvestigationStateSaveComponent State => state;
        public string SelectedClueId => selectedClue?.ClueId;
        public string Feedback => feedback;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
            backInputConsumedFrame = -1;
        }

        public static bool OpenCase(
            InvestigationCaseDefinition definition,
            GameObject owner = null)
        {
            if (definition == null || !CanOpenFromInteraction)
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }
            InvestigationController controller = EnsureInstance();
            return controller != null &&
                controller.Open(definition, owner);
        }

        public static bool TryHandleBackInput()
        {
            if (backInputConsumedFrame == Time.frameCount)
            {
                return true;
            }
            if (!IsOpen)
            {
                return false;
            }
            backInputConsumedFrame = Time.frameCount;
            instance.CloseBoard();
            return true;
        }

        private static InvestigationController EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }
            instance = FindFirstObjectByType<InvestigationController>(
                FindObjectsInactive.Include);
            if (instance != null)
            {
                return instance;
            }

            GameObject prefab = Resources.Load<GameObject>(
                PrefabResourcePath);
            if (prefab == null ||
                prefab.GetComponent<InvestigationController>() == null)
            {
                Debug.LogError(
                    "Investigation board prefab is missing from Resources/" +
                    PrefabResourcePath + ".");
                return null;
            }
            GameObject root = Instantiate(prefab);
            root.name = "Investigation Board";
            instance = root.GetComponent<InvestigationController>();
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
            sceneView ??= GetComponentInChildren<InvestigationView>(true);
            ResolveSceneReferences();
            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError(
                    "InvestigationController requires a configured InvestigationView.",
                    this);
                enabled = false;
                return;
            }
            WireButtons();
            sceneView.clueTemplate.gameObject.SetActive(false);
            sceneView.hypothesisTemplate.gameObject.SetActive(false);
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged +=
                HandleLocaleChanged;
            SubscribeToState();
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -=
                HandleLocaleChanged;
            UnsubscribeFromState();
            CloseBoard(false);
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
            if (activeCase == null)
            {
                return;
            }
            bool keyboardBack = Keyboard.current != null &&
                Keyboard.current.escapeKey.wasPressedThisFrame;
            bool controllerBack = Gamepad.current != null &&
                Gamepad.current.buttonEast.wasPressedThisFrame;
            if (keyboardBack || controllerBack)
            {
                TryHandleBackInput();
            }
        }

        public void Configure(
            InvestigationView configuredView,
            InvestigationStateSaveComponent configuredState,
            GameProgressSaveComponent configuredProgress,
            QuestLogSaveComponent configuredQuests,
            GameSaveSession configuredSaveSession)
        {
            UnsubscribeFromState();
            sceneView = configuredView;
            state = configuredState;
            progress = configuredProgress;
            quests = configuredQuests;
            saveSession = configuredSaveSession;
            SubscribeToState();
        }

        public bool Open(
            InvestigationCaseDefinition definition,
            GameObject owner = null)
        {
            if (!enabled || activeCase != null || definition == null)
            {
                return false;
            }
            if (!definition.IsValid(out string error))
            {
                Debug.LogError(
                    "Cannot open investigation case: " + error,
                    definition);
                UIAudioService.Play(UISound.Error);
                return false;
            }
            ResolveSceneReferences();
            if (state == null)
            {
                Debug.LogError(
                    "InvestigationStateSaveComponent is missing.",
                    this);
                UIAudioService.Play(UISound.Error);
                return false;
            }

            activeCase = definition;
            boardOwner = owner;
            selectedClue = FirstDiscoveredClue() ??
                (definition.Clues.Count > 0
                    ? definition.Clues[0]
                    : null);
            feedback = string.Empty;
            feedbackIsError = false;
            saveSession?.SuspendSaving(this);
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            sceneView.SetVisibleImmediate(true);
            RefreshAll();
            SelectFirstAvailableControl();
            UIAudioService.Play(UISound.Submit);
            return true;
        }

        public void CloseBoard()
        {
            CloseBoard(true);
        }

        public void SelectClue(string clueId)
        {
            InvestigationClueDefinition clue =
                activeCase?.FindClue(clueId);
            if (clue == null)
            {
                return;
            }
            selectedClue = clue;
            feedback = string.Empty;
            RefreshClues();
            RefreshClueDetail();
            UIAudioService.Play(UISound.Hover);
        }

        public bool SelectHypothesis(string hypothesisId)
        {
            InvestigationHypothesisDefinition hypothesis =
                activeCase?.FindHypothesis(hypothesisId);
            if (hypothesis == null ||
                !CanTestHypothesis(hypothesis))
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }

            feedback = hypothesis.ResultFeedback?.Resolve() ??
                string.Empty;
            feedbackIsError = !hypothesis.Correct;
            if (!hypothesis.Correct)
            {
                state.RejectHypothesis(
                    activeCase.CaseId,
                    hypothesis.HypothesisId);
                RefreshHypotheses();
                RefreshFeedback();
                UIAudioService.Play(UISound.Error);
                SelectFirstAvailableControl();
                return false;
            }

            CompleteActiveCase();
            return true;
        }

        private void CompleteActiveCase()
        {
            InvestigationCaseDefinition completedCase = activeCase;
            bool newlyCompleted = state.CompleteCase(
                completedCase.CaseId);
            for (int i = 0;
                 i < completedCase.UnlockFlags.Count;
                 i++)
            {
                progress?.UnlockFlag(completedCase.UnlockFlags[i]);
            }
            quests?.ApplyObjectiveEvent(
                QuestObjectiveKind.CompleteInvestigation,
                completedCase.CaseId);

            string sequenceId = completedCase.StartStorySequenceId;
            bool shouldSave = completedCase.AutoSaveOnComplete;
            CloseBoard(false);
            if (shouldSave)
            {
                saveSession?.SaveNow();
            }
            if (!string.IsNullOrWhiteSpace(sequenceId))
            {
                StoryFlowController.TryStartSequence(sequenceId);
            }
            if (newlyCompleted)
            {
                UIAudioService.Play(UISound.Submit);
            }
        }

        private void CloseBoard(bool playSound)
        {
            if (activeCase == null)
            {
                CursorStateCoordinator.Release(this);
                return;
            }
            activeCase = null;
            selectedClue = null;
            boardOwner = null;
            feedback = string.Empty;
            ClearRows(clueRows);
            ClearRows(hypothesisRows);
            sceneView?.SetVisibleImmediate(false);
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
            saveSession?.ResumeSaving(this);
            if (playSound)
            {
                UIAudioService.Play(UISound.Back);
            }
        }

        private void RefreshAll()
        {
            if (activeCase == null || sceneView == null)
            {
                return;
            }
            bool completed = state.IsCaseCompleted(activeCase.CaseId);
            sceneView.screenTitleText.text =
                InvestigationLocalization.Get(
                    "board.title",
                    "Investigation",
                    "Indagine");
            sceneView.caseTitleText.text =
                activeCase.DisplayName?.Resolve() ?? activeCase.CaseId;
            sceneView.caseDescriptionText.text =
                activeCase.Description?.Resolve() ?? string.Empty;
            sceneView.caseStatusText.text = completed
                ? InvestigationLocalization.Get(
                    "case.completed",
                    "CASE CLOSED",
                    "CASO CHIUSO")
                : InvestigationLocalization.Get(
                    "case.open",
                    "OPEN CASE",
                    "CASO APERTO");
            sceneView.cluesTitleText.text =
                InvestigationLocalization.Get(
                    "board.clues",
                    "Evidence",
                    "Indizi");
            sceneView.clueDetailTitleText.text =
                InvestigationLocalization.Get(
                    "board.clue_detail",
                    "Evidence record",
                    "Scheda indizio");
            sceneView.hypothesesTitleText.text =
                InvestigationLocalization.Get(
                    "board.hypotheses",
                    "Deductions",
                    "Deduzioni");
            sceneView.hypothesesHelpText.text = completed
                ? InvestigationLocalization.Get(
                    "board.review_help",
                    "Review the evidence gathered for this case.",
                    "Rivedi gli indizi raccolti per questo caso.")
                : InvestigationLocalization.Get(
                    "board.hypothesis_help",
                    "Gather the required evidence before testing a deduction.",
                    "Raccogli gli indizi richiesti prima di verificare una deduzione.");
            sceneView.closeButtonLabel.text =
                InvestigationLocalization.Get(
                    "board.close",
                    "Close",
                    "Chiudi");
            RefreshClues();
            RefreshClueDetail();
            RefreshHypotheses();
            RefreshFeedback();
            StabilizeDynamicLayout();
        }

        private void StabilizeDynamicLayout()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                sceneView.clueContent);
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                sceneView.hypothesisContent);
            Canvas.ForceUpdateCanvases();
        }

        private void RefreshClues()
        {
            ClearRows(clueRows);
            if (activeCase == null)
            {
                return;
            }
            for (int i = 0; i < activeCase.Clues.Count; i++)
            {
                InvestigationClueDefinition clue = activeCase.Clues[i];
                if (clue == null)
                {
                    continue;
                }
                bool discovered = state.IsClueDiscovered(
                    activeCase.CaseId,
                    clue.ClueId);
                InvestigationClueDefinition boundClue = clue;
                InvestigationListButtonView row = Instantiate(
                    sceneView.clueTemplate,
                    sceneView.clueContent);
                row.name = "Clue " + clue.ClueId;
                row.gameObject.SetActive(true);
                row.Bind(
                    clue.ClueId,
                    discovered
                        ? clue.DisplayName?.Resolve() ?? clue.ClueId
                        : InvestigationLocalization.Get(
                            "clue.unknown",
                            "Unknown evidence",
                            "Indizio sconosciuto"),
                    discovered
                        ? clue.Source?.Resolve() ?? string.Empty
                        : InvestigationLocalization.Get(
                            "clue.searching",
                            "Not yet discovered",
                            "Non ancora scoperto"),
                    discovered
                        ? InvestigationLocalization.Get(
                            "clue.found",
                            "FOUND",
                            "TROVATO")
                        : "?",
                    true,
                    clue == selectedClue,
                    () => SelectClue(boundClue.ClueId));
                clueRows.Add(row);
            }
        }

        private void RefreshClueDetail()
        {
            bool discovered = selectedClue != null &&
                state.IsClueDiscovered(
                    activeCase.CaseId,
                    selectedClue.ClueId);
            sceneView.clueNameText.text = discovered
                ? selectedClue.DisplayName?.Resolve() ??
                    selectedClue.ClueId
                : InvestigationLocalization.Get(
                    "clue.unknown",
                    "Unknown evidence",
                    "Indizio sconosciuto");
            sceneView.clueSourceText.text = discovered
                ? InvestigationLocalization.Get(
                    "clue.source",
                    "Source: {0}",
                    "Fonte: {0}",
                    selectedClue.Source?.Resolve() ?? string.Empty)
                : InvestigationLocalization.Get(
                    "clue.source_unknown",
                    "Source unavailable",
                    "Fonte non disponibile");
            sceneView.clueDescriptionText.text = discovered
                ? selectedClue.Description?.Resolve() ?? string.Empty
                : InvestigationLocalization.Get(
                    "clue.detail_unknown",
                    "Explore the area and interact with anything that may preserve a trace.",
                    "Esplora l'area e interagisci con ci\u00f2 che potrebbe conservare una traccia.");
        }

        private void RefreshHypotheses()
        {
            ClearRows(hypothesisRows);
            if (activeCase == null)
            {
                return;
            }
            bool completed = state.IsCaseCompleted(activeCase.CaseId);
            for (int i = 0;
                 i < activeCase.Hypotheses.Count;
                 i++)
            {
                InvestigationHypothesisDefinition hypothesis =
                    activeCase.Hypotheses[i];
                if (hypothesis == null)
                {
                    continue;
                }
                bool rejected = state.IsHypothesisRejected(
                    activeCase.CaseId,
                    hypothesis.HypothesisId);
                bool hasEvidence = HasRequiredClues(hypothesis);
                bool interactable =
                    !completed && !rejected && hasEvidence;
                InvestigationHypothesisDefinition boundHypothesis =
                    hypothesis;
                InvestigationListButtonView row = Instantiate(
                    sceneView.hypothesisTemplate,
                    sceneView.hypothesisContent);
                row.name = "Hypothesis " + hypothesis.HypothesisId;
                row.gameObject.SetActive(true);
                row.Bind(
                    hypothesis.HypothesisId,
                    hypothesis.DisplayName?.Resolve() ??
                        hypothesis.HypothesisId,
                    hypothesis.Statement?.Resolve() ?? string.Empty,
                    ResolveHypothesisStatus(
                        completed,
                        rejected,
                        hasEvidence,
                        hypothesis.Correct),
                    interactable,
                    false,
                    () => SelectHypothesis(
                        boundHypothesis.HypothesisId));
                hypothesisRows.Add(row);
            }
        }

        private string ResolveHypothesisStatus(
            bool completed,
            bool rejected,
            bool hasEvidence,
            bool correct)
        {
            if (completed)
            {
                return correct
                    ? InvestigationLocalization.Get(
                        "hypothesis.confirmed",
                        "CONFIRMED",
                        "CONFERMATA")
                    : InvestigationLocalization.Get(
                        "hypothesis.dismissed",
                        "DISMISSED",
                        "SCARTATA");
            }
            if (rejected)
            {
                return InvestigationLocalization.Get(
                    "hypothesis.rejected",
                    "REJECTED",
                    "RESPINTA");
            }
            return hasEvidence
                ? InvestigationLocalization.Get(
                    "hypothesis.ready",
                    "TEST",
                    "VERIFICA")
                : InvestigationLocalization.Get(
                    "hypothesis.locked",
                    "MORE EVIDENCE",
                    "SERVONO INDIZI");
        }

        private void RefreshFeedback()
        {
            sceneView.feedbackText.text = feedback;
            sceneView.feedbackText.color = feedbackIsError
                ? new Color(0.86f, 0.34f, 0.26f, 1f)
                : DiviniumUiPalette.NaturalAccent(sceneView);
        }

        private bool CanTestHypothesis(
            InvestigationHypothesisDefinition hypothesis)
        {
            return hypothesis != null &&
                activeCase != null &&
                !state.IsCaseCompleted(activeCase.CaseId) &&
                !state.IsHypothesisRejected(
                    activeCase.CaseId,
                    hypothesis.HypothesisId) &&
                HasRequiredClues(hypothesis);
        }

        private bool HasRequiredClues(
            InvestigationHypothesisDefinition hypothesis)
        {
            for (int i = 0;
                 i < hypothesis.RequiredClueIds.Count;
                 i++)
            {
                if (!state.IsClueDiscovered(
                        activeCase.CaseId,
                        hypothesis.RequiredClueIds[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private InvestigationClueDefinition FirstDiscoveredClue()
        {
            for (int i = 0; i < activeCase.Clues.Count; i++)
            {
                InvestigationClueDefinition clue = activeCase.Clues[i];
                if (clue != null && state.IsClueDiscovered(
                        activeCase.CaseId,
                        clue.ClueId))
                {
                    return clue;
                }
            }
            return null;
        }

        private void ResolveSceneReferences()
        {
            InvestigationStateSaveComponent resolvedState =
                FindFirstObjectByType<InvestigationStateSaveComponent>(
                    FindObjectsInactive.Include);
            if (resolvedState != null && resolvedState != state)
            {
                UnsubscribeFromState();
                state = resolvedState;
                SubscribeToState();
            }
            progress = FindFirstObjectByType<GameProgressSaveComponent>(
                FindObjectsInactive.Include) ?? progress;
            quests = FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include) ?? quests;
            saveSession = FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include) ?? saveSession;
        }

        private void SubscribeToState()
        {
            if (state == null)
            {
                return;
            }
            state.Changed -= HandleStateChanged;
            state.Changed += HandleStateChanged;
        }

        private void UnsubscribeFromState()
        {
            if (state != null)
            {
                state.Changed -= HandleStateChanged;
            }
        }

        private void HandleStateChanged()
        {
            if (activeCase != null)
            {
                RefreshAll();
            }
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (activeCase != null)
            {
                RefreshAll();
            }
        }

        private void WireButtons()
        {
            if (buttonsWired || sceneView == null)
            {
                return;
            }
            buttonsWired = true;
            sceneView.closeButton.onClick.AddListener(CloseBoard);
        }

        private void SelectFirstAvailableControl()
        {
            for (int i = 0; i < hypothesisRows.Count; i++)
            {
                if (hypothesisRows[i] != null &&
                    hypothesisRows[i].button.interactable)
                {
                    Select(hypothesisRows[i].button.gameObject);
                    return;
                }
            }
            if (clueRows.Count > 0 && clueRows[0] != null)
            {
                Select(clueRows[0].button.gameObject);
                return;
            }
            Select(sceneView.closeButton.gameObject);
        }

        private static void ClearRows(
            List<InvestigationListButtonView> rows)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null)
                {
                    rows[i].gameObject.SetActive(false);
                    Destroy(rows[i].gameObject);
                }
            }
            rows.Clear();
        }

        private static void Select(GameObject target)
        {
            if (target != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }
    }
}
