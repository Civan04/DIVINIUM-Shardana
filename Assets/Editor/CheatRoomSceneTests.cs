using System;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CheatRoomSceneTests
    {
        [Test]
        public void SceneIsRenamedAndGroupedForFeatureTesting()
        {
            Assert.That(
                AssetDatabase.LoadAssetAtPath<SceneAsset>(
                    "Assets/Scenes/Gameplay.unity"),
                Is.Null);
            Assert.That(
                AssetDatabase.LoadAssetAtPath<SceneAsset>(
                    CheatRoomSceneOrganizer.ScenePath),
                Is.Not.Null);
            Assert.That(
                EditorBuildSettings.scenes.Any(scene =>
                    scene.enabled &&
                    scene.path == CheatRoomSceneOrganizer.ScenePath),
                Is.True);
            Assert.That(
                EditorBuildSettings.scenes.Any(scene =>
                    scene.path == "Assets/Scenes/Gameplay.unity"),
                Is.False);

            Scene scene = EditorSceneManager.OpenPreviewScene(CheatRoomSceneOrganizer.ScenePath);
            try { AssertSceneLayout(scene); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void AssertSceneLayout(Scene scene)
        {
            string[] expectedRoots =
            {
                CheatRoomSceneOrganizer.CoreRootName,
                CheatRoomSceneOrganizer.InterfaceRootName,
                CheatRoomSceneOrganizer.RoomRootName
            };
            string[] actualRoots = scene.GetRootGameObjects()
                .Select(value => value.name)
                .ToArray();
            Assert.That(actualRoots, Is.EquivalentTo(expectedRoots));

            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.CombatRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.DialogueRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.ExplorationRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.PuzzleRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.StoryRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.MovementRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.PersistenceRootName,
                CheatRoomSceneOrganizer.RoomRootName);
            AssertChildOf(
                scene,
                CheatRoomSceneOrganizer.EconomyRootName,
                CheatRoomSceneOrganizer.RoomRootName);

            AssertChildOf(
                scene,
                "Combat Trial Console",
                CheatRoomSceneOrganizer.CombatRootName);
            AssertChildOf(
                scene,
                "Prototype Sparkling Pickup",
                CheatRoomSceneOrganizer.ExplorationRootName);
            AssertChildOf(
                scene,
                "Prototype Story Route Gate",
                CheatRoomSceneOrganizer.StoryRootName);
            AssertChildOf(
                scene,
                "Prototype Hydraulic Puzzle",
                CheatRoomSceneOrganizer.PuzzleRootName);

            GameObject room = Find(scene,
                CheatRoomSceneOrganizer.RoomRootName);
            Transform guideRoot = Find(scene, "90 - Area Guides")
                ?.transform;
            Assert.That(guideRoot, Is.Not.Null);
            Assert.That(
                guideRoot.GetComponentsInChildren<Canvas>(true).Length,
                Is.EqualTo(10));
            Assert.That(
                guideRoot.GetComponentsInChildren<Text>(true)
                    .All(text => !string.IsNullOrWhiteSpace(text.text)),
                Is.True);
            Assert.That(
                guideRoot.IsChildOf(room.transform),
                Is.True);

            Transform roomShells = Find(scene, "00 - Room Shells")
                ?.transform;
            Transform corridors = Find(scene, "10 - Corridors")
                ?.transform;
            Assert.That(roomShells, Is.Not.Null);
            Assert.That(corridors, Is.Not.Null);
            Assert.That(roomShells.childCount, Is.EqualTo(9));
            Assert.That(corridors.childCount, Is.EqualTo(12));
            Assert.That(
                roomShells.GetComponentsInChildren<Collider>(true).Length,
                Is.GreaterThanOrEqualTo(45));

            string[] anchors =
            {
                CheatRoomSceneOrganizer.PlayerSpawnAnchorName,
                CheatRoomSceneOrganizer.WalkStartAnchorName,
                CheatRoomSceneOrganizer.RunStartAnchorName,
                CheatRoomSceneOrganizer.GuideInteractionAnchorName,
                CheatRoomSceneOrganizer.TopDownEntryAnchorName,
                CheatRoomSceneOrganizer.CloseCameraEntryAnchorName,
                CheatRoomSceneOrganizer.OcclusionTestAnchorName,
                CheatRoomSceneOrganizer.SaveTestAnchorName
            };
            Assert.That(
                anchors.All(anchor => Find(scene, anchor) != null),
                Is.True,
                "One or more named test anchors are missing.");

            GameObject occlusionWall = Find(
                scene,
                CheatRoomSceneOrganizer.OcclusionObstacleName);
            GameObject occlusionAnchor = Find(
                scene,
                CheatRoomSceneOrganizer.OcclusionTestAnchorName);
            Assert.That(occlusionWall, Is.Not.Null);
            Assert.That(occlusionAnchor, Is.Not.Null);
            Assert.That(
                occlusionWall.GetComponent<Collider>(),
                Is.Not.Null);
            Assert.That(
                occlusionWall.transform.position.z,
                Is.LessThan(occlusionAnchor.transform.position.z));

            GameObject legacy = Find(
                scene,
                "98 - Legacy Architecture (Disabled)");
            Assert.That(legacy, Is.Not.Null);
            Assert.That(legacy.activeSelf, Is.False);

            MapAreaDefinition map = AssetDatabase.LoadAssetAtPath<
                MapAreaDefinition>(
                    "Assets/Mapping/Prototype/" +
                    "MapArea_GameplayCheatRoom.asset");
            Assert.That(map, Is.Not.Null);
            Assert.That(map.WorldBounds.size.x, Is.EqualTo(76f));
            Assert.That(map.WorldBounds.size.z, Is.EqualTo(76f));
            Assert.That(
                map.WorldBounds.Contains(
                    CheatRoomSceneOrganizer.CombatRoomCenter),
                Is.True);
            Assert.That(
                map.WorldBounds.Contains(
                    CheatRoomSceneOrganizer.EconomyRoomCenter),
                Is.True);

            Vector3 shardPosition = Find(scene, "Shard Console")
                .transform.position;
            Vector3 combatPosition = Find(
                scene,
                "Combat Trial Console").transform.position;
            Assert.That(
                Vector3.Distance(shardPosition, combatPosition),
                Is.GreaterThan(2f),
                "The dialogue console still overlaps the combat console.");
        }

        [Test]
        public void LegacyGameplaySavesMigrateToCheatRoom()
        {
            var data = new GameSaveData
            {
                schemaVersion = 6,
                sceneName = "Gameplay",
                checkpoint = new CheckpointSaveData
                {
                    valid = true,
                    checkpointId = "prototype_checkpoint",
                    sceneName = "Gameplay"
                }
            };

            data.EnsureDefaults();

            Assert.That(
                data.schemaVersion,
                Is.EqualTo(GameSaveData.CurrentSchemaVersion));
            Assert.That(
                data.sceneName,
                Is.EqualTo(GameSaveData.CheatRoomSceneName));
            Assert.That(
                data.checkpoint.sceneName,
                Is.EqualTo(GameSaveData.CheatRoomSceneName));
        }

        private static void AssertChildOf(
            Scene scene,
            string childName,
            string parentName)
        {
            GameObject child = Find(scene, childName);
            GameObject parent = Find(scene, parentName);
            Assert.That(child, Is.Not.Null, "Missing " + childName);
            Assert.That(parent, Is.Not.Null, "Missing " + parentName);
            Assert.That(
                child.transform.IsChildOf(parent.transform),
                Is.True,
                childName + " is outside " + parentName);
        }

        private static GameObject Find(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] values = roots[i]
                    .GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < values.Length; j++)
                {
                    if (string.Equals(
                            values[j].name,
                            name,
                            StringComparison.Ordinal))
                    {
                        return values[j].gameObject;
                    }
                }
            }
            return null;
        }
    }
}
