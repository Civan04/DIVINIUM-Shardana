using System.IO;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class KaeloSpriteBuilder
    {
        public const string SpriteFolder = "Assets/Art/Characters/Kaelo";
        public const string ProfilePath = "Assets/GameData/Characters/KaeloExplorationAnimations.asset";
        public const string PlayerPath = "Assets/Prefabs/Gameplay/Player.prefab";

        [MenuItem("DIVINIUM/Gameplay/Configure Kaelo Exploration Sprites")]
        public static void Build()
        {
            foreach (string path in Directory.GetFiles(SpriteFolder, "*.png", SearchOption.AllDirectories))
            {
                ConfigureTexture(path.Replace('\\', '/'));
            }

            PlayerSpriteAnimationProfile profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<PlayerSpriteAnimationProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            SerializedObject data = new SerializedObject(profile);
            SetDirection(data.FindProperty("front"), "fronte");
            SetDirection(data.FindProperty("back"), "retro");
            SetDirection(data.FindProperty("right"), "destra");
            SetDirection(data.FindProperty("left"), "sinistra");
            SetDiagonal(data.FindProperty("frontRight"), "basso_destra");
            SetDiagonal(data.FindProperty("frontLeft"), "basso_sinistra");
            SetDiagonal(data.FindProperty("backRight"), "alto_destra");
            SetDiagonal(data.FindProperty("backLeft"), "alto_sinistra");
            data.ApplyModifiedPropertiesWithoutUndo();

            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                PlayerSpritePresenter presenter = player.GetComponentInChildren<PlayerSpritePresenter>(true);
                SerializedObject presenterData = new SerializedObject(presenter);
                presenterData.FindProperty("animationProfile").objectReferenceValue = profile;
                presenterData.ApplyModifiedPropertiesWithoutUndo();
                SpriteRenderer renderer = presenter.GetComponent<SpriteRenderer>();
                renderer.sprite = profile.Sample(PlayerSpriteDirection.Back, false, false, 0f);
                renderer.flipX = false;
                renderer.spriteSortPoint = SpriteSortPoint.Pivot;
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Kaelo exploration sprites configured on the shared Player prefab.");
        }

        private static void ConfigureTexture(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            // Source feet end at row 59 of a 64px cell, leaving four transparent rows.
            settings.spritePivot = new Vector2(0.5f, 4f / 64f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void SetDirection(SerializedProperty property, string direction)
        {
            property.FindPropertyRelative("idle").objectReferenceValue = LoadSprite($"kaelo_idle_{direction}.png");
            property.FindPropertyRelative("inspect").objectReferenceValue = LoadSprite($"Inspect/kaelo_ispezione_{direction}.png");
            property.FindPropertyRelative("pickup").objectReferenceValue = LoadSprite($"Pickup/kaelo_pickup_{direction}.png");
            property.FindPropertyRelative("hurt").objectReferenceValue = LoadSprite($"Hurt/kaelo_hurt_{direction}.png");
            property.FindPropertyRelative("kneel").objectReferenceValue = LoadSprite($"Kneel/kaelo_inginocchiato_{direction}.png");
            SetWalkFrames(property, $"Walk/kaelo_walk_{direction}");
        }

        private static void SetDiagonal(SerializedProperty property, string direction)
        {
            string prefix = $"WalkDiagonal/kaelo_walk_diagonale_{direction}";
            property.FindPropertyRelative("idle").objectReferenceValue = LoadSprite($"IdleDiagonal/kaelo_idle_{direction}.png");
            SetWalkFrames(property, prefix);
        }

        private static void SetWalkFrames(SerializedProperty property, string prefix)
        {
            string[] suffixes = { "1_passo_sinistro", "2_passaggio", "3_passo_destro", "2_passaggio" };
            SerializedProperty frames = property.FindPropertyRelative("walk");
            frames.arraySize = suffixes.Length;
            for (int i = 0; i < suffixes.Length; i++)
            {
                frames.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite($"{prefix}_{suffixes[i]}.png");
            }
            property.FindPropertyRelative("run").arraySize = 0;
        }

        private static Sprite LoadSprite(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/" + name);
            if (sprite == null)
            {
                throw new MissingReferenceException("Missing Kaelo sprite: " + name);
            }
            return sprite;
        }
    }
}
