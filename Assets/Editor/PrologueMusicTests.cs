using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class PrologueMusicTests
    {
        [Test]
        public void ApprovedPrologueUsesFullIntroAndUnfadedLoop()
        {
            var definition = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(PrologueMusicBuilder.SlideshowPath);
            Assert.That(definition.IsValid(out var error), Is.True, error);
            Assert.That(AssetDatabase.GetAssetPath(definition.MusicIntro), Is.EqualTo(PrologueMusicBuilder.IntroPath));
            Assert.That(AssetDatabase.GetAssetPath(definition.MusicLoop), Is.EqualTo(PrologueMusicBuilder.LoopPath));
            Assert.That(definition.MusicIntro.samples, Is.EqualTo(3810240));
            Assert.That(definition.MusicLoop.samples, Is.EqualTo(3386880));
            Assert.That(definition.Slides.Count, Is.EqualTo(12));
            foreach (var clip in new[] { definition.MusicIntro, definition.MusicLoop })
            {
                Assert.That(clip.channels, Is.EqualTo(2));
                Assert.That(clip.frequency, Is.EqualTo(44100));
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
                Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
                Assert.That(importer.defaultSampleSettings.preloadAudioData && !importer.loadInBackground, Is.True);
            }
        }

        [Test]
        public void PrefabHasTwoSeparateSourcesAndMusicRouting()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrologueMusicBuilder.PrefabPath);
            var player = root.GetComponent<NarrativeMusicPlayer>();
            Assert.That(player, Is.Not.Null);
            Assert.That(root.GetComponent<NarrativeSlideshowController>().MusicPlayer, Is.SameAs(player));
            Assert.That(root.GetComponents<NarrativeMusicPlayer>().Length, Is.EqualTo(1));
            Assert.That(root.GetComponents<AudioSource>().Length, Is.EqualTo(2));
            Assert.That(player.IntroSource, Is.Not.SameAs(player.LoopSource));
            Assert.That(player.MusicMixerGroup.name, Is.EqualTo("Music"));
            Assert.That(player.IntroSource.loop, Is.False);
            Assert.That(player.LoopSource.loop, Is.True);
            foreach (var source in new[] { player.IntroSource, player.LoopSource })
            {
                Assert.That(source.playOnAwake, Is.False);
                Assert.That(source.outputAudioMixerGroup, Is.SameAs(player.MusicMixerGroup));
                Assert.That(source.spatialBlend, Is.Zero);
                Assert.That(source.clip, Is.Null);
            }
        }

        [Test]
        public void IntroWithoutLoopIsRejectedButSilentSlideshowsRemainValid()
        {
            var definition = ScriptableObject.CreateInstance<NarrativeSlideshowDefinition>();
            var clip = AudioClip.Create("test", 64, 1, 44100, false);
            try
            {
                definition.Configure("test", true, new[] { new NarrativeSlide() });
                Assert.That(definition.IsValid(out _), Is.True);
                definition.ConfigureMusic(clip, null);
                Assert.That(definition.IsValid(out _), Is.False);
                definition.ConfigureMusic(null, clip);
                Assert.That(definition.IsValid(out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(clip);
            }
        }
    }
}
