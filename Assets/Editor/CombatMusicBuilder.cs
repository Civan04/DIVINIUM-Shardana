using System;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Editor
{
    public static class CombatMusicBuilder
    {
        private const string CombatPrefabPath =
            "Assets/Prefabs/UI/CombatView.prefab";
        public const string BattleTrackPath = "Assets/Audio/Music/Battle/Battle_Loop.wav";
        public const string BattleIntroPath = "Assets/Audio/Music/Battle/Battle_Intro.wav";
        public const string OrdealTrackPath = "Assets/Audio/Music/Ordeal/Ordeal_Loop.wav";
        public const string OrdealIntroPath = "Assets/Audio/Music/Ordeal/Ordeal_Intro.wav";
        public const string ArenaTrackPath = "Assets/Audio/Music/Arena/Arena_Loop.wav";
        public const string ArenaIntroPath = "Assets/Audio/Music/Arena/Arena_Intro.wav";
        private const string MixerPath = "Assets/Audio/MainAudioMixer.mixer";

        [MenuItem("DIVINIUM/Combat/Configure Generic Battle Music")]
        public static void Build()
        {
            AudioClip battleTrack = PrologueMusicBuilder.Import(BattleTrackPath);
            AudioClip battleIntro = PrologueMusicBuilder.Import(BattleIntroPath);
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(
                MixerPath);
            if (battleTrack == null || mixer == null)
            {
                throw new InvalidOperationException(
                    "Generic battle track or MainAudioMixer is missing.");
            }

            AudioMixerGroup[] groups = mixer.FindMatchingGroups("Music");
            if (groups == null || groups.Length == 0)
            {
                throw new InvalidOperationException(
                    "MainAudioMixer has no Music group.");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(
                CombatPrefabPath);
            try
            {
                CombatController controller =
                    root.GetComponent<CombatController>();
                if (controller == null)
                {
                    throw new InvalidOperationException(
                        "CombatView prefab has no CombatController.");
                }

                CombatMusicPlayer player =
                    root.GetComponent<CombatMusicPlayer>();
                if (player == null)
                {
                    player = root.AddComponent<CombatMusicPlayer>();
                }

                AudioSource source = player.AudioSource ??
                    FindExistingMusicSource(root, groups[0], battleTrack);
                if (source == null)
                {
                    source = root.AddComponent<AudioSource>();
                }

                player.Configure(
                    source,
                    battleTrack,
                    groups[0],
                    player.TargetVolume,
                    player.FadeInDuration,
                    player.FadeOutDuration);
                player.ConfigureIntro(player.IntroSource ?? root.AddComponent<AudioSource>(), battleIntro);
                controller.ConfigureMusicPlayer(player);
                EditorUtility.SetDirty(player);
                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(source);
                PrefabUtility.SaveAsPrefabAsset(root, CombatPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Configured generic combat music on CombatView.prefab.");
        }

        [MenuItem("DIVINIUM/Story/Assign Approved Arena and Battle Music (preserve layout)")]
        public static void BuildApprovedPackage()
        {
            Build();
            var ordeal = AssetDatabase.LoadAssetAtPath<EncounterDefinition>("Assets/GameData/Combat/Encounters/gf01_ordeal.asset");
            if (ordeal == null) throw new InvalidOperationException("Ordalia encounter is missing.");
            ordeal.ConfigureMusic(EncounterMusicMode.Override,
                PrologueMusicBuilder.Import(OrdealIntroPath), PrologueMusicBuilder.Import(OrdealTrackPath));
            EditorUtility.SetDirty(ordeal);
            var opening = PrologueMusicBuilder.Import(ArenaIntroPath);
            var loop = PrologueMusicBuilder.Import(ArenaTrackPath);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity");
            var root = scene.GetRootGameObjects().FirstOrDefault(value => value.name == "Arena Music");
            if (root == null) root = new GameObject("Arena Music");
            var player = root.GetComponent<NarrativeMusicPlayer>() ?? root.AddComponent<NarrativeMusicPlayer>();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            player.Configure(player.IntroSource ?? root.AddComponent<AudioSource>(),
                player.LoopSource ?? root.AddComponent<AudioSource>(), mixer.FindMatchingGroups("Music")[0]);
            var controller = root.GetComponent<SceneMusicController>() ?? root.AddComponent<SceneMusicController>();
            controller.Configure(player, loop);
            controller.ConfigureIntro(opening, true);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Arena music.");
            AssetDatabase.SaveAssets();
        }

        public static void RunApprovedPackageFromCommandLine()
        {
            try
            {
                if (Application.companyName != "Divinium Save Verification")
                    throw new InvalidOperationException("Use the isolated verification project.");
                BuildApprovedPackage(); EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        public static void RunFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static AudioSource FindExistingMusicSource(
            GameObject root,
            AudioMixerGroup musicGroup,
            AudioClip battleTrack)
        {
            AudioSource[] sources = root.GetComponents<AudioSource>();
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i].outputAudioMixerGroup == musicGroup ||
                    sources[i].clip == battleTrack)
                {
                    return sources[i];
                }
            }
            return null;
        }
    }
}
