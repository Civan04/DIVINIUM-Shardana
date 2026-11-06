using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameMenuPartyPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.game_menu_party_smoke.running";
        private const string ErrorKey = "divinium.game_menu_party_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.game_menu_party_smoke.exit_when_finished";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static GameMenuController controller;
        private static GameMenuView view;
        private static InventorySaveComponent inventory;
        private static PartyRosterComponent party;
        private static GameProgressSaveComponent progress;
        private static Locale previousLocale;
        private static int previousScreenWidth;
        private static int previousScreenHeight;
        private static EditorWindow gameViewWindow;
        private static int previousGameViewSizeIndex = -1;
        private static int frame;
        private static TestPhase phase;

        static GameMenuPartyPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Game Menu/Run Party Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            var saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (saveSession != null)
            {
                var data = new SerializedObject(saveSession);
                data.FindProperty("loadActiveSlotOnStart").boolValue = false;
                data.FindProperty("autoSaveOnQuit").boolValue = false;
                data.FindProperty("autoSaveOnPause").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Game menu Party Play Mode smoke test passed."
                        : "Game menu Party Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                LocalizationSettings.InitializationOperation.WaitForCompletion();
                controller =
                    UnityEngine.Object.FindFirstObjectByType<GameMenuController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<InventorySaveComponent>(
                        FindObjectsInactive.Include);
                party =
                    UnityEngine.Object.FindFirstObjectByType<PartyRosterComponent>(
                        FindObjectsInactive.Include);
                progress =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
                previousLocale = LocalizationSettings.SelectedLocale;
                previousScreenWidth = Screen.width;
                previousScreenHeight = Screen.height;
                CaptureGameViewSettings();

                Require(controller != null, "GameMenuController is missing.");
                Require(
                    view != null && view.HasPartyReferences(),
                    "Party view references are incomplete.");
                Require(
                    inventory != null && inventory.Catalog != null,
                    "Inventory or ItemCatalog is missing.");
                Require(
                    party != null && party.CharacterCatalog != null,
                    "Party roster or CharacterCatalog is missing.");
                Require(progress != null, "GameProgressSaveComponent is missing.");

                SetLocale("en");
                PrepareParty();
                controller.OpenGameMenu();
                controller.ShowPartyPanel();
                frame = 0;
                phase = TestPhase.InitialSettle;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void PrepareParty()
        {
            inventory.RestoreSave(new GameSaveData());
            party.RestoreSave(new GameSaveData { party = new PartySaveData() });
            progress.RestoreSave(new GameSaveData());
            progress.UnlockFlag("GF01_PACT_ACTIVE");
            AddItem("salt_crystal");
            AddItem("pit_tooth");
            AddItem("bare_stone");
            Require(party.Recruit("arua", 6, false), "Could not recruit Arua.");
            Require(party.Recruit("silar", 11, false), "Could not recruit Silar.");
            Require(party.Recruit("tiria", 16, false), "Could not recruit Tiria.");
            Require(
                party.SetActiveParty(new[] { "kaelo", "jonah", "arua", "silar" }),
                "Could not prepare the four active party slots.");
            Require(
                party.SetCurrentHealth("kaelo", 40),
                "Could not prepare Kaelo's test health.");
        }

        private static void AddItem(string itemId)
        {
            Require(
                inventory.TryAddItem(itemId, 1, out int accepted, out _) &&
                accepted == 1,
                "Could not add test Talisman: " + itemId);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                switch (phase)
                {
                    case TestPhase.InitialSettle:
                        frame++;
                        if (HasPanelTransitionSettled(
                            view.partyPanel,
                            view.mapPanel))
                        {
                            TestInitialPartyPanel();
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.Capture16By9;
                        }
                        else if (frame >= 240)
                        {
                            throw new InvalidOperationException(
                                "Party panel transition did not settle.");
                        }
                        break;

                    case TestPhase.Capture16By9:
                        if (++frame >= 5)
                        {
                            FocusStatisticsForCapture();
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Party_16x9.png");
                            frame = 0;
                            phase = TestPhase.Validate16By9;
                        }
                        break;

                    case TestPhase.Validate16By9:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot("GameMenu_Party_16x9.png", 1280, 720);
                            OpenTechniqueDetailsForCapture();
                            RequestScreenshot(
                                "GameMenu_Party_TechniqueDetails_16x9.png");
                            frame = 0;
                            phase = TestPhase.ValidateTechniqueDetails;
                        }
                        break;

                    case TestPhase.ValidateTechniqueDetails:
                        if (++frame >= 3)
                        {
                            ValidateTechniqueDetailsScreenshot(
                                "GameMenu_Party_TechniqueDetails_16x9.png",
                                1280,
                                720);
                            view.partyTechniqueDetailsCloseButton.onClick.Invoke();
                            SetResolution(1720, 720);
                            frame = 0;
                            phase = TestPhase.CaptureUltrawide;
                        }
                        break;

                    case TestPhase.CaptureUltrawide:
                        if (++frame >= 5)
                        {
                            FocusStatisticsForCapture();
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Party_Ultrawide.png");
                            frame = 0;
                            phase = TestPhase.ValidateUltrawide;
                        }
                        break;

                    case TestPhase.ValidateUltrawide:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Party_Ultrawide.png",
                                1720,
                                720);
                            SetResolution(800, 600);
                            frame = 0;
                            phase = TestPhase.CaptureLowResolution;
                        }
                        break;

                    case TestPhase.CaptureLowResolution:
                        if (++frame >= 5)
                        {
                            FocusStatisticsForCapture();
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Party_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.ValidateLowResolution;
                        }
                        break;

                    case TestPhase.ValidateLowResolution:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Party_LowResolution.png",
                                800,
                                600);
                            TestTalismanRules();
                            TestPartyReplacement();
                            TestSaveRoundTrip();
                            SetLocale("it");
                            frame = 0;
                            phase = TestPhase.LocaleSettle;
                        }
                        break;

                    case TestPhase.LocaleSettle:
                        if (++frame >= 5)
                        {
                            TestItalianLocalization();
                            LocalizationSettings.SelectedLocale = previousLocale;
                            RestoreResolution();
                            controller.CloseGameMenu();
                            Complete();
                        }
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void TestInitialPartyPanel()
        {
            Require(controller.IsOpen, "Game menu did not remain open.");
            Require(
                view.partyPanel.gameObject.activeSelf &&
                !view.mapPanel.gameObject.activeSelf &&
                !view.missionsPanel.gameObject.activeSelf &&
                !view.inventoryPanel.gameObject.activeSelf,
                "Party panel did not replace the other panels.");
            Require(view.partyTabButton.interactable, "Party tab is not available.");
            Require(
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Party panel has no keyboard/controller focus.");
            Require(CountActiveSlots() == 4, "The four active party slots were not built.");
            Require(CountRosterMembers() == 5, "Available roster should contain five members.");
            Require(
                CountStats() == 6 &&
                !ContainsStatLabel("MAX HP") &&
                !ContainsStatLabel("HP MAX"),
                "Character details should show six non-HP combat stats.");
            Require(
                view.partyActiveCountText.text == "4 / 4",
                "Active party count is incorrect.");
            Require(
                view.partyNameText.text == "Kaelo" &&
                view.partyHealthValueText.text == "40 / 118",
                "Initial Kaelo details are incorrect.");
            Require(
                view.partyRoleText.text == "Attacker | Human | Neikos" &&
                view.partyDescriptionText.text.Contains("Cautious"),
                "Party details do not show the approved role, nature and element.");
            var iconCatalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath);
            Require(view.partyIdentityIcons != null &&
                view.partyIdentityIcons.NatureIcon.sprite == iconCatalog.Find("nature_human") &&
                view.partyIdentityIcons.ElementIcon.sprite == iconCatalog.Find("element_neikos"), "Party identity icons are missing.");
            var originalKnowledge = new GameSaveData();
            progress.CaptureSave(originalKnowledge);
            try
            {
                FindRosterMember("jonah").Button.onClick.Invoke();
                Require(view.partyRoleText.text == "Support | Unverified | Water", "Recruitment exposed Jonah's nature.");
                Require(view.partyIdentityIcons.NatureIcon.sprite == iconCatalog.Find("identity_unknown"), "Recruitment leaked Jonah through his icon.");
                progress.UnlockFlag(GameProgressFlags.JonahNatureRevealed);
                var revealed = new GameSaveData(); progress.CaptureSave(revealed);
                progress.RestoreSave(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(revealed)));
                FindRosterMember("kaelo").Button.onClick.Invoke();
                FindRosterMember("jonah").Button.onClick.Invoke();
                Require(view.partyRoleText.text == "Support | Demonic | Water", "Explicit saved revelation did not reach the Party UI.");
                Require(view.partyIdentityIcons.NatureIcon.sprite == iconCatalog.Find("nature_demonic"), "Saved revelation did not update Jonah's icon.");
            }
            finally
            {
                progress.RestoreSave(originalKnowledge);
                FindRosterMember("kaelo").Button.onClick.Invoke();
                FindRosterMember("jonah").Button.onClick.Invoke();
                Require(view.partyRoleText.text == "Support | Unverified | Water", "Restoring an older save leaked the revelation.");
                Require(view.partyIdentityIcons.NatureIcon.sprite == iconCatalog.Find("identity_unknown"), "Older save retained Jonah's revealed icon.");
                FindRosterMember("kaelo").Button.onClick.Invoke();
            }
            Require(
                view.partyStatRadarGraphic.HasData &&
                view.partyStatRadarGraphic.RingCount == 4 &&
                view.partyStatRadarGraphic.GetNormalizedValue(0) >
                    view.partyStatRadarGraphic.GetNormalizedValue(1) &&
                view.partyStatRadarAxisLabels[0].text == "ATK" &&
                view.partyStatRadarAxisLabels[5].text == "EVA",
                "The Party radar chart does not represent Kaelo's combat profile.");
            GameMenuPartyTechniqueItem[] techniques = ActiveTechniques();
            Require(
                techniques.Length == 4,
                "The complete technique list is missing.");
            GameMenuPartyTechniqueItem unlocked =
                FindTechnique("kaelo.eye_of_the_abyss");
            GameMenuPartyTechniqueItem locked =
                FindTechnique("kaelo.resonant_fracture");
            Require(
                unlocked.IsUnlocked && unlocked.StatusText.text == "UNLOCKED" &&
                !locked.IsUnlocked && locked.StatusText.text == "LOCKED",
                "Unlocked and locked techniques are not distinguished correctly.");
            locked.Button.onClick.Invoke();
            Require(
                !view.partyTechniqueDetailsPanel.activeSelf &&
                view.partyFeedbackText.text == "This technique is still locked.",
                "A locked technique exposed details or provided no feedback.");
            unlocked.Button.onClick.Invoke();
            Require(
                view.partyTechniqueDetailsPanel.activeSelf &&
                view.partyTechniqueDetailsTitleText.text == "Eye of the Abyss" &&
                view.partyTechniqueCostValueText.text == "25 EN" &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueEffectsValueText.text),
                "An unlocked technique did not populate its detail panel.");
            Require(
                GameMenuController.TryHandleBackInput() &&
                controller.IsOpen &&
                !view.partyTechniqueDetailsPanel.activeSelf &&
                EventSystem.current.currentSelectedGameObject ==
                    unlocked.Button.gameObject,
                "Back did not close only the technique details and restore focus.");
            Require(
                view.partySlotsContent.GetComponent<HorizontalLayoutGroup>() != null &&
                view.partyRosterContent.GetComponent<VerticalLayoutGroup>() != null &&
                view.partyStatsContent.GetComponent<GridLayoutGroup>()
                    ?.constraintCount == 3 &&
                view.partyStatsContent.parent.GetComponent<
                    HorizontalLayoutGroup>() != null &&
                view.partyTechniquesContent.GetComponent<VerticalLayoutGroup>() != null,
                "Party layout groups are incomplete.");
        }

        private static void TestResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
            RectTransform rosterPane =
                view.partyRosterScrollRect.transform.parent as RectTransform;
            RectTransform detailsPane =
                view.partyDetailsRoot.transform.parent as RectTransform;
            Require(
                rosterPane != null &&
                detailsPane != null &&
                rosterPane.rect.width >= 260f &&
                detailsPane.rect.width >= 425f,
                "Party columns became too narrow at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                IsFullyInside(
                    view.partyDetailsRoot.GetComponent<RectTransform>(),
                    detailsPane),
                "Party details exceed their pane at " +
                Screen.width + "x" + Screen.height + ".");

            var panelCorners = new Vector3[4];
            var tabCorners = new Vector3[4];
            view.partyPanel.GetComponent<RectTransform>().GetWorldCorners(panelCorners);
            view.partyTabButton.GetComponent<RectTransform>().GetWorldCorners(tabCorners);
            Require(
                panelCorners[2].y <= tabCorners[0].y - 4f,
                "Party content overlaps the top tab bar at " +
                Screen.width + "x" + Screen.height + ".");

            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.partyPanel,
                "Party panel");
            UiTextReadabilityAssertions.AssertInside(
                view.partyStatRadarGraphic.rectTransform,
                view.partyStatRadarGraphic.transform.parent as RectTransform,
                "Party stat radar");
            RectTransform statisticsOverview =
                view.partyStatsContent.parent as RectTransform;
            RectTransform detailsViewport =
                view.partyDetailsScrollRect.viewport;
            bool overviewFitsViewport =
                statisticsOverview.rect.height + 16f <=
                detailsViewport.rect.height;
            Require(
                overviewFitsViewport
                    ? IsVerticallyInside(
                        statisticsOverview,
                        detailsViewport)
                    : view.partyDetailsScrollRect.vertical &&
                        view.partyDetailsScrollRect.content.rect.height >
                            detailsViewport.rect.height,
                "Party statistics are neither visible nor scrollable at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                view.partyStatRadarGraphic.rectTransform.rect.width >= 180f &&
                view.partyStatRadarGraphic.rectTransform.rect.height >= 180f,
                "Party stat radar became too small at " +
                Screen.width + "x" + Screen.height + ".");
            GameMenuPartySlotItem[] slots =
                view.partySlotsContent.GetComponentsInChildren<
                    GameMenuPartySlotItem>(false);
            for (int i = 0; i < slots.Length; i++)
            {
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    slots[i],
                    "Party slot " + (i + 1));
            }
            GameMenuPartyRosterItem[] rosterItems =
                view.partyRosterContent.GetComponentsInChildren<
                    GameMenuPartyRosterItem>(false);
            for (int i = 0; i < rosterItems.Length; i++)
            {
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    rosterItems[i],
                    "Party roster item " + (i + 1));
            }
            GameMenuPartyTechniqueItem[] techniqueItems = ActiveTechniques();
            for (int i = 0; i < techniqueItems.Length; i++)
            {
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    techniqueItems[i],
                    "Party technique item " + (i + 1));
            }

            GameMenuPartyTechniqueItem available = FirstUnlockedTechnique();
            available.Button.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.partyTechniqueDetailsPanel.transform,
                "Party technique details");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view.partyTechniqueDetailsPanel.transform,
                "Party technique details");
            UiTextReadabilityAssertions.AssertInside(
                view.partyTechniqueDetailsPanel.GetComponent<RectTransform>(),
                view.rootGroup.GetComponent<RectTransform>(),
                "Party technique detail overlay");
            view.partyTechniqueDetailsCloseButton.onClick.Invoke();
        }

        private static void OpenTechniqueDetailsForCapture()
        {
            GameMenuPartyTechniqueItem available = FirstUnlockedTechnique();
            available.Button.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                view.partyTechniqueDetailsScrollRect.content);
            Canvas.ForceUpdateCanvases();

            RectTransform viewport =
                view.partyTechniqueDetailsScrollRect.viewport;
            RectTransform description =
                view.partyTechniqueDetailsDescriptionText.rectTransform;
            Bounds descriptionBounds = RectTransformUtility
                .CalculateRelativeRectTransformBounds(viewport, description);
            Require(
                descriptionBounds.min.x >= viewport.rect.xMin - 4f &&
                descriptionBounds.max.x <= viewport.rect.xMax + 4f &&
                descriptionBounds.min.y >= viewport.rect.yMin - 4f &&
                descriptionBounds.max.y <= viewport.rect.yMax + 4f &&
                !view.partyTechniqueDetailsDescriptionText.canvasRenderer.cull,
                "Technique description is outside or culled by its viewport.");

            Require(
                view.partyTechniqueDetailsPanel.activeSelf &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueDetailsDescriptionText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueCostValueText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueTargetValueText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniquePowerValueText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueAccuracyValueText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniqueEffectsValueText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.partyTechniquePropertiesValueText.text),
                "An unlocked technique has incomplete visible details.");
        }

        private static void TestTalismanRules()
        {
            float[] radarBeforeHealthTalisman = CaptureRadarValues();
            int saltIndex = FindDropdownOption(
                view.partyTalismanDropdown,
                "Cristallo delle Saline");
            Require(
                saltIndex > 0,
                "Cristallo delle Saline is missing from Kaelo's Talisman list.");
            view.partyTalismanDropdown.value = saltIndex;
            PartyMemberSaveData kaelo = party.FindMember("kaelo");
            Require(
                kaelo.equippedTalismanId == "salt_crystal" &&
                party.GetMaximumHealth(kaelo) == 132,
                "Equipping Salt Crystal did not apply its maximum HP bonus.");
            Require(
                view.partyHealthValueText.text == "40 / 132",
                "Effective Talisman stats are not reflected in the Party UI.");
            Require(
                RadarMatches(radarBeforeHealthTalisman),
                "A maximum-HP-only Talisman changed the non-HP radar chart.");

            FindRosterMember("jonah").Button.onClick.Invoke();
            Require(
                FindDropdownOption(
                    view.partyTalismanDropdown,
                    "Cristallo delle Saline") < 0,
                "A Talisman equipped by Kaelo is still selectable for Jonah.");
            Require(
                !party.TryEquipTalisman("jonah", "salt_crystal", inventory),
                "The domain allowed one unique Talisman on two characters.");
        }

        private static void TestPartyReplacement()
        {
            GameMenuPartySlotItem[] slots =
                view.partySlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>(false);
            Require(slots.Length == 4, "Active slots disappeared before replacement.");
            slots[1].Button.onClick.Invoke();
            FindRosterMember("tiria").Button.onClick.Invoke();
            Require(
                view.partyCompositionButton.interactable &&
                view.partyCompositionButtonLabel.text.EndsWith(
                    "2",
                    StringComparison.Ordinal),
                "Reserve-member replacement did not target slot 2.");
            view.partyCompositionButton.onClick.Invoke();
            Require(
                string.Equals(
                    party.ActiveCharacterIds[1],
                    "tiria",
                    StringComparison.OrdinalIgnoreCase),
                "Tiria did not replace slot 2.");
            Require(
                party.FindMember("tiria").activeSlotIndex == 1 &&
                party.FindMember("jonah").activeSlotIndex == -1,
                "Active and reserve slot indices are inconsistent after replacement.");
            Require(
                view.partyNameText.text == "Tiria",
                "Details did not stay on the newly assigned member.");
        }

        private static void TestSaveRoundTrip()
        {
            var save = new GameSaveData();
            inventory.CaptureSave(save);
            party.CaptureSave(save);
            party.TryEquipTalisman("kaelo", string.Empty, inventory);
            party.SetActiveParty(new[] { "kaelo", "jonah" });
            inventory.RestoreSave(save);
            party.RestoreSave(save);
            Require(
                party.ActiveCharacterIds.Count == 4 &&
                string.Equals(
                    party.ActiveCharacterIds[1],
                    "tiria",
                    StringComparison.OrdinalIgnoreCase),
                "Active party composition did not survive the save round trip.");
            Require(
                party.FindMember("kaelo").equippedTalismanId == "salt_crystal",
                "Equipped Talisman did not survive the save round trip.");
        }

        private static void TestItalianLocalization()
        {
            Require(
                view.partyActiveTitleText.text == "Party attivo" &&
                view.partyRosterTitleText.text == "Roster disponibile",
                "Party headings did not localize to Italian.");
            Require(
                view.partyHealthLabelText.text == "Salute" &&
                view.partyExperienceLabelText.text == "Esperienza" &&
                view.partyTalismanLabelText.text == "Talismano",
                "Party detail labels did not localize to Italian.");
            Require(
                view.partyTalismanDropdown.options.Count > 0 &&
                view.partyTalismanDropdown.options[0].text == "Nessun Talismano",
                "Talisman dropdown did not localize to Italian.");
            Require(
                view.partyRoleText.text == "Supporto | Umano | Aria" &&
                view.partyDescriptionText.text.Contains("Brillante"),
                "Role/nature/element or personality did not localize to Italian: " + view.partyRoleText.text);
            FindRosterMember("jonah").Button.onClick.Invoke();
            Require(view.partyRoleText.text == "Supporto | Non verificata | Acqua", "Italian Party UI exposed Jonah's nature.");
            FindRosterMember("tiria").Button.onClick.Invoke();
            Require(
                view.partyStatRadarAxisLabels[0].text == "ATT" &&
                view.partyStatRadarAxisLabels[1].text == "DIF" &&
                view.partyStatRadarAxisLabels[3].text == "VEL" &&
                view.partyStatRadarAxisLabels[4].text == "PRE" &&
                view.partyStatRadarAxisLabels[5].text == "SCH",
                "Radar chart axes did not localize to Italian.");
            GameMenuPartyTechniqueItem technique = FirstUnlockedTechnique();
            technique.Button.onClick.Invoke();
            Require(
                view.partyTechniqueDetailsPanel.activeSelf &&
                view.partyTechniqueCostLabelText.text == "Costo Energia" &&
                view.partyTechniqueDetailsStateText.text == "SBLOCCATA",
                "Technique details did not localize to Italian.");
            view.partyTechniqueDetailsCloseButton.onClick.Invoke();
        }

        private static GameMenuPartyTechniqueItem[] ActiveTechniques()
        {
            return view.partyTechniquesContent.GetComponentsInChildren<
                GameMenuPartyTechniqueItem>(false);
        }

        private static GameMenuPartyTechniqueItem FindTechnique(
            string techniqueId)
        {
            GameMenuPartyTechniqueItem[] items = ActiveTechniques();
            for (int i = 0; i < items.Length; i++)
            {
                if (string.Equals(
                    items[i].TechniqueId,
                    techniqueId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return items[i];
                }
            }
            throw new InvalidOperationException(
                "Missing Party technique: " + techniqueId);
        }

        private static GameMenuPartyTechniqueItem FirstUnlockedTechnique()
        {
            GameMenuPartyTechniqueItem[] items = ActiveTechniques();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].IsUnlocked)
                {
                    return items[i];
                }
            }
            throw new InvalidOperationException(
                "The selected Party member has no unlocked technique.");
        }

        private static GameMenuPartyRosterItem FindRosterMember(string characterId)
        {
            GameMenuPartyRosterItem[] items =
                view.partyRosterContent.GetComponentsInChildren<GameMenuPartyRosterItem>(false);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].gameObject.name.EndsWith(
                    characterId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return items[i];
                }
            }
            throw new InvalidOperationException("Missing party roster member: " + characterId);
        }

        private static int FindDropdownOption(Dropdown dropdown, string label)
        {
            for (int i = 0; i < dropdown.options.Count; i++)
            {
                if (string.Equals(
                    dropdown.options[i].text,
                    label,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static int CountActiveSlots()
        {
            return view.partySlotsContent.GetComponentsInChildren<
                GameMenuPartySlotItem>(false).Length;
        }

        private static int CountRosterMembers()
        {
            return view.partyRosterContent.GetComponentsInChildren<
                GameMenuPartyRosterItem>(false).Length;
        }

        private static int CountStats()
        {
            return view.partyStatsContent.GetComponentsInChildren<
                GameMenuPartyStatItem>(false).Length;
        }

        private static bool ContainsStatLabel(string label)
        {
            GameMenuPartyStatItem[] items =
                view.partyStatsContent.GetComponentsInChildren<
                    GameMenuPartyStatItem>(false);
            for (int i = 0; i < items.Length; i++)
            {
                if (string.Equals(
                    items[i].LabelText.text,
                    label,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static float[] CaptureRadarValues()
        {
            var values = new float[PartyStatRadarGraphic.AxisCount];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = view.partyStatRadarGraphic
                    .GetNormalizedValue(i);
            }
            return values;
        }

        private static bool RadarMatches(float[] expected)
        {
            if (expected == null ||
                expected.Length != PartyStatRadarGraphic.AxisCount)
            {
                return false;
            }
            for (int i = 0; i < expected.Length; i++)
            {
                if (!Mathf.Approximately(
                    expected[i],
                    view.partyStatRadarGraphic.GetNormalizedValue(i)))
                {
                    return false;
                }
            }
            return true;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0; i < LocalizationSettings.AvailableLocales.Locales.Count; i++)
            {
                Locale locale = LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(code, StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException("Missing locale: " + code);
        }

        private static void SetResolution(int width, int height)
        {
            if (!Application.isBatchMode)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                gameViewWindow ??= EditorWindow.GetWindow(gameViewType);
                MethodInfo setCustomResolution = gameViewType.GetMethod(
                    "SetCustomResolution",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Require(
                    setCustomResolution != null,
                    "Unity GameView.SetCustomResolution is unavailable.");
                setCustomResolution.Invoke(
                    gameViewWindow,
                    new object[]
                    {
                        new Vector2(Mathf.Max(640, width), Mathf.Max(480, height)),
                        "DIVINIUM Party Test"
                    });
                gameViewWindow.Repaint();
                return;
            }

            Screen.SetResolution(
                Mathf.Max(640, width),
                Mathf.Max(480, height),
                FullScreenMode.Windowed);
        }

        private static void CaptureGameViewSettings()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            gameViewWindow = EditorWindow.GetWindow(gameViewType);
            PropertyInfo selectedSize = gameViewType.GetProperty(
                "selectedSizeIndex",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selectedSize != null)
            {
                previousGameViewSizeIndex = (int)selectedSize.GetValue(gameViewWindow);
            }
        }

        private static void RestoreResolution()
        {
            if (!Application.isBatchMode &&
                gameViewWindow != null &&
                previousGameViewSizeIndex >= 0)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                PropertyInfo selectedSize = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                selectedSize?.SetValue(gameViewWindow, previousGameViewSizeIndex);
                gameViewWindow.Repaint();
                return;
            }
            Screen.SetResolution(
                Mathf.Max(640, previousScreenWidth),
                Mathf.Max(480, previousScreenHeight),
                FullScreenMode.Windowed);
        }

        private static bool IsFullyInside(RectTransform child, RectTransform parent)
        {
            var childCorners = new Vector3[4];
            var parentCorners = new Vector3[4];
            child.GetWorldCorners(childCorners);
            parent.GetWorldCorners(parentCorners);
            const float tolerance = 1f;
            return childCorners[0].x >= parentCorners[0].x - tolerance &&
                childCorners[0].y >= parentCorners[0].y - tolerance &&
                childCorners[2].x <= parentCorners[2].x + tolerance &&
                childCorners[2].y <= parentCorners[2].y + tolerance;
        }

        private static bool IsVerticallyInside(
            RectTransform child,
            RectTransform parent)
        {
            Bounds bounds = RectTransformUtility
                .CalculateRelativeRectTransformBounds(parent, child);
            const float tolerance = 4f;
            return bounds.min.y >= parent.rect.yMin - tolerance &&
                bounds.max.y <= parent.rect.yMax + tolerance;
        }

        private static void FocusStatisticsForCapture()
        {
            ScrollRect scrollRect = view.partyDetailsScrollRect;
            RectTransform target = view.partyStatsContent.parent as RectTransform;
            RectTransform viewport = scrollRect.viewport;
            RectTransform content = scrollRect.content;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Canvas.ForceUpdateCanvases();

            Bounds targetBounds = RectTransformUtility
                .CalculateRelativeRectTransformBounds(viewport, target);
            Rect visibleRect = viewport.rect;
            Vector2 position = content.anchoredPosition;
            position.y += visibleRect.center.y - targetBounds.center.y;

            float maximumOffset = Mathf.Max(
                0f,
                content.rect.height - viewport.rect.height);
            position.y = Mathf.Clamp(position.y, 0f, maximumOffset);
            scrollRect.StopMovement();
            content.anchoredPosition = position;
            Canvas.ForceUpdateCanvases();
        }

        private static void RequestScreenshot(string fileName)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            ScreenCapture.CaptureScreenshot(path);
        }

        private static void ValidateScreenshot(
            string fileName,
            int expectedWidth,
            int expectedHeight)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            Require(File.Exists(path), "Screenshot was not created: " + fileName);
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(
                    texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Screenshot resolution is " + texture.width + "x" + texture.height +
                    " instead of " + expectedWidth + "x" + expectedHeight + ".");
                Require(
                    ContainsPartyComposition(texture),
                    "Party composition is incomplete at " +
                    expectedWidth + "x" + expectedHeight + ".");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateTechniqueDetailsScreenshot(
            string fileName,
            int expectedWidth,
            int expectedHeight)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            Require(File.Exists(path), "Screenshot was not created: " + fileName);
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(
                    texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Technique screenshot resolution is " +
                    texture.width + "x" + texture.height + " instead of " +
                    expectedWidth + "x" + expectedHeight + ".");

                int visibleTextPixels = 0;
                int minX = Mathf.RoundToInt(texture.width * 0.2f);
                int maxX = Mathf.RoundToInt(texture.width * 0.78f);
                int minY = Mathf.RoundToInt(texture.height * 0.14f);
                int maxY = Mathf.RoundToInt(texture.height * 0.56f);
                for (int y = minY; y < maxY; y += 2)
                {
                    for (int x = minX; x < maxX; x += 2)
                    {
                        Color pixel = texture.GetPixel(x, y);
                        if (pixel.r > 0.5f &&
                            pixel.g > 0.42f &&
                            pixel.b > 0.28f)
                        {
                            visibleTextPixels++;
                        }
                    }
                }
                Require(
                    visibleTextPixels > 30,
                    "Technique detail text is not visibly rendered inside " +
                    "the scroll viewport.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsPartyComposition(Texture2D texture)
        {
            int darkPixels = 0;
            int goldPixels = 0;
            int tealPixels = 0;
            for (int y = 0; y < texture.height; y += 4)
            {
                for (int x = 0; x < texture.width; x += 4)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.12f)
                    {
                        darkPixels++;
                    }
                    if (pixel.r > 0.45f &&
                        pixel.g > 0.28f &&
                        pixel.r > pixel.b * 1.35f)
                    {
                        goldPixels++;
                    }
                    if (pixel.g > 0.28f &&
                        pixel.b > 0.25f &&
                        pixel.g > pixel.r * 1.25f)
                    {
                        tealPixels++;
                    }
                }
            }
            return darkPixels > 1000 && goldPixels > 20 && tealPixels > 10;
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static bool HasPanelTransitionSettled(
            CanvasGroup visible,
            CanvasGroup hidden)
        {
            return visible != null && visible.gameObject.activeSelf &&
                visible.alpha > 0.999f && visible.interactable &&
                visible.blocksRaycasts && hidden != null &&
                !hidden.gameObject.activeSelf;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished = SessionState.GetBool(ExitWhenFinishedKey, false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            InitialSettle,
            Capture16By9,
            Validate16By9,
            ValidateTechniqueDetails,
            CaptureUltrawide,
            ValidateUltrawide,
            CaptureLowResolution,
            ValidateLowResolution,
            LocaleSettle
        }
    }
}
