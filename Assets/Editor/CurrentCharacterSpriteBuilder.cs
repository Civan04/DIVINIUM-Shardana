using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    // Import only the author's current cells. This never opens or regenerates a story scene.
    public static class CurrentCharacterSpriteBuilder
    {
        public const string ManifestPath = "Assets/Art/Characters/SpriteImportManifest.json";
        public static readonly string[] Characters = { "Kaelo", "Jonah", "Arua", "Silar", "Tiria", "Cleito", "Mannequin" };
        private static readonly string[] Directions = { "fronte", "retro", "destra", "sinistra", "basso_destra", "basso_sinistra", "alto_destra", "alto_sinistra" };
        private static readonly string[] Properties = { "front", "back", "right", "left", "frontRight", "frontLeft", "backRight", "backLeft" };

        [Serializable] public sealed class Entry
        {
            public string character, category, action, direction, assetPath, source, sha256;
            public int frame;
        }
        [Serializable] public sealed class Manifest { public int schemaVersion; public string sourceRoot; public Entry[] entries; }

        public static Manifest ReadManifest() => JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        public static string ProfilePath(string character) => "Assets/GameData/Characters/" + character + "ExplorationAnimations.asset";

        [MenuItem("DIVINIUM/Art/Configure Current Character Sprite Sets")]
        public static void Build()
        {
            var manifest = ReadManifest();
            if (manifest.schemaVersion != 1 || manifest.entries == null || manifest.entries.Length == 0)
                throw new InvalidDataException("Missing current sprite import manifest.");
            foreach (var entry in manifest.entries)
                if (!File.Exists(entry.assetPath) || Hash(entry.assetPath) != entry.sha256)
                    throw new InvalidDataException("Sprite does not match the author's frame: " + entry.assetPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var entry in manifest.entries) ConfigureTexture(entry.assetPath);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (string character in Characters)
            {
                ConfigureProfile(character, manifest.entries.Where(e => e.character == character).ToArray());
                CreateMissingPrefab(character);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CURRENT CHARACTER SPRITES READY: " + manifest.entries.Length + " exact source PNGs; cast and neutral profiles; existing scene/prefab GUIDs preserved.");
        }

        public static void ConfigureTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            var pivot = new Vector2(.5f, 4f / height);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                importer.spritePixelsPerUnit == 32 && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed && importer.alphaIsTransparency &&
                importer.wrapMode == TextureWrapMode.Clamp && importer.npotScale == TextureImporterNPOTScale.None &&
                settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot &&
                settings.spriteMeshType == SpriteMeshType.FullRect && !settings.spriteGenerateFallbackPhysicsShape) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            AssetDatabase.WriteImportSettingsIfDirty(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        public static void ConfigureProfile(string character, Entry[] entries)
        {
            string path = ProfilePath(character);
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(path);
            bool created = profile == null;
            if (created)
            {
                profile = ScriptableObject.CreateInstance<PlayerSpriteAnimationProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            var data = new SerializedObject(profile);
            data.FindProperty("frontFacing").boolValue = character == "Limarra" || character == "Frazigu" || character == "CasciaAperta";
            for (int i = 0; i < Directions.Length; i++)
            {
                string direction = Directions[i];
                var frames = data.FindProperty(Properties[i]);
                var idle = entries.Single(e => e.category.StartsWith("idle_", StringComparison.Ordinal) && e.direction == direction);
                frames.FindPropertyRelative("idle").objectReferenceValue = Load(idle);
                var walk = entries.Where(e => e.category.StartsWith("walk_", StringComparison.Ordinal) && e.direction == direction).OrderBy(e => e.frame).ToArray();
                if (walk.Length != 0 && walk.Length != 3) throw new InvalidDataException("Incomplete walk: " + character + "/" + direction);
                var sequence = frames.FindPropertyRelative("walk");
                sequence.arraySize = walk.Length == 0 ? 0 : 4;
                int[] order = { 0, 1, 2, 1 };
                for (int frame = 0; frame < sequence.arraySize; frame++) sequence.GetArrayElementAtIndex(frame).objectReferenceValue = Load(walk[order[frame]]);
                frames.FindPropertyRelative("run").arraySize = 0;
                if (i >= 4) continue;
                SetPose(frames, entries, direction, "inspect", "interaction", 3);
                SetPose(frames, entries, direction, "pickup", "pickup", 3);
                SetPose(frames, entries, direction, "hurt", "hurt", 2);
                SetPose(frames, entries, direction, "kneel", "kneel", 3);
                var seated = entries.Where(e => e.action == "seduto_rialzato" && e.direction == direction).OrderBy(e => e.frame).ToArray();
                if (seated.Length == 4)
                {
                    var sequenceFrames = frames.FindPropertyRelative("seated"); sequenceFrames.arraySize = seated.Length;
                    for (int frame = 0; frame < seated.Length; frame++) sequenceFrames.GetArrayElementAtIndex(frame).objectReferenceValue = Load(seated[frame]);
                }
            }
            if (created)
            {
                data.FindProperty("walkCycleDuration").floatValue = character == "Jonah" ? .64f : .72f;
                data.FindProperty("runCycleDuration").floatValue = character == "Jonah" ? .4f : .43f;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
        }

        private static void SetPose(SerializedProperty frames, Entry[] entries, string direction, string property, string action, int frame)
        {
            var entry = entries.SingleOrDefault(e => e.category == "actions" && e.action == action && e.direction == direction && e.frame == frame);
            frames.FindPropertyRelative(property).objectReferenceValue = entry == null ? null : Load(entry);
        }

        private static void CreateMissingPrefab(string character)
        {
            if (character == "Kaelo") return; // Existing Player and all scene actors already reference the preserved profile.
            string path = "Assets/Prefabs/Gameplay/" + character + "Overworld.prefab";
            if (File.Exists(path)) return;
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(ProfilePath(character));
            var visual = JonahSpriteBuilder.CreateVisual(character + " Overworld", profile, null, Vector3.back, false);
            try { PrefabUtility.SaveAsPrefabAsset(visual, path); }
            finally { UnityEngine.Object.DestroyImmediate(visual); }
        }

        private static Sprite Load(Entry entry) => AssetDatabase.LoadAssetAtPath<Sprite>(entry.assetPath)
            ?? throw new MissingReferenceException("Sprite import failed: " + entry.assetPath);

        public static string Hash(string path)
        {
            using (var algorithm = SHA256.Create())
                return BitConverter.ToString(algorithm.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }
}
