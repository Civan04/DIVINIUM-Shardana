using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CellsPresentationBuilder
    {
        public const string QuestPath = "Assets/GameData/Quests/Main/gf01_examine_cell.asset";
        private static DiviniumUiTheme Theme => AssetDatabase.LoadAssetAtPath<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            ConfigureQuest();
            PatchPrefab(ChapterOneCellsOpeningBuilder.HudPath, root => ConfigureOpeningHud(root.GetComponent<CellsOpeningView>()));
            PatchPrefab("Assets/Resources/UI/NarrativeSlideshow.prefab", root =>
            {
                var view = root.GetComponent<NarrativeSlideshowView>();
                ConfigureDialogueLayouts(view);
                view.dialogueFrame = Border(view.subtitleBackground); view.dialogueFrame.SetActive(false);
            });
            PatchPrefab("Assets/Prefabs/UI/DialogueSystem.prefab", root =>
            {
                var view = root.GetComponentInChildren<DialogueView>(true);
                Border(view.SubtitleBackground);
                view.SubtitleBackground.color = Surface();
            });
            ConfigureGuard();
            AddText("UI_Story", "cells.tutorial.welcome", "Benvenuto in DIVINIUM: SHARDANA");
            AddText("UI_Story", "cells.tutorial.interaction", "Interagire con il mondo");
            AddText("UI_Story", "cells.help.interact.collect", "Premi {INTERAZIONE} vicino a persone e oggetti per interagire o raccogliere ci\u00f2 che trovi.");
            AddText("UI_Story", "cells.mission.new", "Nuova missione");
            AddText("UI_Story", "cells.mission.updated", "Missione aggiornata");
            AddText("UI_Story", "cells.mission.title", "Esamina la cella");
            AssetDatabase.SaveAssets();
            Debug.Log("CELLS PRESENTATION PATCHED: boxed dialogue, two timed tutorials, saved introductory quest, hidden guard route/front idle; no audio imported or assigned.");
            EditorApplication.Exit(0);
        }

        public static void ConfigureOpeningHud(CellsOpeningView view)
        {
            view.panel.name = "Tutorial Card";
            var retired = view.panel.Find("Objective");
            if (retired != null) Object.DestroyImmediate(retired.gameObject);
            view.titleText.name = "Tutorial Title";
            Rect(view.titleText.rectTransform, .05f, .73f, .95f, .95f);
            Rect(view.tutorialText.rectTransform, .05f, .25f, .95f, .70f);
            Rect((RectTransform)view.glyphRow.transform, .05f, .04f, .95f, .23f);
            view.panel.GetComponent<Image>().color = Surface();
            Border(view.panel.GetComponent<Image>());
            if (view.noticePanel == null)
                view.noticePanel = NewRect(view.transform, "Mission Notice");
            var image = view.noticePanel.GetComponent<Image>() ?? view.noticePanel.gameObject.AddComponent<Image>();
            image.color = Surface(); image.raycastTarget = false; Border(image);
            view.noticeCaption = Label(view.noticePanel, "Caption", Theme.MenuFont, Theme.MutedGold, 24, .58f, .9f);
            view.noticeTitle = Label(view.noticePanel, "Mission", Theme.BodyFont, Theme.PrimaryText, 28, .10f, .56f);
            view.Hide();
        }

        public static void ConfigureDialogueLayouts(NarrativeSlideshowView view)
        {
            view.dialogueFrame = Border(view.subtitleBackground); view.dialogueFrame.SetActive(false);
            NarrativeSlideshowView.CompactLayoutElement E(Component c, float x1, float y1, float x2, float y2)
                => new NarrativeSlideshowView.CompactLayoutElement { target = c.GetComponent<RectTransform>(),
                    anchorMin = new Vector2(x1, y1), anchorMax = new Vector2(x2, y2) };
            view.worldDialogueLayout = new[] {
                E(view.subtitleBackground, .065f, .04f, .935f, .37f),
                E(view.speakerNameText, .095f, .29f, .905f, .35f), E(view.bodyText, .095f, .15f, .905f, .28f),
                E(view.skipButton, .70f, .06f, .79f, .12f), E(view.continueButton, .80f, .06f, .90f, .12f)
            };
            view.compactWorldDialogueLayout = new[] {
                E(view.subtitleBackground, .04f, .04f, .96f, .62f),
                E(view.speakerNameText, .075f, .51f, .925f, .59f), E(view.bodyText, .075f, .16f, .925f, .50f),
                E(view.skipButton, .55f, .06f, .72f, .13f), E(view.continueButton, .75f, .06f, .925f, .13f)
            };
            view.thoughtLayout = new[] {
                E(view.subtitleBackground, .065f, .035f, .935f, .27f),
                E(view.speakerNameText, .095f, .215f, .905f, .255f), E(view.bodyText, .095f, .125f, .905f, .20f),
                E(view.skipButton, .70f, .055f, .79f, .11f), E(view.continueButton, .80f, .055f, .90f, .11f)
            };
            view.compactThoughtLayout = new[] {
                E(view.subtitleBackground, .04f, .035f, .96f, .28f),
                E(view.speakerNameText, .075f, .22f, .925f, .265f), E(view.bodyText, .075f, .125f, .925f, .21f),
                E(view.skipButton, .55f, .05f, .72f, .11f), E(view.continueButton, .75f, .05f, .925f, .11f)
            };
        }

        private static void ConfigureQuest()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestPath);
            if (quest == null) { quest = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(quest, QuestPath); }
            var weight = new QuestObjectiveDefinition();
            weight.Configure("gf01_cell_weight", "Esamina il deposito e raccogli il Piccolo peso inciso.",
                "Esamina il deposito e raccogli il Piccolo peso inciso.", 1, configuredKind: QuestObjectiveKind.Interaction,
                configuredTargetId: CellsOpeningDirector.WeightId);
            var grate = new QuestObjectiveDefinition();
            grate.Configure("gf01_cell_grate", "Raggiungi la grata e interagisci.", "Raggiungi la grata e interagisci.", 1,
                configuredKind: QuestObjectiveKind.CompleteStorySequence, configuredTargetId: CellsOpeningDirector.DepartureId);
            var rewards = new QuestRewardDefinition(); rewards.Configure(0, 0, 0, Array.Empty<QuestItemReward>());
            quest.Configure(CellsOpeningDirector.IntroQuestId, QuestCategory.Main, "Esamina la cella", "Esamina la cella",
                "Esamina la cella e scopri dove ti trovi.", "Esamina la cella e scopri dove ti trovi.",
                "Celle dei Senza Nome", "Celle dei Senza Nome", 1, new[] { weight, grate }, rewards);
            quest.ConfigureSequentialObjectives(true); EditorUtility.SetDirty(quest);
            foreach (var text in new[] { quest.DisplayName, quest.Description, quest.LocationName, weight.Description, grate.Description })
                AddText("GameData", text.EntryKey, text.ItalianFallback);
            var catalog = AssetDatabase.LoadAssetAtPath<QuestCatalog>("Assets/GameData/Quests/QuestCatalog.asset");
            if (catalog.Find(quest.QuestId) == null) { catalog.Configure(catalog.Quests.Concat(new[] { quest }).ToArray()); EditorUtility.SetDirty(catalog); }
            AddQuestEffect("CellsWakeup", quest.QuestId);
            AddQuestEffect("CellsDeparture", ChapterOneContentBuilder.QuestId);
        }

        private static void AddQuestEffect(string asset, string id)
        {
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/" + asset + ".asset");
            var data = new SerializedObject(sequence); var effects = data.FindProperty("questEffects");
            int index = -1;
            for (int i = 0; i < effects.arraySize; i++)
                if (effects.GetArrayElementAtIndex(i).FindPropertyRelative("questId").stringValue == id) index = i;
            if (index < 0) { index = effects.arraySize; effects.InsertArrayElementAtIndex(index); }
            var effect = effects.GetArrayElementAtIndex(index);
            effect.FindPropertyRelative("questId").stringValue = id;
            effect.FindPropertyRelative("state").intValue = (int)QuestSaveState.Active;
            effect.FindPropertyRelative("trackWhenActivated").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureGuard()
        {
            var scene = EditorSceneManager.OpenScene(ChapterOneCellsOpeningBuilder.ScenePath);
            var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            var opening = nodes.Single(t => t.name == "Cells Opening");
            var approach = nodes.Select(t => t.GetComponent<StoryActorApproach>()).Single(c => c != null);
            var start = opening.Find("Guard Hidden Start");
            if (start == null)
            {
                start = new GameObject("Guard Hidden Start").transform; start.SetParent(opening, false);
                start.position = new Vector3(9, 0, 1.5f); approach.Actor.position = start.position;
            }
            var corner = opening.Find("Guard Corridor Corner");
            if (corner == null)
            {
                corner = new GameObject("Guard Corridor Corner").transform; corner.SetParent(opening, false);
                corner.position = new Vector3(0, 0, 1.5f);
            }
            approach.Configure(approach.Actor, approach.Destination, true, new[] { corner });
            var director = new SerializedObject(opening.GetComponent<CellsOpeningDirector>());
            director.FindProperty("quests").objectReferenceValue = nodes.Select(t => t.GetComponent<QuestLogSaveComponent>()).First(q => q != null);
            director.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the guard route.");
        }

        private static void PatchPrefab(string path, Action<GameObject> patch)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { patch(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        public static GameObject Border(Image image)
        {
            var obsolete = image.GetComponent<Outline>();
            if (obsolete != null) Object.DestroyImmediate(obsolete);
            var frame = image.transform.Find("Dialogue Frame") as RectTransform ?? NewRect(image.transform, "Dialogue Frame");
            Rect(frame, 0, 0, 1, 1);
            void Edge(string name, Vector2 min, Vector2 max, Vector2 size, Vector2 position)
            {
                var edge = frame.Find(name) as RectTransform ?? NewRect(frame, name);
                edge.anchorMin = min; edge.anchorMax = max; edge.sizeDelta = size; edge.anchoredPosition = position;
                var graphic = edge.GetComponent<Image>() ?? edge.gameObject.AddComponent<Image>();
                graphic.color = Theme.Bronze; graphic.raycastTarget = false;
            }
            Edge("Top", Vector2.up, Vector2.one, new Vector2(0, 2), Vector2.down);
            Edge("Bottom", Vector2.zero, Vector2.right, new Vector2(0, 2), Vector2.up);
            Edge("Left", Vector2.zero, Vector2.up, new Vector2(2, 0), Vector2.right);
            Edge("Right", Vector2.right, Vector2.one, new Vector2(2, 0), Vector2.left);
            return frame.gameObject;
        }
        private static Color Surface() => new Color(Theme.Abyss.r, Theme.Abyss.g, Theme.Abyss.b, .96f);
        private static void AddText(string table, string key, string value) => ChapterOneOpeningContentBuilder.AddText(table, key, value, value);
        private static Text Label(Transform parent, string name, Font font, Color color, int size, float bottom, float top)
        {
            var rect = parent.Find(name) as RectTransform ?? NewRect(parent, name);
            Rect(rect, .05f, bottom, .95f, top);
            var text = rect.GetComponent<Text>() ?? rect.gameObject.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.color = color; text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleCenter; return text;
        }
        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static void Rect(RectTransform rect, float x1, float y1, float x2, float y2)
        { rect.anchorMin = new Vector2(x1, y1); rect.anchorMax = new Vector2(x2, y2); rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
