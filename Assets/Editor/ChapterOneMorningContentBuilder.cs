using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneMorningContentBuilder
    {
        public const string RootName = "Mattino - ND_C1_019";
        public const string MorningId = "gf01_sa_domu_morning";
        public const string DepartureId = "gf01_sa_domu_departure";
        public const string HouseDialogueId = "gf01_morning_departure";
        public const string CrossroadsDialogueId = "gf01_crossroads_open";
        public const string BoundaryDialogueId = "gf01_slice_boundary";
        public const string DayPath = "Assets/World/Story/Chapter01/StoryDay_Morning.asset";
        public const string DayId = "gf01_shelter_morning_day";

        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var jonah = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Jonah.asset");
            var kaelo = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var house = Conversation(HouseDialogueId, new[] {
                Line("TXT_ND_C1_019_01", "Sei pronto?", jonah, "TXT_ND_C1_019_02"),
                Line("TXT_ND_C1_019_02", "Sì. Torniamo al crocevia.", kaelo, "end") });
            var crossroads = Conversation(CrossroadsDialogueId, new[] {
                Line("TXT_ND_C1_019_04", "La strada è libera.", jonah, "TXT_ND_C1_019_UI_01"),
                Line("TXT_ND_C1_019_UI_01", "Il gregge ha lasciato il passaggio. La strada per Salinas è percorribile.", null, "end") });
            crossroads.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_019_UI_02", "Raggiungi Salinas de Putzu Idu.") });
            var boundary = Conversation(BoundaryDialogueId, new[] {
                Line("gf01.slice.boundary", "Fine del prototipo del Capitolo I. La strada è aperta; il Capitolo II non è ancora disponibile in questa versione.", null, "end") });
            var morning = Create<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuMorning.asset");
            morning.Configure(MorningId, GameText("gf01.morning.title", "Il mattino seguente"),
                Conditions(Completed(ChapterOneShelterContentBuilder.ClosureId), Completed(ChapterOneShelterContentBuilder.HabitableId),
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted, ChapterOneShelterContentBuilder.RestId),
                    Condition(StoryConditionKind.DialogueCompleted, ChapterOneContentBuilder.SaDomuEveningDialogueId)),
                false, null, new[] { GameProgressFlags.SalinasRouteOpen }, Array.Empty<StoryQuestStateEffect>(), DayId,
                true, TimeOfDayPhase.Morning, StoryWeatherEffect.NoChange, "", "", true);
            morning.ConfigureImmediateTimeChange(true);
            var departure = Create<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuDeparture.asset");
            departure.Configure(DepartureId, GameText("gf01.departure.title", "Verso il crocevia"),
                Conditions(Completed(MorningId), Condition(StoryConditionKind.DialogueCompleted, HouseDialogueId)),
                false, null, Array.Empty<string>(), Array.Empty<StoryQuestStateEffect>(), "", false,
                TimeOfDayPhase.Morning, StoryWeatherEffect.NoChange, "", "", true);
            EditorUtility.SetDirty(morning); EditorUtility.SetDirty(departure);
            var chapter = Load<StoryChapterDefinition>("Assets/GameData/Story/Chapter01/Chapter01_EscapeFromAtlantis.asset");
            chapter.Configure(chapter.ChapterId, chapter.ChapterNumber, chapter.DisplayName, chapter.Description,
                chapter.Sequences.Concat(new[] { morning, departure }).ToArray()); EditorUtility.SetDirty(chapter);
            var day = Create<StoryDayDefinition>(DayPath);
            var originalDay = Load<StoryDayDefinition>("Assets/World/Story/Chapter01/StoryDay_Escape.asset");
            // Provisional weather reuses the current C1 profile; no new meteorological CANON is inferred.
            day.Configure(DayId, originalDay.DayNumber + 1, WorldText("day.gf01.morning", "Verso Salinas"),
                TimeOfDayPhase.Morning, DailyWeatherSelection.Fixed, originalDay.FixedWeather);
            EditorUtility.SetDirty(day);
            AssetDatabase.SaveAssets();

            foreach (string path in new[] { "Chapter01_Cells", "Chapter01_Arena", "Chapter01_Veins", "Chapter01_SaDomu" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/" + path + ".unity");
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var environment = nodes.Select(node => node.GetComponent<WorldEnvironmentController>()).Single(value => value != null);
                RegisterDay(environment);
                if (path == "Chapter01_SaDomu")
                {
                    if (nodes.Any(node => node.name == RootName)) throw new InvalidOperationException("Inspect existing morning staging.");
                    var root = Child(nodes.Single(node => node.name == "Sa Domu Greybox"), RootName, Vector3.zero);
                    var actor = Child(root, "Jonah - partenza al mattino", new Vector3(4.5f, 1.1f, 0f));
                    var sprite = actor.gameObject.AddComponent<SpriteRenderer>(); sprite.sprite = Load<Sprite>("Assets/Art/Characters/Kaelo/kaelo_idle_fronte.png");
                    sprite.color = new Color(0.75f, 0.62f, 0.48f);
                    actor.gameObject.AddComponent<DiviniumShardana.Gameplay.PlayerSpritePresenter>().Configure(null, sprite, actor);
                    actor.gameObject.SetActive(false);
                    var presentation = root.gameObject.AddComponent<WorldStoryPresentation>();
                    presentation.ConfigureConditions(Conditions(Completed(ChapterOneShelterContentBuilder.ClosureId), Completed(DepartureId, true)), house, departure, actor.gameObject);
                    presentation.ConfigurePreparationSequence(MorningId);
                }
                if (path == "Chapter01_Veins")
                {
                    var parent = nodes.Single(node => node.name == ChapterOneCrossroadsContentBuilder.RootName);
                    var actor = Child(parent, "Jonah - strada libera", new Vector3(-16.2f, 1.1f, 50f));
                    var sprite = actor.gameObject.AddComponent<SpriteRenderer>(); sprite.sprite = Load<Sprite>("Assets/Art/Characters/Jonah/idle_cardinali/jonah_fronte_idle.png");
                    sprite.color = new Color(0.75f, 0.62f, 0.48f);
                    actor.gameObject.AddComponent<DiviniumShardana.Gameplay.PlayerSpritePresenter>().Configure(null, sprite, actor);
                    actor.gameObject.SetActive(false);
                    Trigger(parent, "Crocevia al mattino", new Vector3(-18f, 0f, 50f), new Vector3(6f, 2f, 0.8f), crossroads, actor.gameObject);
                    Trigger(parent, "Fine prototipo C1", new Vector3(-18f, 0f, 56.1f), new Vector3(6f, 2f, 0.8f), boundary);
                    nodes.Single(node => node.name == "Confine futuro raccordo C2").name = "Limite tecnico prototipo C1 (non CANON)";
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save " + path);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ND_C1_019 installed: durable narrative morning, departure on foot, physical crossroads and explicit C1 production boundary.");
        }

        public static void RepairDayRegistrationInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            foreach (string name in new[] { "Chapter01_Cells", "Chapter01_Arena", "Chapter01_Veins", "Chapter01_SaDomu" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/" + name + ".unity");
                RegisterDay(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WorldEnvironmentController>(true)).Single());
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save day registration in " + name);
            }
        }

        private static void RegisterDay(WorldEnvironmentController environment)
        {
            var day = Load<StoryDayDefinition>(DayPath);
            var data = new SerializedObject(environment); var days = data.FindProperty("storyDays");
            if (!Enumerable.Range(0, days.arraySize).Any(i => days.GetArrayElementAtIndex(i).objectReferenceValue == day))
            {
                int empty = Enumerable.Range(0, days.arraySize).Where(i => days.GetArrayElementAtIndex(i).objectReferenceValue == null).DefaultIfEmpty(-1).First();
                if (empty < 0) { empty = days.arraySize; days.InsertArrayElementAtIndex(empty); }
                days.GetArrayElementAtIndex(empty).objectReferenceValue = day;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(environment); EditorUtility.SetDirty(environment);
            }
        }

        private static void Trigger(Transform parent, string name, Vector3 position, Vector3 size, DialogueAsset dialogue, GameObject actor = null)
        {
            var node = Child(parent, name, position); var collider = node.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = true; collider.size = size;
            node.gameObject.AddComponent<WorldDialogueTrigger>().Configure(dialogue,
                Conditions(Completed(MorningId), Condition(StoryConditionKind.ProgressFlag, GameProgressFlags.SalinasRouteOpen)), actor);
        }
        private static DialogueAsset Conversation(string id, DialogueNodeData[] lines)
        {
            var asset = Create<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + id + ".asset");
            asset.Configure(id, DialoguePresentationMode.Standard, null, null, lines[0].nodeId,
                lines.Concat(new[] { new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End } }).ToList());
            EditorUtility.SetDirty(asset); return asset;
        }
        private static DialogueNodeData Line(string id, string line, DialogueSpeakerProfile speaker, string next) => new DialogueNodeData {
            nodeId = id, type = DialogueNodeType.Line, speaker = speaker, text = Text(id, line), nextNodeId = next, autoAdvanceDelay = 2.5f };
        private static LocalizedDialogueText Text(string id, string line)
        { ChapterOneOpeningContentBuilder.AddText("Dialogue", id, line, line); var text = new LocalizedDialogueText(); text.Configure(id, line, line); return text; }
        private static LocalizedGameText GameText(string id, string line)
        { ChapterOneOpeningContentBuilder.AddText("UI_Story", id, line, line); var text = new LocalizedGameText(); text.Configure(id, line, line, "UI_Story"); return text; }
        private static LocalizedWorldText WorldText(string id, string line)
        { ChapterOneOpeningContentBuilder.AddText("UI_World", id, line, line); var text = new LocalizedWorldText(); text.Configure(id, line, line); return text; }
        private static StoryCondition Completed(string id, bool negate = false) => Condition(StoryConditionKind.StorySequenceCompleted, id, negate);
        private static StoryCondition Condition(StoryConditionKind kind, string id, bool negate = false) => ChapterOneShelterContentBuilder.Condition(kind, id, negate);
        private static StoryConditionSet Conditions(params StoryCondition[] values) => ChapterOneCrossroadsContentBuilder.Conditions(values);
        private static Transform Child(Transform parent, string name, Vector3 position)
        { var child = new GameObject(name).transform; child.SetParent(parent, false); child.localPosition = position; return child; }
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
        private static T Create<T>(string path) where T : ScriptableObject
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("Inspect existing " + path);
            var asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
    }
}
