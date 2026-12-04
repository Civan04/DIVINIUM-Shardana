using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DiviniumShardana.Audio;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.GameData;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DefaultExecutionOrder(-8)]
    [DisallowMultipleComponent]
    public sealed class CombatController : MonoBehaviour
    {
        private const string LocalizationTable = "UI_Combat";
        private const int MaximumLogLines = 80;

        private enum SelectionMode
        {
            None,
            Commands,
            Techniques,
            Items,
            Reserves,
            Targets,
            Resolving,
            Result
        }

        private static CombatController instance;
        private Color PartyAccent =>
            DiviniumUiPalette.NaturalAccent(sceneView);
        private Color EnemyAccent =>
            DiviniumUiPalette.Bronze(sceneView);

        [Header("Scene-Driven UI")]
        [SerializeField] private CombatView sceneView;
        [SerializeField] private CombatWorldStage worldStage;

        [Header("Gameplay References")]
        [SerializeField] private CombatBalanceProfile balanceProfile;
        [SerializeField] private CombatContentCatalog contentCatalog;
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private QuestLogSaveComponent questLog;
        [SerializeField] private QuestRewardCoordinator questRewards;
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private GameOverController gameOver;

        [Header("Audio")]
        [SerializeField] private CombatMusicPlayer musicPlayer;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float actionPresentationDelay = 0.42f;

        private readonly List<CombatOptionButtonView> optionViews =
            new List<CombatOptionButtonView>();
        private readonly List<CombatantCardView> combatantCards =
            new List<CombatantCardView>();
        private readonly List<string> logLines = new List<string>();
        private readonly List<ICombatNarrativeHandler> narrativeHandlers =
            new List<ICombatNarrativeHandler>();
        private readonly List<CombatActionSelection> rememberedPlayerActions =
            new List<CombatActionSelection>();
        private readonly Dictionary<string, string> rememberedTargetIds =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private CombatSession session;
        private CombatOutcomeCommitResult committedResult;
        private EncounterDefinition activeEncounter;
        private GameObject encounterSource;
        private SelectionMode selectionMode;
        private CombatCommandType pendingCommand;
        private TechniqueDefinition pendingTechnique;
        private ConsumableItemDefinition pendingItem;
        private Coroutine resolutionCoroutine;
        private Coroutine closingCoroutine;
        private bool outcomeCommitted;
        private bool awaitingScriptedOutcome;
        private bool narrativePresentationActive;
        private string pendingCompletionSequenceId;
        private bool combatLogOpen;
        private bool actionMenuOpen;
        private int optionsVersion;
        private int lastOptionSubmitFrame = -1;
        private bool submitReleaseRequired;
        private Button rememberedCommandButton;
        private Button inspectionReturnButton;
        private Button lastFocusedOption;
        private float inspectionReturnScroll;
        private string inspectedRuntimeId;
        private CombatPanelPage inspectionReturnPage;
        private string targetReturnTitle;
        private float targetReturnScroll;
        private string targetPromptBase;
        private int lastUiScreenWidth = -1;
        private int lastUiScreenHeight = -1;
        private Vector2 lastBattlefieldSize;
        private Vector2 lastOptionViewportSize;
        private int handledBackInputFrame = -1;
        private bool tutorialLayoutAdjusted;
        private HorizontalWrapMode originalInstructionOverflow;
        private float originalInstructionHeight;

        public static bool IsCombatActive =>
            instance != null &&
            instance.session != null &&
            instance.session.Phase != CombatPhase.Inactive;
        public static bool IsNarrativePresentationActive => IsCombatActive && instance.narrativePresentationActive;

        public static bool CanStartFromInteraction =>
            instance != null &&
            instance.enabled &&
            !IsCombatActive &&
            !GameplayTimeCoordinator.IsPaused &&
            !DialogueController.IsDialogueActive &&
            !GameMenuController.IsAnyOpen &&
            !CheatConsole.IsOpen &&
            !LoadingScreen.IsLoading;

        public CombatSession Session => session;
        public CombatOutcomeCommitResult LastOutcomeResult => committedResult;
        public CombatContentCatalog ContentCatalog => contentCatalog;
        public CombatView View => sceneView;
        public CombatWorldStage WorldStage => worldStage;
        public CombatMusicPlayer MusicPlayer => musicPlayer;
        public string CurrentSelectionMode => selectionMode.ToString();
        public bool IsCombatLogOpen => combatLogOpen;
        public bool IsActionMenuOpen => actionMenuOpen;
        public float ActionPresentationDelay
        {
            get => actionPresentationDelay;
            set => actionPresentationDelay = Mathf.Max(0f, value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static bool TryStartEncounter(
            EncounterDefinition encounter,
            GameObject source = null)
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            }
            return instance != null && instance.StartEncounter(encounter, source);
        }

        public static bool TryStartEncounter(
            string encounterId,
            GameObject source = null)
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            }
            EncounterDefinition encounter =
                instance?.contentCatalog?.FindEncounter(encounterId);
            return encounter != null &&
                instance.StartEncounter(encounter, source);
        }

        public static bool TryHandleBackInput()
        {
            if (!IsCombatActive || DialogueController.IsDialogueActive)
            {
                return false;
            }
            if (instance.handledBackInputFrame == Time.frameCount)
            {
                return true;
            }
            instance.handledBackInputFrame = Time.frameCount;
            instance.HandleBackInput();
            return true;
        }

        public void Configure(
            CombatView configuredView,
            CombatBalanceProfile configuredBalance,
            CombatContentCatalog configuredContent = null,
            PartyRosterComponent configuredParty = null,
            InventorySaveComponent configuredInventory = null,
            QuestLogSaveComponent configuredQuestLog = null,
            QuestRewardCoordinator configuredQuestRewards = null,
            GameSaveSession configuredSaveSession = null,
            GameOverController configuredGameOver = null,
            GameProgressSaveComponent configuredProgress = null,
            CombatMusicPlayer configuredMusicPlayer = null)
        {
            sceneView = configuredView;
            balanceProfile = configuredBalance;
            contentCatalog = configuredContent;
            party = configuredParty;
            inventory = configuredInventory;
            questLog = configuredQuestLog;
            questRewards = configuredQuestRewards;
            saveSession = configuredSaveSession;
            gameOver = configuredGameOver;
            progress = configuredProgress;
            musicPlayer = configuredMusicPlayer;
        }

        public void ConfigureGameOver(
            GameOverController configuredGameOver)
        {
            gameOver = configuredGameOver;
        }

        public void ConfigureMusicPlayer(
            CombatMusicPlayer configuredMusicPlayer)
        {
            musicPlayer = configuredMusicPlayer;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError(
                    "Gameplay contains more than one CombatController.",
                    this);
                enabled = false;
                return;
            }

            instance = this;
            sceneView ??= GetComponentInChildren<CombatView>(true);
            party ??= FindFirstObjectByType<PartyRosterComponent>(
                FindObjectsInactive.Include);
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
            questLog ??= FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
            questRewards ??= FindFirstObjectByType<QuestRewardCoordinator>(
                FindObjectsInactive.Include);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            gameOver ??= FindFirstObjectByType<GameOverController>(
                FindObjectsInactive.Include);
            musicPlayer ??= GetComponent<CombatMusicPlayer>();
            EnsureEventSystem();

            if (sceneView == null || !sceneView.HasCoreReferences)
            {
                Debug.LogError(
                    "CombatController requires a fully configured CombatView.",
                    this);
                enabled = false;
                return;
            }
            if (balanceProfile == null ||
                contentCatalog == null ||
                party == null ||
                inventory == null)
            {
                Debug.LogError(
                    "CombatController requires balance, content, Party and Inventory references.",
                    this);
                enabled = false;
                return;
            }

            BindInterface();
            sceneView.combatantCardTemplate.gameObject.SetActive(false);
            sceneView.optionTemplate.gameObject.SetActive(false);
            sceneView.timelineItemTemplate.gameObject.SetActive(false);
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            musicPlayer?.StopImmediate();
            if (session != null)
            {
                CloseCombat(false);
            }
            CursorStateCoordinator.Release(this);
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
            if (submitReleaseRequired && !IsSubmitHeld()) submitReleaseRequired = false;
            if (session == null)
            {
                return;
            }

            if (lastUiScreenWidth != Screen.width ||
                lastUiScreenHeight != Screen.height || lastBattlefieldSize != sceneView.battlefieldBounds.rect.size ||
                lastOptionViewportSize != sceneView.optionsScrollRect.viewport.rect.size)
            {
                RefreshResponsiveOptionLayout();
                LayoutCombatants();
                lastBattlefieldSize = sceneView.battlefieldBounds.rect.size;
            }

            if (UIInputHints.CancelPressedThisFrame)
            {
                UIInputHints.ConsumeBackInput();
                TryHandleBackInput();
            }
        }

        public bool StartEncounter(
            EncounterDefinition encounter,
            GameObject source = null)
        {
            if (!CanStartFromInteraction || encounter == null)
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }
            if (!encounter.IsValid(out string encounterError))
            {
                Debug.LogError(
                    "Cannot start combat encounter: " + encounterError,
                    encounter);
                UIAudioService.Play(UISound.Error);
                return false;
            }

            if (!HasRequiredParty(encounter))
            {
                FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(encounter.RequiredPartyWarning.Resolve());
                UIAudioService.Play(UISound.Error);
                return false;
            }

            List<CombatantState> partyCombatants = BuildPartyCombatants();
            List<CombatantState> enemyCombatants = BuildEnemyCombatants(encounter);
            if (partyCombatants.Count == 0 ||
                enemyCombatants.Count == 0 ||
                !HasConsciousCombatant(partyCombatants))
            {
                Debug.LogError(
                    "Combat requires at least one conscious active party member and one enemy.",
                    this);
                UIAudioService.Play(UISound.Error);
                return false;
            }

            session = new CombatSession(
                balanceProfile,
                encounter.DeterministicSeed,
                contentCatalog,
                IsTechniqueUnlocked,
                item => inventory != null && inventory.HasItem(item.ItemId));
            session.Start(encounter, partyCombatants, enemyCombatants, BuildPartyCombatants(true));
            rememberedPlayerActions.Clear();
            rememberedTargetIds.Clear();
            activeEncounter = encounter;
            encounterSource = source;
            CollectNarrativeHandlers();
            NotifyNarrativeEncounterStarted();
            selectionMode = SelectionMode.None;
            outcomeCommitted = false;
            committedResult = null;
            lastOptionSubmitFrame = -1;
            submitReleaseRequired = IsSubmitHeld();
            logLines.Clear();

            GameplayTimeCoordinator.Pause(this);
            saveSession?.SuspendSaving(this);
            CursorStateCoordinator.RequestVisible(this);
            musicPlayer?.PlayEncounter(encounter, true);
            sceneView.SetVisibleImmediate(true);
            PrepareTutorialLayout();
            SetCombatLogOpen(GameSettingsStore.AutoOpenCombatLog, false);
            sceneView.resultRoot.SetActive(false);
            sceneView.selectionRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            RefreshResponsiveOptionLayout();
            AddLog(Localize(
                "log.encounter_started",
                "Combat begins: {0}.",
                "Inizia il combattimento: {0}.",
                encounter.DisplayName.Resolve()));
            for (int tutorialLine = 1; tutorialLine <= 3; tutorialLine++)
            {
                AddLog(GetTutorialText(tutorialLine, string.Empty));
            }
            RefreshStaticText();
            RefreshAllState();
            ShowCommands();
            Canvas.ForceUpdateCanvases();
            sceneView.presentationPlayer.PrepareForEncounter(
                combatantCards,
                actionPresentationDelay <= 0.02f,
                () =>
                {
                    EncounterCovered?.Invoke();
                    if (session != null && worldStage != null && worldStage.isActiveAndEnabled && worldStage.Begin(session, sceneView))
                    { sceneView.SetWorldStage(worldStage); LayoutCombatants(); }
                },source!=null?source.GetComponent<CombatEncounterEntrance>():null);
            UIAudioService.Play(UISound.Submit);
            return true;
        }

        public event Action EncounterCovered;

        public bool HasRequiredParty(EncounterDefinition encounter)
        {
            return encounter != null && party != null && encounter.AllowsParty(party.ActiveCharacterIds);
        }

        private void StartPreparedRound()
        {
            if (session == null ||
                session.Phase != CombatPhase.RoundPreview ||
                !session.CanConfirmRound() ||
                resolutionCoroutine != null)
            {
                return;
            }

            resolutionCoroutine = StartCoroutine(ResolveRoundRoutine());
        }

        public void UndoLastAction()
        {
            if (session == null ||
                selectionMode == SelectionMode.Resolving ||
                selectionMode == SelectionMode.Result)
            {
                return;
            }

            if (session.Phase == CombatPhase.RoundPreview)
            {
                session.ReturnToSelection();
            }
            if (!session.UndoLastPlayerAction())
            {
                SetWarning(Localize(
                    "warning.nothing_to_undo",
                    "There is no planned action to undo.",
                    "Non ci sono azioni pianificate da annullare."));
                UIAudioService.Play(UISound.Error);
                return;
            }

            UIAudioService.Play(UISound.Back);
            RefreshAllState();
            ShowCommands();
        }

        public void ToggleCombatLog()
        {
            if (session == null)
            {
                return;
            }

            SetCombatLogOpen(!combatLogOpen, true);
        }

        public void ContinueAfterResult()
        {
            if (awaitingScriptedOutcome)
            {
                ShowResult();
                return;
            }
            if (selectionMode == SelectionMode.Result && !outcomeCommitted)
            {
                ShowResult();
                if (!outcomeCommitted) return;
            }
            if (selectionMode == SelectionMode.Result &&
                closingCoroutine == null)
            {
                bool defeated =
                    session != null &&
                    session.Outcome == CombatOutcome.Defeat;
                closingCoroutine = StartCoroutine(
                    CloseAfterResultRoutine(defeated));
            }
        }

        public void ContinueAfterResultImmediate()
        {
            if (awaitingScriptedOutcome)
            {
                ShowResult();
                return;
            }
            if (selectionMode != SelectionMode.Result)
            {
                return;
            }
            if (!outcomeCommitted)
            {
                ShowResult();
                if (!outcomeCommitted) return;
            }

            bool defeated =
                session != null &&
                session.Outcome == CombatOutcome.Defeat;
            CompleteResultClose(defeated);
        }

        private IEnumerator CloseAfterResultRoutine(bool defeated)
        {
            if (sceneView?.presentationPlayer != null)
            {
                yield return sceneView.presentationPlayer.PlayClosing(() =>
                { worldStage?.End(); sceneView.SetWorldStage(null); });
            }

            closingCoroutine = null;
            CompleteResultClose(defeated);
        }

        private void CompleteResultClose(bool defeated)
        {
            CloseCombat(!defeated);
            if (!defeated)
            {
                return;
            }

            if (gameOver != null)
            {
                gameOver.ShowPrepared();
                return;
            }

            Debug.LogError(
                "Combat defeat requires a GameOverController.",
                this);
        }

        private void BindInterface()
        {
            if (sceneView.panels.inspectionView.switchButton != null)
                sceneView.panels.inspectionView.switchButton.onClick.AddListener(() =>
                    ShowReserves(session?.FindCombatant(inspectedRuntimeId)));
            sceneView.panels.inspectionView.closeButton.onClick.AddListener(HandleBackInput);
            sceneView.panels.targetBack.onClick.AddListener(HandleBackInput);
            sceneView.backButton.onClick.AddListener(HandleBackInput);
            sceneView.logToggleButton.onClick.AddListener(ToggleCombatLog);
            sceneView.resultContinueButton.onClick.AddListener(
                ContinueAfterResult);
        }

        private List<CombatantState> BuildPartyCombatants(bool reserve = false)
        {
            var combatants = new List<CombatantState>();
            IReadOnlyList<string> activeIds = reserve ? party.Members.Where(member => member.isAvailable &&
                !party.ActiveCharacterIds.Contains(member.characterId)).Select(member => member.characterId).ToArray() : party.ActiveCharacterIds;
            for (int i = 0;
                 i < activeIds.Count &&
                 combatants.Count < (reserve ? 8 - party.ActiveCharacterIds.Count : balanceProfile.MaximumCombatantsPerSide);
                 i++)
            {
                PartyMemberSaveData member = party.FindMember(activeIds[i]);
                CharacterDefinition definition = member != null
                    ? party.FindDefinition(member.characterId)
                    : null;
                if (member == null || definition == null || !member.isAvailable)
                {
                    continue;
                }

                CombatStatBlock stats = party.CalculateEffectiveStats(member);
                CombatantState combatant =
                    CombatantState.CreatePartyMember(
                    "party." + (reserve ? "reserve." : i + ".") + definition.CharacterId,
                    reserve ? -1 : i,
                    definition,
                    member.level,
                    stats,
                    Mathf.Clamp(member.currentHealth, 0, stats.maxHealth),
                    balanceProfile.BattleStartEnergy,
                    balanceProfile.MaximumEnergy,
                    member.equippedTalismanId,
                    party.FindTalismanDefinition(
                        member.equippedTalismanId));
                IReadOnlyList<PartyStatusSaveData> persistentStatuses =
                    party.GetPersistentStatuses(member.characterId);
                for (int statusIndex = 0;
                     statusIndex < persistentStatuses.Count;
                     statusIndex++)
                {
                    PartyStatusSaveData savedStatus =
                        persistentStatuses[statusIndex];
                    StatusDefinition statusDefinition =
                        contentCatalog?.FindStatus(savedStatus.statusId) ??
                        party.FindStatusDefinition(savedStatus.statusId);
                    if (statusDefinition == null ||
                        statusDefinition.Persistence !=
                        StatusPersistence.BetweenBattles)
                    {
                        continue;
                    }

                    int duration =
                        savedStatus.remainingRounds > 0
                            ? savedStatus.remainingRounds
                            : statusDefinition.DefaultDurationRounds;
                    combatant.AddStatus(
                        statusDefinition,
                        savedStatus.strength,
                        duration,
                        0,
                        "persistent." + statusDefinition.StatusId);
                }
                combatants.Add(combatant);
            }
            return combatants;
        }

        private List<CombatantState> BuildEnemyCombatants(
            EncounterDefinition encounter)
        {
            var combatants = new List<CombatantState>();
            int globalIndex = 0;
            for (int entryIndex = 0;
                 entryIndex < encounter.Enemies.Count &&
                 combatants.Count < balanceProfile.MaximumCombatantsPerSide;
                 entryIndex++)
            {
                EncounterEnemyEntry entry = encounter.Enemies[entryIndex];
                if (entry?.Enemy == null)
                {
                    continue;
                }
                for (int copy = 0;
                     copy < entry.Count &&
                     combatants.Count < balanceProfile.MaximumCombatantsPerSide;
                     copy++)
                {
                    string baseName = entry.Enemy.DisplayName.Resolve();
                    string displayName = encounter.TotalEnemyCount > 1
                        ? baseName + " " + (char)('A' + globalIndex)
                        : baseName;
                    combatants.Add(CombatantState.CreateEnemy(
                        "enemy." + globalIndex + "." + entry.Enemy.EnemyId,
                        displayName,
                        globalIndex,
                        entry.Enemy,
                        balanceProfile.BattleStartEnergy,
                        balanceProfile.MaximumEnergy));
                    globalIndex++;
                }
            }
            return combatants;
        }

        private void ShowCommands()
        {
            var actor = session?.GetNextUnplannedPartyCombatant();
            if (session?.Phase == CombatPhase.PlayerSelection && actor == null && !session.Party.Any(member => !member.IsDefeated))
            {
                var knockedOut = session.Party.FirstOrDefault(member => session.Reserves.Any(incoming => session.CanQueueSwitch(member, incoming)));
                if (knockedOut != null) { ShowReserves(knockedOut); return; }
            }
            if (actor != null && TryGetRequiredTechniqueId(actor, out _)) { ShowTechniques(actor); return; }
            sceneView.panels.Switch(CombatPanelPage.Commands, BuildCommands);
        }

        private void ShowReserves(CombatantState outgoing)
        {
            if (outgoing == null || session?.Phase != CombatPhase.PlayerSelection || sceneView.panels.IsTransitioning) return;
            sceneView.panels.Switch(CombatPanelPage.List, () =>
            {
                selectionMode = SelectionMode.Reserves; actionMenuOpen = false;
                pendingTechnique = null; pendingItem = null;
                SetSelectionState(Localize("menu.switch", "Switch", "Cambio"), string.Empty, string.Empty);
                ClearOptions();
                foreach (var candidate in session.Reserves)
                {
                    var incoming = candidate;
                    string details = Localize("target.vitals", "Level {0} | HP {1}/{2}", "Livello {0} | PS {1}/{2}",
                        incoming.Level, incoming.CurrentHealth, incoming.MaximumHealth);
                    CreateOption(incoming.DisplayName, string.Empty, session.CanQueueSwitch(outgoing, incoming),
                        () => QueuePlayerAction(new CombatActionSelection(outgoing.RuntimeId, CombatCommandType.Switch, new[] { incoming.RuntimeId })),
                        () => SetOptionDetails(incoming.DisplayName, details + (GameSettingsStore.CombatHints ? "\n" + Localize("help.switch",
                            "Uses this slot's command. The incoming ally acts next round. Health, Energy and battle limits are preserved.",
                            "Consuma il comando dello slot. Chi entra agisce dal prossimo round. PS, Energia e limiti dello scontro sono conservati.") : string.Empty), true), PartyAccent)
                        .SetIdentity(incoming, flag => progress != null && progress.HasFlag(flag));
                }
                RefreshButtons(); SelectFirstOption();
            });
        }

        private void BuildCommands()
        {
            if (session == null || session.Phase != CombatPhase.PlayerSelection)
            {
                return;
            }

            CombatantState actor = session.GetNextUnplannedPartyCombatant();
            if (actor == null)
            {
                if (session.PrepareRound())
                {
                    StartPreparedRound();
                }
                return;
            }

            if (TryGetRequiredTechniqueId(
                    actor,
                    out _))
            {
                ShowTechniques(actor);
                return;
            }

            selectionMode = SelectionMode.Commands;
            actionMenuOpen = false;
            pendingTechnique = null;
            pendingItem = null;
            SetSelectionState(
                string.Empty,
                string.Empty,
                string.Empty);
            if (GetTutorialDirector() != null)
            {
                sceneView.instructionText.text = GetTutorialText(1, sceneView.instructionText.text);
                SetCombatHelp(GetTutorialText(2, string.Empty) + "\n" + GetTutorialText(3, string.Empty));
            }
            ClearOptions();

            string actionTitle = Localize("menu.action", "Action", "Azione");
            var actionOption = CreateOption(actionTitle, string.Empty, true,
                () => ShowActions(actor), () =>
                {
                    sceneView.selectionFeedback.Preview(session, actor);
                    SetOptionDetails(actionTitle, Localize("menu.action_help", "Attack, defend, dodge or heal.", "Attacca, difendi, schiva o cura."));
                }, PartyAccent);
            var remembered = GetRememberedAction(actor);
            if (remembered != null && remembered.Command != CombatCommandType.Item &&
                remembered.Command != CombatCommandType.Technique && remembered.Command != CombatCommandType.Escape)
                rememberedCommandButton = actionOption.Button;
            AddCommandOption(actor, CombatCommandType.Item, "command.item", "Bag", "Borsa", "help.item",
                "Use one combat item. One Bag action per party each round.", "Usa un consumabile. Una sola azione Borsa per party a round.",
                !session.BagCommittedThisRound && HasCombatItem());
            AddCommandOption(actor, CombatCommandType.Technique, "command.technique", "Technique", "Tecnica", "help.technique",
                "Spend Energy to use a character's Technique.", "Spendi Energia per usare una Tecnica del personaggio.", HasAvailableTechnique(actor));
            AddCommandOption(actor, CombatCommandType.Escape, "menu.escape", "Flee", "Fuga", "help.escape",
                "Attempt to leave when the encounter allows it.", "Tenta di lasciare lo scontro, quando consentito.",
                activeEncounter != null && activeEncounter.EscapeAllowed && !actor.IsDodgeOrEscapeBlocked &&
                !session.PlayerActions.Any(a => a.Command == CombatCommandType.Escape));
            RefreshButtons();
            SelectFirstOption(rememberedCommandButton);
            if (GetTutorialDirector() == null && session.RoundNumber == 1 &&
                !string.IsNullOrWhiteSpace(activeEncounter?.OpeningInstruction?.EntryKey))
                SetCombatHelp(activeEncounter.OpeningInstruction.Resolve());
        }

        private void ShowActions(CombatantState actor)
        {
            sceneView.panels.Switch(CombatPanelPage.Actions, () => BuildActions(actor));
        }

        private void BuildActions(CombatantState actor)
        {
            if (session == null || session.Phase != CombatPhase.PlayerSelection || actor != session.GetNextUnplannedPartyCombatant()) return;
            selectionMode = SelectionMode.Commands;
            actionMenuOpen = true;
            SetSelectionState(Localize("menu.action", "Action", "Azione"), string.Empty, string.Empty);
            if (GetTutorialDirector() != null) sceneView.instructionText.text = GetTutorialText(1, sceneView.instructionText.text);
            ClearOptions();

            AddCommandOption(
                actor,
                CombatCommandType.Attack,
                "command.attack",
                "Attack",
                "Attacca",
                "help.attack",
                "Deal Physical damage and gain 10 Energy.",
                "Infligge danni fisici e fornisce 10 Energia.",
                HasLivingCombatant(session.Enemies));
            AddCommandOption(
                actor,
                CombatCommandType.Defend,
                "command.defend",
                "Defend",
                "Difendi",
                "help.defend",
                "Act early, halve incoming damage and gain 15 Energy.",
                "Agisci presto, dimezza i danni subiti e ottieni 15 Energia.",
                true);
            AddCommandOption(
                actor,
                CombatCommandType.Dodge,
                "command.dodge",
                "Dodge",
                "Schiva",
                "help.dodge",
                "Gain 35 Evasion until the next action and Energy when avoiding a hit.",
                "Ottieni 35 Elusione fino alla prossima azione ed Energia se eviti un colpo.",
                !actor.IsDodgeOrEscapeBlocked);
            AddCommandOption(
                actor,
                CombatCommandType.Heal,
                "command.heal",
                "Heal",
                "Cura",
                "help.heal",
                "Use the universal basic heal on one wounded ally.",
                "Usa la cura base universale su un alleato ferito.",
                CanUseUniversalHeal(actor));

            RefreshButtons();
            SelectFirstOption(rememberedCommandButton);
        }

        private void AddCommandOption(
            CombatantState actor,
            CombatCommandType command,
            string titleKey,
            string titleEnglish,
            string titleItalian,
            string helpKey,
            string helpEnglish,
            string helpItalian,
            bool available)
        {
            string title = Localize(titleKey, titleEnglish, titleItalian);
            string help = Localize(helpKey, helpEnglish, helpItalian);
            string unavailable = available ? string.Empty : Localize("menu.unavailable", "Unavailable", "Non disponibile");
            int tutorialIndex = command == CombatCommandType.Attack ? 4 :
                command == CombatCommandType.Defend ? 5 :
                command == CombatCommandType.Dodge ? 6 :
                command == CombatCommandType.Heal ? 7 : 0;
            help = GetTutorialText(tutorialIndex, help);
            if (command == CombatCommandType.Technique && HasSupportTutorial(actor))
                help = ResolveHint(activeEncounter.TutorialHints.supportSuggestion, help);
            if (session.PreparedCharges.Count > 0)
                help = ResolveHint(activeEncounter?.TutorialHints?.chargeAdvice, help);
            var option = CreateOption(
                title,
                unavailable,
                available,
                () => SelectCommand(actor, command),
                () => { sceneView.selectionFeedback.Preview(session, actor, command); SetOptionDetails(title, help); },
                command == CombatCommandType.Escape
                    ? EnemyAccent
                    : PartyAccent);
            if (GetRememberedAction(actor)?.Command == command && available)
                rememberedCommandButton = option.Button;
        }

        private void SelectCommand(
            CombatantState actor,
            CombatCommandType command)
        {
            if (actor == null || session == null || session.Phase != CombatPhase.PlayerSelection ||
                actor != session.GetNextUnplannedPartyCombatant())
            {
                return;
            }

            pendingCommand = command;
            switch (command)
            {
                case CombatCommandType.Attack:
                    ShowTargetSelection(
                        actor,
                        LivingCombatants(session.Enemies),
                        Localize(
                            "selection.choose_enemy",
                            "Choose an enemy.",
                            "Scegli un nemico."));
                    break;
                case CombatCommandType.Technique:
                    ShowTechniques(actor);
                    break;
                case CombatCommandType.Heal:
                    ShowTargetSelection(
                        actor,
                        WoundedCombatants(session.Party),
                        Localize(
                            "selection.choose_ally",
                            "Choose a wounded ally.",
                            "Scegli un alleato ferito."));
                    break;
                case CombatCommandType.Item:
                    ShowItems(actor);
                    break;
                default:
                    QueuePlayerAction(new CombatActionSelection(
                        actor.RuntimeId,
                        command));
                    break;
            }
        }

        private void ShowTechniques(CombatantState actor)
        {
            sceneView.panels.Switch(CombatPanelPage.Techniques, () => BuildTechniques(actor));
        }

        private void BuildTechniques(CombatantState actor)
        {
            actionMenuOpen = false;
            bool techniqueRequired = TryGetRequiredTechniqueId(
                actor,
                out string requiredTechniqueId);
            selectionMode = SelectionMode.Techniques;
            SetSelectionState(
                Localize("command.technique", "Technique", "Tecnica"),
                techniqueRequired ? Localize("selection.required_technique", "Use the newly awakened Technique.",
                    "Usa la Tecnica appena risvegliata.") : string.Empty,
                string.Empty);
            if (techniqueRequired)
            {
                sceneView.instructionText.text = GetTutorialText(9, sceneView.instructionText.text);
                SetCombatHelp(GetTutorialText(8, sceneView.helpText.text));
            }
            ClearOptions();

            IReadOnlyList<TechniqueDefinition> techniques =
                actor.CharacterDefinition?.Techniques;
            Button rememberedTechniqueButton = null;
            var remembered = GetRememberedAction(actor);
            int availableCount = 0;
            if (techniques != null)
            {
                for (int i = 0; i < techniques.Count; i++)
                {
                    TechniqueDefinition technique = techniques[i];
                    if (!session.IsTechniqueAvailable(
                            actor,
                            technique) ||
                        techniqueRequired &&
                        !string.Equals(
                            technique.TechniqueId,
                            requiredTechniqueId,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        CreateOption(Localize("technique.locked", "???", "???"),
                            Localize("menu.unavailable", "Unavailable", "Non disponibile"), false, null, null, PartyAccent);
                        availableCount++;
                        continue;
                    }
                    availableCount++;
                    int cost = actor.GetTechniqueCost(technique);
                    bool affordable = actor.Energy >= cost;
                    string detail = Localize(
                        "technique.cost",
                        "{0} Energy | {1}",
                        "{0} Energia | {1}",
                        cost,
                        ResolveTargetLabel(technique.Target));
                    string description = technique.Description?.Resolve();
                    if (!string.IsNullOrWhiteSpace(description))
                    {
                        detail += "\n" + description;
                    }
                    string help = IsTutorialSupport(technique)
                        ? ResolveHint(activeEncounter.TutorialHints.supportDescription, detail) : detail;
                    if (technique.TechniqueId == "kaelo.eye_of_the_abyss")
                        help = ResolveHint(activeEncounter?.TutorialHints?.eyeAdvice, help);
                    TechniqueDefinition selectedTechnique = technique;
                    string title = technique.DisplayName.Resolve();
                    var option = CreateOption(
                        title,
                        string.Empty,
                        affordable && session.HasTechniqueTargets(actor, technique),
                        () => SelectTechnique(actor, selectedTechnique),
                        () => { sceneView.selectionFeedback.Preview(session, actor, CombatCommandType.Technique, selectedTechnique); SetOptionDetails(title, help); },
                        PartyAccent);
                    if (affordable && remembered?.Technique == technique)
                        rememberedTechniqueButton = option.Button;
                }
            }

            if (availableCount == 0)
            {
                CreateOption(
                    Localize(
                        "empty.techniques",
                        "No Techniques available",
                        "Nessuna Tecnica disponibile"),
                    string.Empty,
                    false,
                    null,
                    null,
                    PartyAccent);
            }
            RefreshButtons();
            SelectFirstOption(rememberedTechniqueButton);
        }

        private void SelectTechnique(
            CombatantState actor,
            TechniqueDefinition technique)
        {
            pendingCommand = CombatCommandType.Technique;
            pendingTechnique = technique;
            switch (technique.Target)
            {
                case TechniqueTarget.Self:
                    QueuePlayerAction(new CombatActionSelection(
                        actor.RuntimeId,
                        CombatCommandType.Technique,
                        new[] { actor.RuntimeId },
                        technique));
                    break;
                case TechniqueTarget.AllAllies:
                case TechniqueTarget.AllEnemies:
                case TechniqueTarget.AllCombatants:
                    QueuePlayerAction(new CombatActionSelection(
                        actor.RuntimeId,
                        CombatCommandType.Technique,
                        null,
                        technique));
                    break;
                case TechniqueTarget.SingleAlly:
                    ShowTargetSelection(
                        actor,
                        session.Party.Where(target => session.CanTechniqueAffectTarget(actor, technique, target)).ToArray(),
                        Localize(
                            "selection.choose_ally",
                            "Choose an ally.",
                            "Scegli un alleato."));
                    break;
                case TechniqueTarget.AnyCombatant:
                    var allCombatants = new List<CombatantState>();
                    allCombatants.AddRange(LivingCombatants(session.Party));
                    allCombatants.AddRange(LivingCombatants(session.Enemies));
                    ShowTargetSelection(
                        actor,
                        allCombatants,
                        Localize(
                            "selection.choose_any",
                            "Choose a combatant.",
                            "Scegli un combattente."));
                    break;
                default:
                    ShowTargetSelection(
                        actor,
                        LivingCombatants(session.Enemies),
                        Localize(
                            "selection.choose_enemy",
                            "Choose an enemy.",
                            "Scegli un nemico."));
                    break;
            }
        }

        private void ShowItems(CombatantState actor)
        {
            sceneView.panels.Switch(CombatPanelPage.List, () => BuildItems(actor));
        }

        private void BuildItems(CombatantState actor)
        {
            actionMenuOpen = false;
            selectionMode = SelectionMode.Items;
            SetSelectionState(
                Localize("command.item", "Bag", "Borsa"),
                string.Empty,
                string.Empty);
            ClearOptions();

            int itemCount = 0;
            IReadOnlyList<InventoryItemSaveData> items = inventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemSaveData savedItem = items[i];
                ConsumableItemDefinition item = savedItem != null
                    ? inventory.FindDefinition(savedItem.itemId) as
                        ConsumableItemDefinition
                    : null;
                if (item == null ||
                    savedItem.quantity <= 0 ||
                    !item.CanUseIn(ItemUsageContext.Combat))
                {
                    continue;
                }

                itemCount++;
                string detail = Localize(
                    "item.quantity",
                    "Quantity: {0}",
                    "Quantit\u00e0: {0}",
                    savedItem.quantity);
                string description = item.Description?.Resolve();
                if (!string.IsNullOrWhiteSpace(description))
                {
                    detail += " | " + description;
                }
                ConsumableItemDefinition selectedItem = item;
                CreateOption(
                    item.DisplayName.Resolve(),
                    string.Empty,
                    CanItemAffectAnyone(item),
                    () => SelectItem(actor, selectedItem),
                    () => { sceneView.selectionFeedback.Preview(session, actor, CombatCommandType.Item, null, selectedItem); SetCombatHelp(detail); },
                    PartyAccent).SetIcon(item.Icon);
            }

            if (itemCount == 0)
            {
                CreateOption(
                    Localize(
                        "empty.items",
                        "No combat items",
                        "Nessun oggetto da combattimento"),
                    string.Empty,
                    false,
                    null,
                    null,
                    PartyAccent);
            }
            RefreshButtons();
            SelectFirstOption();
        }

        private void SelectItem(
            CombatantState actor,
            ConsumableItemDefinition item)
        {
            pendingCommand = CombatCommandType.Item;
            pendingItem = item;
            if (item.Target == ItemTarget.AllPartyMembers)
            {
                QueuePlayerAction(new CombatActionSelection(
                    actor.RuntimeId,
                    CombatCommandType.Item,
                    null,
                    null,
                    item));
                return;
            }

            IReadOnlyList<CombatantState> targets = session.Party.Where(target => session.CanItemAffectTarget(item, target)).ToArray();
            ShowTargetSelection(
                actor,
                targets,
                Localize(
                    "selection.choose_item_target",
                    "Choose the item target.",
                    "Scegli il bersaglio dell'oggetto."));
        }

        private void ShowTargetSelection(
            CombatantState actor,
            IReadOnlyList<CombatantState> candidates,
            string instruction)
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            targetReturnTitle = optionViews.FirstOrDefault(option => option.gameObject == selected)?.Title;
            targetReturnScroll = sceneView.optionsScrollRect.verticalNormalizedPosition;
            sceneView.panels.Switch(CombatPanelPage.Targets, () => BuildTargets(actor, candidates, instruction));
        }

        private void BuildTargets(CombatantState actor, IReadOnlyList<CombatantState> candidates, string instruction)
        {
            selectionMode = SelectionMode.Targets;
            SetSelectionState(
                Localize(
                    "selection.target_for",
                    "{0}: Target",
                    "{0}: Bersaglio",
                    actor.DisplayName),
                instruction,
                Localize(
                    "help.target",
                    "Only compatible targets are shown.",
                    "Sono mostrati soltanto i bersagli compatibili."));
            ClearOptions();

            targetPromptBase = (pendingTechnique?.DisplayName.Resolve() ?? pendingItem?.DisplayName.Resolve() ??
                ResolveActionLabel(new CombatActionSelection(actor.RuntimeId, pendingCommand))) + " - " + instruction;
            sceneView.panels.targetText.text = targetPromptBase;

            CombatOptionButtonView rememberedTargetOption = null;
            string rememberedTargetId = null;
            int compatibleTargets = 0;
            if (GameSettingsStore.RememberLastCombatTarget)
            {
                rememberedTargetIds.TryGetValue(
                    actor.RuntimeId,
                    out rememberedTargetId);
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                CombatantState candidate = candidates[i];
                if (pendingCommand == CombatCommandType.Technique && pendingTechnique != null &&
                    !pendingTechnique.AllowSelfTarget && candidate == actor) continue;
                compatibleTargets++;
                string detail = Localize(
                    "target.vitals",
                    "Level {0} | HP {1}/{2}",
                    "Livello {0} | PS {1}/{2}",
                    candidate.Level,
                    candidate.CurrentHealth,
                    candidate.MaximumHealth);
                CombatantState selectedTarget = candidate;
                string targetHelp = ResolveHint(activeEncounter?.TutorialHints?.targetSelection, detail);
                if (IsTutorialSupport(pendingTechnique))
                    targetHelp += "\n" + ResolveHint(activeEncounter.TutorialHints.supportDescription, string.Empty);
                string defenseHint = GetDefenseHint(candidate);
                if (!string.IsNullOrWhiteSpace(defenseHint)) targetHelp += "\n" + defenseHint;
                string analysis = BuildAnalysisLabel(candidate);
                if (!string.IsNullOrWhiteSpace(analysis)) targetHelp += "\n" + analysis;
                CombatOptionButtonView option = CreateOption(
                    candidate.DisplayName,
                    detail,
                    true,
                    () => QueueTargetedAction(actor, selectedTarget),
                    () =>
                    {
                        sceneView.selectionFeedback.Preview(session, actor, pendingCommand, pendingTechnique, pendingItem, selectedTarget);
                        SetCombatHelp(targetHelp, true);
                        string tutorial = ResolveHint(activeEncounter?.TutorialHints?.targetSelection, string.Empty);
                        sceneView.panels.targetText.text = targetPromptBase + (string.IsNullOrWhiteSpace(tutorial) ? string.Empty : "\n" + tutorial);
                        sceneView.panels.RefreshTargetLayout();
                    },
                    candidate.Side == CombatSide.Party
                        ? PartyAccent
                        : EnemyAccent);
                option.UseAsTargetOverlay(combatantCards.First(card => card.RuntimeId == candidate.RuntimeId).RectTransform);
                if (!string.IsNullOrEmpty(rememberedTargetId) &&
                    string.Equals(
                        candidate.RuntimeId,
                        rememberedTargetId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    rememberedTargetOption = option;
                }
            }

            if (compatibleTargets == 0)
            {
                CreateOption(
                    Localize(
                        "empty.targets",
                        "No compatible target",
                        "Nessun bersaglio compatibile"),
                    string.Empty,
                    false,
                    null,
                    null,
                    EnemyAccent);
            }
            RefreshButtons();
            SelectFirstOption(rememberedTargetOption?.Button);
            for (int i = 0; i < optionViews.Count; i++)
            {
                var previous = optionViews[(i + optionViews.Count - 1) % optionViews.Count].Button;
                var next = optionViews[(i + 1) % optionViews.Count].Button;
                optionViews[i].Button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = previous, selectOnDown = next, selectOnLeft = previous, selectOnRight = next };
            }
            sceneView.panels.targetBack.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = optionViews.FirstOrDefault()?.Button, selectOnLeft = optionViews.FirstOrDefault()?.Button };
        }

        private void QueueTargetedAction(
            CombatantState actor,
            CombatantState target)
        {
            bool queued = QueuePlayerAction(new CombatActionSelection(
                actor.RuntimeId,
                pendingCommand,
                new[] { target.RuntimeId },
                pendingTechnique,
                pendingItem));
            if (queued && GameSettingsStore.RememberLastCombatTarget)
            {
                rememberedTargetIds[actor.RuntimeId] = target.RuntimeId;
            }
        }

        private bool QueuePlayerAction(CombatActionSelection action)
        {
            if (session == null)
            {
                return false;
            }
            if (!session.TryQueuePlayerAction(action, out string error))
            {
                SetWarning(ResolveValidationError(error));
                UIAudioService.Play(UISound.Error);
                return false;
            }

            SetWarning(string.Empty);
            RefreshAllState();
            if (session.GetNextUnplannedPartyCombatant() == null)
            {
                if (!session.PrepareRound())
                {
                    SetWarning(Localize(
                        "warning.round_incomplete",
                        "The round plan is incomplete.",
                        "Il piano del round non \u00e8 completo."));
                    UIAudioService.Play(UISound.Error);
                    return true;
                }
                StartPreparedRound();
                return true;
            }

            ShowCommands();
            return true;
        }

        private void CaptureRememberedPlayerActions()
        {
            rememberedPlayerActions.Clear();
            if (!GameSettingsStore.RememberPreviousCombatCommands ||
                session == null)
            {
                return;
            }

            for (int i = 0; i < session.PlayerActions.Count; i++)
            {
                var action = session.PlayerActions[i];
                if (action.Command != CombatCommandType.Item && action.Command != CombatCommandType.Escape)
                    rememberedPlayerActions.Add(action);
            }
        }

        private CombatActionSelection GetRememberedAction(CombatantState actor)
        {
            if (!GameSettingsStore.RememberPreviousCombatCommands || actor == null) return null;
            var action = FindRememberedAction(actor.RuntimeId);
            if (action == null || !MatchesRequiredNarrativeTechnique(actor, action)) return null;
            if (action.Command == CombatCommandType.Dodge && actor.IsDodgeOrEscapeBlocked ||
                action.Command == CombatCommandType.Heal && !CanUseUniversalHeal(actor)) return null;
            if (action.Command == CombatCommandType.Technique &&
                (!session.IsTechniqueAvailable(actor, action.Technique) || actor.IsTechniqueBlocked ||
                 actor.Energy < actor.GetTechniqueCost(action.Technique) ||
                 action.Technique.OncePerBattle && actor.HasUsedTechnique(action.Technique.TechniqueId))) return null;
            return action;
        }

        private CombatActionSelection FindRememberedAction(
            string actorRuntimeId)
        {
            for (int i = 0; i < rememberedPlayerActions.Count; i++)
            {
                CombatActionSelection action = rememberedPlayerActions[i];
                if (action != null && string.Equals(
                        action.ActorRuntimeId,
                        actorRuntimeId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return action;
                }
            }
            return null;
        }

        private bool MatchesRequiredNarrativeTechnique(
            CombatantState actor,
            CombatActionSelection action)
        {
            if (!TryGetRequiredTechniqueId(actor, out string techniqueId))
            {
                return true;
            }
            return action.Command == CombatCommandType.Technique &&
                action.Technique != null &&
                string.Equals(
                    action.Technique.TechniqueId,
                    techniqueId,
                    StringComparison.OrdinalIgnoreCase);
        }

        private IEnumerator ResolveRoundRoutine()
        {
            selectionMode = SelectionMode.Resolving;
            ClearOptions();
            SetSelectionState(
                Localize(
                    "resolution.title",
                    "Round {0}",
                    "Round {0}",
                    session.RoundNumber),
                Localize(
                    "resolution.instruction",
                    "Actions are resolving.",
                    "Le azioni sono in esecuzione."),
                Localize(
                    "resolution.help",
                    "Actions resolve according to Speed and priority.",
                    "Le azioni si risolvono in base a Velocit\u00e0 e priorit\u00e0."));
            CaptureRememberedPlayerActions();
            session.BeginResolution();
            RefreshButtons();

            for (int i = 0; i < session.Timeline.Count; i++)
            {
                CombatActionSelection action = session.Timeline[i];
                CombatActionResolution resolution =
                    session.ResolveAction(action);
                if (resolution.ConsumeItem && action.Item != null)
                {
                    if (!inventory.RemoveItem(action.Item.ItemId, 1))
                    {
                        AddLog(Localize(
                            "log.item_sync_failed",
                            "The item could not be removed from the inventory.",
                            "Impossibile rimuovere l'oggetto dall'inventario."));
                    }
                }
                AppendEvents(resolution.Events);
                string techniqueTutorial = GetTutorialDirector()?.GetExecutedTechniqueTutorial(resolution.ExecutedTechniqueId);
                if (!string.IsNullOrWhiteSpace(techniqueTutorial))
                {
                    AddLog(techniqueTutorial);
                    SetCombatHelp(techniqueTutorial);
                }
                RefreshAllState();
                string defenseHint = null;
                foreach (var enemy in session.Enemies)
                    if (enemy.IsGuarding && !enemy.IsDefeated) defenseHint = GetDefenseHint(enemy) ?? defenseHint;
                if (!string.IsNullOrWhiteSpace(activeEncounter?.TutorialHints?.defendingEnemyId))
                    SetCombatHelp(defenseHint ?? Localize("resolution.help",
                        "Actions resolve according to Speed and priority.",
                        "Le azioni si risolvono in base a Velocit\u00e0 e priorit\u00e0."));
                sceneView.selectionFeedback.Executing(action, resolution.Events);
                yield return sceneView.presentationPlayer.PlayAction(
                    action,
                    resolution.Events,
                    combatantCards,
                    ResolveActionLabel(action),
                    ResolveFeedbackText,
                    actionPresentationDelay);
                sceneView.selectionFeedback.Clear();
                bool encounterCompletedByNarrative = false;
                yield return HandleNarrativeAfterAction(
                    action,
                    resolution,
                    completed =>
                        encounterCompletedByNarrative = completed);
                if (encounterCompletedByNarrative || session == null)
                {
                    yield break;
                }
                if (session.Outcome != CombatOutcome.None)
                {
                    resolutionCoroutine = null;
                    ShowResult();
                    yield break;
                }
            }

            CombatActionResolution endRound = session.FinishRound();
            AppendEvents(endRound.Events);
            RefreshAllState();
            yield return sceneView.presentationPlayer.PlayEvents(
                endRound.Events,
                combatantCards,
                ResolveFeedbackText,
                actionPresentationDelay);
            if (session.Outcome != CombatOutcome.None)
            {
                resolutionCoroutine = null;
                ShowResult();
                yield break;
            }

            resolutionCoroutine = null;
            RefreshAllState();
            ShowCommands();
        }

        private void ShowResult()
        {
            if (session == null)
            {
                return;
            }

            selectionMode = SelectionMode.Result;
            sceneView.selectionFeedback.Clear();
            musicPlayer?.Stop();
            if (session.Outcome == CombatOutcome.Defeat)
            {
                gameOver?.PrepareForDefeat();
            }
            CommitOutcome();
            RenderResult();
        }

        private void RenderResult(bool playSound = true)
        {
            sceneView.SetCommandLayout(false, true);
            sceneView.selectionRoot.SetActive(false);
            sceneView.timelineRoot.SetActive(false);
            sceneView.resultRoot.SetActive(true);
            sceneView.rewardsView.Clear();
            sceneView.resultContinueLabel.text = Localize(
                "result.continue",
                "Continue",
                "Continua");

            if (!outcomeCommitted)
            {
                sceneView.resultTitleText.text = Localize("result.save_failed", "Result not saved", "Esito non salvato");
                sceneView.resultBodyText.text = Localize("result.save_failed_body",
                    "The result could not be applied or saved. Rewards have not been applied. Retry before continuing.",
                    "Non \u00e8 stato possibile applicare o salvare l'esito. Le ricompense non sono state applicate. Riprova prima di continuare.");
                sceneView.resultContinueLabel.text = Localize("result.retry_save", "Retry", "Riprova");
                sceneView.rewardsView.RefreshLayout(true);
                SelectSelectable(sceneView.resultContinueButton);
                if (playSound) UIAudioService.Play(UISound.Error);
                return;
            }

            switch (session.Outcome)
            {
                case CombatOutcome.Victory:
                    sceneView.resultTitleText.text = Localize(
                        "result.victory",
                        "Victory",
                        "Vittoria");
                    sceneView.resultBodyText.text = Localize("result.victory_body", "The enemy formation has been defeated.", "La formazione nemica \u00e8 stata sconfitta.");
                    PopulateRewardDetails();
                    break;
                case CombatOutcome.Escaped:
                    sceneView.resultTitleText.text = Localize(
                        "result.escaped",
                        "Escaped",
                        "Fuga riuscita");
                    sceneView.resultBodyText.text = Localize("result.escaped_body", "The party left the encounter. Current Health was preserved.",
                        "Il party ha lasciato lo scontro. La Salute attuale \u00e8 stata conservata.");
                    if (committedResult.BronzeLost > 0)
                        sceneView.rewardsView.SetBronze(RewardText("bronze_lost", "Bronzo perso"), "-" + committedResult.BronzeLost);
                    break;
                case CombatOutcome.Scripted:
                    sceneView.resultTitleText.text = Localize("result.scripted", "Encounter complete", "Incontro concluso");
                    sceneView.resultBodyText.text = RewardText("scripted_body", "Esito dell'incontro registrato.");
                    PopulateRewardDetails();
                    break;
                default:
                    sceneView.resultTitleText.text = Localize(
                        "result.defeat",
                        "Defeat",
                        "Sconfitta");
                    sceneView.resultBodyText.text = Localize(
                        "result.defeat_body",
                        "The party has fallen. Continue to choose where the journey will resume.",
                        "Il party \u00e8 caduto. Continua per scegliere da dove riprendere il viaggio.");
                    break;
            }

            sceneView.rewardsView.RefreshLayout(true);
            SelectSelectable(sceneView.resultContinueButton);
            if (playSound) UIAudioService.Play(
                session.Outcome == CombatOutcome.Victory
                    ? UISound.Submit
                    : UISound.Error);
        }

        private void CommitOutcome()
        {
            if (outcomeCommitted || session == null)
            {
                return;
            }
            StoryFlowController continuation = !string.IsNullOrWhiteSpace(pendingCompletionSequenceId)
                ? StoryFlowController.Instance : null;
            committedResult = CombatOutcomeCommitter.Commit(
                session,
                activeEncounter,
                party,
                inventory,
                questLog,
                questRewards,
                saveSession,
                encounterSource != null ? encounterSource.GetComponent<ICombatEncounterCommitParticipant>() : null,
                this,
                continuation?.State,
                !string.IsNullOrWhiteSpace(pendingCompletionSequenceId)
                    ? () => continuation != null && continuation.BeginSequenceForCommit(pendingCompletionSequenceId)
                    : null);
            outcomeCommitted = committedResult.CommitSucceeded;
            if (!outcomeCommitted)
            {
                Debug.LogWarning("Combat outcome commit '" + activeEncounter?.EncounterId + "' failed: " + committedResult.CommitError, this);
                return;
            }
            NotifyEncounterSource();
            AppendRewardLog(committedResult);
        }

        private void NotifyEncounterSource()
        {
            if (encounterSource == null || committedResult == null)
            {
                return;
            }

            MonoBehaviour[] behaviours =
                encounterSource.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is ICombatEncounterCompletionHandler handler)
                {
                    handler.OnCombatEncounterCompleted(
                        activeEncounter,
                        committedResult);
                }
            }
        }

        private IEnumerator HandleNarrativeAfterAction(
            CombatActionSelection action,
            CombatActionResolution resolution,
            Action<bool> setEncounterCompleted)
        {
            setEncounterCompleted?.Invoke(false);
            if (!TryGetNarrativeRequest(
                    action,
                    resolution,
                    out ICombatNarrativeHandler handler,
                    out CombatNarrativeRequest request))
            {
                yield break;
            }

            StoryFlowController story =
                StoryFlowController.Instance ??
                FindFirstObjectByType<StoryFlowController>(
                    FindObjectsInactive.Include);
            if (story == null)
            {
                Debug.LogError(
                    "A combat narrative beat requires a StoryFlowController.",
                    this);
                handler.OnCombatNarrativeFinished(request, false);
                yield break;
            }

            if (request.Flow == CombatNarrativeFlow.ResumeCombat)
            {
                narrativePresentationActive = true;
                sceneView.selectionFeedback.Clear();
                var canvasGroup = sceneView.presentationPlayer.CombatCanvasGroup;
                bool wasInteractable = canvasGroup.interactable;
                bool wasBlocking = canvasGroup.blocksRaycasts;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                bool muteMusic = story.FindSequence(request.SequenceId)?.Dialogue?.VisualNovelBackground != null;
                if (muteMusic) musicPlayer?.SetNarrativeMuted(true);
                if (!story.TryBeginSequence(request.SequenceId))
                {
                    if (muteMusic) musicPlayer?.SetNarrativeMuted(false);
                    narrativePresentationActive = false;
                    canvasGroup.interactable = wasInteractable;
                    canvasGroup.blocksRaycasts = wasBlocking;
                    Debug.LogError(
                        "Combat could not start story sequence '" +
                        request.SequenceId + "'.",
                        this);
                    handler.OnCombatNarrativeFinished(request, false);
                    yield break;
                }

                while (story.HasActiveSequence || DialogueController.IsDialogueActive ||
                       NarrativeSlideshowController.IsPlaying)
                {
                    yield return null;
                }
                if (muteMusic) musicPlayer?.SetNarrativeMuted(false);
                narrativePresentationActive = false;
                canvasGroup.interactable = wasInteractable;
                canvasGroup.blocksRaycasts = wasBlocking;

                bool sequenceCompleted =
                    story.State?.IsSequenceCompleted(
                        request.SequenceId) == true;
                handler.OnCombatNarrativeFinished(
                    request,
                    sequenceCompleted);
                RefreshAllState();
                yield break;
            }

            if (!session.CompleteScriptedEncounter())
            {
                handler.OnCombatNarrativeFinished(request, false);
                yield break;
            }

            if (request.FullyRecoverPartyOnCompletion)
            {
                session.FullyRecoverParty();
            }

            pendingCompletionSequenceId = request.SequenceId;
            CommitOutcome();
            if (!outcomeCommitted)
            {
                awaitingScriptedOutcome = true;
                ShowResult();
                while (!outcomeCommitted && session != null) yield return null;
                awaitingScriptedOutcome = false;
                if (session == null) yield break;
            }
            resolutionCoroutine = null;
            CloseCombat(false);
            bool sequenceStarted =
                story.State?.ActiveSequenceId == request.SequenceId;
            handler.OnCombatNarrativeFinished(
                request,
                sequenceStarted);
            if (!sequenceStarted)
            {
                Debug.LogError(
                    "The scripted encounter ended, but story sequence '" +
                    request.SequenceId + "' could not start.",
                    this);
            }
            setEncounterCompleted?.Invoke(true);
        }

        private bool TryGetNarrativeRequest(
            CombatActionSelection action,
            CombatActionResolution resolution,
            out ICombatNarrativeHandler handler,
            out CombatNarrativeRequest request)
        {
            for (int i = 0; i < narrativeHandlers.Count; i++)
            {
                ICombatNarrativeHandler candidate =
                    narrativeHandlers[i];
                if (candidate != null &&
                    candidate.TryCreateNarrativeRequest(
                        activeEncounter,
                        session,
                        action,
                        resolution,
                        out request))
                {
                    handler = candidate;
                    return true;
                }
            }

            handler = null;
            request = default;
            return false;
        }

        private bool TryGetRequiredTechniqueId(
            CombatantState actor,
            out string techniqueId)
        {
            for (int i = 0; i < narrativeHandlers.Count; i++)
            {
                ICombatNarrativeHandler handler =
                    narrativeHandlers[i];
                if (handler != null &&
                    handler.TryGetRequiredTechniqueId(
                        activeEncounter,
                        session,
                        actor,
                        out techniqueId))
                {
                    return true;
                }
            }

            techniqueId = string.Empty;
            return false;
        }

        private CombatNarrativeDirector GetTutorialDirector()
        {
            for (int i = 0; i < narrativeHandlers.Count; i++)
            {
                if (narrativeHandlers[i] is CombatNarrativeDirector director &&
                    (director.Encounter == null || director.Encounter == activeEncounter) &&
                    director.TutorialTexts.Count == 10)
                    return director;
            }
            return null;
        }

        private void PrepareTutorialLayout()
        {
            if (GetTutorialDirector() == null) return;
            sceneView.expandedTutorial = true;
            originalInstructionOverflow = sceneView.instructionText.horizontalOverflow;
            sceneView.instructionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            LayoutElement layout = sceneView.instructionText.GetComponent<LayoutElement>();
            if (layout != null)
            {
                originalInstructionHeight = layout.preferredHeight;
                layout.preferredHeight = Mathf.Max(originalInstructionHeight, sceneView.instructionText.fontSize * 2f + 8f);
            }
            tutorialLayoutAdjusted = true;
        }

        private void RestoreTutorialLayout()
        {
            if (sceneView != null) sceneView.expandedTutorial = false;
            if (!tutorialLayoutAdjusted || sceneView?.instructionText == null) return;
            sceneView.instructionText.horizontalOverflow = originalInstructionOverflow;
            LayoutElement layout = sceneView.instructionText.GetComponent<LayoutElement>();
            if (layout != null) layout.preferredHeight = originalInstructionHeight;
            tutorialLayoutAdjusted = false;
        }

        private string GetTutorialText(int index, string fallback)
        {
            CombatNarrativeDirector director = GetTutorialDirector();
            return director != null && index >= 1 && index <= director.TutorialTexts.Count
                ? director.TutorialTexts[index - 1].Resolve() : fallback;
        }

        private void CollectNarrativeHandlers()
        {
            narrativeHandlers.Clear();
            if (encounterSource == null)
            {
                return;
            }

            MonoBehaviour[] behaviours =
                encounterSource.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is ICombatNarrativeHandler handler)
                {
                    narrativeHandlers.Add(handler);
                }
            }
        }

        private void NotifyNarrativeEncounterStarted()
        {
            for (int i = 0; i < narrativeHandlers.Count; i++)
            {
                narrativeHandlers[i].OnCombatEncounterStarted(
                    activeEncounter,
                    session);
            }
        }

        private bool IsTechniqueUnlocked(
            TechniqueDefinition technique)
        {
            return technique != null &&
                (string.IsNullOrWhiteSpace(
                     technique.RequiredProgressFlag) ||
                 progress?.HasFlag(
                     technique.RequiredProgressFlag) == true);
        }

        private string RewardText(string key, string italian, params object[] arguments) =>
            Localize("result.rewards." + key, italian, italian, arguments);

        private void PopulateRewardDetails()
        {
            var view = sceneView.rewardsView;
            view.experienceTitle.text = RewardText("experience", "Esperienza dello scontro");
            view.itemsTitle.text = RewardText("items", "Oggetti dello scontro");
            view.questsTitle.text = RewardText("quests", "Missioni");
            foreach (var member in committedResult.Members)
            {
                var profile = sceneView.fighterVisuals.FirstOrDefault(value => value.characterId == member.CharacterId)?.sprites;
                var portrait = profile != null ? profile.Sample(PlayerSpriteDirection.Front, false, false, 0) : null;
                string levels = member.LeveledUp
                    ? RewardText("level_change", "Livello {0} -> {1}", member.PreviousLevel, member.CurrentLevel)
                    : RewardText("level", "Livello {0}", member.CurrentLevel);
                if (committedResult.QuestRewards.Any(reward => reward.ExperiencePerMember > 0))
                    levels += "\n" + RewardText("all_grants", "Livello dopo tutte le ricompense");
                if (member.CurrentLevel >= party.MaximumLevel) levels += " (MAX)";
                view.AddExperience(member.DisplayName, levels, RewardText("experience_amount", "+{0} ESP", member.Experience), portrait);
            }
            if (session.Outcome == CombatOutcome.Victory || committedResult.BronzeGained > 0)
                view.SetBronze(RewardText("bronze", "Bronzo dello scontro"), "+" + committedResult.BronzeGained);
            foreach (var item in committedResult.Items)
            {
                var definition = inventory.FindDefinition(item.ItemId);
                string delivery = RewardText("received", "Ricevuti: {0}", item.AcceptedQuantity);
                if (item.OverflowQuantity > 0)
                    delivery += "\n" + RewardText("pending", "In attesa di spazio: {0}", item.OverflowQuantity);
                view.AddItem(definition != null ? definition.DisplayName.Resolve() : item.ItemId,
                    delivery, "x" + item.RequestedQuantity, definition != null ? definition.Icon : null);
            }
            if (session.Outcome == CombatOutcome.Victory && committedResult.Items.Count == 0)
                view.SetEmptyItems(RewardText("no_items", "Nessun oggetto ricevuto."));
            var summary = new StringBuilder();
            AppendQuestSummary(summary);
            view.SetQuests(summary.ToString().Trim());
        }

        private void AppendQuestSummary(StringBuilder builder)
        {
            if (committedResult == null)
            {
                return;
            }

            var completedQuestIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0;
                 i < committedResult.QuestProgress.Count;
                 i++)
            {
                QuestObjectiveProgressChange change =
                    committedResult.QuestProgress[i];
                QuestDefinition quest =
                    questLog != null
                        ? questLog.FindDefinition(change.QuestId)
                        : null;
                string questName =
                    quest != null
                        ? quest.DisplayName.Resolve()
                        : change.QuestId;
                if (change.QuestCompleted)
                {
                    if (completedQuestIds.Add(change.QuestId))
                    {
                        builder.AppendLine();
                        builder.AppendLine(Localize(
                            "result.quest_completed",
                            "Mission completed: {0}",
                            "Missione completata: {0}",
                            questName));
                    }
                    continue;
                }

                builder.AppendLine();
                builder.AppendLine(Localize(
                    "result.quest_progress",
                    "Mission updated: {0} ({1}/{2})",
                    "Missione aggiornata: {0} ({1}/{2})",
                    questName,
                    change.CurrentAmount,
                    change.RequiredAmount));
            }

            for (int i = 0;
                 i < committedResult.QuestRewards.Count;
                 i++)
            {
                QuestRewardGrantResult reward =
                    committedResult.QuestRewards[i];
                string questName = reward.Definition != null
                    ? reward.Definition.DisplayName.Resolve()
                    : reward.QuestId;
                builder.AppendLine();
                builder.Append(Localize(
                    "result.quest_rewards",
                    "Mission rewards ({0}): {1}",
                    "Ricompense missione ({0}): {1}",
                    questName,
                    FormatQuestRewards(reward)));
            }
        }

        private string FormatQuestRewards(QuestRewardGrantResult reward)
        {
            var values = new List<string>();
            if (reward.ExperiencePerMember > 0)
            {
                values.Add(Localize(
                    "result.quest_experience",
                    "+{0} EXP each",
                    "+{0} ESP ciascuno",
                    reward.ExperiencePerMember));
            }
            if (reward.Bronze > 0)
            {
                values.Add(Localize(
                    "result.quest_bronze",
                    "+{0} Bronze",
                    "+{0} Bronzo",
                    reward.Bronze));
            }
            for (int i = 0; i < reward.Items.Count; i++)
            {
                QuestItemRewardResult item = reward.Items[i];
                ItemDefinition definition =
                    inventory.FindDefinition(item.ItemId);
                values.Add(
                    (definition != null
                        ? definition.DisplayName.Resolve()
                        : item.ItemId) +
                    " x" + item.AcceptedQuantity +
                    (item.OverflowQuantity > 0
                        ? Localize(
                            "result.item_pending",
                            " ({0} waiting for inventory space)",
                            " ({0} in attesa di spazio)",
                            item.OverflowQuantity)
                        : string.Empty));
            }
            return values.Count > 0
                ? string.Join(", ", values)
                : Localize(
                    "result.quest_no_rewards",
                    "No material rewards",
                    "Nessuna ricompensa materiale");
        }

        private void AppendRewardLog(CombatOutcomeCommitResult result)
        {
            if (result == null)
            {
                return;
            }

            for (int i = 0; i < result.Items.Count; i++)
            {
                CombatItemRewardResult reward = result.Items[i];
                if (reward.AcceptedQuantity > 0)
                {
                    ItemDefinition definition =
                        inventory.FindDefinition(reward.ItemId);
                    AddLog(Localize(
                        "log.reward_item",
                        "Obtained {0} x{1}.",
                        "Ottenuto {0} x{1}.",
                        definition != null
                            ? definition.DisplayName.Resolve()
                            : reward.ItemId,
                        reward.AcceptedQuantity));
                }
                if (reward.OverflowQuantity > 0)
                {
                    AddLog(Localize(
                        "log.reward_pending",
                        "{0} reward item(s) are saved and waiting for inventory space.",
                        "{0} oggetto/i ricompensa sono salvati in attesa di spazio nell'inventario.",
                        reward.OverflowQuantity));
                }
            }
        }

        private void HandleBackInput()
        {
            if (sceneView.panels.IsTransitioning) return;
            if (sceneView.panels.Page == CombatPanelPage.Inspection)
            {
                UIAudioService.Play(UISound.Back);
                sceneView.panels.Switch(inspectionReturnPage, () => RefreshButtons(), () =>
                {
                    SelectSelectable(inspectionReturnButton);
                    sceneView.optionsScrollRect.verticalNormalizedPosition = inspectionReturnScroll;
                });
                return;
            }
            if (session == null ||
                selectionMode == SelectionMode.Resolving ||
                selectionMode == SelectionMode.Result)
            {
                return;
            }

            if (selectionMode == SelectionMode.Commands)
            {
                if (actionMenuOpen)
                {
                    UIAudioService.Play(UISound.Back);
                    ShowCommands();
                    return;
                }
                if (session.PlayerActions.Count > 0)
                {
                    UndoLastAction();
                }
                else
                {
                    SetWarning(Localize(
                        "warning.use_escape",
                        "Choose Escape to leave combat.",
                        "Scegli Fuggi per lasciare il combattimento."));
                    UIAudioService.Play(UISound.Error);
                }
                return;
            }

            UIAudioService.Play(UISound.Back);
            if (selectionMode == SelectionMode.Targets)
            {
                var actor = session.GetNextUnplannedPartyCombatant();
                if (pendingCommand == CombatCommandType.Technique) ShowTechniques(actor);
                else if (pendingCommand == CombatCommandType.Item) ShowItems(actor);
                else ShowActions(actor);
                return;
            }
            ShowCommands();
        }

        private void CloseCombat(bool playSound)
        {
            narrativePresentationActive = false;
            if (closingCoroutine != null)
            {
                StopCoroutine(closingCoroutine);
                closingCoroutine = null;
            }
            if (resolutionCoroutine != null)
            {
                StopCoroutine(resolutionCoroutine);
                resolutionCoroutine = null;
            }

            musicPlayer?.Stop();

            sceneView?.presentationPlayer?.ResetImmediate(combatantCards);
            RestoreTutorialLayout();
            sceneView?.SetVisibleImmediate(false);
            worldStage?.End();
            sceneView?.SetWorldStage(null);
            GameplayTimeCoordinator.Resume(this);
            saveSession?.ResumeSaving(this);
            CursorStateCoordinator.Release(this);
            session = null;
            activeEncounter = null;
            encounterSource = null;
            pendingTechnique = null;
            pendingItem = null;
            rememberedTargetIds.Clear();
            combatLogOpen = false;
            actionMenuOpen = false;
            selectionMode = SelectionMode.None;
            outcomeCommitted = false;
            awaitingScriptedOutcome = false;
            pendingCompletionSequenceId = null;
            narrativeHandlers.Clear();
            lastUiScreenWidth = -1;
            lastUiScreenHeight = -1;
            ClearOptions();
            ClearGeneratedViews(
                sceneView != null ? sceneView.enemyContent : null,
                sceneView != null
                    ? sceneView.combatantCardTemplate?.gameObject
                    : null);
            ClearGeneratedViews(
                sceneView != null ? sceneView.partyContent : null,
                sceneView != null
                    ? sceneView.combatantCardTemplate?.gameObject
                    : null);
            ClearGeneratedViews(
                sceneView != null ? sceneView.timelineContent : null,
                sceneView != null
                    ? sceneView.timelineItemTemplate?.gameObject
                    : null);
            combatantCards.Clear();
            if (playSound)
            {
                UIAudioService.Play(UISound.Back);
            }
        }

        private void RefreshAllState()
        {
            if (session == null)
            {
                return;
            }
            RefreshHeader();
            RefreshFormations();
            LayoutCombatants();
            RefreshPlan();
            sceneView.timelineRoot.SetActive(false);
            RefreshButtons();
            RefreshLog();
        }

        private void RefreshHeader()
        {
            sceneView.encounterTitleText.text =
                activeEncounter?.DisplayName.Resolve() ?? string.Empty;
            sceneView.fieldConditionText.text = string.Empty;
            sceneView.fieldConditionText.gameObject.SetActive(false);
            sceneView.roundText.text = Localize(
                "header.round",
                "Round {0}",
                "Round {0}",
                session.RoundNumber);
            sceneView.phaseText.text = ResolvePhaseLabel(session.Phase);
        }

        private void RefreshFormations()
        {
            CombatantState currentActor =
                session.Phase == CombatPhase.PlayerSelection
                    ? session.GetNextUnplannedPartyCombatant()
                    : null;

            if (!CombatantCardsMatchSession())
            {
                RebuildCombatantCards(currentActor);
                return;
            }

            ApplyCombatantCards(session.Enemies, currentActor);
            ApplyCombatantCards(session.Party, currentActor);
        }

        private bool CombatantCardsMatchSession()
        {
            int expectedCount = session.Enemies.Count + session.Party.Count;
            if (combatantCards.Count != expectedCount)
            {
                return false;
            }
            for (int i = 0; i < combatantCards.Count; i++)
            {
                CombatantCardView card = combatantCards[i];
                if (card == null ||
                    session.FindCombatant(card.RuntimeId) == null)
                {
                    return false;
                }
            }
            return true;
        }

        private void RebuildCombatantCards(CombatantState currentActor)
        {
            worldStage?.RefreshFormation(session);
            sceneView.presentationPlayer.ResetImmediate(combatantCards);
            ClearGeneratedViews(
                sceneView.enemyContent,
                sceneView.combatantCardTemplate.gameObject);
            ClearGeneratedViews(
                sceneView.partyContent,
                sceneView.combatantCardTemplate.gameObject);
            combatantCards.Clear();
            CreateCombatantCards(
                session.Enemies,
                sceneView.enemyContent,
                currentActor);
            CreateCombatantCards(
                session.Party,
                sceneView.partyContent,
                currentActor);
        }

        private void CreateCombatantCards(
            IReadOnlyList<CombatantState> combatants,
            RectTransform parent,
            CombatantState currentActor)
        {
            for (int i = 0; i < combatants.Count; i++)
            {
                CombatantState combatant = combatants[i];
                CombatantCardView card = Instantiate(
                    sceneView.combatantCardTemplate,
                    parent);
                card.name = "Combatant " + combatant.RuntimeId;
                card.gameObject.SetActive(true);
                card.Apply(
                    combatant,
                    Localize("label.level", "Lv.", "Lv."),
                    Localize("label.health", "HP", "PS"),
                    Localize("label.energy", "EN", "EN"),
                    BuildStatusLabel(combatant),
                    BuildAnalysisLabel(combatant),
                    currentActor == combatant);
                combatantCards.Add(card);
                card.ApplyStatusBadge(combatant, session.PreparedCharges.Any(charge => charge.ActorRuntimeId == combatant.RuntimeId));
                card.SetInspection(() => InspectCombatant(combatant));
            }
            LayoutCombatants();
        }

        private void ApplyCombatantCards(
            IReadOnlyList<CombatantState> combatants,
            CombatantState currentActor)
        {
            for (int i = 0; i < combatants.Count; i++)
            {
                CombatantState combatant = combatants[i];
                CombatantCardView card =
                    FindCombatantCard(combatant.RuntimeId);
                if (card == null)
                {
                    continue;
                }
                card.Apply(
                    combatant,
                    Localize("label.level", "Lv.", "Lv."),
                    Localize("label.health", "HP", "PS"),
                    Localize("label.energy", "EN", "EN"),
                    BuildStatusLabel(combatant),
                    BuildAnalysisLabel(combatant),
                    currentActor == combatant);
                card.ApplyStatusBadge(combatant, session.PreparedCharges.Any(charge => charge.ActorRuntimeId == combatant.RuntimeId));
            }
        }

        private CombatantCardView FindCombatantCard(string runtimeId)
        {
            for (int i = 0; i < combatantCards.Count; i++)
            {
                CombatantCardView card = combatantCards[i];
                if (card != null &&
                    string.Equals(
                        card.RuntimeId,
                        runtimeId,
                        StringComparison.Ordinal))
                {
                    return card;
                }
            }
            return null;
        }

        private void LayoutCombatants()
        {
            if (combatantCards.Count != session.Party.Count + session.Enemies.Count) return;
            sceneView.LayoutCombatants(combatantCards, session.Party.Concat(session.Enemies).ToArray(), session.GetNextUnplannedPartyCombatant());
        }

        private void InspectCombatant(CombatantState actor)
        {
            if (session?.Phase != CombatPhase.PlayerSelection || selectionMode == SelectionMode.Targets ||
                sceneView.presentationPlayer.IsOpening || sceneView.presentationPlayer.IsClosing ||
                narrativePresentationActive || sceneView.panels.IsTransitioning || sceneView.panels.Page == CombatPanelPage.Inspection ||
                lastOptionSubmitFrame == Time.frameCount || submitReleaseRequired) return;
            lastOptionSubmitFrame = Time.frameCount; submitReleaseRequired = IsSubmitHeld();
            inspectionReturnPage = sceneView.panels.Page;
            inspectedRuntimeId = actor.RuntimeId;
            inspectionReturnScroll = sceneView.optionsScrollRect.verticalNormalizedPosition;
            var selected = EventSystem.current?.currentSelectedGameObject;
            var focusedCard = selected != null ? selected.GetComponent<CombatantCardView>() : null;
            inspectionReturnButton = focusedCard != null ? focusedCard.InspectionButton : lastFocusedOption ??
                optionViews.FirstOrDefault(option => option.Button.interactable)?.Button;
            sceneView.panels.Switch(CombatPanelPage.Inspection, () => PopulateInspection(actor),
                () => SelectSelectable(sceneView.panels.inspectionView.closeButton));
        }

        private void PopulateInspection(CombatantState actor)
        {
            var view = sceneView.panels.inspectionView;
            if (view.switchButton != null)
            {
                view.switchButton.gameObject.SetActive(actor.Side == CombatSide.Party && session.Reserves.Count > 0);
                view.switchButton.interactable = session.Reserves.Any(incoming => session.CanQueueSwitch(actor, incoming));
                view.switchButton.GetComponentInChildren<Text>(true).text = Localize("menu.switch", "Switch", "Cambio");
            }
            bool known = actor.Side == CombatSide.Party || actor.IsAnalyzed;
            string identity = CombatIdentityText.Combatant(actor, actor.IsAnalyzed,
                flag => progress != null && progress.HasFlag(flag));
            if (known && actor.TalismanDefinition != null) identity += " | " + actor.TalismanDefinition.DisplayName.Resolve();
            view.Begin(actor.DisplayName + " | " + Localize("label.level", "Lv.", "Lv.") + " " + actor.Level,
                string.Empty, identity, BuildAnalysisLabel(actor),
                Localize("inspect.no_effects", "No active effects", "Nessun effetto attivo"));
            view.identityIcons?.Present(actor, actor.IsAnalyzed,
                flag => progress != null && progress.HasFlag(flag));
            var card = combatantCards.First(value => value.RuntimeId == actor.RuntimeId);
            string Rounds(int rounds) => Localize("status.details.rounds", "Remaining rounds: {0}", "Round rimanenti: {0}", rounds);
            foreach (var state in actor.Statuses)
                if (state?.Definition != null) view.AddEffect(state.Definition.Icon, state.Definition.DisplayName.Resolve(),
                    DescribeStatus(state), state.ExpiresByRound ? Rounds(state.RemainingRounds) : string.Empty);
            if (actor.IsDefeated) view.AddEffect(null, Localize("status.ko", "K.O.", "K.O."), string.Empty, string.Empty);
            if (actor.IsGuarding) view.AddEffect(card.ConditionIcon("defending"), Localize("status.defending", "Defending", "In difesa"), string.Empty, string.Empty);
            if (actor.IsDodging) view.AddEffect(card.ConditionIcon("dodging"), Localize("status.dodging", "Dodging", "In schivata"), string.Empty, string.Empty);
            if (actor.BarrierHealth > 0) view.AddEffect(card.ConditionIcon("barrier"), Localize("status.barrier", "Barrier {0}", "Barriera {0}", actor.BarrierHealth), string.Empty, Rounds(actor.BarrierRemainingRounds));
            if (session.PreparedCharges.Any(charge => charge.ActorRuntimeId == actor.RuntimeId))
                view.AddEffect(card.ConditionIcon("charging"), Localize("status.charging", "Charging", "In carica"), string.Empty, string.Empty);
            foreach (var modifier in actor.Modifiers) view.AddEffect(card.ConditionIcon("modifier"), ResolveModifierDetail(modifier.Kind.ToString()),
                Localize("status.details.value", "Effect value: {0}", "Valore effetto: {0}", FormatModifierValue(modifier)), ModifierDuration(modifier));
        }

        private static string ModifierDuration(CombatModifierState modifier)
        {
            if (!modifier.ExpiresByRound)
                return Localize("status.details.until_next_technique", "Until the next executed technique", "Fino alla prossima tecnica eseguita");
            return modifier.Kind == CombatModifierKind.EvasionUntilNextAction
                ? Localize("status.details.until_next_action", "Until the next action", "Fino alla prossima azione")
                : Localize("status.details.rounds", "Remaining rounds: {0}", "Round rimanenti: {0}", modifier.RemainingRounds);
        }

        private static string DescribeStatus(CombatStatusState status)
        {
            string description = status.Definition.Description.Resolve();
            if (status.Definition.Effects.Any(effect => effect != null &&
                effect.EffectKind == StatusEffectKind.NegateNextMovementControl))
            {
                description += "\n" + (status.HasEffect(StatusEffectKind.NegateNextMovementControl)
                    ? Localize("status.details.movement_protection_ready", "Movement protection: ready", "Protezione movimento: disponibile")
                    : Localize("status.details.movement_protection_spent", "Movement protection: spent", "Protezione movimento: consumata"));
            }
            return description;
        }

        private string BuildStatusLabel(CombatantState combatant, bool complete = false)
        {
            if (combatant.IsDefeated && !complete)
            {
                return Localize("status.ko", "K.O.", "K.O.");
            }

            var statuses = new List<string>();
            if (combatant.IsDefeated) statuses.Add(Localize("status.ko", "K.O.", "K.O."));
            if (session.PreparedCharges.Any(charge => charge.ActorRuntimeId == combatant.RuntimeId))
                statuses.Add(Localize("status.charging", "Charging", "In carica"));
            if (combatant.IsGuarding)
            {
                statuses.Add(Localize(
                    "status.defending",
                    "Defending",
                    "In difesa"));
            }
            if (combatant.IsDodging)
            {
                statuses.Add(Localize(
                    "status.dodging",
                    "Dodging",
                    "In schivata"));
            }
            if (combatant.BarrierHealth > 0)
            {
                statuses.Add(Localize(
                    "status.barrier",
                    "Barrier {0}",
                    "Barriera {0}",
                    combatant.BarrierHealth));
                if (complete) statuses[statuses.Count - 1] += "\n" +
                    Localize("status.details.rounds", "Remaining rounds: {0}", "Round rimanenti: {0}", combatant.BarrierRemainingRounds);
            }
            for (int i = 0; i < combatant.Statuses.Count; i++)
            {
                CombatStatusState status = combatant.Statuses[i];
                if (status?.Definition == null)
                {
                    continue;
                }
                string label = status.Definition.DisplayName.Resolve();
                if (status.ExpiresByRound)
                {
                    label += complete ? "\n" + Localize("status.details.rounds", "Remaining rounds: {0}", "Round rimanenti: {0}", status.RemainingRounds)
                        : " (" + status.RemainingRounds + ")";
                }
                if (complete) label += "\n" + DescribeStatus(status);
                statuses.Add(label);
            }
            for (int i = 0; i < combatant.Modifiers.Count; i++)
            {
                CombatModifierState modifier = combatant.Modifiers[i];
                statuses.Add(complete
                    ? ResolveModifierDetail(modifier.Kind.ToString()) + "\n" +
                        ModifierDuration(modifier) + "\n" +
                        Localize("status.details.value", "Effect value: {0}", "Valore effetto: {0}", FormatModifierValue(modifier))
                    : ResolveModifierLabel(modifier));
            }
            if (!complete && statuses.Count > 4)
            {
                int hidden = statuses.Count - 3;
                statuses.RemoveRange(3, statuses.Count - 3);
                statuses.Add("+" + hidden);
            }
            return statuses.Count > 0
                ? string.Join(complete ? "\n\n" : " | ", statuses)
                : string.Empty;
        }

        private static string FormatModifierValue(CombatModifierState modifier)
        {
            if (modifier.Kind == CombatModifierKind.TechniqueCostReduction)
                return (-modifier.Value).ToString("+0.##;-0.##;0") + " EN";
            bool percentage = modifier.Kind == CombatModifierKind.AttackPercent || modifier.Kind == CombatModifierKind.DefensePercent ||
                modifier.Kind == CombatModifierKind.TechniquePercent || modifier.Kind == CombatModifierKind.SpeedPercent ||
                modifier.Kind == CombatModifierKind.DamageTakenPercent || modifier.Kind == CombatModifierKind.PeriodicHealPercent;
            float value = percentage ? modifier.Value * 100 : modifier.Value;
            return value.ToString("+0.##;-0.##;0") + (percentage ? "%" : string.Empty);
        }

        private string BuildAnalysisLabel(CombatantState combatant)
        {
            if (combatant.Side != CombatSide.Enemy || combatant.IsDefeated || !combatant.IsAnalyzed)
                return string.Empty;
            return string.Join(" | ", Enumerable.Range(1, 6).Select(value =>
                CombatIdentityText.Element((CombatElement)value) + " x" +
                CombatSession.CalculateElementMultiplier((CombatElement)value, combatant.Element).ToString("0.##")));
        }

        private void RefreshPlan()
        {
            sceneView.planTitleText.text = Localize(
                "plan.title",
                "Party plan",
                "Piano del party");
            if (session.PlayerActions.Count == 0)
            {
                sceneView.planText.text = Localize(
                    "plan.empty",
                    "No actions planned.",
                    "Nessuna azione pianificata.");
                return;
            }

            var builder = new StringBuilder();
            for (int i = 0; i < session.PlayerActions.Count; i++)
            {
                CombatActionSelection action = session.PlayerActions[i];
                CombatantState actor = session.FindCombatant(
                    action.ActorRuntimeId);
                builder.Append(i + 1);
                builder.Append(". ");
                builder.Append(actor?.DisplayName ?? action.ActorRuntimeId);
                builder.Append(": ");
                builder.Append(ResolveActionLabel(action));
                string targets = ResolveTargetsLabel(action);
                if (!string.IsNullOrWhiteSpace(targets))
                {
                    builder.Append(" -> ");
                    builder.Append(targets);
                }
                if (i < session.PlayerActions.Count - 1)
                {
                    builder.AppendLine();
                }
            }
            sceneView.planText.text = builder.ToString();
        }

        private void RefreshButtons()
        {
            if (session == null)
            {
                return;
            }
            bool resolving = selectionMode == SelectionMode.Resolving;
            bool result = selectionMode == SelectionMode.Result;
            sceneView.confirmButton.gameObject.SetActive(false);
            sceneView.undoButton.gameObject.SetActive(false);
            bool requiredTechnique = TryGetRequiredTechniqueId(session.GetNextUnplannedPartyCombatant(), out _);
            sceneView.backButton.gameObject.SetActive(!resolving && !result &&
                (actionMenuOpen || session.PlayerActions.Count > 0 || selectionMode == SelectionMode.Targets ||
                 selectionMode == SelectionMode.Items || selectionMode == SelectionMode.Reserves || selectionMode == SelectionMode.Techniques && !requiredTechnique));
            sceneView.confirmButton.interactable = false;
            sceneView.undoButton.interactable =
                !resolving &&
                session.PlayerActions.Count > 0;
            sceneView.backButton.interactable = !resolving;
            sceneView.SetCommandLayout(resolving, result);
            RefreshInspectionNavigation();
        }

        private void RefreshInspectionNavigation()
        {
            bool available = session?.Phase == CombatPhase.PlayerSelection && selectionMode != SelectionMode.Targets;
            foreach (var card in combatantCards)
                if (card.InspectionButton != null) card.InspectionButton.interactable = available;
            if (!available) return;
            var commands = optionViews.Where(option => option.Button.isActiveAndEnabled && option.Button.interactable)
                .Select(option => option.Button).ToArray();
            if (commands.Length == 0) return;
            var party = combatantCards.Where(card => card.Side == CombatSide.Party && card.InspectionButton != null)
                .Select(card => card.InspectionButton).ToArray();
            var enemies = combatantCards.Where(card => card.Side == CombatSide.Enemy && card.InspectionButton != null)
                .Select(card => card.InspectionButton).ToArray();
            Button Peer(Button[] side, int index) => side.Length == 0 ? null : side[Mathf.Min(index, side.Length - 1)];
            Button Footer() => sceneView.backButton.gameObject.activeInHierarchy ? sceneView.backButton : null;
            void Side(Button[] own, Button[] other, bool left)
            {
                var entry = left ? commands[0] : commands[commands.Length - 1];
                for (int i = 0; i < own.Length; i++)
                    own[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                        selectOnUp = i > 0 ? own[i - 1] : null,
                        selectOnDown = i + 1 < own.Length ? own[i + 1] : entry,
                        selectOnLeft = left ? entry : Peer(other, i),
                        selectOnRight = left ? Peer(other, i) : entry };
            }
            Side(party, enemies, true); Side(enemies, party, false);
            bool vertical = selectionMode == SelectionMode.Items;
            for (int i = 0; i < commands.Length; i++)
            {
                Button previous = i > 0 ? commands[i - 1] : null;
                Button next = i + 1 < commands.Length ? commands[i + 1] : null;
                var upperSide = i <= (commands.Length - 1) / 2f ? party : enemies;
                commands[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = vertical && previous != null ? previous : Peer(upperSide, upperSide.Length - 1),
                    selectOnDown = vertical ? next ?? Footer() : Footer(),
                    selectOnLeft = !vertical && previous != null ? previous : Peer(party, party.Length - 1),
                    selectOnRight = !vertical && next != null ? next : Peer(enemies, enemies.Length - 1) };
            }
            if (Footer() != null)
                sceneView.backButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = commands[commands.Length - 1], selectOnLeft = commands[0],
                    selectOnRight = commands[commands.Length - 1] };
        }

        private void RefreshStaticText()
        {
            sceneView.enemyFormationTitleText.text = Localize(
                "formation.enemies",
                "Enemies",
                "Nemici");
            sceneView.partyFormationTitleText.text = Localize(
                "formation.party",
                "Party",
                "Party");
            sceneView.timelineTitleText.text = Localize(
                "timeline.title",
                "Timeline",
                "Sequenza");
            sceneView.undoButtonLabel.text = Localize(
                "button.undo",
                "Undo",
                "Annulla");
            sceneView.confirmButtonLabel.text = Localize(
                "hub.confirm_turn",
                "Confirm turn",
                "Conferma turno");
            sceneView.backButtonLabel.text = Localize(
                "button.back",
                "Back",
                "Indietro");
            sceneView.panels.targetBack.GetComponentInChildren<Text>(true).text = sceneView.backButtonLabel.text;
            sceneView.panels.targetConfirmLabel.text = Localize("button.confirm_target", "Confirm", "Conferma");
            sceneView.panels.inspectionView.closeButton.GetComponentInChildren<Text>(true).text = sceneView.backButtonLabel.text;
            sceneView.logTitleText.text = Localize(
                "log.title",
                "Combat log",
                "Registro di battaglia");
            RefreshCombatLogToggleLabel();
        }

        private void SetSelectionState(
            string actor,
            string instruction,
            string help)
        {
            sceneView.selectionFeedback.Clear();
            if (selectionMode != SelectionMode.Resolving && selectionMode != SelectionMode.Result)
                sceneView.selectionFeedback.Preview(session, session?.GetNextUnplannedPartyCombatant());
            sceneView.selectionRoot.SetActive(true);
            sceneView.resultRoot.SetActive(false);
            sceneView.actorText.text = actor ?? string.Empty;
            sceneView.instructionText.text = instruction ?? string.Empty;
            SetCombatHelp(help);
            SetWarning(string.Empty);
        }

        private CombatOptionButtonView CreateOption(
            string title,
            string detail,
            bool interactable,
            Action submit,
            Action preview,
            Color accent)
        {
            int version = optionsVersion;
            CombatOptionButtonView option = Instantiate(
                sceneView.optionTemplate,
                sceneView.optionsContent);
            option.name = "Option " + optionViews.Count;
            option.gameObject.SetActive(true);
            option.Bind(
                title,
                detail?.Split('\n')[0].Split('|')[0],
                interactable,
                () =>
                {
                    if (version != optionsVersion || sceneView.panels.IsTransitioning || sceneView.panels.Page == CombatPanelPage.Inspection || lastOptionSubmitFrame == Time.frameCount ||
                        submitReleaseRequired || narrativePresentationActive || sceneView.presentationPlayer.IsOpening ||
                        sceneView.presentationPlayer.IsClosing || session?.Phase != CombatPhase.PlayerSelection) return;
                    lastOptionSubmitFrame = Time.frameCount;
                    submitReleaseRequired = IsSubmitHeld();
                    EventSystem.current?.SetSelectedGameObject(option.gameObject);
                    submit?.Invoke();
                },
                () =>
                {
                    if (version != optionsVersion || narrativePresentationActive || session?.Phase != CombatPhase.PlayerSelection) return;
                    lastFocusedOption = option.Button;
                    preview?.Invoke();
                },
                accent);
            optionViews.Add(option);
            RefreshResponsiveOptionLayout();
            return option;
        }

        private void ClearOptions()
        {
            optionsVersion++;
            lastFocusedOption = null;
            rememberedCommandButton = null;
            if (sceneView == null ||
                sceneView.optionsContent == null ||
                sceneView.optionTemplate == null)
            {
                optionViews.Clear();
                return;
            }
            foreach (var option in optionViews)
            {
                option.gameObject.SetActive(false);
                Destroy(option.gameObject);
            }
            optionViews.Clear();
            sceneView.optionsScrollRect.verticalNormalizedPosition = 1f;
            if (session != null && (selectionMode == SelectionMode.Commands || selectionMode == SelectionMode.Techniques || selectionMode == SelectionMode.Items))
                LayoutCombatants();
        }

        private void RefreshResponsiveOptionLayout()
        {
            lastUiScreenWidth = Screen.width;
            lastUiScreenHeight = Screen.height;
            if (sceneView == null ||
                sceneView.optionsContent == null ||
                sceneView.optionsScrollRect == null || sceneView.optionsScrollRect.viewport == null)
            {
                return;
            }

            int columns = selectionMode == SelectionMode.Items || selectionMode == SelectionMode.Targets || selectionMode == SelectionMode.Reserves ? 1 : 4;
            sceneView.SetCommandLayout(selectionMode == SelectionMode.Resolving, selectionMode == SelectionMode.Result);
            sceneView.FitOptionColumns(columns);
            lastOptionViewportSize = sceneView.optionsScrollRect.viewport.rect.size;
        }

        private void SelectFirstOption(Button preferredButton = null)
        {
            if (!string.IsNullOrEmpty(targetReturnTitle) && selectionMode != SelectionMode.Targets)
            {
                var restored = optionViews.FirstOrDefault(option => option.Title == targetReturnTitle && option.Button.interactable);
                targetReturnTitle = null;
                if (restored != null) { SelectSelectable(restored.Button); sceneView.optionsScrollRect.verticalNormalizedPosition = targetReturnScroll; return; }
            }
            if (preferredButton != null && preferredButton.interactable)
            {
                SelectSelectable(preferredButton);
                return;
            }

            for (int i = 0; i < optionViews.Count; i++)
            {
                Button button = optionViews[i].Button;
                if (button != null && button.interactable)
                {
                    SelectSelectable(button);
                    return;
                }
            }
            SelectSelectable(sceneView.backButton);
        }

        private static bool IsSubmitHeld()
        {
            var module = EventSystem.current?.currentInputModule as InputSystemUIInputModule;
            return module?.submit?.action?.IsPressed() == true || module?.leftClick?.action?.IsPressed() == true ||
                Mouse.current?.leftButton.isPressed == true;
        }

        private void AppendEvents(IReadOnlyList<CombatEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                string line = FormatEvent(events[i]);
                if (!string.IsNullOrWhiteSpace(line))
                {
                    AddLog(line);
                }
            }
        }

        private void AddLog(string line)
        {
            if (sceneView?.eventText != null) sceneView.eventText.text = line ?? string.Empty;
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }
            logLines.Add(line);
            if (logLines.Count > MaximumLogLines)
            {
                logLines.RemoveRange(0, logLines.Count - MaximumLogLines);
            }
            RefreshLog();
        }

        private void RefreshLog()
        {
            if (sceneView == null || sceneView.logText == null)
            {
                return;
            }
            sceneView.logText.text = string.Join("\n", logLines);
            Canvas.ForceUpdateCanvases();
            sceneView.logScrollRect.verticalNormalizedPosition = 0f;
        }

        private void SetCombatLogOpen(bool open, bool playSound)
        {
            open = false; // Retain diagnostic history, not the removed on-screen log panel.
            combatLogOpen = open;
            if (sceneView?.logRoot != null)
            {
                sceneView.logRoot.SetActive(open);
                RectTransform parent = sceneView.logRoot.transform.parent as
                    RectTransform;
                if (parent != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
                }
            }
            RefreshCombatLogToggleLabel();
            if (playSound)
            {
                UIAudioService.Play(open ? UISound.Submit : UISound.Back);
            }
        }

        private void RefreshCombatLogToggleLabel()
        {
            if (sceneView?.logToggleButtonLabel == null)
            {
                return;
            }
            sceneView.logToggleButtonLabel.text = combatLogOpen
                ? Localize(
                    "button.log_close",
                    "Hide log",
                    "Nascondi registro")
                : Localize(
                    "button.log_open",
                    "Show log",
                    "Mostra registro");
        }

        private string FormatEvent(CombatEvent combatEvent)
        {
            CombatantState actor = session.FindCombatant(combatEvent.ActorRuntimeId) ??
                session.Participants.FirstOrDefault(member => member.RuntimeId == combatEvent.ActorRuntimeId);
            CombatantState target = session.FindCombatant(
                combatEvent.TargetRuntimeId);
            string actorName = actor?.DisplayName ?? string.Empty;
            string targetName = target?.DisplayName ?? string.Empty;
            switch (combatEvent.Kind)
            {
                case CombatEventKind.Switched:
                    return Localize("log.switch", "{0} switches with {1}.", "{0} lascia il posto a {1}.", actorName, targetName);
                case CombatEventKind.ChargePrepared:
                    return string.Format(ResolveHint(activeEncounter?.TutorialHints?.chargePrepared,
                        Localize("charge.prepared_named", "{0} prepared against {{0}}. Release next round.",
                            "{0} preparata su {{0}}. Rilascio previsto nel prossimo round.", ResolveEventActionLabel(combatEvent.Detail))), targetName);
                case CombatEventKind.ChargeCancelled:
                    return ResolveHint(activeEncounter?.TutorialHints?.chargeCancelled,
                        Localize("charge.cancelled_named", "{0} cancelled.", "{0}: carica annullata.", ResolveEventActionLabel(combatEvent.Detail)));
                case CombatEventKind.ChargeReleased:
                    return Localize("charge.released_named", "{0} released against {1}.", "{0}: rilascio su {1}.", ResolveEventActionLabel(combatEvent.Detail), targetName);
                case CombatEventKind.Action:
                    return Localize(
                        "log.action",
                        "{0} uses {1}.",
                        "{0} usa {1}.",
                        actorName,
                        ResolveEventActionLabel(combatEvent.Detail));
                case CombatEventKind.Damage:
                    return Localize(
                        combatEvent.Critical
                            ? "log.damage_critical"
                            : "log.damage",
                        combatEvent.Critical
                            ? "{0} takes {1} damage. Critical hit!"
                            : "{0} takes {1} damage.",
                        combatEvent.Critical
                            ? "{0} subisce {1} danni. Colpo critico!"
                            : "{0} subisce {1} danni.",
                        targetName,
                        combatEvent.Amount);
                case CombatEventKind.Healing:
                    return Localize(
                        "log.healing",
                        "{0} recovers {1} HP.",
                        "{0} recupera {1} PS.",
                        targetName,
                        combatEvent.Amount);
                case CombatEventKind.Miss:
                    return Localize(
                        "log.miss",
                        "{0}'s attack misses {1}.",
                        "L'attacco di {0} manca {1}.",
                        actorName,
                        targetName);
                case CombatEventKind.Guard:
                    return Localize(
                        "log.guard",
                        "{0} takes a defensive stance.",
                        "{0} assume una posizione difensiva.",
                        actorName);
                case CombatEventKind.Dodge:
                    return combatEvent.Detail == "dodge_triggered"
                        ? Localize(
                            "log.dodge_triggered",
                            "{0} avoids the hit and gains {1} Energy.",
                            "{0} evita il colpo e ottiene {1} Energia.",
                            targetName,
                            combatEvent.Amount)
                        : Localize(
                            "log.dodge_ready",
                            "{0} prepares to dodge.",
                            "{0} si prepara a schivare.",
                            actorName);
                case CombatEventKind.Energy:
                    return Localize(
                        "log.energy",
                        "{0} gains {1} Energy.",
                        "{0} ottiene {1} Energia.",
                        targetName,
                        combatEvent.Amount);
                case CombatEventKind.Modifier:
                    return Localize(
                        "log.modifier",
                        "{0}: {1}.",
                        "{0}: {1}.",
                        targetName,
                        ResolveModifierDetail(combatEvent.Detail));
                case CombatEventKind.StatusApplied:
                    if (combatEvent.Detail == "protected" && target?.EnemyDefinition?.AiProfile == EnemyAiProfile.OutletPulsator &&
                        !string.IsNullOrWhiteSpace(activeEncounter?.TutorialHints?.protectedApplied?.EntryKey))
                        return ResolveHint(activeEncounter.TutorialHints.protectedApplied, null);
                    if (combatEvent.Detail == "slowed" && target?.Side == CombatSide.Party &&
                        !string.IsNullOrWhiteSpace(activeEncounter?.TutorialHints?.slowedApplied?.EntryKey))
                        return string.Format(ResolveHint(activeEncounter.TutorialHints.slowedApplied, null), targetName);
                    return Localize(
                        "log.status_applied",
                        "{0} gains {1}.",
                        "{0} ottiene {1}.",
                        targetName,
                        ResolveStatusName(combatEvent.Detail));
                case CombatEventKind.StatusRemoved:
                    return Localize(
                        "log.status_removed",
                        "{0} is freed from {1}.",
                        "{0} viene liberato da {1}.",
                        targetName,
                        ResolveStatusName(combatEvent.Detail));
                case CombatEventKind.StatusResisted:
                    return Localize(
                        "log.status_resisted",
                        "{0} resists {1}.",
                        "{0} resiste a {1}.",
                        targetName,
                        ResolveStatusName(combatEvent.Detail));
                case CombatEventKind.Barrier:
                    if (combatEvent.Detail == "barrier_applied")
                    {
                        return Localize(
                            "log.barrier_applied",
                            "{0} gains a {1}-point Barrier.",
                            "{0} ottiene una Barriera da {1}.",
                            targetName,
                            combatEvent.Amount);
                    }
                    if (combatEvent.Detail == "barrier_absorbed")
                    {
                        return Localize(
                            "log.barrier_absorbed",
                            "{0}'s Barrier absorbs {1} damage.",
                            "La Barriera di {0} assorbe {1} danni.",
                            targetName,
                            combatEvent.Amount);
                    }
                    return Localize(
                        "log.barrier_expired",
                        "{0}'s Barrier expires.",
                        "La Barriera di {0} svanisce.",
                        targetName);
                case CombatEventKind.Knockout:
                    return Localize(
                        "log.knockout",
                        "{0} is knocked out.",
                        "{0} e fuori combattimento.",
                        targetName);
                case CombatEventKind.Failed:
                    return ResolveFailureEvent(combatEvent.Detail, actorName);
                case CombatEventKind.Victory:
                    return Localize(
                        "log.victory",
                        "The enemy formation is defeated.",
                        "La formazione nemica \u00e8 sconfitta.");
                case CombatEventKind.Defeat:
                    return Localize(
                        "log.defeat",
                        "The party is defeated.",
                        "Il party \u00e8 sconfitto.");
                case CombatEventKind.Escaped:
                    return Localize(
                        "log.escaped",
                        "The party escapes.",
                        "Il party fugge.");
                default:
                    return string.Empty;
            }
        }

        private string ResolveFeedbackText(CombatEvent combatEvent)
        {
            if (combatEvent == null)
            {
                return string.Empty;
            }

            switch (combatEvent.Kind)
            {
                case CombatEventKind.Damage:
                    return combatEvent.Critical
                        ? Localize(
                            "feedback.critical_damage",
                            "Critical -{0}",
                            "Critico -{0}",
                            combatEvent.Amount)
                        : Localize(
                            "feedback.damage",
                            "-{0}",
                            "-{0}",
                            combatEvent.Amount);
                case CombatEventKind.Healing:
                    return Localize(
                        "feedback.healing",
                        "+{0} HP",
                        "+{0} PS",
                        combatEvent.Amount);
                case CombatEventKind.Energy:
                    return combatEvent.Amount > 0
                        ? Localize(
                            "feedback.energy",
                            "+{0} EN",
                            "+{0} EN",
                            combatEvent.Amount)
                        : string.Empty;
                case CombatEventKind.Miss:
                    return Localize(
                        "feedback.miss",
                        "Miss",
                        "Mancato");
                case CombatEventKind.Guard:
                    return Localize(
                        "feedback.guard",
                        "Guard",
                        "Difesa");
                case CombatEventKind.Dodge:
                    return Localize(
                        "feedback.dodge",
                        "Dodge",
                        "Schivata");
                case CombatEventKind.Modifier:
                    return ResolveModifierDetail(combatEvent.Detail);
                case CombatEventKind.StatusApplied:
                    return ResolveStatusName(combatEvent.Detail);
                case CombatEventKind.StatusRemoved:
                    return Localize(
                        "feedback.status_removed",
                        "Cleansed",
                        "Rimosso");
                case CombatEventKind.StatusResisted:
                    return Localize(
                        "feedback.status_resisted",
                        "Resisted",
                        "Resistito");
                case CombatEventKind.Barrier:
                    return combatEvent.Detail == "barrier_absorbed"
                        ? Localize(
                            "feedback.barrier_absorbed",
                            "Barrier -{0}",
                            "Barriera -{0}",
                            combatEvent.Amount)
                        : combatEvent.Detail == "barrier_applied"
                            ? Localize(
                                "feedback.barrier_applied",
                                "Barrier +{0}",
                                "Barriera +{0}",
                                combatEvent.Amount)
                            : string.Empty;
                case CombatEventKind.Item:
                    return Localize(
                        "feedback.item",
                        "Item",
                        "Oggetto");
                case CombatEventKind.Knockout:
                    return Localize(
                        "feedback.knockout",
                        "K.O.",
                        "K.O.");
                case CombatEventKind.Failed:
                    return Localize(
                        "feedback.failed",
                        "Failed",
                        "Fallita");
                case CombatEventKind.Victory:
                    return Localize(
                        "feedback.victory",
                        "Victory",
                        "Vittoria");
                case CombatEventKind.Defeat:
                    return Localize(
                        "feedback.defeat",
                        "Defeat",
                        "Sconfitta");
                case CombatEventKind.Escaped:
                    return Localize(
                        "feedback.escaped",
                        "Escaped",
                        "Fuga");
                default:
                    return string.Empty;
            }
        }

        private string ResolveFailureEvent(string detail, string actorName)
        {
            if (detail == "escape_failed")
            {
                return Localize(
                    "log.escape_failed",
                    "{0} cannot find a way out.",
                    "{0} non trova una via di fuga.",
                    actorName);
            }
            if (detail == "item_no_effect")
            {
                return Localize(
                    "log.item_no_effect",
                    "The item has no valid effect.",
                    "L'oggetto non produce alcun effetto valido.");
            }
            if (detail == "action_blocked_by_status")
            {
                return Localize(
                    "log.action_blocked",
                    "{0} cannot act.",
                    "{0} non pu\u00f2 agire.",
                    actorName);
            }
            return Localize(
                "log.action_failed",
                "{0}'s action fails.",
                "L'azione di {0} fallisce.",
                actorName);
        }

        private string ResolveEventActionLabel(string detail)
        {
            if (Enum.TryParse(detail, true, out CombatCommandType command))
            {
                return ResolveCommandLabel(command);
            }
            foreach (var combatant in session.Party.Concat(session.Enemies))
            {
                var techniques = combatant.Side == CombatSide.Enemy
                    ? combatant.EnemyDefinition?.Techniques : combatant.CharacterDefinition?.Techniques;
                if (techniques == null) continue;
                foreach (var technique in techniques)
                    if (technique != null && technique.TechniqueId == detail) return technique.DisplayName.Resolve();
            }
            return detail;
        }

        private string ResolveValidationError(string error)
        {
            switch (error)
            {
                case "not_enough_energy":
                    return Localize(
                        "warning.energy",
                        "Not enough Energy.",
                        "Energia insufficiente.");
                case "bag_committed":
                    return Localize(
                        "warning.bag_committed",
                        "The Bag is already committed this round.",
                        "La Borsa \u00e8 gi\u00e0 stata pianificata in questo round.");
                case "heal_spent":
                    return Localize(
                        "warning.heal_spent",
                        "This character has already used the universal Heal.",
                        "Questo personaggio ha gi\u00e0 usato la Cura universale.");
                case "technique_blocked":
                    return Localize(
                        "warning.technique_blocked",
                        "A status prevents Techniques.",
                        "Uno status impedisce le Tecniche.");
                case "technique_spent":
                    return Localize(
                        "warning.technique_spent",
                        "This Technique can be used only once per battle.",
                        "Questa Tecnica pu\u00f2 essere usata una sola volta per battaglia.");
                case "dodge_blocked":
                    return Localize(
                        "warning.dodge_blocked",
                        "A status prevents Dodge.",
                        "Uno status impedisce Schiva.");
                case "escape_blocked":
                    return Localize(
                        "warning.escape_blocked",
                        "A status prevents escape.",
                        "Uno status impedisce la fuga.");
                case "self_target_forbidden":
                    return Localize(
                        "warning.self_target_forbidden",
                        "This Technique must target another ally.",
                        "Questa Tecnica deve bersagliare un altro alleato.");
                case "invalid_healing_target":
                case "invalid_reserve":
                case "invalid_target":
                    return Localize(
                        "warning.target",
                        "That target is not compatible.",
                        "Quel bersaglio non \u00e8 compatibile.");
                default:
                    return Localize(
                        "warning.action",
                        "That action cannot be planned.",
                        "Quell'azione non pu\u00f2 essere pianificata.");
            }
        }

        private string ResolveActionLabel(CombatActionSelection action)
        {
            if (action == null)
            {
                return string.Empty;
            }
            if (action.Command == CombatCommandType.Technique)
            {
                return action.Technique?.DisplayName.Resolve() ??
                    ResolveCommandLabel(action.Command);
            }
            if (action.Command == CombatCommandType.Item)
            {
                return action.Item?.DisplayName.Resolve() ??
                    ResolveCommandLabel(action.Command);
            }
            return ResolveCommandLabel(action.Command);
        }

        private string ResolveCommandLabel(CombatCommandType command)
        {
            switch (command)
            {
                case CombatCommandType.Switch:
                    return Localize("menu.switch", "Switch", "Cambio");
                case CombatCommandType.Attack:
                    return Localize("command.attack", "Attack", "Attacca");
                case CombatCommandType.Defend:
                    return Localize("command.defend", "Defend", "Difendi");
                case CombatCommandType.Dodge:
                    return Localize("command.dodge", "Dodge", "Schiva");
                case CombatCommandType.Heal:
                    return Localize("command.heal", "Heal", "Cura");
                case CombatCommandType.Item:
                    return Localize("command.item", "Bag", "Borsa");
                case CombatCommandType.Technique:
                    return Localize(
                        "command.technique",
                        "Technique",
                        "Tecnica");
                case CombatCommandType.Escape:
                    return Localize("command.escape", "Escape", "Fuggi");
                default:
                    return command.ToString();
            }
        }

        private string ResolveTargetsLabel(CombatActionSelection action)
        {
            if (action.TargetRuntimeIds.Count == 0)
            {
                if (action.Technique != null)
                {
                    return ResolveTargetLabel(action.Technique.Target);
                }
                if (action.Item != null &&
                    action.Item.Target == ItemTarget.AllPartyMembers)
                {
                    return Localize(
                        "target.all_allies",
                        "All allies",
                        "Tutti gli alleati");
                }
                return string.Empty;
            }

            var names = new List<string>();
            for (int i = 0; i < action.TargetRuntimeIds.Count; i++)
            {
                CombatantState target = session.FindCombatant(
                    action.TargetRuntimeIds[i]);
                if (target != null)
                {
                    names.Add(target.DisplayName);
                }
            }
            return string.Join(", ", names);
        }

        private string ResolveTargetLabel(TechniqueTarget target)
        {
            switch (target)
            {
                case TechniqueTarget.Self:
                    return Localize("target.self", "Self", "Se stesso");
                case TechniqueTarget.SingleAlly:
                    return Localize(
                        "target.single_ally",
                        "One ally",
                        "Un alleato");
                case TechniqueTarget.AllAllies:
                    return Localize(
                        "target.all_allies",
                        "All allies",
                        "Tutti gli alleati");
                case TechniqueTarget.SingleEnemy:
                    return Localize(
                        "target.single_enemy",
                        "One enemy",
                        "Un nemico");
                case TechniqueTarget.AllEnemies:
                    return Localize(
                        "target.all_enemies",
                        "All enemies",
                        "Tutti i nemici");
                case TechniqueTarget.AnyCombatant:
                    return Localize(
                        "target.any",
                        "Any combatant",
                        "Qualsiasi combattente");
                default:
                    return Localize(
                        "target.everyone",
                        "All combatants",
                        "Tutti i combattenti");
            }
        }

        private string ResolvePhaseLabel(CombatPhase phase)
        {
            switch (phase)
            {
                case CombatPhase.PlayerSelection:
                    return Localize(
                        "phase.planning",
                        "Planning",
                        "Pianificazione");
                case CombatPhase.RoundPreview:
                    return Localize(
                        "phase.preview",
                        "Timeline",
                        "Sequenza");
                case CombatPhase.Resolving:
                    return Localize(
                        "phase.resolving",
                        "Resolving",
                        "Risoluzione");
                case CombatPhase.Victory:
                    return Localize("phase.victory", "Victory", "Vittoria");
                case CombatPhase.Defeat:
                    return Localize("phase.defeat", "Defeat", "Sconfitta");
                case CombatPhase.Escaped:
                    return Localize("phase.escaped", "Escaped", "Fuga");
                default:
                    return string.Empty;
            }
        }

        private string ResolveStatusName(string statusId)
        {
            StatusDefinition definition = contentCatalog?.FindStatus(statusId);
            if (definition != null)
            {
                return definition.DisplayName.Resolve();
            }
            switch (statusId)
            {
                case "common_status":
                case "common_statuses":
                    return Localize(
                        "status.common_effects",
                        "common effects",
                        "effetti comuni");
                case "control_status":
                case "control_statuses":
                    return Localize(
                        "status.control_effects",
                        "control effects",
                        "effetti di controllo");
                case "positive_status":
                    return Localize(
                        "status.positive_effect",
                        "a positive effect",
                        "un effetto positivo");
                case "negative_modifiers_removed":
                    return Localize(
                        "status.negative_effects",
                        "negative effects",
                        "effetti negativi");
                case "initiative_delay":
                    return Localize(
                        "status.initiative_delay",
                        "initiative delay",
                        "ritardo d'iniziativa");
                default:
                    return string.IsNullOrWhiteSpace(statusId)
                        ? Localize("status.effect", "an effect", "un effetto")
                        : statusId.Replace('_', ' ');
            }
        }

        private string ResolveModifierLabel(CombatModifierState modifier)
        {
            string label = ResolveModifierDetail(modifier.Kind.ToString());
            if (modifier.Kind == CombatModifierKind.EvasionUntilNextAction)
                return label + " (" + ModifierDuration(modifier) + ")";
            return modifier.RemainingRounds > 0
                ? label + " " + modifier.RemainingRounds
                : label;
        }

        private string ResolveModifierDetail(string detail)
        {
            switch (detail)
            {
                case "AttackPercent":
                    return Localize("modifier.attack", "Attack", "Attacco");
                case "DefensePercent":
                    return Localize("modifier.defense", "Defense", "Difesa");
                case "TechniquePercent":
                    return Localize(
                        "modifier.technique",
                        "Technique",
                        "Tecnica");
                case "SpeedPercent":
                    return Localize("modifier.speed", "Speed", "Velocit\u00e0");
                case "EvasionFlat":
                case "EvasionUntilNextAction":
                    return Localize(
                        "modifier.evasion",
                        "Evasion",
                        "Elusione");
                case "PeriodicHealPercent":
                    return Localize(
                        "modifier.thread",
                        "Thread",
                        "Filo");
                case "Provoke":
                    return Localize(
                        "modifier.provoke",
                        "Provoked",
                        "Provocato");
                case "AbyssalMark":
                    return Localize(
                        "modifier.abyssal_mark",
                        "Abyssal Mark",
                        "Marchio abissale");
                case "NextAttackInfallible":
                    return Localize(
                        "modifier.infallible",
                        "Certain strike",
                        "Colpo certo");
                case "TechniqueCostReduction":
                    return Localize(
                        "modifier.discount",
                        "Technique discount",
                        "Sconto Tecnica");
                case "formation_analyzed":
                    return Localize(
                        "modifier.analysis",
                        "Formation analyzed",
                        "Formazione analizzata");
                case "negative_modifiers_removed":
                    return Localize(
                        "modifier.cleansed",
                        "Negative effects removed",
                        "Effetti negativi rimossi");
                case "initiative_advanced":
                    return Localize(
                        "modifier.initiative_advanced",
                        "Initiative advanced",
                        "Iniziativa anticipata");
                case "initiative_delayed":
                    return Localize(
                        "modifier.initiative_delayed",
                        "Initiative delayed",
                        "Iniziativa ritardata");
                case "timeline_reordered":
                    return Localize(
                        "modifier.timeline_reordered",
                        "Timeline reordered",
                        "Sequenza riordinata");
                default:
                    return detail;
            }
        }

        private static string ResolveHint(LocalizedGameText text, string fallback)
        {
            return !string.IsNullOrWhiteSpace(text?.EntryKey) ? text.Resolve() : fallback;
        }

        private bool IsTutorialSupport(TechniqueDefinition technique)
        {
            return technique != null && !string.IsNullOrWhiteSpace(activeEncounter?.TutorialHints?.supportTechniqueId) &&
                string.Equals(technique.TechniqueId, activeEncounter.TutorialHints.supportTechniqueId, StringComparison.OrdinalIgnoreCase);
        }

        private bool HasSupportTutorial(CombatantState actor)
        {
            if (actor.CharacterDefinition?.Techniques == null) return false;
            foreach (var technique in actor.CharacterDefinition.Techniques)
                if (IsTutorialSupport(technique) && session.IsTechniqueAvailable(actor, technique)) return true;
            return false;
        }

        private string GetDefenseHint(CombatantState enemy)
        {
            var hints = activeEncounter?.TutorialHints;
            if (enemy == null || enemy.IsDefeated || string.IsNullOrWhiteSpace(hints?.defendingEnemyId) ||
                !string.Equals(enemy.DefinitionId, hints.defendingEnemyId, StringComparison.OrdinalIgnoreCase)) return null;
            if (enemy.IsGuarding) return ResolveHint(hints.defenseActive, null);
            return null;
        }

        private bool HasAvailableTechnique(CombatantState actor)
        {
            IReadOnlyList<TechniqueDefinition> techniques =
                actor.CharacterDefinition?.Techniques;
            if (techniques == null)
            {
                return false;
            }
            for (int i = 0; i < techniques.Count; i++)
            {
                TechniqueDefinition technique = techniques[i];
                if (session.IsTechniqueAvailable(
                        actor,
                        technique))
                {
                    return true;
                }
            }
            return false;
        }

        private bool CanUseUniversalHeal(CombatantState actor)
        {
            bool healer = actor.CharacterDefinition != null &&
                actor.CharacterDefinition.Role == CharacterRole.Healer;
            return (healer || !actor.UniversalHealUsed) &&
                WoundedCombatants(session.Party).Count > 0;
        }

        private bool HasCombatItem()
        {
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                InventoryItemSaveData savedItem = inventory.Items[i];
                ConsumableItemDefinition item = savedItem != null
                    ? inventory.FindDefinition(savedItem.itemId) as
                        ConsumableItemDefinition
                    : null;
                if (item != null &&
                    savedItem.quantity > 0 &&
                    item.CanUseIn(ItemUsageContext.Combat) &&
                    CanItemAffectAnyone(item))
                {
                    return true;
                }
            }
            return false;
        }

        private bool CanItemAffectAnyone(ConsumableItemDefinition item)
        {
            return session != null && session.Party.Any(target => session.CanItemAffectTarget(item, target));
        }

        private static List<CombatantState> LivingCombatants(
            IReadOnlyList<CombatantState> source)
        {
            var values = new List<CombatantState>();
            for (int i = 0; i < source.Count; i++)
            {
                if (!source[i].IsDefeated)
                {
                    values.Add(source[i]);
                }
            }
            return values;
        }

        private static List<CombatantState> WoundedCombatants(
            IReadOnlyList<CombatantState> source)
        {
            var values = new List<CombatantState>();
            for (int i = 0; i < source.Count; i++)
            {
                if (!source[i].IsDefeated &&
                    source[i].CurrentHealth < source[i].MaximumHealth)
                {
                    values.Add(source[i]);
                }
            }
            return values;
        }

        private static List<CombatantState> DefeatedCombatants(
            IReadOnlyList<CombatantState> source)
        {
            var values = new List<CombatantState>();
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i].IsDefeated)
                {
                    values.Add(source[i]);
                }
            }
            return values;
        }

        private static bool HasLivingCombatant(
            IReadOnlyList<CombatantState> source)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (!source[i].IsDefeated)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasConsciousCombatant(
            IReadOnlyList<CombatantState> source)
        {
            return HasLivingCombatant(source);
        }

        private void SetWarning(string warning)
        {
            sceneView.warningText.text = warning ?? string.Empty;
            sceneView.warningText.gameObject.SetActive(
                !string.IsNullOrWhiteSpace(warning));
            sceneView.RefreshCommandSizing();
        }

        private void SetOptionDetails(string title, string help, bool required = false)
        {
            sceneView.actorText.text = title;
            SetCombatHelp(help, required);
        }

        private void SetCombatHelp(string help, bool required = false)
        {
            if (sceneView?.helpText == null)
            {
                return;
            }
            bool showHints = required || GameSettingsStore.CombatHints || GetTutorialDirector() != null;
            sceneView.helpText.text = showHints
                ? help ?? string.Empty
                : string.Empty;
            sceneView.helpText.gameObject.SetActive(showHints);
            sceneView.RefreshCommandSizing();
            var helpScroll = sceneView.helpText.GetComponentInParent<ScrollRect>(true);
            if (helpScroll != null) helpScroll.verticalNormalizedPosition = 1;
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (sceneView == null)
            {
                return;
            }
            RefreshStaticText();
            if (session != null && sceneView.panels.Page == CombatPanelPage.Inspection && !sceneView.panels.IsTransitioning)
            {
                var inspected = session.FindCombatant(inspectedRuntimeId);
                if (inspected != null) PopulateInspection(inspected);
                return;
            }
            if (session != null)
            {
                RefreshAllState();
                if (selectionMode == SelectionMode.Result) RenderResult(false);
            }
        }

        private static void ClearGeneratedViews(
            RectTransform parent,
            GameObject template)
        {
            if (parent == null)
            {
                return;
            }
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (child == template)
                {
                    continue;
                }
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static void SelectSelectable(Selectable selectable)
        {
            if (selectable == null || !selectable.IsInteractable())
            {
                return;
            }
            EventSystem.current?.SetSelectedGameObject(selectable.gameObject);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }
            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        private static string Localize(
            string key,
            string englishFallback,
            string italianFallback,
            params object[] arguments)
        {
            string value = string.Empty;
            try
            {
                value = LocalizationSettings.StringDatabase.GetLocalizedString(
                    LocalizationTable,
                    key,
                    arguments,
                    LocalizationSettings.SelectedLocale);
            }
            catch (Exception)
            {
                // Fallbacks keep combat usable while Localization initializes.
            }

            if (string.IsNullOrWhiteSpace(value) ||
                value.StartsWith(
                    "No translation found for",
                    StringComparison.Ordinal))
            {
                bool italian = LocalizationSettings.SelectedLocale != null
                    ? LocalizationSettings.SelectedLocale.Identifier.Code
                        .StartsWith(
                            "it",
                            StringComparison.OrdinalIgnoreCase)
                    : PlayerPrefs.GetString("divinium.language", "en")
                        .StartsWith(
                            "it",
                            StringComparison.OrdinalIgnoreCase);
                value = italian ? italianFallback : englishFallback;
                if (arguments != null && arguments.Length > 0)
                {
                    value = string.Format(value, arguments);
                }
            }
            return value;
        }
    }
}
