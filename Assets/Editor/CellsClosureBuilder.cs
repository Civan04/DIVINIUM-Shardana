using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Inventory;
using DiviniumShardana.Quests;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CellsClosureBuilder
    {
        public const string WeightPath = "Assets/GameData/Items/KeyItems/gf01_inscribed_weight.asset";
        public static readonly string[] RetiredIds = { "gf01_cell_wall", "gf01_cell_bowl", "gf01_cell_chains", "gf01_neighboring_cell" };

        public static void ApplyFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification project.");
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Chapter 1/Close Cells Interactions")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/GameData/Items/KeyItems"))
                AssetDatabase.CreateFolder("Assets/GameData/Items", "KeyItems");
            var key = AssetDatabase.LoadAssetAtPath<KeyItemDefinition>(WeightPath);
            if (key == null)
            {
                key = ScriptableObject.CreateInstance<KeyItemDefinition>();
                key.Configure(CellsOpeningDirector.WeightId, "Small inscribed weight", "Piccolo peso inciso",
                    "A small weight recovered from the confiscated objects in the cell. Its engraved surface can be felt beneath a thumb.",
                    "Un piccolo peso recuperato dal deposito della cella. Le incisioni si sentono sotto il pollice.", true);
                AssetDatabase.CreateAsset(key, WeightPath);
                var data = new SerializedObject(key);
                data.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath).Find(key.ItemId);
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            if (!key.IsProtectedStoryObject || key.ItemId != CellsOpeningDirector.WeightId)
                throw new InvalidOperationException("Existing Weight definition has incompatible ownership; preserve it for review.");
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            if (catalog.Find(key.ItemId) == null)
            { catalog.Configure(catalog.Items.Concat(new[] { key }).ToArray()); EditorUtility.SetDirty(catalog); }
            else if (catalog.Find(key.ItemId) != key) throw new InvalidOperationException("Duplicate Weight definition.");
            foreach (var text in new[] { key.DisplayName, key.Description })
                ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, text.EnglishFallback, text.ItalianFallback);
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.tutorial.utilities", "Useful controls", "Comandi utili");
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.tutorial.sprint", "to run", "per correre");
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.tutorial.journal", "to open the Journal", "per aprire il Diario");
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "cells.tutorial.pause", "to pause", "per mettere in pausa");
            string originalScene = File.ReadAllText(ChapterOneCellsOpeningBuilder.ScenePath);
            var scene = EditorSceneManager.OpenScene(ChapterOneCellsOpeningBuilder.ScenePath);
            var points = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WorldPointOfInterestInteractable>(true)).ToArray();
            if (points.Any(point => !RetiredIds.Contains(point.PointOfInterestId) || !string.IsNullOrWhiteSpace(point.ProgressFlag)))
                throw new InvalidOperationException("Unexpected Cells interaction: review it before removing anything.");
            var changedRecords = new HashSet<string>();
            var removedRecords = new HashSet<string>();
            string Id(Object value) => GlobalObjectId.GetGlobalObjectIdSlow(value).targetObjectId.ToString(CultureInfo.InvariantCulture);
            foreach (var point in points)
            {
                var owner = point.gameObject;
                changedRecords.Add(Id(owner)); removedRecords.Add(Id(point));
                foreach (var listener in owner.GetComponents<QuestObjectiveProgressOnInteraction>())
                { removedRecords.Add(Id(listener)); Object.DestroyImmediate(listener); }
                foreach (var collider in owner.GetComponents<Collider>().Where(collider => collider.isTrigger))
                { removedRecords.Add(Id(collider)); Object.DestroyImmediate(collider); }
                Object.DestroyImmediate(point);
            }
            if (points.Length > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the narrow Cells cleanup.");
                PreserveOtherRecords(originalScene, changedRecords, removedRecords);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CELLS CLOSURE: protected inventory presentation, four obsolete inspections removed; models, physical collisions, quests and departure preserved.");
        }

        private static void PreserveOtherRecords(string original, HashSet<string> changed, HashSet<string> removed)
        {
            string path = ChapterOneCellsOpeningBuilder.ScenePath;
            string output = MergeSceneRecords(original, File.ReadAllText(path), changed, removed);
            File.WriteAllText(path, output, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        internal static string MergeSceneRecords(string original, string serialized, HashSet<string> changed, HashSet<string> removed)
        {
            // Unity also serializes unrelated new defaults and prefab overrides; retain those records verbatim.
            var pattern = new Regex(@"^--- !u!\d+ &(?<id>-?\d+)(?: stripped)?\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var before = pattern.Matches(original).Cast<Match>().ToArray();
            var after = pattern.Matches(serialized).Cast<Match>()
                .ToDictionary(match => match.Groups["id"].Value, match => match.Value);
            if (before.Length == 0 || after.Keys.Except(before.Select(match => match.Groups["id"].Value)).Any() ||
                changed.Any(id => !after.ContainsKey(id)) || removed.Any(after.ContainsKey))
                throw new InvalidOperationException("Unexpected native scene records: retain the isolated copy for review.");
            var output = new StringBuilder(original.Substring(0, before[0].Index));
            foreach (var match in before)
            {
                string id = match.Groups["id"].Value;
                if (!removed.Contains(id)) output.Append(changed.Contains(id) ? after[id] : match.Value);
            }
            return output.ToString();
        }
    }
}
