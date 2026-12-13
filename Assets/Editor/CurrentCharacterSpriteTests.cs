using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CurrentCharacterSpriteTests
    {
        [Test]
        public void OnlyCurrentExactSourceFramesExistInCharacterFolders()
        {
            var manifest = CurrentCharacterSpriteBuilder.ReadManifest();
            Assert.That(manifest.entries.Length, Is.EqualTo(1400));
            foreach (string character in CurrentCharacterSpriteBuilder.Characters)
                Assert.That(manifest.entries.Count(e => e.character == character), Is.EqualTo(character == "Mannequin" ? 32 : 228), character);
            var expected = new HashSet<string>(manifest.entries.Select(e => e.assetPath));
            var c1 = JsonUtility.FromJson<CurrentCharacterSpriteBuilder.Manifest>(File.ReadAllText(ChapterOneSpriteIntegration.ManifestPath));
            expected.UnionWith(c1.entries.Select(e => e.assetPath));
            CollectionAssert.AreEquivalent(expected,
                Directory.GetFiles("Assets/Art/Characters", "*.png", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')));
            foreach (var entry in manifest.entries)
            {
                Assert.That(CurrentCharacterSpriteBuilder.Hash(entry.assetPath), Is.EqualTo(entry.sha256), entry.assetPath);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(entry.assetPath);
                Assert.That(sprite, Is.Not.Null, entry.assetPath);
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(64, 64)), entry.assetPath);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(32, 4)), entry.assetPath);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(32), entry.assetPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(entry.assetPath);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
            Assert.That(File.Exists("Assets/Art/Prototype/PlayerPrototype.png"), Is.False);
        }

        [TestCase("Kaelo", true)] [TestCase("Jonah", true)] [TestCase("Arua", true)]
        [TestCase("Silar", true)] [TestCase("Tiria", true)] [TestCase("Cleito", true)] [TestCase("Mannequin", true)]
        public void CurrentProfilesUseRealDirectionsAndAvailableActionsOnly(string character, bool hasWalk)
        {
            var manifest = CurrentCharacterSpriteBuilder.ReadManifest();
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath(character));
            Assert.That(profile, Is.Not.Null);
            string[] directions = { "fronte", "retro", "destra", "sinistra", "basso_destra", "basso_sinistra", "alto_destra", "alto_sinistra" };
            for (int i = 0; i < directions.Length; i++)
            {
                var direction = (PlayerSpriteDirection)i;
                var idle = profile.Sample(direction, false, false, 0);
                var entry = manifest.entries.Single(e => e.character == character && e.category.StartsWith("idle_", StringComparison.Ordinal) && e.direction == directions[i]);
                Assert.That(AssetDatabase.GetAssetPath(idle), Is.EqualTo(entry.assetPath));
                for (int frame = 0; frame < 4; frame++)
                {
                    var walking = profile.Sample(direction, true, false, frame * .25f);
                    Assert.That(profile.Sample(direction, true, true, frame * .25f), Is.SameAs(walking));
                    if (!hasWalk) Assert.That(walking, Is.SameAs(idle));
                    else
                    {
                        int sourceFrame = new[] { 1, 2, 3, 2 }[frame];
                        var walk = manifest.entries.Single(e => e.character == character && e.category.StartsWith("walk_", StringComparison.Ordinal) && e.direction == directions[i] && e.frame == sourceFrame);
                        Assert.That(AssetDatabase.GetAssetPath(walking), Is.EqualTo(walk.assetPath));
                    }
                }
                foreach (PlayerSpritePose pose in new[] { PlayerSpritePose.Inspect, PlayerSpritePose.Pickup, PlayerSpritePose.Hurt, PlayerSpritePose.Kneel })
                {
                    var sprite = profile.SamplePose(direction, pose);
                    if (hasWalk && character != "Mannequin") Assert.That(sprite, Is.Not.Null, character + "/" + direction + "/" + pose);
                    else Assert.That(sprite, Is.Null, "Do not invent action poses that have not been supplied.");
                }
            }
            string prefabPath = character == "Kaelo" ? KaeloSpriteBuilder.PlayerPath : "Assets/Prefabs/Gameplay/" + character + "Overworld.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(prefab.GetComponentInChildren<PlayerSpritePresenter>().AnimationProfile, Is.SameAs(profile));
        }
    }
}
