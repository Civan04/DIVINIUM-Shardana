using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ShelterCompanionTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void EveningBlackoutAndMorningNeverShowTwoJonahs(bool morningFirst)
        {
            var root = new GameObject("Shelter transition fixture");
            var slideshowRoot = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/NarrativeSlideshow.prefab"));
            var slideshow = slideshowRoot.GetComponent<NarrativeSlideshowController>();
            var singleton = typeof(NarrativeSlideshowController).GetField("instance", BindingFlags.NonPublic | BindingFlags.Static);
            var previous = singleton.GetValue(null);
            var active = typeof(NarrativeSlideshowController).GetField("activeSlideshow", BindingFlags.NonPublic | BindingFlags.Instance);
            var morningSequence = ScriptableObject.CreateInstance<StorySequenceDefinition>();
            try
            {
                singleton.SetValue(null, slideshow);
                var progress = root.AddComponent<GameProgressSaveComponent>();
                var party = root.AddComponent<PartyRosterComponent>();
                party.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"), null, null, new string[0]);
                Assert.That(party.Recruit("jonah"), Is.True);
                GameObject Child(string name)
                {
                    var child = new GameObject(name); child.transform.SetParent(root.transform); return child;
                }
                var eveningActor = Child("Jonah evening");
                var morningActor = Child("Jonah morning");
                var freeActor = Child("Jonah free play");
                var evening = Child("Evening presentation").AddComponent<WorldStoryPresentation>();
                var morning = Child("Morning presentation").AddComponent<WorldStoryPresentation>();
                var night = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>(ChapterOneShelterContentBuilder.SequenceFolder + "SaDomuFirstEvening.asset");
                evening.Configure("fixture.evening", "fixture.night", null, night, eveningActor);
                morning.Configure("fixture.night", "fixture.departed", null, morningSequence, morningActor);
                var state = typeof(WorldStoryPresentation).GetField("progress", BindingFlags.NonPublic | BindingFlags.Instance);
                state.SetValue(evening, progress); state.SetValue(morning, progress);
                var presence = Child("Free presence owner").AddComponent<ShelterCompanionPresence>();
                presence.Configure(party, freeActor, new[] { eveningActor, morningActor }, null);
                var order = morningFirst ? new[] { morning, evening } : new[] { evening, morning };
                void UpdatePresentations()
                {
                    foreach (var owner in order)
                        typeof(WorldStoryPresentation).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(owner, null);
                }
                void RenderFrame()
                {
                    foreach (var owner in order)
                        typeof(WorldStoryPresentation).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(owner, null);
                    typeof(ShelterCompanionPresence).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(presence, null);
                    Assert.That(new[] { eveningActor, morningActor, freeActor }.Count(actor => actor.activeInHierarchy), Is.EqualTo(1));
                }
                progress.UnlockFlag("fixture.evening");
                UpdatePresentations(); RenderFrame();
                Assert.That(eveningActor.activeSelf, Is.True);

                active.SetValue(slideshow, night.Slideshow);
                progress.UnlockFlag("fixture.night");
                UpdatePresentations(); RenderFrame();
                Assert.That(eveningActor.activeSelf, Is.True, "Keep the outgoing actor until its blackout ends");
                Assert.That(morningActor.activeSelf, Is.False, "A committed morning must wait for the outgoing fade");

                // The fade can finish between two owners' Update calls in the same frame.
                typeof(WorldStoryPresentation).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(evening, null);
                active.SetValue(slideshow, null);
                typeof(WorldStoryPresentation).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(morning, null);
                RenderFrame();
                Assert.That(eveningActor.activeSelf, Is.False);
                Assert.That(morningActor.activeSelf, Is.True);

                progress.UnlockFlag("fixture.departed");
                UpdatePresentations(); RenderFrame();
                Assert.That(presence.IsVisible, Is.True, "Restore the stationary free-play companion after the dialogue");
                party.SetMemberAvailability("jonah", false);
                typeof(ShelterCompanionPresence).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(presence, null);
                Assert.That(presence.IsVisible, Is.False);
            }
            finally
            {
                active.SetValue(slideshow, null); singleton.SetValue(null, previous);
                Object.DestroyImmediate(slideshowRoot); Object.DestroyImmediate(root); Object.DestroyImmediate(morningSequence);
            }
        }

        [Test] public void HouseHasOneStationaryJonahWithExistingIdleAndNoFollower()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneAlphaClosureBuilder.House);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var presence = all.Select(t => t.GetComponent<ShelterCompanionPresence>()).Single(p => p != null);
                var data = new SerializedObject(presence);
                Assert.That(data.FindProperty("party").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("preparation").objectReferenceValue, Is.Not.Null);
                var staged = data.FindProperty("stagedVisuals"); Assert.That(staged.arraySize, Is.EqualTo(4));
                for (int i = 0; i < staged.arraySize; i++) Assert.That(staged.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
                Assert.That(presence.transform.position, Is.EqualTo(new Vector3(4.95f, .015f, 1.25f)));
                Assert.That(presence.Visual.GetComponent<PlayerSpritePresenter>().AnimationProfile, Is.Not.Null);
                Assert.That(presence.Visual.GetComponent<CapsuleCollider>().radius, Is.EqualTo(.22f));
                Assert.That(all.Any(t => t.GetComponent<CompanionFollower>() != null), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
