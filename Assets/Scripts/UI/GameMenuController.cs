using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.GameData;
using DiviniumShardana.Inventory;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DefaultExecutionOrder(-5)]
    [DisallowMultipleComponent]
    public sealed class GameMenuController : MonoBehaviour
    {
        private const string LocalizationTable = "UI_GameMenu";

        private static GameMenuController instance;
        [Header("Scene-Driven UI")]
        [SerializeField] private GameMenuView sceneView;

        [Header("Gameplay References")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private MapSystemController mapSystem;
        [SerializeField] private FastTravelService fastTravel;
        [SerializeField] private QuestLogSaveComponent questLog;
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private GameProgressSaveComponent progress;

        [Header("Available Tabs")]
        [SerializeField] private bool missionsAvailable;
        [SerializeField] private bool inventoryAvailable;
        [SerializeField] private bool partyAvailable;

        [Header("Panel Transitions")]
        [SerializeField] private bool usePanelTransitions = true;
        [SerializeField, Min(0f)] private float panelTransitionDuration = 0.2f;

        private readonly List<Button> markerListButtons = new List<Button>();
        private readonly List<QuestItemBinding> questListItems = new List<QuestItemBinding>();
        private readonly List<GameMenuQuestObjectiveItem> questObjectiveItems =
            new List<GameMenuQuestObjectiveItem>();
        private readonly List<CombatRewardRowView> questRewardItems = new List<CombatRewardRowView>();
        private readonly List<InventoryItemBinding> inventoryListItems =
            new List<InventoryItemBinding>();
        private readonly List<string> inventoryTargetIds = new List<string>();
        private readonly List<GameMenuPartySlotItem> partySlotItems =
            new List<GameMenuPartySlotItem>();
        private readonly List<GameMenuPartySlotItem> partyReserveItems = new List<GameMenuPartySlotItem>();
        private readonly List<string> partyReserveIds = new List<string>();
        private readonly List<PartyRosterBinding> partyRosterItems =
            new List<PartyRosterBinding>();
        private readonly List<GameMenuPartyStatItem> partyStatItems =
            new List<GameMenuPartyStatItem>();
        private readonly List<GameMenuPartyTechniqueItem> partyTechniqueItems =
            new List<GameMenuPartyTechniqueItem>();
        private readonly List<string> partyTalismanIds = new List<string>();
        private GameMenuView activeView;
        private PanelTransitionCoordinator panelTransitions;
        private PanelTransitionCoordinator rootTransitions;
        private PanelTransitionCoordinator mapTransitions;
        private PanelTransitionCoordinator partyTransitions;
        private bool worldMapMode;
        private WorldMapLocation selectedWorldLocation;
        private bool preparingRoot;
        private bool closingRoot;
        private MapMarkerDefinition selectedMarker;
        private string selectedQuestId;
        private string selectedInventoryItemId;
        private DiviniumShardana.World.ExplorationStateSaveComponent inventoryExploration;
        private string selectedInventoryTargetId;
        private string inventoryActionFeedback;
        private Vector2 inventoryViewportSize;
        private string selectedPartyCharacterId;
        private int selectedPartySlotIndex = -1;
        private string selectedPartyTechniqueId;
        private Selectable partyTechniqueReturnSelection;
        private string partyActionFeedback;
        private InventoryCategoryFilter inventoryCategoryFilter;
        private InventoryUsageFilter inventoryUsageFilter;
        private InventorySortMode inventorySortMode;
        private bool trackedSectionExpanded = true;
        private bool assignedSectionExpanded = true;
        private bool completedSectionExpanded = true;
        private bool suppressPartyTalismanEvents;
        private bool partyTechniqueDetailsOpen;
        private bool partyCharacterDetailsOpen;
        private string pendingPartyReplacementId;
        private bool isOpen;
        private int selectionRequestVersion;
        private InputAction mapZoomInAction, mapZoomOutAction;
        private readonly HashSet<InputAction> ownedMapActions = new HashSet<InputAction>();
        private int mapZoomDirection;
        private float nextMapZoomRepeat;

        public static bool IsAnyOpen => instance != null && (instance.isOpen || instance.closingRoot);
        public bool IsOpen => isOpen;
        public bool IsTransitioning => rootTransitions?.IsTransitioning == true || panelTransitions?.IsTransitioning == true ||
            mapTransitions?.IsTransitioning == true || partyTransitions?.IsTransitioning == true;
        public GameMenuView View => activeView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static bool TryHandleBackInput()
        {
            if (!IsAnyOpen)
            {
                return false;
            }
            if (instance.closingRoot) return true;
            if (instance.activeView.mapSelectionPanel != null && instance.activeView.mapSelectionPanel.gameObject.activeSelf &&
                instance.activeView.mapPanel.gameObject.activeSelf)
            { instance.CloseMapSelection(); return true; }
            if (instance.activeView.mapDestinationsPopup != null && instance.activeView.mapDestinationsPopup.gameObject.activeInHierarchy)
            {
                if (!instance.activeView.mapDestinationsPinned)
                { instance.SetMapDestinationsOpen(false); return true; }
                var selection = EventSystem.current?.currentSelectedGameObject;
                if (selection != null && selection.transform.IsChildOf(instance.activeView.markerListContent))
                { instance.Select(instance.activeView.worldMapButton); return true; }
            }

            if (instance.partyTechniqueDetailsOpen)
            {
                instance.ClosePartyTechniqueDetails();
                return true;
            }

            if (instance.activeView.partyPanel.gameObject.activeSelf && instance.activeView.HasPartyOverview)
            {
                if (instance.partyTransitions?.IsTransitioning == true) return true;
                if (!string.IsNullOrEmpty(instance.pendingPartyReplacementId))
                { instance.CancelPartyReplacement(); return true; }
                if (instance.partyCharacterDetailsOpen)
                { instance.ClosePartyCharacterDetails(); return true; }
            }

            instance.CloseGameMenu();
            return true;
        }

        public void ConfigureFastTravelService(
            FastTravelService configuredFastTravel)
        {
            if (isActiveAndEnabled && fastTravel != null)
            {
                fastTravel.DestinationsChanged -=
                    HandleFastTravelDestinationsChanged;
            }

            fastTravel = configuredFastTravel;

            if (isActiveAndEnabled && fastTravel != null)
            {
                fastTravel.DestinationsChanged +=
                    HandleFastTravelDestinationsChanged;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError("Gameplay contains more than one GameMenuController.", this);
                enabled = false;
                return;
            }

            instance = this;
            activeView = sceneView != null ? sceneView : GetComponentInChildren<GameMenuView>(true);
            inputReader ??= FindFirstObjectByType<PlayerInputReader>(FindObjectsInactive.Include);
            mapSystem ??= FindFirstObjectByType<MapSystemController>(FindObjectsInactive.Include);
            fastTravel ??= FindFirstObjectByType<FastTravelService>(FindObjectsInactive.Include);
            questLog ??= FindFirstObjectByType<QuestLogSaveComponent>(FindObjectsInactive.Include);
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(FindObjectsInactive.Include);
            party ??= FindFirstObjectByType<PartyRosterComponent>(FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            panelTransitions = new PanelTransitionCoordinator(
                this,
                () => usePanelTransitions,
                () => panelTransitionDuration,
                () => GameSettingsStore.ReduceMotion);
            rootTransitions = new PanelTransitionCoordinator(
                this,
                () => usePanelTransitions,
                () => panelTransitionDuration,
                () => GameSettingsStore.ReduceMotion);
            mapTransitions = new PanelTransitionCoordinator(this, () => usePanelTransitions,
                () => panelTransitionDuration, () => GameSettingsStore.ReduceMotion);
            partyTransitions = new PanelTransitionCoordinator(this, () => usePanelTransitions,
                () => panelTransitionDuration, () => GameSettingsStore.ReduceMotion);
            EnsureEventSystem();

            if (activeView == null || !activeView.HasCoreReferences())
            {
                Debug.LogError("GameMenuController requires a fully configured GameMenuView.", this);
                enabled = false;
                return;
            }

            if (missionsAvailable && (questLog == null || !activeView.HasMissionReferences()))
            {
                Debug.LogError(
                    "The Missions tab requires a QuestLogSaveComponent and a fully configured mission view.",
                    this);
                missionsAvailable = false;
            }
            if (inventoryAvailable &&
                (inventory == null || party == null || !activeView.HasInventoryReferences()))
            {
                Debug.LogError(
                    "The Inventory tab requires inventory, party and a fully configured inventory view.",
                    this);
                inventoryAvailable = false;
            }
            if (partyAvailable &&
                (party == null || inventory == null || !activeView.HasPartyReferences()))
            {
                Debug.LogError(
                    "The Party tab requires party, inventory and a fully configured party view.",
                    this);
                partyAvailable = false;
            }

            BindInterface();
            RefreshLocalizedText();
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.rootGroup, false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            if (mapSystem != null)
            {
                mapSystem.ExplorationChanged += HandleExplorationChanged;
            }
            if (fastTravel != null)
            {
                fastTravel.DestinationsChanged +=
                    HandleFastTravelDestinationsChanged;
            }
            if (questLog != null)
            {
                questLog.Changed += HandleQuestLogChanged;
            }
            if (inventory != null)
            {
                inventory.Changed += HandleInventoryChanged;
            }
            if (party != null)
            {
                party.Changed += HandlePartyChanged;
            }
        }

        private void OnDisable()
        {
            DisableMapActions();
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
            if (mapSystem != null)
            {
                mapSystem.ExplorationChanged -= HandleExplorationChanged;
            }
            if (fastTravel != null)
            {
                fastTravel.DestinationsChanged -=
                    HandleFastTravelDestinationsChanged;
            }
            if (questLog != null)
            {
                questLog.Changed -= HandleQuestLogChanged;
            }
            if (inventory != null)
            {
                inventory.Changed -= HandleInventoryChanged;
            }
            if (party != null)
            {
                party.Changed -= HandlePartyChanged;
            }
            if (isOpen)
            {
                CloseGameMenu(false);
            }
            if (closingRoot) FinishRootClose();
            selectionRequestVersion++;
            CursorStateCoordinator.Release(this);
        }

        private void OnDestroy()
        {
            partyTransitions?.Dispose();
            mapTransitions?.Dispose();
            panelTransitions?.Dispose();
            panelTransitions = null;
            rootTransitions?.Dispose();
            rootTransitions = null;
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (closingRoot)
            {
                if (rootTransitions?.IsTransitioning != true) FinishRootClose();
                return;
            }
            if (UIInputHints.BackHandledThisFrame) return;
            if (activeView == null ||
                CombatController.IsCombatActive ||
                CheatConsole.IsOpen ||
                LoadingScreen.IsLoading)
            {
                return;
            }

            bool togglePressed = inputReader != null && inputReader.OpenGameMenuTogglePressedThisFrame;
            if (isOpen)
            {
                RefreshLocalMapNavigation();
                if (partyTechniqueDetailsOpen)
                {
                    HandlePartyTechniqueDetailsScrollInput();
                }
                else
                {
                    HandleMissionDetailsScrollInput();
                    HandleInventoryDetailsScrollInput();
                    HandlePartyDetailsScrollInput();
                }
                if (togglePressed || UIInputHints.CancelPressedThisFrame)
                {
                    UIInputHints.ConsumeBackInput();
                    TryHandleBackInput();
                }
                else HandleMapShortcuts();
                return;
            }

            if (togglePressed)
            {
                OpenGameMenu();
            }
        }

        private void LateUpdate()
        {
            if (!isOpen || activeView?.inventoryPanel == null || !activeView.inventoryPanel.gameObject.activeInHierarchy ||
                activeView.inventoryListScrollRect == null) return;
            Vector2 size = activeView.inventoryListScrollRect.viewport.rect.size;
            if ((size - inventoryViewportSize).sqrMagnitude < .01f) return;
            inventoryViewportSize = size;
            var selected = EventSystem.current?.currentSelectedGameObject?.GetComponent<GameMenuInventoryListItem>();
            if (selected != null)
                activeView.inventoryListScrollRect.GetComponent<SettingsScrollView>()?.EnsureVisible(selected.Button);
        }

        public void OpenGameMenu()
        {
            if (isOpen || closingRoot || activeView == null ||
                CombatController.IsCombatActive ||
                GameplayTimeCoordinator.IsPaused ||
                DialogueController.IsDialogueActive ||
                CheatConsole.IsOpen ||
                LoadingScreen.IsLoading)
            {
                return;
            }

            isOpen = true;
            EnableMapActions();
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            panelTransitions?.Dispose();
            mapTransitions?.Dispose();
            worldMapMode = false;
            preparingRoot = true;
            try { ShowMapPanel(); }
            finally { preparingRoot = false; }
            SetRootVisible(true);
            mapSystem?.ResetFullMapView();
            mapSystem?.SetFullMapMode(true);
            fastTravel?.RefreshVisitedDestinations();
            activeView.mapZoomSlider.SetValueWithoutNotify(0f);
            RefreshMapContent(true);
            Select(activeView.mapTabButton);
            UIAudioService.Play(UISound.Submit);
        }

        public void CloseGameMenu()
        {
            CloseGameMenu(true);
        }

        public void ShowMapPanel()
        {
            if (activeView == null)
            {
                return;
            }

            ClosePartyTechniqueDetails(false, false);
            SetPanelVisible(activeView.missionsPanel, false);
            SetPanelVisible(activeView.inventoryPanel, false);
            SetPanelVisible(activeView.partyPanel, false);
            SetPanelVisible(activeView.mapPanel, true);
            SetTabSelected(activeView.mapTabButton, true);
            SetTabSelected(activeView.missionsTabButton, false);
            SetTabSelected(activeView.inventoryTabButton, false);
            SetTabSelected(activeView.partyTabButton, false);
            mapSystem?.SetFullMapMode(!worldMapMode);
            RefreshMapContent(false);
        }

        public void ShowMissionsPanel()
        {
            CloseMapOverlays();
            if (!missionsAvailable || activeView == null || !activeView.HasMissionReferences())
            {
                return;
            }

            ClosePartyTechniqueDetails(false, false);
            SetPanelVisible(activeView.mapPanel, false);
            SetPanelVisible(activeView.inventoryPanel, false);
            SetPanelVisible(activeView.partyPanel, false);
            SetPanelVisible(activeView.missionsPanel, true);
            SetTabSelected(activeView.mapTabButton, false);
            SetTabSelected(activeView.missionsTabButton, true);
            SetTabSelected(activeView.inventoryTabButton, false);
            SetTabSelected(activeView.partyTabButton, false);
            mapSystem?.SetFullMapMode(false);
            RefreshMissionContent(false);
            Select(GetPreferredMissionSelection());
        }

        public void ShowInventoryPanel()
        {
            CloseMapOverlays();
            if (!inventoryAvailable || activeView == null || !activeView.HasInventoryReferences())
            {
                return;
            }

            ClosePartyTechniqueDetails(false, false);
            SetPanelVisible(activeView.mapPanel, false);
            SetPanelVisible(activeView.missionsPanel, false);
            SetPanelVisible(activeView.partyPanel, false);
            SetPanelVisible(activeView.inventoryPanel, true);
            SetTabSelected(activeView.mapTabButton, false);
            SetTabSelected(activeView.missionsTabButton, false);
            SetTabSelected(activeView.inventoryTabButton, true);
            SetTabSelected(activeView.partyTabButton, false);
            mapSystem?.SetFullMapMode(false);
            RefreshInventoryContent(false);
            Select(GetPreferredInventorySelection());
        }

        public void ShowPartyPanel()
        {
            CloseMapOverlays();
            if (!partyAvailable || activeView == null || !activeView.HasPartyReferences())
            {
                return;
            }

            ClosePartyTechniqueDetails(false, false);
            ResetPartyPresentation();
            SetPanelVisible(activeView.mapPanel, false);
            SetPanelVisible(activeView.missionsPanel, false);
            SetPanelVisible(activeView.inventoryPanel, false);
            SetPanelVisible(activeView.partyPanel, true);
            SetTabSelected(activeView.mapTabButton, false);
            SetTabSelected(activeView.missionsTabButton, false);
            SetTabSelected(activeView.inventoryTabButton, false);
            SetTabSelected(activeView.partyTabButton, true);
            mapSystem?.SetFullMapMode(false);
            RefreshPartyContent(false);
            Select(GetPreferredPartySelection());
        }

        private void CloseGameMenu(bool playSound)
        {
            if (!isOpen)
            {
                return;
            }

            ClosePartyTechniqueDetails(false, false);
            isOpen = false;
            DisableMapActions();
            selectionRequestVersion++;
            selectedMarker = null;
            closingRoot = true;
            SetRootVisible(false);
            mapSystem?.SetFullMapMode(false);
            mapSystem?.ResetFullMapView();
            if (rootTransitions?.IsTransitioning != true) FinishRootClose();
            if (playSound)
            {
                UIAudioService.Play(UISound.Back);
            }
        }

        private void FinishRootClose()
        {
            CloseMapOverlays();
            rootTransitions?.Dispose();
            panelTransitions?.Dispose();
            mapTransitions?.Dispose();
            ResetPartyPresentation();
            PanelTransitionCoordinator.SetVisibleImmediate(activeView?.rootGroup, false);
            closingRoot = false;
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
        }

        private void EnableMapActions()
        {
            mapZoomInAction = UIInputHints.FindAction("UI/MapZoomIn");
            mapZoomOutAction = UIInputHints.FindAction("UI/MapZoomOut");
            foreach (var action in new[] { mapZoomInAction, mapZoomOutAction })
                if (action != null && !action.enabled) { action.Enable(); ownedMapActions.Add(action); }
            mapZoomDirection = 0;
        }

        private void DisableMapActions()
        {
            foreach (var action in ownedMapActions) action.Disable();
            ownedMapActions.Clear(); mapZoomDirection = 0;
        }

        private void HandleMapShortcuts()
        {
            if (IsTransitioning || activeView.mapPanel?.gameObject.activeInHierarchy != true) { mapZoomDirection = 0; return; }
            if ((!activeView.mapDestinationsPinned && activeView.mapDestinationsPopup.gameObject.activeSelf) || activeView.mapSelectionPanel.gameObject.activeSelf)
            { mapZoomDirection = 0; return; }
            int direction = (mapZoomInAction?.IsPressed() == true ? 1 : 0) - (mapZoomOutAction?.IsPressed() == true ? 1 : 0);
            if (direction == 0) { mapZoomDirection = 0; return; }
            bool initial = direction != mapZoomDirection;
            if (initial || Time.unscaledTime >= nextMapZoomRepeat)
            {
                activeView.mapZoomSlider.value = Mathf.Clamp01(activeView.mapZoomSlider.value + direction * .1f);
                nextMapZoomRepeat = Time.unscaledTime + (initial ? .35f : .1f);
            }
            mapZoomDirection = direction;
        }

        private void BindInterface()
        {
            BindButton(activeView.closeButton, CloseGameMenu, false);
            BindButton(activeView.mapTabButton, ShowMapPanel);
            BindButton(activeView.missionsTabButton, ShowMissionsPanel);
            BindButton(activeView.inventoryTabButton, ShowInventoryPanel);
            BindButton(activeView.partyTabButton, ShowPartyPanel);
            SetTabAvailability(activeView.mapTabButton, activeView.mapTabLabel, true);
            SetTabAvailability(
                activeView.missionsTabButton,
                activeView.missionsTabLabel,
                missionsAvailable);
            SetTabAvailability(
                activeView.inventoryTabButton,
                activeView.inventoryTabLabel,
                inventoryAvailable);
            SetTabAvailability(activeView.partyTabButton, activeView.partyTabLabel, partyAvailable);
            activeView.mapZoomSlider.onValueChanged.AddListener(HandleMapZoomChanged);
            EnsureSelectableFeedback(activeView.mapZoomSlider);
            BindButton(
                activeView.mapFastTravelButton,
                HandleFastTravelRequested,
                false);
            activeView.fullMapView.MarkerSelected += HandleMarkerSelected;
            if (activeView.worldMapView != null)
            {
                BindButton(activeView.mapDestinationsButton, () => SetMapDestinationsOpen(true));
                BindButton(activeView.mapDestinationsCloseButton, () => SetMapDestinationsOpen(false), false);
                BindButton(activeView.mapDestinationsBackdropButton, () => SetMapDestinationsOpen(false), false);
                BindButton(activeView.mapSelectionCloseButton, CloseMapSelection, false);
                BindButton(activeView.mapZoomInButton, () => activeView.mapZoomSlider.value = Mathf.Clamp01(activeView.mapZoomSlider.value + .1f));
                BindButton(activeView.mapZoomOutButton, () => activeView.mapZoomSlider.value = Mathf.Clamp01(activeView.mapZoomSlider.value - .1f));
                BindButton(activeView.localMapButton, () => ShowWorldMap(false));
                BindButton(activeView.worldMapButton, () => ShowWorldMap(true));
                activeView.worldMapView.LocationSelected += HandleWorldLocationSelected;
                activeView.worldMapView.ZoomChanged += value => {
                    activeView.mapZoomSlider.SetValueWithoutNotify(value); RefreshZoomText(value);
                };
            }
            activeView.markerListItemTemplate.gameObject.SetActive(false);

            if (activeView.HasMissionReferences())
            {
                BindButton(activeView.trackedQuestSection.headerButton, ToggleTrackedQuestSection);
                BindButton(activeView.assignedQuestSection.headerButton, ToggleAssignedQuestSection);
                BindButton(activeView.completedQuestSection.headerButton, ToggleCompletedQuestSection);
                BindButton(activeView.questTrackButton, ToggleSelectedQuestTracking);
                BindButton(activeView.questBackButton, CloseGameMenu, false);
                activeView.trackedQuestSection.itemTemplate.gameObject.SetActive(false);
                activeView.assignedQuestSection.itemTemplate.gameObject.SetActive(false);
                activeView.completedQuestSection.itemTemplate.gameObject.SetActive(false);
                activeView.questObjectiveTemplate.gameObject.SetActive(false);
                activeView.questProgressSlider.interactable = false;
                ApplyQuestSectionStates();
            }

            if (activeView.HasInventoryReferences())
            {
                activeView.inventoryCategoryDropdown.onValueChanged.AddListener(
                    HandleInventoryCategoryChanged);
                activeView.inventoryUsageDropdown.onValueChanged.AddListener(
                    HandleInventoryUsageChanged);
                activeView.inventorySortDropdown.onValueChanged.AddListener(
                    HandleInventorySortChanged);
                activeView.inventoryTargetDropdown.onValueChanged.AddListener(
                    HandleInventoryTargetChanged);
                BindButton(activeView.inventoryUseButton, UseSelectedInventoryItem);
                BindButton(activeView.inventoryBackButton, CloseGameMenu);
                EnsureSelectableFeedback(activeView.inventoryCategoryDropdown);
                EnsureSelectableFeedback(activeView.inventoryUsageDropdown);
                EnsureSelectableFeedback(activeView.inventorySortDropdown);
                EnsureSelectableFeedback(activeView.inventoryTargetDropdown);
                activeView.inventoryItemTemplate.gameObject.SetActive(false);
                RefreshInventoryDropdownOptions();
            }

            if (activeView.HasPartyReferences())
            {
                BindButton(activeView.partyOverviewBackButton, HandlePartyOverviewBack);
                BindButton(activeView.partyDetailsBackButton, ClosePartyCharacterDetails);
                BindButton(activeView.partyMoveButton, BeginPartyReplacement);
                activeView.partyTalismanDropdown.onValueChanged.AddListener(
                    HandlePartyTalismanChanged);
                BindButton(activeView.partyCompositionButton, ApplyPartyCompositionAction);
                EnsureSelectableFeedback(activeView.partyTalismanDropdown);
                activeView.partySlotTemplate.gameObject.SetActive(false);
                activeView.partyRosterItemTemplate.gameObject.SetActive(false);
                activeView.partyStatTemplate.gameObject.SetActive(false);
                activeView.partyTechniqueTemplate.gameObject.SetActive(false);
                activeView.partyTechniqueDetailsPanel.SetActive(false);
                BindButton(
                    activeView.partyTechniqueDetailsCloseButton,
                    ClosePartyTechniqueDetails,
                    false);
                activeView.partyHealthSlider.interactable = false;
                activeView.partyExperienceSlider.interactable = false;
            }
        }

        private void BindButton(
            Button button,
            UnityEngine.Events.UnityAction action,
            bool playSubmit = true)
        {
            if (button == null)
            {
                return;
            }

            if (playSubmit)
            {
                button.onClick.AddListener(() => UIAudioService.Play(UISound.Submit));
            }
            button.onClick.AddListener(action);
            EnsureSelectableFeedback(button);
        }

        private static void EnsureSelectableFeedback(Selectable selectable)
        {
            if (selectable == null)
            {
                return;
            }
            if (selectable.GetComponent<MapDestinationRow>() != null || selectable.GetComponent<GameMenuQuestListItem>() != null ||
                selectable.GetComponent<GameMenuInventoryListItem>() != null || selectable.GetComponent<GameMenuPartySlotItem>() != null ||
                selectable.GetComponent<GameMenuPartyTechniqueItem>() != null)
            {
                if (selectable.GetComponent<UISelectableAudioFeedback>() == null)
                    selectable.gameObject.AddComponent<UISelectableAudioFeedback>();
                return;
            }

            EventTrigger trigger = selectable.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = selectable.gameObject.AddComponent<EventTrigger>();
            }
            var pointerEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            pointerEntry.callback.AddListener(_ => UIAudioService.Play(UISound.Hover));
            trigger.triggers.Add(pointerEntry);
            var selectEntry = new EventTrigger.Entry { eventID = EventTriggerType.Select };
            selectEntry.callback.AddListener(_ => UIAudioService.Play(UISound.Hover));
            trigger.triggers.Add(selectEntry);
        }

        private void RefreshMapContent(bool resetSelection)
        {
            if (activeView == null || mapSystem?.AreaDefinition == null)
            {
                return;
            }

            if (activeView.localMapRoot != null)
            {
                if (preparingRoot)
                {
                    PanelTransitionCoordinator.SetVisibleImmediate(activeView.localMapRoot, !worldMapMode);
                    PanelTransitionCoordinator.SetVisibleImmediate(activeView.worldMapRoot, worldMapMode);
                }
                SetTabSelected(activeView.localMapButton, !worldMapMode);
                SetTabSelected(activeView.worldMapButton, worldMapMode);
            }
            activeView.mapDestinationsButton.gameObject.SetActive(worldMapMode);
            if (activeView.mapDestinationsPinned)
                PanelTransitionCoordinator.SetVisibleImmediate(activeView.mapDestinationsPopup, worldMapMode);
            if (worldMapMode) { RefreshWorldMapContent(); return; }

            MapAreaDefinition area = mapSystem.AreaDefinition;
            SetText(activeView.mapAreaNameText, ResolveAreaName(area));
            SetText(
                activeView.mapExplorationText,
                Localize("map.explored", "Explored", "Esplorata") + " " +
                Mathf.RoundToInt(mapSystem.ExploredFraction * 100f) + "%");
            RebuildMarkerList(resetSelection);
            RefreshSelectedMarker();
            RefreshZoomText(activeView.mapZoomSlider.value);
        }

        private void RebuildMarkerList(bool resetSelection)
        {
            for (int i = 0; i < markerListButtons.Count; i++)
            {
                if (markerListButtons[i] != null)
                {
                    markerListButtons[i].gameObject.SetActive(false);
                    Destroy(markerListButtons[i].gameObject);
                }
            }
            markerListButtons.Clear();

            IReadOnlyList<MapMarkerDefinition> markers = mapSystem.AreaDefinition.Markers;
            MapMarkerDefinition firstVisible = null;
            bool selectedStillVisible = false;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerDefinition marker = markers[i];
                if (!mapSystem.IsMarkerVisible(marker, MapPresentationMode.FullMap))
                {
                    continue;
                }

                firstVisible ??= marker;
                selectedStillVisible |= selectedMarker != null &&
                    string.Equals(selectedMarker.MarkerId, marker.MarkerId, StringComparison.OrdinalIgnoreCase);
                Button item = Instantiate(activeView.markerListItemTemplate, activeView.markerListContent);
                item.gameObject.name = "Location - " + marker.MarkerId;
                Text label = item.GetComponentInChildren<Text>(true);
                SetText(label, marker.DisplayName?.Resolve() ?? marker.MarkerId);
                MapMarkerDefinition capturedMarker = marker;
                BindButton(item, () => HandleMarkerSelected(capturedMarker));
                item.gameObject.SetActive(true);
                markerListButtons.Add(item);
            }

            if (resetSelection || !selectedStillVisible)
            {
                selectedMarker = firstVisible;
            }
            activeView.fullMapView.SelectMarker(selectedMarker?.MarkerId);
            UpdateMarkerListSelection();
        }

        private void HandleMarkerSelected(MapMarkerDefinition marker)
        {
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.mapSelectionPanel, true);
            selectedMarker = marker;
            activeView.fullMapView.SelectMarker(marker?.MarkerId);
            if (marker != null)
            {
                mapSystem?.FocusFullMapOn(marker.WorldPosition);
            }
            RefreshSelectedMarker();
            UpdateMarkerListSelection();
            Select(activeView.mapSelectionCloseButton);
        }

        private void RefreshLocalMapNavigation()
        {
            if (worldMapMode || IsTransitioning || !activeView.mapPanel.gameObject.activeInHierarchy ||
                activeView.fullMapView.MarkerContainer == null) return;
            var navigation = activeView.localMapButton.navigation;
            if (navigation.selectOnDown != null && navigation.selectOnDown.gameObject.activeInHierarchy &&
                navigation.selectOnDown.GetComponent<MapMarkerVisual>() != null) return;
            Selectable destination = activeView.mapZoomSlider;
            foreach (Transform child in activeView.fullMapView.MarkerContainer)
            {
                if (!child.gameObject.activeInHierarchy || !child.TryGetComponent<MapMarkerVisual>(out var marker) ||
                    marker.Button == null || !marker.Button.interactable) continue;
                destination = marker.Button;
                var markerNavigation = marker.Button.navigation;
                markerNavigation.mode = Navigation.Mode.Automatic;
                marker.Button.navigation = markerNavigation;
                break;
            }
            if (navigation.selectOnDown == destination) return;
            navigation.selectOnDown = destination;
            activeView.localMapButton.navigation = navigation;
        }

        private void RefreshSelectedMarker()
        {
            if (selectedMarker == null)
            {
                SetText(activeView.selectedMarkerCategoryText, Localize("map.area", "Area", "Area"));
                SetText(activeView.selectedMarkerNameText, ResolveAreaName(mapSystem.AreaDefinition));
                SetText(activeView.selectedMarkerDescriptionText, mapSystem.AreaDefinition.Description?.Resolve());
                RefreshFastTravelControls();
                return;
            }

            SetText(activeView.selectedMarkerCategoryText, LocalizeCategory(selectedMarker.Category));
            SetText(
                activeView.selectedMarkerNameText,
                selectedMarker.DisplayName?.Resolve() ?? selectedMarker.MarkerId);
            SetText(activeView.selectedMarkerDescriptionText, selectedMarker.Description?.Resolve());
            RefreshFastTravelControls();
        }

        private void RefreshFastTravelControls()
        {
            if (activeView?.mapFastTravelButton == null ||
                activeView.mapFastTravelStatusText == null)
            {
                return;
            }

            bool isFastTravelPoint = worldMapMode && selectedWorldLocation?.IsTravelDestination == true;
            activeView.mapFastTravelButton.gameObject.SetActive(
                isFastTravelPoint);
            activeView.mapFastTravelStatusText.gameObject.SetActive(
                isFastTravelPoint);
            if (!isFastTravelPoint)
            {
                activeView.mapFastTravelButton.interactable = false;
                return;
            }

            FastTravelAvailability availability =
                fastTravel != null
                    ? fastTravel.GetAvailability(selectedWorldLocation)
                    : FastTravelAvailability.Unavailable;
            activeView.mapFastTravelButton.interactable =
                availability == FastTravelAvailability.Available;
            SetText(
                activeView.mapFastTravelStatusText,
                LocalizeFastTravelAvailability(availability));
        }

        public void ShowWorldMap(bool value)
        {
            if (!isOpen || IsTransitioning || activeView.worldMapView == null) return;
            CloseMapOverlays();
            worldMapMode = value;
            mapTransitions.SetVisible(value ? activeView.localMapRoot : activeView.worldMapRoot, false);
            mapTransitions.SetVisible(value ? activeView.worldMapRoot : activeView.localMapRoot, true);
            mapSystem?.SetFullMapMode(!value);
            activeView.mapZoomSlider.SetValueWithoutNotify(value ? activeView.worldMapView.Zoom : 0);
            if (!value) mapSystem?.ResetFullMapView();
            RefreshMapContent(false);
        }

        private void RefreshWorldMapContent()
        {
            var definition = activeView.worldMapView.definition;
            SetText(activeView.mapAreaNameText, Localize("map.world", "World", "Mondo"));
            int known = 0;
            foreach (var button in markerListButtons) if (button != null) { button.gameObject.SetActive(false); Destroy(button.gameObject); }
            markerListButtons.Clear();
            if (definition != null)
                foreach (var location in definition.Locations)
                {
                    if (location == null || !activeView.worldMapView.IsKnown(location, fastTravel)) continue;
                    known++;
                    if (selectedWorldLocation == null) selectedWorldLocation = location;
                    var button = Instantiate(activeView.markerListItemTemplate, activeView.markerListContent);
                    button.gameObject.name = "Destination - " + location.Id;
                    SetText(button.GetComponentInChildren<Text>(true), location.Name);
                    var row = button.GetComponent<MapDestinationRow>();
                    if (row != null) row.icon.sprite = location.MarkerIcon != null ? location.MarkerIcon : Resources.Load<GameIconCatalog>("UI/GameIconCatalog")?.Find(location.IconId);
                    var captured = location;
                    BindButton(button, () => HandleWorldLocationSelected(captured));
                    button.gameObject.SetActive(true); markerListButtons.Add(button);
                }
            if (selectedWorldLocation != null && !activeView.worldMapView.IsKnown(selectedWorldLocation, fastTravel))
                selectedWorldLocation = null;
            SetText(activeView.mapExplorationText, Localize("map.discovered_destinations", "Destinations discovered", "Destinazioni scoperte") + ": " + known);
            SetText(activeView.knownLocationsTitleText, known > 0 ? Localize("map.destinations", "Destinations", "Destinazioni") :
                Localize("map.no_destinations", "No destinations discovered", "Nessuna destinazione scoperta"));
            if (activeView.mapDestinationsPinned) activeView.knownLocationsTitleText.gameObject.SetActive(known == 0);
            activeView.worldMapView.Refresh(fastTravel, selectedWorldLocation?.Id);
            var destinationsNavigation = activeView.mapDestinationsButton.navigation;
            destinationsNavigation.selectOnLeft = activeView.worldMapView.FirstMarkerButton;
            destinationsNavigation.selectOnDown = activeView.mapDestinationsPinned && markerListButtons.Count > 0 ? markerListButtons[0] : activeView.worldMapView.FirstMarkerButton != null
                ? (Selectable)activeView.worldMapView.FirstMarkerButton : activeView.mapZoomSlider;
            activeView.mapDestinationsButton.navigation = destinationsNavigation;
            if (activeView.mapDestinationsPinned && markerListButtons.Count > 0)
            {
                for (int i = 0; i < markerListButtons.Count; i++)
                    markerListButtons[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                        selectOnUp = i > 0 ? markerListButtons[i - 1] : activeView.mapDestinationsButton,
                        selectOnDown = i + 1 < markerListButtons.Count ? markerListButtons[i + 1] : activeView.mapZoomOutButton,
                        selectOnLeft = activeView.worldMapView.FirstMarkerButton, selectOnRight = activeView.mapZoomSlider };
            }
            RefreshWorldLocationDetails(); RefreshZoomText(activeView.worldMapView.Zoom);
        }

        private void HandleWorldLocationSelected(WorldMapLocation location)
        {
            SetMapDestinationsOpen(false);
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.mapSelectionPanel, true);
            selectedWorldLocation = location;
            activeView.worldMapView.Select(location?.Id);
            RefreshWorldLocationDetails();
            Select(activeView.mapFastTravelButton.interactable ? activeView.mapFastTravelButton : activeView.mapSelectionCloseButton);
        }

        private void RefreshWorldLocationDetails()
        {
            string category = selectedWorldLocation?.Kind == WorldMapLocationKind.Landmark ? Localize("map.landmark", "Location", "Localit\u00e0") :
                selectedWorldLocation?.Kind == WorldMapLocationKind.Home ? Localize("map.home", "Home", "Casa") :
                selectedWorldLocation?.Kind == WorldMapLocationKind.Camp ? Localize("map.camp", "Camp", "Accampamento") : Localize("map.inn", "Inn", "Locanda");
            SetText(activeView.selectedMarkerCategoryText, category);
            SetText(activeView.selectedMarkerNameText, selectedWorldLocation?.Name ??
                Localize("map.no_destinations", "No destinations discovered", "Nessuna destinazione scoperta"));
            SetText(activeView.selectedMarkerDescriptionText, string.Empty);
            RefreshFastTravelControls();
            foreach (var button in markerListButtons)
                SetTabSelected(button, button.name == "Destination - " + selectedWorldLocation?.Id);
        }

        public void SetMapDestinationsOpen(bool open)
        {
            if (activeView?.mapDestinationsPopup == null) return;
            open &= isOpen && worldMapMode && !IsTransitioning && activeView.mapPanel.gameObject.activeSelf;
            if (activeView.mapDestinationsPinned)
            {
                if (open)
                {
                    PanelTransitionCoordinator.SetVisibleImmediate(activeView.mapSelectionPanel, false);
                    Select(markerListButtons.Count > 0 ? markerListButtons[0] : activeView.mapDestinationsButton);
                }
                return;
            }
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.mapDestinationsPopup, open);
            if (open)
            {
                RefreshWorldMapContent();
                Select(markerListButtons.Count > 0 ? markerListButtons[0] : activeView.mapDestinationsCloseButton);
            }
            else if (isOpen && worldMapMode) Select(activeView.mapDestinationsButton);
        }

        private void CloseMapSelection()
        {
            PanelTransitionCoordinator.SetVisibleImmediate(activeView?.mapSelectionPanel, false);
            if (isOpen) Select(worldMapMode ? activeView.mapDestinationsButton : activeView.localMapButton);
        }

        private void CloseMapOverlays()
        {
            PanelTransitionCoordinator.SetVisibleImmediate(activeView?.mapDestinationsPopup, false);
            PanelTransitionCoordinator.SetVisibleImmediate(activeView?.mapSelectionPanel, false);
        }

        private void UpdateMarkerListSelection()
        {
            for (int i = 0; i < markerListButtons.Count; i++)
            {
                Button button = markerListButtons[i];
                if (button == null)
                {
                    continue;
                }

                bool selected = selectedMarker != null &&
                    button.gameObject.name.EndsWith(selectedMarker.MarkerId, StringComparison.OrdinalIgnoreCase);
                ColorBlock colors = button.colors;
                colors.normalColor = selected
                    ? DiviniumUiPalette.Slate(button)
                    : DiviniumUiPalette.WithAlpha(
                        DiviniumUiPalette.Abyss(button),
                        0.96f);
                button.colors = colors;
            }
        }

        private void RefreshMissionContent(bool resetSelection)
        {
            if (activeView == null || questLog == null || !activeView.HasMissionReferences())
            {
                return;
            }

            var tracked = new List<QuestSaveData>();
            var assigned = new List<QuestSaveData>();
            var completed = new List<QuestSaveData>();
            for (int i = 0; i < questLog.Quests.Count; i++)
            {
                QuestSaveData quest = questLog.Quests[i];
                if (quest == null || string.IsNullOrWhiteSpace(quest.questId))
                {
                    continue;
                }

                if (quest.state == QuestSaveState.Active)
                {
                    if (string.Equals(
                        quest.questId,
                        questLog.TrackedQuestId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        tracked.Add(quest);
                    }
                    else
                    {
                        assigned.Add(quest);
                    }
                }
                else if (quest.state == QuestSaveState.Completed ||
                         quest.state == QuestSaveState.Failed)
                {
                    completed.Add(quest);
                }
            }

            SortQuests(tracked);
            SortQuests(assigned);
            SortQuests(completed);
            if (resetSelection || !ContainsQuest(selectedQuestId, tracked, assigned, completed))
            {
                selectedQuestId = FirstQuestId(tracked) ??
                    FirstQuestId(assigned) ??
                    FirstQuestId(completed);
            }

            ClearQuestListItems();
            RebuildQuestSection(activeView.trackedQuestSection, tracked);
            RebuildQuestSection(activeView.assignedQuestSection, assigned);
            RebuildQuestSection(activeView.completedQuestSection, completed);
            ApplyQuestSectionStates();
            RefreshQuestDetails();
        }

        private void RebuildQuestSection(
            GameMenuQuestSectionView section,
            IReadOnlyList<QuestSaveData> quests)
        {
            if (section == null || !section.HasCoreReferences)
            {
                return;
            }

            SetText(section.countText, quests.Count.ToString());
            for (int i = 0; i < quests.Count; i++)
            {
                QuestSaveData quest = quests[i];
                GameMenuQuestListItem item = Instantiate(section.itemTemplate, section.listContent);
                item.gameObject.name = "Mission - " + quest.questId;
                QuestSaveData capturedQuest = quest;
                BindButton(item.Button, () => SelectQuest(capturedQuest.questId));
                item.gameObject.SetActive(true);
                questListItems.Add(new QuestItemBinding(item, quest));
                ApplyQuestListItem(item, quest);
            }
        }

        private void ApplyQuestListItem(GameMenuQuestListItem item, QuestSaveData quest)
        {
            if (item == null || quest == null)
            {
                return;
            }

            QuestDefinition definition = questLog.FindDefinition(quest.questId);
            string title = definition?.DisplayName?.Resolve();
            if (string.IsNullOrWhiteSpace(title))
            {
                title = HumanizeId(quest.questId);
            }
            string category = definition != null
                ? LocalizeQuestCategory(definition.Category)
                : Localize("missions.category.mission", "Mission", "Missione");
            string metadata = category + (quest.state == QuestSaveState.Active ? string.Empty : " | " + LocalizeQuestState(quest));
            bool selected = string.Equals(
                selectedQuestId,
                quest.questId,
                StringComparison.OrdinalIgnoreCase);
            bool tracked = string.Equals(
                questLog.TrackedQuestId,
                quest.questId,
                StringComparison.OrdinalIgnoreCase);
            item.Apply(
                title,
                metadata,
                Localize("missions.tracked_badge", "TRACKED", "SEGUITA"),
                selected,
                tracked,
                quest.state);
        }

        private void SelectQuest(string questId)
        {
            selectedQuestId = questId;
            ResetMissionDetailsScroll();
            UpdateQuestListSelection();
            RefreshQuestDetails();
        }

        private void UpdateQuestListSelection()
        {
            for (int i = 0; i < questListItems.Count; i++)
            {
                QuestItemBinding binding = questListItems[i];
                if (binding.Item != null)
                {
                    ApplyQuestListItem(binding.Item, binding.Quest);
                }
            }
        }

        private void RefreshQuestDetails()
        {
            ClearQuestObjectiveItems();
            ClearQuestRewardItems();
            QuestSaveData quest = questLog?.FindQuest(selectedQuestId);
            if (quest == null)
            {
                activeView.questDetailsRoot.SetActive(false);
                activeView.questEmptyStateText.gameObject.SetActive(true);
                return;
            }

            activeView.questEmptyStateText.gameObject.SetActive(false);
            activeView.questDetailsRoot.SetActive(true);
            QuestDefinition definition = questLog.FindDefinition(quest.questId);
            SetText(
                activeView.questCategoryText,
                definition != null
                    ? LocalizeQuestCategory(definition.Category)
                    : Localize("missions.category.mission", "Mission", "Missione"));
            SetText(activeView.questStateText, LocalizeQuestState(quest));
            SetText(
                activeView.questNameText,
                definition?.DisplayName?.Resolve() ?? HumanizeId(quest.questId));
            SetText(activeView.questLocationText, definition?.LocationName?.Resolve());
            SetText(
                activeView.questLevelText,
                definition != null
                    ? Localize("missions.level", "Level", "Livello") + " " + definition.ExpectedLevel
                    : string.Empty);
            string description = definition?.Description?.Resolve();
            if (definition != null && definition.SequentialObjectives && quest.state == QuestSaveState.Active)
                foreach (var goal in definition.Objectives)
                    if (FindObjectiveState(quest, goal.ObjectiveId)?.completed != true)
                    { description = goal.Description?.Resolve(); break; }
            SetText(activeView.questDescriptionText, description);
            SetText(activeView.questProgressValueText, Mathf.Clamp(quest.progressPercent, 0, 100) + "%");
            activeView.questProgressSlider.SetValueWithoutNotify(
                Mathf.Clamp01(quest.progressPercent / 100f));

            RebuildQuestObjectives(quest, definition);
            SetText(activeView.questRewardsText, BuildQuestRewards(definition));
            RefreshQuestRewardIcons(definition);

            bool active = quest.state == QuestSaveState.Active;
            activeView.questTrackButton.gameObject.SetActive(active);
            if (active)
            {
                bool tracked = string.Equals(
                    questLog.TrackedQuestId,
                    quest.questId,
                    StringComparison.OrdinalIgnoreCase);
                SetText(
                    activeView.questTrackButtonLabel,
                    tracked
                        ? Localize("missions.untrack", "Stop tracking", "Smetti di seguire")
                        : Localize("missions.track", "Track mission", "Segui missione"));
            }
            RefreshQuestNavigation();
        }

        private void RefreshQuestNavigation()
        {
            var sections = new[] { activeView.trackedQuestSection, activeView.assignedQuestSection, activeView.completedQuestSection };
            Selectable command = activeView.questTrackButton.gameObject.activeSelf ? activeView.questTrackButton : activeView.questBackButton;
            for (int index = 0; index < sections.Length; index++)
            {
                var section = sections[index];
                var rows = section.listContent.GetComponentsInChildren<GameMenuQuestListItem>();
                Selectable next = index + 1 < sections.Length ? sections[index + 1].headerButton : activeView.questBackButton;
                section.headerButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = index > 0 ? sections[index - 1].headerButton : activeView.missionsTabButton,
                    selectOnDown = rows.Length > 0 ? rows[0].Button : next, selectOnRight = command };
                for (int i = 0; i < rows.Length; i++)
                    rows[i].Button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                        selectOnUp = i > 0 ? rows[i - 1].Button : section.headerButton,
                        selectOnDown = i + 1 < rows.Length ? rows[i + 1].Button : next, selectOnRight = command };
            }
        }

        private void RebuildQuestObjectives(QuestSaveData quest, QuestDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            for (int i = 0; i < definition.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objectiveDefinition = definition.Objectives[i];
                if (objectiveDefinition == null)
                {
                    continue;
                }

                QuestObjectiveSaveData objective = FindObjectiveState(
                    quest,
                    objectiveDefinition.ObjectiveId);
                int requiredAmount = objective != null
                    ? Mathf.Max(1, objective.requiredAmount)
                    : Mathf.Max(1, objectiveDefinition.RequiredAmount);
                int currentAmount = objective != null
                    ? Mathf.Clamp(objective.currentAmount, 0, requiredAmount)
                    : 0;
                bool completed = quest.state == QuestSaveState.Completed ||
                    (objective != null && objective.completed);
                if (completed)
                {
                    currentAmount = requiredAmount;
                }

                GameMenuQuestObjectiveItem item = Instantiate(
                    activeView.questObjectiveTemplate,
                    activeView.questObjectivesContent);
                item.gameObject.name = "Objective - " + objectiveDefinition.ObjectiveId;
                item.Apply(
                    objectiveDefinition.Description?.Resolve(),
                    currentAmount + " / " + requiredAmount,
                    completed,
                    requiredAmount > 1);
                item.gameObject.SetActive(true);
                questObjectiveItems.Add(item);
                if (definition.SequentialObjectives && !completed) break;
            }
        }

        private string BuildQuestRewards(QuestDefinition definition)
        {
            QuestRewardDefinition rewards = definition?.Rewards;
            if (rewards == null)
            {
                return Localize("missions.rewards.none", "No rewards", "Nessuna ricompensa");
            }

            var builder = new StringBuilder();
            if (rewards.FixedExperience > 0)
            {
                AppendReward(
                    builder,
                    Localize("missions.rewards.experience", "Experience", "Esperienza"),
                    rewards.FixedExperience.ToString());
            }
            if (rewards.ExpectedLevelExperienceFraction > 0f)
            {
                AppendReward(
                    builder,
                    Localize(
                        "missions.rewards.level_experience",
                        "Expected-level experience",
                        "Esperienza del livello previsto"),
                    Mathf.RoundToInt(rewards.ExpectedLevelExperienceFraction * 100f) + "%");
            }
            if (rewards.Bronze > 0)
            {
                AppendReward(
                    builder,
                    Localize("missions.rewards.bronze", "Bronze", "Bronzo"),
                    rewards.Bronze.ToString());
            }
            for (int i = 0; i < rewards.Items.Count; i++)
            {
                QuestItemReward reward = rewards.Items[i];
                if (reward == null || string.IsNullOrWhiteSpace(reward.ItemId))
                {
                    continue;
                }

                ItemDefinition item = inventory?.FindDefinition(reward.ItemId);
                string itemName = item?.DisplayName?.Resolve();
                AppendReward(
                    builder,
                    string.IsNullOrWhiteSpace(itemName) ? HumanizeId(reward.ItemId) : itemName,
                    "x" + Mathf.Max(1, reward.Quantity));
            }

            return builder.Length > 0
                ? builder.ToString().TrimEnd()
                : Localize("missions.rewards.none", "No rewards", "Nessuna ricompensa");
        }

        private void ClearQuestRewardItems()
        {
            foreach (var row in questRewardItems)
                if (row != null) { row.gameObject.SetActive(false); Destroy(row.gameObject); }
            questRewardItems.Clear();
        }

        private void RefreshQuestRewardIcons(QuestDefinition definition)
        {
            if (activeView.questRewardTemplate == null || activeView.questRewardsContent == null) return;
            var rewards = definition?.Rewards;
            var icons = Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            void Add(string label, string amount, Sprite icon)
            {
                var row = Instantiate(activeView.questRewardTemplate, activeView.questRewardsContent);
                row.name = "Mission Reward - " + label;
                row.Bind(label, string.Empty, amount, icon);
                questRewardItems.Add(row);
            }
            if (rewards != null)
            {
                if (rewards.FixedExperience > 0)
                    Add(Localize("missions.rewards.experience", "Experience", "Esperienza"), rewards.FixedExperience.ToString(), icons?.Find("experience"));
                if (rewards.ExpectedLevelExperienceFraction > 0)
                    Add(Localize("missions.rewards.level_experience", "Expected-level experience", "Esperienza del livello previsto"),
                        Mathf.RoundToInt(rewards.ExpectedLevelExperienceFraction * 100) + "%", icons?.Find("experience"));
                if (rewards.Bronze > 0)
                    Add(Localize("missions.rewards.bronze", "Bronze", "Bronzo"), rewards.Bronze.ToString(), icons?.Find("bronze"));
                foreach (var reward in rewards.Items)
                {
                    if (reward == null || string.IsNullOrWhiteSpace(reward.ItemId)) continue;
                    var item = inventory?.FindDefinition(reward.ItemId);
                    Add(item?.DisplayName?.Resolve() ?? HumanizeId(reward.ItemId), "x" + Mathf.Max(1, reward.Quantity), item?.Icon);
                }
            }
            activeView.questRewardsText.gameObject.SetActive(questRewardItems.Count == 0);
        }

        private static void AppendReward(StringBuilder builder, string label, string value)
        {
            if (builder.Length > 0)
            {
                builder.AppendLine();
            }
            builder.Append(label);
            builder.Append(": ");
            builder.Append(value);
        }

        private void ToggleSelectedQuestTracking()
        {
            QuestSaveData quest = questLog?.FindQuest(selectedQuestId);
            if (quest == null || quest.state != QuestSaveState.Active)
            {
                return;
            }

            bool tracked = string.Equals(
                questLog.TrackedQuestId,
                quest.questId,
                StringComparison.OrdinalIgnoreCase);
            questLog.TrackQuest(tracked ? string.Empty : quest.questId);
        }

        private void HandleMissionDetailsScrollInput()
        {
            if (activeView?.missionsPanel == null ||
                !activeView.missionsPanel.gameObject.activeSelf ||
                activeView.questDetailsScrollRect == null)
            {
                return;
            }

            float delta = 0f;
            if (Gamepad.current != null)
            {
                float stick = Gamepad.current.rightStick.ReadValue().y;
                if (Mathf.Abs(stick) >= 0.2f)
                {
                    delta += stick * Time.unscaledDeltaTime * 0.9f;
                }
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.wasPressedThisFrame)
                {
                    delta += 0.25f;
                }
                if (Keyboard.current.pageDownKey.wasPressedThisFrame)
                {
                    delta -= 0.25f;
                }
                if (Keyboard.current.homeKey.wasPressedThisFrame)
                {
                    activeView.questDetailsScrollRect.verticalNormalizedPosition = 1f;
                    return;
                }
                if (Keyboard.current.endKey.wasPressedThisFrame)
                {
                    activeView.questDetailsScrollRect.verticalNormalizedPosition = 0f;
                    return;
                }
            }

            if (!Mathf.Approximately(delta, 0f))
            {
                activeView.questDetailsScrollRect.verticalNormalizedPosition = Mathf.Clamp01(
                    activeView.questDetailsScrollRect.verticalNormalizedPosition + delta);
            }
        }

        private void ResetMissionDetailsScroll()
        {
            if (activeView?.questDetailsScrollRect != null)
            {
                activeView.questDetailsScrollRect.StopMovement();
                activeView.questDetailsScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void ToggleTrackedQuestSection()
        {
            trackedSectionExpanded = !trackedSectionExpanded;
            ApplyQuestSectionStates();
        }

        private void ToggleAssignedQuestSection()
        {
            assignedSectionExpanded = !assignedSectionExpanded;
            ApplyQuestSectionStates();
        }

        private void ToggleCompletedQuestSection()
        {
            completedSectionExpanded = !completedSectionExpanded;
            ApplyQuestSectionStates();
        }

        private void ApplyQuestSectionStates()
        {
            if (activeView == null || !activeView.HasMissionReferences())
            {
                return;
            }
            activeView.trackedQuestSection.SetExpanded(trackedSectionExpanded);
            activeView.assignedQuestSection.SetExpanded(assignedSectionExpanded);
            activeView.completedQuestSection.SetExpanded(completedSectionExpanded);
            RefreshQuestNavigation();
        }

        private void ClearQuestListItems()
        {
            for (int i = 0; i < questListItems.Count; i++)
            {
                GameMenuQuestListItem item = questListItems[i].Item;
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }
            questListItems.Clear();
        }

        private void ClearQuestObjectiveItems()
        {
            for (int i = 0; i < questObjectiveItems.Count; i++)
            {
                GameMenuQuestObjectiveItem item = questObjectiveItems[i];
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }
            questObjectiveItems.Clear();
        }

        private void RefreshInventoryContent(bool resetSelection)
        {
            if (activeView == null || inventory == null || !activeView.HasInventoryReferences())
            {
                return;
            }

            bool restoreListFocus = EventSystem.current?.currentSelectedGameObject?.GetComponent<GameMenuInventoryListItem>() != null;
            SetText(activeView.inventoryBronzeValueText, inventory.Bronze.ToString("N0"));
            var visibleItems = new List<InventoryEntry>();
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                InventoryItemSaveData savedItem = inventory.Items[i];
                ItemDefinition definition = savedItem != null
                    ? inventory.FindDefinition(savedItem.itemId)
                    : null;
                if (savedItem == null ||
                    definition == null ||
                    definition is KeyItemDefinition { IsProtectedStoryObject: true } ||
                    savedItem.quantity <= 0 ||
                    !MatchesInventoryFilters(definition))
                {
                    continue;
                }
                visibleItems.Add(new InventoryEntry(savedItem, definition));
            }

            if (inventory.Catalog != null)
                foreach (var key in inventory.Catalog.Items.OfType<KeyItemDefinition>())
                {
                    var owned = FindProtectedStoryItem(key);
                    if (owned != null && MatchesInventoryFilters(key)) visibleItems.Add(new InventoryEntry(owned, key));
                }
            SortInventoryItems(visibleItems);
            bool selectionChanged = resetSelection ||
                !ContainsInventoryItem(visibleItems, selectedInventoryItemId);
            if (selectionChanged)
            {
                selectedInventoryItemId = visibleItems.Count > 0
                    ? visibleItems[0].Definition.ItemId
                    : string.Empty;
                inventoryActionFeedback = string.Empty;
            }

            ClearInventoryListItems();
            for (int i = 0; i < visibleItems.Count; i++)
            {
                InventoryEntry entry = visibleItems[i];
                GameMenuInventoryListItem item = Instantiate(
                    activeView.inventoryItemTemplate,
                    activeView.inventoryListContent);
                item.gameObject.name = "Inventory Item - " + entry.Definition.ItemId;
                InventoryEntry capturedEntry = entry;
                BindButton(
                    item.Button,
                    () => SelectInventoryItem(capturedEntry.Definition.ItemId));
                item.gameObject.SetActive(true);
                inventoryListItems.Add(new InventoryItemBinding(item, entry));
                ApplyInventoryListItem(item, entry);
            }

            SetText(
                activeView.inventoryCountText,
                visibleItems.Count + " " +
                Localize("inventory.items", "items", "oggetti"));
            RefreshInventoryDetails();
            if (restoreListFocus) Select(GetPreferredInventorySelection());
        }

        private bool MatchesInventoryFilters(ItemDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            if (inventoryCategoryFilter != InventoryCategoryFilter.All &&
                (int)definition.Category != (int)inventoryCategoryFilter - 1)
            {
                return false;
            }

            if (inventoryUsageFilter == InventoryUsageFilter.All)
            {
                return true;
            }

            ConsumableItemDefinition consumable = definition as ConsumableItemDefinition;
            if (consumable == null)
            {
                return false;
            }

            ItemUsageContext context = inventoryUsageFilter == InventoryUsageFilter.Exploration
                ? ItemUsageContext.Exploration
                : ItemUsageContext.Combat;
            return consumable.CanUseIn(context);
        }

        private void SortInventoryItems(List<InventoryEntry> entries)
        {
            entries.Sort((left, right) =>
            {
                int comparison;
                switch (inventorySortMode)
                {
                    case InventorySortMode.Category:
                        comparison = left.Definition.Category.CompareTo(right.Definition.Category);
                        if (comparison != 0)
                        {
                            return comparison;
                        }
                        break;

                    case InventorySortMode.Quantity:
                        comparison = right.SavedItem.quantity.CompareTo(left.SavedItem.quantity);
                        if (comparison != 0)
                        {
                            return comparison;
                        }
                        break;
                }

                return string.Compare(
                    ResolveItemName(left.Definition),
                    ResolveItemName(right.Definition),
                    StringComparison.CurrentCultureIgnoreCase);
            });
        }

        private void ApplyInventoryListItem(
            GameMenuInventoryListItem item,
            InventoryEntry entry)
        {
            string equippedCharacterId = FindEquippedCharacterId(entry.Definition.ItemId);
            bool selected = string.Equals(
                selectedInventoryItemId,
                entry.Definition.ItemId,
                StringComparison.OrdinalIgnoreCase);
            item.Apply(
                ResolveItemName(entry.Definition),
                LocalizeItemCategory(entry.Definition.Category),
                entry.SavedItem.quantity,
                string.IsNullOrEmpty(equippedCharacterId)
                    ? string.Empty
                    : Localize("inventory.equipped_badge", "EQUIPPED", "EQUIPAGGIATO"),
                entry.Definition.Icon,
                entry.Definition.Category,
                selected);
        }

        private void SelectInventoryItem(string itemId)
        {
            selectedInventoryItemId = itemId;
            inventoryActionFeedback = string.Empty;
            ResetInventoryDetailsScroll();
            UpdateInventoryListSelection();
            RefreshInventoryDetails();
        }

        private void UpdateInventoryListSelection()
        {
            for (int i = 0; i < inventoryListItems.Count; i++)
            {
                InventoryItemBinding binding = inventoryListItems[i];
                if (binding.Item != null)
                {
                    ApplyInventoryListItem(binding.Item, binding.Entry);
                }
            }
        }

        private void RefreshInventoryDetails()
        {
            InventoryItemSaveData savedItem = FindInventorySaveItem(selectedInventoryItemId);
            ItemDefinition definition = savedItem != null
                ? inventory?.FindDefinition(savedItem.itemId)
                : null;
            if (savedItem == null || definition == null)
            {
                activeView.inventoryDetailsRoot.SetActive(false);
                activeView.inventoryEmptyStateText.gameObject.SetActive(true);
                activeView.inventoryTargetRoot.SetActive(false);
                activeView.inventoryUseButton.gameObject.SetActive(false);
                SetText(activeView.inventoryFeedbackText, string.Empty);
                RefreshInventoryNavigation();
                return;
            }

            activeView.inventoryEmptyStateText.gameObject.SetActive(false);
            activeView.inventoryDetailsRoot.SetActive(true);
            activeView.inventoryIconImage.sprite = definition.Icon;
            activeView.inventoryIconImage.preserveAspect = true;
            activeView.inventoryIconImage.color = definition.Icon != null
                ? Color.white
                : InventoryCategoryColor(definition.Category);
            SetText(activeView.inventoryCategoryText, LocalizeItemCategory(definition.Category));
            SetText(activeView.inventoryRarityText, LocalizeItemRarity(definition.Rarity));
            SetText(activeView.inventoryNameText, ResolveItemName(definition));
            SetText(activeView.inventoryDescriptionText, definition.Description?.Resolve());
            SetText(
                activeView.inventoryQuantityValueText,
                savedItem.quantity + " / " + definition.MaximumQuantity);
            SetText(activeView.inventoryUsageValueText, BuildItemUsageSummary(definition));
            string effectSummary = BuildItemEffectSummary(definition);
            SetText(activeView.inventoryEffectValueText, effectSummary);
            activeView.inventoryEffectValueText.transform.parent.gameObject.SetActive(
                !string.IsNullOrWhiteSpace(effectSummary) && !string.Equals(effectSummary, definition.Description?.Resolve(), StringComparison.Ordinal));
            SetText(
                activeView.inventoryPriceValueText,
                definition.IsPurchasable
                    ? definition.PurchasePrice + " " +
                        Localize("inventory.bronze", "Bronze", "Bronzo")
                    : Localize(
                        "inventory.not_purchasable",
                        "Not purchasable",
                        "Non acquistabile"));

            string equippedCharacterId = FindEquippedCharacterId(definition.ItemId);
            SetText(
                activeView.inventoryEquippedText,
                string.IsNullOrEmpty(equippedCharacterId)
                    ? string.Empty
                    : Localize("inventory.equipped_by", "Equipped by", "Equipaggiato da") +
                        " " + ResolveCharacterName(equippedCharacterId));
            activeView.inventoryEquippedText.gameObject.SetActive(!string.IsNullOrEmpty(equippedCharacterId));

            RefreshInventoryAction(definition);
            RefreshInventoryNavigation();
        }

        private void RefreshInventoryNavigation()
        {
            if (activeView.inventoryBackButton == null) return;
            var filters = new[] { activeView.inventoryCategoryDropdown, activeView.inventoryUsageDropdown, activeView.inventorySortDropdown };
            var rows = inventoryListItems.Where(binding => binding.Item != null).Select(binding => binding.Item.Button).ToArray();
            Selectable first = rows.Length > 0 ? rows[0] : activeView.inventoryBackButton;
            bool targetAvailable = activeView.inventoryTargetRoot.activeSelf && activeView.inventoryTargetDropdown.interactable;
            bool useAvailable = activeView.inventoryUseButton.gameObject.activeSelf && activeView.inventoryUseButton.interactable;
            Selectable target = targetAvailable
                ? activeView.inventoryTargetDropdown : useAvailable
                    ? activeView.inventoryUseButton : activeView.inventoryBackButton;
            for (int i = 0; i < filters.Length; i++)
                filters[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = activeView.inventoryTabButton,
                    selectOnDown = first, selectOnLeft = i > 0 ? filters[i - 1] : null, selectOnRight = i + 1 < filters.Length ? filters[i + 1] : null };
            for (int i = 0; i < rows.Length; i++)
                rows[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i > 0 ? rows[i - 1] : filters[0],
                    selectOnDown = i + 1 < rows.Length ? rows[i + 1] : activeView.inventoryBackButton, selectOnRight = target };
            activeView.inventoryTargetDropdown.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = GetPreferredInventorySelection(), selectOnUp = filters[2],
                selectOnDown = useAvailable ? activeView.inventoryUseButton : activeView.inventoryBackButton };
            activeView.inventoryBackButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = GetPreferredInventorySelection(), selectOnRight = useAvailable
                    ? activeView.inventoryUseButton : null };
            activeView.inventoryUseButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = activeView.inventoryBackButton, selectOnUp = targetAvailable
                    ? activeView.inventoryTargetDropdown : GetPreferredInventorySelection() };
        }

        private void RefreshInventoryAction(ItemDefinition definition)
        {
            ConsumableItemDefinition consumable = definition as ConsumableItemDefinition;
            bool canAttemptExplorationUse =
                consumable != null &&
                consumable.CanUseIn(ItemUsageContext.Exploration);
            activeView.inventoryTargetRoot.SetActive(canAttemptExplorationUse);
            activeView.inventoryUseButton.gameObject.SetActive(canAttemptExplorationUse);

            if (!canAttemptExplorationUse)
            {
                string passiveMessage;
                if (consumable != null)
                {
                    passiveMessage = Localize(
                        "inventory.combat_only",
                        "This item can only be used during combat.",
                        "Questo oggetto pu\u00f2 essere usato solo in combattimento.");
                }
                else if (definition is TalismanDefinition)
                {
                    passiveMessage = Localize(
                        "inventory.equip_from_party",
                        "Equip Talismans from the Party panel.",
                        "Equipaggia i Talismani dal pannello Party.");
                }
                else
                {
                    passiveMessage = string.Empty;
                }
                SetText(activeView.inventoryFeedbackText, passiveMessage);
                return;
            }

            PopulateInventoryTargets(consumable);
            ExplorationItemUseResult result = ExplorationItemUseService.Evaluate(
                consumable,
                selectedInventoryTargetId,
                inventory,
                party);
            activeView.inventoryUseButton.interactable =
                result == ExplorationItemUseResult.Success;
            SetText(
                activeView.inventoryFeedbackText,
                !string.IsNullOrEmpty(inventoryActionFeedback)
                    ? inventoryActionFeedback
                    : LocalizeInventoryUseResult(result));
        }

        private void PopulateInventoryTargets(ConsumableItemDefinition consumable)
        {
            inventoryTargetIds.Clear();
            var options = new List<Dropdown.OptionData>();
            if (consumable.Target == ItemTarget.AllPartyMembers)
            {
                inventoryTargetIds.Add(string.Empty);
                options.Add(new Dropdown.OptionData(
                    Localize(
                        "inventory.target.all_party",
                        "Entire active party",
                        "Intero party attivo")));
            }
            else if (party != null)
            {
                for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
                {
                    string characterId = party.ActiveCharacterIds[i];
                    PartyMemberSaveData member = party.FindMember(characterId);
                    if (member == null || !member.isAvailable)
                    {
                        continue;
                    }
                    inventoryTargetIds.Add(member.characterId);
                    options.Add(new Dropdown.OptionData(ResolveCharacterName(member.characterId)));
                }
            }

            activeView.inventoryTargetDropdown.ClearOptions();
            activeView.inventoryTargetDropdown.AddOptions(options);
            int selectedIndex = inventoryTargetIds.FindIndex(id =>
                string.Equals(id, selectedInventoryTargetId, StringComparison.OrdinalIgnoreCase));
            if (selectedIndex < 0)
            {
                selectedIndex = inventoryTargetIds.Count > 0 ? 0 : -1;
            }
            selectedInventoryTargetId = selectedIndex >= 0
                ? inventoryTargetIds[selectedIndex]
                : string.Empty;
            activeView.inventoryTargetDropdown.SetValueWithoutNotify(Mathf.Max(0, selectedIndex));
            activeView.inventoryTargetDropdown.interactable =
                consumable.Target == ItemTarget.SinglePartyMember &&
                inventoryTargetIds.Count > 1;
            RefreshInventoryTargetHealth();
        }

        private void RefreshInventoryTargetHealth()
        {
            PartyMemberSaveData member = party?.FindMember(selectedInventoryTargetId);
            if (member == null)
            {
                SetText(activeView.inventoryTargetHealthText, string.Empty);
                if (activeView.inventoryTargetHealthSlider != null) activeView.inventoryTargetHealthSlider.gameObject.SetActive(false);
                SetText(activeView.inventoryTargetStatusText, string.Empty);
                return;
            }

            bool separateStatus = activeView.inventoryTargetStatusText != null;
            SetText(
                activeView.inventoryTargetHealthText,
                Localize("inventory.level_short", "LV", "LIV") + " " + member.level +
                " | HP " + member.currentHealth + " / " + party.GetMaximumHealth(member) +
                (separateStatus ? string.Empty : BuildConditionSuffix(member, false, 1)));
            SetText(activeView.inventoryTargetStatusText, BuildConditionSuffix(member, true, int.MaxValue).TrimStart(' ', '|'));
            if (activeView.inventoryTargetHealthSlider != null)
            {
                activeView.inventoryTargetHealthSlider.gameObject.SetActive(true);
                activeView.inventoryTargetHealthSlider.SetValueWithoutNotify((float)member.currentHealth / Mathf.Max(1, party.GetMaximumHealth(member)));
            }
        }

        private void UseSelectedInventoryItem()
        {
            ConsumableItemDefinition consumable =
                inventory?.FindDefinition(selectedInventoryItemId) as ConsumableItemDefinition;
            if (consumable == null)
            {
                return;
            }

            string itemName = ResolveItemName(consumable);
            string targetName = consumable.Target == ItemTarget.AllPartyMembers
                ? Localize("inventory.target.party", "the party", "il party")
                : ResolveCharacterName(selectedInventoryTargetId);
            ExplorationItemUseResult result = ExplorationItemUseService.TryUse(
                consumable,
                selectedInventoryTargetId,
                inventory,
                party);
            inventoryActionFeedback = result == ExplorationItemUseResult.Success
                ? itemName + " " +
                    Localize("inventory.used_on", "used on", "usato su") +
                    " " + targetName + "."
                : LocalizeInventoryUseResult(result);
            RefreshInventoryContent(false);
            Select(activeView.inventoryUseButton.IsActive() && activeView.inventoryUseButton.IsInteractable()
                ? activeView.inventoryUseButton
                : GetPreferredInventorySelection());
        }

        private void HandleInventoryCategoryChanged(int value)
        {
            inventoryCategoryFilter = (InventoryCategoryFilter)Mathf.Clamp(
                value,
                0,
                Enum.GetValues(typeof(InventoryCategoryFilter)).Length - 1);
            inventoryActionFeedback = string.Empty;
            RefreshInventoryContent(true);
        }

        private void HandleInventoryUsageChanged(int value)
        {
            inventoryUsageFilter = (InventoryUsageFilter)Mathf.Clamp(
                value,
                0,
                Enum.GetValues(typeof(InventoryUsageFilter)).Length - 1);
            inventoryActionFeedback = string.Empty;
            RefreshInventoryContent(true);
        }

        private void HandleInventorySortChanged(int value)
        {
            inventorySortMode = (InventorySortMode)Mathf.Clamp(
                value,
                0,
                Enum.GetValues(typeof(InventorySortMode)).Length - 1);
            RefreshInventoryContent(false);
        }

        private void HandleInventoryTargetChanged(int value)
        {
            if (value < 0 || value >= inventoryTargetIds.Count)
            {
                selectedInventoryTargetId = string.Empty;
            }
            else
            {
                selectedInventoryTargetId = inventoryTargetIds[value];
            }
            inventoryActionFeedback = string.Empty;
            RefreshInventoryTargetHealth();
            RefreshInventoryDetails();
        }

        private void ClearInventoryListItems()
        {
            for (int i = 0; i < inventoryListItems.Count; i++)
            {
                GameMenuInventoryListItem item = inventoryListItems[i].Item;
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }
            inventoryListItems.Clear();
        }

        private InventoryItemSaveData FindInventorySaveItem(string itemId)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }
            if (inventory.FindDefinition(itemId) is KeyItemDefinition { IsProtectedStoryObject: true } key)
                return FindProtectedStoryItem(key);
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                InventoryItemSaveData item = inventory.Items[i];
                if (item != null &&
                    string.Equals(item.itemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
            return null;
        }

        private InventoryItemSaveData FindProtectedStoryItem(KeyItemDefinition key)
        {
            // The narrative pickup remains the sole saved source of ownership, including old saves.
            if (inventoryExploration == null)
                inventoryExploration = FindFirstObjectByType<DiviniumShardana.World.ExplorationStateSaveComponent>();
            return key.IsProtectedStoryObject &&
                inventoryExploration?.IsPickupCollected(key.ItemId) == true
                ? new InventoryItemSaveData { itemId = key.ItemId, quantity = 1 }
                : null;
        }

        private string FindEquippedCharacterId(string itemId)
        {
            if (party == null || string.IsNullOrWhiteSpace(itemId))
            {
                return string.Empty;
            }
            for (int i = 0; i < party.Members.Count; i++)
            {
                PartyMemberSaveData member = party.Members[i];
                if (member != null &&
                    string.Equals(
                        member.equippedTalismanId,
                        itemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return member.characterId;
                }
            }
            return string.Empty;
        }

        private Selectable GetPreferredInventorySelection()
        {
            for (int i = 0; i < inventoryListItems.Count; i++)
            {
                InventoryItemBinding binding = inventoryListItems[i];
                if (binding.Item != null &&
                    binding.Item.gameObject.activeInHierarchy &&
                    string.Equals(
                        binding.Entry.Definition.ItemId,
                        selectedInventoryItemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return binding.Item.Button;
                }
            }
            return activeView.inventoryCategoryDropdown;
        }

        private static bool ContainsInventoryItem(
            IReadOnlyList<InventoryEntry> entries,
            string itemId)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(
                    entries[i].Definition.ItemId,
                    itemId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private string ResolveItemName(ItemDefinition definition)
        {
            string resolved = definition?.DisplayName?.Resolve();
            return !string.IsNullOrWhiteSpace(resolved)
                ? resolved
                : HumanizeId(definition?.ItemId);
        }

        private string ResolveCharacterName(string characterId)
        {
            string resolved = party?.FindDefinition(characterId)?.DisplayName?.Resolve();
            return !string.IsNullOrWhiteSpace(resolved)
                ? resolved
                : HumanizeId(characterId);
        }

        private string LocalizeItemCategory(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Talisman:
                    return Localize("inventory.category.talisman", "Talisman", "Talismano");
                case ItemCategory.KeyItem:
                    return Localize("inventory.category.key_item", "Key item", "Oggetto chiave");
                default:
                    return Localize("inventory.category.consumable", "Consumable", "Consumabile");
            }
        }

        private string LocalizeItemRarity(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare:
                    return Localize("inventory.rarity.rare", "Rare", "Raro");
                case ItemRarity.Unique:
                    return Localize("inventory.rarity.unique", "Unique", "Unico");
                default:
                    return Localize("inventory.rarity.common", "Common", "Comune");
            }
        }

        private string BuildItemUsageSummary(ItemDefinition definition)
        {
            ConsumableItemDefinition consumable = definition as ConsumableItemDefinition;
            if (consumable == null)
            {
                return definition is TalismanDefinition
                    ? Localize(
                        "inventory.usage.equip_outside",
                        "Equip outside combat",
                        "Equipaggiabile fuori combattimento")
                    : Localize(
                        "inventory.usage.not_consumable",
                        "Not consumable",
                        "Non consumabile");
            }

            bool combat = consumable.CanUseIn(ItemUsageContext.Combat);
            bool exploration = consumable.CanUseIn(ItemUsageContext.Exploration);
            if (combat && exploration)
            {
                return Localize(
                    "inventory.usage.both",
                    "Combat and exploration",
                    "Combattimento ed esplorazione");
            }
            if (exploration)
            {
                return Localize(
                    "inventory.usage.exploration",
                    "Exploration",
                    "Esplorazione");
            }
            return combat
                ? Localize("inventory.usage.combat", "Combat", "Combattimento")
                : Localize("inventory.usage.none", "No active use", "Nessun uso attivo");
        }

        private string BuildItemEffectSummary(ItemDefinition definition)
        {
            ConsumableItemDefinition consumable = definition as ConsumableItemDefinition;
            if (consumable == null)
            {
                return definition?.Description?.Resolve() ?? string.Empty;
            }

            switch (consumable.EffectKind)
            {
                case ConsumableEffectKind.HealHealthPercent:
                    return Localize(
                        "inventory.effect.heal",
                        "Restore",
                        "Ripristina") + " " +
                        Mathf.RoundToInt(consumable.EffectValue * 100f) +
                        "% " + Localize(
                            "inventory.effect.maximum_hp",
                            "maximum HP",
                            "degli HP massimi");
                case ConsumableEffectKind.RemoveOneCommonStatus:
                    return Localize(
                        "inventory.effect.remove_one_status",
                        "Remove one common status",
                        "Rimuove uno status comune");
                case ConsumableEffectKind.RemoveAllCommonStatuses:
                    return Localize(
                        "inventory.effect.remove_all_statuses",
                        "Remove all common statuses",
                        "Rimuove tutti gli status comuni");
                case ConsumableEffectKind.ReviveHealthPercent:
                    return Localize("inventory.effect.revive", "Revive at", "Rianima al") +
                        " " + Mathf.RoundToInt(consumable.EffectValue * 100f) + "% HP";
                case ConsumableEffectKind.RestoreEnergy:
                    return "+" + Mathf.RoundToInt(consumable.EffectValue) + " " +
                        Localize("inventory.effect.energy", "Energy", "Energia");
                case ConsumableEffectKind.ApplyStatus:
                    return (party?.FindStatusDefinition(consumable.StatusId)?.DisplayName?.Resolve() ?? HumanizeId(consumable.StatusId)) + " | " +
                        Mathf.RoundToInt(consumable.EffectValue) + " " +
                        Localize("inventory.effect.rounds", "rounds", "round");
                case ConsumableEffectKind.GainLevel:
                    return "+" + Mathf.Max(1, Mathf.RoundToInt(consumable.EffectValue)) + " " +
                        Localize("inventory.effect.level", "level", "livello");
                default:
                    return definition.Description?.Resolve() ?? string.Empty;
            }
        }

        private string LocalizeInventoryUseResult(ExplorationItemUseResult result)
        {
            switch (result)
            {
                case ExplorationItemUseResult.Success:
                    return Localize(
                        "inventory.ready_to_use",
                        "Ready to use.",
                        "Pronto per l'uso.");
                case ExplorationItemUseResult.ItemUnavailable:
                    return Localize(
                        "inventory.item_unavailable",
                        "This item is no longer available.",
                        "Questo oggetto non \u00e8 pi\u00f9 disponibile.");
                case ExplorationItemUseResult.NotUsableInExploration:
                    return Localize(
                        "inventory.combat_only",
                        "This item can only be used during combat.",
                        "Questo oggetto pu\u00f2 essere usato solo in combattimento.");
                case ExplorationItemUseResult.TargetAtFullHealth:
                    return Localize(
                        "inventory.target_full_health",
                        "The selected member already has full HP.",
                        "Il membro selezionato ha gi\u00e0 tutti gli HP.");
                case ExplorationItemUseResult.TargetDefeated:
                    return Localize(
                        "inventory.target_defeated",
                        "Healing items cannot revive a defeated member.",
                        "Gli oggetti curativi non possono rianimare un membro sconfitto.");
                case ExplorationItemUseResult.NoRemovableStatus:
                    return Localize(
                        "inventory.no_removable_status",
                        "The selected member has no removable common status.",
                        "Il membro selezionato non ha status comuni rimovibili.");
                case ExplorationItemUseResult.MaximumLevel:
                    return Localize(
                        "inventory.maximum_level",
                        "The selected member is already at maximum level.",
                        "Il membro selezionato \u00e8 gi\u00e0 al livello massimo.");
                case ExplorationItemUseResult.RestrictedTarget:
                    return Localize(
                        "inventory.restricted_target",
                        "This item cannot be used on the selected member.",
                        "Questo oggetto non pu\u00f2 essere usato sul membro selezionato.");
                case ExplorationItemUseResult.UnsupportedEffect:
                    return Localize(
                        "inventory.effect_not_available",
                        "This effect cannot be used while exploring.",
                        "Questo effetto non pu\u00f2 essere usato durante l'esplorazione.");
                default:
                    return Localize(
                        "inventory.invalid_target",
                        "Select a valid party member.",
                        "Seleziona un membro valido del party.");
            }
        }

        private Color InventoryCategoryColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Talisman:
                    return DiviniumUiPalette.MutedGold(activeView);
                case ItemCategory.KeyItem:
                    return DiviniumUiPalette.Parchment(activeView);
                default:
                    return DiviniumUiPalette.NaturalAccent(activeView);
            }
        }

        private void HandleInventoryDetailsScrollInput()
        {
            if (activeView?.inventoryPanel == null ||
                !activeView.inventoryPanel.gameObject.activeSelf ||
                activeView.inventoryDetailsScrollRect == null)
            {
                return;
            }

            float delta = 0f;
            if (Gamepad.current != null)
            {
                float stick = Gamepad.current.rightStick.ReadValue().y;
                if (Mathf.Abs(stick) >= 0.2f)
                {
                    delta += stick * Time.unscaledDeltaTime * 0.9f;
                }
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.wasPressedThisFrame)
                {
                    delta += 0.25f;
                }
                if (Keyboard.current.pageDownKey.wasPressedThisFrame)
                {
                    delta -= 0.25f;
                }
            }

            if (!Mathf.Approximately(delta, 0f))
            {
                activeView.inventoryDetailsScrollRect.verticalNormalizedPosition = Mathf.Clamp01(
                    activeView.inventoryDetailsScrollRect.verticalNormalizedPosition + delta);
            }
        }

        private void ResetInventoryDetailsScroll()
        {
            activeView.inventoryDetailsScrollRect.StopMovement();
            activeView.inventoryDetailsScrollRect.verticalNormalizedPosition = 1f;
        }

        private void RefreshPartyContent(bool resetSelection)
        {
            if (activeView == null ||
                party == null ||
                inventory == null ||
                !activeView.HasPartyReferences())
            {
                return;
            }

            var availableMembers = new List<PartyMemberSaveData>();
            bool restoreOverviewFocus = activeView.HasPartyOverview && !partyCharacterDetailsOpen &&
                EventSystem.current?.currentSelectedGameObject?.GetComponent<GameMenuPartySlotItem>() != null;
            for (int i = 0; i < party.Members.Count; i++)
            {
                PartyMemberSaveData member = party.Members[i];
                if (member != null && member.isAvailable && party.FindDefinition(member.characterId) != null)
                {
                    availableMembers.Add(member);
                }
            }
            availableMembers.Sort(ComparePartyMembers);
            if (activeView.HasPartyOverview && !string.IsNullOrEmpty(selectedPartyCharacterId) &&
                !ContainsPartyMember(availableMembers, selectedPartyCharacterId)) ResetPartyPresentation();

            if (resetSelection ||
                !ContainsPartyMember(availableMembers, selectedPartyCharacterId))
            {
                selectedPartyCharacterId = party.ActiveCharacterIds.Count > 0
                    ? party.ActiveCharacterIds[0]
                    : availableMembers.Count > 0
                        ? availableMembers[0].characterId
                        : string.Empty;
                PartyMemberSaveData initialMember = party.FindMember(selectedPartyCharacterId);
                selectedPartySlotIndex = initialMember != null
                    ? initialMember.activeSlotIndex
                    : -1;
                partyActionFeedback = string.Empty;
            }
            else
            {
                PartyMemberSaveData selectedMember = party.FindMember(selectedPartyCharacterId);
                if (selectedMember != null && selectedMember.activeSlotIndex >= 0)
                {
                    selectedPartySlotIndex = selectedMember.activeSlotIndex;
                }
            }

            SetText(
                activeView.partyActiveCountText,
                party.ActiveCharacterIds.Count + " / " + party.MaximumActiveMembers);
            SetText(
                activeView.partyRosterCountText,
                availableMembers.Count + " " +
                Localize("party.members", "members", "membri"));

            RebuildPartySlots();
            if (activeView.HasPartyOverview) RebuildPartyReserves(availableMembers);
            else RebuildPartyRoster(availableMembers);
            RefreshPartyDetails();
            RefreshPartyOverviewNavigation();
            if (restoreOverviewFocus) Select(GetPreferredPartySelection());
        }

        private void RebuildPartySlots()
        {
            ClearPartySlotItems();
            for (int slotIndex = 0; slotIndex < party.MaximumActiveMembers; slotIndex++)
            {
                GameMenuPartySlotItem item = Instantiate(
                    activeView.partySlotTemplate,
                    activeView.partySlotsContent);
                item.gameObject.name = "Active Party Slot " + (slotIndex + 1);
                int capturedSlotIndex = slotIndex;
                BindButton(item.Button, () => SelectPartySlot(capturedSlotIndex));
                item.gameObject.SetActive(true);
                partySlotItems.Add(item);
                item.Button.interactable = !activeView.HasPartyOverview || slotIndex < party.ActiveCharacterIds.Count;

                if (slotIndex >= party.ActiveCharacterIds.Count)
                {
                    item.ApplyEmpty(
                        slotIndex,
                        Localize("party.empty_slot", "Empty slot", "Slot vuoto"),
                        !activeView.HasPartyOverview && selectedPartySlotIndex == slotIndex);
                    continue;
                }

                PartyMemberSaveData member = party.FindMember(
                    party.ActiveCharacterIds[slotIndex]);
                CharacterDefinition definition = member != null
                    ? party.FindDefinition(member.characterId)
                    : null;
                if (member == null || definition == null)
                {
                    item.ApplyEmpty(
                        slotIndex,
                        Localize("party.empty_slot", "Empty slot", "Slot vuoto"),
                        !activeView.HasPartyOverview && selectedPartySlotIndex == slotIndex);
                    continue;
                }

                int maximumHealth = party.GetMaximumHealth(member);
                item.ApplyMember(
                    slotIndex,
                    ResolveCharacterName(member.characterId),
                    ResolveCharacterRole(definition),
                    Localize("party.level_short", "LV", "LIV") + " " + member.level,
                    member.currentHealth <= 0
                        ? "KO | 0 / " + maximumHealth
                        : member.currentHealth + " / " + maximumHealth,
                    maximumHealth > 0 ? member.currentHealth / (float)maximumHealth : 0f,
                    definition.Portrait,
                    activeView.HasPartyOverview
                        ? string.Equals(selectedPartyCharacterId, member.characterId, StringComparison.OrdinalIgnoreCase)
                        : selectedPartySlotIndex == slotIndex,
                    BuildConditionSuffix(member, false, 1).TrimStart(' ', '|'));
            }
        }

        private void RebuildPartyReserves(IReadOnlyList<PartyMemberSaveData> availableMembers)
        {
            foreach (var old in partyReserveItems)
                if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            partyReserveItems.Clear(); partyReserveIds.Clear();
            var reserves = availableMembers.Where(member => member.activeSlotIndex < 0).Take(4).ToArray();
            SetText(activeView.partyReserveCountText, reserves.Length + " / 4");
            SetText(activeView.partyOverviewStatusText, string.IsNullOrEmpty(pendingPartyReplacementId) ? string.Empty :
                Localize("party.choose_replacement", "Choose an active slot", "Scegli uno slot attivo") + ": " + ResolveCharacterName(pendingPartyReplacementId));
            for (int i = 0; i < 4; i++)
            {
                var item = Instantiate(activeView.partySlotTemplate, activeView.partyReserveSlotsContent);
                item.name = "Reserve Party Slot " + (i + 1); item.gameObject.SetActive(true); partyReserveItems.Add(item);
                if (i >= reserves.Length)
                {
                    item.ApplyEmpty(i + 4, Localize("party.empty_slot", "Empty slot", "Slot vuoto"), false);
                    item.Button.interactable = false; continue;
                }
                var member = reserves[i]; var definition = party.FindDefinition(member.characterId);
                string id = member.characterId; partyReserveIds.Add(id);
                BindButton(item.Button, () => SelectPartyMember(id));
                item.Button.interactable = string.IsNullOrEmpty(pendingPartyReplacementId);
                int max = party.GetMaximumHealth(member);
                item.ApplyMember(i + 4, ResolveCharacterName(id), ResolveCharacterRole(definition),
                    Localize("party.level_short", "LV", "LIV") + " " + member.level,
                    member.currentHealth + " / " + max, (float)member.currentHealth / Mathf.Max(1, max), definition.Portrait,
                    string.Equals(selectedPartyCharacterId, id, StringComparison.OrdinalIgnoreCase),
                    BuildConditionSuffix(member, false, 1).TrimStart(' ', '|'));
            }
        }

        private void RebuildPartyRoster(IReadOnlyList<PartyMemberSaveData> availableMembers)
        {
            ClearPartyRosterItems();
            for (int i = 0; i < availableMembers.Count; i++)
            {
                PartyMemberSaveData member = availableMembers[i];
                CharacterDefinition definition = party.FindDefinition(member.characterId);
                GameMenuPartyRosterItem item = Instantiate(
                    activeView.partyRosterItemTemplate,
                    activeView.partyRosterContent);
                item.gameObject.name = "Party Member - " + member.characterId;
                string capturedCharacterId = member.characterId;
                BindButton(item.Button, () => SelectPartyMember(capturedCharacterId));
                item.gameObject.SetActive(true);
                partyRosterItems.Add(new PartyRosterBinding(item, member.characterId));
                ApplyPartyRosterItem(item, member, definition);
            }
        }

        private void ApplyPartyRosterItem(
            GameMenuPartyRosterItem item,
            PartyMemberSaveData member,
            CharacterDefinition definition)
        {
            bool active = member.activeSlotIndex >= 0;
            string deploymentStatus = active
                ? Localize("party.status.active", "ACTIVE", "ATTIVO") +
                    " " + (member.activeSlotIndex + 1)
                : Localize("party.status.reserve", "RESERVE", "RISERVA");
            item.Apply(
                ResolveCharacterName(member.characterId),
                ResolveCharacterRole(definition),
                Localize("party.level_short", "LV", "LIV") + " " + member.level,
                deploymentStatus +
                    BuildConditionSuffix(member, false, 1),
                definition?.Portrait,
                string.Equals(
                    selectedPartyCharacterId,
                    member.characterId,
                    StringComparison.OrdinalIgnoreCase),
                active);
        }

        private void SelectPartySlot(int slotIndex)
        {
            if (activeView.HasPartyOverview)
            {
                if (!string.IsNullOrEmpty(pendingPartyReplacementId)) CompletePartyReplacement(slotIndex);
                else if (slotIndex >= 0 && slotIndex < party.ActiveCharacterIds.Count) SelectPartyMember(party.ActiveCharacterIds[slotIndex]);
                return;
            }
            selectedPartySlotIndex = Mathf.Clamp(
                slotIndex,
                0,
                Mathf.Max(0, party.MaximumActiveMembers - 1));
            if (slotIndex >= 0 && slotIndex < party.ActiveCharacterIds.Count)
            {
                selectedPartyCharacterId = party.ActiveCharacterIds[slotIndex];
            }
            partyActionFeedback = string.Empty;
            ResetPartyDetailsScroll();
            RefreshPartyContent(false);
        }

        private void ResetPartyPresentation()
        {
            partyTransitions?.Dispose();
            partyCharacterDetailsOpen = false; pendingPartyReplacementId = null;
            if (activeView?.HasPartyOverview != true) return;
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.partyCharacterPanel, false);
            PanelTransitionCoordinator.SetVisibleImmediate(activeView.partyOverviewPanel, true);
        }

        private void ShowPartyCharacterDetails()
        {
            if (!activeView.HasPartyOverview) return;
            partyCharacterDetailsOpen = true;
            partyTransitions.SetVisible(activeView.partyOverviewPanel, false);
            partyTransitions.SetVisible(activeView.partyCharacterPanel, true);
            Select(activeView.partyDetailsBackButton);
        }

        private void ClosePartyCharacterDetails()
        {
            if (!activeView.HasPartyOverview || !partyCharacterDetailsOpen) return;
            ClosePartyTechniqueDetails(false, false);
            partyCharacterDetailsOpen = false;
            partyTransitions.SetVisible(activeView.partyCharacterPanel, false);
            partyTransitions.SetVisible(activeView.partyOverviewPanel, true);
            Select(GetPreferredPartySelection()); UIAudioService.Play(UISound.Back);
        }

        private void HandlePartyOverviewBack()
        {
            if (!string.IsNullOrEmpty(pendingPartyReplacementId)) CancelPartyReplacement();
            else CloseGameMenu();
        }

        private void BeginPartyReplacement()
        {
            if (!activeView.HasPartyOverview || IsTransitioning || string.IsNullOrEmpty(selectedPartyCharacterId)) return;
            pendingPartyReplacementId = selectedPartyCharacterId;
            partyCharacterDetailsOpen = false;
            RefreshPartyContent(false);
            partyTransitions.SetVisible(activeView.partyCharacterPanel, false);
            partyTransitions.SetVisible(activeView.partyOverviewPanel, true);
            Select(partySlotItems.FirstOrDefault(item => item.Button.interactable)?.Button);
        }

        private void CompletePartyReplacement(int slotIndex)
        {
            string id = pendingPartyReplacementId;
            if (string.IsNullOrEmpty(id)) return;
            bool success = party.TryAssignActiveSlot(id, slotIndex);
            pendingPartyReplacementId = null;
            selectedPartyCharacterId = id;
            partyActionFeedback = success ? string.Empty : Localize("party.action.failed", "The active party could not be changed.", "Non \u00e8 stato possibile modificare il party attivo.");
            RefreshPartyContent(false); ShowPartyCharacterDetails();
        }

        private void CancelPartyReplacement()
        {
            pendingPartyReplacementId = null;
            RefreshPartyContent(false); ShowPartyCharacterDetails(); UIAudioService.Play(UISound.Back);
        }

        private void RefreshPartyOverviewNavigation()
        {
            if (!activeView.HasPartyOverview) return;
            for (int i = 0; i < partySlotItems.Count; i++)
            {
                var left = partySlotItems[i].Button;
                var right = partyReserveItems.Count > i && partyReserveItems[i].Button.interactable ? partyReserveItems[i].Button : null;
                left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i > 0 ? partySlotItems[i - 1].Button : activeView.partyTabButton,
                    selectOnDown = i + 1 < party.ActiveCharacterIds.Count ? partySlotItems[i + 1].Button : activeView.partyOverviewBackButton, selectOnRight = right };
                if (right != null) right.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft = left.interactable ? left : partySlotItems.FirstOrDefault(item => item.Button.interactable)?.Button,
                    selectOnUp = i > 0 ? partyReserveItems[i - 1].Button : activeView.partyTabButton,
                    selectOnDown = i + 1 < partyReserveIds.Count ? partyReserveItems[i + 1].Button : activeView.partyOverviewBackButton };
            }
            activeView.partyOverviewBackButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = GetPreferredPartySelection() };
            activeView.partyDetailsBackButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = activeView.partyTalismanDropdown, selectOnRight = activeView.partyCompositionButton.interactable
                    ? activeView.partyCompositionButton : activeView.partyMoveButton };
            activeView.partyCompositionButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = activeView.partyDetailsBackButton, selectOnRight = activeView.partyMoveButton, selectOnUp = activeView.partyTalismanDropdown };
            if (activeView.partyMoveButton != null) activeView.partyMoveButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = activeView.partyCompositionButton.interactable ? activeView.partyCompositionButton : activeView.partyDetailsBackButton,
                selectOnUp = activeView.partyTalismanDropdown };
        }

        private void SelectPartyMember(string characterId)
        {
            PartyMemberSaveData member = party?.FindMember(characterId);
            if (member == null || !member.isAvailable)
            {
                return;
            }

            selectedPartyCharacterId = member.characterId;
            if (member.activeSlotIndex >= 0)
            {
                selectedPartySlotIndex = member.activeSlotIndex;
            }
            partyActionFeedback = string.Empty;
            ResetPartyDetailsScroll();
            RefreshPartyContent(false);
            if (activeView.HasPartyOverview) ShowPartyCharacterDetails();
        }

        private void RefreshPartyDetails()
        {
            PartyMemberSaveData member = party?.FindMember(selectedPartyCharacterId);
            CharacterDefinition definition = member != null
                ? party.FindDefinition(member.characterId)
                : null;
            if (member == null || !member.isAvailable || definition == null)
            {
                ClosePartyTechniqueDetails(false, false);
                ClearPartyStatItems();
                ClearPartyTechniqueItems();
                activeView.partyStatRadarGraphic.ClearStats();
                activeView.partyDetailsRoot.SetActive(false);
                activeView.partyEmptyStateText.gameObject.SetActive(true);
                SetText(activeView.partyFeedbackText, string.Empty);
                if (activeView.HasPartyOverview && partyCharacterDetailsOpen)
                { ResetPartyPresentation(); Select(GetPreferredPartySelection()); }
                return;
            }

            activeView.partyEmptyStateText.gameObject.SetActive(false);
            activeView.partyDetailsRoot.SetActive(true);
            activeView.partyPortraitImage.sprite = definition.Portrait;
            activeView.partyPortraitImage.preserveAspect = true;
            activeView.partyPortraitImage.color = definition.Portrait != null
                ? Color.white
                : DiviniumUiPalette.NaturalAccent(activeView);
            SetText(activeView.partyNameText, ResolveCharacterName(member.characterId));
            SetText(
                activeView.partyRoleText,
                ResolveCharacterRole(definition) + " | " + CombatIdentityText.Character(definition,
                    flag => progress != null && progress.HasFlag(flag)));
            activeView.partyIdentityIcons?.Present(definition,
                flag => progress != null && progress.HasFlag(flag));
            SetText(
                activeView.partyLevelText,
                Localize("party.level", "Level", "Livello") + " " + member.level);
            string activeState = member.activeSlotIndex >= 0
                ? Localize("party.active_slot", "Active slot", "Slot attivo") +
                    " " + (member.activeSlotIndex + 1)
                : Localize(
                    "party.reserve_member",
                    "Reserve member",
                    "Membro di riserva");
            SetText(
                activeView.partyActiveStateText,
                activeState + BuildConditionSuffix(member, true, 3));
            SetText(activeView.partyDescriptionText, definition.Description?.Resolve());

            int maximumHealth = party.GetMaximumHealth(member);
            SetText(activeView.partyHealthValueText, member.currentHealth + " / " + maximumHealth);
            activeView.partyHealthSlider.SetValueWithoutNotify(
                maximumHealth > 0 ? member.currentHealth / (float)maximumHealth : 0f);

            int requiredExperience = party.GetExperienceToNextLevel(member);
            if (requiredExperience <= 0)
            {
                SetText(
                    activeView.partyExperienceValueText,
                    Localize("party.maximum_level", "MAX LEVEL", "LIVELLO MAX"));
                activeView.partyExperienceSlider.SetValueWithoutNotify(1f);
            }
            else
            {
                SetText(
                    activeView.partyExperienceValueText,
                    member.experience + " / " + requiredExperience);
                activeView.partyExperienceSlider.SetValueWithoutNotify(
                    Mathf.Clamp01(member.experience / (float)requiredExperience));
            }

            RebuildPartyStats(
                party.CalculateEffectiveStats(member),
                member.level);
            RebuildPartyTechniques(definition, member);
            PopulatePartyTalismanOptions(member);
            RefreshPartyCompositionAction(member);
            SetText(activeView.partyFeedbackText, partyActionFeedback);
        }

        private string BuildConditionSuffix(
            PartyMemberSaveData member,
            bool includeLabel,
            int maximumVisibleConditions)
        {
            if (member == null)
            {
                return string.Empty;
            }

            var conditions = new List<string>();
            if (member.currentHealth <= 0)
            {
                conditions.Add(
                    Localize("party.status.ko", "KO", "KO"));
            }

            if (member.statuses != null)
            {
                for (int i = 0; i < member.statuses.Count; i++)
                {
                    PartyStatusSaveData savedStatus = member.statuses[i];
                    if (savedStatus == null ||
                        string.IsNullOrWhiteSpace(savedStatus.statusId))
                    {
                        continue;
                    }

                    StatusDefinition definition =
                        party.FindStatusDefinition(savedStatus.statusId);
                    string statusName =
                        definition?.DisplayName?.Resolve();
                    conditions.Add(
                        string.IsNullOrWhiteSpace(statusName)
                            ? HumanizeId(savedStatus.statusId)
                            : statusName);
                }
            }

            if (conditions.Count == 0)
            {
                return string.Empty;
            }

            string prefix = includeLabel
                ? Localize(
                    "party.conditions",
                    "Conditions",
                    "Condizioni") + ": "
                : string.Empty;
            int visibleCount = Mathf.Clamp(
                maximumVisibleConditions,
                1,
                conditions.Count);
            string summary = string.Join(
                ", ",
                conditions.GetRange(0, visibleCount));
            if (visibleCount < conditions.Count)
            {
                summary += ", +" +
                    (conditions.Count - visibleCount);
            }
            return " | " + prefix + summary;
        }

        private void RebuildPartyStats(CombatStatBlock stats, int level)
        {
            ClearPartyStatItems();
            string attack = Localize("party.stat.attack", "ATK", "ATT");
            string defense = Localize("party.stat.defense", "DEF", "DIF");
            string technique = Localize("party.stat.technique", "TEC", "TEC");
            string speed = Localize("party.stat.speed", "SPD", "VEL");
            string accuracy = Localize("party.stat.accuracy", "ACC", "PRE");
            string evasion = Localize("party.stat.evasion", "EVA", "SCH");

            SetPartyRadarAxisLabel(0, attack);
            SetPartyRadarAxisLabel(1, defense);
            SetPartyRadarAxisLabel(2, technique);
            SetPartyRadarAxisLabel(3, speed);
            SetPartyRadarAxisLabel(4, accuracy);
            SetPartyRadarAxisLabel(5, evasion);
            activeView.partyStatRadarGraphic.SetStats(stats, level);

            AddPartyStat(attack, stats.attack);
            AddPartyStat(defense, stats.defense);
            AddPartyStat(technique, stats.technique);
            AddPartyStat(speed, stats.speed);
            AddPartyStat(accuracy, stats.accuracy);
            AddPartyStat(evasion, stats.evasion);
        }

        private void SetPartyRadarAxisLabel(int index, string value)
        {
            if (activeView.partyStatRadarAxisLabels == null ||
                index < 0 ||
                index >= activeView.partyStatRadarAxisLabels.Length)
            {
                return;
            }
            SetText(activeView.partyStatRadarAxisLabels[index], value);
        }

        private void AddPartyStat(string label, int value)
        {
            GameMenuPartyStatItem item = Instantiate(
                activeView.partyStatTemplate,
                activeView.partyStatsContent);
            item.gameObject.name = "Party Stat - " + label;
            item.Apply(label, value);
            item.gameObject.SetActive(true);
            partyStatItems.Add(item);
        }

        private void RebuildPartyTechniques(
            CharacterDefinition definition,
            PartyMemberSaveData member)
        {
            string openTechniqueId = partyTechniqueDetailsOpen
                ? selectedPartyTechniqueId
                : string.Empty;
            ClearPartyTechniqueItems();

            bool hasTechniques = definition?.Techniques != null &&
                definition.Techniques.Count > 0;
            activeView.partyTechniquesEmptyText.gameObject.SetActive(
                !hasTechniques);
            SetText(
                activeView.partyTechniquesEmptyText,
                hasTechniques
                    ? string.Empty
                    : Localize(
                        "party.no_techniques",
                        "No techniques available.",
                        "Nessuna tecnica disponibile."));
            if (!hasTechniques)
            {
                ClosePartyTechniqueDetails(false, false);
                return;
            }

            TechniqueDefinition openTechnique = null;
            GameMenuPartyTechniqueItem openItem = null;
            bool openTechniqueUnlocked = false;
            for (int i = 0; i < definition.Techniques.Count; i++)
            {
                TechniqueDefinition technique = definition.Techniques[i];
                if (technique == null)
                {
                    continue;
                }

                bool unlocked = member.level >= technique.UnlockLevel &&
                    IsTechniqueProgressUnlocked(technique);
                GameMenuPartyTechniqueItem item = Instantiate(
                    activeView.partyTechniqueTemplate,
                    activeView.partyTechniquesContent);
                item.gameObject.name = "Party Technique - " +
                    technique.TechniqueId;
                item.Apply(
                    technique.TechniqueId,
                    ResolveTechniqueName(technique),
                    unlocked
                        ? Localize(
                            "party.technique.unlocked",
                            "UNLOCKED",
                            "SBLOCCATA")
                        : Localize(
                            "party.technique.locked",
                            "LOCKED",
                            "BLOCCATA"),
                    unlocked);
                TechniqueDefinition capturedTechnique = technique;
                bool capturedUnlocked = unlocked;
                BindButton(
                    item.Button,
                    () => HandlePartyTechniqueSelected(
                        capturedTechnique,
                        capturedUnlocked,
                        item.Button),
                    false);
                item.gameObject.SetActive(true);
                partyTechniqueItems.Add(item);

                if (string.Equals(
                    openTechniqueId,
                    technique.TechniqueId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    openTechnique = technique;
                    openItem = item;
                    openTechniqueUnlocked = unlocked;
                }
            }

            if (!string.IsNullOrWhiteSpace(openTechniqueId))
            {
                if (openTechnique != null && openTechniqueUnlocked)
                {
                    ShowPartyTechniqueDetails(openTechnique, openItem.Button);
                }
                else
                {
                    ClosePartyTechniqueDetails(false, false);
                }
            }
        }

        private void HandlePartyTechniqueSelected(
            TechniqueDefinition technique,
            bool unlocked,
            Selectable source)
        {
            if (technique == null)
            {
                return;
            }

            if (!unlocked)
            {
                partyActionFeedback = Localize(
                    "party.technique.locked_feedback",
                    "This technique is still locked.",
                    "Questa tecnica e ancora bloccata.");
                SetText(activeView.partyFeedbackText, partyActionFeedback);
                UIAudioService.Play(UISound.Error);
                return;
            }

            UIAudioService.Play(UISound.Submit);
            ShowPartyTechniqueDetails(technique, source);
        }

        private void ShowPartyTechniqueDetails(
            TechniqueDefinition technique,
            Selectable returnSelection)
        {
            if (technique == null || activeView == null)
            {
                return;
            }

            selectedPartyTechniqueId = technique.TechniqueId;
            partyTechniqueReturnSelection = returnSelection;
            partyTechniqueDetailsOpen = true;
            activeView.partyTechniqueDetailsPanel.SetActive(true);
            SetText(
                activeView.partyTechniqueDetailsTitleText,
                ResolveTechniqueName(technique));
            SetText(
                activeView.partyTechniqueDetailsStateText,
                Localize(
                    "party.technique.unlocked",
                    "UNLOCKED",
                    "SBLOCCATA"));
            SetText(
                activeView.partyTechniqueDetailsDescriptionText,
                technique.Description?.Resolve());
            SetText(
                activeView.partyTechniqueCostValueText,
                technique.EnergyCost + " " +
                Localize("party.energy_short", "EN", "EN"));
            SetText(
                activeView.partyTechniqueTargetValueText,
                LocalizeTechniqueTarget(technique.Target));
            SetText(
                activeView.partyTechniquePowerValueText,
                BuildTechniquePower(technique));
            SetText(
                activeView.partyTechniqueAccuracyValueText,
                BuildTechniqueAccuracy(technique));
            SetText(
                activeView.partyTechniqueEffectsValueText,
                BuildTechniqueEffects(technique));
            SetText(
                activeView.partyTechniquePropertiesValueText,
                BuildTechniqueProperties(technique));

            ResetPartyTechniqueDetailsScroll();
            Select(activeView.partyTechniqueDetailsCloseButton);
        }

        private void ClosePartyTechniqueDetails()
        {
            ClosePartyTechniqueDetails(true, true);
        }

        private void ClosePartyTechniqueDetails(
            bool playSound,
            bool restoreSelection)
        {
            bool wasOpen = partyTechniqueDetailsOpen;
            partyTechniqueDetailsOpen = false;
            selectedPartyTechniqueId = string.Empty;
            if (activeView?.partyTechniqueDetailsPanel != null)
            {
                activeView.partyTechniqueDetailsPanel.SetActive(false);
            }

            Selectable returnSelection = partyTechniqueReturnSelection;
            partyTechniqueReturnSelection = null;
            if (restoreSelection && returnSelection != null)
            {
                Select(returnSelection);
            }
            if (wasOpen && playSound)
            {
                UIAudioService.Play(UISound.Back);
            }
        }

        private string BuildTechniquePower(TechniqueDefinition technique)
        {
            if (technique?.Hits == null || technique.Hits.Count == 0)
            {
                return Localize(
                    "party.technique.no_direct_damage",
                    "No direct damage",
                    "Nessun danno diretto");
            }

            var values = new List<string>();
            for (int i = 0; i < technique.Hits.Count; i++)
            {
                TechniqueHitProfile hit = technique.Hits[i];
                if (hit == null)
                {
                    continue;
                }
                string scaling = hit.ScalingStat == CombatScalingStat.Technique
                    ? Localize("party.stat.technique", "TEC", "TEC")
                    : hit.ScalingStat == CombatScalingStat.Attack
                        ? Localize("party.stat.attack", "ATK", "ATT")
                        : Localize(
                            "party.technique.fixed_power",
                            "FIXED",
                            "FISSA");
                string value = hit.Coefficient.ToString("0.##") + " x " +
                    scaling + " (" + CombatIdentityText.Element(hit.Element) + ")";
                if (hit.DefenseIgnorePercent > 0f)
                {
                    value += " | " + Mathf.RoundToInt(
                        hit.DefenseIgnorePercent * 100f) + "% " +
                        Localize(
                            "party.technique.defense_ignored",
                            "DEF ignored",
                            "DIF ignorata");
                }
                values.Add(value);
            }
            return values.Count > 0
                ? string.Join(" + ", values)
                : Localize(
                    "party.technique.no_direct_damage",
                    "No direct damage",
                    "Nessun danno diretto");
        }

        private string BuildTechniqueAccuracy(TechniqueDefinition technique)
        {
            if (technique?.Hits == null || technique.Hits.Count == 0)
            {
                return Localize(
                    "party.technique.not_applicable",
                    "Not applicable",
                    "Non applicabile");
            }

            var values = new List<string>();
            for (int i = 0; i < technique.Hits.Count; i++)
            {
                TechniqueHitProfile hit = technique.Hits[i];
                if (hit == null)
                {
                    continue;
                }
                string value = hit.Infallible
                    ? Localize(
                        "party.technique.infallible",
                        "Infallible",
                        "Infallibile")
                    : hit.BaseAccuracy + "% " +
                        Localize(
                            "party.technique.base_accuracy",
                            "base",
                            "base");
                if (!values.Contains(value))
                {
                    values.Add(value);
                }
            }
            return values.Count > 0
                ? string.Join(" / ", values)
                : Localize(
                    "party.technique.not_applicable",
                    "Not applicable",
                    "Non applicabile");
        }

        private string BuildTechniqueEffects(TechniqueDefinition technique)
        {
            if (technique?.Effects == null || technique.Effects.Count == 0)
            {
                return Localize(
                    "party.technique.no_additional_effects",
                    "No additional effects",
                    "Nessun effetto aggiuntivo");
            }

            var values = new List<string>();
            for (int i = 0; i < technique.Effects.Count; i++)
            {
                TechniqueEffectProfile effect = technique.Effects[i];
                if (effect == null)
                {
                    continue;
                }
                string value = LocalizeTechniqueEffect(effect);
                if (effect.EffectKind == TechniqueEffectKind.ApplyModifier &&
                    effect.ModifierKind == CombatModifierKind.EvasionUntilNextAction)
                {
                    value += " (" + Localize("party.technique.until_next_action",
                        "until the next action", "fino alla prossima azione") + ")";
                }
                else if (effect.EffectKind == TechniqueEffectKind.ApplyModifier &&
                    effect.ModifierKind == CombatModifierKind.TechniqueCostReduction)
                {
                    value += " (" + Localize("party.technique.until_next_technique",
                        "until the next executed technique", "fino alla prossima tecnica eseguita") + ")";
                }
                else if (effect.DurationRounds > 0)
                {
                    value += " (" + effect.DurationRounds + " " +
                        Localize(
                            effect.DurationRounds == 1
                                ? "party.technique.round"
                                : "party.technique.rounds",
                            effect.DurationRounds == 1 ? "round" : "rounds",
                            "round") + ")";
                }
                if (!values.Contains(value))
                {
                    values.Add(value);
                }
            }
            return values.Count > 0
                ? string.Join(", ", values)
                : Localize(
                    "party.technique.no_additional_effects",
                    "No additional effects",
                    "Nessun effetto aggiuntivo");
        }

        private string BuildTechniqueProperties(TechniqueDefinition technique)
        {
            var values = new List<string>();
            values.Add(CombatIdentityText.Element(technique.Element));
            if (technique.OncePerBattle)
            {
                values.Add(Localize(
                    "party.technique.once_per_battle",
                    "Once per battle",
                    "Una volta per battaglia"));
            }
            if (technique.InitiativePriority != 0)
            {
                values.Add(Localize(
                    "party.technique.initiative_priority",
                    "Initiative priority",
                    "Priorit\u00e0 iniziativa") + " " +
                    (technique.InitiativePriority > 0 ? "+" : string.Empty) +
                    technique.InitiativePriority);
            }
            if (technique.AllowSelfTarget &&
                technique.Target == TechniqueTarget.SingleAlly)
            {
                values.Add(Localize(
                    "party.technique.self_target",
                    "Self-target allowed",
                    "Pu\u00f2 bersagliare chi la usa"));
            }
            return values.Count > 0
                ? string.Join(" | ", values)
                : Localize(
                    "party.technique.no_special_properties",
                    "No special properties",
                    "Nessuna proprieta speciale");
        }

        private string ResolveTechniqueName(TechniqueDefinition technique)
        {
            string localizedName = technique?.DisplayName?.Resolve();
            return !string.IsNullOrWhiteSpace(localizedName)
                ? localizedName
                : HumanizeId(technique?.TechniqueId);
        }

        private bool IsTechniqueProgressUnlocked(
            TechniqueDefinition technique)
        {
            return technique != null &&
                (string.IsNullOrWhiteSpace(
                     technique.RequiredProgressFlag) ||
                 progress?.HasFlag(
                     technique.RequiredProgressFlag) == true);
        }

        private string LocalizeTechniqueTarget(TechniqueTarget target)
        {
            switch (target)
            {
                case TechniqueTarget.Self:
                    return Localize("party.technique.target.self", "Self", "Se stesso");
                case TechniqueTarget.SingleAlly:
                    return Localize(
                        "party.technique.target.single_ally",
                        "One ally",
                        "Un alleato");
                case TechniqueTarget.AllAllies:
                    return Localize(
                        "party.technique.target.all_allies",
                        "All allies",
                        "Tutti gli alleati");
                case TechniqueTarget.SingleEnemy:
                    return Localize(
                        "party.technique.target.single_enemy",
                        "One enemy",
                        "Un nemico");
                case TechniqueTarget.AllEnemies:
                    return Localize(
                        "party.technique.target.all_enemies",
                        "All enemies",
                        "Tutti i nemici");
                case TechniqueTarget.AnyCombatant:
                    return Localize(
                        "party.technique.target.any_combatant",
                        "Any combatant",
                        "Qualsiasi combattente");
                default:
                    return Localize(
                        "party.technique.target.all_combatants",
                        "All combatants",
                        "Tutti i combattenti");
            }
        }

        private string LocalizeTechniqueEffect(TechniqueEffectProfile effect)
        {
            switch (effect.EffectKind)
            {
                case TechniqueEffectKind.Heal:
                    return Localize("party.technique.effect.heal", "Healing", "Cura");
                case TechniqueEffectKind.RestoreEnergy:
                    return Localize(
                        "party.technique.effect.energy",
                        "Energy recovery",
                        "Recupero Energia");
                case TechniqueEffectKind.ApplyModifier:
                    return LocalizeModifierKind(effect.ModifierKind);
                case TechniqueEffectKind.AnalyzeFormation:
                    return Localize(
                        "party.technique.effect.analyze_formation",
                        "Analyze formation",
                        "Analizza la formazione");
                case TechniqueEffectKind.RemoveCommonNegativeModifier:
                    return Localize(
                        "party.technique.effect.remove_modifier",
                        "Remove one negative effect",
                        "Rimuove un effetto negativo");
                case TechniqueEffectKind.Revive:
                    return Localize(
                        "party.technique.effect.revive",
                        "Revival",
                        "Rianimazione");
                case TechniqueEffectKind.ApplyStatus:
                    string statusName = effect.Status?.DisplayName?.Resolve();
                    return Localize(
                        "party.technique.effect.apply_status",
                        "Apply",
                        "Applica") + " " +
                        (!string.IsNullOrWhiteSpace(statusName)
                            ? statusName
                            : Localize(
                                "party.technique.effect.status",
                                "status",
                                "status"));
                case TechniqueEffectKind.RemoveOneCommonStatus:
                    return Localize(
                        "party.technique.effect.remove_one_status",
                        "Remove one common status",
                        "Rimuove uno status comune");
                case TechniqueEffectKind.RemoveAllCommonStatuses:
                    return Localize(
                        "party.technique.effect.remove_all_statuses",
                        "Remove all common statuses",
                        "Rimuove tutti gli status comuni");
                case TechniqueEffectKind.RemoveOneControlStatus:
                    return Localize(
                        "party.technique.effect.remove_one_control",
                        "Remove one control effect",
                        "Rimuove un effetto di controllo");
                case TechniqueEffectKind.RemoveAllControlStatuses:
                    return Localize(
                        "party.technique.effect.remove_all_controls",
                        "Remove all control effects",
                        "Rimuove tutti gli effetti di controllo");
                case TechniqueEffectKind.RemoveOnePositiveStatus:
                    return Localize(
                        "party.technique.effect.remove_positive",
                        "Remove one positive status",
                        "Rimuove uno status positivo");
                case TechniqueEffectKind.ApplyBarrier:
                    return Localize(
                        "party.technique.effect.barrier",
                        "Barrier",
                        "Barriera");
                case TechniqueEffectKind.AdjustPendingInitiative:
                    return Localize(
                        "party.technique.effect.initiative",
                        "Initiative shift",
                        "Spostamento iniziativa");
                case TechniqueEffectKind.AdjustPendingChargeInitiative:
                    return Localize(
                        "party.technique.effect.technique_initiative",
                        "Charge initiative shift",
                        "Spostamento iniziativa carica");
                default:
                    return Localize(
                        "party.technique.effect.reorder_allies",
                        "Reorder allied actions",
                        "Riordina le azioni alleate");
            }
        }

        private string LocalizeModifierKind(CombatModifierKind modifier)
        {
            switch (modifier)
            {
                case CombatModifierKind.AttackPercent:
                    return Localize(
                        "party.technique.modifier.attack",
                        "Attack modifier",
                        "Modificatore Attacco");
                case CombatModifierKind.DefensePercent:
                    return Localize(
                        "party.technique.modifier.defense",
                        "Defense modifier",
                        "Modificatore Difesa");
                case CombatModifierKind.TechniquePercent:
                    return Localize(
                        "party.technique.modifier.technique",
                        "Technique modifier",
                        "Modificatore Tecnica");
                case CombatModifierKind.SpeedPercent:
                    return Localize(
                        "party.technique.modifier.speed",
                        "Speed modifier",
                        "Modificatore Velocit\u00e0");
                case CombatModifierKind.AccuracyFlat:
                    return Localize(
                        "party.technique.modifier.accuracy",
                        "Accuracy modifier",
                        "Modificatore Precisione");
                case CombatModifierKind.EvasionFlat:
                case CombatModifierKind.EvasionUntilNextAction:
                    return Localize(
                        "party.technique.modifier.evasion",
                        "Evasion modifier",
                        "Modificatore Schivata");
                case CombatModifierKind.DamageTakenPercent:
                    return Localize(
                        "party.technique.modifier.damage_taken",
                        "Damage received modifier",
                        "Modificatore danni ricevuti");
                case CombatModifierKind.PeriodicHealPercent:
                    return Localize(
                        "party.technique.modifier.regeneration",
                        "Regeneration",
                        "Rigenerazione");
                case CombatModifierKind.Provoke:
                    return Localize(
                        "party.technique.modifier.provoke",
                        "Provoke",
                        "Provocazione");
                case CombatModifierKind.AbyssalMark:
                    return Localize(
                        "party.technique.modifier.abyssal_mark",
                        "Abyssal Mark",
                        "Marchio Abissale");
                case CombatModifierKind.NextAttackInfallible:
                    return Localize(
                        "party.technique.modifier.infallible",
                        "Infallible next attack",
                        "Prossimo attacco infallibile");
                case CombatModifierKind.TechniqueCostReduction:
                    return Localize(
                        "party.technique.modifier.cost",
                        "Technique cost reduction",
                        "Riduzione costo tecniche");
                default:
                    return Localize(
                        "party.technique.modifier.initiative",
                        "Initiative modifier",
                        "Modificatore iniziativa");
            }
        }

        private void PopulatePartyTalismanOptions(PartyMemberSaveData member)
        {
            var options = new List<TalismanOption>
            {
                new TalismanOption(
                    string.Empty,
                    Localize("party.talisman.none", "No Talisman", "Nessun Talismano"))
            };
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                InventoryItemSaveData savedItem = inventory.Items[i];
                TalismanDefinition talisman = savedItem != null && savedItem.quantity > 0
                    ? inventory.FindDefinition(savedItem.itemId) as TalismanDefinition
                    : null;
                if (talisman == null || !seenIds.Add(talisman.ItemId))
                {
                    continue;
                }

                string ownerId = FindEquippedCharacterId(talisman.ItemId);
                if (!string.IsNullOrEmpty(ownerId) &&
                    !string.Equals(
                        ownerId,
                        member.characterId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                options.Add(new TalismanOption(
                    talisman.ItemId,
                    ResolveItemName(talisman)));
            }
            options.Sort(1, options.Count - 1, TalismanOptionComparer.Instance);

            partyTalismanIds.Clear();
            var labels = new List<string>();
            int selectedIndex = 0;
            for (int i = 0; i < options.Count; i++)
            {
                partyTalismanIds.Add(options[i].ItemId);
                labels.Add(options[i].Label);
                if (string.Equals(
                    options[i].ItemId,
                    member.equippedTalismanId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = i;
                }
            }

            suppressPartyTalismanEvents = true;
            SetDropdownOptions(activeView.partyTalismanDropdown, labels, selectedIndex);
            suppressPartyTalismanEvents = false;
            activeView.partyTalismanDropdown.interactable = labels.Count > 1;

            TalismanDefinition equipped = inventory.FindDefinition(
                member.equippedTalismanId) as TalismanDefinition;
            SetText(
                activeView.partyTalismanEffectText,
                equipped != null
                    ? ResolveItemName(equipped) + "\n" + BuildItemEffectSummary(equipped)
                    : Localize(
                        "party.talisman.empty_help",
                        "No passive Talisman effect is active.",
                        "Nessun effetto passivo del Talismano e attivo."));
        }

        private void HandlePartyTalismanChanged(int value)
        {
            if (suppressPartyTalismanEvents ||
                value < 0 ||
                value >= partyTalismanIds.Count)
            {
                return;
            }

            string talismanId = partyTalismanIds[value];
            bool equipped = party.TryEquipTalisman(
                selectedPartyCharacterId,
                talismanId,
                inventory);
            partyActionFeedback = equipped
                ? string.IsNullOrEmpty(talismanId)
                    ? Localize(
                        "party.talisman.removed",
                        "Talisman removed.",
                        "Talismano rimosso.")
                    : Localize(
                        "party.talisman.equipped",
                        "Talisman equipped.",
                        "Talismano equipaggiato.")
                : Localize(
                    "party.talisman.unavailable",
                    "That Talisman is not available.",
                    "Quel Talismano non \u00e8 disponibile.");
            RefreshPartyContent(false);
            Select(activeView.partyTalismanDropdown);
        }

        private void RefreshPartyCompositionAction(PartyMemberSaveData member)
        {
            if (activeView.HasPartyOverview)
            {
                bool active = member.activeSlotIndex >= 0;
                int reserves = party.Members.Count(candidate => candidate != null && candidate.isAvailable && candidate.activeSlotIndex < 0);
                activeView.partyCompositionButton.interactable = !active || party.ActiveCharacterIds.Count > 1 && reserves < 4;
                SetText(activeView.partyCompositionButtonLabel, active
                    ? reserves >= 4 ? Localize("party.reserves_full", "Reserves full", "Riserve complete")
                        : Localize("party.send_to_reserve", "Move to reserves", "Metti in riserva")
                    : party.ActiveCharacterIds.Count < party.MaximumActiveMembers
                        ? Localize("party.action.add", "Add to party", "Aggiungi al party")
                        : Localize("party.swap_member", "Swap member", "Scambia membro"));
                activeView.partyMoveButton.gameObject.SetActive(active && party.ActiveCharacterIds.Count > 1);
                return;
            }
            if (member.activeSlotIndex >= 0)
            {
                activeView.partyCompositionButton.interactable = false;
                SetText(
                    activeView.partyCompositionButtonLabel,
                    Localize("party.action.active", "Active member", "Membro attivo"));
                return;
            }

            if (party.ActiveCharacterIds.Count < party.MaximumActiveMembers)
            {
                activeView.partyCompositionButton.interactable = true;
                SetText(
                    activeView.partyCompositionButtonLabel,
                    Localize("party.action.add", "Add to party", "Aggiungi al party"));
                return;
            }

            bool hasTargetSlot =
                selectedPartySlotIndex >= 0 &&
                selectedPartySlotIndex < party.MaximumActiveMembers;
            activeView.partyCompositionButton.interactable = hasTargetSlot;
            SetText(
                activeView.partyCompositionButtonLabel,
                hasTargetSlot
                    ? Localize("party.action.replace", "Replace slot", "Sostituisci slot") +
                        " " + (selectedPartySlotIndex + 1)
                    : Localize(
                        "party.action.select_slot",
                        "Select an active slot",
                        "Seleziona uno slot attivo"));
        }

        private void ApplyPartyCompositionAction()
        {
            PartyMemberSaveData member = party?.FindMember(selectedPartyCharacterId);
            if (activeView.HasPartyOverview)
            {
                if (member == null || !member.isAvailable || IsTransitioning) return;
                if (member.activeSlotIndex < 0 && party.ActiveCharacterIds.Count >= party.MaximumActiveMembers)
                { BeginPartyReplacement(); return; }
                bool changed = member.activeSlotIndex >= 0
                    ? party.ActiveCharacterIds.Count > 1 && party.Members.Count(candidate => candidate != null && candidate.isAvailable && candidate.activeSlotIndex < 0) < 4 &&
                        party.SetActiveParty(party.ActiveCharacterIds.Where(id => !string.Equals(id, member.characterId, StringComparison.OrdinalIgnoreCase)).ToArray())
                    : party.TryAddToActiveParty(member.characterId);
                partyActionFeedback = changed ? string.Empty : Localize("party.action.failed", "The active party could not be changed.", "Non \u00e8 stato possibile modificare il party attivo.");
                RefreshPartyContent(false); Select(activeView.partyDetailsBackButton); return;
            }
            if (member == null || !member.isAvailable || member.activeSlotIndex >= 0)
            {
                return;
            }

            bool added = party.ActiveCharacterIds.Count < party.MaximumActiveMembers
                ? party.TryAddToActiveParty(member.characterId)
                : party.TryAssignActiveSlot(member.characterId, selectedPartySlotIndex);
            partyActionFeedback = added
                ? ResolveCharacterName(member.characterId) + " " +
                    Localize(
                        "party.action.assigned_feedback",
                        "assigned to the active party.",
                        "assegnato al party attivo.")
                : Localize(
                    "party.action.failed",
                    "The active party could not be changed.",
                    "Non \u00e8 stato possibile modificare il party attivo.");
            PartyMemberSaveData updatedMember = party.FindMember(member.characterId);
            if (updatedMember != null)
            {
                selectedPartySlotIndex = updatedMember.activeSlotIndex;
            }
            RefreshPartyContent(false);
            Select(GetPreferredPartySelection());
        }

        private int ComparePartyMembers(PartyMemberSaveData left, PartyMemberSaveData right)
        {
            bool leftActive = left.activeSlotIndex >= 0;
            bool rightActive = right.activeSlotIndex >= 0;
            if (leftActive && rightActive)
            {
                return left.activeSlotIndex.CompareTo(right.activeSlotIndex);
            }
            if (leftActive != rightActive)
            {
                return leftActive ? -1 : 1;
            }
            return string.Compare(
                ResolveCharacterName(left.characterId),
                ResolveCharacterName(right.characterId),
                StringComparison.CurrentCultureIgnoreCase);
        }

        private Selectable GetPreferredPartySelection()
        {
            if (activeView.HasPartyOverview)
            {
                for (int i = 0; i < party.ActiveCharacterIds.Count && i < partySlotItems.Count; i++)
                    if (string.Equals(party.ActiveCharacterIds[i], selectedPartyCharacterId, StringComparison.OrdinalIgnoreCase)) return partySlotItems[i].Button;
                int reserveIndex = partyReserveIds.FindIndex(id => string.Equals(id, selectedPartyCharacterId, StringComparison.OrdinalIgnoreCase));
                if (reserveIndex >= 0 && reserveIndex < partyReserveItems.Count && partyReserveItems[reserveIndex].Button.interactable) return partyReserveItems[reserveIndex].Button;
                return partySlotItems.FirstOrDefault(item => item.Button.interactable)?.Button ?? activeView.partyOverviewBackButton;
            }
            if (selectedPartySlotIndex >= 0 &&
                selectedPartySlotIndex < partySlotItems.Count &&
                partySlotItems[selectedPartySlotIndex] != null)
            {
                return partySlotItems[selectedPartySlotIndex].Button;
            }
            for (int i = 0; i < partyRosterItems.Count; i++)
            {
                PartyRosterBinding binding = partyRosterItems[i];
                if (binding.Item != null &&
                    string.Equals(
                        binding.CharacterId,
                        selectedPartyCharacterId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return binding.Item.Button;
                }
            }
            return activeView.partyTalismanDropdown;
        }

        private void ClearPartySlotItems()
        {
            for (int i = 0; i < partySlotItems.Count; i++)
            {
                if (partySlotItems[i] != null)
                {
                    partySlotItems[i].gameObject.SetActive(false);
                    Destroy(partySlotItems[i].gameObject);
                }
            }
            partySlotItems.Clear();
        }

        private void ClearPartyRosterItems()
        {
            for (int i = 0; i < partyRosterItems.Count; i++)
            {
                GameMenuPartyRosterItem item = partyRosterItems[i].Item;
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    Destroy(item.gameObject);
                }
            }
            partyRosterItems.Clear();
        }

        private void ClearPartyStatItems()
        {
            for (int i = 0; i < partyStatItems.Count; i++)
            {
                if (partyStatItems[i] != null)
                {
                    partyStatItems[i].gameObject.SetActive(false);
                    Destroy(partyStatItems[i].gameObject);
                }
            }
            partyStatItems.Clear();
        }

        private void ClearPartyTechniqueItems()
        {
            for (int i = 0; i < partyTechniqueItems.Count; i++)
            {
                if (partyTechniqueItems[i] != null)
                {
                    partyTechniqueItems[i].gameObject.SetActive(false);
                    Destroy(partyTechniqueItems[i].gameObject);
                }
            }
            partyTechniqueItems.Clear();
        }

        private static bool ContainsPartyMember(
            IReadOnlyList<PartyMemberSaveData> members,
            string characterId)
        {
            for (int i = 0; i < members.Count; i++)
            {
                if (string.Equals(
                    members[i].characterId,
                    characterId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private string ResolveCharacterRole(CharacterDefinition definition)
        {
            switch (definition != null ? definition.Role : CharacterRole.Attacker)
            {
                case CharacterRole.Support:
                    return Localize("party.role.support", "Support", "Supporto");
                case CharacterRole.Tank:
                    return Localize("party.role.tank", "Tank", "Tank");
                case CharacterRole.Healer:
                    return Localize("party.role.healer", "Healer", "Guaritore");
                default:
                    return Localize(
                        "party.role.attacker",
                        "Attacker",
                        "Attaccante");
            }
        }

        private void HandlePartyDetailsScrollInput()
        {
            if (activeView?.partyPanel == null ||
                !activeView.partyPanel.gameObject.activeSelf ||
                activeView.partyDetailsScrollRect == null)
            {
                return;
            }

            float delta = 0f;
            if (Gamepad.current != null)
            {
                float stick = Gamepad.current.rightStick.ReadValue().y;
                if (Mathf.Abs(stick) >= 0.2f)
                {
                    delta += stick * Time.unscaledDeltaTime * 0.9f;
                }
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.wasPressedThisFrame)
                {
                    delta += 0.25f;
                }
                if (Keyboard.current.pageDownKey.wasPressedThisFrame)
                {
                    delta -= 0.25f;
                }
            }

            if (!Mathf.Approximately(delta, 0f))
            {
                activeView.partyDetailsScrollRect.verticalNormalizedPosition = Mathf.Clamp01(
                    activeView.partyDetailsScrollRect.verticalNormalizedPosition + delta);
            }
        }

        private void ResetPartyDetailsScroll()
        {
            if (activeView?.partyDetailsScrollRect == null)
            {
                return;
            }
            activeView.partyDetailsScrollRect.StopMovement();
            activeView.partyDetailsScrollRect.verticalNormalizedPosition = 1f;
        }

        private void HandlePartyTechniqueDetailsScrollInput()
        {
            ScrollRect scrollRect =
                activeView?.partyTechniqueDetailsScrollRect;
            if (!partyTechniqueDetailsOpen || scrollRect == null)
            {
                return;
            }

            float delta = 0f;
            if (Gamepad.current != null)
            {
                float stick = Gamepad.current.rightStick.ReadValue().y;
                if (Mathf.Abs(stick) >= 0.2f)
                {
                    delta += stick * Time.unscaledDeltaTime * 0.9f;
                }
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.wasPressedThisFrame)
                {
                    delta += 0.25f;
                }
                if (Keyboard.current.pageDownKey.wasPressedThisFrame)
                {
                    delta -= 0.25f;
                }
            }

            if (!Mathf.Approximately(delta, 0f))
            {
                scrollRect.verticalNormalizedPosition = Mathf.Clamp01(
                    scrollRect.verticalNormalizedPosition + delta);
            }
        }

        private void ResetPartyTechniqueDetailsScroll()
        {
            ScrollRect scrollRect =
                activeView?.partyTechniqueDetailsScrollRect;
            if (scrollRect == null)
            {
                return;
            }
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        private void SortQuests(List<QuestSaveData> quests)
        {
            quests.Sort((left, right) =>
            {
                QuestDefinition leftDefinition = questLog.FindDefinition(left.questId);
                QuestDefinition rightDefinition = questLog.FindDefinition(right.questId);
                int leftCategory = leftDefinition != null ? (int)leftDefinition.Category : int.MaxValue;
                int rightCategory = rightDefinition != null ? (int)rightDefinition.Category : int.MaxValue;
                int categoryComparison = leftCategory.CompareTo(rightCategory);
                if (categoryComparison != 0)
                {
                    return categoryComparison;
                }

                string leftName = leftDefinition?.DisplayName?.Resolve() ?? left.questId;
                string rightName = rightDefinition?.DisplayName?.Resolve() ?? right.questId;
                return string.Compare(leftName, rightName, StringComparison.CurrentCultureIgnoreCase);
            });
        }

        private Selectable GetPreferredMissionSelection()
        {
            for (int i = 0; i < questListItems.Count; i++)
            {
                GameMenuQuestListItem item = questListItems[i].Item;
                if (item != null &&
                    item.gameObject.activeInHierarchy &&
                    string.Equals(
                        questListItems[i].Quest.questId,
                        selectedQuestId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return item.Button;
                }
            }
            return activeView.trackedQuestSection.headerButton;
        }

        private string LocalizeQuestCategory(QuestCategory category)
        {
            return category == QuestCategory.Main
                ? Localize("missions.category.main", "Main mission", "Missione principale")
                : Localize("missions.category.secondary", "Secondary mission", "Missione secondaria");
        }

        private string LocalizeQuestState(QuestSaveData quest)
        {
            if (quest.state == QuestSaveState.Active &&
                string.Equals(
                    questLog.TrackedQuestId,
                    quest.questId,
                    StringComparison.OrdinalIgnoreCase))
            {
                return Localize("missions.state.tracked", "Tracked", "Seguita");
            }

            switch (quest.state)
            {
                case QuestSaveState.Completed:
                    return Localize("missions.state.completed", "Completed", "Completata");
                case QuestSaveState.Failed:
                    return Localize("missions.state.failed", "Failed", "Fallita");
                default:
                    return Localize("missions.state.active", "Active", "Attiva");
            }
        }

        private static QuestObjectiveSaveData FindObjectiveState(
            QuestSaveData quest,
            string objectiveId)
        {
            if (quest?.objectives == null)
            {
                return null;
            }
            for (int i = 0; i < quest.objectives.Count; i++)
            {
                QuestObjectiveSaveData objective = quest.objectives[i];
                if (objective != null &&
                    string.Equals(
                        objective.objectiveId,
                        objectiveId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return objective;
                }
            }
            return null;
        }

        private static bool ContainsQuest(
            string questId,
            params List<QuestSaveData>[] questLists)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                return false;
            }
            for (int listIndex = 0; listIndex < questLists.Length; listIndex++)
            {
                List<QuestSaveData> quests = questLists[listIndex];
                for (int i = 0; i < quests.Count; i++)
                {
                    if (string.Equals(
                        quests[i].questId,
                        questId,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string FirstQuestId(IReadOnlyList<QuestSaveData> quests)
        {
            return quests.Count > 0 ? quests[0].questId : null;
        }

        private static string HumanizeId(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace('_', ' ').Trim();
        }

        private void HandleMapZoomChanged(float value)
        {
            if (worldMapMode) activeView.worldMapView.SetZoom(value);
            else mapSystem?.SetFullMapZoom(value);
            RefreshZoomText(value);
        }

        private void HandleFastTravelRequested()
        {
            if (fastTravel == null ||
                !worldMapMode || selectedWorldLocation == null ||
                !fastTravel.TryFastTravel(selectedWorldLocation))
            {
                UIAudioService.Play(UISound.Error);
                RefreshFastTravelControls();
                return;
            }

            UIAudioService.Play(UISound.Submit);
            CloseGameMenu(false);
        }

        private void RefreshZoomText(float value)
        {
            SetText(activeView.mapZoomValueText, Mathf.RoundToInt(Mathf.Lerp(100f, 200f, value)) + "%");
        }

        private void RefreshInventoryDropdownOptions()
        {
            if (activeView == null || !activeView.HasInventoryReferences())
            {
                return;
            }

            SetDropdownOptions(
                activeView.inventoryCategoryDropdown,
                new[]
                {
                    Localize("inventory.filter.all", "All categories", "Tutte le categorie"),
                    Localize("inventory.filter.consumables", "Consumables", "Consumabili"),
                    Localize("inventory.filter.talismans", "Talismans", "Talismani"),
                    Localize("inventory.filter.key_items", "Key items", "Oggetti chiave")
                },
                (int)inventoryCategoryFilter);
            SetDropdownOptions(
                activeView.inventoryUsageDropdown,
                new[]
                {
                    Localize("inventory.filter.all_uses", "All uses", "Tutti gli usi"),
                    Localize("inventory.filter.exploration", "Exploration use", "Uso in esplorazione"),
                    Localize("inventory.filter.combat", "Combat use", "Uso in combattimento")
                },
                (int)inventoryUsageFilter);
            SetDropdownOptions(
                activeView.inventorySortDropdown,
                new[]
                {
                    Localize("inventory.sort.name", "Sort: name", "Ordina: nome"),
                    Localize("inventory.sort.category", "Sort: category", "Ordina: categoria"),
                    Localize("inventory.sort.quantity", "Sort: quantity", "Ordina: quantit\u00e0")
                },
                (int)inventorySortMode);
        }

        private void RefreshLocalizedText()
        {
            if (activeView == null)
            {
                return;
            }

            SetText(activeView.titleText, string.Empty);
            foreach (var label in activeView.GetComponentsInChildren<MainMenuLocalizedText>(true))
            {
                var text = new LocalizedGameText();
                text.Configure(label.EntryKey, label.English, label.Italian, label.TableName);
                SetText(label.TargetText, text.Resolve());
            }
            SetText(activeView.localMapLabel, Localize("map.zone", "Zone", "Zona"));
            SetText(activeView.worldMapLabel, Localize("map.world", "World", "Mondo"));
            SetText(activeView.mapDestinationsLabel, Localize("map.destinations", "Destinations", "Destinazioni"));
            SetText(activeView.mapTabLabel, Localize("tab.map", "Map", "Mappa"));
            SetText(activeView.missionsTabLabel, Localize("tab.missions", "Missions", "Missioni"));
            SetText(activeView.inventoryTabLabel, Localize("tab.inventory", "Inventory", "Inventario"));
            SetText(activeView.partyTabLabel, Localize("tab.party", "Party", "Party"));
            SetText(
                activeView.knownLocationsTitleText,
                Localize("map.known_locations", "Known locations", "Luoghi conosciuti"));
            SetText(activeView.mapZoomLabel, Localize("map.zoom", "Zoom", "Zoom"));
            SetText(
                activeView.mapFastTravelButtonLabel,
                Localize(
                    "map.fast_travel.travel",
                    "Travel",
                    "Viaggia"));
            if (activeView.HasMissionReferences())
            {
                SetText(
                    activeView.trackedQuestSection.titleText,
                    Localize("missions.section.tracked", "Tracked mission", "Missione seguita"));
                SetText(
                    activeView.assignedQuestSection.titleText,
                    Localize("missions.section.assigned", "Assigned missions", "Missioni assegnate"));
                SetText(
                    activeView.completedQuestSection.titleText,
                    Localize("missions.section.completed", "Completed missions", "Missioni completate"));
                SetText(
                    activeView.questEmptyStateText,
                    Localize(
                        "missions.empty_selection",
                        "No mission selected",
                        "Nessuna missione selezionata"));
                SetText(
                    activeView.questProgressLabelText,
                    Localize("missions.progress", "Progress", "Progresso"));
                SetText(
                    activeView.questObjectivesTitleText,
                    Localize("missions.objectives", "Objectives", "Obiettivi"));
                SetText(
                    activeView.questRewardsTitleText,
                    Localize("missions.rewards", "Rewards", "Ricompense"));
                ApplyQuestSectionStates();
            }
            if (activeView.HasInventoryReferences())
            {
                SetText(
                    activeView.inventoryBronzeLabelText,
                    Localize("inventory.bronze", "Bronze", "Bronzo"));
                SetText(
                    activeView.inventoryEmptyStateText,
                    Localize(
                        "inventory.empty_selection",
                        "No item selected",
                        "Nessun oggetto selezionato"));
                SetText(
                    activeView.inventoryQuantityLabelText,
                    Localize("inventory.quantity", "Quantity", "Quantit\u00e0"));
                SetText(
                    activeView.inventoryUsageLabelText,
                    Localize("inventory.usage", "Availability", "Disponibilit\u00e0"));
                SetText(
                    activeView.inventoryEffectLabelText,
                    Localize("inventory.effect", "Effect", "Effetto"));
                SetText(
                    activeView.inventoryPriceLabelText,
                    Localize("inventory.price", "Reference price", "Prezzo indicativo"));
                SetText(
                    activeView.inventoryTargetLabelText,
                    Localize("inventory.target", "Target", "Bersaglio"));
                SetText(
                    activeView.inventoryUseButtonLabel,
                    Localize("inventory.use", "Use", "Usa"));
                RefreshInventoryDropdownOptions();
            }
            if (activeView.HasPartyReferences())
            {
                SetText(activeView.partyReserveTitleText, Localize("party.reserves", "Reserves", "Riserve"));
                if (activeView.partyMoveButton != null)
                    SetText(activeView.partyMoveButton.GetComponentInChildren<Text>(true), Localize("party.reorder", "Change position", "Cambia posizione"));
                SetText(
                    activeView.partyActiveTitleText,
                    Localize("party.active_party", "Active party", "Party attivo"));
                SetText(
                    activeView.partyRosterTitleText,
                    Localize("party.roster", "Available roster", "Roster disponibile"));
                SetText(
                    activeView.partyEmptyStateText,
                    Localize(
                        "party.empty_selection",
                        "No party member selected",
                        "Nessun membro del party selezionato"));
                SetText(
                    activeView.partyHealthLabelText,
                    Localize("party.health", "Health", "Salute"));
                SetText(
                    activeView.partyExperienceLabelText,
                    Localize("party.experience", "Experience", "Esperienza"));
                SetText(
                    activeView.partyStatsTitleText,
                    Localize("party.stats", "Combat statistics", "Statistiche di combattimento"));
                SetText(
                    activeView.partyTechniquesTitleText,
                    Localize("party.techniques", "Techniques", "Tecniche"));
                SetText(
                    activeView.partyTechniqueCostLabelText,
                    Localize("party.technique.cost", "Energy cost", "Costo Energia"));
                SetText(
                    activeView.partyTechniqueTargetLabelText,
                    Localize("party.technique.target", "Target", "Bersaglio"));
                SetText(
                    activeView.partyTechniquePowerLabelText,
                    Localize("party.technique.power", "Power", "Potenza"));
                SetText(
                    activeView.partyTechniqueAccuracyLabelText,
                    Localize("party.technique.accuracy", "Accuracy", "Precisione"));
                SetText(
                    activeView.partyTechniqueEffectsLabelText,
                    Localize("party.technique.effects", "Effects", "Effetti"));
                SetText(
                    activeView.partyTechniquePropertiesLabelText,
                    Localize("party.technique.properties", "Properties", "Proprieta"));
                SetText(
                    activeView.partyTalismanLabelText,
                    Localize("party.talisman", "Talisman", "Talismano"));
            }
            if (isOpen)
            {
                if (activeView.missionsPanel != null &&
                    activeView.missionsPanel.gameObject.activeSelf)
                {
                    RefreshMissionContent(false);
                }
                else if (activeView.inventoryPanel != null &&
                         activeView.inventoryPanel.gameObject.activeSelf)
                {
                    RefreshInventoryContent(false);
                }
                else if (activeView.partyPanel != null &&
                         activeView.partyPanel.gameObject.activeSelf)
                {
                    RefreshPartyContent(false);
                }
                else
                {
                    RefreshMapContent(false);
                }
            }
        }

        private string LocalizeCategory(MapMarkerCategory category)
        {
            switch (category)
            {
                case MapMarkerCategory.Service:
                    return Localize("marker.category.service", "Service", "Servizio");
                case MapMarkerCategory.Quest:
                    return Localize("marker.category.quest", "Mission", "Missione");
                case MapMarkerCategory.FastTravel:
                    return Localize("marker.category.fast_travel", "Fast travel", "Viaggio rapido");
                default:
                    return Localize("marker.category.landmark", "Landmark", "Luogo d'interesse");
            }
        }

        private string LocalizeFastTravelAvailability(
            FastTravelAvailability availability)
        {
            switch (availability)
            {
                case FastTravelAvailability.Locked:
                case FastTravelAvailability.StoryBlocked:
                    return Localize("map.story_blocked", "Travel is not permitted at this point in the story.", "La storia non consente di viaggiare in questo momento.");
                case FastTravelAvailability.ArrivalUnavailable:
                    return Localize("map.destination_unavailable", "The destination area is not available yet.", "La zona di arrivo non \u00e8 ancora disponibile.");
                case FastTravelAvailability.Available:
                    return Localize(
                        "map.fast_travel.available",
                        "Fast travel is available.",
                        "Il viaggio rapido \u00e8 disponibile.");
                case FastTravelAvailability.NotVisited:
                    return Localize(
                        "map.fast_travel.not_visited",
                        "Reach this destination on foot first.",
                        "Raggiungi prima questa destinazione a piedi.");
                case FastTravelAvailability.CurrentDestination:
                    return Localize(
                        "map.fast_travel.current",
                        "You are already at this destination.",
                        "Sei gi\u00e0 in questa destinazione.");
                default:
                    return Localize(
                        "map.fast_travel.unavailable",
                        "Fast travel is currently unavailable.",
                        "Il viaggio rapido non \u00e8 disponibile.");
            }
        }

        private string ResolveAreaName(MapAreaDefinition area)
        {
            string localizedName = area?.DisplayName?.Resolve();
            return !string.IsNullOrWhiteSpace(localizedName)
                ? localizedName
                : area?.AreaId?.Replace('_', ' ').ToUpperInvariant() ?? string.Empty;
        }

        private string Localize(string entryKey, string englishFallback, string italianFallback)
        {
            try
            {
                string localized = LocalizationSettings.StringDatabase.GetLocalizedString(
                    LocalizationTable,
                    entryKey,
                    LocalizationSettings.SelectedLocale);
                if (!string.IsNullOrWhiteSpace(localized) &&
                    !localized.StartsWith("No translation found for", StringComparison.Ordinal))
                {
                    return localized;
                }
            }
            catch (Exception)
            {
                // The saved-language fallback is available while Localization initializes.
            }

            string localeCode = LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : PlayerPrefs.GetString("divinium.language", "en");
            return localeCode.StartsWith("it", StringComparison.OrdinalIgnoreCase)
                ? italianFallback
                : englishFallback;
        }

        private void HandleLocaleChanged(Locale locale)
        {
            RefreshLocalizedText();
        }

        private void HandleExplorationChanged()
        {
            if (isOpen &&
                activeView?.mapPanel != null &&
                activeView.mapPanel.gameObject.activeSelf)
            {
                RefreshMapContent(false);
            }
        }

        private void HandleFastTravelDestinationsChanged()
        {
            if (isOpen &&
                activeView?.mapPanel != null &&
                activeView.mapPanel.gameObject.activeSelf)
            {
                if (worldMapMode) RefreshWorldMapContent();
                else RefreshFastTravelControls();
            }
        }

        private void HandleQuestLogChanged()
        {
            if (isOpen &&
                activeView?.missionsPanel != null &&
                activeView.missionsPanel.gameObject.activeSelf)
            {
                RefreshMissionContent(false);
            }
        }

        private void HandleInventoryChanged()
        {
            if (!isOpen || activeView == null)
            {
                return;
            }
            if (activeView.inventoryPanel != null &&
                activeView.inventoryPanel.gameObject.activeSelf)
            {
                RefreshInventoryContent(false);
            }
            else if (activeView.partyPanel != null &&
                     activeView.partyPanel.gameObject.activeSelf)
            {
                RefreshPartyContent(false);
            }
        }

        private void HandlePartyChanged()
        {
            if (!isOpen || activeView == null)
            {
                return;
            }
            if (activeView.inventoryPanel != null &&
                activeView.inventoryPanel.gameObject.activeSelf)
            {
                RefreshInventoryContent(false);
            }
            else if (activeView.partyPanel != null &&
                     activeView.partyPanel.gameObject.activeSelf)
            {
                RefreshPartyContent(false);
            }
        }

        private void SetRootVisible(bool visible)
        {
            if (activeView?.rootGroup == null)
            {
                return;
            }

            if (rootTransitions != null) rootTransitions.SetVisible(activeView.rootGroup, visible);
            else PanelTransitionCoordinator.SetVisibleImmediate(activeView.rootGroup, visible);
        }

        private void SetPanelVisible(CanvasGroup panel, bool visible)
        {
            if (panel == null)
            {
                return;
            }

            if (panelTransitions != null && !preparingRoot)
            {
                panelTransitions.SetVisible(panel, visible);
                return;
            }

            PanelTransitionCoordinator.SetVisibleImmediate(panel, visible);
        }

        private void SetTabSelected(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = selected
                ? DiviniumUiPalette.Slate(button)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(button),
                    0.96f);
            button.colors = colors;
            if (selected && activeView != null && (button == activeView.mapTabButton || button == activeView.missionsTabButton ||
                button == activeView.inventoryTabButton || button == activeView.partyTabButton)) activeView.SelectTabUnderline(button);
        }

        private static void SetTabAvailability(Button button, Text label, bool available)
        {
            if (button != null)
            {
                button.interactable = available;
            }
            if (label != null)
            {
                label.color = available
                    ? DiviniumUiPalette.PrimaryText(label)
                    : DiviniumUiPalette.WithAlpha(
                        DiviniumUiPalette.InactiveText(label),
                        0.55f);
            }
        }

        private static void SetText(Text text, string value)
        {
            if (text != null)
            {
                text.text = value ?? string.Empty;
            }
        }

        private static void SetDropdownOptions(
            Dropdown dropdown,
            IReadOnlyList<string> labels,
            int selectedIndex)
        {
            if (dropdown == null)
            {
                return;
            }

            var options = new List<Dropdown.OptionData>();
            for (int i = 0; i < labels.Count; i++)
            {
                options.Add(new Dropdown.OptionData(labels[i]));
            }
            dropdown.ClearOptions();
            dropdown.AddOptions(options);
            dropdown.SetValueWithoutNotify(Mathf.Clamp(selectedIndex, 0, options.Count - 1));
            dropdown.RefreshShownValue();
        }

        private void Select(Selectable selectable)
        {
            selectionRequestVersion++;
            if (selectable == null)
            {
                return;
            }

            if (CanSelect(selectable))
            {
                EventSystem.current.SetSelectedGameObject(
                    selectable.gameObject);
                return;
            }

            StartCoroutine(SelectWhenReady(
                selectable,
                selectionRequestVersion));
        }

        private IEnumerator SelectWhenReady(
            Selectable selectable,
            int requestVersion)
        {
            while (requestVersion == selectionRequestVersion &&
                selectable != null)
            {
                if (CanSelect(selectable))
                {
                    EventSystem.current.SetSelectedGameObject(
                        selectable.gameObject);
                    yield break;
                }

                yield return null;
            }
        }

        private static bool CanSelect(Selectable selectable)
        {
            return selectable != null &&
                EventSystem.current != null &&
                selectable.gameObject.activeInHierarchy &&
                selectable.IsInteractable();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                InputSystemUIInputModule existingModule =
                    EventSystem.current.GetComponent<InputSystemUIInputModule>();
                existingModule?.AssignDefaultActions();
                return;
            }

            var eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private enum InventoryCategoryFilter
        {
            All,
            Consumable,
            Talisman,
            KeyItem
        }

        private enum InventoryUsageFilter
        {
            All,
            Exploration,
            Combat
        }

        private enum InventorySortMode
        {
            Name,
            Category,
            Quantity
        }

        private sealed class InventoryEntry
        {
            public InventoryEntry(InventoryItemSaveData savedItem, ItemDefinition definition)
            {
                SavedItem = savedItem;
                Definition = definition;
            }

            public InventoryItemSaveData SavedItem { get; }
            public ItemDefinition Definition { get; }
        }

        private sealed class InventoryItemBinding
        {
            public InventoryItemBinding(GameMenuInventoryListItem item, InventoryEntry entry)
            {
                Item = item;
                Entry = entry;
            }

            public GameMenuInventoryListItem Item { get; }
            public InventoryEntry Entry { get; }
        }

        private sealed class PartyRosterBinding
        {
            public PartyRosterBinding(GameMenuPartyRosterItem item, string characterId)
            {
                Item = item;
                CharacterId = characterId;
            }

            public GameMenuPartyRosterItem Item { get; }
            public string CharacterId { get; }
        }

        private readonly struct TalismanOption
        {
            public TalismanOption(
                string itemId,
                string label)
            {
                ItemId = itemId;
                Label = label;
            }

            public string ItemId { get; }
            public string Label { get; }
        }

        private sealed class TalismanOptionComparer : IComparer<TalismanOption>
        {
            public static readonly TalismanOptionComparer Instance =
                new TalismanOptionComparer();

            public int Compare(TalismanOption left, TalismanOption right)
            {
                return string.Compare(
                    left.Label,
                    right.Label,
                    StringComparison.CurrentCultureIgnoreCase);
            }
        }

        private sealed class QuestItemBinding
        {
            public QuestItemBinding(GameMenuQuestListItem item, QuestSaveData quest)
            {
                Item = item;
                Quest = quest;
            }

            public GameMenuQuestListItem Item { get; }
            public QuestSaveData Quest { get; }
        }
    }
}
