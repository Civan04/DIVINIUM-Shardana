using System.IO;
using DiviniumShardana.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Phase = DiviniumShardana.Audio.ChapterOneFinalMusic.MusicPhase;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneFinalMusicTests
    {
        [TestCase(false, false, false, false, false, false, false, false, false, false, Phase.None)]
        [TestCase(true, true, false, false, false, false, false, false, false, false, Phase.None)]
        [TestCase(true, false, false, false, false, false, false, false, true, false, Phase.ShoreDialogue)]
        [TestCase(true, false, false, false, false, false, false, false, true, true, Phase.ShoreReveal)]
        [TestCase(true, false, false, false, false, false, false, false, false, false, Phase.Village)]
        [TestCase(true, false, false, false, false, true, false, false, false, false, Phase.None)]
        [TestCase(true, false, false, false, false, true, true, true, false, false, Phase.None)]
        [TestCase(true, false, false, false, false, true, true, false, false, false, Phase.Shelter)]
        [TestCase(true, false, true, false, false, false, false, false, false, false, Phase.Credits)]
        [TestCase(true, false, true, true, false, false, false, false, false, false, Phase.None)]
        [TestCase(true, false, true, false, true, false, false, false, false, false, Phase.None)]
        [TestCase(true, true, true, false, false, false, false, false, false, false, Phase.None)]
        public void MusicFollowsPresentationWithoutWritingStoryState(bool ready, bool loading, bool ending, bool completed,
            bool saveError, bool house, bool prepared, bool preparing, bool shore, bool title, Phase expected)
            => Assert.That(ChapterOneFinalMusic.SelectPhase(ready, loading, ending, completed, saveError,
                house, prepared, preparing, shore, title), Is.EqualTo(expected));

        [TestCase("Shore_Intro", 15)] [TestCase("Shore_Dialogue_Loop", 30)] [TestCase("Shore_Reveal", 36)]
        [TestCase("MariErmi_Loop", 110)] [TestCase("Shelter_Loop", 68.57145)] [TestCase("Credits_Loop", 88.88896)]
        public void ApprovedStereoCuesStreamWithoutLoadingTheWholeScoreIntoMemory(string cue, double seconds)
        {
            var path = ChapterOneFinalMusicRevision.Folder + "/" + cue + ".wav";
            Assert.That(File.Exists(path), Is.True);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            Assert.That(clip, Is.Not.Null); Assert.That(clip.channels, Is.EqualTo(2));
            Assert.That(clip.frequency, Is.EqualTo(44100)); Assert.That(clip.length, Is.EqualTo(seconds).Within(.01));
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
            Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
            Assert.That(importer.defaultSampleSettings.preloadAudioData, Is.False);
            Assert.That(importer.forceToMono, Is.False);
        }
    }
}
