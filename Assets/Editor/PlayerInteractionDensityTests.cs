using System.Reflection;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class InteractionDensityProbe : MonoBehaviour, IInteractable, IInteractionPriority
    {
        public int priority;
        public bool available=true;
        public int InteractionPriority=>priority;
        public Transform InteractionTransform => transform;
        public bool CanInteract(GameObject interactor) => available;
        public string GetPrompt() => "Probe";
        public string Interact(GameObject interactor) => string.Empty;
    }

    public sealed class PlayerInteractionDensityTests
    {
        [TestCase(true)][TestCase(false)]
        public void AvailableContextActionCanTakePriorityOverTheFollowingCompanion(bool available)
        {
            var root=new GameObject("Priority fixture");root.transform.position=Vector3.one*1000;
            try
            {
                var interaction=root.AddComponent<PlayerInteraction>();
                InteractionDensityProbe Target(string name,float distance,int priority)
                {var t=new GameObject(name);t.transform.SetParent(root.transform,false);t.transform.localPosition=Vector3.forward*distance;t.AddComponent<SphereCollider>().radius=.2f;var p=t.AddComponent<InteractionDensityProbe>();p.priority=priority;return p;}
                var companion=Target("Companion",.5f,0);var action=Target("Support",1.2f,1);action.available=available;Physics.SyncTransforms();
                Assert.That(interaction.FindBestInteractable(),Is.SameAs(available?action:companion));
            }
            finally{Object.DestroyImmediate(root);}
        }
        [TestCase(.05f, true)]
        [TestCase(1f, false)]
        public void StandingOnAnInteractionDoesNotRequireUnstableFacing(float distance, bool expected)
        {
            var root = new GameObject("Interaction facing fixture");
            root.transform.position = Vector3.one * 1000;
            try
            {
                var interaction = root.AddComponent<PlayerInteraction>();
                var target = new GameObject("Target"); target.transform.SetParent(root.transform, false);
                target.transform.localPosition = Vector3.back * distance;
                target.AddComponent<SphereCollider>().radius = .2f;
                var probe = target.AddComponent<InteractionDensityProbe>(); Physics.SyncTransforms();
                Assert.That(ReferenceEquals(interaction.FindBestInteractable(), probe), Is.EqualTo(expected));
            }
            finally { Object.DestroyImmediate(root); }
        }
        [TestCase(3)]
        [TestCase(80)]
        public void SearchDoesNotSilentlyDropTargetsAmongModularColliders(int count)
        {
            var root = new GameObject("Interaction density fixture");
            root.transform.position = Vector3.one * 1000;
            try
            {
                var player = new GameObject("Player");
                player.transform.SetParent(root.transform, false);
                var interaction = player.AddComponent<PlayerInteraction>();
                for (int i = 0; i < count; i++)
                {
                    var wall = new GameObject("Wall " + i);
                    wall.transform.SetParent(root.transform, false);
                    wall.transform.localPosition = new Vector3((i % 9 - 4) * .1f, 1, .5f);
                    wall.AddComponent<BoxCollider>().size = Vector3.one * .08f;
                }
                var target = new GameObject("Target");
                target.transform.SetParent(root.transform, false);
                target.transform.localPosition = Vector3.forward;
                target.AddComponent<SphereCollider>().radius = .2f;
                var probe = target.AddComponent<InteractionDensityProbe>();
                Physics.SyncTransforms();
                Assert.That(interaction.FindBestInteractable(), Is.SameAs(probe));
                var buffer = (Collider[])typeof(PlayerInteraction).GetField("overlapResults", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(interaction);
                Assert.That(buffer.Length, Is.GreaterThan(count));
                Assert.That(interaction.FindBestInteractable(), Is.SameAs(probe));
                Assert.That(typeof(PlayerInteraction).GetField("overlapResults", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(interaction), Is.SameAs(buffer));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
