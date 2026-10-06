using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameSaveRestorePlanTests
    {
        private readonly List<GameObject> roots = new List<GameObject>();

        private T Make<T>() where T : MonoBehaviour
        {
            GameObject root = new GameObject(typeof(T).Name);
            roots.Add(root);
            return root.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject root in roots) Object.DestroyImmediate(root);
            roots.Clear();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void OrderDoesNotDependOnDiscoveryOrder(int seed)
        {
            MonoBehaviour[] owners = { Make<MapDiscoverySaveComponent>(), Make<PlayerSaveComponent>(),
                Make<PartyRosterComponent>(), Make<InventorySaveComponent>(),
                Make<GameProgressSaveComponent>(), Make<WorldEnvironmentSaveComponent>() };
            var random = new System.Random(seed);
            owners = owners.OrderBy(_ => random.Next()).ToArray();
            Assert.That(GameSaveRestorePlan.TryBuild(owners, false, out var plan, out var error), Is.True, error);
            Assert.That(plan.Participants.Select(owner => owner.GetType()), Is.EqualTo(new[]
            {
                typeof(GameProgressSaveComponent), typeof(InventorySaveComponent), typeof(PartyRosterComponent),
                typeof(PlayerSaveComponent), typeof(WorldEnvironmentSaveComponent), typeof(MapDiscoverySaveComponent)
            }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DuplicateOwnersAreRejectedEvenIfOneIsInactive(bool inactive)
        {
            GameProgressSaveComponent first = Make<GameProgressSaveComponent>();
            GameProgressSaveComponent second = Make<GameProgressSaveComponent>();
            if (inactive) second.gameObject.SetActive(false);
            Assert.That(GameSaveRestorePlan.TryBuild(new[] { first, second }, false, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Duplicate"));
        }

        [Test]
        public void InactiveOwnerCannotSilentlySkipRestore()
        {
            InventorySaveComponent owner = Make<InventorySaveComponent>();
            owner.enabled = false;
            Assert.That(GameSaveRestorePlan.TryBuild(new[] { owner }, false, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("Inactive"));
        }

        [Test]
        public void MissingCoreServicesPreventBootstrap()
        {
            Assert.That(GameSaveRestorePlan.TryBuild(new[] { Make<GameProgressSaveComponent>() },
                true, out _, out var error), Is.False);
            Assert.That(error, Does.Contain("GameSaveSession"));
        }

        [Test]
        public void DirectOwnerRestoreStillPublishesImmediatelyOutsideBootstrap()
        {
            InventorySaveComponent inventory = Make<InventorySaveComponent>();
            int notifications = 0;
            inventory.Changed += () => notifications++;
            inventory.RestoreSave(new GameSaveData { bronze = 31 });
            Assert.That(notifications, Is.EqualTo(1));
        }
    }
}
