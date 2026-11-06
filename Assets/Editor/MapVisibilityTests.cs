using System.Collections.Generic;
using DiviniumShardana.Mapping;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MapVisibilityTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly Vector3 origin = new Vector3(1000, 1.1f, 1000);
        private readonly MapVisibilityField field = new MapVisibilityField();
        private GameObject Box(Vector3 position, Vector3 size)
        {
            var go = new GameObject("Sight fixture"); objects.Add(go); go.layer = 30;
            go.transform.position = origin + position;
            go.AddComponent<BoxCollider>().size = size; return go;
        }
        private void Build() { Physics.SyncTransforms(); field.Rebuild(origin, 8, 720, 1 << 30); }
        [TearDown] public void Cleanup() { foreach (var value in objects) Object.DestroyImmediate(value); objects.Clear(); }

        [Test] public void SolidWallBlocksTheOtherRoomButNotTheNearSide()
        {
            Box(new Vector3(2, 0, 0), new Vector3(.3f, 3, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right), Is.True);
            Assert.That(field.IsVisible(origin + Vector3.right * 3), Is.False);
            Assert.That(field.QueryCount, Is.EqualTo(720));
        }
        [Test] public void GrateRemainsSolidButDoesNotBlockSightAndCannotHideAWallBehindIt()
        {
            var grate = Box(new Vector3(2, 0, 0), new Vector3(.3f, 3, 12));
            grate.AddComponent<MapSightSurface>(); Build();
            Assert.That(grate.GetComponent<Collider>().isTrigger, Is.False);
            Assert.That(field.IsVisible(origin + Vector3.right * 3), Is.True);
            Box(new Vector3(4, 0, 0), new Vector3(.3f, 3, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 5), Is.False);
        }
        [Test] public void OpeningsRevealOnlyTheirActualSightCone()
        {
            Box(new Vector3(2, 0, -2), new Vector3(.3f, 3, 3));
            Box(new Vector3(2, 0, 2), new Vector3(.3f, 3, 3)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 4), Is.True);
            Assert.That(field.IsVisible(origin + new Vector3(4, 0, 2)), Is.False);
        }
        [Test] public void ClosingAndOpeningADoorRefreshesTheVisibility()
        {
            var door = Box(new Vector3(2, 0, 0), new Vector3(.3f, 3, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 3), Is.False);
            door.SetActive(false); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 3), Is.True);
            door.SetActive(true); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 3), Is.False);
        }
        [Test] public void TriggerVolumesAndLowFurnitureDoNotBecomeWalls()
        {
            Box(new Vector3(2, 0, 0), new Vector3(.3f, 3, 12)).GetComponent<BoxCollider>().isTrigger = true;
            Box(new Vector3(4, -1, 0), new Vector3(.5f, .5f, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 6), Is.True);
        }
        [Test] public void WindowAtEyeHeightLetsSightThroughButAHighWindowDoesNot()
        {
            Box(new Vector3(2, -1, 0), new Vector3(.3f, 1, 12));
            var upper = Box(new Vector3(2, 1, 0), new Vector3(.3f, 1, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 4), Is.True);
            upper.transform.position -= Vector3.up; Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 4), Is.False);
        }
        [Test] public void CharacterBodiesDoNotCutTheFogAndRangeIsBounded()
        {
            var actor = new GameObject("Character fixture"); objects.Add(actor); actor.layer = 30;
            actor.transform.position = origin + Vector3.right * 2;
            actor.AddComponent<CharacterController>(); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 4), Is.True);
            Assert.That(field.IsVisible(origin + Vector3.right * 9), Is.False);
        }
        [Test] public void SaturatedHitBufferCannotDropTheWallBehindManyGrates()
        {
            for (int i = 1; i <= 40; i++)
                Box(new Vector3(i * .1f, 0, 0), new Vector3(.02f, 2, 1)).AddComponent<MapSightSurface>();
            Box(new Vector3(5, 0, 0), new Vector3(.2f, 3, 12)); Build();
            Assert.That(field.IsVisible(origin + Vector3.right * 6), Is.False);
        }
    }
}
