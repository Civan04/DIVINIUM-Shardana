using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneFinalMusicRevision
    {
        public const string Folder = "Assets/Audio/Music/ChapterOneFinaleR2";
        [Serializable] private sealed class Approval { public bool listening_approved; }
        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); AssetDatabase.Refresh();
                var approval = JsonUtility.FromJson<Approval>(File.ReadAllText("Audio/ChapterOneFinaleR2/Approval.json"));
                if (!approval.listening_approved) throw new InvalidDataException("Recordings must be approved before integration.");
                ConfigureImports();
                ApplyToExistingScenes(); AssetDatabase.SaveAssets();
                Debug.Log("C1 APPROVED FINAL MUSIC INTEGRATED"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        internal static void ConfigureImports()
        {
            foreach (var path in Directory.GetFiles(Folder, "*.wav"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = false;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false; importer.loadInBackground = true;
                importer.SaveAndReimport();
            }
        }

        internal static void ApplyToExistingScenes()
        {
            foreach (var path in new[] { ChapterOneTerritoryBuilder.ScenePath, ChapterOneAlphaClosureBuilder.House })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var music = all.Select(t => t.GetComponent<ChapterOneFinalMusic>()).Single(m => m != null);
                var data = new SerializedObject(music);
                var player = (NarrativeMusicPlayer)data.FindProperty("player").objectReferenceValue;
                AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "/" + name + ".wav")
                    ?? throw new InvalidDataException("Missing approved runtime cue: " + name);
                music.Configure(player, Clip("Shore_Dialogue_Loop"), Clip("MariErmi_Loop"), Clip("Shelter_Loop"), Clip("Credits_Loop"),
                    path == ChapterOneAlphaClosureBuilder.House);
                music.ConfigureShore(Clip("Shore_Intro"), Clip("Shore_Reveal"));
                EditorUtility.SetDirty(music); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
            }
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_Credits");
            foreach (var table in collection.StringTables)
            {
                bool italian = table.LocaleIdentifier.Code == "it";
                foreach (var entry in table.Values.Where(e => e.LocalizedValue.Contains("Nox_Sound") && !e.LocalizedValue.Contains("FluidR3")))
                    ((StringTableEntry)entry).Value = entry.LocalizedValue + (italian ?
                        "\nTimbri delle musiche finali: FluidR3 GM, Frank Wen, licenza MIT. Composizioni originali per DIVINIUM: SHARDANA." :
                        "\nFinale music instrument samples: FluidR3 GM, Frank Wen, MIT license. Original compositions for DIVINIUM: SHARDANA.");
                EditorUtility.SetDirty(table);
            }
        }
    }
}
