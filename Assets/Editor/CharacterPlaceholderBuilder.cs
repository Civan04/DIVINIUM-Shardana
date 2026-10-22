using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class CharacterPlaceholderBuilder
    {
        public const string VisualPrefix = "Neutral Character Visual - ";
        public const string MannequinProfile = "Assets/GameData/Characters/MannequinExplorationAnimations.asset";
        private static readonly HashSet<string> BodyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Body", "Enemy Body", "Guardia con scudo", "Guardia con asta", "Regolatore di Pressione", "Pulsatore delle Vene", "Regolatore elite" };
        private static readonly HashSet<string> DialogueObjects = new HashSet<string>(StringComparer.Ordinal)
        { "Shard Console", "Strada per Maimoni chiusa" };

        public static string[] ScenePaths() => AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/Art/") && !p.EndsWith("MainMenu.unity", StringComparison.Ordinal))
            .OrderBy(p => p).ToArray();

        [MenuItem("DIVINIUM/Art/Apply Mannequin To Missing Character Visuals")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before applying character placeholders.");
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(MannequinProfile)
                ?? throw new MissingReferenceException("Configure current sprite sets, including Mannequin, first.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            int characters = 0;
            try
            {
                foreach (string path in ScenePaths())
                {
                    string before = File.ReadAllText(path);
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    // Opening a scene can unload an asset not referenced by that scene yet.
                    profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(MannequinProfile);
                    var disabled = new HashSet<ulong>();
                    var parents = new HashSet<ulong>();
                    var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                    Physics.SyncTransforms();
                    int count = 0;
                    foreach (var actor in nodes.Select(n => n.GetComponent<WorldEncounterActor>()).Where(a => a != null))
                    {
                        if (HasCharacterVisual(actor.transform)) continue;
                        var parent = (Transform)new SerializedObject(actor).FindProperty("visualRoot").objectReferenceValue;
                        if (parent == null) continue;
                        var bodies = parent.GetComponentsInChildren<MeshRenderer>(true).Where(r => BodyNames.Contains(r.name)).ToArray();
                        if (bodies.Length == 0) continue; // Do not reinterpret unknown authored 3D content as a placeholder.
                        var positions = bodies.Select(r => new Vector3(r.transform.position.x, GroundHeight(actor.transform), r.transform.position.z)).ToArray();
                        foreach (var renderer in parent.GetComponentsInChildren<MeshRenderer>(true)) Hide(renderer, disabled);
                        for (int i = 0; i < bodies.Length; i++)
                        {
                            AddVisual(parent, actor.transform, bodies[i].name, positions[i], profile, parents);
                            count++;
                        }
                    }
                    foreach (var npc in nodes.Select(n => n.GetComponent<NpcDialogueInteractable>()).Where(n => n != null))
                    {
                        if (DialogueObjects.Contains(npc.name) || HasCharacterVisual(npc.transform)) continue;
                        var renderers = npc.GetComponentsInChildren<MeshRenderer>(true);
                        if (renderers.Length == 0) continue;
                        var position = new Vector3(npc.transform.position.x, GroundHeight(npc.transform), npc.transform.position.z);
                        foreach (var renderer in renderers) Hide(renderer, disabled);
                        AddVisual(npc.transform, npc.transform, npc.name, position, profile, parents);
                        count++;
                    }
                    if (count == 0) continue;
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save character visuals: " + path);
                    PreserveOtherDocuments(path, before, disabled, parents);
                    characters += count;
                    Debug.Log("MANNEQUIN SCENE: " + path + " - " + count + " characters, original colliders and behaviour preserved.");
                }
                int portraits = AssignMissingPortraits(profile);
                Debug.Log("MANNEQUIN PLACEHOLDERS READY: " + characters + " new world visuals; " + portraits + " missing UI portraits assigned. Existing dedicated art preserved.");
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static bool HasCharacterVisual(Transform actor) => actor.GetComponentsInChildren<PlayerSpritePresenter>(true)
            .Any(p => p.AnimationProfile != null);

        private static void Hide(MeshRenderer renderer, HashSet<ulong> disabled)
        {
            if (!renderer.enabled) return;
            disabled.Add(GlobalObjectId.GetGlobalObjectIdSlow(renderer).targetObjectId);
            renderer.enabled = false;
        }

        private static void AddVisual(Transform parent, Transform source, string name, Vector3 position,
            PlayerSpriteAnimationProfile profile, HashSet<ulong> parents)
        {
            parents.Add(GlobalObjectId.GetGlobalObjectIdSlow(parent).targetObjectId);
            var visual = JonahSpriteBuilder.CreateVisual(VisualPrefix + name, profile, source, Vector3.back, false);
            visual.transform.SetParent(parent, false);
            visual.transform.position = position;
            var scale = parent.lossyScale;
            if (Mathf.Abs(scale.x * scale.y * scale.z) < .0001f) throw new InvalidOperationException("Character carrier has zero scale: " + source.name);
            visual.transform.localScale = new Vector3(1f / Mathf.Abs(scale.x), 1f / Mathf.Abs(scale.y), 1f / Mathf.Abs(scale.z));
        }

        private static float GroundHeight(Transform actor)
        {
            var hits = Physics.RaycastAll(actor.position + Vector3.up * 2, Vector3.down, 8, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.transform.IsChildOf(actor) && h.normal.y > .5f && h.point.y <= actor.position.y + .05f)
                .OrderByDescending(h => h.point.y).ToArray();
            if (hits.Length != 0) return hits[0].point.y;
            var carrier = actor.GetComponent<Renderer>();
            return carrier != null ? carrier.bounds.min.y : actor.position.y;
        }

        private static int AssignMissingPortraits(PlayerSpriteAnimationProfile neutral)
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterDefinition t:EnemyDefinition", new[] { "Assets/GameData" }))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (!(asset is CharacterDefinition) && !(asset is EnemyDefinition)) continue;
                var data = new SerializedObject(asset);
                var portrait = data.FindProperty("portrait");
                if (portrait.objectReferenceValue != null) continue;
                var dedicated = asset is CharacterDefinition character
                    ? AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CurrentCharacterSpriteBuilder.ProfilePath(
                        char.ToUpperInvariant(character.CharacterId[0]) + character.CharacterId.Substring(1))) : null;
                portrait.objectReferenceValue = (dedicated != null ? dedicated : neutral).Sample(PlayerSpriteDirection.Front, false, false, 0);
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                changed++;
            }
            return changed;
        }

        private static void PreserveOtherDocuments(string path, string before, HashSet<ulong> disabled, HashSet<ulong> parents)
        {
            // Native Unity creates new records; retain every original record byte-for-byte except
            // the specific renderer enable flags and parent child lists changed by this operation.
            var documents = new Regex(@"^--- !u!(?<type>\d+) &(?<id>\d+)[^\n]*\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            var original = documents.Matches(before).Cast<Match>().ToDictionary(m => ulong.Parse(m.Groups["id"].Value));
            var childList = new Regex(@"^  m_Children:.*?\n(?=  [A-Za-z_]|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            string saved = documents.Replace(File.ReadAllText(path), m =>
            {
                ulong id = ulong.Parse(m.Groups["id"].Value);
                if (!original.TryGetValue(id, out var old)) return m.Value;
                if (disabled.Contains(id)) return Regex.Replace(old.Value, @"(?m)^  m_Enabled: 1$", "  m_Enabled: 0");
                if (parents.Contains(id))
                {
                    var children = childList.Match(m.Value);
                    if (!children.Success) throw new InvalidDataException("Cannot preserve child list for " + id);
                    return childList.Replace(old.Value, children.Value);
                }
                return old.Value;
            });
            File.WriteAllText(path, saved, new UTF8Encoding(false));
        }
    }
}
