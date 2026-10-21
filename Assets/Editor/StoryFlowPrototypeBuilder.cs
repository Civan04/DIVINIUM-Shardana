using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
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
    public static class StoryFlowPrototypeBuilder
    {
        public const string PrototypeSequenceId =
            "prototype_route_opening";
        public const string PrototypeChapterId =
            "prototype_chapter";
        public const string PrototypeUnlockFlag =
            "prototype.story.route_open";
        public const string PrototypeArrivalId =
            "prototype_story_route_return";

        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string StoryDataFolder =
            "Assets/GameData/Story";
        private const string SlideshowFolder =
            StoryDataFolder + "/Slideshows";
        private const string SequenceFolder =
            StoryDataFolder + "/Sequences";
        private const string ChapterFolder =
            StoryDataFolder + "/Chapters";
        private const string SlideshowPath =
            SlideshowFolder + "/PrototypeRouteOpening.asset";
        private const string SequencePath =
            SequenceFolder + "/PrototypeRouteOpening.asset";
        private const string ChapterPath =
            ChapterFolder + "/PrototypeChapter.asset";
        private const string PrefabPath =
            "Assets/Resources/UI/NarrativeSlideshow.prefab";
        private const string BackgroundSpritePath =
            "Assets/Dialogue/Prototype/Art/ShardMemoryBackground.png";
        private const string HeadingFontPath =
            "Assets/Fonts/Alegreya/static/Alegreya-Medium.ttf";
        private const string BodyFontPath =
            "Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf";
        private const string BeaconMaterialPath =
            "Assets/Materials/PrototypeStoryBeacon.mat";
        private const string GateMaterialPath =
            "Assets/Materials/PrototypeStoryGate.mat";

        private static readonly Color Background =
            new Color(0.003f, 0.005f, 0.008f, 1f);
        private static readonly Color Surface =
            new Color(0.018f, 0.025f, 0.032f, 0.94f);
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
            "DIVINIUM/Gameplay/Rebuild Story Flow Prototype")]
        public static void Rebuild()
        {
            LoadRequiredAssets();
            EnsureDataFolders();
            CreateOrUpdateLocalization();

            NarrativeSlideshowDefinition slideshow =
                CreateOrUpdateSlideshow();
            StorySequenceDefinition sequence =
                CreateOrUpdateSequence(slideshow);
            StoryChapterDefinition chapter =
                CreateOrUpdateChapter(sequence);
            BuildSlideshowPrefab();

            Material beaconMaterial = CreateOrUpdateMaterial(
                BeaconMaterialPath,
                new Color(0.04f, 0.62f, 0.66f, 1f),
                2f);
            Material gateMaterial = CreateOrUpdateMaterial(
                GateMaterialPath,
                new Color(0.18f, 0.19f, 0.2f, 1f),
                0.08f);
            InstallInGameplay(
                chapter,
                sequence,
                beaconMaterial,
                gateMaterial);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Story flow prototype rebuilt in Gameplay.");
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
                    "Story slideshow fonts are missing.");
            }
            if (AssetDatabase.LoadAssetAtPath<Sprite>(
                    BackgroundSpritePath) == null)
            {
                throw new MissingReferenceException(
                    "Prototype story background is missing.");
            }
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdateSlideshow()
        {
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(
                    SlideshowPath);
            Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(
                BackgroundSpritePath);

            var firstSlide = new NarrativeSlide();
            firstSlide.Configure(
                background,
                StoryText(
                    "prototype.slide.first.title",
                    "A Name Beneath the Stone",
                    "Un nome sotto la pietra"),
                StoryText(
                    "prototype.slide.first.body",
                    "The erased inscription answers with a shard of memory. The sealed route once carried those whose names were forbidden.",
                    "L'iscrizione cancellata risponde con un frammento di memoria. Il percorso sigillato un tempo accoglieva coloro i cui nomi erano proibiti."),
                0.15f);
            var secondSlide = new NarrativeSlide();
            secondSlide.Configure(
                background,
                StoryText(
                    "prototype.slide.second.title",
                    "The Route Remembers",
                    "Il percorso ricorda"),
                StoryText(
                    "prototype.slide.second.body",
                    "Metal yields beyond the chamber. A passage opens, and the day settles toward sunset.",
                    "Il metallo cede oltre la camera. Un passaggio si apre e il giorno volge verso il tramonto."),
                0.15f);
            slideshow.Configure(
                "prototype_route_memory",
                true,
                new[] { firstSlide, secondSlide });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static StorySequenceDefinition CreateOrUpdateSequence(
            NarrativeSlideshowDefinition slideshow)
        {
            StorySequenceDefinition sequence =
                LoadOrCreateAsset<StorySequenceDefinition>(
                    SequencePath);
            sequence.Configure(
                PrototypeSequenceId,
                StoryText(
                    "prototype.sequence.name",
                    "the sealed memory",
                    "la memoria sigillata"),
                new StoryConditionSet(),
                false,
                slideshow,
                new[] { PrototypeUnlockFlag },
                Array.Empty<StoryQuestStateEffect>(),
                "prototype_day_02",
                true,
                TimeOfDayPhase.Sunset,
                StoryWeatherEffect.NoChange,
                string.Empty,
                string.Empty,
                false);
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        private static StoryChapterDefinition CreateOrUpdateChapter(
            StorySequenceDefinition sequence)
        {
            StoryChapterDefinition chapter =
                LoadOrCreateAsset<StoryChapterDefinition>(ChapterPath);
            chapter.Configure(
                PrototypeChapterId,
                1,
                StoryText(
                    "prototype.chapter.name",
                    "Chapter I - Echoes in Stone",
                    "Capitolo I - Echi nella pietra"),
                StoryText(
                    "prototype.chapter.description",
                    "A configurable prototype chapter for narrative progression.",
                    "Un capitolo prototipo configurabile per la progressione narrativa."),
                new[] { sequence });
            EditorUtility.SetDirty(chapter);
            return chapter;
        }

        private static void BuildSlideshowPrefab()
        {
            GameObject root = new GameObject(
                "Narrative Slideshow",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(NarrativeSlideshowView),
                typeof(NarrativeSlideshowController));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 475;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            NarrativeSlideshowView view =
                root.GetComponent<NarrativeSlideshowView>();
            GameObject overlay = CreatePanel(
                root.transform,
                "Slideshow Screen",
                Vector2.zero,
                Vector2.one,
                Background);
            view.root = overlay;
            view.canvas = canvas;
            view.rootGroup = overlay.AddComponent<CanvasGroup>();

            GameObject slideContent = CreateEmptyRect(
                overlay.transform,
                "Slide Content",
                Vector2.zero,
                Vector2.one);
            view.slideGroup = slideContent.AddComponent<CanvasGroup>();

            GameObject backgroundObject = CreatePanel(
                slideContent.transform,
                "Narrative Image",
                Vector2.zero,
                Vector2.one,
                Color.white);
            view.backgroundImage =
                backgroundObject.GetComponent<Image>();
            view.backgroundImage.preserveAspect = true;
            view.backgroundImage.raycastTarget = false;

            CreatePanel(
                slideContent.transform,
                "Image Veil",
                Vector2.zero,
                Vector2.one,
                new Color(0.002f, 0.005f, 0.008f, 0.48f));
            GameObject textBand = CreatePanel(
                slideContent.transform,
                "Text Band",
                new Vector2(0f, 0f),
                new Vector2(1f, 0.38f),
                Surface);
            view.subtitleBackground = textBand.GetComponent<Image>();
            CreatePanel(
                slideContent.transform,
                "Gold Rule",
                new Vector2(0.08f, 0.375f),
                new Vector2(0.49f, 0.38f),
                Gold);
            CreatePanel(
                slideContent.transform,
                "Cyan Rule",
                new Vector2(0.51f, 0.375f),
                new Vector2(0.92f, 0.38f),
                Cyan);

            view.chapterText = CreateText(
                slideContent.transform,
                "Chapter",
                "Chapter I - Echoes in Stone",
                bodyFont,
                18,
                Gold,
                TextAnchor.MiddleLeft,
                new Vector2(0.1f, 0.305f),
                new Vector2(0.72f, 0.36f));
            view.titleText = CreateText(
                slideContent.transform,
                "Title",
                "A Name Beneath the Stone",
                headingFont,
                42,
                PrimaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.1f, 0.225f),
                new Vector2(0.74f, 0.31f));
            view.bodyText = CreateText(
                slideContent.transform,
                "Body",
                "Narrative body",
                bodyFont,
                22,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.1f, 0.075f),
                new Vector2(0.7f, 0.225f));
            view.progressText = CreateText(
                slideContent.transform,
                "Progress",
                "1 / 2",
                bodyFont,
                17,
                SecondaryText,
                TextAnchor.MiddleRight,
                new Vector2(0.76f, 0.31f),
                new Vector2(0.9f, 0.36f));

            view.skipButton = CreateButton(
                overlay.transform,
                "Skip",
                "Skip",
                new Vector2(0.72f, 0.085f),
                new Vector2(0.81f, 0.145f),
                out Text skipLabel);
            view.skipLabel = skipLabel;
            view.continueButton = CreateButton(
                overlay.transform,
                "Continue",
                "Next",
                new Vector2(0.82f, 0.085f),
                new Vector2(0.9f, 0.145f),
                out Text continueLabel);
            view.continueLabel = continueLabel;

            view.compactLayout = new[]
            {
                Compact(view.backgroundImage, 0f, .6f, 1f, 1f),
                Compact(view.subtitleBackground, 0f, 0f, 1f, .6f),
                Compact(slideContent.transform.Find("Gold Rule"), .06f, .595f, .49f, .6f),
                Compact(slideContent.transform.Find("Cyan Rule"), .51f, .595f, .94f, .6f),
                Compact(view.chapterText, .06f, .51f, .82f, .575f),
                Compact(view.progressText, .84f, .51f, .94f, .575f),
                Compact(view.titleText, .06f, .425f, .94f, .505f),
                Compact(view.bodyText, .06f, .145f, .94f, .415f),
                Compact(view.skipButton, .55f, .035f, .72f, .115f),
                Compact(view.continueButton, .75f, .035f, .94f, .115f)
            };

            root.GetComponent<NarrativeSlideshowController>()
                .Configure(view, 0.28f, 0.18f);
            PrologueMusicBuilder.ConfigurePlayer(root);
            overlay.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath);
            Object.DestroyImmediate(root);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Could not save narrative slideshow prefab.");
            }
        }

        private static NarrativeSlideshowView.CompactLayoutElement Compact(
            Component component, float left, float bottom, float right, float top)
        {
            return new NarrativeSlideshowView.CompactLayoutElement
            {
                target = component.transform as RectTransform,
                anchorMin = new Vector2(left, bottom),
                anchorMax = new Vector2(right, top)
            };
        }

        private static void InstallInGameplay(
            StoryChapterDefinition chapter,
            StorySequenceDefinition sequence,
            Material beaconMaterial,
            Material gateMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            GameSaveSession saveSession = Find<GameSaveSession>();
            GameProgressSaveComponent progress =
                Find<GameProgressSaveComponent>();
            QuestLogSaveComponent quests = Find<QuestLogSaveComponent>();
            WorldEnvironmentController environment =
                Find<WorldEnvironmentController>();
            MapSystemController mapSystem = Find<MapSystemController>();
            PlayerMotor playerMotor = Find<PlayerMotor>();
            if (saveSession == null || progress == null ||
                quests == null || environment == null ||
                mapSystem == null || playerMotor == null)
            {
                throw new MissingReferenceException(
                    "Gameplay requires save, progress, quests, world, map and player systems.");
            }

            StoryFlowStateSaveComponent state =
                saveSession.GetComponent<
                    StoryFlowStateSaveComponent>();
            if (state == null)
            {
                state = saveSession.gameObject.AddComponent<
                    StoryFlowStateSaveComponent>();
            }
            SceneArrivalCoordinator arrivalCoordinator =
                saveSession.GetComponent<SceneArrivalCoordinator>();
            if (arrivalCoordinator == null)
            {
                arrivalCoordinator = saveSession.gameObject
                    .AddComponent<SceneArrivalCoordinator>();
            }
            arrivalCoordinator.Configure(
                playerMotor.transform,
                progress,
                mapSystem,
                saveSession,
                true);

            GameObject flowObject = GameObject.Find("Story Flow");
            if (flowObject == null)
            {
                flowObject = new GameObject("Story Flow");
            }
            StoryFlowController storyFlow =
                flowObject.GetComponent<StoryFlowController>();
            if (storyFlow == null)
            {
                storyFlow = flowObject.AddComponent<
                    StoryFlowController>();
            }
            storyFlow.Configure(
                new[] { chapter },
                state,
                progress,
                quests,
                environment,
                saveSession);

            CreateOrUpdateSequenceBeacon(
                sequence,
                storyFlow,
                beaconMaterial);
            StoryConditionSet routeCondition =
                CreateFlagCondition(PrototypeUnlockFlag);
            CreateOrUpdateGate(routeCondition, gateMaterial);
            CreateOrUpdateArrival();
            CreateOrUpdateExit(routeCondition, saveSession);

            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(arrivalCoordinator);
            EditorUtility.SetDirty(storyFlow);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static StorySequenceInteractable
            CreateOrUpdateSequenceBeacon(
                StorySequenceDefinition sequence,
                StoryFlowController storyFlow,
                Material beaconMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Story Memory");
            if (root == null)
            {
                root = new GameObject("Prototype Story Memory");
                root.transform.position = new Vector3(10f, 0f, 9f);
            }

            SphereCollider trigger = root.GetComponent<SphereCollider>();
            if (trigger == null)
            {
                trigger = root.AddComponent<SphereCollider>();
            }
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.radius = 1.15f;

            Transform visual = FindOrCreatePrimitive(
                root.transform,
                "Memory Shard",
                PrimitiveType.Capsule,
                true);
            visual.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.localScale = new Vector3(0.25f, 0.72f, 0.25f);
            visual.localRotation = Quaternion.Euler(0f, 0f, 12f);
            SetMaterial(visual, beaconMaterial);

            StorySequenceInteractable interactable =
                root.GetComponent<StorySequenceInteractable>();
            if (interactable == null)
            {
                interactable = root.AddComponent<
                    StorySequenceInteractable>();
            }
            interactable.Configure(
                sequence,
                storyFlow,
                root.transform,
                visual.gameObject,
                new Collider[] { trigger });
            EditorUtility.SetDirty(interactable);
            return interactable;
        }

        private static StoryRouteGateInteractable CreateOrUpdateGate(
            StoryConditionSet routeCondition,
            Material gateMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Story Route Gate");
            if (root == null)
            {
                root = new GameObject("Prototype Story Route Gate");
                root.transform.position = new Vector3(10f, 0f, 13f);
            }

            Transform lockedVisual = FindOrCreateEmpty(
                root.transform,
                "Locked Gate Visual");
            Transform barrier = FindOrCreatePrimitive(
                lockedVisual,
                "Sealed Barrier",
                PrimitiveType.Cube,
                false);
            barrier.localPosition = new Vector3(0f, 1.15f, 0f);
            barrier.localScale = new Vector3(4.8f, 2.3f, 0.28f);
            SetMaterial(barrier, gateMaterial);
            BoxCollider blocker = barrier.GetComponent<BoxCollider>();
            blocker.isTrigger = false;

            Transform interactionPoint = FindOrCreatePrimitive(
                root.transform,
                "Gate Inscription",
                PrimitiveType.Cube,
                false);
            interactionPoint.localPosition =
                new Vector3(0f, 1.05f, -0.22f);
            interactionPoint.localScale =
                new Vector3(0.55f, 0.35f, 0.08f);
            SetMaterial(interactionPoint, gateMaterial);
            BoxCollider interactionCollider =
                interactionPoint.GetComponent<BoxCollider>();
            interactionCollider.isTrigger = true;
            interactionCollider.size = new Vector3(8f, 6f, 12f);

            Transform openedVisual = FindOrCreateEmpty(
                root.transform,
                "Opened Gate Visual");
            Transform threshold = FindOrCreatePrimitive(
                openedVisual,
                "Open Threshold",
                PrimitiveType.Cube,
                true);
            threshold.localPosition = new Vector3(0f, 0.04f, 0f);
            threshold.localScale = new Vector3(4.8f, 0.08f, 0.7f);
            SetMaterial(threshold, gateMaterial);

            StoryRouteGateInteractable gate =
                root.GetComponent<StoryRouteGateInteractable>();
            if (gate == null)
            {
                gate = root.AddComponent<
                    StoryRouteGateInteractable>();
            }
            gate.Configure(
                "prototype_story_route_gate",
                StoryText(
                    "prototype.gate.name",
                    "Sealed Story Gate",
                    "Cancello narrativo sigillato"),
                StoryText(
                    "prototype.gate.locked",
                    "The metal bears the same erased name. A memory must answer before the route opens.",
                    "Il metallo porta lo stesso nome cancellato. Una memoria deve rispondere prima che il percorso si apra."),
                routeCondition,
                interactionPoint,
                lockedVisual.gameObject,
                openedVisual.gameObject,
                new Collider[] { blocker },
                new Collider[] { interactionCollider });
            EditorUtility.SetDirty(gate);
            return gate;
        }

        private static void CreateOrUpdateArrival()
        {
            GameObject root = GameObject.Find(
                "Prototype Story Route Arrival");
            if (root == null)
            {
                root = new GameObject(
                    "Prototype Story Route Arrival");
                root.transform.position =
                    new Vector3(10f, 0f, 11.3f);
                root.transform.rotation =
                    Quaternion.Euler(0f, 180f, 0f);
            }
            SceneArrivalPoint arrival =
                root.GetComponent<SceneArrivalPoint>();
            if (arrival == null)
            {
                arrival = root.AddComponent<SceneArrivalPoint>();
            }
            arrival.Configure(
                PrototypeArrivalId,
                StoryText(
                    "prototype.arrival.location",
                    "Story Route",
                    "Percorso narrativo"));
            EditorUtility.SetDirty(arrival);
        }

        private static void CreateOrUpdateExit(
            StoryConditionSet routeCondition,
            GameSaveSession saveSession)
        {
            GameObject root = GameObject.Find(
                "Prototype Story Route Exit");
            if (root == null)
            {
                root = new GameObject(
                    "Prototype Story Route Exit");
                root.transform.position =
                    new Vector3(10f, 0f, 15.3f);
            }
            BoxCollider trigger = root.GetComponent<BoxCollider>();
            if (trigger == null)
            {
                trigger = root.AddComponent<BoxCollider>();
            }
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(3.2f, 2.4f, 2.2f);

            StorySceneExitInteractable exit =
                root.GetComponent<StorySceneExitInteractable>();
            if (exit == null)
            {
                exit = root.AddComponent<
                    StorySceneExitInteractable>();
            }
            exit.Configure(
                "prototype_story_route_exit",
                StoryText(
                    "prototype.exit.name",
                    "the reopened passage",
                    "il passaggio riaperto"),
                StoryText(
                    "prototype.exit.locked",
                    "The passage has not remembered you yet.",
                    "Il passaggio non si ricorda ancora di te."),
                routeCondition,
                "CheatRoom",
                PrototypeArrivalId,
                true,
                root.transform,
                saveSession);
            EditorUtility.SetDirty(exit);
        }

        private static StoryConditionSet CreateFlagCondition(
            string flag)
        {
            var condition = new StoryCondition();
            condition.Configure(
                StoryConditionKind.ProgressFlag,
                flag);
            var set = new StoryConditionSet();
            set.Configure(
                StoryConditionMatchMode.All,
                new[] { condition });
            return set;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out Text labelText)
        {
            GameObject buttonObject = CreatePanel(
                parent,
                name,
                anchorMin,
                anchorMax,
                Surface);
            buttonObject.GetComponent<Image>().raycastTarget = true;
            Button button = buttonObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor =
                new Color(1.4f, 1.4f, 1.4f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor =
                new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.disabledColor =
                new Color(0.35f, 0.35f, 0.35f, 0.65f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            CreatePanel(
                buttonObject.transform,
                "Accent",
                Vector2.zero,
                new Vector2(0.018f, 1f),
                Cyan);
            labelText = CreateText(
                buttonObject.transform,
                "Label",
                label,
                bodyFont,
                19,
                PrimaryText,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one);
            return button;
        }

        private static GameObject CreateEmptyRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject child = new GameObject(
                name,
                typeof(RectTransform));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return child;
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color)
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
            image.raycastTarget = false;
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
            text.resizeTextMinSize = Mathf.Max(13, fontSize - 7);
            text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false;
            return text;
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
            var childObject = new GameObject(name);
            childObject.transform.SetParent(parent, false);
            return childObject.transform;
        }

        private static Transform FindOrCreatePrimitive(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            bool removeCollider)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                GameObject childObject =
                    GameObject.CreatePrimitive(primitiveType);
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

        private static T Find<T>() where T : Object
        {
            return Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static LocalizedGameText StoryText(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedGameText();
            text.Configure(key, english, italian, "UI_Story");
            return text;
        }

        private static void EnsureDataFolders()
        {
            EnsureFolder("Assets/GameData", "Story");
            EnsureFolder(StoryDataFolder, "Slideshows");
            EnsureFolder(StoryDataFolder, "Sequences");
            EnsureFolder(StoryDataFolder, "Chapters");
        }

        private static void CreateOrUpdateLocalization()
        {
            SetStringTableEntries(
                "UI_Story",
                new Dictionary<string, LocalizedPair>
                {
                    ["slideshow.continue"] = Pair("Next", "Avanti"),
                    ["slideshow.finish"] = Pair("Continue", "Continua"),
                    ["slideshow.skip"] = Pair("Skip", "Salta"),
                    ["sequence.begin"] = Pair("Witness {0}", "Osserva {0}"),
                    ["sequence.unavailable"] = Pair(
                        "This story moment is not available yet.",
                        "Questo momento della storia non e ancora disponibile."),
                    ["gate.inspect"] = Pair("Inspect {0}", "Esamina {0}"),
                    ["gate.locked"] = Pair(
                        "This route is still closed.",
                        "Questo percorso e ancora chiuso."),
                    ["exit.travel"] = Pair("Travel to {0}", "Vai a {0}"),
                    ["exit.inspect"] = Pair("Inspect {0}", "Esamina {0}"),
                    ["exit.locked"] = Pair(
                        "The way forward is still closed.",
                        "Il passaggio e ancora chiuso."),
                    ["exit.unavailable"] = Pair(
                        "The destination is currently unavailable.",
                        "La destinazione non e disponibile al momento."),
                    ["exit.loading"] = Pair(
                        "Travelling to {0}...",
                        "Viaggio verso {0}..."),
                    ["prototype.chapter.name"] = Pair(
                        "Chapter I - Echoes in Stone",
                        "Capitolo I - Echi nella pietra"),
                    ["prototype.chapter.description"] = Pair(
                        "A configurable prototype chapter for narrative progression.",
                        "Un capitolo prototipo configurabile per la progressione narrativa."),
                    ["prototype.sequence.name"] = Pair(
                        "the sealed memory",
                        "la memoria sigillata"),
                    ["prototype.slide.first.title"] = Pair(
                        "A Name Beneath the Stone",
                        "Un nome sotto la pietra"),
                    ["prototype.slide.first.body"] = Pair(
                        "The erased inscription answers with a shard of memory. The sealed route once carried those whose names were forbidden.",
                        "L'iscrizione cancellata risponde con un frammento di memoria. Il percorso sigillato un tempo accoglieva coloro i cui nomi erano proibiti."),
                    ["prototype.slide.second.title"] = Pair(
                        "The Route Remembers",
                        "Il percorso ricorda"),
                    ["prototype.slide.second.body"] = Pair(
                        "Metal yields beyond the chamber. A passage opens, and the day settles toward sunset.",
                        "Il metallo cede oltre la camera. Un passaggio si apre e il giorno volge verso il tramonto."),
                    ["prototype.gate.name"] = Pair(
                        "Sealed Story Gate",
                        "Cancello narrativo sigillato"),
                    ["prototype.gate.locked"] = Pair(
                        "The metal bears the same erased name. A memory must answer before the route opens.",
                        "Il metallo porta lo stesso nome cancellato. Una memoria deve rispondere prima che il percorso si apra."),
                    ["prototype.exit.name"] = Pair(
                        "the reopened passage",
                        "il passaggio riaperto"),
                    ["prototype.exit.locked"] = Pair(
                        "The passage has not remembered you yet.",
                        "Il passaggio non si ricorda ancora di te."),
                    ["prototype.arrival.location"] = Pair(
                        "Story Route",
                        "Percorso narrativo")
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
                    "Story localization table is missing.");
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
