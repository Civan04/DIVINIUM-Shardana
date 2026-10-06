using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class KaeloSpriteTests
    {
        [TestCase(0f, 28f)]
        [TestCase(90f, 55f)]
        [TestCase(180f, 28f)]
        [TestCase(270f, 90f)]
        public void FacingIsRelativeToCameraIncludingTopDown(float yaw, float pitch)
        {
            Quaternion camera = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Assert.That(PlayerSpritePresenter.ResolveDirection(right, camera), Is.EqualTo(PlayerSpriteDirection.Right));
            Assert.That(PlayerSpritePresenter.ResolveDirection(-right, camera), Is.EqualTo(PlayerSpriteDirection.Left));
            Assert.That(PlayerSpritePresenter.ResolveDirection(forward, camera), Is.EqualTo(PlayerSpriteDirection.Back));
            Assert.That(PlayerSpritePresenter.ResolveDirection(-forward, camera), Is.EqualTo(PlayerSpriteDirection.Front));
            Assert.That(PlayerSpritePresenter.ResolveDirection(forward + right, camera), Is.EqualTo(PlayerSpriteDirection.BackRight));
            Assert.That(PlayerSpritePresenter.ResolveDirection(forward - right, camera), Is.EqualTo(PlayerSpriteDirection.BackLeft));
            Assert.That(PlayerSpritePresenter.ResolveDirection(-forward + right, camera), Is.EqualTo(PlayerSpriteDirection.FrontRight));
            Assert.That(PlayerSpritePresenter.ResolveDirection(-forward - right, camera), Is.EqualTo(PlayerSpriteDirection.FrontLeft));
        }

        [TestCase(22f, PlayerSpriteDirection.Back)]
        [TestCase(23f, PlayerSpriteDirection.BackRight)]
        [TestCase(67f, PlayerSpriteDirection.BackRight)]
        [TestCase(68f, PlayerSpriteDirection.Right)]
        [TestCase(-23f, PlayerSpriteDirection.BackLeft)]
        [TestCase(113f, PlayerSpriteDirection.FrontRight)]
        [TestCase(158f, PlayerSpriteDirection.Front)]
        public void AnalogMovementSelectsEqualDirectionSectors(float angle, PlayerSpriteDirection expected)
        {
            Vector3 movement = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Assert.That(PlayerSpritePresenter.ResolveDirection(movement, Quaternion.identity), Is.EqualTo(expected));
            Assert.That(PlayerSpritePresenter.ResolveDirection(movement * 0.1f, Quaternion.identity), Is.EqualTo(expected));
        }

        [TestCase(PlayerSpriteDirection.Front, "fronte")]
        [TestCase(PlayerSpriteDirection.Back, "retro")]
        [TestCase(PlayerSpriteDirection.Right, "destra")]
        [TestCase(PlayerSpriteDirection.Left, "sinistra")]
        [TestCase(PlayerSpriteDirection.FrontRight, "diagonale_basso_destra")]
        [TestCase(PlayerSpriteDirection.FrontLeft, "diagonale_basso_sinistra")]
        [TestCase(PlayerSpriteDirection.BackRight, "diagonale_alto_destra")]
        [TestCase(PlayerSpriteDirection.BackLeft, "diagonale_alto_sinistra")]
        public void KaeloUsesIdleAndCompleteWalkLoopWithRunFallback(PlayerSpriteDirection direction, string name)
        {
            PlayerSpriteAnimationProfile profile = LoadProfile();
            Sprite idle = profile.Sample(direction, false, false, 0.7f);
            string idleName = name.StartsWith("diagonale_")
                ? "kaelo_idle_" + name.Substring("diagonale_".Length)
                : "kaelo_idle_" + name;
            Assert.That(idle.name, Is.EqualTo(idleName));
            string[] suffixes = { "1_passo_sinistro", "2_passaggio", "3_passo_destro", "2_passaggio" };
            for (int i = 0; i < suffixes.Length; i++)
            {
                float phase = (i + 0.1f) / 4f;
                Sprite walk = profile.Sample(direction, true, false, phase);
                Assert.That(walk.name, Is.EqualTo("kaelo_walk_" + name + "_" + suffixes[i]));
                Assert.That(profile.Sample(direction, true, true, phase), Is.SameAs(walk));
                Assert.That(profile.Sample(direction, true, false, phase + 3f), Is.SameAs(walk));
                Assert.That(walk.pivot, Is.EqualTo(new Vector2(32f, 4f)));
                Assert.That(walk.pixelsPerUnit, Is.EqualTo(32f));
            }
            Assert.That(profile.CycleDuration(false), Is.EqualTo(0.72f).Within(0.001f));
            Assert.That(profile.CycleDuration(true), Is.LessThan(profile.CycleDuration(false)));
        }

        [Test]
        public void LegacyFourDirectionProfileFallsBackWithoutLosingSprite()
        {
            PlayerSpriteAnimationProfile profile = Object.Instantiate(LoadProfile());
            try
            {
                SerializedObject data = new SerializedObject(profile);
                foreach (string name in new[] { "frontRight", "frontLeft", "backRight", "backLeft" })
                {
                    SerializedProperty frames = data.FindProperty(name);
                    frames.FindPropertyRelative("idle").objectReferenceValue = null;
                    frames.FindPropertyRelative("walk").arraySize = 0;
                    frames.FindPropertyRelative("run").arraySize = 0;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                foreach (bool moving in new[] { false, true })
                {
                    Assert.That(profile.Sample(PlayerSpriteDirection.FrontRight, moving, true, 0.6f),
                        Is.SameAs(profile.Sample(PlayerSpriteDirection.Front, moving, true, 0.6f)));
                    Assert.That(profile.Sample(PlayerSpriteDirection.BackLeft, moving, true, 0.6f),
                        Is.SameAs(profile.Sample(PlayerSpriteDirection.Back, moving, true, 0.6f)));
                }
            }
            finally
            {
                Object.DestroyImmediate(profile);
            }
        }

        [Test]
        public void PlayerPrefabAndPixelArtImportAreConfigured()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KaeloSpriteBuilder.PlayerPath);
            PlayerSpritePresenter presenter = prefab.GetComponentInChildren<PlayerSpritePresenter>();
            Assert.That(presenter.AnimationProfile, Is.SameAs(LoadProfile()));
            SpriteRenderer renderer = presenter.GetComponent<SpriteRenderer>();
            Assert.That(renderer.sprite.name, Is.EqualTo("kaelo_idle_retro"));
            Assert.That(renderer.flipX, Is.False);
            Assert.That(renderer.spriteSortPoint, Is.EqualTo(SpriteSortPoint.Pivot));
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { KaeloSpriteBuilder.SpriteFolder }))
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
        }

        [TestCase(PlayerSpritePose.Inspect, "ispezione")]
        [TestCase(PlayerSpritePose.Pickup, "pickup")]
        [TestCase(PlayerSpritePose.Hurt, "hurt")]
        [TestCase(PlayerSpritePose.Kneel, "inginocchiato")]
        public void ActionPosesHaveFourViewsAndDiagonalFallback(PlayerSpritePose pose, string name)
        {
            PlayerSpriteAnimationProfile profile = LoadProfile();
            PlayerSpriteDirection[] directions = { PlayerSpriteDirection.Front, PlayerSpriteDirection.Back,
                PlayerSpriteDirection.Right, PlayerSpriteDirection.Left };
            string[] names = { "fronte", "retro", "destra", "sinistra" };
            for (int i = 0; i < directions.Length; i++)
            {
                Sprite sprite = profile.SamplePose(directions[i], pose);
                Assert.That(sprite, Is.Not.Null);
                Assert.That(sprite.name, Is.EqualTo($"kaelo_{name}_{names[i]}"));
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(32f, 4f)));
            }
            Assert.That(profile.SamplePose(PlayerSpriteDirection.FrontRight, pose),
                Is.SameAs(profile.SamplePose(PlayerSpriteDirection.Front, pose)));
            Assert.That(profile.SamplePose(PlayerSpriteDirection.BackLeft, pose),
                Is.SameAs(profile.SamplePose(PlayerSpriteDirection.Back, pose)));
        }

        [Test]
        public void ActionPosePausesExpiresAndYieldsToMovement()
        {
            GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(KaeloSpriteBuilder.PlayerPath));
            try
            {
                PlayerSpritePresenter presenter = player.GetComponentInChildren<PlayerSpritePresenter>();
                PlayerMotor motor = player.GetComponent<PlayerMotor>();
                SpriteRenderer renderer = presenter.GetComponent<SpriteRenderer>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(PlayerSpritePresenter).GetMethod("Awake", flags).Invoke(presenter, null);
                System.Reflection.MethodInfo tick = typeof(PlayerSpritePresenter).GetMethod("UpdateDirectionalSprite", flags);
                Assert.That(presenter.PlayPose(PlayerSpritePose.Pickup, 0.5f, Vector3.back), Is.True);
                tick.Invoke(presenter, new object[] { null, 0f });
                Assert.That(renderer.sprite.name, Is.EqualTo("kaelo_pickup_fronte"));
                for (int i = 0; i < 5; i++)
                {
                    tick.Invoke(presenter, new object[] { null, 0f });
                }
                Assert.That(presenter.ActivePose, Is.EqualTo(PlayerSpritePose.Pickup));
                tick.Invoke(presenter, new object[] { null, 0.6f });
                tick.Invoke(presenter, new object[] { null, 0.01f });
                Assert.That(presenter.ActivePose, Is.EqualTo(PlayerSpritePose.None));
                Assert.That(renderer.sprite.name, Is.EqualTo("kaelo_idle_retro"));

                presenter.PlayPose(PlayerSpritePose.Inspect, 0.5f, Vector3.right);
                typeof(PlayerMotor).GetField("planarVelocity", flags).SetValue(motor, Vector3.right);
                tick.Invoke(presenter, new object[] { null, 0.01f });
                Assert.That(presenter.ActivePose, Is.EqualTo(PlayerSpritePose.None));
                Assert.That(renderer.sprite.name, Does.StartWith("kaelo_walk_destra_"));
                Assert.That(renderer.flipX, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        private static PlayerSpriteAnimationProfile LoadProfile()
        {
            PlayerSpriteAnimationProfile profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath);
            Assert.That(profile, Is.Not.Null);
            return profile;
        }
    }
}
