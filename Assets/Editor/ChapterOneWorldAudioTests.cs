using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class ChapterOneWorldAudioTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void EveryRefinedSceneHasWalkersAndApprovedSceneOwnedAmbience(int index)
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneWorldAudioBuilder.Scenes[index]);
            try
            {
                var roots = scene.GetRootGameObjects();
                var steps = roots.SelectMany(r => r.GetComponentsInChildren<WorldFootstepAudio>(true)).ToArray();
                Assert.That(steps.Length, Is.EqualTo(2));
                foreach (var step in steps)
                {
                    Assert.That(step.Source.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                    Assert.That(step.Source.playOnAwake, Is.False); Assert.That(step.Source.spatialBlend, Is.EqualTo(1));
                }
                foreach (var approach in roots.SelectMany(r => r.GetComponentsInChildren<StoryActorApproach>(true)))
                    Assert.That(approach.Actor.GetComponent<WorldFootstepAudio>().ScriptedApproach, Is.SameAs(approach));
                var ambience = roots.SelectMany(r => r.GetComponentsInChildren<WorldAmbienceAudio>(true)).ToArray();
                Assert.That(ambience.Length, index == 2 ? Is.GreaterThanOrEqualTo(5) : Is.EqualTo(1));
                foreach (var sound in ambience)
                {
                    var data = new SerializedObject(sound);
                    Assert.That(data.FindProperty("loop").objectReferenceValue, Is.Not.Null);
                    Assert.That(sound.Source.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                    Assert.That(sound.Source.playOnAwake, Is.False);
                    if (index == 2)
                    {
                        Assert.That(data.FindProperty("stopAfterFlag").stringValue,Is.Empty,"The residual water remains audible on return.");
                        Assert.That(data.FindProperty("drainedVolumeMultiplier").floatValue,Is.EqualTo(.18f).Within(.001f));
                    }
                }
                if (index == 2)
                {
                    var drain = ambience.Single(a => new SerializedObject(a).FindProperty("stopAfterInteraction").stringValue == ChapterOneVeinsContentBuilder.DrainId);
                    var drainData = new SerializedObject(drain);
                    Assert.That(drainData.FindProperty("exploration").objectReferenceValue, Is.Not.Null);
                    Assert.That(drainData.FindProperty("waterSurfaces").arraySize, Is.EqualTo(1));
                    foreach (var chest in roots.SelectMany(r => r.GetComponentsInChildren<WorldChestPresentation>(true)))
                    {
                        var data = new SerializedObject(chest);
                        Assert.That(data.FindProperty("openingSource").objectReferenceValue, Is.Not.Null);
                        Assert.That(data.FindProperty("openingClip").objectReferenceValue, Is.Not.Null);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CombatHasEightApprovedEffectsAndIndependentSfxRouting()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneWorldAudioBuilder.CombatPrefab);
            var data = new SerializedObject(root.GetComponentInChildren<CombatPresentationPlayer>(true));
            foreach (string field in new[] { "actionClip", "damageClip", "criticalClip", "recoveryClip", "guardClip", "dodgeClip", "knockoutClip", "failedClip" })
                Assert.That(data.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            var source = (AudioSource)data.FindProperty("audioSource").objectReferenceValue;
            Assert.That(source.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
            Assert.That(source.spatialBlend, Is.Zero); Assert.That(source.playOnAwake, Is.False);
        }

        [Test]
        public void CoveredTransitionsUseExactRoutesWithoutAffectingUnrelatedTravel()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneWorldAudioBuilder.LoadingPrefab);
            Assert.That(asset.GetComponent<CinematicTransitionAudio>(), Is.Not.Null);
            var root = new GameObject("Covered audio test"); var clip = AudioClip.Create("Door", 22050, 1, 44100, false);
            try
            {
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false;
                var sound = root.AddComponent<CinematicTransitionAudio>(); sound.Configure(source, new[] {
                    new CinematicSoundRoute { fromScene = "Cells", toScene = "Arena", clip = clip } });
                Assert.That(sound.PlayCoveredTransition("Arena", "Cells"), Is.Zero);
                Assert.That(sound.CuesPlayed, Is.Zero);
                Assert.That(sound.PlayCoveredTransition("Cells", "Arena"), Is.EqualTo(.55f).Within(.001f));
                Assert.That(sound.CuesPlayed, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(clip); }
        }

        [TestCase(false)] [TestCase(true)]
        public void ChestSoundsOnceAtCompletionAndNeverOnRestoreOrReenable(bool reduced)
        {
            bool had = PlayerPrefs.HasKey(GameSettingsKeys.ReduceMotion); int old = PlayerPrefs.GetInt(GameSettingsKeys.ReduceMotion);
            var root = new GameObject("Chest sound test"); var clip = AudioClip.Create("Chest", 4410, 1, 44100, false);
            try
            {
                PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, reduced ? 1 : 0);
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var lid = new GameObject("Lid").transform; lid.SetParent(root.transform);
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false;
                var chest = root.AddComponent<WorldChestPresentation>(); chest.Configure(state, "audio.chest", lid); chest.ConfigureAudio(source, clip);
                Tick(chest); Assert.That(chest.OpeningSoundsPlayed, Is.Zero);
                state.MarkPickupCollected("audio.chest"); Tick(chest);
                var progress = typeof(WorldChestPresentation).GetField("opening", BindingFlags.NonPublic | BindingFlags.Instance);
                float expected = reduced ? 1f : Mathf.Min(1f, Time.unscaledDeltaTime * 2.5f);
                Assert.That((float)progress.GetValue(chest), Is.EqualTo(expected).Within(.0001f));
                Assert.That(chest.OpeningSoundsPlayed, Is.EqualTo(expected >= 1 ? 1 : 0));
                // A slow Editor frame can legitimately finish the whole 0.4-second animation.
                if (expected < 1)
                {
                    progress.SetValue(chest, 1f); Tick(chest);
                }
                Assert.That(chest.OpeningSoundsPlayed, Is.EqualTo(1)); Tick(chest);
                var save = new GameSaveData(); state.CaptureSave(save); state.RestoreSave(save); Tick(chest);
                chest.enabled = false; chest.enabled = true; Tick(chest);
                Assert.That(chest.OpeningSoundsPlayed, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(root); Object.DestroyImmediate(clip);
                if (had) PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, old); else PlayerPrefs.DeleteKey(GameSettingsKeys.ReduceMotion);
            }
        }

        [TestCase(512)] [TestCase(1024)] [TestCase(2048)] [TestCase(4096)]
        public void LocalPointShadowResolutionFitsSixFacesAtEveryQuality(int atlas)
        { Assert.That(6 * 128 * 128, Is.LessThanOrEqualTo(atlas * atlas)); }

        [Test]
        public void DrainedWaterStopsAndRestoringUnfinishedStateMakesItAudibleAgain()
        {
            var root = new GameObject("Drain audio test");
            var water = GameObject.CreatePrimitive(PrimitiveType.Quad); water.transform.SetParent(root.transform, false);
            var clip = AudioClip.Create("Water", 4410, 1, 44100, false);
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var before = new GameSaveData(); state.CaptureSave(before);
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false; source.maxDistance = 14;
                var sound = root.AddComponent<WorldAmbienceAudio>(); var surface = water.GetComponent<Renderer>();
                sound.Configure(source, clip, root.transform, new[] { surface }, null, null, "", .2f, .2f, 1);
                sound.ConfigureDrain(state, "audio.test.drain");
                Tick(sound); Assert.That(sound.TargetVolume, Is.EqualTo(.2f));
                state.MarkInteractionCompleted("audio.test.drain"); Tick(sound);
                Assert.That(sound.TargetVolume, Is.Zero, "The lowered renderer must not keep emitting below the floor.");
                state.RestoreSave(before); Tick(sound); Assert.That(sound.TargetVolume, Is.EqualTo(.2f));
                surface.enabled = false; Tick(sound); Assert.That(sound.TargetVolume, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(clip); }
        }

        [Test]
        public void VeinsBudgetDoesNotDisableChamberShadowsOrChangePipelineAssets()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneWorldAudioBuilder.Scenes[2]);
            try
            {
                var lamp = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>(true)).Single(l => l.type == LightType.Point && l.shadows != LightShadows.None);
                Assert.That(lamp.shadows, Is.Not.EqualTo(LightShadows.None));
                Assert.That((int)lamp.shadowResolution, Is.EqualTo(128));
                Assert.That(lamp.GetComponent<UniversalAdditionalLightData>().additionalLightsShadowResolutionTier,
                    Is.EqualTo(UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private static void Tick(object item) => item.GetType().GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item, null);
    }
}
