using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Mapping;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [Serializable]
    public sealed class GameMenuQuestSectionView
    {
        public RectTransform root;
        public LayoutElement layoutElement;
        public Button headerButton;
        public Text titleText;
        public Text countText;
        public Text chevronText;
        public GameObject scrollRoot;
        public ScrollRect scrollRect;
        public RectTransform listContent;
        public GameMenuQuestListItem itemTemplate;
        [Min(56f)] public float expandedHeight = 180f;

        public bool HasCoreReferences =>
            root != null &&
            layoutElement != null &&
            headerButton != null &&
            titleText != null &&
            countText != null &&
            chevronText != null &&
            scrollRoot != null &&
            scrollRect != null &&
            listContent != null &&
            itemTemplate != null &&
            itemTemplate.HasCoreReferences;

        public void SetExpanded(bool expanded)
        {
            float contentHeight = 0f;
            int count = 0;
            var group = listContent != null ? listContent.GetComponent<VerticalLayoutGroup>() : null;
            if (listContent != null)
                foreach (RectTransform child in listContent)
                    if (child.gameObject.activeSelf)
                    {
                        // LayoutUtility ignores disabled hierarchies while reopening a collapsed section.
                        var row = child.GetComponent<LayoutElement>();
                        contentHeight += row != null && row.preferredHeight >= 0
                            ? Mathf.Max(row.minHeight, row.preferredHeight)
                            : LayoutUtility.GetPreferredHeight(child);
                        count++;
                    }
            if (count > 0 && group != null) contentHeight += group.padding.vertical + group.spacing * (count - 1);
            if (scrollRoot != null)
            {
                scrollRoot.SetActive(expanded && count > 0);
            }
            if (layoutElement != null)
            {
                layoutElement.preferredHeight = expanded && count > 0 ? Mathf.Min(expandedHeight, 64f + contentHeight) : 56f;
            }
            if (chevronText != null)
            {
                chevronText.text = expanded ? "v" : ">";
            }
        }
    }

    [DisallowMultipleComponent]
    public sealed class GameMenuView : MonoBehaviour
    {
        [Header("Root")]
        public Canvas canvas;
        public CanvasGroup rootGroup;
        public Text titleText;
        public Button closeButton;

        [Header("Tabs")]
        public Button mapTabButton;
        public Button missionsTabButton;
        public Button inventoryTabButton;
        public Button partyTabButton;
        public Text mapTabLabel;
        public Text missionsTabLabel;
        public Text inventoryTabLabel;
        public Text partyTabLabel;
        public RectTransform tabUnderline;

        private RectTransform selectedTab;
        private readonly Vector3[] tabCorners = new Vector3[4];

        public void SelectTabUnderline(Button button)
        {
            selectedTab = button != null ? (RectTransform)button.transform : null;
            AlignTabUnderline();
        }

        private void LateUpdate() => AlignTabUnderline();

        private void AlignTabUnderline()
        {
            if (tabUnderline == null || selectedTab == null) return;
            var parent = (RectTransform)tabUnderline.parent;
            selectedTab.GetWorldCorners(tabCorners);
            float left = parent.InverseTransformPoint(tabCorners[0]).x;
            float right = parent.InverseTransformPoint(tabCorners[3]).x;
            var position = tabUnderline.anchoredPosition;
            position.x = left - parent.rect.xMin;
            tabUnderline.anchoredPosition = position;
            tabUnderline.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, right - left);
        }

        [Header("Panels")]
        public CanvasGroup mapPanel;
        public CanvasGroup missionsPanel;
        public CanvasGroup inventoryPanel;
        public CanvasGroup partyPanel;

        [Header("Map")]
        public MapView fullMapView;
        public CanvasGroup localMapRoot;
        public CanvasGroup worldMapRoot;
        public WorldMapView worldMapView;
        public Button localMapButton;
        public Button worldMapButton;
        public Text localMapLabel;
        public Text worldMapLabel;
        public Button mapDestinationsButton;
        public Text mapDestinationsLabel;
        public CanvasGroup mapDestinationsPopup;
        public bool mapDestinationsPinned;
        public Button mapDestinationsCloseButton;
        public Button mapDestinationsBackdropButton;
        public CanvasGroup mapSelectionPanel;
        public Button mapSelectionCloseButton;
        public Button mapZoomInButton;
        public Button mapZoomOutButton;
        public Text mapAreaNameText;
        public Text mapExplorationText;
        public Text knownLocationsTitleText;
        public Text selectedMarkerCategoryText;
        public Text selectedMarkerNameText;
        public Text selectedMarkerDescriptionText;
        public RectTransform markerListContent;
        public Button markerListItemTemplate;
        public Slider mapZoomSlider;
        public Text mapZoomLabel;
        public Text mapZoomValueText;
        public Text mapFastTravelStatusText;
        public Button mapFastTravelButton;
        public Text mapFastTravelButtonLabel;

        [Header("Missions")]
        public GameMenuQuestSectionView trackedQuestSection = new GameMenuQuestSectionView();
        public GameMenuQuestSectionView assignedQuestSection = new GameMenuQuestSectionView();
        public GameMenuQuestSectionView completedQuestSection = new GameMenuQuestSectionView();
        public GameObject questDetailsRoot;
        public ScrollRect questDetailsScrollRect;
        public Text questEmptyStateText;
        public Text questCategoryText;
        public Text questStateText;
        public Text questNameText;
        public Text questLocationText;
        public Text questLevelText;
        public Text questDescriptionText;
        public Text questProgressLabelText;
        public Text questProgressValueText;
        public Slider questProgressSlider;
        public Text questObjectivesTitleText;
        public RectTransform questObjectivesContent;
        public GameMenuQuestObjectiveItem questObjectiveTemplate;
        public Text questRewardsTitleText;
        public Text questRewardsText;
        public RectTransform questRewardsContent;
        public CombatRewardRowView questRewardTemplate;
        public Button questTrackButton;
        public Text questTrackButtonLabel;
        public Button questBackButton;

        [Header("Inventory")]
        public Text inventoryBronzeLabelText;
        public Text inventoryBronzeValueText;
        public Dropdown inventoryCategoryDropdown;
        public Dropdown inventoryUsageDropdown;
        public Dropdown inventorySortDropdown;
        public Text inventoryCountText;
        public ScrollRect inventoryListScrollRect;
        public RectTransform inventoryListContent;
        public GameMenuInventoryListItem inventoryItemTemplate;
        public GameObject inventoryDetailsRoot;
        public ScrollRect inventoryDetailsScrollRect;
        public Text inventoryEmptyStateText;
        public Image inventoryIconImage;
        public Text inventoryCategoryText;
        public Text inventoryRarityText;
        public Text inventoryNameText;
        public Text inventoryDescriptionText;
        public Text inventoryQuantityLabelText;
        public Text inventoryQuantityValueText;
        public Text inventoryUsageLabelText;
        public Text inventoryUsageValueText;
        public Text inventoryEffectLabelText;
        public Text inventoryEffectValueText;
        public Text inventoryPriceLabelText;
        public Text inventoryPriceValueText;
        public Text inventoryEquippedText;
        public GameObject inventoryTargetRoot;
        public Text inventoryTargetLabelText;
        public Dropdown inventoryTargetDropdown;
        public Text inventoryTargetHealthText;
        public Slider inventoryTargetHealthSlider;
        public Text inventoryTargetStatusText;
        public Button inventoryUseButton;
        public Text inventoryUseButtonLabel;
        public Text inventoryFeedbackText;
        public Button inventoryBackButton;

        [Header("Party")]
        public CanvasGroup partyOverviewPanel;
        public CanvasGroup partyCharacterPanel;
        public RectTransform partyReserveSlotsContent;
        public Text partyReserveTitleText;
        public Text partyReserveCountText;
        public Text partyOverviewStatusText;
        public Button partyOverviewBackButton;
        public Button partyDetailsBackButton;
        public Button partyMoveButton;
        public bool HasPartyOverview => partyOverviewPanel != null && partyCharacterPanel != null &&
            partyReserveSlotsContent != null && partyOverviewBackButton != null && partyDetailsBackButton != null && partyMoveButton != null;
        public Text partyActiveTitleText;
        public Text partyActiveCountText;
        public RectTransform partySlotsContent;
        public GameMenuPartySlotItem partySlotTemplate;
        public Text partyRosterTitleText;
        public Text partyRosterCountText;
        public ScrollRect partyRosterScrollRect;
        public RectTransform partyRosterContent;
        public GameMenuPartyRosterItem partyRosterItemTemplate;
        public GameObject partyDetailsRoot;
        public ScrollRect partyDetailsScrollRect;
        public Text partyEmptyStateText;
        public Image partyPortraitImage;
        public Text partyNameText;
        public Text partyRoleText;
        public CombatIdentityIconView partyIdentityIcons;
        public Text partyLevelText;
        public Text partyActiveStateText;
        public Text partyDescriptionText;
        public Text partyHealthLabelText;
        public Text partyHealthValueText;
        public Slider partyHealthSlider;
        public Text partyExperienceLabelText;
        public Text partyExperienceValueText;
        public Slider partyExperienceSlider;
        public Text partyStatsTitleText;
        public PartyStatRadarGraphic partyStatRadarGraphic;
        public Text[] partyStatRadarAxisLabels;
        public RectTransform partyStatsContent;
        public GameMenuPartyStatItem partyStatTemplate;
        public Text partyTechniquesTitleText;
        public RectTransform partyTechniquesContent;
        public GameMenuPartyTechniqueItem partyTechniqueTemplate;
        public Text partyTechniquesEmptyText;
        public Text partyTalismanLabelText;
        public Dropdown partyTalismanDropdown;
        public Text partyTalismanEffectText;
        public Button partyCompositionButton;
        public Text partyCompositionButtonLabel;
        public Text partyFeedbackText;

        [Header("Party Technique Details")]
        public GameObject partyTechniqueDetailsPanel;
        public ScrollRect partyTechniqueDetailsScrollRect;
        public Text partyTechniqueDetailsTitleText;
        public Text partyTechniqueDetailsStateText;
        public Text partyTechniqueDetailsDescriptionText;
        public Text partyTechniqueCostLabelText;
        public Text partyTechniqueCostValueText;
        public Text partyTechniqueTargetLabelText;
        public Text partyTechniqueTargetValueText;
        public Text partyTechniquePowerLabelText;
        public Text partyTechniquePowerValueText;
        public Text partyTechniqueAccuracyLabelText;
        public Text partyTechniqueAccuracyValueText;
        public Text partyTechniqueEffectsLabelText;
        public Text partyTechniqueEffectsValueText;
        public Text partyTechniquePropertiesLabelText;
        public Text partyTechniquePropertiesValueText;
        public Button partyTechniqueDetailsCloseButton;

        public bool HasCoreReferences()
        {
            return canvas != null &&
                rootGroup != null &&
                closeButton != null &&
                mapTabButton != null &&
                missionsTabButton != null &&
                inventoryTabButton != null &&
                partyTabButton != null &&
                mapPanel != null &&
                fullMapView != null &&
                fullMapView.HasCoreReferences &&
                localMapRoot != null && worldMapRoot != null && worldMapView != null &&
                worldMapView.definition != null && worldMapView.definition.Artwork != null &&
                localMapButton != null && worldMapButton != null &&
                mapDestinationsButton != null && mapDestinationsPopup != null && mapSelectionPanel != null &&
                markerListContent != null &&
                markerListItemTemplate != null &&
                mapZoomSlider != null &&
                mapFastTravelStatusText != null &&
                mapFastTravelButton != null &&
                mapFastTravelButtonLabel != null;
        }

        public bool HasMissionReferences()
        {
            return missionsPanel != null &&
                trackedQuestSection != null &&
                trackedQuestSection.HasCoreReferences &&
                assignedQuestSection != null &&
                assignedQuestSection.HasCoreReferences &&
                completedQuestSection != null &&
                completedQuestSection.HasCoreReferences &&
                questDetailsRoot != null &&
                questDetailsScrollRect != null &&
                questEmptyStateText != null &&
                questCategoryText != null &&
                questStateText != null &&
                questNameText != null &&
                questLocationText != null &&
                questLevelText != null &&
                questDescriptionText != null &&
                questProgressLabelText != null &&
                questProgressValueText != null &&
                questProgressSlider != null &&
                questObjectivesTitleText != null &&
                questObjectivesContent != null &&
                questObjectiveTemplate != null &&
                questObjectiveTemplate.HasCoreReferences &&
                questRewardsTitleText != null &&
                questRewardsText != null &&
                questTrackButton != null &&
                questTrackButtonLabel != null;
        }

        public bool HasInventoryReferences()
        {
            return inventoryPanel != null &&
                inventoryBronzeLabelText != null &&
                inventoryBronzeValueText != null &&
                inventoryCategoryDropdown != null &&
                inventoryUsageDropdown != null &&
                inventorySortDropdown != null &&
                inventoryCountText != null &&
                inventoryListScrollRect != null &&
                inventoryListContent != null &&
                inventoryItemTemplate != null &&
                inventoryItemTemplate.HasCoreReferences &&
                inventoryDetailsRoot != null &&
                inventoryDetailsScrollRect != null &&
                inventoryEmptyStateText != null &&
                inventoryIconImage != null &&
                inventoryCategoryText != null &&
                inventoryRarityText != null &&
                inventoryNameText != null &&
                inventoryDescriptionText != null &&
                inventoryQuantityLabelText != null &&
                inventoryQuantityValueText != null &&
                inventoryUsageLabelText != null &&
                inventoryUsageValueText != null &&
                inventoryEffectLabelText != null &&
                inventoryEffectValueText != null &&
                inventoryPriceLabelText != null &&
                inventoryPriceValueText != null &&
                inventoryEquippedText != null &&
                inventoryTargetRoot != null &&
                inventoryTargetLabelText != null &&
                inventoryTargetDropdown != null &&
                inventoryTargetHealthText != null &&
                inventoryUseButton != null &&
                inventoryUseButtonLabel != null &&
                inventoryFeedbackText != null;
        }

        public bool HasPartyReferences()
        {
            return partyPanel != null &&
                partyActiveTitleText != null &&
                partyActiveCountText != null &&
                partySlotsContent != null &&
                partySlotTemplate != null &&
                partySlotTemplate.HasCoreReferences &&
                partyRosterTitleText != null &&
                partyRosterCountText != null &&
                partyRosterScrollRect != null &&
                partyRosterContent != null &&
                partyRosterItemTemplate != null &&
                partyRosterItemTemplate.HasCoreReferences &&
                partyDetailsRoot != null &&
                partyDetailsScrollRect != null &&
                partyEmptyStateText != null &&
                partyPortraitImage != null &&
                partyNameText != null &&
                partyRoleText != null &&
                partyLevelText != null &&
                partyActiveStateText != null &&
                partyDescriptionText != null &&
                partyHealthLabelText != null &&
                partyHealthValueText != null &&
                partyHealthSlider != null &&
                partyExperienceLabelText != null &&
                partyExperienceValueText != null &&
                partyExperienceSlider != null &&
                partyStatsTitleText != null &&
                partyStatRadarGraphic != null &&
                HasPartyRadarAxisLabels() &&
                partyStatsContent != null &&
                partyStatTemplate != null &&
                partyStatTemplate.HasCoreReferences &&
                partyTechniquesTitleText != null &&
                partyTechniquesContent != null &&
                partyTechniqueTemplate != null &&
                partyTechniqueTemplate.HasCoreReferences &&
                partyTechniquesEmptyText != null &&
                partyTalismanLabelText != null &&
                partyTalismanDropdown != null &&
                partyTalismanEffectText != null &&
                partyCompositionButton != null &&
                partyCompositionButtonLabel != null &&
                partyFeedbackText != null &&
                partyTechniqueDetailsPanel != null &&
                partyTechniqueDetailsScrollRect != null &&
                partyTechniqueDetailsTitleText != null &&
                partyTechniqueDetailsStateText != null &&
                partyTechniqueDetailsDescriptionText != null &&
                partyTechniqueCostLabelText != null &&
                partyTechniqueCostValueText != null &&
                partyTechniqueTargetLabelText != null &&
                partyTechniqueTargetValueText != null &&
                partyTechniquePowerLabelText != null &&
                partyTechniquePowerValueText != null &&
                partyTechniqueAccuracyLabelText != null &&
                partyTechniqueAccuracyValueText != null &&
                partyTechniqueEffectsLabelText != null &&
                partyTechniqueEffectsValueText != null &&
                partyTechniquePropertiesLabelText != null &&
                partyTechniquePropertiesValueText != null &&
                partyTechniqueDetailsCloseButton != null;
        }

        private bool HasPartyRadarAxisLabels()
        {
            if (partyStatRadarAxisLabels == null ||
                partyStatRadarAxisLabels.Length !=
                    PartyStatRadarGraphic.AxisCount)
            {
                return false;
            }

            for (int i = 0; i < partyStatRadarAxisLabels.Length; i++)
            {
                if (partyStatRadarAxisLabels[i] == null)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
