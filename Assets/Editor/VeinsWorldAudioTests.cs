using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class VeinsWorldAudioTests
    {
        [Test]
        public void SceneUsesApprovedSpatialSfxOnlyForTwoWalkersAndPhysicalMechanisms()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var steps = roots.SelectMany(r => r.GetComponentsInChildren<WorldFootstepAudio>(true)).ToArray();
                Assert.That(steps.Length, Is.EqualTo(2));
                var contacts = roots.SelectMany(r => r.GetComponentsInChildren<WorldMechanismContactAudio>(true)).ToArray();
                Assert.That(contacts.Length, Is.GreaterThanOrEqualTo(5));
                foreach (var path in System.IO.Directory.GetFiles(VeinsClosureBuilder.SfxPath, "*.ogg"))
                {
                    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                    var serialized = new SerializedObject(importer);
                    Assert.That((serialized.FindProperty("m_Normalize") ?? serialized.FindProperty("normalize")).boolValue, Is.False);
                    Assert.That(importer.defaultSampleSettings.preloadAudioData, Is.True);
                    Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
                }
                foreach (var output in steps.Select(s => s.Source).Concat(contacts.Select(c => c.Source)))
                {
                    Assert.That(output.outputAudioMixerGroup.name, Is.EqualTo("SFX"));
                    Assert.That(output.playOnAwake || output.loop, Is.False);
                    Assert.That(output.spatialBlend, Is.EqualTo(1));
                    Assert.That(output.dopplerLevel, Is.Zero);
                    Assert.That(output.pitch, Is.EqualTo(1));
                    Assert.That(output.volume, Is.GreaterThan(0).And.LessThan(.3f));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OpeningContactFiresOnceAfterCompletionButNeverForInitialPlacementOrDisable(bool reduceMotion)
        {
            bool had = PlayerPrefs.HasKey(GameSettingsKeys.ReduceMotion);
            int old = PlayerPrefs.GetInt(GameSettingsKeys.ReduceMotion);
            var root = new GameObject("Mechanism audio test");
            try
            {
                PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, reduceMotion ? 1 : 0);
                var world = root.AddComponent<ExplorationStateSaveComponent>();
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, "audio.test");
                var conditions = new StoryConditionSet(); conditions.Configure(StoryConditionMatchMode.All, new[] { condition });
                var leaf = new GameObject("Leaf").transform; leaf.SetParent(root.transform);
                var motion = root.AddComponent<WorldMechanismPresentation>();
                var output = root.AddComponent<AudioSource>(); output.playOnAwake = false;
                var clip = AudioClip.Create("Contact", 4410, 1, 44100, false);
                try
                {
                    var sound = root.AddComponent<WorldMechanismContactAudio>(); sound.Configure(motion, output, clip);
                    motion.Configure(conditions, world, new[] { new MovingMechanismPart { transform = leaf, openPosition = Vector3.up } });
                    Assert.That(sound.ContactsPlayed, Is.Zero);
                    world.MarkInteractionCompleted("audio.test");
                    if (!reduceMotion)
                    {
                        Assert.That(sound.ContactsPlayed, Is.Zero);
                        typeof(WorldMechanismPresentation).GetField("elapsed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(motion, 2f);
                        typeof(WorldMechanismPresentation).GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(motion, new object[] { false });
                    }
                    Assert.That(sound.ContactsPlayed, Is.EqualTo(1));
                    Invoke(motion, "Refresh"); Assert.That(sound.ContactsPlayed, Is.EqualTo(1));
                    motion.enabled = false; motion.enabled = true;
                    Assert.That(sound.ContactsPlayed, Is.EqualTo(1), "Re-enabling an already open mechanism must be silent.");
                    motion.Configure(conditions, world, Array.Empty<MovingMechanismPart>());
                    Assert.That(sound.ContactsPlayed, Is.EqualTo(1), "Initial/restored open state must be silent.");
                    if (!reduceMotion)
                    {
                        world.RestoreSave(new GameSaveData());
                        motion.Configure(conditions, world, new[] { new MovingMechanismPart { transform = leaf, openPosition = Vector3.up } });
                        world.MarkInteractionCompleted("audio.test");
                        Assert.That(motion.IsAnimating, Is.True);
                        motion.enabled = false;
                        Assert.That(sound.ContactsPlayed, Is.EqualTo(1), "Disabling during movement must not play a completion contact.");
                    }
                }
                finally { Object.DestroyImmediate(clip); }
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (had) PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, old); else PlayerPrefs.DeleteKey(GameSettingsKeys.ReduceMotion);
            }
        }

        [Test]
        public void IdleTeleportAndPausedMovementDoNotGenerateFootsteps()
        {
            var root = new GameObject("Step audio test");
            try
            {
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false;
                var step = root.AddComponent<WorldFootstepAudio>();
                var clip = AudioClip.Create("Step", 4410, 1, 44100, false);
                try
                {
                    step.Configure(source, new[] { clip }); Invoke(step, "OnEnable");
                    Invoke(step, "LateUpdate");
                    typeof(WorldFootstepAudio).GetField("distance", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(step, 2f);
                    Invoke(step, "LateUpdate");
                    Assert.That(step.StepsPlayed, Is.Zero, "An idle frame must not release queued footsteps.");
                    root.transform.position = Vector3.right * 20; Invoke(step, "LateUpdate");
                    GameplayTimeCoordinator.Pause(step);
                    root.transform.position += Vector3.right; Invoke(step, "LateUpdate");
                    Assert.That(step.StepsPlayed, Is.Zero);
                    Assert.That(source.isPlaying, Is.False);
                }
                finally { Object.DestroyImmediate(clip); }
            }
            finally { GameplayTimeCoordinator.Resume(root.GetComponent<WorldFootstepAudio>()); Object.DestroyImmediate(root); }
        }
        private static void Invoke(object instance, string method) => instance.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(instance, null);
    }
}
