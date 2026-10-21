using System;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Editor
{
    public static class PrologueMusicBuilder
    {
        public const string IntroPath = "Assets/Audio/Music/Prologue/Prologue_Intro.wav";
        public const string LoopPath = "Assets/Audio/Music/Prologue/Prologue_Loop.wav";
        public const string SlideshowPath = "Assets/GameData/Story/Chapter01/Slideshows/Prologue.asset";
        public const string PrefabPath = "Assets/Resources/UI/NarrativeSlideshow.prefab";

        [MenuItem("DIVINIUM/Story/Configure Prologue Music (preserve layout)")]
        public static void Build()
        {
            AudioClip intro = Import(IntroPath);
            AudioClip loop = Import(LoopPath);
            var slideshow = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(SlideshowPath);
            if (slideshow == null) throw new InvalidOperationException("Prologue slideshow is missing.");
            slideshow.ConfigureMusic(intro, loop);
            EditorUtility.SetDirty(slideshow);
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                ConfigurePlayer(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        public static void ConfigurePlayer(GameObject root)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");
            AudioMixerGroup[] groups = mixer != null ? mixer.FindMatchingGroups("Music") : null;
            if (groups == null || groups.Length == 0)
                throw new InvalidOperationException("Music mixer group is missing.");
            var player = root.GetComponent<NarrativeMusicPlayer>() ?? root.AddComponent<NarrativeMusicPlayer>();
            AudioSource intro = player.IntroSource ?? root.AddComponent<AudioSource>();
            AudioSource loop = player.LoopSource ?? root.AddComponent<AudioSource>();
            player.Configure(intro, loop, groups[0]);
            root.GetComponent<NarrativeSlideshowController>().ConfigureMusicPlayer(player);
        }

        internal static AudioClip Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Music export is missing: " + path);
            // Fully resident PCM keeps the short intro and scheduled loop sample-accurate.
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        public static void RunFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        public static void RunApprovedPackageFromCommandLine()
        {
            try { Build(); MainMenuMusicBuilder.Build(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }
    }
}
