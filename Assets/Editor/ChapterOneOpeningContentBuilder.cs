using System;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneOpeningContentBuilder
    {
        // Runtime mapping for ND_C1_003, not an ordinary ItemCatalog ID.
        public const string WeightId = "gf01_inscribed_weight";
        private const string CellsPath = "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity";
        public static readonly string[] PactLines = {
            "Posso aiutarti.", "Chi parla?",
            "Non cercarmi sugli spalti. Posso darti una vista che non dipende dai tuoi occhi.",
            "E farmi uscire?", "Posso darti il potere di provarci. Se accetti il patto.", "Accetto."
        };
        public static readonly string[] TutorialLines = {
            "Scegli un comando per Kaelo, poi conferma. L'ordine delle azioni dipende dalla Velocità e dal comando scelto.",
            "Gli HP indicano quanta resistenza ti rimane. Controllali prima di scegliere la prossima azione.",
            "Le tecniche consumano Energia. Attacco, Difendi e Schiva permettono di recuperarla; Cura non ne genera.",
            "Attacco colpisce un avversario e genera 10 Energia.",
            "Difendi dimezza i danni ricevuti fino alla tua prossima azione e genera 15 Energia.",
            "Schiva aumenta la probabilità di evitare i colpi fino alla tua prossima azione. Non garantisce di riuscirci e non evita gli attacchi infallibili.",
            "Cura recupera una parte degli HP. Kaelo può usarla una sola volta in questo combattimento.",
            "Occhio dell'Abisso è disponibile tra le tecniche. Costo: 25 Energia.",
            "Seleziona Occhio dell'Abisso e scegli il Guerriero come bersaglio del Marchio. La lettura riguarda la formazione avversaria presente.",
            "Occhio rivela i dettagli delle intenzioni fino alla conferma della tua prossima selezione. Il Marchio sul bersaglio dura 3 round. Il prossimo attacco di Kaelo contro di lui non mancherà."
        };

        public static void ConfigureCellObservations(WorldPointOfInterestInteractable point)
        {
            var serialized = new SerializedObject(point);
            string key;
            string value;
            if (point.PointOfInterestId == "gf01_cell_wall")
            {
                key = "TXT_ND_C1_002_01";
                value = "La pietra è fredda. Sotto il palmo, una fuga larga quanto un dito.";
                var title = serialized.FindProperty("displayName");
                title.FindPropertyRelative("entryKey").stringValue = "gf01.cell.wall.title";
                title.FindPropertyRelative("englishFallback").stringValue = "Parete della cella";
                title.FindPropertyRelative("italianFallback").stringValue = "Parete della cella";
            }
            else if (point.PointOfInterestId == "gf01_neighboring_cell")
            {
                key = "TXT_ND_C1_002_02";
                value = "Una catena striscia oltre il muro. Qualcuno respira.";
            }
            else return;
            var description = serialized.FindProperty("description");
            description.FindPropertyRelative("entryKey").stringValue = key;
            description.FindPropertyRelative("englishFallback").stringValue = value;
            description.FindPropertyRelative("italianFallback").stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (point.PointOfInterestId == "gf01_neighboring_cell")
                point.ConfigureRepeatDescription(Text("gf01.cell.neighbor.repeat", "Il respiro continua, dall'altra parte.", "Il respiro continua, dall'altra parte."));
            EditorUtility.SetDirty(point);
        }

        public static NarrativeSlideshowDefinition ConfigurePact(NarrativeSlideshowDefinition slideshow, Sprite background)
        {
            var slides = PactLines.Select((line, index) => Slide(background,
                index % 2 == 0 ? "gf01.pact.mental_channel" : "gf01.pact.spoken_channel",
                index % 2 == 0 ? "Voce sconosciuta - nella mente" : "Kaelo - ad alta voce",
                "TXT_ND_C1_005_" + (index + 1).ToString("00"), line)).ToArray();
            slideshow.Configure("gf01_arena_pact", true, slides);
            for (int i = 0; i < slides.Length; i++)
            {
                var speaker = new DiviniumShardana.GameData.LocalizedGameText();
                speaker.Configure(i % 2 == 0 ? "gf01.pact.speaker.unknown" : "gf01.pact.speaker.kaelo",
                    i % 2 == 0 ? "Unknown voice" : "Kaelo", i % 2 == 0 ? "Voce sconosciuta" : "Kaelo", "UI_Story");
                slides[i].ConfigureSpeaker(speaker);
            }
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        public static NarrativeSlideshowDefinition ConfigureFall(NarrativeSlideshowDefinition slideshow, Sprite background)
        {
            slideshow.Configure("gf01_arena_fall", true, new[] {
                Slide(background, "gf01.arena_fall.title", "La pietra si spezza", "TXT_ND_C1_005_07",
                    "Il colpo spezza la Pietra del Tributo. Sotto la frattura si apre un passaggio."),
                Slide(background, "gf01.arena_fall.jump_title", "Il salto", "TXT_ND_C1_005_08", "Kaelo raggiunge l'apertura e salta.")
            });
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        public static void ConfigureOrdealTutorial(CombatNarrativeDirector director)
        {
            director.ConfigureTutorial(TutorialLines.Select((line, index) => GameText(
                "TXT_ND_C1_005_UI_" + (index + 1).ToString("00"), line, "UI_Combat")).ToArray());
            EditorUtility.SetDirty(director);
        }

        public static void ApplyOrdealInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Apply the narrative patch in the isolated verification project.");
            var cells = EditorSceneManager.OpenScene(CellsPath);
            foreach (var point in cells.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WorldPointOfInterestInteractable>(true)))
                ConfigureCellObservations(point);
            EditorSceneManager.MarkSceneDirty(cells);
            if (!EditorSceneManager.SaveScene(cells)) throw new InvalidOperationException("Could not save observations.");
            var arena = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity");
            var director = arena.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CombatNarrativeDirector>(true)).Single();
            ConfigureOrdealTutorial(director);
            EditorSceneManager.MarkSceneDirty(arena);
            if (!EditorSceneManager.SaveScene(arena)) throw new InvalidOperationException("Could not save tutorial.");
            string path = "Assets/GameData/Story/Chapter01/Slideshows/";
            var pact = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(path + "ArenaPact.asset");
            var fall = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(path + "ArenaPactAndFall.asset");
            ConfigurePact(pact, pact.Slides[0].Image);
            ConfigureFall(fall, fall.Slides[0].Image);
            AddText("UI_World", "TXT_ND_C1_002_01", "La pietra è fredda. Sotto il palmo, una fuga larga quanto un dito.", "La pietra è fredda. Sotto il palmo, una fuga larga quanto un dito.");
            AddText("UI_World", "gf01.cell.wall.title", "Parete della cella", "Parete della cella");
            AddText("UI_World", "TXT_ND_C1_002_02", "Una catena striscia oltre il muro. Qualcuno respira.", "Una catena striscia oltre il muro. Qualcuno respira.");
            AddText("UI_World", "gf01.cell.neighbor.repeat", "Il respiro continua, dall'altra parte.", "Il respiro continua, dall'altra parte.");
            foreach (var slide in pact.Slides.Concat(fall.Slides))
            {
                // Existing editorial titles remain untouched; only new canonical keys are imported.
                if (slide.Title.EntryKey != "gf01.arena_fall.title") AddText("UI_Story", slide.Title.EntryKey, slide.Title.EnglishFallback, slide.Title.ItalianFallback);
                AddText("UI_Story", slide.Body.EntryKey, slide.Body.EnglishFallback, slide.Body.ItalianFallback);
            }
            for (int i = 0; i < TutorialLines.Length; i++)
                AddText("UI_Combat", "TXT_ND_C1_005_UI_" + (i + 1).ToString("00"), TutorialLines[i], TutorialLines[i]);
            AssetDatabase.SaveAssets();
            Debug.Log("C1 observations and Ordalia text patched without rebuilding scenes.");
        }

        private static NarrativeSlide Slide(Sprite background, string titleKey, string title, string key, string line)
        {
            var slide = new NarrativeSlide();
            slide.Configure(background, GameText(titleKey, title), GameText(key, line), 0.15f);
            return slide;
        }

        private static LocalizedGameText GameText(string key, string value, string table = "UI_Story")
        {
            var text = new LocalizedGameText();
            text.Configure(key, value, value, table);
            return text;
        }

        public static StoryObjectInspectionInteractable CreateWeightDeposit(
            Transform parent, ExplorationStateSaveComponent state, Material material)
        {
            var root = new GameObject("Confiscated Objects Deposit");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(-2f, 0f, -6f);
            var collider = root.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.center = Vector3.up * 0.7f;
            collider.radius = 0.7f;
            CreateVisual(root.transform, "Deposit", new Vector3(0f, 0.35f, 0f),
                new Vector3(0.8f, 0.7f, 0.5f), material);
            GameObject weightVisual = CreateVisual(root.transform, "Inscribed Weight",
                new Vector3(0f, 0.78f, 0f), new Vector3(0.22f, 0.16f, 0.22f), material);
            var prologue = new StoryCondition();
            prologue.Configure(StoryConditionKind.StorySequenceCompleted, ChapterOneContentBuilder.PrologueSequenceId);
            var requirements = new StoryConditionSet();
            requirements.Configure(StoryConditionMatchMode.All, new[] { prologue });
            var inspection = root.AddComponent<StoryObjectInspectionInteractable>();
            inspection.Configure(WeightId,
                Text("gf01.weight.deposit", "Confiscated objects", "Deposito degli oggetti confiscati"),
                Text("TXT_ND_C1_003_01", "A small weight. I can feel the engravings under my thumb.",
                    "Un piccolo peso. Le incisioni si sentono sotto il pollice."),
                Text("TXT_ND_C1_003_02", "Small inscribed weight collected.", "Piccolo peso inciso raccolto."),
                Text("gf01.weight.repeat", "The small inscribed weight is already with you.", "Il piccolo peso inciso è già con te."),
                state, requirements, weightVisual);
            return inspection;
        }

        // Run only against a copy; this never regenerates the scene, catalogues or player prefab.
        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Apply the opening patch in the isolated verification project.");
            var scene = EditorSceneManager.OpenScene(CellsPath);
            var world = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(node => node.name == "Cells Greybox");
            var state = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ExplorationStateSaveComponent>(true)).Single();
            var existing = world.GetComponentsInChildren<StoryObjectInspectionInteractable>(true);
            if (existing.Length == 0)
            {
                Material material = world.GetComponentsInChildren<MeshRenderer>(true)
                    .First(renderer => renderer.name == "Door Bar 1").sharedMaterial;
                CreateWeightDeposit(world, state, material);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cells scene could not be saved.");
            }
            else if (existing.Length != 1 || existing[0].ObjectId != WeightId)
                throw new InvalidOperationException("Unexpected or duplicate protected story object.");
            foreach (StoryObjectInspectionInteractable inspection in existing)
            {
                var serialized = new SerializedObject(inspection);
                serialized.FindProperty("displayName").FindPropertyRelative("entryKey").stringValue = "gf01.weight.deposit";
                serialized.FindProperty("repeatText").FindPropertyRelative("entryKey").stringValue = "gf01.weight.repeat";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
            }
            UpdateLocalization();
            if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cells scene could not be saved.");
            AssetDatabase.SaveAssets();
            Debug.Log("C1 opening patch applied without regenerating existing scene objects.");
        }

        public static void UpdateLocalization()
        {
            AddText("UI_World", "TXT_ND_C1_003_01", "A small weight. I can feel the engravings under my thumb.", "Un piccolo peso. Le incisioni si sentono sotto il pollice.");
            AddText("UI_World", "TXT_ND_C1_003_02", "Small inscribed weight collected.", "Piccolo peso inciso raccolto.");
            AddText("UI_World", "gf01.weight.deposit", "Confiscated objects", "Deposito degli oggetti confiscati");
            AddText("UI_World", "gf01.weight.repeat", "The small inscribed weight is already with you.", "Il piccolo peso inciso è già con te.");
            AddText("UI_World", "story_object.retry", "The inspection could not be saved. The object is still here; try again.", "Impossibile salvare l'ispezione. L'oggetto è ancora qui: riprova.");
            AddText("UI_Story", "TXT_ND_C1_004_01", "It's your turn.", "È il tuo turno.");
            AddText("UI_Story", "TXT_ND_C1_004_02", "Mind the step.", "Attento al gradino.");
            AddText("UI_Story", "gf01.speaker.guard", "Guard", "Guardia");
            AddText("UI_Story", "gf01.pact.speaker.unknown", "Unknown voice", "Voce sconosciuta");
            AddText("UI_Story", "gf01.pact.speaker.kaelo", "Kaelo", "Kaelo");
        }

        internal static void AddText(string collectionName, string key, string english, string italian)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
            if (collection == null) throw new InvalidOperationException("Missing table collection " + collectionName);
            foreach (var table in collection.StringTables)
            {
                string value = table.LocaleIdentifier.Code == "it" ? italian : english;
                var existing = table.GetEntry(key);
                if (existing != null && existing.Value != value)
                    throw new InvalidOperationException("Preserve and review the existing translation for " + key);
                if (existing == null) table.AddEntry(key, value);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(collection.SharedData);
        }

        public static NarrativeSlideshowDefinition ConfigureGuardPresentation(
            NarrativeSlideshowDefinition slideshow, Sprite background)
        {
            var first = new NarrativeSlide();
            var second = new NarrativeSlide();
            var title = new DiviniumShardana.GameData.LocalizedGameText();
            title.Configure("gf01.speaker.guard", "Guard", "Guardia", "UI_Story");
            var firstText = new DiviniumShardana.GameData.LocalizedGameText();
            firstText.Configure("TXT_ND_C1_004_01", "It's your turn.", "È il tuo turno.", "UI_Story");
            var secondText = new DiviniumShardana.GameData.LocalizedGameText();
            secondText.Configure("TXT_ND_C1_004_02", "Mind the step.", "Attento al gradino.", "UI_Story");
            first.Configure(null, null, firstText, 0.15f);
            second.Configure(null, null, secondText, 0.15f);
            first.ConfigureSpeaker(title); second.ConfigureSpeaker(title);
            slideshow.Configure("gf01_cells_departure", true, new[] { first, second });
            slideshow.ConfigureWorldDialogue(true);
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        private static LocalizedWorldText Text(string key, string english, string italian)
        {
            var text = new LocalizedWorldText();
            text.Configure(key, english, italian);
            return text;
        }

        private static GameObject CreateVisual(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = scale;
            visual.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            return visual;
        }
    }
}
