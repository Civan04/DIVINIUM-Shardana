using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class PersistentPartyStatusPrototypeBuilder
    {
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string StatusFolder =
            "Assets/GameData/Combat/Statuses";

        [MenuItem(
            "DIVINIUM/Combat/Rebuild Persistent Party Status Integration")]
        public static void Rebuild()
        {
            ConfigureStatusAssets();
            ConfigureLocalization();
            InstallInGameplay();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Persistent Party status integration rebuilt.");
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

        private static void ConfigureStatusAssets()
        {
            string[] guids = AssetDatabase.FindAssets(
                "t:StatusDefinition",
                new[] { StatusFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                StatusDefinition definition =
                    AssetDatabase.LoadAssetAtPath<StatusDefinition>(path);
                if (definition == null)
                {
                    continue;
                }

                var serializedDefinition =
                    new SerializedObject(definition);
                SerializedProperty persistence =
                    serializedDefinition.FindProperty("persistence");
                if (persistence == null)
                {
                    throw new MissingFieldException(
                        nameof(StatusDefinition),
                        "persistence");
                }

                bool persists =
                    definition.Category == StatusCategory.Negative &&
                    definition.DispelGroup == StatusDispelGroup.Common;
                persistence.enumValueIndex = persists
                    ? (int)StatusPersistence.BetweenBattles
                    : (int)StatusPersistence.CombatOnly;
                serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }
        }

        private static void InstallInGameplay()
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            PartyRosterComponent party =
                UnityEngine.Object.FindFirstObjectByType<
                    PartyRosterComponent>(
                    FindObjectsInactive.Include);
            CombatController combat =
                UnityEngine.Object.FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            if (party == null ||
                combat == null ||
                combat.ContentCatalog == null)
            {
                throw new MissingReferenceException(
                    "Gameplay is missing Party or Combat content references.");
            }

            party.ConfigureCombatContentCatalog(combat.ContentCatalog);
            EditorUtility.SetDirty(party);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureLocalization()
        {
            SetStringTableEntries(
                "UI_GameMenu",
                new Dictionary<string, LocalizedPair>
                {
                    ["inventory.no_removable_status"] = Pair(
                        "The selected member has no removable common status.",
                        "Il membro selezionato non ha status comuni rimovibili."),
                    ["inventory.effect_not_available"] = Pair(
                        "This effect cannot be used while exploring.",
                        "Questo effetto non pu\u00f2 essere usato durante l'esplorazione."),
                    ["party.status.ko"] = Pair("KO", "KO"),
                    ["party.conditions"] = Pair(
                        "Conditions",
                        "Condizioni")
                });
            SetStringTableEntries(
                "UI_Inn",
                new Dictionary<string, LocalizedPair>
                {
                    ["feedback.rested_paid"] = Pair(
                        "The party rested at {0} for {1} Bronze. HP and conditions were fully restored.",
                        "Il party ha riposato a {0} per {1} Bronzo. Gli HP e le condizioni sono stati ripristinati completamente."),
                    ["feedback.rested_free"] = Pair(
                        "The party rested at {0} free of charge. HP and conditions were fully restored.",
                        "Il party ha riposato gratuitamente a {0}. Gli HP e le condizioni sono stati ripristinati completamente."),
                    ["feedback.already_full"] = Pair(
                        "The party does not need to recover.",
                        "Il party non ha bisogno di cure.")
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
                throw new MissingReferenceException(
                    collectionName +
                    " localization collection is missing.");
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

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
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
