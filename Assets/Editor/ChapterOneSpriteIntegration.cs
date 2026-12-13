using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneSpriteIntegration
    {
        private static readonly HashSet<string> changedIds = new HashSet<string>();
        public const string ManifestPath = "Assets/Art/Characters/ChapterOneSpriteManifest.json";
        public static string Evidence => Environment.GetEnvironmentVariable("DIVINIUM_ALPHA_EVIDENCE") ??
            "/home/ivan-pc/.local/share/divinium-verification/c1-sprites-r35-20261213";
        public static string[] ScenePaths => EditorBuildSettings.scenes.Where(s => s.enabled &&
            s.path.StartsWith("Assets/Scenes/Story/Chapter01/", StringComparison.Ordinal)).Select(s => s.path).ToArray();
        public static string Hierarchy(Transform node) => node.parent == null ? node.name : Hierarchy(node.parent) + "/" + node.name;

        public static string EnemyProfile(string id)
        {
            if (id == "water_slime_c1") return "Limarra";
            if (id == "cheese_blob_c1") return "Frazigu";
            if (id == "infested_chest_c1") return "CasciaAperta";
            if (id.StartsWith("pressure_regulator", StringComparison.Ordinal)) return "Regolatore";
            if (id.StartsWith("vein_pulsator", StringComparison.Ordinal)) return "Pulsatore";
            if (id == "concord_guard_c1_pole") return "GuardiaFemminile";
            if (id == "ordeal_warrior" || id.StartsWith("concord_guard", StringComparison.Ordinal)) return "GuardiaMaschile";
            return null;
        }

        public static PlayerSpriteAnimationProfile Profile(string character) =>
            AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath(character))
            ?? throw new MissingReferenceException(character);

        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Evidence);
                var manifest = JsonUtility.FromJson<CurrentCharacterSpriteBuilder.Manifest>(File.ReadAllText(ManifestPath));
                if (manifest.schemaVersion != 1 || manifest.entries.Length != 192) throw new InvalidDataException("Invalid C1 sprite manifest.");
                foreach (var e in manifest.entries)
                {
                    if (CurrentCharacterSpriteBuilder.Hash(e.assetPath) != e.sha256) throw new InvalidDataException(e.assetPath);
                    CurrentCharacterSpriteBuilder.ConfigureTexture(e.assetPath);
                }
                foreach (string character in manifest.entries.Select(e => e.character).Distinct())
                    CurrentCharacterSpriteBuilder.ConfigureProfile(character, manifest.entries.Where(e => e.character == character).ToArray());
                AssetDatabase.SaveAssets();
                var enemies = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/GameData/Combat" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                    .Where(e => EnemyProfile(e.EnemyId) != null).ToArray();
                foreach (var enemy in enemies)
                {
                    var data = new SerializedObject(enemy);
                    data.FindProperty("portrait").objectReferenceValue = Profile(EnemyProfile(enemy.EnemyId)).Sample(PlayerSpriteDirection.Front, false, false, 0);
                    data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(enemy);
                }
                foreach (string path in ScenePaths)
                {
                    string original = File.ReadAllText(path); changedIds.Clear();
                    var scene = EditorSceneManager.OpenScene(path);
                    var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                    int audience = 0, changed = 0;
                    foreach (var p in nodes.Select(n => n.GetComponent<PlayerSpritePresenter>()).Where(p => p != null))
                    {
                        if (p.GetComponentInParent<CombatStageActorView>(true) != null) continue;
                        string hierarchy = Hierarchy(p.transform), character = null;
                        var encounter = p.GetComponentInParent<WorldEncounterActor>();
                        if (hierarchy.Contains("/Spectator - "))
                        {
                            int i = audience++;
                            character = "Cittadino" + (i % 2 == 0 ? "Uomo" : "Donna") + new[] { "Ardesia", "Salvia", "Terracotta" }[(i / 2) % 3];
                        }
                        else if (hierarchy.Contains("/Caliel -")) character = "Caliel";
                        else if (hierarchy.Contains("/Chamuel -")) character = "Chamuel";
                        else if (hierarchy.Contains("/Court guard -")) character = p.transform.position.x < 0 ? "GuardiaMaschile" : "GuardiaFemminile";
                        else if (hierarchy.Contains("/Corridor Guard ")) character = hierarchy.Contains("/Corridor Guard 2/") ? "GuardiaFemminile" : "GuardiaMaschile";
                        else if (hierarchy.Contains("/Slime pacifico ")) character = "Limarra";
                        else if (encounter != null)
                        {
                            var ids = encounter.Encounter.Enemies.SelectMany(e => Enumerable.Repeat(e.Enemy.EnemyId, e.Count)).ToArray();
                            var siblings = encounter.GetComponentsInChildren<PlayerSpritePresenter>(true).OrderBy(v => Hierarchy(v.transform), StringComparer.Ordinal).ToArray();
                            int index = Array.IndexOf(siblings, p);
                            if (index >= ids.Length) throw new InvalidDataException("Visual count exceeds enemies: " + hierarchy);
                            character = EnemyProfile(ids[index]);
                        }
                        if (character == null) continue;
                        Assign(p, character); changed++;
                    }
                    foreach (var view in nodes.Select(n => n.GetComponent<CombatView>()).Where(v => v != null))
                    {
                        var visuals = view.fighterVisuals.ToDictionary(v => v.characterId, StringComparer.Ordinal);
                        foreach (var enemy in enemies) visuals[enemy.EnemyId] = new CombatView.FighterVisual { characterId = enemy.EnemyId, sprites = Profile(EnemyProfile(enemy.EnemyId)) };
                        view.fighterVisuals = visuals.Values.OrderBy(v => v.characterId, StringComparer.Ordinal).ToArray();
                        Touch(view); EditorUtility.SetDirty(view);
                    }
                    foreach (var actor in nodes.Select(n => n.GetComponent<WorldEncounterActor>()).Where(a => a != null && a.Encounter.Enemies.Any(e => e.Enemy.EnemyId == "infested_chest_c1")))
                        ConfigureMimic(actor);
                    foreach (var sheep in nodes.Where(n => n.parent != null && n.parent.name == "Pecore - prototipo visibile" && n.name.StartsWith("Pecora ", StringComparison.Ordinal)))
                    {
                        foreach (var mesh in sheep.GetComponentsInChildren<MeshRenderer>(true)) { Touch(mesh); mesh.enabled = false; }
                        if (sheep.GetComponentInChildren<PlayerSpritePresenter>(true) == null) AddVisual(sheep, "Pecora", Vector3.zero);
                    }
                    var flock = nodes.FirstOrDefault(n => n.name == "Pecore - prototipo visibile");
                    if (flock != null)
                    {
                        var shepherd = flock.Find("Pastore - sprite approvato")?.GetComponent<PlayerSpritePresenter>() ??
                            AddVisual(flock, "Pastore", new Vector3(3.1f, 0, -.6f));
                        Touch(shepherd.gameObject);
                        var marker = shepherd.GetComponent<NpcMapMarker>() ?? shepherd.gameObject.AddComponent<NpcMapMarker>();
                        marker.Configure(Resources.Load<GameIconCatalog>("UI/GameIconCatalog"), shepherd.Renderer);
                        Touch(marker);
                    }
                    foreach (var stage in nodes.Select(n => n.GetComponent<CombatWorldStage>()).Where(s => s != null))
                    {
                        Touch(stage);
                        var data = new SerializedObject(stage);
                        var renderers = data.FindProperty("explorationVisuals");
                        var current = Enumerable.Range(0, renderers.arraySize).Select(i => renderers.GetArrayElementAtIndex(i).objectReferenceValue as Renderer);
                        var added = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true))
                            .Where(p => p.GetComponentInParent<CombatStageActorView>(true) == null &&
                                (p.AnimationProfile == Profile("Pastore") || p.AnimationProfile == Profile("Pecora") ||
                                 p.AnimationProfile == Profile("CasciaChiusa")))
                            .SelectMany(p => p.GetComponentsInChildren<Renderer>(true));
                        var all = current.Concat(added).Where(r => r != null && r.GetComponentInParent<CombatStageActorView>(true) == null).Distinct().ToArray();
                        renderers.arraySize = all.Length;
                        for (int i = 0; i < all.Length; i++) renderers.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                        data.ApplyModifiedPropertiesWithoutUndo();
                        if (PrefabUtility.IsPartOfPrefabInstance(stage)) PrefabUtility.RecordPrefabInstancePropertyModifications(stage);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
                    PreserveUntouched(path, original);
                    Debug.Log("C1 SPRITE SCENE READY: " + scene.name + " | replaced=" + changed + " | spectators=" + audience);
                }
                PlayerSettings.defaultCursor = null;
                PlayerSettings.cursorHotspot = Vector2.zero;
                AssetDatabase.SaveAssets();
                Debug.Log("C1 SPRITE INTEGRATION PASSED: 192 original PNGs; 18 profiles; system cursor.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        private static void Assign(PlayerSpritePresenter presenter, string character)
        {
            Touch(presenter); Touch(presenter.Renderer);
            var data = new SerializedObject(presenter);
            data.FindProperty("animationProfile").objectReferenceValue = Profile(character);
            data.ApplyModifiedPropertiesWithoutUndo();
            presenter.Renderer.sprite = Profile(character).Sample(PlayerSpriteDirection.Front, false, false, 0);
            presenter.Renderer.color = Color.white;
            if (PrefabUtility.IsPartOfPrefabInstance(presenter)) PrefabUtility.RecordPrefabInstancePropertyModifications(presenter);
            if (PrefabUtility.IsPartOfPrefabInstance(presenter.Renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(presenter.Renderer);
            EditorUtility.SetDirty(presenter); EditorUtility.SetDirty(presenter.Renderer);
        }

        private static PlayerSpritePresenter AddVisual(Transform parent, string character, Vector3 position)
        {
            Touch(parent);
            var go = JonahSpriteBuilder.CreateVisual(character + " - sprite approvato", Profile(character), parent, Vector3.back, true);
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var scale = parent.lossyScale;
            go.transform.localScale = new Vector3(1 / Mathf.Abs(scale.x), 1 / Mathf.Abs(scale.y), 1 / Mathf.Abs(scale.z));
            var p = go.GetComponent<PlayerSpritePresenter>();
            CharacterWorldPresentationBuilder.ConfigureVisual(p,
                AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.MaterialPath),
                AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.ShadowMaterialPath));
            return p;
        }

        private static void ConfigureMimic(WorldEncounterActor actor)
        {
            Touch(actor.gameObject);
            var presenter = actor.GetComponentInChildren<PlayerSpritePresenter>(true);
            if (presenter == null)
            {
                foreach (var mesh in actor.GetComponentsInChildren<MeshRenderer>(true)) { Touch(mesh); mesh.enabled = false; }
                presenter = AddVisual(actor.transform, "CasciaChiusa", Vector3.zero);
            }
            Assign(presenter, "CasciaChiusa");
            var presentation = actor.GetComponent<InfestedChestSpritePresentation>() ?? actor.gameObject.AddComponent<InfestedChestSpritePresentation>();
            presentation.Configure(presenter, actor.GetComponent<WorldChestPresentation>(), actor.GetComponent<CombatEncounterEntrance>(), Profile("CasciaChiusa"), Profile("CasciaAperta"));
        }

        private static void Touch(UnityEngine.Object obj)
        {
            changedIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString());
            if (!PrefabUtility.IsPartOfPrefabInstance(obj)) return;
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            changedIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(PrefabUtility.GetPrefabInstanceHandle(obj)).targetObjectId.ToString());
        }

        private static void PreserveUntouched(string path, string before)
        {
            // Unity OnValidate may normalize unrelated gameplay data when a scene is saved.
            var documents = new Regex(@"^--- !u!\d+ &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var originals = documents.Matches(before).Cast<Match>().ToDictionary(m => m.Groups["id"].Value, m => m.Value);
            string output = documents.Replace(File.ReadAllText(path), m =>
                !changedIds.Contains(m.Groups["id"].Value) && originals.TryGetValue(m.Groups["id"].Value, out var old) ? old : m.Value);
            File.WriteAllText(path, output, new UTF8Encoding(false));
        }

        public static void Inspect()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                foreach (string path in ScenePaths)
                {
                    var scene = EditorSceneManager.OpenScene(path);
                    foreach (var p in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true)))
                        Debug.Log("SPRITE ACTOR | " + scene.name + " | " + Hierarchy(p.transform) + " | " +
                            (p.AnimationProfile == null ? "NULL" : p.AnimationProfile.name) + " | " + p.Renderer.transform.position);
                    foreach (var actor in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldEncounterActor>(true)))
                        Debug.Log("SPRITE ENCOUNTER | " + Hierarchy(actor.transform) + " | " + actor.WorldEncounterId + " | " +
                            string.Join(",", actor.Encounter.Enemies.SelectMany(e => Enumerable.Repeat(e.Enemy.EnemyId, e.Count))));
                }
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
