using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CharacterPlaceholderTests
    {
        [TestCase("Assets/Scenes/CheatRoom.unity", 3)]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity", 0)]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity", 0)]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity", 0)]
        [TestCase("Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity", 0)]
        public void NeutralVisualsAreFootAlignedAndOwnedByExistingActors(string path, int expected)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var neutral = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var visuals = nodes.Select(n => n.GetComponent<PlayerSpritePresenter>()).Where(p => p != null && p.AnimationProfile == neutral &&
                    p.GetComponentInParent<CombatStageActorView>(true) == null).ToArray();
                Assert.That(visuals.Length, Is.EqualTo(expected));
                foreach (var visual in visuals)
                {
                    Assert.That(visual.name, Does.StartWith(CharacterPlaceholderBuilder.VisualPrefix));
                    Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty, "Do not add gameplay collision to art.");
                    var renderer = visual.GetComponentInChildren<SpriteRenderer>(true);
                    Assert.That(renderer.sprite, Is.SameAs(neutral.Sample(PlayerSpriteDirection.Front, false, false, 0)));
                    Assert.That(renderer.color, Is.EqualTo(Color.white));
                    Assert.That(renderer.flipX, Is.False);
                    Assert.That(visual.transform.lossyScale.x, Is.EqualTo(1).Within(.001));
                    Assert.That(visual.transform.lossyScale.y, Is.EqualTo(1).Within(.001));
                    var environment = nodes.SingleOrDefault(n => n.name == ChapterOneArenaArtBuilder.RootName);
                    float supportHeight = environment != null && visual.transform.IsChildOf(environment)
                        ? visual.transform.parent.position.y : 0;
                    if(path.EndsWith("Chapter01_Veins.unity"))
                        Assert.That(VeinsChannelBuilder.GroundAt(visual.transform.position.x+.01f,visual.transform.position.z+.01f,out supportHeight),Is.True,visual.name);
                    Assert.That(visual.transform.position.y, Is.EqualTo(supportHeight).Within(.05), visual.name);
                }
                foreach (var actor in nodes.Select(n => n.GetComponent<WorldEncounterActor>()).Where(a => a != null))
                {
                    if(actor.GetComponent<WorldChestPresentation>() != null)
                    {
                        Assert.That(actor.GetComponent<InfestedChestSpritePresentation>(), Is.Not.Null);
                        Assert.That(actor.GetComponentInChildren<PlayerSpritePresenter>(true).AnimationProfile,
                            Is.SameAs(ChapterOneSpriteIntegration.Profile("CasciaChiusa")));
                        continue;
                    }
                    var visualRoot = (Transform)new SerializedObject(actor).FindProperty("visualRoot").objectReferenceValue;
                    Assert.That(visualRoot.GetComponentsInChildren<PlayerSpritePresenter>(true).All(p => p.AnimationProfile != null), Is.True, actor.name);
                    Assert.That(visualRoot.GetComponentsInChildren<MeshRenderer>(true)
                        .Where(r => r.GetComponent<CharacterGroundShadow>() == null).All(r => !r.enabled), Is.True, actor.name);
                    Assert.That(actor.GetComponentsInChildren<Collider>(true), Is.Not.Empty, "Original encounter trigger must remain.");
                }
                foreach (string name in new[] { "Shard Console", "Strada per Maimoni chiusa" })
                {
                    var item = nodes.SingleOrDefault(n => n.name == name);
                    if (item == null) continue;
                    Assert.That(item.GetComponentsInChildren<PlayerSpritePresenter>(true), Is.Empty, "Not every dialogue object is a person.");
                    Assert.That(item.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.enabled), Is.True);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CharacterAndEnemyDefinitionsHaveActualOrNeutralPortraits()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/GameData" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(definition.Portrait, Is.Not.Null, definition.name);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterDefinition", new[] { "Assets/GameData" }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(definition.Portrait, Is.Not.Null, definition.name);
                string folder = new[] { "soria", "coren", "meris" }.Contains(definition.CharacterId) ? "Mannequin" :
                    char.ToUpperInvariant(definition.CharacterId[0]) + definition.CharacterId.Substring(1);
                Assert.That(AssetDatabase.GetAssetPath(definition.Portrait), Does.Contain("/" + folder + "/"));
            }
        }
    }
}
