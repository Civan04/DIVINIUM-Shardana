using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneSpriteIntegrationTests
    {
        [Test] public void All192CellsMatchApprovedSourcesAndUseCorrectNativeScale()
        {
            var manifest = JsonUtility.FromJson<CurrentCharacterSpriteBuilder.Manifest>(File.ReadAllText(ChapterOneSpriteIntegration.ManifestPath));
            Assert.That(manifest.entries.Length, Is.EqualTo(192));
            Assert.That(manifest.entries.Select(e => e.assetPath).Distinct().Count(), Is.EqualTo(192));
            foreach (var e in manifest.entries)
            {
                Assert.That(CurrentCharacterSpriteBuilder.Hash(e.assetPath), Is.EqualTo(e.sha256), e.assetPath);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(e.assetPath);
                int size = e.character == "Regolatore" || e.character == "Pulsatore" ? 96 : 64;
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(size, size)), e.assetPath);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(size / 2, 4)), e.assetPath);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(32));
                var importer = (TextureImporter)AssetImporter.GetAtPath(e.assetPath);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
        }

        [Test] public void GuardWalksUseRealFramesWhileOtherNewCharactersRemainIdleOnly()
        {
            var manifest = JsonUtility.FromJson<CurrentCharacterSpriteBuilder.Manifest>(File.ReadAllText(ChapterOneSpriteIntegration.ManifestPath));
            string[] directions = { "fronte", "retro", "destra", "sinistra", "basso_destra", "basso_sinistra", "alto_destra", "alto_sinistra" };
            foreach (string character in manifest.entries.Select(e => e.character).Distinct())
                for (int d = 0; d < directions.Length; d++)
                {
                    var profile = ChapterOneSpriteIntegration.Profile(character);
                    var idle = profile.Sample((PlayerSpriteDirection)d, false, false, 0);
                    Assert.That(idle, Is.Not.Null);
                    for (int frame = 0; frame < 4; frame++)
                    {
                        var sampled = profile.Sample((PlayerSpriteDirection)d, true, false, frame * .25f);
                        string action = character.StartsWith("Guardia", StringComparison.Ordinal) ? "walk" : "idle";
                        int index = action == "idle" ? 1 : new[] { 1, 2, 3, 2 }[frame];
                        var expected = manifest.entries.Single(e => e.character == character && e.direction == directions[d] && e.action == action && e.frame == index);
                        Assert.That(AssetDatabase.GetAssetPath(sampled), Is.EqualTo(expected.assetPath));
                    }
                }
        }

        [Test] public void StoryNpcsAndEveryEncounterHaveDedicatedArtWithoutChangingGameplay()
        {
            int spectators = 0, sheep = 0, shepherds = 0, mimics = 0;
            foreach (string path in ChapterOneSpriteIntegration.ScenePaths)
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                    foreach (var p in nodes.Select(n => n.GetComponent<PlayerSpritePresenter>()).Where(p => p != null && p.AnimationProfile != null))
                    {
                        string hierarchy = ChapterOneSpriteIntegration.Hierarchy(p.transform);
                        if (p.GetComponentInParent<CombatStageActorView>(true) != null || p.AnimationProfile.name != "MannequinExplorationAnimations") continue;
                        Assert.That(hierarchy.Contains("Spectator") || hierarchy.Contains("Corridor Guard") ||
                            hierarchy.Contains("Court guard") || hierarchy.Contains("Caliel -") || hierarchy.Contains("Chamuel -") ||
                            hierarchy.Contains("Slime pacifico") || p.GetComponentInParent<WorldEncounterActor>() != null, Is.False, hierarchy);
                    }
                    spectators += nodes.Count(n => n.GetComponent<PlayerSpritePresenter>()?.AnimationProfile?.name.StartsWith("Cittadino", StringComparison.Ordinal) == true);
                    sheep += nodes.Count(n => n.GetComponent<PlayerSpritePresenter>()?.AnimationProfile?.name == "PecoraExplorationAnimations");
                    shepherds += nodes.Count(n => n.GetComponent<PlayerSpritePresenter>()?.AnimationProfile?.name == "PastoreExplorationAnimations");
                    foreach (var shepherd in nodes.Where(n => n.GetComponent<PlayerSpritePresenter>()?.AnimationProfile?.name == "PastoreExplorationAnimations"))
                        Assert.That(shepherd.GetComponent<NpcMapMarker>(), Is.Not.Null, path + "/Pastore map marker");
                    mimics += nodes.Count(n => n.GetComponent<InfestedChestSpritePresentation>() != null);
                    foreach (var actor in nodes.Select(n => n.GetComponent<WorldEncounterActor>()).Where(a => a != null))
                    {
                        var view = nodes.Select(n => n.GetComponent<CombatView>()).Single(v => v != null);
                        foreach (var enemy in actor.Encounter.Enemies)
                        {
                            string character = ChapterOneSpriteIntegration.EnemyProfile(enemy.Enemy.EnemyId);
                            Assert.That(character, Is.Not.Null, enemy.Enemy.EnemyId);
                            var visual = view.fighterVisuals.SingleOrDefault(v => v.characterId == enemy.Enemy.EnemyId);
                            Assert.That(visual, Is.Not.Null, path + "/" + enemy.Enemy.EnemyId);
                            Assert.That(visual.sprites, Is.SameAs(ChapterOneSpriteIntegration.Profile(character)));
                            Assert.That(enemy.Enemy.Portrait, Is.SameAs(ChapterOneSpriteIntegration.Profile(character).Sample(PlayerSpriteDirection.Front, false, false, 0)));
                        }
                    }
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            Assert.That(spectators, Is.EqualTo(126));
            Assert.That(sheep, Is.EqualTo(10)); Assert.That(shepherds, Is.EqualTo(2));
            Assert.That(mimics, Is.EqualTo(1));
            Assert.That(PlayerSettings.defaultCursor, Is.Null);
        }

        [Test] public void MimicUsesClosedAndRevealedProfilesAndReturnsToClosedAfterRestore()
        {
            var root = new GameObject("Mimic presentation fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var chest = root.AddComponent<WorldChestPresentation>(); chest.Configure(state, "fixture.mimic", null, true);
                var entrance = root.AddComponent<CombatEncounterEntrance>();
                var visual = JonahSpriteBuilder.CreateVisual("Mimic fixture", ChapterOneSpriteIntegration.Profile("CasciaChiusa"), root.transform, Vector3.back, true);
                visual.transform.SetParent(root.transform, false);
                var p = visual.GetComponent<PlayerSpritePresenter>();
                var disguise = new GameObject("Normal chest", typeof(MeshRenderer)); disguise.transform.SetParent(root.transform);
                var presentation = root.AddComponent<InfestedChestSpritePresentation>();
                presentation.Configure(p, chest, entrance, ChapterOneSpriteIntegration.Profile("CasciaChiusa"), ChapterOneSpriteIntegration.Profile("CasciaAperta"), new[] { disguise.GetComponent<MeshRenderer>() });
                var tick = typeof(InfestedChestSpritePresentation).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.That(presentation.IsRevealed, Is.False);
                Assert.That(p.Renderer.enabled, Is.False);
                Assert.That(disguise.GetComponent<MeshRenderer>().enabled, Is.True);
                typeof(CombatEncounterEntrance).GetField("captured", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(entrance,true);
                typeof(CombatEncounterEntrance).GetField("<Progress>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(entrance,.5f);
                tick.Invoke(presentation,null);
                Assert.That(p.Renderer.enabled, Is.True);
                Assert.That(disguise.GetComponent<MeshRenderer>().enabled, Is.False);
                typeof(CombatEncounterEntrance).GetField("captured", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(entrance,false);
                state.MarkEncounterDefeated("fixture.mimic"); tick.Invoke(presentation, null);
                Assert.That(presentation.IsRevealed, Is.True);
                Assert.That(p.AnimationProfile, Is.SameAs(ChapterOneSpriteIntegration.Profile("CasciaAperta")));
                Assert.That(p.Renderer.enabled, Is.False, "A defeated mimic returns to a normal opened chest.");
                state.ClearEncounterDefeated("fixture.mimic"); tick.Invoke(presentation, null);
                Assert.That(presentation.IsRevealed, Is.False);
                Assert.That(p.AnimationProfile, Is.SameAs(ChapterOneSpriteIntegration.Profile("CasciaChiusa")));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test] public void BattleFightersIncludingInactiveSlotsAreNeverHiddenAsExplorationArt()
        {
            foreach (string path in ChapterOneSpriteIntegration.ScenePaths)
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    foreach (var stage in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatWorldStage>(true)))
                    {
                        var data = new SerializedObject(stage).FindProperty("explorationVisuals");
                        for (int i = 0; i < data.arraySize; i++)
                        {
                            var renderer = data.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                            Assert.That(renderer == null || renderer.GetComponentInParent<CombatStageActorView>(true) == null,
                                Is.True, path + "/" + renderer?.name);
                            var profile = renderer == null ? null : renderer.GetComponentInParent<PlayerSpritePresenter>(true)?.AnimationProfile;
                            Assert.That(profile == null || !profile.name.StartsWith("Cittadino", StringComparison.Ordinal),
                                Is.True, "The Arena audience must retain its original battle visibility.");
                        }
                    }
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }

        [TestCase("Limarra")]
        [TestCase("Frazigu")]
        public void CreatureFrontSpriteRemainsReadableAcrossCameraOrientations(string character)
        {
            var root = JonahSpriteBuilder.CreateVisual("Front-facing creature", ChapterOneSpriteIntegration.Profile(character), null, Vector3.back, true);
            var camera = new GameObject("Creature view", typeof(Camera));
            try
            {
                var p = root.GetComponent<PlayerSpritePresenter>();
                typeof(PlayerSpritePresenter).GetField("targetCamera", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(p,camera.transform);
                var tick = typeof(PlayerSpritePresenter).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
                for(int angle=0;angle<360;angle+=45)
                {
                    camera.transform.rotation=Quaternion.Euler(12,angle,0);
                    tick.Invoke(p,null);
                    Assert.That(p.Renderer.sprite, Is.SameAs(p.AnimationProfile.Sample(PlayerSpriteDirection.Front,false,false,0)));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(camera); }
        }

        [TestCase("Limarra", false)]
        [TestCase("Limarra", true)]
        [TestCase("CasciaAperta", false)]
        [TestCase("CasciaAperta", true)]
        [TestCase("Frazigu", false)]
        [TestCase("Frazigu", true)]
        [TestCase("GuardiaMaschile", false)]
        [TestCase("GuardiaMaschile", true)]
        public void CombatFacingIgnoresExplorationFrontLockAndSurvivesAttackReturn(string character, bool reversed)
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            GameObject exploration = null;
            try
            {
                var stage = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CombatWorldStage>(true)).Single();
                stage.Camera.transform.rotation = Quaternion.Euler(12, 0, 0);
                var profile = ChapterOneSpriteIntegration.Profile(character);
                bool frontFacing = profile.FrontFacing;
                var facing = reversed ? Vector3.right : Vector3.left;
                var expected = profile.Sample(reversed ? PlayerSpriteDirection.Right : PlayerSpriteDirection.Left, false, false, 0);
                Assert.That(expected, Is.Not.Null);
                Assert.That(expected, Is.Not.SameAs(profile.Sample(PlayerSpriteDirection.Front, false, false, 0)));
                var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
                var stats = definition.CalculateStats(1);
                var actor = CombatantState.CreatePartyMember("fixture.facing", 0, definition, 1, stats, stats.maxHealth, 30, 100, "");
                var fighter = stage.EnemySlots[0];
                var tick = typeof(PlayerSpritePresenter).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
                typeof(PlayerSpritePresenter).GetField("targetCamera", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(fighter.worldPresenter, stage.Camera.transform);
                fighter.ConfigureWorld(actor, profile, facing, stage.Camera);
                Assert.That(fighter.worldPresenter.Renderer.sprite, Is.SameAs(expected), "Initial battle frame");
                tick.Invoke(fighter.worldPresenter, null);
                Assert.That(fighter.worldPresenter.Renderer.sprite, Is.SameAs(expected), "Idle battle frame");
                fighter.SetApproachOffset(facing * .2f);
                tick.Invoke(fighter.worldPresenter, null);
                fighter.ResetApproach();
                tick.Invoke(fighter.worldPresenter, null);
                Assert.That(fighter.worldPresenter.Renderer.sprite, Is.SameAs(expected), "Return after attack");
                fighter.ConfigureWorld(actor, profile, facing, stage.Camera);
                tick.Invoke(fighter.worldPresenter, null);
                Assert.That(fighter.worldPresenter.Renderer.sprite, Is.SameAs(expected), "Formation refresh");

                exploration = JonahSpriteBuilder.CreateVisual("Exploration facing fixture", profile, null, facing, true);
                var presenter = exploration.GetComponent<PlayerSpritePresenter>();
                typeof(PlayerSpritePresenter).GetField("targetCamera", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(presenter, stage.Camera.transform);
                tick.Invoke(presenter, null);
                Assert.That(profile.FrontFacing, Is.EqualTo(frontFacing), "Do not modify shared profiles");
                Assert.That(presenter.Renderer.sprite, Is.SameAs(frontFacing
                    ? profile.Sample(PlayerSpriteDirection.Front, false, false, 0) : expected), "Keep exploration facing unchanged");
            }
            finally
            {
                if (exploration != null) UnityEngine.Object.DestroyImmediate(exploration);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test] public void FirstVeinsPresidioKeepsTheFrontIdleWithoutChangingSharedGuardProfiles()
        {
            var scene = EditorSceneManager.OpenPreviewScene(VeinsDungeonBuilder.ScenePath);
            var camera = new GameObject("Presidio orientation fixture", typeof(Camera));
            try
            {
                var actors = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldEncounterActor>(true)).ToArray();
                var patrol = actors.Single(a => a.WorldEncounterId == "gf01_veins_patrol");
                var guards = patrol.GetComponentsInChildren<PlayerSpritePresenter>(true).Where(p => p.enabled && p.AnimationProfile != null).ToArray();
                Assert.That(guards.Length, Is.EqualTo(2));
                foreach (var guard in guards)
                {
                    Assert.That(guard.ForceFrontFacing, Is.True);
                    Assert.That(guard.AnimationProfile.FrontFacing, Is.False, "Shared guard profiles must retain directional animation.");
                    var expected = guard.AnimationProfile.Sample(PlayerSpriteDirection.Front, false, false, 0);
                    Assert.That(guard.Renderer.sprite, Is.SameAs(expected));
                    typeof(PlayerSpritePresenter).GetField("targetCamera", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(guard,camera.transform);
                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        camera.transform.rotation = Quaternion.Euler(12,angle,0);
                        typeof(PlayerSpritePresenter).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guard,null);
                        Assert.That(guard.Renderer.sprite, Is.SameAs(expected));
                        Assert.That(guard.Renderer.flipX, Is.False);
                    }
                }
                Assert.That(actors.Where(a => a != patrol).SelectMany(a => a.GetComponentsInChildren<PlayerSpritePresenter>(true))
                    .Any(p => p.ForceFrontFacing), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(camera); EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
