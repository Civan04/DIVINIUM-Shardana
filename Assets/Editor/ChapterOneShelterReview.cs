using System;
using System.Linq;
using DiviniumShardana.Dialogue;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneShelterReview
    {
        public const string HouseName = "Sa domu de Mari Ermi";
        public const string ShelterGoalEnglish = "Find shelter in the village of Mari Ermi.";
        public const string ShelterGoalItalian = "Cerca un riparo nel villaggio di Mari Ermi.";

        public static void Apply()
        {
            try
            {
                if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode required.");
                UpdateText("UI_Story", "gf01.house.destination", HouseName, HouseName);
                UpdateText("UI_Story", "gf01.crossroads.location", "Mari Ermi", "Mari Ermi");
                UpdateText("Dialogue", "TXT_ND_C1_017_UI_03", ShelterGoalEnglish, ShelterGoalItalian);
                var objective = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneCrossroadsContentBuilder.Folder + "gf01_find_shelter.asset");
                objective.Nodes.Single(n => n.text?.EntryKey == "TXT_ND_C1_017_UI_03").text.Configure(
                    "TXT_ND_C1_017_UI_03", ShelterGoalEnglish, ShelterGoalItalian);
                EditorUtility.SetDirty(objective);
                AssetDatabase.SaveAssets();
                Debug.Log("SA DOMU REVIEW APPLIED: Mari Ermi labels and shelter objective; no playthrough.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void UpdateText(string collection, string key, string english, string italian)
        {
            foreach (string language in new[] { "en", "it" })
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/Localization/Tables/" + collection + "/" + collection + "_" + language + ".asset");
                if (table == null || table.GetEntry(key) == null) throw new InvalidOperationException("Missing localized entry: " + key);
                table.AddEntry(key, language == "en" ? english : italian);
                EditorUtility.SetDirty(table);
            }
        }
    }
}
