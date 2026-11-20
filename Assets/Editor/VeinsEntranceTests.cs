using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsEntranceTests
    {
        [TestCase("VeinsChannel4")]
        [TestCase("VeinsSupportBeam")]
        [TestCase("VeinsBeamCradle")]
        public void NativeModelHasSourceMeshAndSharedTexture(string name)
        {
            string source = VeinsEntranceBuilder.ArtPath + "/Sources/" + name + ".bbmodel";
            Assert.That(File.Exists(source), Is.True);
            Assert.That(File.ReadAllText(source), Does.Contain("textures"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsEntranceBuilder.Prefabs + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var renderers = prefab.GetComponentsInChildren<Renderer>();
            Assert.That(renderers.Length, Is.GreaterThan(0));
            foreach (var renderer in renderers)
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null);
                    Assert.That(material.mainTexture, Is.Not.Null);
                    Assert.That(material.shader.name, Does.Not.Contain("Error"));
                }
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Assert.That(mesh.vertexCount, Is.GreaterThan(0));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.uv.All(uv => uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1), Is.True);
                Assert.That(mesh.bounds.size.magnitude, Is.InRange(.1f, 12f));
            }
        }

        [Test]
        public void EntranceUsesExistingJonahAndIndependentSavedObstacle()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsEntranceBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var followers = roots.SelectMany(r => r.GetComponentsInChildren<CompanionFollower>(true)).ToArray();
                Assert.That(followers.Length, Is.EqualTo(1));
                Assert.That(followers[0].CharacterId, Is.EqualTo("jonah"));
                Assert.That(followers[0].GetComponent<NpcDialogueInteractable>().DefaultDialogue.ConversationId,
                    Is.EqualTo(ChapterOneContentBuilder.JonahIntroductionDialogueId));
                Assert.That(followers[0].Presenter, Is.Not.Null);
                var data = new SerializedObject(followers[0]);
                Assert.That(data.FindProperty("party").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("leader").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("visualRoot").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("hideAfterFlag").stringValue, Is.EqualTo(GameProgressFlags.VeinsCleared));
                var support = roots.SelectMany(r => r.GetComponentsInChildren<CompanionSupportInteractable>(true)).Single(s=>s.InteractionId==FirstBattitoLayoutMigration.SupportId);
                Assert.That(support.InteractionId, Is.EqualTo(FirstBattitoLayoutMigration.SupportId));
                Assert.That(Vector3.Distance(support.transform.position,new Vector3(-26.25f,.2f,-26.4f)), Is.LessThan(.001f));
                Assert.That(new SerializedObject(support).FindProperty("migrateLegacyEntranceProgress").boolValue, Is.False);
                var action = new SerializedObject(support);
                var presentation = (WorldMechanismPresentation)action.FindProperty("presentation").objectReferenceValue;
                var motion = new SerializedObject(presentation);
                Assert.That(motion.FindProperty("blockGameplayDuringAnimation").boolValue, Is.True);
                Assert.That(motion.FindProperty("parts").arraySize, Is.EqualTo(1));
                var part = motion.FindProperty("parts").GetArrayElementAtIndex(0);
                Assert.That(part.FindPropertyRelative("openPosition").vector3Value.y, Is.EqualTo(3.3f).Within(.001f));
                Assert.That(part.FindPropertyRelative("blocker").objectReferenceValue, Is.Not.Null);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Count(t => t.position.z < 35f && t.name.StartsWith("Jonah - presenza di scena")), Is.Zero);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void SupportStateRoundTripsWithoutRewardsOrFirstBattitoCompletion()
        {
            var root = new GameObject("Support round trip");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                state.MarkInteractionCompleted(VeinsEntranceBuilder.SupportId);
                var save = new GameSaveData();
                state.CaptureSave(save); state.RestoreSave(save);
                Assert.That(state.IsInteractionCompleted(VeinsEntranceBuilder.SupportId), Is.True);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId), Is.False);
                Assert.That(state.IsEncounterDefeated("gf01_veins_patrol"), Is.False);
                Assert.That(save.bronze, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SupportAvailabilityIsNarrativeNotHealthLevelOrCombatFormation()
        {
            var root = new GameObject("Follower availability");
            try
            {
                var roster = root.AddComponent<PartyRosterComponent>();
                roster.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
                roster.Recruit("kaelo");
                var progress = root.AddComponent<GameProgressSaveComponent>();
                var follower = root.AddComponent<CompanionFollower>();
                follower.Configure("jonah", roster, null, null, progress, GameProgressFlags.VeinsCleared);
                Assert.That(follower.IsAvailable, Is.False);
                roster.Recruit("jonah", 1, false);
                roster.FindMember("jonah").currentHealth = 0;
                Assert.That(roster.ActiveCharacterIds.Contains("jonah"), Is.False);
                Assert.That(follower.IsAvailable, Is.True);
                progress.UnlockFlag(GameProgressFlags.VeinsCleared);
                Assert.That(follower.IsAvailable, Is.False);
                Assert.That(follower.TryBeginAction(root), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void DungeonReplacesTheRetiredEntranceWithDryRoutesAndUpdatedArrivals()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsEntranceBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var root = nodes.Single(t => t.name == VeinsDungeonBuilder.RootName);
                Assert.That(root.GetComponentsInChildren<CameraZone>(true).Length, Is.EqualTo(VeinsFinalSectorBuilder.TotalCameraCount));
                Assert.That(root.Find("00 - Banchine e collegamenti asciutti").GetComponent<MeshCollider>(), Is.Not.Null);
                Assert.That(nodes.Single(t => t.name == "Acqua continua del Collettore").GetComponent<Renderer>().sharedMaterial, Is.Not.Null);
                Assert.That(nodes.Any(t => t.name.StartsWith("Water Membrane") || t.name == "Channel Floor"), Is.False);
                Assert.That(nodes.Select(t => t.GetComponent<WorldEncounterActor>()).Count(t => t != null), Is.EqualTo(6));
                Assert.That(nodes.Single(t => t.name == "Arrival - veins_entry").position, Is.EqualTo(VeinsArrivalRoomBuilder.Arrival));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
