using System;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatMusicTests
    {
        private const string CombatPrefabPath =
            "Assets/Prefabs/UI/CombatView.prefab";
        private const string BattleTrackPath =
            "Assets/Audio/Music/Bronze and Dust - Generic Battle Theme.mp3";

        [Test]
        public void EncounterModesResolveGenericSilentAndOverrideMusic()
        {
            EncounterDefinition encounter =
                ScriptableObject.CreateInstance<EncounterDefinition>();
            AudioClip generic = AudioClip.Create("Generic", 64, 1, 44100, false);
            AudioClip custom = AudioClip.Create("Custom", 64, 1, 44100, false);
            try
            {
                ConfigureEncounter(encounter, EncounterMusicMode.Generic, null);
                Assert.That(
                    encounter.ResolveBattleMusic(generic),
                    Is.SameAs(generic));

                ConfigureEncounter(encounter, EncounterMusicMode.Silent, null);
                Assert.That(encounter.ResolveBattleMusic(generic), Is.Null);

                ConfigureEncounter(encounter, EncounterMusicMode.Override, custom);
                Assert.That(
                    encounter.ResolveBattleMusic(generic),
                    Is.SameAs(custom));

                ConfigureEncounter(encounter, EncounterMusicMode.Override, null);
                Assert.That(
                    encounter.ResolveBattleMusic(generic),
                    Is.SameAs(generic));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(encounter);
                UnityEngine.Object.DestroyImmediate(generic);
                UnityEngine.Object.DestroyImmediate(custom);
            }
        }

        [Test]
        public void CombatPrefabRoutesStreamingTrackThroughMusicMixer()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                CombatPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            CombatController controller =
                prefab.GetComponent<CombatController>();
            CombatMusicPlayer player =
                prefab.GetComponent<CombatMusicPlayer>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(player, Is.Not.Null);
            Assert.That(controller.MusicPlayer, Is.SameAs(player));
            Assert.That(player.GenericBattleClip, Is.Not.Null);
            Assert.That(player.AudioSource, Is.Not.Null);
            Assert.That(player.MusicMixerGroup, Is.Not.Null);
            Assert.That(player.MusicMixerGroup.name, Is.EqualTo("Music"));
            Assert.That(
                player.AudioSource.outputAudioMixerGroup,
                Is.SameAs(player.MusicMixerGroup));
            Assert.That(player.AudioSource.loop, Is.True);
            Assert.That(player.AudioSource.playOnAwake, Is.False);
            Assert.That(player.AudioSource.ignoreListenerPause, Is.True);
            Assert.That(prefab.GetComponents<AudioSource>().Length, Is.GreaterThanOrEqualTo(2));

            AudioImporter importer = AssetImporter.GetAtPath(BattleTrackPath)
                as AudioImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(
                importer.defaultSampleSettings.loadType,
                Is.EqualTo(AudioClipLoadType.Streaming));
            Assert.That(importer.loadInBackground, Is.True);
        }

        private static void ConfigureEncounter(
            EncounterDefinition encounter,
            EncounterMusicMode mode,
            AudioClip musicOverride)
        {
            encounter.Configure(
                "music_test",
                "Music Test",
                "Test Musica",
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                Array.Empty<EncounterEnemyEntry>(),
                true,
                1f,
                Array.Empty<EncounterItemReward>(),
                1,
                mode,
                musicOverride);
        }
    }
}
