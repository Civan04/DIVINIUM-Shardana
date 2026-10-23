using System;
using System.Linq;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneCellsOpeningBuilder
    {
        public const string ScenePath = "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity";
        public const string HudPath = "Assets/Prefabs/UI/CellsOpeningView.prefab";
        private const string Folder = "Assets/GameData/Story/Chapter01/";
        public static readonly string[] Thoughts = {
            "Dove mi hanno portato? Perch\u00e9 mi tengono qui?", "Devo capire cosa sta succedendo."
        };
        public static readonly string[] DepartureLines = {
            "Dove mi trovo? Perch\u00e9 mi tenete qui?",
            "Ad Atlantide. La regina Cleito ti ha scelto come prossimo tributo.",
            "E per questo mi rinchiudete?",
            "Non sei qui per una punizione. \u00c8 un onore essere scelti.",
            "Io non ho scelto niente.",
            "La regina lo ha fatto per te. Reputati fortunato.",
            "Su, rallegrati. \u00c8 ora di andare."
        };

        public static NarrativeSlideshowDefinition ConfigureDeparture(NarrativeSlideshowDefinition slideshow)
        {
            var slides = DepartureLines.Select((line, i) => Slide("cells.departure." + (i + 1).ToString("00"), line,
                i == 0 || i == 2 || i == 4 ? "Kaelo" : "Guardia", false)).ToArray();
            slideshow.Configure("gf01_cells_departure", true, slides);
            slideshow.ConfigureWorldDialogue(true);
            EditorUtility.SetDirty(slideshow);
            return slideshow;
        }

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Apply this patch in the isolated verification project.");
            var wakeSlides = LoadOrCreate<NarrativeSlideshowDefinition>(Folder + "Slideshows/CellsWakeup.asset");
            wakeSlides.Configure(CellsOpeningDirector.WakeSequenceId, true,
                Thoughts.Select((line, i) => Slide("cells.wakeup." + (i + 1).ToString("00"), line, "Kaelo", true)).ToArray());
            wakeSlides.ConfigureWorldDialogue(true);
            var wake = LoadOrCreate<StorySequenceDefinition>(Folder + "Sequences/CellsWakeup.asset");
            var condition = new StoryCondition(); condition.Configure(StoryConditionKind.StorySequenceCompleted, CellsOpeningDirector.PrologueId);
            var flag = new StoryCondition(); flag.Configure(StoryConditionKind.ProgressFlag, CellsOpeningDirector.OpeningFlag);
            var requirements = new StoryConditionSet(); requirements.Configure(StoryConditionMatchMode.All, new[] { condition, flag });
            wake.Configure(CellsOpeningDirector.WakeSequenceId, Text("cells.wakeup.title", "Il risveglio"), requirements,
                false, wakeSlides, Array.Empty<string>(), Array.Empty<StoryQuestStateEffect>(), "", false,
                TimeOfDayPhase.Night, StoryWeatherEffect.NoChange, "", "", true);
            EditorUtility.SetDirty(wakeSlides); EditorUtility.SetDirty(wake);

            var prologue = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(Folder + "Sequences/Prologue.asset");
            var data = new SerializedObject(prologue);
            var flags = data.FindProperty("unlockFlags");
            if (!prologue.UnlockFlags.Contains(CellsOpeningDirector.OpeningFlag, StringComparer.OrdinalIgnoreCase))
            { flags.InsertArrayElementAtIndex(flags.arraySize); flags.GetArrayElementAtIndex(flags.arraySize - 1).stringValue = CellsOpeningDirector.OpeningFlag; }
            data.FindProperty("nextSequenceId").stringValue = CellsOpeningDirector.WakeSequenceId;
            data.ApplyModifiedPropertiesWithoutUndo();
            var chapter = AssetDatabase.LoadAssetAtPath<StoryChapterDefinition>(Folder + "Chapter01_EscapeFromAtlantis.asset");
            if (!chapter.Sequences.Contains(wake))
            {
                data = new SerializedObject(chapter);
                var sequences = data.FindProperty("sequences"); sequences.InsertArrayElementAtIndex(1);
                sequences.GetArrayElementAtIndex(1).objectReferenceValue = wake; data.ApplyModifiedPropertiesWithoutUndo();
            }
            ConfigureDeparture(AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(Folder + "Slideshows/CellsDeparture.asset"));
            var departure = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(Folder + "Sequences/CellsDeparture.asset");
            departure.ConfigureTransitionStyle(LoadingTransitionStyle.Cinematic); EditorUtility.SetDirty(departure);
            ConfigureSeatedSprites();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HudPath) == null) BuildHud();
            RepairGlyphAnchors();
            ConfigureThoughtPrefab();
            ConfigureScene();
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(ChapterOneQuestContentBuilder.QuestPath);
            var goal = quest.FindObjective("gf01_leave_cells");
            const string goalText = "Esamina il deposito, raccogli il Piccolo peso inciso e raggiungi la grata.";
            goal.Description.Configure(goal.Description.EntryKey, goalText, goalText);
            EditorUtility.SetDirty(quest);
            var tables = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection("GameData");
            foreach (var table in tables.StringTables) { table.AddEntry(goal.Description.EntryKey, goalText); EditorUtility.SetDirty(table); }
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.objective", "Objective", "Obiettivo");
            AddUi("cells.goal.weight", "Esamina il deposito e raccogli il Piccolo peso inciso.");
            AddUi("cells.goal.grate", "Raggiungi la grata e interagisci.");
            AddUi("cells.help.move", "Usa {MOVIMENTO} per muoverti.");
            AddUi("cells.help.interact", "Premi {INTERAZIONE} vicino a un oggetto o a una persona per interagire.");
            AddUi("cells.grate.prompt", "Interagisci con la grata");
            CellsDialoguePresentationBuilder.ConfigureConversations();
            AssetDatabase.SaveAssets();
            Debug.Log("CELLS OPENING PATCHED: approved thoughts/guard, seated sprites, contextual tutorial, existing quest and cinematic transition; no scene rebuild or audio substitution.");
            EditorApplication.Exit(0);
        }

        private static void ConfigureSeatedSprites()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath("Kaelo"));
            var data = new SerializedObject(profile);
            string[] properties = { "front", "back", "right", "left" };
            string[] directions = { "fronte", "retro", "destra", "sinistra" };
            for (int i = 0; i < 4; i++)
            {
                var frames = data.FindProperty(properties[i]).FindPropertyRelative("seated"); frames.arraySize = 4;
                for (int j = 0; j < 4; j++)
                {
                    string path = "Assets/Art/Characters/Kaelo/Narrative/seduto_rialzato/kaelo_seduto_rialzato_" + directions[i] + "_0" + (j + 1) + "_64x64.png";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null) throw new InvalidOperationException("Missing authored seated frame: " + path);
                    frames.GetArrayElementAtIndex(j).objectReferenceValue = sprite;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var flow = nodes.Select(n => n.GetComponent<StoryFlowController>()).First(c => c != null);
            var player = nodes.Select(n => n.GetComponent<PlayerMotor>()).First(c => c != null);
            var gate = nodes.Select(n => n.GetComponent<StorySequenceInteractable>()).Single(c => c != null && c.Sequence.SequenceId == CellsOpeningDirector.DepartureId);
            var actor = nodes.Single(n => n.name == "Corridor Guard 1");
            var root = nodes.SingleOrDefault(n => n.name == "Cells Opening");
            bool created = root == null;
            if (created) root = new GameObject("Cells Opening").transform;
            var seat = root.Find("Seated Kaelo Position");
            if (seat == null)
            {
                seat = new GameObject("Seated Kaelo Position").transform; seat.SetParent(root, false);
                var bed = nodes.Where(n => n.name == "CellsBed").OrderBy(n => n.GetComponentsInParent<Transform>().Length).First();
                var bounds = bed.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                seat.SetPositionAndRotation(new Vector3(bounds.max.x + player.GetComponent<CharacterController>().radius + .04f,
                    .01f, bed.position.z), Quaternion.LookRotation(Vector3.right));
            }
            var destination = root.Find("Guard At Grate");
            if (destination == null)
            {
                destination = new GameObject("Guard At Grate").transform; destination.SetParent(root, false);
                destination.position = actor.position;
            }
            if (created) actor.position = destination.position + Vector3.right * 1.6f;
            var presenter = actor.GetComponentInChildren<PlayerSpritePresenter>();
            var data = new SerializedObject(presenter);
            data.FindProperty("sceneMotionSource").objectReferenceValue = actor;
            data.FindProperty("sceneFacing").vector3Value = Vector3.back;
            data.FindProperty("useUnscaledSceneTime").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
            var approach = gate.GetComponent<StoryActorApproach>();
            if (approach == null) { approach = gate.gameObject.AddComponent<StoryActorApproach>(); approach.Configure(actor, destination); }
            gate.ConfigureApproach(approach);
            gate.ConfigurePrompt(Text("cells.grate.prompt", "Interagisci con la grata"));
            var director = root.GetComponent<CellsOpeningDirector>() ?? root.gameObject.AddComponent<CellsOpeningDirector>();
            var hud = root.GetComponentInChildren<CellsOpeningView>(true);
            if (hud == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPath), scene);
                instance.transform.SetParent(root, false); hud = instance.GetComponent<CellsOpeningView>();
            }
            director.Configure(flow, nodes.Select(n => n.GetComponent<GameProgressSaveComponent>()).First(c => c != null),
                nodes.Select(n => n.GetComponent<GameSaveSession>()).First(c => c != null),
                nodes.Select(n => n.GetComponent<ExplorationStateSaveComponent>()).First(c => c != null), player, seat, approach, hud,
                nodes.Where(n => n.name == "Gameplay HUD").Select(n => n.gameObject).ToArray());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the narrow Cells patch.");
        }

        private static void BuildHud()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");
            var root = new GameObject("Cells Opening HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CellsOpeningView));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<DiviniumUiThemeContext>().Configure(theme);
            var view = root.GetComponent<CellsOpeningView>(); view.canvas = canvas;
            var panel = Rect(root.transform, "Objective and Tutorial", new Vector2(.035f, .63f), new Vector2(.4f, .96f));
            var image = panel.gameObject.AddComponent<Image>(); image.color = new Color(theme.Abyss.r, theme.Abyss.g, theme.Abyss.b, .94f); image.raycastTarget = false;
            view.panel = panel;
            view.titleText = Label(panel, "Tutorial Title", theme.MenuFont, theme.MutedGold, 24, .82f, .96f);
            view.tutorialText = Label(panel, "Tutorial", theme.BodyFont, theme.PrimaryText, 26, .19f, .53f);
            var row = Rect(panel, "Bindings", new Vector2(.04f, .01f), new Vector2(.96f, .18f)); view.glyphRow = row.gameObject;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 12; layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            view.glyphs = new InputGlyphDisplay[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = Rect(row, "Binding " + i, Vector2.zero, Vector2.one);
                var element = slot.gameObject.AddComponent<LayoutElement>(); element.preferredWidth = 72; element.preferredHeight = 44;
                var iconRect = Rect(slot, "Icon", Vector2.one * .5f, Vector2.one * .5f); var icon = iconRect.gameObject.AddComponent<Image>(); icon.raycastTarget = false;
                var fallback = Label(slot, "Fallback", theme.MenuFont, theme.PrimaryText, 24, 0, 1); fallback.alignment = TextAnchor.MiddleCenter;
                view.glyphs[i] = slot.gameObject.AddComponent<InputGlyphDisplay>();
                view.glyphs[i].Configure(Resources.Load<InputGlyphCatalog>("UI/InputGlyphCatalog"), icon, fallback);
            }
            CellsPresentationBuilder.ConfigureOpeningHud(view);
            view.Hide(); PrefabUtility.SaveAsPrefabAsset(root, HudPath); Object.DestroyImmediate(root);
        }

        private static void RepairGlyphAnchors()
        {
            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                bool changed = false;
                foreach (var glyph in root.GetComponentsInChildren<InputGlyphDisplay>(true))
                {
                    var rect = glyph.IconImage.rectTransform;
                    if (rect.anchorMin != Vector2.zero || rect.anchorMax != Vector2.one) continue;
                    rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
                    rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.one * 36f; changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ConfigureThoughtPrefab()
        {
            const string path = "Assets/Resources/UI/NarrativeSlideshow.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var view = root.GetComponent<NarrativeSlideshowView>();
                if (view.thoughtLayout.Length == 0 || view.compactThoughtLayout.Length == 0)
                { ConfigureThoughtLayout(view); PrefabUtility.SaveAsPrefabAsset(root, path); }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void ConfigureThoughtLayout(NarrativeSlideshowView view)
        {
            CellsPresentationBuilder.ConfigureDialogueLayouts(view);
        }

        private static Text Label(Transform parent, string name, Font font, Color color, int size, float bottom, float top)
        {
            var rect = Rect(parent, name, new Vector2(.04f, bottom), new Vector2(.96f, top));
            var label = rect.gameObject.AddComponent<Text>(); label.font = font; label.fontSize = size; label.color = color;
            label.raycastTarget = false; label.alignment = TextAnchor.UpperLeft; return label;
        }
        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        private static NarrativeSlide Slide(string key, string line, string speaker, bool thought)
        {
            var slide = new NarrativeSlide(); slide.Configure(null, null, Text(key, line), .15f);
            slide.ConfigureSpeaker(Text(speaker == "Kaelo" ? "gf01.pact.speaker.kaelo" : "gf01.speaker.guard", speaker));
            slide.ConfigureInnerThought(thought); AddUi(key, line); return slide;
        }
        private static LocalizedGameText Text(string key, string value)
        { var text = new LocalizedGameText(); text.Configure(key, value, value, "UI_Story"); return text; }
        private static void AddUi(string key, string value) => ChapterOneOpeningContentBuilder.AddText("UI_Story", key, value, value);
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        { var asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset != null) return asset; asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset; }
    }
}
