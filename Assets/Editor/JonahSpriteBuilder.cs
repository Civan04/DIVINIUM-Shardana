using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class JonahSpriteBuilder
    {
        public const string SpriteFolder = "Assets/Art/Characters/Jonah";
        public const string ProfilePath = "Assets/GameData/Characters/JonahExplorationAnimations.asset";
        public const string PrefabPath = "Assets/Prefabs/Gameplay/JonahOverworld.prefab";
        public const string VisualName = "Overworld Pixel Visual";

        [MenuItem("DIVINIUM/Art/Integrate Jonah in Chapter 1")]
        public static void Build()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save your open scenes before integrating Jonah.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                ConfigureImports();
                var profile = CreateProfile();
                if (!File.Exists(PrefabPath))
                {
                    var actor = CreateVisual("Jonah Overworld", profile, null, Vector3.back, false);
                    try { PrefabUtility.SaveAsPrefabAsset(actor, PrefabPath); }
                    finally { UnityEngine.Object.DestroyImmediate(actor); }
                }
                AssetDatabase.SaveAssets();
                foreach (string sceneName in new[] { "Veins", "SaDomu" })
                {
                    string path = "Assets/Scenes/Story/Chapter01/Chapter01_" + sceneName + ".unity";
                    string original = File.ReadAllText(path);
                    var scene = EditorSceneManager.OpenScene(path);
                    profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(ProfilePath);
                    var actors = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                        .Where(node => node.name == "Jonah" || node.name.StartsWith("Jonah -", StringComparison.Ordinal) ||
                            node.name == "Jonah at Sa Domu" || node.name == "Kaelo - allestimento").ToArray();
                    foreach (var actor in actors)
                    {
                        if (actor.Find(VisualName) != null) continue;
                        var actorProfile = actor.name.StartsWith("Kaelo", StringComparison.Ordinal)
                            ? AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath) : profile;
                        // Keep carrier transforms, interaction triggers and staging references intact.
                        foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                        foreach (var presenter in actor.GetComponentsInChildren<PlayerSpritePresenter>(true)) presenter.enabled = false;
                        var visual = CreateVisual(VisualName, actorProfile, actor, Vector3.back,
                            actor.name.EndsWith("allestimento", StringComparison.Ordinal));
                        visual.transform.SetParent(actor, false);
                        // Old sprite carriers were centred at y=1.1; new sprites are anchored at the feet.
                        visual.transform.localPosition = actor.GetComponent<SpriteRenderer>() != null
                            ? new Vector3(0f, -1.1f, 0f) : Vector3.zero;
                    }
                    EditorSceneManager.SaveScene(scene);
                    PreserveNonVisualDocuments(path, original);
                    Debug.Log("Jonah visuals integrated in " + sceneName + ": " + actors.Length + " scene actors.");
                }
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (setup.Any(value => value.isLoaded && value.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void PreserveNonVisualDocuments(string path, string original)
        {
            // Opening a scene invokes other components' OnValidate (including quest normalization).
            // Preserve their serialized documents verbatim; only visual documents may change here.
            var documents = new Regex(@"^--- !u!(?<type>\d+) &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var originals = documents.Matches(original).Cast<Match>().ToDictionary(match => match.Groups["id"].Value);
            string output = documents.Replace(File.ReadAllText(path), match =>
            {
                if (!originals.TryGetValue(match.Groups["id"].Value, out var before)) return match.Value;
                string type = before.Groups["type"].Value;
                bool visual = type == "4" || type == "23" || type == "212" ||
                    type == "114" && before.Value.Contains("::DiviniumShardana.Gameplay.PlayerSpritePresenter");
                return visual ? match.Value : before.Value;
            });
            File.WriteAllText(path, output, new UTF8Encoding(false));
        }

        public static GameObject CreateVisual(string name, PlayerSpriteAnimationProfile profile,
            Transform source, Vector3 facing, bool unscaled)
        {
            if (profile == null) throw new MissingReferenceException("Missing exploration animation profile.");
            var actor = new GameObject(name);
            var billboard = new GameObject("Sprite");
            billboard.transform.SetParent(actor.transform, false);
            var renderer = billboard.AddComponent<SpriteRenderer>();
            renderer.sprite = profile.Sample(PlayerSpriteDirection.Front, false, false, 0f);
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            actor.AddComponent<PlayerSpritePresenter>().ConfigureSceneActor(profile, source != null ? source : actor.transform,
                renderer, billboard.transform, facing, unscaled);
            if (File.Exists(CharacterWorldPresentationBuilder.MaterialPath) && File.Exists(CharacterWorldPresentationBuilder.ShadowMaterialPath))
                CharacterWorldPresentationBuilder.ConfigureVisual(actor.GetComponent<PlayerSpritePresenter>(),
                    AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.MaterialPath),
                    AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.ShadowMaterialPath));
            return actor;
        }

        private static void ConfigureImports()
        {
            foreach (string file in Directory.GetFiles(SpriteFolder, "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 4f / 64f);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static PlayerSpriteAnimationProfile CreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(ProfilePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<PlayerSpriteAnimationProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var data = new SerializedObject(profile);
            string[] properties = { "front", "back", "right", "left", "frontRight", "frontLeft", "backRight", "backLeft" };
            string[] directions = { "fronte", "retro", "destra", "sinistra", "basso_destra", "basso_sinistra", "alto_destra", "alto_sinistra" };
            for (int i = 0; i < properties.Length; i++)
            {
                string idle = i < 4 ? "idle_cardinali" : "idle_diagonali";
                string walk = i < 4 ? "walk_cardinale" : "walk_diagonale";
                var entry = data.FindProperty(properties[i]);
                entry.FindPropertyRelative("idle").objectReferenceValue = Sprite(idle, directions[i] + "_idle");
                var frames = entry.FindPropertyRelative("walk"); frames.arraySize = 4;
                int[] sequence = { 1, 2, 3, 2 };
                for (int j = 0; j < sequence.Length; j++)
                    frames.GetArrayElementAtIndex(j).objectReferenceValue = Sprite(walk, directions[i] + "_" + sequence[j]);
                entry.FindPropertyRelative("run").arraySize = 0;
            }
            data.FindProperty("walkCycleDuration").floatValue = 0.64f;
            data.FindProperty("runCycleDuration").floatValue = 0.4f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return profile;
        }

        private static Sprite Sprite(string folder, string name)
        {
            string path = SpriteFolder + "/" + folder + "/jonah_" + name + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new MissingReferenceException(path);
        }
    }
}
