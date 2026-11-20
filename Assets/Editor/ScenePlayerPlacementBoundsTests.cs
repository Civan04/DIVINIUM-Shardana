using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ScenePlayerPlacementBoundsTests
    {
        private GameObject root, actor, arrival;
        private ScenePlayerPlacementBounds placement;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Placement test");
            actor = new GameObject("Player"); actor.transform.SetParent(root.transform);
            var controller = actor.AddComponent<CharacterController>(); controller.center = Vector3.up * .8f;
            controller.height = 1.6f; controller.radius = .3f;
            arrival = new GameObject("Safe arrival"); arrival.transform.SetParent(root.transform);
            arrival.transform.position = new Vector3(0, 0, -6);
            placement = root.AddComponent<ScenePlayerPlacementBounds>();
            placement.Configure(actor.AddComponent<PlayerMotor>(), arrival.transform,
                new Bounds(new Vector3(0, 1, -4), new Vector3(3.1f, 4, 5.2f)));
        }
        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        [TestCase(4.5f, -1f)]
        [TestCase(0f, 6f)]
        [TestCase(-4f, 2f)]
        public void OldRoomCoordinatesReturnToSafeArrivalWithoutChangingSave(float x, float z)
        {
            actor.transform.position = new Vector3(x, 0, z);
            var data = new GameSaveData { bronze = 143, sceneName = "Chapter01_Cells" };
            data.customData.Add(new SaveKeyValue { key = "world.exploration.pickup.gf01_inscribed_weight", value = "1" });
            string before = JsonUtility.ToJson(data);
            placement.RestoreSave(data);
            Assert.That(actor.transform.position, Is.EqualTo(arrival.transform.position));
            Assert.That(JsonUtility.ToJson(data), Is.EqualTo(before));
            Assert.That(actor.GetComponent<CharacterController>().enabled, Is.True);
        }
        [Test]
        public void ValidPositionIsPreserved()
        {
            var position = new Vector3(.6f, 0, -3);
            actor.transform.position = position; placement.RestoreSave(new GameSaveData());
            Assert.That(actor.transform.position, Is.EqualTo(position));
        }
        [Test]
        public void NewFurnitureOverlapIsRejectedButTriggersAreIgnored()
        {
            var obstacle = new GameObject("New bed"); obstacle.transform.SetParent(root.transform);
            obstacle.transform.position = new Vector3(1, .2f, -5);
            var collider = obstacle.AddComponent<BoxCollider>(); collider.size = new Vector3(.8f, .4f, 2);
            Assert.That(placement.IsSafe(new Vector3(1, 0, -5)), Is.False);
            collider.isTrigger = true;
            Assert.That(placement.IsSafe(new Vector3(1, 0, -5)), Is.True);
        }
        [Test]
        public void PendingArrivalRemainsOwnedByArrivalCoordinator()
        {
            actor.transform.position = new Vector3(8, 0, 1);
            var data = new GameSaveData();
            data.customData.Add(new SaveKeyValue { key = "story.scene.pending_arrival", value = "cells_start" });
            placement.RestoreSave(data);
            Assert.That(actor.transform.position, Is.EqualTo(new Vector3(8, 0, 1)));
        }
        [Test]
        public void NonFiniteCoordinatesAreUnsafe()
        {
            Assert.That(placement.IsSafe(new Vector3(float.NaN, 0, -4)), Is.False);
            Assert.That(placement.IsSafe(new Vector3(0, float.PositiveInfinity, -4)), Is.False);
        }
        [Test]
        public void OptInGroundCheckRejectsRetiredFloorAndWaterBeds()
        {
            placement.Configure(actor.GetComponent<PlayerMotor>(),arrival.transform,placement.PlayableBounds,true);
            var p=new Vector3(0,0,-4);
            Assert.That(placement.IsSafe(p),Is.False);
            var ground=new GameObject("Ground");ground.transform.SetParent(root.transform);
            ground.transform.position=p+Vector3.down*.15f;
            ground.AddComponent<BoxCollider>().size=new Vector3(2,.3f,2);
            Assert.That(placement.IsSafe(p),Is.True);
            var barrier=new GameObject("Movement-only barrier");barrier.transform.SetParent(root.transform);barrier.layer=2;
            barrier.transform.position=p+Vector3.up;barrier.AddComponent<BoxCollider>().size=new Vector3(.2f,3,2);
            Assert.That(placement.IsSafe(p),Is.False,"Placement must respect movement barriers even though sight ignores them.");
            Object.DestroyImmediate(barrier);
            ground.transform.position=p+Vector3.down*1.7f;
            Assert.That(placement.IsSafe(p),Is.False,"A submerged channel bed is not a safe standing position.");
        }
    }
}
