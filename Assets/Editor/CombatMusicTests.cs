using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatMusicTests
    {
        private const string CombatPrefabPath =
            "Assets/Prefabs/UI/CombatView.prefab";
        private const string BattleTrackPath =
            CombatMusicBuilder.BattleTrackPath;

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
        public void CombatPrefabRoutesApprovedPcmIntroAndLoopThroughMusicMixer()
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
            Assert.That(player.AudioSource.ignoreListenerPause, Is.False);
            Assert.That(player.GenericBattleClip, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(BattleTrackPath)));
            Assert.That(player.GenericBattleIntro, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.BattleIntroPath)));
            Assert.That(player.IntroSource, Is.Not.Null.And.Not.SameAs(player.AudioSource));
            Assert.That(player.IntroSource.loop, Is.False);
            Assert.That(player.IntroSource.ignoreListenerPause, Is.False);
            Assert.That(player.IntroSource.outputAudioMixerGroup, Is.SameAs(player.MusicMixerGroup));
            Assert.That(prefab.GetComponents<AudioSource>().Length, Is.GreaterThanOrEqualTo(2));

            AudioImporter importer = AssetImporter.GetAtPath(BattleTrackPath)
                as AudioImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(
                importer.defaultSampleSettings.loadType,
                Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
            Assert.That(importer.loadInBackground, Is.False);
        }

        [Test]
        public void IntroSelectionFollowsOverrideSilentAndGenericFallback()
        {
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            var intro = AudioClip.Create("Intro", 64, 1, 44100, false);
            var loop = AudioClip.Create("Loop", 64, 1, 44100, false);
            try
            {
                encounter.ConfigureMusic(EncounterMusicMode.Generic, null, null);
                Assert.That(encounter.ResolveBattleMusicIntro(intro), Is.SameAs(intro));
                encounter.ConfigureMusic(EncounterMusicMode.Silent, intro, loop);
                Assert.That(encounter.ResolveBattleMusicIntro(intro), Is.Null);
                encounter.ConfigureMusic(EncounterMusicMode.Override, null, loop);
                Assert.That(encounter.ResolveBattleMusicIntro(intro), Is.Null);
                encounter.ConfigureMusic(EncounterMusicMode.Override, intro, null);
                Assert.That(encounter.ResolveBattleMusicIntro(loop), Is.SameAs(loop));
                encounter.ConfigureMusic(EncounterMusicMode.Override, intro, loop);
                Assert.That(encounter.ResolveBattleMusicIntro(null), Is.SameAs(intro));
            }
            finally { UnityEngine.Object.DestroyImmediate(encounter); UnityEngine.Object.DestroyImmediate(intro); UnityEngine.Object.DestroyImmediate(loop); }
        }

        [Test]
        public void OrdaliaHasItsOwnApprovedIntroAndLoop()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>("Assets/GameData/Combat/Encounters/gf01_ordeal.asset");
            Assert.That(encounter.MusicMode, Is.EqualTo(EncounterMusicMode.Override));
            Assert.That(encounter.BattleMusicOverride, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.OrdealTrackPath)));
            Assert.That(encounter.BattleMusicIntroOverride, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.OrdealIntroPath)));
        }

        [TestCase(CombatMusicBuilder.ArenaIntroPath, 96d)]
        [TestCase(CombatMusicBuilder.ArenaTrackPath, 85.333333333d)]
        [TestCase(CombatMusicBuilder.OrdealIntroPath, 76.8d)]
        [TestCase(CombatMusicBuilder.OrdealTrackPath, 68.266666667d)]
        [TestCase(CombatMusicBuilder.BattleIntroPath, 67.2d)]
        [TestCase(CombatMusicBuilder.BattleTrackPath, 59.733333333d)]
        public void ApprovedExportsRetainPcmTimingAndStereo(string path, double duration)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.channels, Is.EqualTo(2));
            Assert.That(clip.frequency, Is.EqualTo(44100));
            Assert.That((double)clip.samples / clip.frequency, Is.EqualTo(duration).Within(.0001));
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
            Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
        }

        [Test]
        public void ArenaOwnsItsMusicAndYieldsToTheEncounterPrelude()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity", OpenSceneMode.Additive);
            try
            {
                SceneMusicController music = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent(out SceneMusicController candidate)) { Assert.That(music, Is.Null); music = candidate; }
                Assert.That(music, Is.Not.Null);
                Assert.That(music.Intro, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaIntroPath)));
                Assert.That(music.Loop, Is.SameAs(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaTrackPath)));
                Assert.That(music.StopsForCombatMusic, Is.True);
                Assert.That(music.Player.MusicMixerGroup.name, Is.EqualTo("Music"));
                Assert.That(music.Player.IntroSource, Is.Not.SameAs(music.Player.LoopSource));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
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
