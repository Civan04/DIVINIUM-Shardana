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
            Targets,
            Preview,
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
        private readonly List<CombatTimelineItemView> timelineItems =
            new List<CombatTimelineItemView>();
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
        private int resolvedTimelineCount;
        private int lastUiScreenWidth = -1;
        private int lastUiScreenHeight = -1;
        private Vector2 lastBattlefieldSize;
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
            if (session == null)
            {
                return;
            }

            if (lastUiScreenWidth != Screen.width ||
                lastUiScreenHeight != Screen.height || lastBattlefieldSize != sceneView.battlefieldBounds.rect.size)
            {
                RefreshResponsiveOptionLayout();
                LayoutCombatants();
                lastBattlefieldSize = sceneView.battlefieldBounds.rect.size;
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
                IsTechniqueUnlocked);
            session.Start(encounter, partyCombatants, enemyCombatants);
            rememberedPlayerActions.Clear();
            rememberedTargetIds.Clear();
            activeEncounter = encounter;
            encounterSource = source;
            CollectNarrativeHandlers();
            NotifyNarrativeEncounterStarted();
            selectionMode = SelectionMode.None;
            outcomeCommitted = false;
            committedResult = null;
            resolvedTimelineCount = 0;
            logLines.Clear();

            GameplayTimeCoordinator.Pause(this);
            saveSession?.SuspendSaving(this);
            CursorStateCoordinator.RequestVisible(this);
            musicPlayer?.PlayEncounter(encounter);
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
                actionPresentationDelay <= 0.02f);
            UIAudioService.Play(UISound.Submit);
            return true;
        }

        public bool HasRequiredParty(EncounterDefinition encounter)
        {
            return encounter != null && party != null && encounter.AllowsParty(party.ActiveCharacterIds);
        }

        public void ConfirmRound()
        {
            if (session == null ||
                selectionMode != SelectionMode.Preview ||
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
            resolvedTimelineCount = 0;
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
                yield return sceneView.presentationPlayer.PlayClosing();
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
            sceneView.confirmButton.onClick.AddListener(ConfirmRound);
            sceneView.undoButton.onClick.AddListener(UndoLastAction);
            sceneView.backButton.onClick.AddListener(HandleBackInput);
            sceneView.logToggleButton.onClick.AddListener(ToggleCombatLog);
            sceneView.resultContinueButton.onClick.AddListener(
                ContinueAfterResult);
        }

        private List<CombatantState> BuildPartyCombatants()
        {
            var combatants = new List<CombatantState>();
            IReadOnlyList<string> activeIds = party.ActiveCharacterIds;
            for (int i = 0;
                 i < activeIds.Count &&
                 combatants.Count < balanceProfile.MaximumCombatantsPerSide;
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
                    "party." + i + "." + definition.CharacterId,
                    i,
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
            if (session == null || session.Phase != CombatPhase.PlayerSelection)
            {
                return;
            }

            CombatantState actor = session.GetNextUnplannedPartyCombatant();
            if (actor == null)
            {
                if (session.PrepareRound())
                {
                    ShowRoundPreview();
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
                Localize(
                    "selection.actor",
                    "{0}'s action",
                    "Azione di {0}",
                    actor.DisplayName),
                Localize(
                    "selection.choose_command",
                    "Choose a command.",
                    "Scegli un comando."),
                Localize(
                    "help.command_default",
                    "Each conscious party member plans one action before the round begins.",
                    "Ogni membro cosciente del party pianifica un'azione prima dell'inizio del round."));
            if (GetTutorialDirector() != null)
            {
                sceneView.instructionText.text = GetTutorialText(1, sceneView.instructionText.text);
                SetCombatHelp(GetTutorialText(2, string.Empty) + "\n" + GetTutorialText(3, string.Empty));
            }
            ClearOptions();

            CreateOption(Localize("menu.action", "Action", "Azione"), string.Empty, true,
                () => ShowActions(actor), () => SetCombatHelp(Localize("menu.action_help", "Attack, defend, dodge or heal.", "Attacca, difendi, schiva o cura.")), PartyAccent);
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
            SelectFirstOption();
            if (GetTutorialDirector() == null && session.RoundNumber == 1 &&
                !string.IsNullOrWhiteSpace(activeEncounter?.OpeningInstruction?.EntryKey))
                SetCombatHelp(activeEncounter.OpeningInstruction.Resolve());
        }

        private void ShowActions(CombatantState actor)
        {
            if (session == null || session.Phase != CombatPhase.PlayerSelection || actor != session.GetNextUnplannedPartyCombatant()) return;
            selectionMode = SelectionMode.Commands;
            actionMenuOpen = true;
            SetSelectionState(Localize("selection.actor", "{0}'s action", "Azione di {0}", actor.DisplayName),
                Localize("selection.choose_action", "Choose an action.", "Scegli un'azione."),
                Localize("menu.action_help", "Attack, defend, dodge or heal.", "Attacca, difendi, schiva o cura."));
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
            SelectFirstOption();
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
            CreateOption(
                title,
                unavailable,
                available,
                () => SelectCommand(actor, command),
                () => SetCombatHelp(help),
                command == CombatCommandType.Escape
                    ? EnemyAccent
                    : PartyAccent);
        }

        private void SelectCommand(
            CombatantState actor,
            CombatCommandType command)
        {
            if (actor == null || session == null)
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
            actionMenuOpen = false;
            bool techniqueRequired = TryGetRequiredTechniqueId(
                actor,
                out string requiredTechniqueId);
            selectionMode = SelectionMode.Techniques;
            SetSelectionState(
                Localize(
                    "selection.technique_for",
                    "{0}: Techniques",
                    "{0}: Tecniche",
                    actor.DisplayName),
                Localize(
                    techniqueRequired
                        ? "selection.required_technique"
                        : "selection.choose_technique",
                    techniqueRequired
                        ? "Use the newly awakened Technique."
                        : "Choose a Technique.",
                    techniqueRequired
                        ? "Usa la Tecnica appena risvegliata."
                        : "Scegli una Tecnica."),
                Localize(
                    "hub.technique_help",
                    "Spend the selected character's Energy. Maximum 100 Energy.",
                    "Spendi l'Energia del personaggio selezionato. Massimo 100 Energia."));
            if (techniqueRequired)
            {
                sceneView.instructionText.text = GetTutorialText(9, sceneView.instructionText.text);
                SetCombatHelp(GetTutorialText(8, sceneView.helpText.text));
            }
            ClearOptions();

            IReadOnlyList<TechniqueDefinition> techniques =
                actor.CharacterDefinition?.Techniques;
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
                    CreateOption(
                        technique.DisplayName.Resolve(),
                        detail,
                        affordable,
                        () => SelectTechnique(actor, selectedTechnique),
                        () => SetCombatHelp(help),
                        PartyAccent);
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
            SelectFirstOption();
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
                        LivingCombatants(session.Party),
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
            actionMenuOpen = false;
            selectionMode = SelectionMode.Items;
            SetSelectionState(
                Localize(
                    "selection.bag_for",
                    "{0}: Bag",
                    "{0}: Borsa",
                    actor.DisplayName),
                Localize(
                    "selection.choose_item",
                    "Choose a combat item.",
                    "Scegli un oggetto da combattimento."),
                Localize(
                    "help.item_list",
                    "Only one Bag action can be committed by the party each round.",
                    "Il party puo pianificare una sola azione Borsa per round."));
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
                    "Quantita: {0}",
                    savedItem.quantity);
                string description = item.Description?.Resolve();
                if (!string.IsNullOrWhiteSpace(description))
                {
                    detail += " | " + description;
                }
                ConsumableItemDefinition selectedItem = item;
                CreateOption(
                    item.DisplayName.Resolve(),
                    detail,
                    CanItemAffectAnyone(item),
                    () => SelectItem(actor, selectedItem),
                    () => SetCombatHelp(detail),
                    PartyAccent);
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

            IReadOnlyList<CombatantState> targets =
                item.EffectKind == ConsumableEffectKind.ReviveHealthPercent
                    ? DefeatedCombatants(session.Party)
                    : LivingCombatants(session.Party);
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
                CombatOptionButtonView option = CreateOption(
                    candidate.DisplayName,
                    detail,
                    true,
                    () => QueueTargetedAction(actor, selectedTarget),
                    () => { SetCombatHelp(targetHelp, true); sceneView.HighlightTarget(candidate.RuntimeId); },
                    candidate.Side == CombatSide.Party
                        ? PartyAccent
                        : EnemyAccent);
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
                        "Il piano del round non e completo."));
                    UIAudioService.Play(UISound.Error);
                    return true;
                }
                ShowRoundPreview();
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
                rememberedPlayerActions.Add(session.PlayerActions[i]);
            }
        }

        private void TryRestoreRememberedPlayerActions()
        {
            if (!GameSettingsStore.RememberPreviousCombatCommands ||
                session == null ||
                session.Phase != CombatPhase.PlayerSelection)
            {
                return;
            }

            while (true)
            {
                CombatantState actor =
                    session.GetNextUnplannedPartyCombatant();
                if (actor == null)
                {
                    return;
                }

                CombatActionSelection remembered =
                    FindRememberedAction(actor.RuntimeId);
                if (remembered == null ||
                    !MatchesRequiredNarrativeTechnique(actor, remembered) ||
                    !session.TryQueueRememberedPlayerAction(
                        remembered,
                        out _))
                {
                    return;
                }
            }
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

        private void ShowRoundPreview()
        {
            selectionMode = SelectionMode.Preview;
            SetSelectionState(
                Localize(
                    "hub.preview_title",
                    "Confirm actions",
                    "Conferma azioni"),
                Localize(
                    "hub.preview_instruction",
                    "Review the order, then confirm the round.",
                    "Controlla l'ordine, poi conferma il round."),
                Localize(
                    "hub.preview_help",
                    "Actions will only execute after your confirmation.",
                    "Le azioni saranno eseguite soltanto dopo la conferma."));
            ClearOptions();
            resolvedTimelineCount = 0;
            RefreshAllState();
            RefreshButtons();
            SelectSelectable(sceneView.confirmButton);
            SetCombatHelp(ResolveHint(activeEncounter?.TutorialHints?.timelinePreview, sceneView.helpText.text));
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
                    "The projected timeline is resolved deterministically.",
                    "La sequenza prevista viene risolta in modo deterministico."));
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
                resolvedTimelineCount = i + 1;
                RefreshAllState();
                string defenseHint = null;
                foreach (var enemy in session.Enemies)
                    if (enemy.IsGuarding && !enemy.IsDefeated) defenseHint = GetDefenseHint(enemy) ?? defenseHint;
                if (!string.IsNullOrWhiteSpace(activeEncounter?.TutorialHints?.defendingEnemyId))
                    SetCombatHelp(defenseHint ?? Localize("resolution.help",
                        "The projected timeline is resolved deterministically.",
                        "La sequenza prevista viene risolta in modo deterministico."));
                yield return sceneView.presentationPlayer.PlayAction(
                    action,
                    resolution.Events,
                    combatantCards,
                    ResolveActionLabel(action),
                    ResolveFeedbackText,
                    actionPresentationDelay);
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
            resolvedTimelineCount = 0;
            TryRestoreRememberedPlayerActions();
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
            musicPlayer?.Stop();
            if (session.Outcome == CombatOutcome.Defeat)
            {
                gameOver?.PrepareForDefeat();
            }
            CommitOutcome();
            sceneView.selectionRoot.SetActive(false);
            sceneView.timelineRoot.SetActive(false);
            sceneView.resultRoot.SetActive(true);
            sceneView.resultContinueLabel.text = Localize(
                "result.continue",
                "Continue",
                "Continua");

            if (!outcomeCommitted)
            {
                sceneView.resultTitleText.text = Localize("result.save_failed", "Result not saved", "Esito non salvato");
                sceneView.resultBodyText.text = Localize("result.save_failed_body",
                    "The result could not be applied or saved. Rewards have not been applied. Retry before continuing.",
                    "Non e stato possibile applicare o salvare l'esito. Le ricompense non sono state applicate. Riprova prima di continuare.");
                sceneView.resultContinueLabel.text = Localize("result.retry_save", "Retry", "Riprova");
                SelectSelectable(sceneView.resultContinueButton);
                UIAudioService.Play(UISound.Error);
                return;
            }

            switch (session.Outcome)
            {
                case CombatOutcome.Victory:
                    sceneView.resultTitleText.text = Localize(
                        "result.victory",
                        "Victory",
                        "Vittoria");
                    sceneView.resultBodyText.text = BuildVictorySummary();
                    break;
                case CombatOutcome.Escaped:
                    sceneView.resultTitleText.text = Localize(
                        "result.escaped",
                        "Escaped",
                        "Fuga riuscita");
                    sceneView.resultBodyText.text = BuildEscapeSummary();
                    break;
                case CombatOutcome.Scripted:
                    sceneView.resultTitleText.text = Localize("result.scripted", "Encounter complete", "Incontro concluso");
                    sceneView.resultBodyText.text = BuildVictorySummary();
                    break;
                default:
                    sceneView.resultTitleText.text = Localize(
                        "result.defeat",
                        "Defeat",
                        "Sconfitta");
                    sceneView.resultBodyText.text = Localize(
                        "result.defeat_body",
                        "The party has fallen. Continue to choose where the journey will resume.",
                        "Il party e caduto. Continua per scegliere da dove riprendere il viaggio.");
                    break;
            }

            SelectSelectable(sceneView.resultContinueButton);
            UIAudioService.Play(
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
                sceneView.SetVisibleImmediate(false);
                if (!story.TryBeginSequence(request.SequenceId))
                {
                    narrativePresentationActive = false;
                    sceneView.SetVisibleImmediate(true);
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
                narrativePresentationActive = false;
                sceneView.SetVisibleImmediate(true);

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

        private string BuildVictorySummary()
        {
            var builder = new StringBuilder();
            builder.AppendLine(Localize(
                "result.victory_body",
                "The enemy formation has been defeated.",
                "La formazione nemica e stata sconfitta."));
            builder.AppendLine();
            builder.AppendLine(Localize(
                "result.bronze",
                "Bronze: +{0}",
                "Bronzo: +{0}",
                committedResult?.BronzeGained ?? 0));
            if (committedResult != null)
            {
                for (int i = 0; i < committedResult.Members.Count; i++)
                {
                    CombatMemberRewardResult member =
                        committedResult.Members[i];
                    builder.AppendLine(Localize(
                        "result.experience",
                        "{0}: +{1} EXP",
                        "{0}: +{1} ESP",
                        member.DisplayName,
                        member.Experience));
                    if (member.LeveledUp)
                    {
                        builder.AppendLine(Localize(
                            "result.level_up",
                            "{0} reached level {1}.",
                            "{0} ha raggiunto il livello {1}.",
                            member.DisplayName,
                            member.CurrentLevel));
                    }
                }
            }
            if (committedResult != null && committedResult.Items.Count > 0)
            {
                builder.AppendLine();
                builder.Append(Localize(
                    "result.items",
                    "Item rewards: {0}",
                    "Oggetti ricompensa: {0}",
                    FormatItemRewards()));
            }
            AppendQuestSummary(builder);
            return builder.ToString().TrimEnd();
        }

        private string FormatItemRewards()
        {
            var values = new List<string>();
            for (int i = 0;
                 committedResult != null &&
                 i < committedResult.Items.Count;
                 i++)
            {
                CombatItemRewardResult reward = committedResult.Items[i];
                ItemDefinition definition =
                    inventory.FindDefinition(reward.ItemId);
                values.Add(
                    (definition != null
                        ? definition.DisplayName.Resolve()
                        : reward.ItemId) +
                    " x" + reward.AcceptedQuantity +
                    (reward.OverflowQuantity > 0
                        ? Localize(
                            "result.item_pending",
                            " ({0} waiting for inventory space)",
                            " ({0} in attesa di spazio)",
                            reward.OverflowQuantity)
                        : string.Empty));
            }
            return string.Join(", ", values);
        }

        private string BuildEscapeSummary()
        {
            var builder = new StringBuilder();
            builder.Append(Localize(
                "result.escaped_body",
                "The party left the encounter. Current Health was preserved.",
                "Il party ha lasciato lo scontro. La Salute attuale e stata conservata."));
            if (committedResult != null &&
                committedResult.BronzeLost > 0)
            {
                builder.AppendLine();
                builder.Append(Localize(
                    "result.escape_bronze",
                    "Bronze lost: -{0}",
                    "Bronzo perso: -{0}",
                    committedResult.BronzeLost));
            }
            return builder.ToString();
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

            if (selectionMode == SelectionMode.Preview)
            {
                UndoLastAction();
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
            timelineItems.Clear();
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
            RefreshTimeline();
            RefreshButtons();
            RefreshLog();
        }

        private void RefreshHeader()
        {
            sceneView.encounterTitleText.text =
                activeEncounter?.DisplayName.Resolve() ?? string.Empty;
            string field = activeEncounter?.FieldConditionName.Resolve();
            sceneView.fieldConditionText.text = string.IsNullOrWhiteSpace(field)
                ? string.Empty
                : Localize(
                    "header.field",
                    "Field: {0}",
                    "Campo: {0}",
                    field);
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
                    BuildIntentLabel(combatant),
                    currentActor == combatant);
                combatantCards.Add(card);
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
                    BuildIntentLabel(combatant),
                    currentActor == combatant);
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
            string detail = Localize("hub.inspect_vitals", "{0} | HP {1}/{2} | Energy {3}/{4}", "{0} | PS {1}/{2} | Energia {3}/{4}",
                actor.DisplayName, actor.CurrentHealth, actor.MaximumHealth, actor.Energy, actor.MaximumEnergy);
            detail += "\n" + BuildStatusLabel(actor);
            string intent = BuildIntentLabel(actor);
            if (!string.IsNullOrEmpty(intent)) detail += "\n" + intent;
            if (actor.TalismanDefinition != null) detail += "\n" + actor.TalismanDefinition.DisplayName.Resolve();
            SetCombatHelp(detail, true);
        }

        private string BuildStatusLabel(CombatantState combatant)
        {
            if (combatant.IsDefeated)
            {
                return Localize("status.ko", "K.O.", "K.O.");
            }

            var statuses = new List<string>();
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
                    label += " (" + status.RemainingRounds + ")";
                }
                statuses.Add(label);
            }
            for (int i = 0; i < combatant.Modifiers.Count; i++)
            {
                CombatModifierState modifier = combatant.Modifiers[i];
                statuses.Add(ResolveModifierLabel(modifier));
            }
            if (statuses.Count > 4)
            {
                int hidden = statuses.Count - 3;
                statuses.RemoveRange(3, statuses.Count - 3);
                statuses.Add("+" + hidden);
            }
            return statuses.Count > 0
                ? string.Join(" | ", statuses)
                : Localize("status.ready", "Ready", "Pronto");
        }

        private string BuildIntentLabel(CombatantState combatant)
        {
            if (!combatant.IsDefeated)
                foreach (var charge in session.PreparedCharges)
                    if (charge.TargetRuntimeIds.Contains(combatant.RuntimeId))
                        return charge.ReleaseRound <= session.RoundNumber
                            ? Localize("charge.target_now_named", "[!] {0}: this round", "[!] {0}: questo round", charge.Technique.DisplayName.Resolve())
                            : Localize("charge.target_warning_named", "[!] {0}: next round", "[!] {0}: prossimo round", charge.Technique.DisplayName.Resolve());
            if (combatant.Side != CombatSide.Enemy || combatant.IsDefeated)
            {
                return string.Empty;
            }
            if (selectionMode == SelectionMode.Resolving)
                for (int i = 0; i < resolvedTimelineCount && i < session.Timeline.Count; i++)
                    if (session.Timeline[i].ActorRuntimeId == combatant.RuntimeId) return string.Empty;
            CombatActionSelection action = FindTimelineAction(
                combatant.RuntimeId);
            return action != null
                ? Localize(
                    "intent.revealed",
                    "Intent: {0}",
                    "Intento: {0}",
                    DescribeIntent(action, combatant))
                : Localize(
                    "intent.revealed_waiting",
                    "Intent: Revealed",
                    "Intento: Rivelato");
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

        private void RefreshTimeline()
        {
            ClearGeneratedViews(
                sceneView.timelineContent,
                sceneView.timelineItemTemplate.gameObject);
            timelineItems.Clear();
            bool hasTimeline = session.Timeline.Count > 0;
            sceneView.timelineRoot.SetActive(
                hasTimeline && (selectionMode == SelectionMode.Preview || selectionMode == SelectionMode.Resolving));
            if (!hasTimeline)
            {
                return;
            }

            for (int i = 0; i < session.Timeline.Count; i++)
            {
                CombatActionSelection action = session.Timeline[i];
                CombatantState actor = session.FindCombatant(
                    action.ActorRuntimeId);
                string actionLabel = actor?.Side == CombatSide.Enemy
                    ? DescribeIntent(action, actor) : ResolveActionLabel(action);
                CombatTimelineItemView item = Instantiate(
                    sceneView.timelineItemTemplate,
                    sceneView.timelineContent);
                item.name = "Timeline " + i;
                item.gameObject.SetActive(true);
                item.Apply(
                    i + 1,
                    actor?.DisplayName ?? action.ActorRuntimeId,
                    actionLabel,
                    actor?.Side ?? CombatSide.Enemy,
                    i < resolvedTimelineCount);
                timelineItems.Add(item);
            }
        }

        private void RefreshButtons()
        {
            if (session == null)
            {
                return;
            }
            bool resolving = selectionMode == SelectionMode.Resolving;
            bool result = selectionMode == SelectionMode.Result;
            sceneView.confirmButton.gameObject.SetActive(!result && selectionMode == SelectionMode.Preview);
            sceneView.undoButton.gameObject.SetActive(!result);
            sceneView.backButton.gameObject.SetActive(!result);
            sceneView.confirmButton.interactable =
                selectionMode == SelectionMode.Preview &&
                session.CanConfirmRound();
            sceneView.undoButton.interactable =
                !resolving &&
                session.PlayerActions.Count > 0;
            sceneView.backButton.interactable = !resolving;
            sceneView.SetCommandLayout(selectionMode == SelectionMode.Preview, resolving, result);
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
            CombatOptionButtonView option = Instantiate(
                sceneView.optionTemplate,
                sceneView.optionsContent);
            option.name = "Option " + optionViews.Count;
            option.gameObject.SetActive(true);
            option.Bind(
                title,
                detail?.Split('\n')[0].Split('|')[0],
                interactable,
                submit,
                preview,
                accent);
            optionViews.Add(option);
            RefreshResponsiveOptionLayout();
            return option;
        }

        private void ClearOptions()
        {
            if (sceneView == null ||
                sceneView.optionsContent == null ||
                sceneView.optionTemplate == null)
            {
                optionViews.Clear();
                return;
            }
            ClearGeneratedViews(
                sceneView.optionsContent,
                sceneView.optionTemplate.gameObject);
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
                sceneView.optionsScrollRect == null)
            {
                return;
            }

            GridLayoutGroup grid =
                sceneView.optionsContent.GetComponent<GridLayoutGroup>();
            RectTransform viewport = sceneView.optionsScrollRect.viewport;
            if (grid == null || viewport == null)
            {
                return;
            }

            int columns = selectionMode == SelectionMode.Commands ? 4 : 2;
            sceneView.SetCommandLayout(selectionMode == SelectionMode.Preview, selectionMode == SelectionMode.Resolving, selectionMode == SelectionMode.Result);
            float availableWidth = Mathf.Max(1f, viewport.rect.width);
            float cellWidth = (
                availableWidth -
                grid.spacing.x * (columns - 1)) /
                columns;
            grid.constraintCount = columns;
            grid.cellSize = new Vector2(
                Mathf.Max(1f, cellWidth),
                grid.cellSize.y);
            LayoutRebuilder.MarkLayoutForRebuild(sceneView.optionsContent);
        }

        private void SelectFirstOption(Button preferredButton = null)
        {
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
            CombatantState actor = session.FindCombatant(
                combatEvent.ActorRuntimeId);
            CombatantState target = session.FindCombatant(
                combatEvent.TargetRuntimeId);
            string actorName = actor?.DisplayName ?? string.Empty;
            string targetName = target?.DisplayName ?? string.Empty;
            switch (combatEvent.Kind)
            {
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
                        "La formazione nemica e sconfitta.");
                case CombatEventKind.Defeat:
                    return Localize(
                        "log.defeat",
                        "The party is defeated.",
                        "Il party e sconfitto.");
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
                    "{0} non puo agire.",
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
                        "La Borsa e gia stata pianificata in questo round.");
                case "heal_spent":
                    return Localize(
                        "warning.heal_spent",
                        "This character has already used the universal Heal.",
                        "Questo personaggio ha gia usato la Cura universale.");
                case "technique_blocked":
                    return Localize(
                        "warning.technique_blocked",
                        "A status prevents Techniques.",
                        "Uno status impedisce le Tecniche.");
                case "technique_spent":
                    return Localize(
                        "warning.technique_spent",
                        "This Technique can be used only once per battle.",
                        "Questa Tecnica puo essere usata una sola volta per battaglia.");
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
                case "invalid_target":
                    return Localize(
                        "warning.target",
                        "That target is not compatible.",
                        "Quel bersaglio non e compatibile.");
                default:
                    return Localize(
                        "warning.action",
                        "That action cannot be planned.",
                        "Quell'azione non puo essere pianificata.");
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
                    return Localize("modifier.speed", "Speed", "Velocita");
                case "EvasionFlat":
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
                case "intent_revealed":
                    return Localize(
                        "modifier.intent",
                        "Intent revealed",
                        "Intento rivelato");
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

        private CombatActionSelection FindTimelineAction(string actorRuntimeId)
        {
            for (int i = 0; i < session.Timeline.Count; i++)
            {
                if (string.Equals(
                    session.Timeline[i].ActorRuntimeId,
                    actorRuntimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return session.Timeline[i];
                }
            }
            for (int i = 0; i < session.EnemyActions.Count; i++)
                if (string.Equals(session.EnemyActions[i].ActorRuntimeId, actorRuntimeId, StringComparison.OrdinalIgnoreCase))
                    return session.EnemyActions[i];
            return null;
        }

        private string DescribeIntent(CombatActionSelection action, CombatantState actor)
        {
            if (action.Technique?.RequiresPreparation == true)
                return Localize(action.IsChargeRelease ? "charge.release_intent_named" : "charge.prepare_intent_named",
                    action.IsChargeRelease ? "Release {0} -> {1}" : "Prepare {0} -> {1}",
                    action.IsChargeRelease ? "Rilascio {0} -> {1}" : "Preparazione {0} -> {1}", action.Technique.DisplayName.Resolve(), ResolveTargetsLabel(action));
            string label = action.Command == CombatCommandType.Technique && !actor.IntentRevealed
                ? action.Technique?.HasDirectDamage == false
                    ? Localize("intent.support", "Support", "Sostegno")
                    : Localize("command.technique", "Technique", "Tecnica") : ResolveActionLabel(action);
            string targets = ResolveTargetsLabel(action);
            return string.IsNullOrWhiteSpace(targets) ? label : label + " -> " + targets;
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
            var action = FindTimelineAction(enemy.RuntimeId);
            return selectionMode != SelectionMode.Resolving && action?.Command == CombatCommandType.Defend
                ? ResolveHint(hints.defensePlanned, null) : null;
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
            if (item == null)
            {
                return false;
            }
            if (item.EffectKind == ConsumableEffectKind.ReviveHealthPercent)
            {
                return DefeatedCombatants(session.Party).Count > 0;
            }
            if (item.EffectKind == ConsumableEffectKind.HealHealthPercent)
            {
                return WoundedCombatants(session.Party).Count > 0;
            }
            return HasLivingCombatant(session.Party);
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
            if (session != null)
            {
                RefreshAllState();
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
