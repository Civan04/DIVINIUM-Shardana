using DiviniumShardana.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class UIAudioProfileTests
    {
        private const string ProfilePath =
            "Assets/Resources/UI/DiviniumUIAudioProfile.asset";
        private const string MixerPath = "Assets/Audio/MainAudioMixer.mixer";

        private static readonly string[] UiClipPaths =
        {
            "Assets/Audio/UI/click_001.ogg",
            "Assets/Audio/UI/back_001.ogg",
            "Assets/Audio/UI/select_001.ogg",
            "Assets/Audio/UI/error_001.wav"
        };

        [Test]
        public void SharedProfileHasDistinctBalancedCuesAndUiRouting()
        {
            UIAudioProfile profile = AssetDatabase.LoadAssetAtPath<
                UIAudioProfile>(ProfilePath);
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(
                MixerPath);

            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.HasCoreCues, Is.True);
            Assert.That(profile.Mixer, Is.SameAs(mixer));
            Assert.That(profile.MixerGroupName, Is.EqualTo("UI"));

            UIAudioCue submit = profile.GetCue(UISound.Submit);
            UIAudioCue back = profile.GetCue(UISound.Back);
            UIAudioCue hover = profile.GetCue(UISound.Hover);
            UIAudioCue error = profile.GetCue(UISound.Error);
            Assert.That(submit.AccentClip, Is.Not.Null);
            Assert.That(submit.AccentClip, Is.Not.SameAs(submit.PrimaryClip));
            Assert.That(error.PrimaryClip, Is.Not.SameAs(back.PrimaryClip));
            Assert.That(hover.Volume, Is.LessThan(back.Volume));
            Assert.That(back.Volume, Is.LessThan(submit.Volume));
            Assert.That(error.MinimumInterval, Is.GreaterThan(0f));
        }

        [Test]
        public void UiClipsArePreloadedUncompressedAndMono()
        {
            for (int i = 0; i < UiClipPaths.Length; i++)
            {
                AudioImporter importer = AssetImporter.GetAtPath(
                    UiClipPaths[i]) as AudioImporter;
                Assert.That(importer, Is.Not.Null, UiClipPaths[i]);
                AudioImporterSampleSettings settings =
                    importer.defaultSampleSettings;
                Assert.That(importer.forceToMono, Is.True, UiClipPaths[i]);
                Assert.That(importer.loadInBackground, Is.False, UiClipPaths[i]);
                Assert.That(settings.preloadAudioData, Is.True, UiClipPaths[i]);
                Assert.That(
                    settings.loadType,
                    Is.EqualTo(AudioClipLoadType.DecompressOnLoad),
                    UiClipPaths[i]);
                Assert.That(
                    settings.compressionFormat,
                    Is.EqualTo(AudioCompressionFormat.PCM),
                    UiClipPaths[i]);
            }
        }
    }
}
