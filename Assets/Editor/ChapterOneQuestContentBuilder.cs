using System;
using DiviniumShardana.Quests;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneQuestContentBuilder
    {
        public const string QuestPath = "Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset";
        public const string ClosingObjectiveId = "gf01_close_first_evening";

        public static void ConfigureQuest(QuestDefinition quest)
        {
            QuestObjectiveDefinition ExistingGoal(string id, string text, QuestObjectiveKind kind, string target)
            {
                return quest.FindObjective(id) ?? Goal(id, text, kind, target);
            }
            var goals = new[] {
                Goal("gf01_leave_cells", "Esamina il deposito, raccogli il Piccolo peso inciso e raggiungi la grata.",
                    QuestObjectiveKind.CompleteStorySequence, ChapterOneContentBuilder.CellsSequenceId),
                ExistingGoal("gf01_defeat_ordeal", "Sopravvivi alla prova del Guerriero dell'Ordalia.",
                    QuestObjectiveKind.CompleteEncounter, ChapterOneContentBuilder.OrdealEncounterId),
                ExistingGoal("gf01_accept_pact", "Sopravvivi all'Arena e assisti al Patto anonimo.",
                    QuestObjectiveKind.CompleteStorySequence, ChapterOneContentBuilder.ArenaFallSequenceId),
                ExistingGoal("gf01_meet_jonah", "Incontra il prigioniero fuggito nelle Vene.",
                    QuestObjectiveKind.CompleteDialogue, ChapterOneContentBuilder.JonahIntroductionDialogueId),
                ExistingGoal("gf01_clear_patrol", "Sconfiggi la pattuglia che blocca i canali inferiori.",
                    QuestObjectiveKind.CompleteEncounter, ChapterOneContentBuilder.VeinsEncounterId),
                ExistingGoal("gf01_balance_flows", "Raggiungi il collettore dal corridoio di servizio e riaprilo.",
                    QuestObjectiveKind.SolvePuzzle, ChapterOneContentBuilder.VeinsPuzzleId),
                ExistingGoal("gf01_open_bocche", "Apri le Bocche dal comando della Diga.",
                    QuestObjectiveKind.Interaction, "pz_c1_ven_04"),
                ExistingGoal("gf01_leave_veins", "Apri la diga finale e lascia le Vene.",
                    QuestObjectiveKind.CompleteStorySequence, ChapterOneContentBuilder.VeinsExitSequenceId),
                Goal(ClosingObjectiveId, "Concludi la prima serata a Sa Domu.",
                    QuestObjectiveKind.CompleteStorySequence, ChapterOneShelterContentBuilder.ClosureId)
            };
            var rewards = new QuestRewardDefinition();
            rewards.Configure(0, 0f, 0, Array.Empty<QuestItemReward>());
            quest.Configure(ChapterOneContentBuilder.QuestId, QuestCategory.Main,
                "Escape from Atlantis", "Fuga da Atlantide",
                "Escape the sentence imposed by Atlantis and find a place chosen freely.",
                "Fuggi dalla condanna imposta da Atlantide e trova un luogo scelto liberamente.",
                "Atlantis", "Atlantide", 1, goals, rewards);
            EditorUtility.SetDirty(quest);
        }

        public static void ApplyInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Apply the quest patch in the isolated verification project.");
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestPath);
            if (quest == null) throw new InvalidOperationException("Missing C1 quest.");
            ConfigureQuest(quest);
            // Only add new UI keys; existing translations and retired entries remain untouched.
            foreach (string id in new[] { "gf01_leave_cells", ClosingObjectiveId })
            {
                var goal = quest.FindObjective(id);
                ChapterOneOpeningContentBuilder.AddText("GameData", goal.Description.EntryKey,
                    goal.Description.ItalianFallback, goal.Description.ItalianFallback);
            }
            var departure = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(
                "Assets/GameData/Story/Chapter01/Sequences/CellsDeparture.asset");
            if (departure == null) throw new InvalidOperationException("Missing Cells departure.");
            var serialized = new SerializedObject(departure);
            var conditions = serialized.FindProperty("prerequisites").FindPropertyRelative("conditions");
            for (int i = conditions.arraySize - 1; i >= 0; i--)
            {
                var condition = conditions.GetArrayElementAtIndex(i);
                if (condition.FindPropertyRelative("kind").intValue == (int)StoryConditionKind.PointOfInterestDiscovered)
                    conditions.DeleteArrayElementAtIndex(i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(departure);
            AssetDatabase.SaveAssets();
            Debug.Log("C1 quest and Cells gate patched without rebuilding scenes or prefabs.");
        }

        private static QuestObjectiveDefinition Goal(string id, string text, QuestObjectiveKind kind, string target)
        {
            var goal = new QuestObjectiveDefinition();
            goal.Configure(id, text, text, 1, configuredKind: kind, configuredTargetId: target);
            return goal;
        }
    }
}
