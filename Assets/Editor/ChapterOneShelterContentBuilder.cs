using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneShelterContentBuilder
    {
        public const string PreparationId = "gf01_sa_domu_preparation";
        public const string HabitableId = "gf01_sa_domu_habitable";
        public const string RestId = "gf01_sa_domu_first_rest";
        public const string ClosureId = "gf01_first_evening";
        public const string RootName = "Prima casa - ND_C1_018";
        public const string SequenceFolder = "Assets/GameData/Story/Chapter01/Sequences/";
        public const string ClosureSlideshowPath = "Assets/GameData/Story/Chapter01/Slideshows/SaDomuNight.asset";
        public static readonly string[] Lines = {
            "Per stanotte dovrebbe bastare.", "Siediti anche tu.", "Perché sei rimasto con me?",
            "Ci siamo aiutati. Mi sembrava un buon motivo.", "E adesso?", "Io non ho finito con Atlantide.",
            "Io volevo solo uscirne.", "Lo so.", "Che cosa vuoi fare?", "",
            "Voglio che Cleito non possa più decidere chi esce vivo da quell'Arena.",
            "Io non torno a farmi ammazzare.", "Non te lo sto chiedendo.", "Vuoi che ti aiuti.",
            "Vieni a Salinas. Ascoltiamo chi vive lì. Poi decidi.",
            "Se la strada si libera, vengo. Il resto lo decido dopo.", "D'accordo."
        };

        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var kaelo = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var jonah = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Jonah.asset");
            var preparation = Create<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + PreparationId + ".asset");
            ConfigureConversation(preparation, PreparationId, kaelo, jonah, new[] { 1, 2 });
            preparation.Nodes.Last().events.Add(new DialogueEventData {
                eventId = "gf01.sa_domu.habitable", type = DialogueEventType.BeginStorySequence, key = HabitableId
            });
            preparation.ConfigureCompletionMessages(new[] { DialogueText("TXT_ND_C1_018_UI_01", "Qui puoi riposare gratuitamente e recuperare tutti gli HP.") });
            ConfigureEvening(Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + "SaDomuEvening.asset"), kaelo, jonah);
            var habitable = Create<StorySequenceDefinition>(SequenceFolder + "SaDomuHabitable.asset");
            var slideshow = Create<NarrativeSlideshowDefinition>(ClosureSlideshowPath);
            var closure = Create<StorySequenceDefinition>(SequenceFolder + "SaDomuFirstEvening.asset");
            ConfigureDefinitions(habitable, closure, slideshow);
            var chapter = Load<StoryChapterDefinition>("Assets/GameData/Story/Chapter01/Chapter01_EscapeFromAtlantis.asset");
            chapter.Configure(chapter.ChapterId, chapter.ChapterNumber, chapter.DisplayName, chapter.Description,
                chapter.Sequences.Concat(new[] { habitable, closure }).ToArray()); EditorUtility.SetDirty(chapter);

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (nodes.Any(node => node.name == RootName)) throw new InvalidOperationException("Inspect existing shelter staging instead of replacing it.");
            var root = Child(nodes.Single(node => node.name == "Sa Domu Greybox"), RootName, Vector3.zero);
            var wood = Load<Material>("Assets/Materials/Chapter01/WeatheredWood.mat");
            var parts = new List<MovingMechanismPart>();
            for (int i = 0; i < 2; i++)
            {
                var bed = GameObject.CreatePrimitive(PrimitiveType.Cube); bed.name = "Giaciglio provvisorio " + (i + 1);
                bed.transform.SetParent(root, false); bed.transform.localScale = new Vector3(1.4f, 0.2f, 2f);
                bed.GetComponent<Renderer>().sharedMaterial = wood;
                parts.Add(new MovingMechanismPart { transform = bed.transform, closedPosition = new Vector3(0f, 0.3f, 5f + i * 0.2f),
                    openPosition = new Vector3(i == 0 ? 0f : 6f, 0.3f, 4f) });
            }
            var actors = Child(root, "Kaelo e Jonah - lavoro di scena", Vector3.zero).gameObject;
            var workKaelo = Actor(actors.transform, "Kaelo - allestimento", new Vector3(1.5f, 1.1f, 0f), Color.white);
            var workJonah = Actor(actors.transform, "Jonah - allestimento", new Vector3(4.5f, 1.1f, 0f), new Color(0.75f, 0.62f, 0.48f));
            parts.Add(new MovingMechanismPart { transform = workKaelo.transform, closedPosition = workKaelo.transform.localPosition, openPosition = new Vector3(0.7f, 1.1f, 3f) });
            parts.Add(new MovingMechanismPart { transform = workJonah.transform, closedPosition = workJonah.transform.localPosition, openPosition = new Vector3(5.3f, 1.1f, 3f) });
            actors.SetActive(false);
            var action = Child(root, "Rendi abitabile la casa", new Vector3(1.1f, 0f, 0f));
            action.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.4f, 1.8f, 0.4f);
            action.gameObject.AddComponent<WorldPreparationInteractable>().Configure(preparation,
                Conditions(Condition(StoryConditionKind.ProgressFlag, GameProgressFlags.SaDomuFound)),
                WorldText("gf01.shelter.prepare", "Rendi abitabile la casa"), parts.ToArray(), actors,
                nodes.Select(node => node.GetComponent<PlayerMotor>()).Single(value => value != null).GetComponentInChildren<SpriteRenderer>(), workKaelo);
            var rest = nodes.Select(node => node.GetComponent<WorldRestSiteInteractable>()).Single(value => value != null);
            rest.Configure(rest.RestSiteId, WorldText("gf01.shelter.rest.name", "Sa domu de Mari Ermi"),
                nodes.Select(node => node.GetComponent<PartyRosterComponent>()).Single(value => value != null),
                nodes.Select(node => node.GetComponent<GameSaveSession>()).Single(value => value != null), true);
            rest.transform.position = new Vector3(6f, 0f, 2f);
            rest.ConfigureCompletion(Conditions(Condition(StoryConditionKind.StorySequenceCompleted, HabitableId)),
                nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null), RestId);
            rest.enabled = true; EditorUtility.SetDirty(rest);
            var eveningActor = Actor(root, "Jonah - prima serata", new Vector3(4.5f, 1.1f, 0f), new Color(0.75f, 0.62f, 0.48f));
            eveningActor.SetActive(false);
            root.gameObject.AddComponent<WorldStoryPresentation>().ConfigureConditions(
                Conditions(Condition(StoryConditionKind.StorySequenceCompleted, HabitableId),
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted, RestId),
                    Condition(StoryConditionKind.StorySequenceCompleted, ClosureId, true)),
                Load<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + "SaDomuEvening.asset"), closure, eveningActor);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save shelter staging.");
            Debug.Log("ND_C1_018 installed: preparation, narrative night, durable free rest and first evening; Salinas stays closed.");
        }

        public static void RepairDefinitionsInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            ConfigureDefinitions(Load<StorySequenceDefinition>(SequenceFolder + "SaDomuHabitable.asset"),
                Load<StorySequenceDefinition>(SequenceFolder + "SaDomuFirstEvening.asset"), Load<NarrativeSlideshowDefinition>(ClosureSlideshowPath));
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureDefinitions(StorySequenceDefinition habitable, StorySequenceDefinition closure, NarrativeSlideshowDefinition slideshow)
        {
            habitable.Configure(HabitableId, GameText("gf01.shelter.prepared", "Casa abitabile"),
                Conditions(Condition(StoryConditionKind.ProgressFlag, GameProgressFlags.SaDomuFound)), false, null,
                Array.Empty<string>(), Array.Empty<StoryQuestStateEffect>(), "", true, TimeOfDayPhase.Night,
                StoryWeatherEffect.NoChange, "", "", true);
            var slide = new NarrativeSlide();
            slide.Configure(null, new LocalizedGameText(), GameText("TXT_ND_C1_018_UI_02", "Una notte al riparo. Domani, verso Salinas."), 0.8f);
            slideshow.Configure(ClosureId, true, new[] { slide });
            closure.Configure(ClosureId, GameText("gf01.shelter.evening", "Prima serata"),
                Conditions(Condition(StoryConditionKind.StorySequenceCompleted, HabitableId),
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted, RestId),
                    Condition(StoryConditionKind.DialogueCompleted, ChapterOneContentBuilder.SaDomuEveningDialogueId)),
                false, slideshow, Array.Empty<string>(), Array.Empty<StoryQuestStateEffect>(), "", false,
                TimeOfDayPhase.Night, StoryWeatherEffect.NoChange, "", "", true);
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration", "rest_site.save_failed",
                "Rest could not be saved. HP and conditions are unchanged; try again.",
                "Impossibile salvare il riposo. HP e status sono rimasti invariati; riprova.");
            EditorUtility.SetDirty(habitable); EditorUtility.SetDirty(closure); EditorUtility.SetDirty(slideshow);
        }

        public static DialogueAsset ConfigureEvening(DialogueAsset asset, DialogueSpeakerProfile kaelo, DialogueSpeakerProfile jonah)
        {
            ConfigureConversation(asset, ChapterOneContentBuilder.SaDomuEveningDialogueId, kaelo, jonah,
                Enumerable.Range(3, 15).Where(index => index != 10).ToArray());
            return asset;
        }

        private static void ConfigureConversation(DialogueAsset asset, string id, DialogueSpeakerProfile kaelo,
            DialogueSpeakerProfile jonah, int[] indices)
        {
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < indices.Length; i++)
            {
                int index = indices[i]; string key = "TXT_ND_C1_018_" + index.ToString("00");
                nodes.Add(new DialogueNodeData { nodeId = key, type = DialogueNodeType.Line,
                    speaker = index == 1 || index == 4 || index == 6 || index == 8 || index == 11 || index == 13 || index == 15 || index == 17 ? jonah : kaelo,
                    text = DialogueText(key, Lines[index - 1]), nextNodeId = i == indices.Length - 1 ? "end" : "TXT_ND_C1_018_" + indices[i + 1].ToString("00"),
                    autoAdvanceDelay = 2.5f, minimumAdvanceDelay = index == 9 ? 1.2f : 0f });
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            asset.Configure(id, DialoguePresentationMode.Standard, kaelo, null, nodes[0].nodeId, nodes);
            asset.ConfigureCompletionMessages(Array.Empty<LocalizedDialogueText>()); EditorUtility.SetDirty(asset);
        }
        public static StoryCondition Condition(StoryConditionKind kind, string key, bool negate = false)
        { var value = new StoryCondition(); value.Configure(kind, key, configuredNegate: negate); return value; }
        private static StoryConditionSet Conditions(params StoryCondition[] values) => ChapterOneCrossroadsContentBuilder.Conditions(values);
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);
        private static T Create<T>(string path) where T : ScriptableObject
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("Inspect existing " + path);
            var asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static LocalizedDialogueText DialogueText(string key, string line)
        { ChapterOneOpeningContentBuilder.AddText("Dialogue", key, line, line); var value = new LocalizedDialogueText(); value.Configure(key, line, line); return value; }
        private static LocalizedGameText GameText(string key, string line)
        { ChapterOneOpeningContentBuilder.AddText("UI_Story", key, line, line); var value = new LocalizedGameText(); value.Configure(key, line, line, "UI_Story"); return value; }
        private static LocalizedWorldText WorldText(string key, string line)
        { ChapterOneOpeningContentBuilder.AddText("UI_World", key, line, line); var value = new LocalizedWorldText(); value.Configure(key, line, line); return value; }
        private static Transform Child(Transform parent, string name, Vector3 position)
        { var node = new GameObject(name).transform; node.SetParent(parent, false); node.localPosition = position; return node; }
        private static GameObject Actor(Transform parent, string name, Vector3 position, Color color)
        {
            var node = Child(parent, name, position); var sprite = node.gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Load<Sprite>("Assets/Art/Characters/Kaelo/kaelo_idle_fronte.png"); sprite.color = color;
            node.gameObject.AddComponent<PlayerSpritePresenter>().Configure(null, sprite, node); return node.gameObject;
        }
    }
}
