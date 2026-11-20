using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CellsLightSeatTests
    {
        [Test]
        public void IndoorNightCannotRestoreTheOutdoorBlueFillAfterLoad()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneCellsArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var env = nodes.Select(t => t.GetComponent<WorldEnvironmentController>()).Single(e => e != null);
                var data = new SerializedObject(env).FindProperty("timeOfDayProfiles");
                var night = Enumerable.Range(0, data.arraySize).Select(i => data.GetArrayElementAtIndex(i).objectReferenceValue as TimeOfDayProfile)
                    .Single(p => p != null && p.Phase == TimeOfDayPhase.Night);
                Assert.That(AssetDatabase.GetAssetPath(night), Is.EqualTo(CellsLightSeatBuilder.NightPath));
                Assert.That(night.SunIntensity, Is.Zero);
                foreach (var color in new[] { night.AmbientSkyColor, night.AmbientEquatorColor, night.AmbientGroundColor })
                    Assert.That(color.r > color.g && color.g > color.b, Is.True);
                foreach (var light in nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.name == "Fixture Light"))
                {
                    Assert.That(light.type, Is.EqualTo(LightType.Point));
                    Assert.That(light.transform.localPosition, Is.EqualTo(new Vector3(0, .49f, -.17f)));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void AuthoredSeatedHipRestsAboveTheMattressWithoutMovingThePhysicsBody()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneCellsArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var director = nodes.Select(t => t.GetComponent<CellsOpeningDirector>()).Single(d => d != null);
                var data = new SerializedObject(director);
                var seat = (Transform)data.FindProperty("seatedPosition").objectReferenceValue;
                var offset = data.FindProperty("seatedVisualOffset").vector3Value;
                var sprite = ((PlayerSpritePresenter)data.FindProperty("sprite").objectReferenceValue).AnimationProfile
                    .SamplePose(PlayerSpriteDirection.Right, PlayerSpritePose.Seated, 0);
                var bed = nodes.Single(t => t.name == "CellsBed" && t.parent?.name == ChapterOneCellsLayoutBuilder.LayoutName);
                // Lower edge of the seated hip in the unchanged 64x64 author frame.
                float hip = seat.position.y + offset.y + (sprite.rect.height - 53 - sprite.pivot.y) / sprite.pixelsPerUnit;
                float mattress = bed.position.y + 13f / 32;
                Assert.That(hip, Is.InRange(mattress, mattress + .02f));
                Assert.That(offset.y * 32, Is.EqualTo(6));
                Assert.That(seat.position.y, Is.EqualTo(.01f).Within(.001f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
