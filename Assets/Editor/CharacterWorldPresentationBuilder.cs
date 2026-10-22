using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class CharacterWorldPresentationBuilder
    {
        public const string MaterialPath = "Assets/Materials/Characters/WorldSprite.mat";
        public const string ShadowMaterialPath = "Assets/Materials/Characters/GroundShadow.mat";

        public static bool ConfigureVisual(PlayerSpritePresenter presenter, Material material, Material shadowMaterial)
        {
            if (presenter.AnimationProfile == null) return false;
            bool changed = false;
            var renderer = presenter.Renderer;
            string shader = renderer.sharedMaterial != null ? renderer.sharedMaterial.shader.name : "";
            if (shader == "Sprites/Default" || shader == "Universal Render Pipeline/2D/Sprite-Unlit-Default")
            {
                renderer.sharedMaterial = material;
                renderer.receiveShadows = true;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                // Ambient SH is sampled by the shader; per-object probes are not needed for this flat art.
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                changed = true;
            }
            if (presenter.GetComponentInChildren<CharacterGroundShadow>(true) == null)
            {
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shadow.name = "Ground Shadow";
                UnityEngine.Object.DestroyImmediate(shadow.GetComponent<Collider>());
                shadow.transform.SetParent(presenter.transform, false);
                shadow.transform.SetPositionAndRotation(renderer.transform.position + Vector3.up * .015f, Quaternion.Euler(90, 0, 0));
                shadow.transform.localScale = new Vector3(.85f, .5f, 1);
                var mesh = shadow.GetComponent<MeshRenderer>(); mesh.sharedMaterial = shadowMaterial;
                shadow.AddComponent<CharacterGroundShadow>().Configure(presenter, mesh);
                changed = true;
            }
            return changed;
        }

        public static bool EnsureBody(PlayerSpritePresenter presenter)
        {
            if (presenter.GetComponentInParent<PlayerMotor>() != null) return false;
            var npc = presenter.GetComponentInParent<NpcDialogueInteractable>();
            var encounter = presenter.GetComponentInParent<WorldEncounterActor>();
            // Narrative-only doubles are never solid; their staging can overlap the real player.
            if (npc == null && encounter == null) return false;
            Transform parent = npc != null ? npc.transform : presenter.transform.parent;
            if (parent == null) return false;
            string name = "Character Collision - " + presenter.name;
            if (parent.Find(name) != null) return false;
            Vector3 feet = presenter.Renderer.transform.position;
            var root = npc != null ? npc.transform : encounter.transform;
            if (root.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger && c.enabled &&
                c.bounds.Contains(feet + Vector3.up * .2f))) return false;
            var body = new GameObject(name); body.transform.SetParent(parent, false); body.transform.position = feet;
            var scale = body.transform.lossyScale;
            body.transform.localScale = new Vector3(1 / Mathf.Max(.001f, Mathf.Abs(scale.x)),
                1 / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1 / Mathf.Max(.001f, Mathf.Abs(scale.z)));
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * .75f; capsule.height = 1.5f; capsule.radius = .28f;
            return true;
        }

        [MenuItem("DIVINIUM/Art/Complete World Character Presentation")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials/Characters")) AssetDatabase.CreateFolder("Assets/Materials", "Characters");
                CreateMaterial(MaterialPath, "Divinium/Characters/World Sprite");
                CreateMaterial(ShadowMaterialPath, "Divinium/Characters/Ground Shadow");
                foreach (string path in new[] { KaeloSpriteBuilder.PlayerPath }.Concat(CurrentCharacterSpriteBuilder.Characters
                    .Where(n => n != "Kaelo").Select(n => "Assets/Prefabs/Gameplay/" + n + "Overworld.prefab")))
                {
                    string before = File.ReadAllText(path);
                    var prefab = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        bool changed = false;
                        foreach (var p in prefab.GetComponentsInChildren<PlayerSpritePresenter>(true))
                            changed |= ConfigureVisual(p, AssetDatabase.LoadAssetAtPath<Material>(MaterialPath), AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath));
                        if (!changed) continue;
                        PrefabUtility.SaveAsPrefabAsset(prefab, path);
                        PreserveLogic(path, before);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(prefab); }
                }
                AssetDatabase.Refresh();
                foreach (string path in CharacterPlaceholderBuilder.ScenePaths().Concat(new[] { ChapterOneEnvironmentKitBuilder.PreviewPath }))
                {
                    string before = File.ReadAllText(path);
                    var scene = EditorSceneManager.OpenScene(path);
                    bool changed = false;
                    Physics.SyncTransforms();
                    foreach (var p in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true)))
                    {
                        if (p.AnimationProfile == null) continue;
                        changed |= ConfigureVisual(p, AssetDatabase.LoadAssetAtPath<Material>(MaterialPath), AssetDatabase.LoadAssetAtPath<Material>(ShadowMaterialPath));
                        changed |= EnsureBody(p);
                    }
                    if (!changed) continue;
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
                    PreserveLogic(path, before);
                    Debug.Log("WORLD CHARACTER PRESENTATION UPDATED: " + path);
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static void CreateMaterial(string path, string shaderName)
        {
            if (File.Exists(path)) return;
            var shader = Shader.Find(shaderName) ?? throw new MissingReferenceException(shaderName);
            AssetDatabase.CreateAsset(new Material(shader), path);
        }

        private static void PreserveLogic(string path, string before)
        {
            var pattern = new Regex(@"^--- !u!(?<type>\d+) &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var original = pattern.Matches(before).Cast<Match>().ToDictionary(m => m.Groups["id"].Value, m => m.Value);
            string saved = pattern.Replace(File.ReadAllText(path), m =>
            {
                if (!original.TryGetValue(m.Groups["id"].Value, out string old)) return m.Value;
                string type = m.Groups["type"].Value;
                if (type == "1" || type == "4" || type == "212") return m.Value;
                if (type == "1001" && Regex.Replace(old, @"[ \t]+$", "", RegexOptions.Multiline) !=
                    Regex.Replace(m.Value, @"[ \t]+$", "", RegexOptions.Multiline)) return m.Value;
                // Keep gameplay records and whitespace-only prefab serialization churn unchanged.
                return old;
            });
            File.WriteAllText(path, saved, new UTF8Encoding(false));
        }

        public static void RunFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void InspectFromCommandLine()
        {
            try
            {
                foreach (string path in CharacterPlaceholderBuilder.ScenePaths())
                {
                    var scene = EditorSceneManager.OpenScene(path);
                    foreach (var p in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true)))
                    {
                        if (p.AnimationProfile == null) continue;
                        Debug.Log("CHARACTER: " + scene.name + " | " + p.name + " | source=" + p.MotionRoot.name +
                            " | feet=" + p.Renderer.transform.position + " | npc=" + (p.GetComponentInParent<NpcDialogueInteractable>() != null) +
                            " | colliders=" + string.Join(", ", p.MotionRoot.GetComponentsInChildren<Collider>(true)
                                .Select(c => c.name + ":" + c.GetType().Name + ":trigger=" + c.isTrigger + ":enabled=" + c.enabled)));
                    }
                }
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
