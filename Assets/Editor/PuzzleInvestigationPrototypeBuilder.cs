using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using DiviniumShardana.Investigation;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class PuzzleInvestigationPrototypeBuilder
    {
        public const string HydraulicPuzzleId =
            "prototype_hydraulic_balance";
        public const string SequencePuzzleId =
            "prototype_seal_sequence";
        public const string InvestigationCaseId =
            "prototype_hydraulic_investigation";
        public const string InvestigationQuestId =
            "prototype_hydraulic_truth";
        public const string HydraulicSolvedFlag =
            "prototype.puzzle.hydraulic_solved";
        public const string SequenceSolvedFlag =
            "prototype.puzzle.sequence_solved";
        public const string InvestigationSolvedFlag =
            "prototype.investigation.hydraulic_truth";
        public const string CorrectHypothesisId =
            "geometry_not_command";
        public const string WrongHypothesisId =
            "ceremonial_command";

        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string PuzzleFolder =
            "Assets/GameData/Puzzles";
        private const string InvestigationFolder =
            "Assets/GameData/Investigations";
        private const string QuestFolder =
            "Assets/GameData/Quests/Prototype";
        private const string HydraulicPuzzlePath =
            PuzzleFolder + "/PrototypeHydraulicBalance.asset";
        private const string SequencePuzzlePath =
            PuzzleFolder + "/PrototypeSealSequence.asset";
        private const string InvestigationPath =
            InvestigationFolder +
            "/PrototypeHydraulicInvestigation.asset";
        private const string InvestigationQuestPath =
            QuestFolder + "/prototype_hydraulic_truth.asset";
        private const string QuestCatalogPath =
            "Assets/GameData/Quests/QuestCatalog.asset";
        private const string InvestigationPrefabPath =
            "Assets/Resources/UI/InvestigationBoard.prefab";
        private const string HeadingFontPath =
            "Assets/Fonts/Alegreya/static/Alegreya-Medium.ttf";
        private const string BodyFontPath =
            "Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf";
        private const string StoneMaterialPath =
            "Assets/Materials/PrototypePuzzleStone.mat";
        private const string MechanismMaterialPath =
            "Assets/Materials/PrototypePuzzleMechanism.mat";
        private const string ActiveMaterialPath =
            "Assets/Materials/PrototypePuzzleActive.mat";
        private const string EvidenceMaterialPath =
            "Assets/Materials/PrototypeInvestigationEvidence.mat";

        private static readonly Color Background =
            new Color(0.003f, 0.005f, 0.008f, 1f);
        private static readonly Color Surface =
            new Color(0.018f, 0.025f, 0.032f, 0.96f);
        private static readonly Color SurfaceLight =
            new Color(0.035f, 0.045f, 0.052f, 0.98f);
        private static readonly Color Gold =
            new Color(0.76f, 0.53f, 0.16f, 1f);
        private static readonly Color Cyan =
            new Color(0.04f, 0.66f, 0.68f, 1f);
        private static readonly Color PrimaryText =
            new Color(0.914f, 0.867f, 0.761f, 1f);
        private static readonly Color SecondaryText =
            new Color(0.69f, 0.69f, 0.65f, 1f);

        private static Font headingFont;
        private static Font bodyFont;

        [MenuItem(
            "DIVINIUM/Gameplay/Rebuild Puzzle and Investigation Prototype")]
        public static void Rebuild()
        {
            LoadRequiredAssets();
            EnsureDataFolders();
            CreateOrUpdateLocalization();

            PuzzleDefinition hydraulicPuzzle =
                CreateOrUpdateHydraulicPuzzle();
            PuzzleDefinition sequencePuzzle =
                CreateOrUpdateSequencePuzzle();
            InvestigationCaseDefinition investigation =
                CreateOrUpdateInvestigation();
            QuestDefinition quest = CreateOrUpdateQuest();
            AddQuestToCatalog(quest);
            BuildInvestigationPrefab();

            Material stone = CreateOrUpdateMaterial(
                StoneMaterialPath,
                new Color(0.15f, 0.17f, 0.18f, 1f),
                0f);
            Material mechanism = CreateOrUpdateMaterial(
                MechanismMaterialPath,
                new Color(0.43f, 0.31f, 0.13f, 1f),
                0.08f);
            Material active = CreateOrUpdateMaterial(
                ActiveMaterialPath,
                new Color(0.03f, 0.64f, 0.66f, 1f),
                1.8f);
            Material evidence = CreateOrUpdateMaterial(
                EvidenceMaterialPath,
                new Color(0.76f, 0.53f, 0.16f, 1f),
                1.2f);
            InstallInGameplay(
                hydraulicPuzzle,
                sequencePuzzle,
                investigation,
                quest,
                stone,
                mechanism,
                active,
                evidence);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Puzzle and investigation prototype rebuilt in Gameplay.");
        }

        public static void RebuildFromCommandLine()
        {
            try
            {
                Rebuild();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private static void LoadRequiredAssets()
        {
            headingFont = AssetDatabase.LoadAssetAtPath<Font>(
                HeadingFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<Font>(
                BodyFontPath);
            if (headingFont == null || bodyFont == null)
            {
                throw new MissingReferenceException(
                    "Puzzle and investigation fonts are missing.");
            }
        }

        private static PuzzleDefinition CreateOrUpdateHydraulicPuzzle()
        {
            PuzzleDefinition definition =
                LoadOrCreateAsset<PuzzleDefinition>(
                    HydraulicPuzzlePath);
            definition.Configure(
                HydraulicPuzzleId,
                "The Balanced Channels",
                "I canali in equilibrio",
                "Align the three sluice valves until the carved channels carry an even flow.",
                "Allinea le tre valvole finch\u00e9 i canali incisi trasportano un flusso equilibrato.",
                PuzzleSolutionMode.StateConfiguration,
                new[]
                {
                    Mechanism(
                        "valve_a",
                        "western valve",
                        "valvola occidentale",
                        0,
                        2,
                        0,
                        2),
                    Mechanism(
                        "valve_b",
                        "central valve",
                        "valvola centrale",
                        0,
                        2,
                        0,
                        1),
                    Mechanism(
                        "valve_c",
                        "eastern valve",
                        "valvola orientale",
                        0,
                        2,
                        0,
                        2)
                },
                Array.Empty<string>(),
                true,
                true,
                "The channels answer in unison. The sluice opens.",
                "I canali rispondono all'unisono. La chiusa si apre.",
                "The water recoils through the wrong channel.",
                "L'acqua rifluisce nel canale errato.",
                new[] { HydraulicSolvedFlag },
                string.Empty,
                true);
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static PuzzleDefinition CreateOrUpdateSequencePuzzle()
        {
            PuzzleDefinition definition =
                LoadOrCreateAsset<PuzzleDefinition>(
                    SequencePuzzlePath);
            definition.Configure(
                SequencePuzzleId,
                "The Three Seals",
                "I tre sigilli",
                "Read the wear on the stone and press the seals in the order once used by the keepers.",
                "Leggi l'usura della pietra e premi i sigilli nell'ordine usato dai custodi.",
                PuzzleSolutionMode.OrderedSequence,
                new[]
                {
                    Mechanism(
                        "seal_a",
                        "seal A",
                        "sigillo A",
                        0,
                        0,
                        0,
                        0),
                    Mechanism(
                        "seal_b",
                        "seal B",
                        "sigillo B",
                        0,
                        0,
                        0,
                        0),
                    Mechanism(
                        "seal_c",
                        "seal C",
                        "sigillo C",
                        0,
                        0,
                        0,
                        0)
                },
                new[] { "seal_b", "seal_a", "seal_c" },
                true,
                true,
                "The three seals remain lit.",
                "I tre sigilli rimangono accesi.",
                "The pattern fades. The sequence must begin again.",
                "Il disegno svanisce. La sequenza deve ricominciare.",
                new[] { SequenceSolvedFlag },
                string.Empty,
                true);
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static InvestigationCaseDefinition
            CreateOrUpdateInvestigation()
        {
            InvestigationCaseDefinition definition =
                LoadOrCreateAsset<InvestigationCaseDefinition>(
                    InvestigationPath);
            var geometry = new InvestigationClueDefinition();
            geometry.Configure(
                "channel_geometry",
                "Channel geometry",
                "Geometria dei canali",
                "The channels narrow toward the center. Their shape regulates pressure rather than marking rank.",
                "I canali si restringono verso il centro. La loro forma regola la pressione, non indica un rango.",
                "Carved basin",
                "Vasca incisa");
            var wear = new InvestigationClueDefinition();
            wear.Configure(
                "worn_sequence",
                "Worn seal sequence",
                "Sequenza dei sigilli usurati",
                "The second seal is deeply worn, followed by the first and then the third.",
                "Il secondo sigillo \u00e8 molto usurato, seguito dal primo e poi dal terzo.",
                "Keeper's plinth",
                "Basamento del custode");
            var record = new InvestigationClueDefinition();
            record.Configure(
                "sluice_record",
                "Sluice maintenance record",
                "Registro di manutenzione della chiusa",
                "A scratched note records three valve positions: high, middle, high.",
                "Una nota incisa registra tre posizioni: alta, media, alta.",
                "Opened sluice chamber",
                "Camera della chiusa aperta");

            var wrong = new InvestigationHypothesisDefinition();
            wrong.Configure(
                WrongHypothesisId,
                "A ceremonial command",
                "Un comando cerimoniale",
                "The marks establish a sacred hierarchy among the keepers.",
                "I segni stabiliscono una gerarchia sacra tra i custodi.",
                "The wear and channel depth contradict a purely ceremonial use.",
                "L'usura e la profondit\u00e0 dei canali contraddicono un uso soltanto cerimoniale.",
                new[] { "channel_geometry", "worn_sequence" },
                false);
            var correct = new InvestigationHypothesisDefinition();
            correct.Configure(
                CorrectHypothesisId,
                "Geometry, not command",
                "Geometria, non comando",
                "The sequence is a maintenance procedure: geometry controls the flow and the seals preserve its operating order.",
                "La sequenza \u00e8 una procedura di manutenzione: la geometria controlla il flusso e i sigilli ne conservano l'ordine operativo.",
                "The evidence agrees. The keepers recorded a hydraulic procedure, not a ritual command.",
                "Gli indizi concordano. I custodi registrarono una procedura idraulica, non un comando rituale.",
                new[]
                {
                    "channel_geometry",
                    "worn_sequence",
                    "sluice_record"
                },
                true);

            definition.Configure(
                InvestigationCaseId,
                "The Keepers' Pattern",
                "Il disegno dei custodi",
                "Reconstruct why the keepers carved channels and seals into the old hydraulic chamber.",
                "Ricostruisci perch\u00e9 i custodi incisero canali e sigilli nella vecchia camera idraulica.",
                new[] { geometry, wear, record },
                new[] { wrong, correct },
                new[] { InvestigationSolvedFlag },
                string.Empty,
                true);
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static QuestDefinition CreateOrUpdateQuest()
        {
            QuestDefinition quest =
                LoadOrCreateAsset<QuestDefinition>(
                    InvestigationQuestPath);
            var rewards = new QuestRewardDefinition();
            rewards.Configure(
                0,
                0.08f,
                30,
                Array.Empty<QuestItemReward>());
            quest.Configure(
                InvestigationQuestId,
                QuestCategory.Secondary,
                "What the Water Remembers",
                "Ci\u00f2 che l'acqua ricorda",
                "Restore the hydraulic chamber, gather its traces and determine what the keepers were preserving.",
                "Ripristina la camera idraulica, raccogli le sue tracce e scopri cosa preservavano i custodi.",
                "Prototype hydraulic chamber",
                "Camera idraulica prototipo",
                2,
                new[]
                {
                    Objective(
                        "restore_channels",
                        "Balance the sluice channels",
                        "Equilibra i canali della chiusa",
                        QuestObjectiveKind.SolvePuzzle,
                        HydraulicPuzzleId),
                    Objective(
                        "find_geometry",
                        "Examine the carved basin",
                        "Esamina la vasca incisa",
                        QuestObjectiveKind.DiscoverClue,
                        WorldClueInteractable.BuildObjectiveTarget(
                            InvestigationCaseId,
                            "channel_geometry")),
                    Objective(
                        "find_sequence",
                        "Read the worn seals",
                        "Leggi i sigilli usurati",
                        QuestObjectiveKind.DiscoverClue,
                        WorldClueInteractable.BuildObjectiveTarget(
                            InvestigationCaseId,
                            "worn_sequence")),
                    Objective(
                        "find_record",
                        "Recover the sluice record",
                        "Recupera il registro della chiusa",
                        QuestObjectiveKind.DiscoverClue,
                        WorldClueInteractable.BuildObjectiveTarget(
                            InvestigationCaseId,
                            "sluice_record")),
                    Objective(
                        "close_case",
                        "Test the final deduction",
                        "Verifica la deduzione finale",
                        QuestObjectiveKind.CompleteInvestigation,
                        InvestigationCaseId)
                },
                rewards,
                true);
            EditorUtility.SetDirty(quest);
            return quest;
        }

        private static QuestObjectiveDefinition Objective(
            string id,
            string english,
            string italian,
            QuestObjectiveKind kind,
            string target)
        {
            var objective = new QuestObjectiveDefinition();
            objective.Configure(
                id,
                english,
                italian,
                1,
                string.Empty,
                kind,
                target);
            return objective;
        }

        private static PuzzleMechanismDefinition Mechanism(
            string id,
            string english,
            string italian,
            int minimum,
            int maximum,
            int initial,
            int solution)
        {
            var mechanism = new PuzzleMechanismDefinition();
            mechanism.Configure(
                id,
                english,
                italian,
                minimum,
                maximum,
                initial,
                solution);
            return mechanism;
        }

        private static void AddQuestToCatalog(QuestDefinition quest)
        {
            QuestCatalog catalog =
                AssetDatabase.LoadAssetAtPath<QuestCatalog>(
                    QuestCatalogPath);
            if (catalog == null)
            {
                throw new MissingReferenceException(
                    "Quest catalog is missing.");
            }
            var definitions = new List<QuestDefinition>();
            for (int i = 0; i < catalog.Quests.Count; i++)
            {
                QuestDefinition existing = catalog.Quests[i];
                if (existing != null && existing != quest)
                {
                    definitions.Add(existing);
                }
            }
            definitions.Add(quest);
            catalog.Configure(definitions);
            EditorUtility.SetDirty(catalog);
        }

        private static void BuildInvestigationPrefab()
        {
            GameObject root = new GameObject(
                "Investigation Board",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(InvestigationView),
                typeof(InvestigationController));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 470;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            InvestigationView view =
                root.GetComponent<InvestigationView>();
            view.canvas = canvas;
            GameObject screen = CreatePanel(
                root.transform,
                "Investigation Screen",
                Vector2.zero,
                Vector2.one,
                Background,
                true);
            view.root = screen;
            view.rootGroup = screen.AddComponent<CanvasGroup>();

            CreatePanel(
                screen.transform,
                "Header Rule",
                new Vector2(0.035f, 0.775f),
                new Vector2(0.965f, 0.778f),
                Gold);
            view.screenTitleText = CreateText(
                screen.transform,
                "Screen Title",
                "INVESTIGATION",
                bodyFont,
                18,
                Cyan,
                TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.93f),
                new Vector2(0.31f, 0.975f));
            view.caseTitleText = CreateText(
                screen.transform,
                "Case Title",
                "The Keepers' Pattern",
                headingFont,
                42,
                PrimaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.855f),
                new Vector2(0.75f, 0.93f));
            view.caseDescriptionText = CreateText(
                screen.transform,
                "Case Description",
                "Case description",
                bodyFont,
                19,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.04f, 0.785f),
                new Vector2(0.76f, 0.855f));
            view.caseStatusText = CreateText(
                screen.transform,
                "Case Status",
                "OPEN CASE",
                bodyFont,
                18,
                Gold,
                TextAnchor.MiddleRight,
                new Vector2(0.76f, 0.865f),
                new Vector2(0.89f, 0.92f));
            view.closeButton = CreateButton(
                screen.transform,
                "Close",
                "Close",
                new Vector2(0.90f, 0.86f),
                new Vector2(0.965f, 0.925f),
                SurfaceLight,
                out view.closeButtonLabel);

            GameObject cluesPanel = CreatePanel(
                screen.transform,
                "Evidence Column",
                new Vector2(0.035f, 0.06f),
                new Vector2(0.31f, 0.75f),
                Surface);
            view.cluesTitleText = CreateText(
                cluesPanel.transform,
                "Evidence Title",
                "EVIDENCE",
                bodyFont,
                22,
                Gold,
                TextAnchor.MiddleLeft,
                new Vector2(0.055f, 0.905f),
                new Vector2(0.94f, 0.985f));
            view.clueScrollRect = CreateScrollArea(
                cluesPanel.transform,
                "Evidence Scroll",
                new Vector2(0.045f, 0.045f),
                new Vector2(0.955f, 0.89f),
                out view.clueContent);
            view.clueTemplate = CreateListTemplate(
                view.clueContent,
                "Evidence Template");

            GameObject detailPanel = CreatePanel(
                screen.transform,
                "Evidence Detail Column",
                new Vector2(0.325f, 0.06f),
                new Vector2(0.62f, 0.75f),
                Surface);
            view.clueDetailTitleText = CreateText(
                detailPanel.transform,
                "Detail Title",
                "EVIDENCE RECORD",
                bodyFont,
                22,
                Gold,
                TextAnchor.MiddleLeft,
                new Vector2(0.055f, 0.905f),
                new Vector2(0.94f, 0.985f));
            CreatePanel(
                detailPanel.transform,
                "Detail Rule",
                new Vector2(0.055f, 0.885f),
                new Vector2(0.945f, 0.889f),
                Cyan);
            view.clueNameText = CreateText(
                detailPanel.transform,
                "Clue Name",
                "Unknown evidence",
                headingFont,
                31,
                PrimaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.055f, 0.77f),
                new Vector2(0.945f, 0.875f));
            view.clueSourceText = CreateText(
                detailPanel.transform,
                "Clue Source",
                "Source unavailable",
                bodyFont,
                17,
                Cyan,
                TextAnchor.UpperLeft,
                new Vector2(0.055f, 0.68f),
                new Vector2(0.945f, 0.77f));
            view.clueDescriptionText = CreateText(
                detailPanel.transform,
                "Clue Description",
                "Evidence description",
                bodyFont,
                21,
                PrimaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.055f, 0.08f),
                new Vector2(0.945f, 0.65f));

            GameObject hypothesisPanel = CreatePanel(
                screen.transform,
                "Deduction Column",
                new Vector2(0.635f, 0.06f),
                new Vector2(0.965f, 0.75f),
                Surface);
            view.hypothesesTitleText = CreateText(
                hypothesisPanel.transform,
                "Deductions Title",
                "DEDUCTIONS",
                bodyFont,
                22,
                Gold,
                TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.905f),
                new Vector2(0.95f, 0.985f));
            view.hypothesesHelpText = CreateText(
                hypothesisPanel.transform,
                "Deductions Help",
                "Gather the required evidence.",
                bodyFont,
                17,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.79f),
                new Vector2(0.95f, 0.895f));
            view.hypothesisScrollRect = CreateScrollArea(
                hypothesisPanel.transform,
                "Deduction Scroll",
                new Vector2(0.04f, 0.20f),
                new Vector2(0.96f, 0.775f),
                out view.hypothesisContent);
            view.hypothesisTemplate = CreateListTemplate(
                view.hypothesisContent,
                "Deduction Template");
            view.feedbackText = CreateText(
                hypothesisPanel.transform,
                "Feedback",
                string.Empty,
                bodyFont,
                17,
                Cyan,
                TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.035f),
                new Vector2(0.95f, 0.18f));

            InvestigationController controller =
                root.GetComponent<InvestigationController>();
            controller.Configure(view, null, null, null, null);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(controller);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                InvestigationPrefabPath);
            Object.DestroyImmediate(root);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Could not save investigation board prefab.");
            }
        }

        private static ScrollRect CreateScrollArea(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out RectTransform content)
        {
            GameObject scrollObject = CreatePanel(
                parent,
                name,
                anchorMin,
                anchorMax,
                new Color(0f, 0f, 0f, 0.16f));
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 30f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewport = CreatePanel(
                scrollObject.transform,
                "Viewport",
                Vector2.zero,
                Vector2.one,
                Color.clear);
            viewport.AddComponent<RectMask2D>();
            RectTransform viewportRect =
                viewport.GetComponent<RectTransform>();
            SetOffsets(viewportRect, 8f, 8f, -8f, -8f);

            GameObject contentObject = new GameObject(
                "Content",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            contentObject.transform.SetParent(viewport.transform, false);
            content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout =
                contentObject.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter =
                contentObject.GetComponent<ContentSizeFitter>();
            fitter.verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = content;
            return scroll;
        }

        private static InvestigationListButtonView CreateListTemplate(
            Transform parent,
            string name)
        {
            GameObject item = CreatePanel(
                parent,
                name,
                Vector2.zero,
                Vector2.one,
                SurfaceLight,
                true);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, 104f);
            LayoutElement layout = item.AddComponent<LayoutElement>();
            layout.preferredHeight = 104f;
            layout.minHeight = 92f;

            InvestigationListButtonView view =
                item.AddComponent<InvestigationListButtonView>();
            view.background = item.GetComponent<Image>();
            view.button = item.AddComponent<Button>();
            view.button.targetGraphic = view.background;
            ColorBlock colors = view.button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor =
                new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor =
                new Color(0.55f, 0.55f, 0.55f, 0.7f);
            colors.fadeDuration = 0.08f;
            view.button.colors = colors;
            GameObject accent = CreatePanel(
                item.transform,
                "Accent",
                Vector2.zero,
                new Vector2(0.018f, 1f),
                Gold);
            view.accent = accent.GetComponent<Image>();
            view.titleText = CreateText(
                item.transform,
                "Title",
                "Entry",
                headingFont,
                22,
                PrimaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.055f, 0.52f),
                new Vector2(0.73f, 0.94f));
            view.subtitleText = CreateText(
                item.transform,
                "Subtitle",
                "Description",
                bodyFont,
                15,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.055f, 0.08f),
                new Vector2(0.78f, 0.52f));
            view.statusText = CreateText(
                item.transform,
                "Status",
                "STATUS",
                bodyFont,
                13,
                Cyan,
                TextAnchor.MiddleRight,
                new Vector2(0.75f, 0.53f),
                new Vector2(0.96f, 0.92f));
            item.SetActive(false);
            return view;
        }

        private static void InstallInGameplay(
            PuzzleDefinition hydraulicPuzzle,
            PuzzleDefinition sequencePuzzle,
            InvestigationCaseDefinition investigation,
            QuestDefinition quest,
            Material stone,
            Material mechanism,
            Material active,
            Material evidence)
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            GameSaveSession saveSession = Find<GameSaveSession>();
            GameProgressSaveComponent progress =
                Find<GameProgressSaveComponent>();
            QuestLogSaveComponent quests = Find<QuestLogSaveComponent>();
            if (saveSession == null || progress == null || quests == null)
            {
                throw new MissingReferenceException(
                    "Gameplay requires save, progress and quest systems.");
            }

            PuzzleStateSaveComponent puzzleState =
                saveSession.GetComponent<PuzzleStateSaveComponent>();
            if (puzzleState == null)
            {
                puzzleState = saveSession.gameObject.AddComponent<
                    PuzzleStateSaveComponent>();
            }
            InvestigationStateSaveComponent investigationState =
                saveSession.GetComponent<
                    InvestigationStateSaveComponent>();
            if (investigationState == null)
            {
                investigationState = saveSession.gameObject.AddComponent<
                    InvestigationStateSaveComponent>();
            }
            EnsureStartingQuest(quests, quest);

            CreateOrUpdateHydraulicWorldPuzzle(
                hydraulicPuzzle,
                puzzleState,
                progress,
                quests,
                saveSession,
                stone,
                mechanism,
                active);
            CreateOrUpdateSequenceWorldPuzzle(
                sequencePuzzle,
                puzzleState,
                progress,
                quests,
                saveSession,
                stone,
                mechanism,
                active);
            CreateOrUpdateClue(
                "Prototype Evidence Channel Geometry",
                new Vector3(-15f, 0f, 4.4f),
                investigation,
                "channel_geometry",
                investigationState,
                quests,
                new StoryConditionSet(),
                evidence);
            CreateOrUpdateClue(
                "Prototype Evidence Worn Sequence",
                new Vector3(-9.5f, 0f, 3.8f),
                investigation,
                "worn_sequence",
                investigationState,
                quests,
                new StoryConditionSet(),
                evidence);
            CreateOrUpdateClue(
                "Prototype Evidence Sluice Record",
                new Vector3(-12f, 0f, 10.2f),
                investigation,
                "sluice_record",
                investigationState,
                quests,
                Condition(
                    StoryConditionKind.PuzzleSolved,
                    HydraulicPuzzleId),
                evidence);
            CreateOrUpdateBoard(investigation, stone, active);
            CreateOrUpdateInvestigationGate(
                investigation,
                stone,
                active);

            EditorUtility.SetDirty(puzzleState);
            EditorUtility.SetDirty(investigationState);
            EditorUtility.SetDirty(quests);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureStartingQuest(
            QuestLogSaveComponent quests,
            QuestDefinition quest)
        {
            if (quests.Catalog != null &&
                quests.Catalog.Find(quest.QuestId) == null)
            {
                quests.Configure(
                    AssetDatabase.LoadAssetAtPath<QuestCatalog>(
                        QuestCatalogPath));
            }
            SerializedObject serialized = new SerializedObject(quests);
            SerializedProperty starting = serialized.FindProperty(
                "startingQuestIds");
            bool exists = false;
            for (int i = 0; i < starting.arraySize; i++)
            {
                if (string.Equals(
                        starting.GetArrayElementAtIndex(i).stringValue,
                        quest.QuestId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                int index = starting.arraySize;
                starting.InsertArrayElementAtIndex(index);
                starting.GetArrayElementAtIndex(index).stringValue =
                    quest.QuestId;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            quests.Configure(quests.Catalog);
        }

        private static void CreateOrUpdateHydraulicWorldPuzzle(
            PuzzleDefinition definition,
            PuzzleStateSaveComponent state,
            GameProgressSaveComponent progress,
            QuestLogSaveComponent quests,
            GameSaveSession saveSession,
            Material stone,
            Material mechanismMaterial,
            Material activeMaterial)
        {
            GameObject root = FindOrCreateRoot(
                "Prototype Hydraulic Puzzle",
                new Vector3(-12f, 0f, 7f));
            WorldPuzzleController controller =
                GetOrAdd<WorldPuzzleController>(root);
            var mechanisms = new List<PuzzleMechanismInteractable>
            {
                CreateOrUpdateMechanism(
                    root.transform,
                    "Western Valve",
                    "valve_a",
                    new Vector3(-2f, 0f, 0f),
                    mechanismMaterial,
                    58f),
                CreateOrUpdateMechanism(
                    root.transform,
                    "Central Valve",
                    "valve_b",
                    new Vector3(0f, 0f, 0f),
                    mechanismMaterial,
                    58f),
                CreateOrUpdateMechanism(
                    root.transform,
                    "Eastern Valve",
                    "valve_c",
                    new Vector3(2f, 0f, 0f),
                    mechanismMaterial,
                    58f)
            };

            Transform gate = FindOrCreatePrimitive(
                root.transform,
                "Closed Sluice",
                PrimitiveType.Cube,
                false);
            gate.localPosition = new Vector3(0f, 1.25f, 2.25f);
            gate.localScale = new Vector3(5.5f, 2.5f, 0.35f);
            SetMaterial(gate, stone);
            BoxCollider blocker = gate.GetComponent<BoxCollider>();
            blocker.isTrigger = false;
            Transform opened = FindOrCreatePrimitive(
                root.transform,
                "Opened Channel",
                PrimitiveType.Cube,
                true);
            opened.localPosition = new Vector3(0f, 0.05f, 2.25f);
            opened.localScale = new Vector3(5.5f, 0.1f, 1f);
            SetMaterial(opened, activeMaterial);
            controller.Configure(
                definition,
                state,
                progress,
                quests,
                saveSession,
                mechanisms,
                gate.gameObject,
                opened.gameObject,
                new Collider[] { blocker });
            EditorUtility.SetDirty(controller);
        }

        private static void CreateOrUpdateSequenceWorldPuzzle(
            PuzzleDefinition definition,
            PuzzleStateSaveComponent state,
            GameProgressSaveComponent progress,
            QuestLogSaveComponent quests,
            GameSaveSession saveSession,
            Material stone,
            Material mechanismMaterial,
            Material activeMaterial)
        {
            GameObject root = FindOrCreateRoot(
                "Prototype Seal Sequence Puzzle",
                new Vector3(-12f, 0f, 0f));
            WorldPuzzleController controller =
                GetOrAdd<WorldPuzzleController>(root);
            var mechanisms = new List<PuzzleMechanismInteractable>
            {
                CreateOrUpdateMechanism(
                    root.transform,
                    "Seal A",
                    "seal_a",
                    new Vector3(-1.8f, 0f, 0f),
                    mechanismMaterial,
                    0f),
                CreateOrUpdateMechanism(
                    root.transform,
                    "Seal B",
                    "seal_b",
                    Vector3.zero,
                    mechanismMaterial,
                    0f),
                CreateOrUpdateMechanism(
                    root.transform,
                    "Seal C",
                    "seal_c",
                    new Vector3(1.8f, 0f, 0f),
                    mechanismMaterial,
                    0f)
            };
            Transform plinth = FindOrCreatePrimitive(
                root.transform,
                "Seal Plinth",
                PrimitiveType.Cube,
                true);
            plinth.localPosition = new Vector3(0f, 0.22f, 0.2f);
            plinth.localScale = new Vector3(5.7f, 0.44f, 1.5f);
            SetMaterial(plinth, stone);
            Transform solved = FindOrCreatePrimitive(
                root.transform,
                "Solved Seal Light",
                PrimitiveType.Cube,
                true);
            solved.localPosition = new Vector3(0f, 0.55f, 0.75f);
            solved.localScale = new Vector3(5f, 0.08f, 0.08f);
            SetMaterial(solved, activeMaterial);
            controller.Configure(
                definition,
                state,
                progress,
                quests,
                saveSession,
                mechanisms,
                plinth.gameObject,
                solved.gameObject,
                Array.Empty<Collider>());
            EditorUtility.SetDirty(controller);
        }

        private static PuzzleMechanismInteractable
            CreateOrUpdateMechanism(
                Transform parent,
                string name,
                string mechanismId,
                Vector3 localPosition,
                Material material,
                float degreesPerState)
        {
            Transform root = FindOrCreateEmpty(parent, name);
            root.localPosition = localPosition;
            root.localRotation = Quaternion.identity;
            BoxCollider collider =
                GetOrAdd<BoxCollider>(root.gameObject);
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 0.8f, 0f);
            collider.size = new Vector3(1.25f, 1.8f, 1.25f);
            Transform pedestal = FindOrCreatePrimitive(
                root,
                "Pedestal",
                PrimitiveType.Cylinder,
                true);
            pedestal.localPosition = new Vector3(0f, 0.35f, 0f);
            pedestal.localScale = new Vector3(0.55f, 0.35f, 0.55f);
            SetMaterial(pedestal, material);
            Transform moving = FindOrCreatePrimitive(
                root,
                "Moving Part",
                PrimitiveType.Cube,
                true);
            moving.localPosition = new Vector3(0f, 0.95f, 0f);
            moving.localScale = new Vector3(0.85f, 0.16f, 0.24f);
            SetMaterial(moving, material);
            PuzzleMechanismInteractable interactable =
                GetOrAdd<PuzzleMechanismInteractable>(root.gameObject);
            interactable.Configure(
                null,
                mechanismId,
                root,
                moving,
                Vector3.zero,
                Vector3.up,
                degreesPerState,
                Array.Empty<GameObject>(),
                new Collider[] { collider });
            EditorUtility.SetDirty(interactable);
            return interactable;
        }

        private static void CreateOrUpdateClue(
            string objectName,
            Vector3 position,
            InvestigationCaseDefinition investigation,
            string clueId,
            InvestigationStateSaveComponent state,
            QuestLogSaveComponent quests,
            StoryConditionSet conditions,
            Material material)
        {
            GameObject root = FindOrCreateRoot(objectName, position);
            SphereCollider collider = GetOrAdd<SphereCollider>(root);
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 0.75f, 0f);
            collider.radius = 1f;
            Transform visual = FindOrCreatePrimitive(
                root.transform,
                "Evidence Trace",
                PrimitiveType.Cube,
                true);
            visual.localPosition = new Vector3(0f, 0.75f, 0f);
            visual.localScale = new Vector3(0.55f, 0.18f, 0.55f);
            visual.localRotation = Quaternion.Euler(0f, 35f, 8f);
            SetMaterial(visual, material);
            WorldClueInteractable clue =
                GetOrAdd<WorldClueInteractable>(root);
            clue.Configure(
                investigation,
                clueId,
                state,
                quests,
                conditions,
                root.transform,
                visual.gameObject,
                new Collider[] { collider },
                true,
                true);
            EditorUtility.SetDirty(clue);
        }

        private static void CreateOrUpdateBoard(
            InvestigationCaseDefinition investigation,
            Material stone,
            Material active)
        {
            GameObject root = FindOrCreateRoot(
                "Prototype Investigation Board",
                new Vector3(-9.5f, 0f, 11.8f));
            BoxCollider collider = GetOrAdd<BoxCollider>(root);
            collider.isTrigger = true;
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(2.8f, 2.4f, 1.8f);
            Transform support = FindOrCreatePrimitive(
                root.transform,
                "Stone Board",
                PrimitiveType.Cube,
                true);
            support.localPosition = new Vector3(0f, 1.15f, 0f);
            support.localScale = new Vector3(2.2f, 1.55f, 0.18f);
            SetMaterial(support, stone);
            Transform trace = FindOrCreatePrimitive(
                root.transform,
                "Board Trace",
                PrimitiveType.Cube,
                true);
            trace.localPosition = new Vector3(0f, 1.15f, -0.12f);
            trace.localScale = new Vector3(1.6f, 0.06f, 0.04f);
            SetMaterial(trace, active);
            WorldInvestigationBoardInteractable board =
                GetOrAdd<WorldInvestigationBoardInteractable>(root);
            board.Configure(
                investigation,
                new StoryConditionSet(),
                root.transform);
            EditorUtility.SetDirty(board);
        }

        private static void CreateOrUpdateInvestigationGate(
            InvestigationCaseDefinition investigation,
            Material stone,
            Material active)
        {
            GameObject root = FindOrCreateRoot(
                "Prototype Investigation Gate",
                new Vector3(-12f, 0f, 14.5f));
            Transform locked = FindOrCreateEmpty(
                root.transform,
                "Locked Gate Visual");
            Transform barrier = FindOrCreatePrimitive(
                locked,
                "Stone Barrier",
                PrimitiveType.Cube,
                false);
            barrier.localPosition = new Vector3(0f, 1.2f, 0f);
            barrier.localScale = new Vector3(5.2f, 2.4f, 0.35f);
            SetMaterial(barrier, stone);
            BoxCollider blocker = barrier.GetComponent<BoxCollider>();
            blocker.isTrigger = false;
            Transform opened = FindOrCreateEmpty(
                root.transform,
                "Opened Gate Visual");
            Transform threshold = FindOrCreatePrimitive(
                opened,
                "Opened Threshold",
                PrimitiveType.Cube,
                true);
            threshold.localPosition = new Vector3(0f, 0.05f, 0f);
            threshold.localScale = new Vector3(5.2f, 0.1f, 0.8f);
            SetMaterial(threshold, active);
            Transform inscription = FindOrCreatePrimitive(
                root.transform,
                "Gate Inscription",
                PrimitiveType.Cube,
                false);
            inscription.localPosition = new Vector3(0f, 1f, -0.25f);
            inscription.localScale = new Vector3(0.6f, 0.45f, 0.08f);
            SetMaterial(inscription, stone);
            BoxCollider interactionCollider =
                inscription.GetComponent<BoxCollider>();
            interactionCollider.isTrigger = true;
            interactionCollider.size = new Vector3(7f, 5f, 12f);

            StoryRouteGateInteractable gate =
                GetOrAdd<StoryRouteGateInteractable>(root);
            gate.Configure(
                "prototype_investigation_gate",
                Text(
                    "gate.investigation.name",
                    "keeper's archive",
                    "archivio dei custodi"),
                Text(
                    "gate.investigation.locked",
                    "The archive answers only to a conclusion supported by every trace.",
                    "L'archivio risponde soltanto a una conclusione sostenuta da ogni traccia."),
                Condition(
                    StoryConditionKind.InvestigationCompleted,
                    investigation.CaseId),
                inscription,
                locked.gameObject,
                opened.gameObject,
                new Collider[] { blocker },
                new Collider[] { interactionCollider });
            EditorUtility.SetDirty(gate);
        }

        private static StoryConditionSet Condition(
            StoryConditionKind kind,
            string key,
            string secondaryKey = "")
        {
            var condition = new StoryCondition();
            condition.Configure(kind, key, secondaryKey);
            var set = new StoryConditionSet();
            set.Configure(
                StoryConditionMatchMode.All,
                new[] { condition });
            return set;
        }

        private static LocalizedGameText Text(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedGameText();
            text.Configure(
                key,
                english,
                italian,
                "UI_Investigation");
            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            out Text labelText)
        {
            GameObject buttonObject = CreatePanel(
                parent,
                name,
                anchorMin,
                anchorMax,
                color,
                true);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor =
                new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            labelText = CreateText(
                buttonObject.transform,
                "Label",
                label,
                bodyFont,
                17,
                PrimaryText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one);
            return button;
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            bool raycastTarget = false)
        {
            GameObject panel = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return panel;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string value,
            Font font,
            int fontSize,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject textObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect =
                textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, fontSize - 7);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private static void SetOffsets(
            RectTransform rect,
            float left,
            float bottom,
            float right,
            float top)
        {
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static GameObject FindOrCreateRoot(
            string name,
            Vector3 position)
        {
            GameObject root = GameObject.Find(name);
            if (root == null)
            {
                root = new GameObject(name);
                root.transform.position = position;
            }
            return root;
        }

        private static Transform FindOrCreateEmpty(
            Transform parent,
            string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }
            GameObject childObject = new GameObject(name);
            childObject.transform.SetParent(parent, false);
            return childObject.transform;
        }

        private static Transform FindOrCreatePrimitive(
            Transform parent,
            string name,
            PrimitiveType primitive,
            bool removeCollider)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                GameObject childObject =
                    GameObject.CreatePrimitive(primitive);
                childObject.name = name;
                childObject.transform.SetParent(parent, false);
                child = childObject.transform;
            }
            if (removeCollider)
            {
                Collider collider = child.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }
            return child;
        }

        private static void SetMaterial(
            Transform target,
            Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static T GetOrAdd<T>(GameObject target)
            where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null
                ? component
                : target.AddComponent<T>();
        }

        private static T Find<T>() where T : Object
        {
            return Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static Material CreateOrUpdateMaterial(
            string path,
            Color color,
            float emissionMultiplier)
        {
            EnsureFolder("Assets", "Materials");
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader =
                    Shader.Find("Universal Render Pipeline/Lit") ??
                    Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_EmissionColor"))
            {
                if (emissionMultiplier > 0f)
                {
                    material.EnableKeyword("_EMISSION");
                }
                material.SetColor(
                    "_EmissionColor",
                    color * emissionMultiplier);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T LoadOrCreateAsset<T>(string path)
            where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureDataFolders()
        {
            EnsureFolder("Assets/GameData", "Puzzles");
            EnsureFolder("Assets/GameData", "Investigations");
            EnsureFolder("Assets/Resources", "UI");
        }

        private static void CreateOrUpdateLocalization()
        {
            SetStringTableEntries(
                "UI_Puzzle",
                new Dictionary<string, LocalizedPair>
                {
                    ["puzzle.unavailable"] = Pair(
                        "This mechanism is unavailable.",
                        "Questo meccanismo non \u00e8 disponibile."),
                    ["puzzle.already_solved"] = Pair(
                        "The mechanism has already settled.",
                        "Il meccanismo si \u00e8 gi\u00e0 stabilizzato."),
                    ["puzzle.adjusted"] = Pair(
                        "{0}: position {1}.",
                        "{0}: posizione {1}."),
                    ["puzzle.sequence_mistake"] = Pair(
                        "The sequence breaks and resets.",
                        "La sequenza si interrompe e si azzera."),
                    ["puzzle.sequence_progress"] = Pair(
                        "Sequence {0} of {1}.",
                        "Sequenza {0} di {1}."),
                    ["puzzle.solved"] = Pair(
                        "Puzzle solved.",
                        "Enigma risolto."),
                    ["mechanism.press"] = Pair(
                        "Press {0}",
                        "Premi {0}"),
                    ["mechanism.adjust"] = Pair(
                        "Adjust {0}",
                        "Regola {0}"),
                    ["mechanism.valve_a.name"] = Pair(
                        "western valve",
                        "valvola occidentale"),
                    ["mechanism.valve_b.name"] = Pair(
                        "central valve",
                        "valvola centrale"),
                    ["mechanism.valve_c.name"] = Pair(
                        "eastern valve",
                        "valvola orientale"),
                    ["mechanism.seal_a.name"] = Pair(
                        "seal A",
                        "sigillo A"),
                    ["mechanism.seal_b.name"] = Pair(
                        "seal B",
                        "sigillo B"),
                    ["mechanism.seal_c.name"] = Pair(
                        "seal C",
                        "sigillo C"),
                    ["puzzle." + HydraulicPuzzleId + ".name"] = Pair(
                        "The Balanced Channels",
                        "I canali in equilibrio"),
                    ["puzzle." + HydraulicPuzzleId +
                        ".description"] = Pair(
                        "Align the three sluice valves until the carved channels carry an even flow.",
                        "Allinea le tre valvole finch\u00e9 i canali incisi trasportano un flusso equilibrato."),
                    ["puzzle." + HydraulicPuzzleId + ".success"] = Pair(
                        "The channels answer in unison. The sluice opens.",
                        "I canali rispondono all'unisono. La chiusa si apre."),
                    ["puzzle." + HydraulicPuzzleId + ".mistake"] = Pair(
                        "The water recoils through the wrong channel.",
                        "L'acqua rifluisce nel canale errato."),
                    ["puzzle." + SequencePuzzleId + ".name"] = Pair(
                        "The Three Seals",
                        "I tre sigilli"),
                    ["puzzle." + SequencePuzzleId +
                        ".description"] = Pair(
                        "Read the wear on the stone and press the seals in their old order.",
                        "Leggi l'usura della pietra e premi i sigilli nel loro antico ordine."),
                    ["puzzle." + SequencePuzzleId + ".success"] = Pair(
                        "The three seals remain lit.",
                        "I tre sigilli rimangono accesi."),
                    ["puzzle." + SequencePuzzleId + ".mistake"] = Pair(
                        "The pattern fades. The sequence must begin again.",
                        "Il disegno svanisce. La sequenza deve ricominciare.")
                });

            SetStringTableEntries(
                "UI_Investigation",
                new Dictionary<string, LocalizedPair>
                {
                    ["board.title"] = Pair(
                        "Investigation",
                        "Indagine"),
                    ["board.clues"] = Pair("Evidence", "Indizi"),
                    ["board.clue_detail"] = Pair(
                        "Evidence record",
                        "Scheda indizio"),
                    ["board.hypotheses"] = Pair(
                        "Deductions",
                        "Deduzioni"),
                    ["board.hypothesis_help"] = Pair(
                        "Gather the required evidence before testing a deduction.",
                        "Raccogli gli indizi richiesti prima di verificare una deduzione."),
                    ["board.review_help"] = Pair(
                        "Review the evidence gathered for this case.",
                        "Rivedi gli indizi raccolti per questo caso."),
                    ["board.close"] = Pair("Close", "Chiudi"),
                    ["board.inspect"] = Pair(
                        "Review {0}",
                        "Esamina {0}"),
                    ["board.unavailable"] = Pair(
                        "The investigation cannot be reviewed now.",
                        "Non puoi consultare l'indagine in questo momento."),
                    ["case.open"] = Pair("OPEN CASE", "CASO APERTO"),
                    ["case.completed"] = Pair(
                        "CASE CLOSED",
                        "CASO CHIUSO"),
                    ["clue.unknown"] = Pair(
                        "Unknown evidence",
                        "Indizio sconosciuto"),
                    ["clue.searching"] = Pair(
                        "Not yet discovered",
                        "Non ancora scoperto"),
                    ["clue.found"] = Pair("FOUND", "TROVATO"),
                    ["clue.source"] = Pair(
                        "Source: {0}",
                        "Fonte: {0}"),
                    ["clue.source_unknown"] = Pair(
                        "Source unavailable",
                        "Fonte non disponibile"),
                    ["clue.detail_unknown"] = Pair(
                        "Explore the area and interact with anything that may preserve a trace.",
                        "Esplora l'area e interagisci con ci\u00f2 che potrebbe conservare una traccia."),
                    ["clue.inspect"] = Pair(
                        "Examine {0}",
                        "Esamina {0}"),
                    ["clue.unavailable"] = Pair(
                        "There is nothing more to learn here.",
                        "Qui non c'\u00e8 altro da scoprire."),
                    ["clue.discovered"] = Pair(
                        "Evidence added: {0}",
                        "Indizio aggiunto: {0}"),
                    ["hypothesis.confirmed"] = Pair(
                        "CONFIRMED",
                        "CONFERMATA"),
                    ["hypothesis.dismissed"] = Pair(
                        "DISMISSED",
                        "SCARTATA"),
                    ["hypothesis.rejected"] = Pair(
                        "REJECTED",
                        "RESPINTA"),
                    ["hypothesis.ready"] = Pair("TEST", "VERIFICA"),
                    ["hypothesis.locked"] = Pair(
                        "MORE EVIDENCE",
                        "SERVONO INDIZI"),
                    ["case." + InvestigationCaseId + ".name"] = Pair(
                        "The Keepers' Pattern",
                        "Il disegno dei custodi"),
                    ["case." + InvestigationCaseId +
                        ".description"] = Pair(
                        "Reconstruct why the keepers carved channels and seals into the old hydraulic chamber.",
                        "Ricostruisci perch\u00e9 i custodi incisero canali e sigilli nella vecchia camera idraulica."),
                    ["clue.channel_geometry.name"] = Pair(
                        "Channel geometry",
                        "Geometria dei canali"),
                    ["clue.channel_geometry.description"] = Pair(
                        "The channels narrow toward the center. Their shape regulates pressure rather than marking rank.",
                        "I canali si restringono verso il centro. La loro forma regola la pressione, non indica un rango."),
                    ["clue.channel_geometry.source"] = Pair(
                        "Carved basin",
                        "Vasca incisa"),
                    ["clue.worn_sequence.name"] = Pair(
                        "Worn seal sequence",
                        "Sequenza dei sigilli usurati"),
                    ["clue.worn_sequence.description"] = Pair(
                        "The second seal is deeply worn, followed by the first and then the third.",
                        "Il secondo sigillo \u00e8 molto usurato, seguito dal primo e poi dal terzo."),
                    ["clue.worn_sequence.source"] = Pair(
                        "Keeper's plinth",
                        "Basamento del custode"),
                    ["clue.sluice_record.name"] = Pair(
                        "Sluice maintenance record",
                        "Registro di manutenzione della chiusa"),
                    ["clue.sluice_record.description"] = Pair(
                        "A scratched note records three valve positions: high, middle, high.",
                        "Una nota incisa registra tre posizioni: alta, media, alta."),
                    ["clue.sluice_record.source"] = Pair(
                        "Opened sluice chamber",
                        "Camera della chiusa aperta"),
                    ["hypothesis." + WrongHypothesisId + ".name"] = Pair(
                        "A ceremonial command",
                        "Un comando cerimoniale"),
                    ["hypothesis." + WrongHypothesisId +
                        ".statement"] = Pair(
                        "The marks establish a sacred hierarchy among the keepers.",
                        "I segni stabiliscono una gerarchia sacra tra i custodi."),
                    ["hypothesis." + WrongHypothesisId +
                        ".feedback"] = Pair(
                        "The wear and channel depth contradict a purely ceremonial use.",
                        "L'usura e la profondit\u00e0 dei canali contraddicono un uso soltanto cerimoniale."),
                    ["hypothesis." + CorrectHypothesisId + ".name"] = Pair(
                        "Geometry, not command",
                        "Geometria, non comando"),
                    ["hypothesis." + CorrectHypothesisId +
                        ".statement"] = Pair(
                        "The sequence is a maintenance procedure: geometry controls the flow and the seals preserve its operating order.",
                        "La sequenza \u00e8 una procedura di manutenzione: la geometria controlla il flusso e i sigilli ne conservano l'ordine operativo."),
                    ["hypothesis." + CorrectHypothesisId +
                        ".feedback"] = Pair(
                        "The evidence agrees. The keepers recorded a hydraulic procedure, not a ritual command.",
                        "Gli indizi concordano. I custodi registrarono una procedura idraulica, non un comando rituale."),
                    ["gate.investigation.name"] = Pair(
                        "keeper's archive",
                        "archivio dei custodi"),
                    ["gate.investigation.locked"] = Pair(
                        "The archive answers only to a conclusion supported by every trace.",
                        "L'archivio risponde soltanto a una conclusione sostenuta da ogni traccia.")
                });
        }

        private static void SetStringTableEntries(
            string collectionName,
            IReadOnlyDictionary<string, LocalizedPair> entries)
        {
            StringTableCollection collection =
                LocalizationEditorSettings.GetStringTableCollection(
                    collectionName);
            if (collection == null)
            {
                string directory =
                    "Assets/Localization/Tables/" + collectionName;
                EnsureFolder(
                    "Assets/Localization/Tables",
                    collectionName);
                collection = LocalizationEditorSettings
                    .CreateStringTableCollection(
                        collectionName,
                        directory);
            }
            SetTableEntries(
                collection.GetTable("en") as StringTable,
                entries,
                false);
            SetTableEntries(
                collection.GetTable("it") as StringTable,
                entries,
                true);
        }

        private static void SetTableEntries(
            StringTable table,
            IReadOnlyDictionary<string, LocalizedPair> entries,
            bool italian)
        {
            if (table == null)
            {
                throw new MissingReferenceException(
                    "Puzzle localization table is missing.");
            }
            foreach (KeyValuePair<string, LocalizedPair> pair in entries)
            {
                StringTableEntry entry = table.GetEntry(pair.Key);
                string value = italian
                    ? pair.Value.Italian
                    : pair.Value.English;
                if (entry == null)
                {
                    table.AddEntry(pair.Key, value);
                }
                else
                {
                    entry.Value = value;
                }
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
        }

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
        }

        private static void EnsureFolder(
            string parent,
            string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private readonly struct LocalizedPair
        {
            public LocalizedPair(string english, string italian)
            {
                English = english;
                Italian = italian;
            }

            public string English { get; }
            public string Italian { get; }
        }
    }
}
