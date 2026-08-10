using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneContentBuilder
    {
        public const string ChapterId = "gf01_escape_from_atlantis";
        public const string QuestId = "gf01_escape_from_atlantis";
        public const string PrologueSequenceId = "gf01_prologue";
        public const string CellsSequenceId = "gf01_cells_to_arena";
        public const string PactSequenceId = "gf01_arena_pact";
        public const string ArenaFallSequenceId =
            "gf01_arena_pact_and_fall";
        public const string VeinsExitSequenceId = "gf01_veins_exit";
        public const string OrdealEncounterId = "gf01_ordeal";
        public const string VeinsEncounterId = "gf01_veins_patrol";
        public const string VeinsPuzzleId = "gf01_veins_flow";
        public const string JonahIntroductionDialogueId =
            "gf01_jonah_introduction";
        public const string SaDomuEveningDialogueId =
            "gf01_sa_domu_evening";
        public const string EyeOfTheAbyssTechniqueId =
            "kaelo.eye_of_the_abyss";

        public const string CellsSceneName = "Chapter01_Cells";
        public const string ArenaSceneName = "Chapter01_Arena";
        public const string VeinsSceneName = "Chapter01_Veins";
        public const string SaDomuSceneName = "Chapter01_SaDomu";

        private const string CheatRoomTemplateScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string MainMenuScenePath =
            "Assets/Scenes/MainMenu.unity";
        private const string SceneFolder =
            "Assets/Scenes/Story/Chapter01";
        private const string CellsScenePath =
            SceneFolder + "/" + CellsSceneName + ".unity";
        private const string ArenaScenePath =
            SceneFolder + "/" + ArenaSceneName + ".unity";
        private const string VeinsScenePath =
            SceneFolder + "/" + VeinsSceneName + ".unity";
        private const string SaDomuScenePath =
            SceneFolder + "/" + SaDomuSceneName + ".unity";

        private const string StoryFolder =
            "Assets/GameData/Story/Chapter01";
        private const string SlideshowFolder =
            StoryFolder + "/Slideshows";
        private const string SequenceFolder =
            StoryFolder + "/Sequences";
        private const string ChapterPath =
            StoryFolder + "/Chapter01_EscapeFromAtlantis.asset";
        private const string DialogueFolder =
            "Assets/Dialogue/Chapter01";
        private const string ProfileFolder =
            DialogueFolder + "/Profiles";
        private const string DialogueDataFolder =
            DialogueFolder + "/Data";
        private const string QuestPath =
            "Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset";
        private const string QuestCatalogPath =
            "Assets/GameData/Quests/QuestCatalog.asset";
        private const string CombatCatalogPath =
            "Assets/GameData/Combat/CombatContentCatalog.asset";
        private const string OrdealEncounterPath =
            "Assets/GameData/Combat/Encounters/gf01_ordeal.asset";
        private const string VeinsEncounterPath =
            "Assets/GameData/Combat/Encounters/gf01_veins_patrol.asset";
        private const string OrdealWarriorPath =
            "Assets/GameData/Combat/Enemies/ordeal_warrior.asset";
        private const string ConcordGuardPath =
            "Assets/GameData/Combat/Enemies/concord_guard.asset";
        private const string PressureRegulatorPath =
            "Assets/GameData/Combat/Enemies/pressure_regulator.asset";
        private const string PuzzlePath =
            "Assets/GameData/Puzzles/Chapter01/gf01_veins_flow.asset";
        private const string DayPath =
            "Assets/World/Story/Chapter01/StoryDay_Escape.asset";
        private const string ClearWeatherPath =
            "Assets/World/Prototype/Weather/Weather_Clear.asset";
        private const string BackgroundSpritePath =
            "Assets/Dialogue/Prototype/Art/ShardMemoryBackground.png";
        private const string MapFolder =
            "Assets/Mapping/Story/Chapter01";
        private const string MaterialFolder =
            "Assets/Materials/Chapter01";
        private const string GeneratedRootName =
            "Chapter 01 - Generated Content";

        private static readonly string[] CellObjectiveIds =
        {
            "gf01_cell_wall",
            "gf01_cell_bowl",
            "gf01_cell_chains",
            "gf01_neighboring_cell"
        };

        private sealed class ContentData
        {
            public StoryChapterDefinition chapter;
            public StorySequenceDefinition prologue;
            public StorySequenceDefinition cellsDeparture;
            public StorySequenceDefinition pact;
            public StorySequenceDefinition arenaFall;
            public StorySequenceDefinition veinsExit;
            public QuestDefinition quest;
            public EncounterDefinition ordealEncounter;
            public EncounterDefinition veinsEncounter;
            public PuzzleDefinition veinsPuzzle;
            public DialogueSpeakerProfile kaelo;
            public DialogueSpeakerProfile jonah;
            public DialogueAsset jonahIntroduction;
            public DialogueAsset jonahRepeat;
            public DialogueAsset saDomuEvening;
            public DialogueAsset saDomuRepeat;
            public StoryDayDefinition storyDay;
            public MapAreaDefinition cellsMap;
            public MapAreaDefinition arenaMap;
            public MapAreaDefinition veinsMap;
            public MapAreaDefinition saDomuMap;
        }

        private sealed class MaterialSet
        {
            public Material stone;
            public Material bronze;
            public Material abyss;
            public Material water;
            public Material wood;
            public Material cloth;
            public Material enemy;
            public Material accent;
        }

        private sealed class SceneContext
        {
            public Scene scene;
            public GameObject generatedRoot;
            public PlayerMotor player;
            public GameSaveSession saveSession;
            public GameProgressSaveComponent progress;
            public QuestLogSaveComponent quests;
            public PartyRosterComponent party;
            public InventorySaveComponent inventory;
            public ExplorationStateSaveComponent exploration;
            public PuzzleStateSaveComponent puzzles;
            public StoryFlowStateSaveComponent storyState;
            public StoryFlowController storyFlow;
            public SceneArrivalCoordinator arrivals;
            public MapSystemController map;
            public CombatController combat;
            public WorldEnvironmentController environment;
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

        [MenuItem("DIVINIUM/Content/Rebuild Chapter I Greybox")]
        public static void Rebuild()
        {
            EnsureFolders();
            ContentData data = CreateOrUpdateData();
            MaterialSet materials = CreateOrUpdateMaterials();

            // New assets need stable GUIDs before they become prefab
            // instance overrides inside the generated scenes.
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(
                ImportAssetOptions.ForceSynchronousImport);

            BuildCellsScene(data, materials);
            BuildArenaScene(data, materials);
            BuildVeinsScene(data, materials);
            BuildSaDomuScene(data, materials);
            CreateOrUpdateLocalization(data);
            ConfigureMainMenuEntryPoint();
            RegisterBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Chapter I greybox rebuilt: Cells, Arena, Veins and Sa domu.");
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

        private static ContentData CreateOrUpdateData()
        {
            Sprite background = RequireAsset<Sprite>(
                BackgroundSpritePath);
            StoryDayDefinition storyDay = CreateOrUpdateStoryDay();
            QuestDefinition quest = CreateOrUpdateQuest();
            EncounterDefinition ordeal = CreateOrUpdateEncounter(
                OrdealEncounterPath,
                OrdealEncounterId,
                "The Ordeal",
                "L'Ordalia",
                "Kaelo faces the Ordeal Warrior in the fixed ritual arena.",
                "Kaelo affronta il Guerriero dell'Ordalia nell'arena rituale.",
                "Ritual Stone",
                "Pietra rituale",
                new[]
                {
                    EnemyEntry(
                        RequireAsset<EnemyDefinition>(OrdealWarriorPath),
                        1)
                },
                false,
                0f,
                1101);
            EncounterDefinition veins = CreateOrUpdateEncounter(
                VeinsEncounterPath,
                VeinsEncounterId,
                "Veins Patrol",
                "Pattuglia delle Vene",
                "A human guard advances beside an angelic pressure construct.",
                "Una guardia umana avanza accanto a un costrutto angelico di pressione.",
                "Deep Pressure",
                "Pressione profonda",
                new[]
                {
                    EnemyEntry(
                        RequireAsset<EnemyDefinition>(ConcordGuardPath),
                        1),
                    EnemyEntry(
                        RequireAsset<EnemyDefinition>(PressureRegulatorPath),
                        1)
                },
                true,
                0.7f,
                1102);
            AddEncountersToCatalog(ordeal, veins);

            PuzzleDefinition puzzle = CreateOrUpdatePuzzle();
            DialogueSpeakerProfile kaelo = CreateOrUpdateSpeaker(
                ProfileFolder + "/Kaelo.asset",
                "kaelo",
                true,
                "Kaelo",
                "Kaelo");
            DialogueSpeakerProfile jonah = CreateOrUpdateSpeaker(
                ProfileFolder + "/Jonah.asset",
                "jonah",
                false,
                "Jonah",
                "Jonah");
            DialogueAsset jonahIntroduction =
                CreateOrUpdateJonahIntroduction(kaelo, jonah);
            DialogueAsset jonahRepeat = CreateSimpleDialogue(
                DialogueDataFolder + "/JonahVeinsRepeat.asset",
                "gf01_jonah_veins_repeat",
                kaelo,
                jonah,
                "gf01.jonah.repeat.01",
                "The water is shifting again. We should keep moving.",
                "L'acqua si sta muovendo di nuovo. Dobbiamo continuare.");
            DialogueAsset saDomuEvening =
                CreateOrUpdateSaDomuEvening(kaelo, jonah);
            DialogueAsset saDomuRepeat = CreateSimpleDialogue(
                DialogueDataFolder + "/SaDomuRepeat.asset",
                "gf01_sa_domu_repeat",
                kaelo,
                jonah,
                "gf01.sa_domu.repeat.01",
                "For tonight, this place is enough. Tomorrow the road will be open.",
                "Per stanotte questo posto basta. Domani la strada sarà aperta.");

            NarrativeSlideshowDefinition prologueSlides =
                CreateOrUpdatePrologueSlideshow(background);
            NarrativeSlideshowDefinition cellsSlides =
                CreateOrUpdateTransitionSlideshow(
                    SlideshowFolder + "/CellsDeparture.asset",
                    "gf01_cells_departure",
                    background,
                    "gf01.cells_departure.title",
                    "Footsteps Beyond the Door",
                    "Passi oltre la porta",
                    "The lock yields only when the guards arrive. Kaelo is taken from the cells toward the Arena.",
                    "La serratura cede solo quando arrivano le guardie. Kaelo viene condotto dalle celle verso l'Arena.");
            NarrativeSlideshowDefinition pactSlides =
                CreateOrUpdatePactSlideshow(background);
            NarrativeSlideshowDefinition arenaFallSlides =
                CreateOrUpdateArenaFallSlideshow(background);
            NarrativeSlideshowDefinition exitSlides =
                CreateOrUpdateVeinsExitSlideshow(background);

            StorySequenceDefinition prologue = CreateOrUpdateSequence(
                SequenceFolder + "/Prologue.asset",
                PrologueSequenceId,
                "the price chosen by others",
                "il prezzo scelto dagli altri",
                new StoryConditionSet(),
                prologueSlides,
                Array.Empty<string>(),
                storyDay.DayId,
                false,
                TimeOfDayPhase.Night,
                string.Empty,
                string.Empty);
            StorySequenceDefinition cellsDeparture = CreateOrUpdateSequence(
                SequenceFolder + "/CellsDeparture.asset",
                CellsSequenceId,
                "the door of the Nameless",
                "la porta dei Senza Nome",
                Conditions(
                    Condition(
                        StoryConditionKind.StorySequenceCompleted,
                        PrologueSequenceId),
                    Condition(
                        StoryConditionKind.PointOfInterestDiscovered,
                        "gf01_cell_wall"),
                    Condition(
                        StoryConditionKind.PointOfInterestDiscovered,
                        "gf01_cell_bowl"),
                    Condition(
                        StoryConditionKind.PointOfInterestDiscovered,
                        "gf01_cell_chains"),
                    Condition(
                        StoryConditionKind.PointOfInterestDiscovered,
                        "gf01_neighboring_cell")),
                cellsSlides,
                Array.Empty<string>(),
                string.Empty,
                false,
                TimeOfDayPhase.Night,
                ArenaSceneName,
                "arena_entry");
            StorySequenceDefinition pact = CreateOrUpdateSequence(
                SequenceFolder + "/ArenaPact.asset",
                PactSequenceId,
                "the anonymous Pact",
                "il Patto anonimo",
                new StoryConditionSet(),
                pactSlides,
                new[] { GameProgressFlags.PactActive },
                string.Empty,
                false,
                TimeOfDayPhase.Night,
                string.Empty,
                string.Empty,
                false);
            StorySequenceDefinition arenaFall = CreateOrUpdateSequence(
                SequenceFolder + "/ArenaPactAndFall.asset",
                ArenaFallSequenceId,
                "the breach beneath the Arena",
                "il varco sotto l'Arena",
                Conditions(
                    Condition(
                        StoryConditionKind.ProgressFlag,
                        GameProgressFlags.PactActive),
                    Condition(
                        StoryConditionKind.EncounterDefeated,
                        "gf01_arena_ordeal")),
                arenaFallSlides,
                Array.Empty<string>(),
                string.Empty,
                false,
                TimeOfDayPhase.Night,
                VeinsSceneName,
                "veins_entry");
            StorySequenceDefinition veinsExit = CreateOrUpdateSequence(
                SequenceFolder + "/VeinsExit.asset",
                VeinsExitSequenceId,
                "the mouths of the Veins",
                "le Bocche delle Vene",
                Conditions(
                    Condition(
                        StoryConditionKind.ProgressFlag,
                        GameProgressFlags.JonahJoined),
                    Condition(
                        StoryConditionKind.EncounterDefeated,
                        "gf01_veins_patrol"),
                    Condition(
                        StoryConditionKind.PuzzleSolved,
                        VeinsPuzzleId)),
                exitSlides,
                new[]
                {
                    GameProgressFlags.VeinsCleared,
                    GameProgressFlags.LogoShown
                },
                string.Empty,
                true,
                TimeOfDayPhase.Dawn,
                SaDomuSceneName,
                "sa_domu_entry");

            StoryChapterDefinition chapter =
                LoadOrCreateAsset<StoryChapterDefinition>(ChapterPath);
            chapter.Configure(
                ChapterId,
                1,
                StoryText(
                    "gf01.chapter.name",
                    "Chapter I - Escape from Atlantis",
                    "Capitolo I - Fuga da Atlantide"),
                StoryText(
                    "gf01.chapter.description",
                    "Kaelo escapes the price chosen for him and reaches the first home he can choose.",
                    "Kaelo fugge dal prezzo scelto per lui e raggiunge la prima casa che può scegliere."),
                new[]
                {
                    prologue,
                    cellsDeparture,
                    pact,
                    arenaFall,
                    veinsExit
                });
            EditorUtility.SetDirty(chapter);

            return new ContentData
            {
                chapter = chapter,
                prologue = prologue,
                cellsDeparture = cellsDeparture,
                pact = pact,
                arenaFall = arenaFall,
                veinsExit = veinsExit,
                quest = quest,
                ordealEncounter = ordeal,
                veinsEncounter = veins,
                veinsPuzzle = puzzle,
                kaelo = kaelo,
                jonah = jonah,
                jonahIntroduction = jonahIntroduction,
                jonahRepeat = jonahRepeat,
                saDomuEvening = saDomuEvening,
                saDomuRepeat = saDomuRepeat,
                storyDay = storyDay,
                cellsMap = CreateOrUpdateMap(
                    MapFolder + "/MapArea_Chapter01_Cells.asset",
                    "chapter01_cells",
                    "Cells of the Nameless",
                    "Celle dei Senza Nome",
                    "A sealed prison beneath Atlantis.",
                    "Una prigione sigillata sotto Atlantide.",
                    new Bounds(Vector3.zero, new Vector3(16f, 8f, 20f)),
                    6f,
                    new Color(0.015f, 0.02f, 0.028f, 1f)),
                arenaMap = CreateOrUpdateMap(
                    MapFolder + "/MapArea_Chapter01_Arena.asset",
                    "chapter01_arena",
                    "Arena of the Ordeal",
                    "Arena dell'Ordalia",
                    "The ritual ground where a human life becomes public order.",
                    "Il luogo rituale in cui una vita umana diventa ordine pubblico.",
                    new Bounds(Vector3.zero, new Vector3(24f, 8f, 24f)),
                    8f,
                    new Color(0.035f, 0.025f, 0.02f, 1f)),
                veinsMap = CreateOrUpdateMap(
                    MapFolder + "/MapArea_Chapter01_Veins.asset",
                    "chapter01_veins",
                    "Veins of Atlantis",
                    "Vene di Atlantide",
                    "Deep channels that carry water and pressure beneath the city.",
                    "Canali profondi che portano acqua e pressione sotto la città.",
                    new Bounds(Vector3.zero, new Vector3(20f, 8f, 48f)),
                    8f,
                    new Color(0.008f, 0.025f, 0.05f, 1f)),
                saDomuMap = CreateOrUpdateMap(
                    MapFolder + "/MapArea_Chapter01_SaDomu.asset",
                    "chapter01_sa_domu",
                    "Sa domu de Mari Ermi",
                    "Sa domu de Mari Ermi",
                    "An abandoned fisher house that asks no price for staying.",
                    "Una casa di pescatori abbandonata che non chiede un prezzo per restare.",
                    new Bounds(Vector3.zero, new Vector3(32f, 8f, 26f)),
                    9f,
                    new Color(0.025f, 0.055f, 0.065f, 1f))
            };
        }

        private static StoryDayDefinition CreateOrUpdateStoryDay()
        {
            StoryDayDefinition day =
                LoadOrCreateAsset<StoryDayDefinition>(DayPath);
            day.Configure(
                "gf01_escape_day",
                1,
                WorldText(
                    "day.gf01_escape",
                    "The First Escape",
                    "La prima fuga"),
                TimeOfDayPhase.Night,
                DailyWeatherSelection.Fixed,
                RequireAsset<WeatherProfile>(ClearWeatherPath));
            EditorUtility.SetDirty(day);
            return day;
        }

        private static QuestDefinition CreateOrUpdateQuest()
        {
            var objectives = new List<QuestObjectiveDefinition>
            {
                Objective(
                    CellObjectiveIds[0],
                    "Examine the interrupted names carved into the cell wall.",
                    "Esamina i nomi interrotti incisi sul muro della cella.",
                    QuestObjectiveKind.Interaction,
                    "gf01_cell_wall"),
                Objective(
                    CellObjectiveIds[1],
                    "Examine the worn bowl left by a previous prisoner.",
                    "Esamina la ciotola consumata lasciata da un prigioniero precedente.",
                    QuestObjectiveKind.Interaction,
                    "gf01_cell_bowl"),
                Objective(
                    CellObjectiveIds[2],
                    "Examine the chains fixed to the floor.",
                    "Esamina le catene fissate al pavimento.",
                    QuestObjectiveKind.Interaction,
                    "gf01_cell_chains"),
                Objective(
                    CellObjectiveIds[3],
                    "Listen for the unidentified prisoner in the neighboring cell.",
                    "Ascolta il prigioniero non identificato nella cella vicina.",
                    QuestObjectiveKind.Interaction,
                    "gf01_neighboring_cell"),
                Objective(
                    "gf01_defeat_ordeal",
                    "Survive the Ordeal Warrior's trial.",
                    "Sopravvivi alla prova del Guerriero dell'Ordalia.",
                    QuestObjectiveKind.CompleteEncounter,
                    OrdealEncounterId),
                Objective(
                    "gf01_accept_pact",
                    "Survive the Arena and witness the anonymous Pact.",
                    "Sopravvivi all'Arena e assisti al Patto anonimo.",
                    QuestObjectiveKind.CompleteStorySequence,
                    ArenaFallSequenceId),
                Objective(
                    "gf01_meet_jonah",
                    "Meet the prisoner who escaped into the Veins.",
                    "Incontra il prigioniero fuggito nelle Vene.",
                    QuestObjectiveKind.CompleteDialogue,
                    JonahIntroductionDialogueId),
                Objective(
                    "gf01_clear_patrol",
                    "Defeat the patrol blocking the lower channels.",
                    "Sconfiggi la pattuglia che blocca i canali inferiori.",
                    QuestObjectiveKind.CompleteEncounter,
                    VeinsEncounterId),
                Objective(
                    "gf01_balance_flows",
                    "Align the three currents and open the final channel.",
                    "Allinea le tre correnti e apri il canale finale.",
                    QuestObjectiveKind.SolvePuzzle,
                    VeinsPuzzleId),
                Objective(
                    "gf01_leave_veins",
                    "Open the final dam and leave the Veins.",
                    "Apri la diga finale e lascia le Vene.",
                    QuestObjectiveKind.CompleteStorySequence,
                    VeinsExitSequenceId),
                Objective(
                    "gf01_first_evening",
                    "Share the first evening at Sa domu.",
                    "Condividi la prima sera a Sa domu.",
                    QuestObjectiveKind.CompleteDialogue,
                    SaDomuEveningDialogueId)
            };
            var rewards = new QuestRewardDefinition();
            rewards.Configure(
                0,
                0f,
                0,
                Array.Empty<QuestItemReward>());
            QuestDefinition quest =
                LoadOrCreateAsset<QuestDefinition>(QuestPath);
            quest.Configure(
                QuestId,
                QuestCategory.Main,
                "Escape from Atlantis",
                "Fuga da Atlantide",
                "Escape the sentence imposed by Atlantis and find a place chosen freely.",
                "Fuggi dalla condanna imposta da Atlantide e trova un luogo scelto liberamente.",
                "Atlantis",
                "Atlantide",
                1,
                objectives,
                rewards,
                true);
            EditorUtility.SetDirty(quest);
            AddQuestToCatalog(quest);
            return quest;
        }

        private static PuzzleDefinition CreateOrUpdatePuzzle()
        {
            PuzzleDefinition puzzle =
                LoadOrCreateAsset<PuzzleDefinition>(PuzzlePath);
            puzzle.Configure(
                VeinsPuzzleId,
                "The Three Currents",
                "Le tre correnti",
                "Turn the channel discs until the pressure crosses all three branches.",
                "Ruota i dischi dei canali finché la pressione attraversa tutti e tre i rami.",
                PuzzleSolutionMode.StateConfiguration,
                new[]
                {
                    Mechanism("western_current", "Western Current", "Corrente occidentale", 0, 2, 0, 1),
                    Mechanism("central_current", "Central Current", "Corrente centrale", 0, 2, 0, 2),
                    Mechanism("eastern_current", "Eastern Current", "Corrente orientale", 0, 2, 0, 1)
                },
                Array.Empty<string>(),
                true,
                true,
                "The three currents meet. The final channel opens.",
                "Le tre correnti si incontrano. Il canale finale si apre.",
                "The pressure disperses before reaching the gate.",
                "La pressione si disperde prima di raggiungere la paratia.",
                Array.Empty<string>(),
                string.Empty,
                true);
            EditorUtility.SetDirty(puzzle);
            return puzzle;
        }

        private static DialogueSpeakerProfile CreateOrUpdateSpeaker(
            string path,
            string speakerId,
            bool protagonist,
            string englishName,
            string italianName)
        {
            DialogueSpeakerProfile profile =
                LoadOrCreateAsset<DialogueSpeakerProfile>(path);
            profile.Configure(
                speakerId,
                protagonist,
                DialogueText(
                    "speaker." + speakerId,
                    englishName,
                    italianName));
            profile.ConfigurePortraits(
                null,
                null,
                null,
                null,
                null,
                null);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static DialogueAsset CreateOrUpdateJonahIntroduction(
            DialogueSpeakerProfile kaelo,
            DialogueSpeakerProfile jonah)
        {
            DialogueAsset dialogue =
                LoadOrCreateAsset<DialogueAsset>(
                    DialogueDataFolder +
                    "/JonahIntroduction.asset");
            var start = LineNode(
                "start",
                jonah,
                "gf01.jonah.introduction.01",
                "You were in the next cell. Jonah. Save the questions until the water stops trying to close this passage.",
                "Eri nella cella accanto. Jonah. Conserva le domande finché l'acqua non smette di chiudere questo passaggio.",
                "warning");
            var warning = LineNode(
                "warning",
                jonah,
                "gf01.jonah.introduction.02",
                "Atlantis knows we are below it. Follow the pressure, not the light.",
                "Atlantide sa che siamo sotto di lei. Segui la pressione, non la luce.",
                "end");
            var end = EndNode(
                new DialogueEventData
                {
                    eventId = "gf01.jonah_joined.flag",
                    execution = DialogueEventExecution.OncePerSave,
                    type = DialogueEventType.UnlockFlag,
                    key = GameProgressFlags.JonahJoined
                },
                new DialogueEventData
                {
                    eventId = "gf01.jonah_joined.party",
                    execution = DialogueEventExecution.OncePerSave,
                    type = DialogueEventType.RecruitPartyMember,
                    key = "jonah",
                    amount = 1
                });
            dialogue.Configure(
                JonahIntroductionDialogueId,
                DialoguePresentationMode.Standard,
                kaelo,
                null,
                "start",
                new List<DialogueNodeData> { start, warning, end });
            EditorUtility.SetDirty(dialogue);
            return dialogue;
        }

        private static DialogueAsset CreateOrUpdateSaDomuEvening(
            DialogueSpeakerProfile kaelo,
            DialogueSpeakerProfile jonah)
        {
            DialogueAsset dialogue =
                LoadOrCreateAsset<DialogueAsset>(
                    DialogueDataFolder + "/SaDomuEvening.asset");
            var first = LineNode(
                "start",
                jonah,
                "gf01.sa_domu.evening.01",
                "Atlantis gave you a place only after deciding what your life was worth.",
                "Atlantide ti ha dato un posto solo dopo aver deciso quanto valeva la tua vita.",
                "second");
            var second = LineNode(
                "second",
                jonah,
                "gf01.sa_domu.evening.02",
                "This house is smaller, colder and ours only because we chose to remain.",
                "Questa casa è più piccola, più fredda ed è nostra solo perché abbiamo scelto di restare.",
                "third");
            var third = LineNode(
                "third",
                jonah,
                "gf01.sa_domu.evening.03",
                "At first light the flock should move. The road to Salinas will be open.",
                "Alla prima luce il gregge dovrebbe muoversi. La strada per Salinas sarà aperta.",
                "end");
            var end = EndNode(
                new DialogueEventData
                {
                    eventId = "gf01.sa_domu_found",
                    execution = DialogueEventExecution.OncePerSave,
                    type = DialogueEventType.UnlockFlag,
                    key = GameProgressFlags.SaDomuFound
                },
                new DialogueEventData
                {
                    eventId = "gf01.salinas_route_open",
                    execution = DialogueEventExecution.OncePerSave,
                    type = DialogueEventType.UnlockFlag,
                    key = GameProgressFlags.SalinasRouteOpen
                });
            dialogue.Configure(
                SaDomuEveningDialogueId,
                DialoguePresentationMode.Standard,
                kaelo,
                null,
                "start",
                new List<DialogueNodeData>
                {
                    first,
                    second,
                    third,
                    end
                });
            EditorUtility.SetDirty(dialogue);
            return dialogue;
        }

        private static DialogueAsset CreateSimpleDialogue(
            string path,
            string conversationId,
            DialogueSpeakerProfile protagonist,
            DialogueSpeakerProfile speaker,
            string textKey,
            string english,
            string italian)
        {
            DialogueAsset dialogue =
                LoadOrCreateAsset<DialogueAsset>(path);
            dialogue.Configure(
                conversationId,
                DialoguePresentationMode.Standard,
                protagonist,
                null,
                "start",
                new List<DialogueNodeData>
                {
                    LineNode(
                        "start",
                        speaker,
                        textKey,
                        english,
                        italian,
                        "end"),
                    EndNode()
                });
            EditorUtility.SetDirty(dialogue);
            return dialogue;
        }

        private static DialogueNodeData LineNode(
            string nodeId,
            DialogueSpeakerProfile speaker,
            string textKey,
            string english,
            string italian,
            string nextNodeId)
        {
            return new DialogueNodeData
            {
                nodeId = nodeId,
                type = DialogueNodeType.Line,
                speaker = speaker,
                text = DialogueText(textKey, english, italian),
                speakerEmotion = DialogueEmotion.Neutral,
                protagonistEmotion = DialogueEmotion.Neutral,
                autoAdvanceDelay = 2.2f,
                nextNodeId = nextNodeId,
                choices = new List<DialogueChoiceData>(),
                events = new List<DialogueEventData>()
            };
        }

        private static DialogueNodeData EndNode(
            params DialogueEventData[] events)
        {
            return new DialogueNodeData
            {
                nodeId = "end",
                type = DialogueNodeType.End,
                choices = new List<DialogueChoiceData>(),
                events = events != null
                    ? new List<DialogueEventData>(events)
                    : new List<DialogueEventData>()
            };
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdatePrologueSlideshow(Sprite background)
        {
            string[] english =
            {
                "When the two brothers fell into their long sleep, the war did not end. Others carried on their words.",
                "Those who came from the light said: 'Humankind must be protected.' But they could not agree on what protection meant.",
                "One wished to give them laws. One wished to show them the truth. One wished to preserve the peace. Another wished to decide who deserved to be saved.",
                "Those who came from the abyss said: 'Humankind must be free.' But they could not agree on what freedom meant.",
                "One wished to break every law. One wished to take what others possessed. One wished to devour whatever they desired. Another wished to destroy what they could never have.",
                "Some built walls. Others opened passages. Some offered safety. Others promised freedom.",
                "Both sides said: 'We do this for humankind.' And perhaps, at least in the beginning, some of them truly believed it.",
                "But no one asked humankind what kind of life they desired. The immortals knew many answers. They did not know that question.",
                "And so there arose cities without hunger, laws without disorder, and homes protected from fear. And every gift carried a price.",
                "For every wall leaves someone outside. Every law chooses who must obey. Every peace asks someone to remain silent.",
                "And while the immortals argued over who was right, it was humankind who paid the price of their answers.",
                "It is said that, sometimes, the one chosen as the price asks who decided the value of their life. And that, from such a question, even the most perfect cities begin to tremble."
            };
            string[] italian =
            {
                "Quando i due fratelli entrarono nel loro lungo sonno, la guerra non finì. Altri raccolsero le loro parole.",
                "Coloro che venivano dalla luce dissero: 'Gli uomini devono essere protetti.' Ma non seppero accordarsi su cosa significasse proteggerli.",
                "Uno voleva dare loro una legge. Uno voleva mostrare loro la verità. Uno voleva custodire la pace. Un altro voleva decidere chi meritasse di essere salvato.",
                "Coloro che venivano dall'abisso dissero: 'Gli uomini devono essere liberi.' Ma non seppero accordarsi su cosa significasse liberarli.",
                "Uno voleva spezzare ogni legge. Uno voleva prendere ciò che gli altri possedevano. Uno voleva divorare ciò che desiderava. Un altro voleva distruggere ciò che non poteva avere.",
                "Gli uni costruirono mura. Gli altri aprirono varchi. Gli uni offrirono sicurezza. Gli altri promisero libertà.",
                "Entrambi dissero: 'Lo facciamo per gli uomini.' E forse, almeno all'inizio, alcuni di loro lo credevano davvero.",
                "Ma nessuno domandò agli uomini quale vita desiderassero. Gli immortali conoscevano molte risposte. Non conoscevano quella domanda.",
                "Così nacquero città senza fame, leggi senza disordine e case protette dalla paura. E ogni dono ebbe il suo prezzo.",
                "Perché ogni muro lascia qualcuno fuori. Ogni legge sceglie chi deve obbedire. Ogni pace chiede a qualcuno di restare in silenzio.",
                "E mentre gli immortali discutevano su chi avesse ragione, furono gli uomini a pagare il prezzo delle loro risposte.",
                "Si dice che, a volte, colui che è stato scelto come prezzo domandi chi abbia deciso il valore della sua vita. E che da quella domanda anche le città più perfette comincino a tremare."
            };
            string[] titles =
            {
                "The Long Sleep",
                "Protection",
                "Answers of Light",
                "Freedom",
                "Answers of the Abyss",
                "Walls and Passages",
                "For Humankind",
                "The Unasked Question",
                "Perfect Cities",
                "The Price of Peace",
                "Those Who Paid",
                "The First Tremor"
            };
            string[] italianTitles =
            {
                "Il lungo sonno",
                "Protezione",
                "Le risposte della luce",
                "Liberta",
                "Le risposte dell'abisso",
                "Mura e varchi",
                "Per gli uomini",
                "La domanda mai posta",
                "Citta perfette",
                "Il prezzo della pace",
                "Coloro che pagarono",
                "Il primo tremore"
            };
            var slides = new List<NarrativeSlide>();
            for (int i = 0; i < english.Length; i++)
            {
                var slide = new NarrativeSlide();
                slide.Configure(
                    background,
                    StoryText(
                        "gf01.prologue." + (i + 1) + ".title",
                        titles[i],
                        italianTitles[i]),
                    StoryText(
                        "gf01.prologue." + (i + 1) + ".body",
                        english[i],
                        italian[i]),
                    0.15f);
                slides.Add(slide);
            }
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(
                    SlideshowFolder + "/Prologue.asset");
            slideshow.Configure("gf01_prologue_fable", true, slides);
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdatePactSlideshow(Sprite background)
        {
            var pact = new NarrativeSlide();
            pact.Configure(
                background,
                StoryText(
                    "gf01.pact.title",
                    "A Voice Without a Name",
                    "Una voce senza nome"),
                StoryText(
                    "gf01.pact.body",
                    "At the edge of defeat, an anonymous presence offers Kaelo a Pact. Abyssal Sight opens before its identity is revealed.",
                    "Sul limite della sconfitta, una presenza anonima offre a Kaelo un Patto. La Vista Abissale si apre prima che la sua identità venga rivelata."),
                0.15f);
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(
                    SlideshowFolder + "/ArenaPact.asset");
            slideshow.Configure(
                "gf01_arena_pact",
                true,
                new[] { pact });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdateArenaFallSlideshow(Sprite background)
        {
            var fall = new NarrativeSlide();
            fall.Configure(
                background,
                StoryText(
                    "gf01.arena_fall.title",
                    "The Stone Breaks",
                    "La pietra si spezza"),
                StoryText(
                    "gf01.arena_fall.body",
                    "A scripted blow fractures the ritual stone. Kaelo chooses the opening beneath the Arena and jumps.",
                    "Un colpo spezza la pietra rituale. Kaelo sceglie l'apertura sotto l'Arena e salta."),
                0.15f);
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(
                    SlideshowFolder + "/ArenaPactAndFall.asset");
            slideshow.Configure(
                "gf01_arena_fall",
                true,
                new[] { fall });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdateVeinsExitSlideshow(Sprite background)
        {
            var exit = new NarrativeSlide();
            exit.Configure(
                background,
                StoryText(
                    "gf01.veins_exit.title",
                    "Beyond the Vein Mouths",
                    "Oltre le Bocche delle Vene"),
                StoryText(
                    "gf01.veins_exit.body",
                    "The final dam opens. Kaelo and Jonah reach the coast at dawn and see Atlantis from beyond its walls.",
                    "La diga finale si apre. Kaelo e Jonah raggiungono la costa all'alba e vedono Atlantide oltre le sue mura."),
                0.15f);
            var logo = new NarrativeSlide();
            logo.Configure(
                background,
                StoryText(
                    "gf01.logo.title",
                    "DIVINIUM: SHARDANA",
                    "DIVINIUM: SHARDANA"),
                StoryText(
                    "gf01.logo.body",
                    "A first act of freedom begins beyond the perfect city.",
                    "Un primo atto di libertà comincia oltre la città perfetta."),
                0.15f);
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(
                    SlideshowFolder + "/VeinsExit.asset");
            slideshow.Configure(
                "gf01_veins_exit",
                true,
                new[] { exit, logo });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static NarrativeSlideshowDefinition
            CreateOrUpdateTransitionSlideshow(
                string path,
                string id,
                Sprite background,
                string titleKey,
                string englishTitle,
                string italianTitle,
                string englishBody,
                string italianBody)
        {
            var slide = new NarrativeSlide();
            slide.Configure(
                background,
                StoryText(
                    titleKey,
                    englishTitle,
                    italianTitle),
                StoryText(
                    titleKey + ".body",
                    englishBody,
                    italianBody),
                0.15f);
            NarrativeSlideshowDefinition slideshow =
                LoadOrCreateAsset<NarrativeSlideshowDefinition>(path);
            slideshow.Configure(id, true, new[] { slide });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static StorySequenceDefinition CreateOrUpdateSequence(
            string path,
            string sequenceId,
            string englishName,
            string italianName,
            StoryConditionSet conditions,
            NarrativeSlideshowDefinition slideshow,
            IReadOnlyList<string> unlockFlags,
            string beginDayId,
            bool setPhase,
            TimeOfDayPhase phase,
            string destinationScene,
            string destinationArrival,
            bool autoSaveOnComplete = true)
        {
            StorySequenceDefinition sequence =
                LoadOrCreateAsset<StorySequenceDefinition>(path);
            sequence.Configure(
                sequenceId,
                StoryText(
                    "gf01.sequence." + sequenceId + ".name",
                    englishName,
                    italianName),
                conditions,
                false,
                slideshow,
                unlockFlags,
                Array.Empty<StoryQuestStateEffect>(),
                beginDayId,
                setPhase,
                phase,
                StoryWeatherEffect.NoChange,
                string.Empty,
                string.Empty,
                autoSaveOnComplete,
                destinationScene,
                destinationArrival,
                true);
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        private static EncounterDefinition CreateOrUpdateEncounter(
            string path,
            string id,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            string englishField,
            string italianField,
            IReadOnlyList<EncounterEnemyEntry> enemies,
            bool escapeAllowed,
            float escapeChance,
            int seed)
        {
            EncounterDefinition encounter =
                LoadOrCreateAsset<EncounterDefinition>(path);
            encounter.Configure(
                id,
                englishName,
                italianName,
                englishDescription,
                italianDescription,
                englishField,
                italianField,
                enemies,
                escapeAllowed,
                escapeChance,
                Array.Empty<EncounterItemReward>(),
                seed);
            EditorUtility.SetDirty(encounter);
            return encounter;
        }

        private static EncounterEnemyEntry EnemyEntry(
            EnemyDefinition enemy,
            int count)
        {
            var entry = new EncounterEnemyEntry();
            entry.Configure(enemy, count);
            return entry;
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

        private static StoryCondition Condition(
            StoryConditionKind kind,
            string key,
            string secondaryKey = "")
        {
            var condition = new StoryCondition();
            condition.Configure(kind, key, secondaryKey);
            return condition;
        }

        private static StoryConditionSet Conditions(
            params StoryCondition[] conditions)
        {
            var set = new StoryConditionSet();
            set.Configure(
                StoryConditionMatchMode.All,
                conditions ?? Array.Empty<StoryCondition>());
            return set;
        }

        private static MapAreaDefinition CreateOrUpdateMap(
            string path,
            string areaId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            Bounds bounds,
            float minimapSize,
            Color background)
        {
            MapAreaDefinition area =
                LoadOrCreateAsset<MapAreaDefinition>(path);
            area.Configure(
                areaId,
                bounds,
                minimapSize,
                32f,
                5.5f,
                128,
                background);
            area.ConfigurePresentation(
                "map." + areaId + ".name",
                englishName,
                italianName,
                "map." + areaId + ".description",
                englishDescription,
                italianDescription);
            area.SetMarkers(Array.Empty<MapMarkerDefinition>());
            EditorUtility.SetDirty(area);
            return area;
        }

        private static void AddQuestToCatalog(QuestDefinition quest)
        {
            QuestCatalog catalog =
                RequireAsset<QuestCatalog>(QuestCatalogPath);
            var quests = new List<QuestDefinition>();
            for (int i = 0; i < catalog.Quests.Count; i++)
            {
                QuestDefinition current = catalog.Quests[i];
                if (current != null && current != quest)
                {
                    quests.Add(current);
                }
            }
            quests.Add(quest);
            catalog.Configure(quests);
            EditorUtility.SetDirty(catalog);
        }

        private static void AddEncountersToCatalog(
            params EncounterDefinition[] encounters)
        {
            CombatContentCatalog catalog =
                RequireAsset<CombatContentCatalog>(CombatCatalogPath);
            var combined = new List<EncounterDefinition>();
            for (int i = 0; i < catalog.Encounters.Count; i++)
            {
                EncounterDefinition current = catalog.Encounters[i];
                if (current == null || Array.IndexOf(encounters, current) >= 0)
                {
                    continue;
                }
                combined.Add(current);
            }
            combined.AddRange(encounters);
            catalog.Configure(catalog.Statuses, catalog.Enemies, combined);
            EditorUtility.SetDirty(catalog);
        }

        private static MaterialSet CreateOrUpdateMaterials()
        {
            return new MaterialSet
            {
                stone = CreateOrUpdateMaterial(
                    MaterialFolder + "/AtlantisStone.mat",
                    new Color(0.23f, 0.25f, 0.27f, 1f),
                    0f),
                bronze = CreateOrUpdateMaterial(
                    MaterialFolder + "/AtlantisBronze.mat",
                    new Color(0.48f, 0.29f, 0.1f, 1f),
                    0.15f),
                abyss = CreateOrUpdateMaterial(
                    MaterialFolder + "/AbyssalLight.mat",
                    new Color(0.025f, 0.35f, 0.5f, 1f),
                    2.4f),
                water = CreateOrUpdateMaterial(
                    MaterialFolder + "/VeinsWater.mat",
                    new Color(0.02f, 0.19f, 0.34f, 1f),
                    1.1f),
                wood = CreateOrUpdateMaterial(
                    MaterialFolder + "/WeatheredWood.mat",
                    new Color(0.31f, 0.2f, 0.11f, 1f),
                    0f),
                cloth = CreateOrUpdateMaterial(
                    MaterialFolder + "/WornCloth.mat",
                    new Color(0.38f, 0.25f, 0.18f, 1f),
                    0f),
                enemy = CreateOrUpdateMaterial(
                    MaterialFolder + "/OrdealEnemy.mat",
                    new Color(0.24f, 0.035f, 0.04f, 1f),
                    0.2f),
                accent = CreateOrUpdateMaterial(
                    MaterialFolder + "/ChapterAccent.mat",
                    new Color(0.78f, 0.57f, 0.17f, 1f),
                    1.5f)
            };
        }

        private static void BuildCellsScene(
            ContentData data,
            MaterialSet materials)
        {
            SceneContext context = PrepareScene(
                CellsScenePath,
                "Cells of the Nameless",
                new[] { "kaelo" },
                data.cellsMap,
                data);
            context.player.transform.SetPositionAndRotation(
                new Vector3(0f, 0f, -6f),
                Quaternion.identity);

            Transform world = CreateChild(
                context.generatedRoot.transform,
                "Cells Greybox");
            CreateBox(
                world,
                "Floor",
                new Vector3(0f, -0.25f, 0f),
                new Vector3(12f, 0.5f, 18f),
                materials.stone);
            CreateBox(
                world,
                "West Wall",
                new Vector3(-6f, 1.5f, 0f),
                new Vector3(0.45f, 3.5f, 18f),
                materials.stone);
            CreateBox(
                world,
                "East Wall",
                new Vector3(6f, 1.5f, 0f),
                new Vector3(0.45f, 3.5f, 18f),
                materials.stone);
            CreateBox(
                world,
                "Rear Wall",
                new Vector3(0f, 1.5f, -9f),
                new Vector3(12f, 3.5f, 0.45f),
                materials.stone);
            CreateBox(
                world,
                "Front Wall Left",
                new Vector3(-3.8f, 1.5f, 9f),
                new Vector3(4.4f, 3.5f, 0.45f),
                materials.stone);
            CreateBox(
                world,
                "Front Wall Right",
                new Vector3(3.8f, 1.5f, 9f),
                new Vector3(4.4f, 3.5f, 0.45f),
                materials.stone);
            for (int i = -2; i <= 2; i++)
            {
                CreateBox(
                    world,
                    "Door Bar " + (i + 3),
                    new Vector3(i * 0.42f, 1.35f, 8.82f),
                    new Vector3(0.12f, 2.7f, 0.12f),
                    materials.bronze);
            }
            CreateBox(
                world,
                "Adjacent Cell Divider",
                new Vector3(4.2f, 1.25f, -1f),
                new Vector3(0.18f, 2.5f, 7f),
                materials.bronze);
            CreateBox(
                world,
                "Luminous Floor Channel",
                new Vector3(0f, 0.02f, 2f),
                new Vector3(0.18f, 0.05f, 12f),
                materials.abyss,
                false);

            CreateArrival(
                context,
                "cells_start",
                "Cells of the Nameless",
                "Celle dei Senza Nome",
                new Vector3(0f, 0f, -6f),
                0f);
            CreatePointOfInterest(
                context,
                world,
                "Interrupted Names",
                "gf01_cell_wall",
                "Interrupted Names",
                "Nomi interrotti",
                "Names, tally marks and symbols from earlier tributes were cut short before they could become testimony.",
                "Nomi, tacche e simboli dei tributi precedenti furono interrotti prima di diventare testimonianza.",
                new Vector3(-4.8f, 0f, -3f),
                materials.accent,
                CellObjectiveIds[0]);
            CreatePointOfInterest(
                context,
                world,
                "Worn Bowl",
                "gf01_cell_bowl",
                "Worn Bowl",
                "Ciotola consumata",
                "Salt has settled into the cracks. Someone used the same bowl long enough to leave a thumb-shaped hollow.",
                "Il sale si è fermato nelle crepe. Qualcuno ha usato la stessa ciotola abbastanza da lasciare l'impronta di un pollice.",
                new Vector3(-3.2f, 0f, 2f),
                materials.cloth,
                CellObjectiveIds[1]);
            CreatePointOfInterest(
                context,
                world,
                "Floor Chains",
                "gf01_cell_chains",
                "Floor Chains",
                "Catene sul pavimento",
                "The bronze links are polished where many hands tested them and failed.",
                "Le maglie di bronzo sono levigate dove molte mani le hanno provate senza riuscire.",
                new Vector3(2.7f, 0f, 1f),
                materials.bronze,
                CellObjectiveIds[2]);
            CreatePointOfInterest(
                context,
                world,
                "Neighboring Cell",
                "gf01_neighboring_cell",
                "The Neighboring Cell",
                "La cella vicina",
                "Breathing and the faint pull of a chain reveal another prisoner. He does not give his name.",
                "Un respiro e il debole movimento di una catena rivelano un altro prigioniero. Non dice il suo nome.",
                new Vector3(4.6f, 0f, -1f),
                materials.abyss,
                CellObjectiveIds[3]);
            CreateSequenceInteractable(
                context,
                world,
                "Door to the Arena",
                data.cellsDeparture,
                new Vector3(0f, 0f, 7.7f),
                materials.bronze,
                PrimitiveType.Cube);

            StorySequenceAutoStarter starter =
                context.generatedRoot.AddComponent<
                    StorySequenceAutoStarter>();
            starter.Configure(
                PrologueSequenceId,
                context.storyFlow,
                0.15f,
                3f);
            EditorUtility.SetDirty(starter);

            data.cellsMap.SetMarkers(new[]
            {
                Marker(
                    "cells_exit",
                    "Arena Door",
                    "Porta dell'Arena",
                    new Vector3(0f, 0f, 7.7f),
                    MapMarkerCategory.Quest,
                    new Color(0.78f, 0.57f, 0.17f, 1f))
            });
            SaveScene(context);
        }

        private static void BuildArenaScene(
            ContentData data,
            MaterialSet materials)
        {
            SceneContext context = PrepareScene(
                ArenaScenePath,
                "Arena of the Ordeal",
                new[] { "kaelo" },
                data.arenaMap,
                data);
            context.player.transform.SetPositionAndRotation(
                new Vector3(0f, 0f, -8f),
                Quaternion.identity);

            Transform world = CreateChild(
                context.generatedRoot.transform,
                "Arena Greybox");
            Transform arenaFloor = CreatePrimitive(
                world,
                "Arena Floor",
                PrimitiveType.Cylinder,
                new Vector3(0f, -0.22f, 0f),
                new Vector3(21.5f, 0.22f, 21.5f),
                materials.stone,
                false);
            MeshCollider arenaFloorCollider =
                arenaFloor.gameObject.AddComponent<MeshCollider>();
            arenaFloorCollider.sharedMesh =
                arenaFloor.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f * Mathf.Deg2Rad;
                Vector3 position = new Vector3(
                    Mathf.Sin(angle) * 10.2f,
                    1.35f,
                    Mathf.Cos(angle) * 10.2f);
                CreateBox(
                    world,
                    "Arena Pillar " + (i + 1),
                    position,
                    new Vector3(0.8f, 2.7f, 0.8f),
                    i % 3 == 0 ? materials.bronze : materials.stone);
            }
            CreatePrimitive(
                world,
                "Ritual Stone",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.18f, 5.2f),
                new Vector3(1.55f, 0.28f, 1.55f),
                materials.bronze,
                true);
            CreateBox(
                world,
                "Ritual Line",
                new Vector3(0f, 0.03f, 0f),
                new Vector3(0.16f, 0.05f, 15f),
                materials.accent,
                false);

            CreateArrival(
                context,
                "arena_entry",
                "Arena of the Ordeal",
                "Arena dell'Ordalia",
                new Vector3(0f, 0f, -8f),
                0f);
            WorldEncounterActor ordealActor = CreateWorldEncounter(
                context,
                world,
                "Ordeal Warrior",
                "gf01_arena_ordeal",
                data.ordealEncounter,
                new Vector3(0f, 0f, 0.5f),
                materials.enemy,
                materials.accent);
            var pactBeat = new CombatNarrativeBeat();
            pactBeat.Configure(
                PactSequenceId,
                CombatNarrativeFlow.ResumeCombat,
                CombatNarrativeTriggerKind.CombatantHealthAtOrBelow,
                CombatSide.Party,
                "kaelo",
                0.5f,
                string.Empty,
                string.Empty,
                GameProgressFlags.PactActive);
            var fallBeat = new CombatNarrativeBeat();
            fallBeat.Configure(
                ArenaFallSequenceId,
                CombatNarrativeFlow.CompleteEncounter,
                CombatNarrativeTriggerKind.OffensiveAction,
                CombatSide.Enemy,
                "ordeal_warrior",
                0.5f,
                GameProgressFlags.PactActive,
                EyeOfTheAbyssTechniqueId,
                string.Empty,
                true);
            CombatNarrativeDirector narrativeDirector =
                ordealActor.gameObject.AddComponent<
                    CombatNarrativeDirector>();
            narrativeDirector.Configure(
                data.ordealEncounter,
                new[] { pactBeat, fallBeat },
                context.progress);
            EditorUtility.SetDirty(narrativeDirector);

            data.arenaMap.SetMarkers(new[]
            {
                Marker(
                    "ordeal_warrior",
                    "Ordeal Warrior",
                    "Guerriero dell'Ordalia",
                    new Vector3(0f, 0f, 0.5f),
                    MapMarkerCategory.Quest,
                    new Color(0.68f, 0.08f, 0.08f, 1f)),
                Marker(
                    "ritual_stone",
                    "Ritual Stone",
                    "Pietra rituale",
                    new Vector3(0f, 0f, 5.2f),
                    MapMarkerCategory.Landmark,
                    new Color(0.08f, 0.6f, 0.72f, 1f))
            });
            SaveScene(context);
        }

        private static void BuildVeinsScene(
            ContentData data,
            MaterialSet materials)
        {
            SceneContext context = PrepareScene(
                VeinsScenePath,
                "Veins of Atlantis",
                new[] { "kaelo" },
                data.veinsMap,
                data);
            context.player.transform.SetPositionAndRotation(
                new Vector3(0f, 0f, -21f),
                Quaternion.identity);

            Transform world = CreateChild(
                context.generatedRoot.transform,
                "Veins Greybox");
            CreateBox(
                world,
                "Channel Floor",
                new Vector3(0f, -0.25f, 0f),
                new Vector3(14f, 0.5f, 48f),
                materials.stone);
            CreateBox(
                world,
                "Western Vein Wall",
                new Vector3(-7f, 1.4f, 0f),
                new Vector3(0.5f, 3.2f, 48f),
                materials.stone);
            CreateBox(
                world,
                "Eastern Vein Wall",
                new Vector3(7f, 1.4f, 0f),
                new Vector3(0.5f, 3.2f, 48f),
                materials.stone);
            for (int z = -18; z <= 18; z += 6)
            {
                CreateBox(
                    world,
                    "Water Membrane " + z,
                    new Vector3(-5.8f, 0.05f, z),
                    new Vector3(1.6f, 0.08f, 4.2f),
                    materials.water,
                    false);
                CreateBox(
                    world,
                    "Light Channel " + z,
                    new Vector3(0f, 0.02f, z),
                    new Vector3(0.14f, 0.05f, 4.8f),
                    materials.abyss,
                    false);
            }
            CreateBox(
                world,
                "Final Dam",
                new Vector3(0f, 1.35f, 22f),
                new Vector3(13.5f, 2.7f, 0.5f),
                materials.bronze);

            CreateArrival(
                context,
                "veins_entry",
                "Veins of Atlantis",
                "Vene di Atlantide",
                new Vector3(0f, 0f, -21f),
                0f);
            CreateDialogueNpc(
                world,
                "Jonah",
                data.jonahIntroduction,
                new[]
                {
                    DialogueVariant(
                        data.jonahRepeat,
                        Conditions(
                            Condition(
                                StoryConditionKind.ProgressFlag,
                                GameProgressFlags.JonahJoined)))
                },
                new Vector3(0f, 0f, -17f),
                materials.cloth,
                materials.abyss);
            CreateWorldEncounter(
                context,
                world,
                "Veins Patrol",
                "gf01_veins_patrol",
                data.veinsEncounter,
                new Vector3(0f, 0f, -7f),
                materials.enemy,
                materials.bronze);
            CreateWorldPickup(
                context,
                world,
                "Vein Core Pickup",
                "gf01_vein_core_pickup",
                "vein_core",
                1,
                new Vector3(-4.5f, 0f, -1f),
                materials.abyss);
            CreateVeinsPuzzle(
                context,
                world,
                data.veinsPuzzle,
                new Vector3(0f, 0f, 5f),
                materials);
            CreateShortcut(
                context,
                world,
                "Veins Maintenance Shortcut",
                "gf01_veins_shortcut",
                new Vector3(4.8f, 0f, 13f),
                materials.bronze,
                materials.accent);
            CreateSequenceInteractable(
                context,
                world,
                "Final Dam Controls",
                data.veinsExit,
                new Vector3(0f, 0f, 19.5f),
                materials.abyss,
                PrimitiveType.Cube);

            data.veinsMap.SetMarkers(new[]
            {
                Marker(
                    "jonah",
                    "Jonah",
                    "Jonah",
                    new Vector3(0f, 0f, -17f),
                    MapMarkerCategory.Quest,
                    new Color(0.05f, 0.65f, 0.72f, 1f)),
                Marker(
                    "three_currents",
                    "The Three Currents",
                    "Le tre correnti",
                    new Vector3(0f, 0f, 5f),
                    MapMarkerCategory.Quest,
                    new Color(0.78f, 0.57f, 0.17f, 1f)),
                Marker(
                    "vein_mouths",
                    "Vein Mouths",
                    "Bocche delle Vene",
                    new Vector3(0f, 0f, 20f),
                    MapMarkerCategory.Landmark,
                    new Color(0.05f, 0.65f, 0.72f, 1f))
            });
            SaveScene(context);
        }

        private static void BuildSaDomuScene(
            ContentData data,
            MaterialSet materials)
        {
            SceneContext context = PrepareScene(
                SaDomuScenePath,
                "Sa domu de Mari Ermi",
                new[] { "kaelo", "jonah" },
                data.saDomuMap,
                data);
            context.player.transform.SetPositionAndRotation(
                new Vector3(0f, 0f, -8f),
                Quaternion.identity);

            Transform world = CreateChild(
                context.generatedRoot.transform,
                "Sa Domu Greybox");
            CreateBox(
                world,
                "Coastal Ground",
                new Vector3(0f, -0.25f, 0f),
                new Vector3(30f, 0.5f, 24f),
                materials.stone);
            CreateBox(
                world,
                "Shallow Water",
                new Vector3(-10f, -0.05f, 5f),
                new Vector3(9f, 0.12f, 12f),
                materials.water,
                false);
            CreateBox(
                world,
                "House Floor",
                new Vector3(3f, 0.02f, 2f),
                new Vector3(9f, 0.3f, 8f),
                materials.wood);
            CreateBox(
                world,
                "House Back Wall",
                new Vector3(3f, 1.5f, 6f),
                new Vector3(9f, 3f, 0.35f),
                materials.stone);
            CreateBox(
                world,
                "House West Wall",
                new Vector3(-1.5f, 1.5f, 2f),
                new Vector3(0.35f, 3f, 8f),
                materials.stone);
            CreateBox(
                world,
                "House East Wall",
                new Vector3(7.5f, 1.5f, 2f),
                new Vector3(0.35f, 3f, 8f),
                materials.stone);
            CreateBox(
                world,
                "Fishing Pier",
                new Vector3(-7f, 0.15f, 2f),
                new Vector3(8f, 0.28f, 1.8f),
                materials.wood);
            CreateBox(
                world,
                "Shared Table",
                new Vector3(3f, 0.5f, 2f),
                new Vector3(2.6f, 0.18f, 1.2f),
                materials.wood);

            CreateArrival(
                context,
                "sa_domu_entry",
                "Sa domu de Mari Ermi",
                "Sa domu de Mari Ermi",
                new Vector3(0f, 0f, -8f),
                0f);
            CreateRestSite(
                context,
                world,
                "Sa Domu Rest",
                "gf01_sa_domu_rest",
                "Sa domu",
                "Sa domu",
                new Vector3(5.2f, 0f, 3.8f),
                materials.wood,
                materials.accent);
            CreateDialogueNpc(
                world,
                "Jonah at Sa Domu",
                data.saDomuEvening,
                new[]
                {
                    DialogueVariant(
                        data.saDomuRepeat,
                        Conditions(
                            Condition(
                                StoryConditionKind.DialogueCompleted,
                                SaDomuEveningDialogueId)))
                },
                new Vector3(1.2f, 0f, 2f),
                materials.cloth,
                materials.abyss);
            CreatePointOfInterest(
                context,
                world,
                "Abandoned Fisher House",
                "gf01_sa_domu_house",
                "Abandoned Fisher House",
                "Casa di pescatori abbandonata",
                "The owners left no demand, oath or condition behind. Their fate remains unknown.",
                "I proprietari non hanno lasciato richieste, giuramenti o condizioni. Il loro destino resta ignoto.",
                new Vector3(6.5f, 0f, 5f),
                materials.accent,
                string.Empty);

            data.saDomuMap.SetMarkers(new[]
            {
                Marker(
                    "sa_domu_rest",
                    "Sa domu",
                    "Sa domu",
                    new Vector3(5.2f, 0f, 3.8f),
                    MapMarkerCategory.Service,
                    new Color(0.78f, 0.57f, 0.17f, 1f)),
                Marker(
                    "sa_domu_pier",
                    "Fishing Pier",
                    "Pontile dei pescatori",
                    new Vector3(-7f, 0f, 2f),
                    MapMarkerCategory.Landmark,
                    new Color(0.05f, 0.65f, 0.72f, 1f))
            });
            SaveScene(context);
        }

        private static SceneContext PrepareScene(
            string scenePath,
            string locationName,
            IReadOnlyList<string> startingParty,
            MapAreaDefinition mapArea,
            ContentData data)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                if (!AssetDatabase.CopyAsset(
                        CheatRoomTemplateScenePath,
                        scenePath))
                {
                    throw new InvalidOperationException(
                        "Could not create chapter scene at " + scenePath);
                }
            }

            Scene scene = EditorSceneManager.OpenScene(
                scenePath,
                OpenSceneMode.Single);
            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>(
                FindObjectsInactive.Include);
            if (player == null)
            {
                throw new MissingReferenceException(
                    scene.name + " has no player.");
            }
            if (player.transform.parent != null)
            {
                player.transform.SetParent(null, true);
            }
            RemovePreviousContent(scene);

            GameObject generatedRoot = new GameObject(GeneratedRootName);
            SceneManager.MoveGameObjectToScene(generatedRoot, scene);
            var context = new SceneContext
            {
                scene = scene,
                generatedRoot = generatedRoot,
                player = player,
                saveSession = RequireSceneObject<GameSaveSession>(),
                progress = RequireSceneObject<GameProgressSaveComponent>(),
                quests = RequireSceneObject<QuestLogSaveComponent>(),
                party = RequireSceneObject<PartyRosterComponent>(),
                inventory = RequireSceneObject<InventorySaveComponent>(),
                exploration =
                    RequireSceneObject<ExplorationStateSaveComponent>(),
                puzzles = RequireSceneObject<PuzzleStateSaveComponent>(),
                storyState =
                    RequireSceneObject<StoryFlowStateSaveComponent>(),
                arrivals = RequireSceneObject<SceneArrivalCoordinator>(),
                map = RequireSceneObject<MapSystemController>(),
                combat = RequireSceneObject<CombatController>(),
                environment =
                    RequireSceneObject<WorldEnvironmentController>()
            };

            ResetSceneSaveDefaults(context, locationName);
            ConfigureStartingQuest(context, data.quest);
            ConfigureStartingParty(context.party, startingParty);
            ConfigureMap(context.map, mapArea);
            ConfigureEnvironment(context.environment, data.storyDay);

            GameObject flowObject = new GameObject("Story Flow");
            flowObject.transform.SetParent(generatedRoot.transform, false);
            context.storyFlow =
                flowObject.AddComponent<StoryFlowController>();
            context.storyFlow.Configure(
                new[] { data.chapter },
                context.storyState,
                context.progress,
                context.quests,
                context.environment,
                context.saveSession);
            context.arrivals.Configure(
                player.transform,
                context.progress,
                context.map,
                context.saveSession,
                true);
            EditorUtility.SetDirty(context.storyFlow);
            EditorUtility.SetDirty(context.arrivals);
            return context;
        }

        private static void RemovePreviousContent(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = roots.Length - 1; i >= 0; i--)
            {
                GameObject root = roots[i];
                if (root == null)
                {
                    continue;
                }
                bool generated = root.name == GeneratedRootName;
                bool prototype = root.name.StartsWith(
                    "Prototype ",
                    StringComparison.Ordinal);
                bool obsolete = root.name == "Combat Trial Console" ||
                    root.name == "Story Flow";
                if (generated || prototype || obsolete)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static void ResetSceneSaveDefaults(
            SceneContext context,
            string locationName)
        {
            context.progress.LocationName = locationName;
            context.progress.ProgressPercent = 0;

            SerializedObject progress =
                new SerializedObject(context.progress);
            progress.FindProperty("unlockedFlags").ClearArray();
            progress.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject save =
                new SerializedObject(context.saveSession);
            save.FindProperty("createDebugSaveIfMissing").boolValue =
                false;
            save.FindProperty("fallbackLocationName").stringValue =
                locationName;
            save.ApplyModifiedPropertiesWithoutUndo();

            ClearArray(context.exploration, "collectedPickupIds");
            ClearArray(context.exploration, "defeatedEncounterIds");
            ClearArray(
                context.exploration,
                "discoveredPointOfInterestIds");
            ClearArray(context.exploration, "unlockedShortcutIds");
            ClearArray(context.exploration, "heardPartyCommentIds");
            ClearArray(context.puzzles, "solvedPuzzleIds");
            ClearArray(context.puzzles, "mechanismStates");
            ClearArray(context.puzzles, "attemptCounts");
            ClearArray(context.puzzles, "sequenceProgress");
            ClearArray(context.storyState, "completedSequenceIds");
            SetString(context.storyState, "currentChapterId", string.Empty);
            SetString(context.storyState, "activeSequenceId", string.Empty);

            SerializedObject inventory =
                new SerializedObject(context.inventory);
            inventory.FindProperty("items").ClearArray();
            inventory.FindProperty("bronze").intValue = 0;
            inventory.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureStartingQuest(
            SceneContext context,
            QuestDefinition quest)
        {
            SerializedObject serialized =
                new SerializedObject(context.quests);
            serialized.FindProperty("quests").ClearArray();
            serialized.FindProperty("startingQuestIds").ClearArray();
            serialized.FindProperty("trackedQuestId").stringValue =
                string.Empty;
            serialized.FindProperty("startingTrackedQuestId")
                .stringValue = string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            context.quests.Configure(
                RequireAsset<QuestCatalog>(QuestCatalogPath));
            context.quests.ConfigureStartingQuests(
                new[] { quest.QuestId },
                quest.QuestId);
            EditorUtility.SetDirty(context.quests);
        }

        private static void ConfigureStartingParty(
            PartyRosterComponent party,
            IReadOnlyList<string> startingParty)
        {
            SerializedObject serialized = new SerializedObject(party);
            SerializedProperty configured =
                serialized.FindProperty("startingParty");
            configured.ClearArray();
            for (int i = 0; i < startingParty.Count; i++)
            {
                configured.InsertArrayElementAtIndex(i);
                configured.GetArrayElementAtIndex(i).stringValue =
                    startingParty[i];
            }
            serialized.FindProperty("members").ClearArray();
            serialized.FindProperty("activeCharacterIds").ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(party);
        }

        private static void ConfigureMap(
            MapSystemController map,
            MapAreaDefinition area)
        {
            SerializedObject serialized = new SerializedObject(map);
            map.Configure(
                area,
                serialized.FindProperty("player")
                    .objectReferenceValue as Transform,
                serialized.FindProperty("mapCamera")
                    .objectReferenceValue as Camera,
                serialized.FindProperty("minimapView")
                    .objectReferenceValue as MapView,
                serialized.FindProperty("renderTextureWidth")
                    .intValue,
                serialized.FindProperty("renderTextureHeight")
                    .intValue);
            PrefabUtility.RecordPrefabInstancePropertyModifications(map);
            EditorUtility.SetDirty(map);
        }

        private static void ConfigureEnvironment(
            WorldEnvironmentController environment,
            StoryDayDefinition storyDay)
        {
            SerializedObject serialized =
                new SerializedObject(environment);
            List<StoryDayDefinition> days =
                ReadObjectReferenceList<StoryDayDefinition>(
                    serialized.FindProperty("storyDays"));
            if (!days.Contains(storyDay))
            {
                days.Add(storyDay);
            }
            environment.Configure(
                serialized.FindProperty("sunLight")
                    .objectReferenceValue as Light,
                serialized.FindProperty("environmentCamera")
                    .objectReferenceValue as Camera,
                serialized.FindProperty("weatherEffects")
                    .objectReferenceValue as WeatherEffectsController,
                storyDay,
                days,
                ReadObjectReferenceList<TimeOfDayProfile>(
                    serialized.FindProperty("timeOfDayProfiles")),
                ReadObjectReferenceList<WeatherProfile>(
                    serialized.FindProperty("weatherProfiles")),
                serialized.FindProperty("defaultTransitionDuration")
                    .floatValue,
                serialized.FindProperty("deterministicWeatherSeed")
                    .intValue);
            PrefabUtility.RecordPrefabInstancePropertyModifications(
                environment);
            EditorUtility.SetDirty(environment);
        }

        private static List<T> ReadObjectReferenceList<T>(
            SerializedProperty property)
            where T : Object
        {
            var values = new List<T>();
            if (property == null || !property.isArray)
            {
                return values;
            }
            for (int i = 0; i < property.arraySize; i++)
            {
                T value = property.GetArrayElementAtIndex(i)
                    .objectReferenceValue as T;
                if (value != null && !values.Contains(value))
                {
                    values.Add(value);
                }
            }
            return values;
        }

        private static void SaveScene(SceneContext context)
        {
            EditorUtility.SetDirty(context.generatedRoot);
            EditorSceneManager.MarkSceneDirty(context.scene);
            if (!EditorSceneManager.SaveScene(context.scene))
            {
                throw new InvalidOperationException(
                    "Could not save scene " + context.scene.path);
            }
        }

        private static WorldPointOfInterestInteractable
            CreatePointOfInterest(
                SceneContext context,
                Transform parent,
                string objectName,
                string pointOfInterestId,
                string englishName,
                string italianName,
                string englishDescription,
                string italianDescription,
                Vector3 position,
                Material material,
                string questObjectiveId)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.radius = 1f;
            Transform visual = CreatePrimitive(
                root.transform,
                "Evidence",
                PrimitiveType.Cube,
                new Vector3(0f, 0.7f, 0f),
                new Vector3(0.42f, 0.5f, 0.18f),
                material,
                false);
            visual.localRotation = Quaternion.Euler(10f, 32f, 8f);

            WorldPointOfInterestInteractable point =
                root.AddComponent<WorldPointOfInterestInteractable>();
            point.Configure(
                pointOfInterestId,
                WorldText(
                    "poi." + pointOfInterestId + ".name",
                    englishName,
                    italianName),
                WorldText(
                    "poi." + pointOfInterestId + ".description",
                    englishDescription,
                    italianDescription),
                context.exploration,
                context.map,
                context.progress,
                string.Empty,
                4.5f,
                root.transform);
            if (!string.IsNullOrWhiteSpace(questObjectiveId))
            {
                var binding = new QuestInteractionProgressBinding();
                binding.Configure(QuestId, questObjectiveId);
                QuestObjectiveProgressOnInteraction progress =
                    root.AddComponent<
                        QuestObjectiveProgressOnInteraction>();
                progress.Configure(context.quests, new[] { binding });
                EditorUtility.SetDirty(progress);
            }
            EditorUtility.SetDirty(point);
            return point;
        }

        private static StorySequenceInteractable
            CreateSequenceInteractable(
                SceneContext context,
                Transform parent,
                string objectName,
                StorySequenceDefinition sequence,
                Vector3 position,
                Material material,
                PrimitiveType primitiveType)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.8f, 0f);
            trigger.radius = 1.25f;
            Transform visual = CreatePrimitive(
                root.transform,
                "Sequence Focus",
                primitiveType,
                new Vector3(0f, 0.65f, 0f),
                primitiveType == PrimitiveType.Cylinder
                    ? new Vector3(0.75f, 0.2f, 0.75f)
                    : new Vector3(0.6f, 1.3f, 0.3f),
                material,
                false);
            StorySequenceInteractable interactable =
                root.AddComponent<StorySequenceInteractable>();
            interactable.Configure(
                sequence,
                context.storyFlow,
                root.transform,
                visual.gameObject,
                new Collider[] { trigger });
            EditorUtility.SetDirty(interactable);
            return interactable;
        }

        private static WorldEncounterActor CreateWorldEncounter(
            SceneContext context,
            Transform parent,
            string objectName,
            string worldEncounterId,
            EncounterDefinition encounter,
            Vector3 position,
            Material bodyMaterial,
            Material accentMaterial)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.size = new Vector3(1.7f, 2f, 1.7f);
            Transform visual = CreateChild(root.transform, "Enemy Visual");
            CreatePrimitive(
                visual,
                "Body",
                PrimitiveType.Capsule,
                new Vector3(0f, 0.85f, 0f),
                new Vector3(0.55f, 0.75f, 0.55f),
                bodyMaterial,
                false);
            Transform crest = CreatePrimitive(
                visual,
                "Crest",
                PrimitiveType.Cube,
                new Vector3(0f, 1.65f, 0f),
                new Vector3(0.42f, 0.42f, 0.16f),
                accentMaterial,
                false);
            crest.localRotation = Quaternion.Euler(0f, 0f, 45f);
            WorldEncounterActor actor =
                root.AddComponent<WorldEncounterActor>();
            actor.Configure(
                worldEncounterId,
                encounter,
                WorldEncounterTriggerMode.Interaction,
                true,
                context.exploration,
                context.combat,
                root.transform,
                visual);
            EditorUtility.SetDirty(actor);
            return actor;
        }

        private static NpcDialogueInteractable CreateDialogueNpc(
            Transform parent,
            string objectName,
            DialogueAsset defaultDialogue,
            IReadOnlyList<ConditionalDialogueVariant> variants,
            Vector3 position,
            Material bodyMaterial,
            Material accentMaterial)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            CapsuleCollider trigger = root.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.height = 1.9f;
            trigger.radius = 0.6f;
            CreatePrimitive(
                root.transform,
                "Body",
                PrimitiveType.Capsule,
                new Vector3(0f, 0.85f, 0f),
                new Vector3(0.5f, 0.75f, 0.5f),
                bodyMaterial,
                false);
            CreatePrimitive(
                root.transform,
                "Water Mark",
                PrimitiveType.Cube,
                new Vector3(0f, 1.15f, -0.46f),
                new Vector3(0.28f, 0.08f, 0.05f),
                accentMaterial,
                false);

            LocalizedDialogueText prompt = DialogueText(
                "gf01.prompt.talk_jonah",
                "Talk to Jonah",
                "Parla con Jonah",
                "UI_Dialogue");
            NpcDialogueInteractable interactable =
                root.AddComponent<NpcDialogueInteractable>();
            interactable.Configure(
                defaultDialogue,
                root.transform,
                prompt);
            interactable.ConfigureVariants(variants);
            EditorUtility.SetDirty(interactable);
            return interactable;
        }

        private static ConditionalDialogueVariant DialogueVariant(
            DialogueAsset dialogue,
            StoryConditionSet conditions)
        {
            var variant = new ConditionalDialogueVariant();
            variant.Configure(dialogue, conditions);
            return variant;
        }

        private static WorldPickupInteractable CreateWorldPickup(
            SceneContext context,
            Transform parent,
            string objectName,
            string pickupId,
            string itemId,
            int quantity,
            Vector3 position,
            Material material)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.65f, 0f);
            trigger.radius = 0.85f;
            Transform visual = CreatePrimitive(
                root.transform,
                "Vein Core",
                PrimitiveType.Cube,
                new Vector3(0f, 0.72f, 0f),
                new Vector3(0.35f, 0.35f, 0.35f),
                material,
                false);
            visual.localRotation = Quaternion.Euler(45f, 0f, 45f);
            WorldPickupInteractable pickup =
                root.AddComponent<WorldPickupInteractable>();
            pickup.Configure(
                pickupId,
                itemId,
                quantity,
                0,
                context.exploration,
                context.inventory,
                context.quests,
                Array.Empty<QuestInteractionProgressBinding>(),
                root.transform,
                visual);
            EditorUtility.SetDirty(pickup);
            return pickup;
        }

        private static WorldPuzzleController CreateVeinsPuzzle(
            SceneContext context,
            Transform parent,
            PuzzleDefinition definition,
            Vector3 position,
            MaterialSet materials)
        {
            GameObject root = new GameObject("The Three Currents");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            WorldPuzzleController controller =
                root.AddComponent<WorldPuzzleController>();
            string[] ids =
            {
                "western_current",
                "central_current",
                "eastern_current"
            };
            var mechanisms = new List<PuzzleMechanismInteractable>();
            for (int i = 0; i < ids.Length; i++)
            {
                GameObject mechanismRoot = new GameObject(
                    "Current Disc " + (i + 1));
                mechanismRoot.transform.SetParent(root.transform, false);
                mechanismRoot.transform.localPosition =
                    new Vector3((i - 1) * 3f, 0f, 0f);
                BoxCollider interaction =
                    mechanismRoot.AddComponent<BoxCollider>();
                interaction.isTrigger = true;
                interaction.center = new Vector3(0f, 0.8f, 0f);
                interaction.size = new Vector3(1.5f, 1.8f, 1.5f);
                CreatePrimitive(
                    mechanismRoot.transform,
                    "Pedestal",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 0.32f, 0f),
                    new Vector3(0.65f, 0.32f, 0.65f),
                    materials.stone,
                    false);
                Transform disc = CreatePrimitive(
                    mechanismRoot.transform,
                    "Channel Disc",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 0.9f, 0f),
                    new Vector3(0.58f, 0.1f, 0.58f),
                    materials.abyss,
                    false);
                disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
                PuzzleMechanismInteractable mechanism =
                    mechanismRoot.AddComponent<
                        PuzzleMechanismInteractable>();
                mechanism.Configure(
                    controller,
                    ids[i],
                    mechanismRoot.transform,
                    disc,
                    new Vector3(90f, 0f, 0f),
                    Vector3.forward,
                    45f,
                    Array.Empty<GameObject>(),
                    new Collider[] { interaction });
                mechanisms.Add(mechanism);
            }
            Transform unsolved = CreatePrimitive(
                root.transform,
                "Closed Channel",
                PrimitiveType.Cube,
                new Vector3(0f, 1.25f, 4.3f),
                new Vector3(13.5f, 2.5f, 0.4f),
                materials.bronze,
                true);
            BoxCollider blocker = unsolved.GetComponent<BoxCollider>();
            Transform solved = CreatePrimitive(
                root.transform,
                "Open Channel",
                PrimitiveType.Cube,
                new Vector3(0f, 0.04f, 4.3f),
                new Vector3(13.5f, 0.08f, 1.2f),
                materials.abyss,
                false);
            controller.Configure(
                definition,
                context.puzzles,
                context.progress,
                context.quests,
                context.saveSession,
                mechanisms,
                unsolved.gameObject,
                solved.gameObject,
                new Collider[] { blocker });
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static WorldShortcutInteractable CreateShortcut(
            SceneContext context,
            Transform parent,
            string objectName,
            string shortcutId,
            Vector3 position,
            Material gateMaterial,
            Material accentMaterial)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            Transform locked = CreateChild(
                root.transform,
                "Locked Shortcut");
            Transform gate = CreatePrimitive(
                locked,
                "Gate",
                PrimitiveType.Cube,
                new Vector3(0f, 1f, 0f),
                new Vector3(2.4f, 2f, 0.35f),
                gateMaterial,
                true);
            BoxCollider blocker = gate.GetComponent<BoxCollider>();
            Transform lever = CreatePrimitive(
                root.transform,
                "Lever",
                PrimitiveType.Cube,
                new Vector3(1.6f, 0.8f, 0f),
                new Vector3(0.2f, 0.65f, 0.2f),
                accentMaterial,
                true);
            BoxCollider interaction = lever.GetComponent<BoxCollider>();
            interaction.isTrigger = true;
            interaction.size = new Vector3(5f, 3f, 5f);
            Transform opened = CreateChild(
                root.transform,
                "Opened Shortcut");
            CreatePrimitive(
                opened,
                "Threshold",
                PrimitiveType.Cube,
                new Vector3(0f, 0.04f, 0f),
                new Vector3(2.4f, 0.08f, 0.7f),
                accentMaterial,
                false);
            WorldShortcutInteractable shortcut =
                root.AddComponent<WorldShortcutInteractable>();
            shortcut.Configure(
                shortcutId,
                WorldText(
                    "shortcut." + shortcutId + ".name",
                    "Maintenance Passage",
                    "Passaggio di manutenzione"),
                context.exploration,
                lever,
                locked.gameObject,
                opened.gameObject,
                new Collider[] { blocker },
                new Collider[] { interaction });
            opened.gameObject.SetActive(false);
            EditorUtility.SetDirty(shortcut);
            return shortcut;
        }

        private static WorldRestSiteInteractable CreateRestSite(
            SceneContext context,
            Transform parent,
            string objectName,
            string restSiteId,
            string englishName,
            string italianName,
            Vector3 position,
            Material baseMaterial,
            Material accentMaterial)
        {
            GameObject root = new GameObject(objectName);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.45f, 0f);
            trigger.radius = 1.2f;
            CreatePrimitive(
                root.transform,
                "Bedroll",
                PrimitiveType.Cube,
                new Vector3(0f, 0.15f, 0f),
                new Vector3(1.5f, 0.2f, 0.75f),
                baseMaterial,
                false);
            CreatePrimitive(
                root.transform,
                "Lamp",
                PrimitiveType.Sphere,
                new Vector3(0.9f, 0.48f, 0f),
                new Vector3(0.22f, 0.36f, 0.22f),
                accentMaterial,
                false);
            WorldRestSiteInteractable rest =
                root.AddComponent<WorldRestSiteInteractable>();
            rest.Configure(
                restSiteId,
                WorldText(
                    "rest_site." + restSiteId + ".name",
                    englishName,
                    italianName),
                context.party,
                context.saveSession,
                true,
                root.transform);
            EditorUtility.SetDirty(rest);
            return rest;
        }

        private static SceneArrivalPoint CreateArrival(
            SceneContext context,
            string arrivalId,
            string englishLocation,
            string italianLocation,
            Vector3 position,
            float yaw)
        {
            GameObject root = new GameObject(
                "Arrival - " + arrivalId);
            root.transform.SetParent(
                context.generatedRoot.transform,
                false);
            root.transform.localPosition = position;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            SceneArrivalPoint arrival =
                root.AddComponent<SceneArrivalPoint>();
            arrival.Configure(
                arrivalId,
                StoryText(
                    "location." + arrivalId,
                    englishLocation,
                    italianLocation));
            EditorUtility.SetDirty(arrival);
            return arrival;
        }

        private static MapMarkerDefinition Marker(
            string id,
            string englishName,
            string italianName,
            Vector3 position,
            MapMarkerCategory category,
            Color color)
        {
            var marker = new MapMarkerDefinition();
            marker.Configure(
                id,
                "marker.chapter01." + id + ".name",
                englishName,
                italianName,
                "marker.chapter01." + id + ".description",
                englishName,
                italianName,
                position,
                category,
                color,
                true);
            return marker;
        }

        private static Transform CreateChild(
            Transform parent,
            string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static Transform CreateBox(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider = true)
        {
            return CreatePrimitive(
                parent,
                name,
                PrimitiveType.Cube,
                position,
                scale,
                material,
                keepCollider);
        }

        private static Transform CreatePrimitive(
            Transform parent,
            string name,
            PrimitiveType primitive,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool keepCollider)
        {
            GameObject gameObject = GameObject.CreatePrimitive(primitive);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = scale;
            Renderer renderer = gameObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            if (!keepCollider)
            {
                Collider collider = gameObject.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }
            return gameObject.transform;
        }

        private static void ConfigureMainMenuEntryPoint()
        {
            Scene scene = EditorSceneManager.OpenScene(
                MainMenuScenePath,
                OpenSceneMode.Single);
            MainMenuController controller =
                Object.FindFirstObjectByType<MainMenuController>(
                    FindObjectsInactive.Include);
            if (controller == null)
            {
                throw new MissingReferenceException(
                    "MainMenu has no MainMenuController.");
            }
            SerializedObject serialized =
                new SerializedObject(controller);
            serialized.FindProperty("newGameSceneName").stringValue =
                CellsSceneName;
            serialized.FindProperty("loadGameSceneName").stringValue =
                CellsSceneName;
            serialized.FindProperty("defaultLocationName").stringValue =
                "Cells of the Nameless";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            AddBuildScene(scenes, CellsScenePath);
            AddBuildScene(scenes, ArenaScenePath);
            AddBuildScene(scenes, VeinsScenePath);
            AddBuildScene(scenes, SaDomuScenePath);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void AddBuildScene(
            List<EditorBuildSettingsScene> scenes,
            string path)
        {
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(
                        scenes[i].path,
                        path,
                        StringComparison.OrdinalIgnoreCase))
                {
                    scenes[i].enabled = true;
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        private static void CreateOrUpdateLocalization(ContentData data)
        {
            var tables = new Dictionary<
                string,
                Dictionary<string, LocalizedPair>>(
                    StringComparer.Ordinal);

            AddGameText(tables, data.chapter.DisplayName);
            AddGameText(tables, data.chapter.Description);
            for (int i = 0; i < data.chapter.Sequences.Count; i++)
            {
                StorySequenceDefinition sequence =
                    data.chapter.Sequences[i];
                AddGameText(tables, sequence.DisplayName);
                if (sequence.Slideshow == null)
                {
                    continue;
                }
                for (int slideIndex = 0;
                     slideIndex < sequence.Slideshow.Slides.Count;
                     slideIndex++)
                {
                    NarrativeSlide slide =
                        sequence.Slideshow.Slides[slideIndex];
                    AddGameText(tables, slide.Title);
                    AddGameText(tables, slide.Body);
                }
            }

            AddGameText(tables, data.quest.DisplayName);
            AddGameText(tables, data.quest.Description);
            AddGameText(tables, data.quest.LocationName);
            for (int i = 0; i < data.quest.Objectives.Count; i++)
            {
                AddGameText(
                    tables,
                    data.quest.Objectives[i].Description);
            }
            AddEncounterText(tables, data.ordealEncounter);
            AddEncounterText(tables, data.veinsEncounter);
            AddGameText(tables, data.veinsPuzzle.DisplayName);
            AddGameText(tables, data.veinsPuzzle.Description);
            AddGameText(tables, data.veinsPuzzle.SuccessFeedback);
            AddGameText(tables, data.veinsPuzzle.MistakeFeedback);
            for (int i = 0;
                 i < data.veinsPuzzle.Mechanisms.Count;
                 i++)
            {
                AddGameText(
                    tables,
                    data.veinsPuzzle.Mechanisms[i].DisplayName);
            }

            AddDialogueText(tables, data.kaelo.DisplayName);
            AddDialogueText(tables, data.jonah.DisplayName);
            AddDialogueAsset(tables, data.jonahIntroduction);
            AddDialogueAsset(tables, data.jonahRepeat);
            AddDialogueAsset(tables, data.saDomuEvening);
            AddDialogueAsset(tables, data.saDomuRepeat);

            AddMapText(tables, data.cellsMap);
            AddMapText(tables, data.arenaMap);
            AddMapText(tables, data.veinsMap);
            AddMapText(tables, data.saDomuMap);

            AddPair(
                tables,
                "UI_World",
                "day.gf01_escape",
                "The First Escape",
                "La prima fuga");
            AddPair(
                tables,
                "UI_Dialogue",
                "gf01.prompt.talk_jonah",
                "Talk to Jonah",
                "Parla con Jonah");
            AddPair(
                tables,
                "UI_Combat",
                "selection.required_technique",
                "Use the newly awakened Technique.",
                "Usa la Tecnica appena risvegliata.");
            AddPair(
                tables,
                "UI_Story",
                "location.cells_start",
                "Cells of the Nameless",
                "Celle dei Senza Nome");
            AddPair(
                tables,
                "UI_Story",
                "location.arena_entry",
                "Arena of the Ordeal",
                "Arena dell'Ordalia");
            AddPair(
                tables,
                "UI_Story",
                "location.veins_entry",
                "Veins of Atlantis",
                "Vene di Atlantide");
            AddPair(
                tables,
                "UI_Story",
                "location.sa_domu_entry",
                "Sa domu de Mari Ermi",
                "Sa domu de Mari Ermi");
            AddWorldLocalization(tables);

            foreach (KeyValuePair<
                         string,
                         Dictionary<string, LocalizedPair>> table
                     in tables)
            {
                SetStringTableEntries(table.Key, table.Value);
            }
        }

        private static void AddEncounterText(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            EncounterDefinition encounter)
        {
            AddGameText(tables, encounter.DisplayName);
            AddGameText(tables, encounter.Description);
            AddGameText(tables, encounter.FieldConditionName);
        }

        private static void AddMapText(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            MapAreaDefinition map)
        {
            AddGameText(tables, map.DisplayName);
            AddGameText(tables, map.Description);
            for (int i = 0; i < map.Markers.Count; i++)
            {
                AddGameText(tables, map.Markers[i].DisplayName);
                AddGameText(tables, map.Markers[i].Description);
            }
        }

        private static void AddDialogueAsset(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            DialogueAsset dialogue)
        {
            for (int i = 0; i < dialogue.Nodes.Count; i++)
            {
                DialogueNodeData node = dialogue.Nodes[i];
                AddDialogueText(tables, node.text);
                if (node.choices == null)
                {
                    continue;
                }
                for (int choiceIndex = 0;
                     choiceIndex < node.choices.Count;
                     choiceIndex++)
                {
                    AddDialogueText(
                        tables,
                        node.choices[choiceIndex]?.text);
                }
            }
        }

        private static void AddGameText(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            LocalizedGameText text)
        {
            if (text == null ||
                string.IsNullOrWhiteSpace(text.EntryKey))
            {
                return;
            }
            AddPair(
                tables,
                text.TableName,
                text.EntryKey,
                text.EnglishFallback,
                text.ItalianFallback);
        }

        private static void AddDialogueText(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            LocalizedDialogueText text)
        {
            if (text == null ||
                string.IsNullOrWhiteSpace(text.EntryKey))
            {
                return;
            }
            AddPair(
                tables,
                text.TableName,
                text.EntryKey,
                text.EnglishFallback,
                text.ItalianFallback);
        }

        private static void AddPair(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables,
            string tableName,
            string key,
            string english,
            string italian)
        {
            if (string.IsNullOrWhiteSpace(tableName) ||
                string.IsNullOrWhiteSpace(key))
            {
                return;
            }
            if (!tables.TryGetValue(
                    tableName,
                    out Dictionary<string, LocalizedPair> table))
            {
                table = new Dictionary<string, LocalizedPair>(
                    StringComparer.Ordinal);
                tables.Add(tableName, table);
            }
            table[key] = new LocalizedPair(
                english ?? string.Empty,
                italian ?? string.Empty);
        }

        private static void AddWorldLocalization(
            Dictionary<string, Dictionary<string, LocalizedPair>> tables)
        {
            AddPair(tables, "UI_World", "poi.gf01_cell_wall.name", "Interrupted Names", "Nomi interrotti");
            AddPair(tables, "UI_World", "poi.gf01_cell_wall.description", "Names, tally marks and symbols from earlier tributes were cut short before they could become testimony.", "Nomi, tacche e simboli dei tributi precedenti furono interrotti prima di diventare testimonianza.");
            AddPair(tables, "UI_World", "poi.gf01_cell_bowl.name", "Worn Bowl", "Ciotola consumata");
            AddPair(tables, "UI_World", "poi.gf01_cell_bowl.description", "Salt has settled into the cracks. Someone used the same bowl long enough to leave a thumb-shaped hollow.", "Il sale si è fermato nelle crepe. Qualcuno ha usato la stessa ciotola abbastanza da lasciare l'impronta di un pollice.");
            AddPair(tables, "UI_World", "poi.gf01_cell_chains.name", "Floor Chains", "Catene sul pavimento");
            AddPair(tables, "UI_World", "poi.gf01_cell_chains.description", "The bronze links are polished where many hands tested them and failed.", "Le maglie di bronzo sono levigate dove molte mani le hanno provate senza riuscire.");
            AddPair(tables, "UI_World", "poi.gf01_neighboring_cell.name", "The Neighboring Cell", "La cella vicina");
            AddPair(tables, "UI_World", "poi.gf01_neighboring_cell.description", "Breathing and the faint pull of a chain reveal another prisoner. He does not give his name.", "Un respiro e il debole movimento di una catena rivelano un altro prigioniero. Non dice il suo nome.");
            AddPair(tables, "UI_World", "poi.gf01_sa_domu_house.name", "Abandoned Fisher House", "Casa di pescatori abbandonata");
            AddPair(tables, "UI_World", "poi.gf01_sa_domu_house.description", "The owners left no demand, oath or condition behind. Their fate remains unknown.", "I proprietari non hanno lasciato richieste, giuramenti o condizioni. Il loro destino resta ignoto.");
            AddPair(tables, "UI_World", "shortcut.gf01_veins_shortcut.name", "Maintenance Passage", "Passaggio di manutenzione");
            AddPair(tables, "UI_World", "rest_site.gf01_sa_domu_rest.name", "Sa domu", "Sa domu");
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
                EnsureFolderPath(directory);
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
                    "Localization table is missing.");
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

        private static LocalizedGameText StoryText(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedGameText();
            text.Configure(key, english, italian, "UI_Story");
            return text;
        }

        private static LocalizedDialogueText DialogueText(
            string key,
            string english,
            string italian,
            string table = "Dialogue")
        {
            var text = new LocalizedDialogueText();
            text.Configure(key, english, italian, table);
            return text;
        }

        private static LocalizedWorldText WorldText(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedWorldText();
            text.Configure(key, english, italian);
            return text;
        }

        private static Material CreateOrUpdateMaterial(
            string path,
            Color color,
            float emissionMultiplier)
        {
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
                material.SetColor(
                    "_EmissionColor",
                    color * Mathf.Max(0f, emissionMultiplier));
                if (emissionMultiplier > 0f)
                {
                    material.EnableKeyword("_EMISSION");
                }
                else
                {
                    material.DisableKeyword("_EMISSION");
                }
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolders()
        {
            EnsureFolderPath(SceneFolder);
            EnsureFolderPath(SlideshowFolder);
            EnsureFolderPath(SequenceFolder);
            EnsureFolderPath(ProfileFolder);
            EnsureFolderPath(DialogueDataFolder);
            EnsureFolderPath("Assets/GameData/Quests/Main");
            EnsureFolderPath("Assets/GameData/Puzzles/Chapter01");
            EnsureFolderPath("Assets/World/Story/Chapter01");
            EnsureFolderPath(MapFolder);
            EnsureFolderPath(MaterialFolder);
        }

        private static void EnsureFolderPath(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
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

        private static T RequireAsset<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new MissingReferenceException(
                    "Required asset is missing: " + path);
            }
            return asset;
        }

        private static T RequireSceneObject<T>()
            where T : Object
        {
            T value = Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
            if (value == null)
            {
                throw new MissingReferenceException(
                    "Required scene object is missing: " +
                    typeof(T).Name);
            }
            return value;
        }

        private static void ClearArray(Object target, string propertyName)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property =
                serialized.FindProperty(propertyName);
            property?.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(
            Object target,
            string propertyName,
            string value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property =
                serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.stringValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
