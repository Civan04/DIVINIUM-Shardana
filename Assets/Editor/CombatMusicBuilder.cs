using System;
using DiviniumShardana.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Editor
{
    public static class CombatMusicBuilder
    {
        private const string CombatPrefabPath =
            "Assets/Prefabs/UI/CombatView.prefab";
        private const string BattleTrackPath =
            "Assets/Audio/Music/Bronze and Dust - Generic Battle Theme.mp3";
        private const string MixerPath = "Assets/Audio/MainAudioMixer.mixer";

        [MenuItem("DIVINIUM/Combat/Configure Generic Battle Music")]
        public static void Build()
        {
            AudioClip battleTrack = AssetDatabase.LoadAssetAtPath<AudioClip>(
                BattleTrackPath);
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
                    1f,
                    0.75f,
                    0.45f);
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
