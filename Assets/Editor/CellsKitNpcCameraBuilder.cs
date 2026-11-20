using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CellsKitNpcCameraBuilder
    {
        [Serializable] private sealed class Patch
        {
            public string path;
            public List<string> allowedOriginalIds = new List<string>();
            public List<string> actors = new List<string>();
        }
        [Serializable] private sealed class Report { public List<Patch> files = new List<Patch>(); }

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var report = new Report();
                foreach (string path in EditorBuildSettings.scenes.Where(s => s.enabled && !s.path.EndsWith("MainMenu.unity", StringComparison.Ordinal)).Select(s => s.path))
                {
                    var scene = EditorSceneManager.OpenScene(path);
                    var patch = new Patch { path = path };
                    void Touch(Object value)
                    {
                        var id = GlobalObjectId.GetGlobalObjectIdSlow(value).targetObjectId.ToString();
                        if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                        var go = value as GameObject ?? (value as Component)?.gameObject;
                        if (go != null && PrefabUtility.IsPartOfPrefabInstance(go))
                        {
                            PrefabUtility.RecordPrefabInstancePropertyModifications(value);
                            var handle = PrefabUtility.GetPrefabInstanceHandle(go);
                            id = GlobalObjectId.GetGlobalObjectIdSlow(handle).targetObjectId.ToString();
                            if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                        }
                    }
                    var catalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>("Assets/Resources/UI/GameIconCatalog.asset");
                    var kaelo = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/KaeloExplorationAnimations.asset");
                    var stagedVisuals = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldStoryPresentation>(true))
                        .Select(p => p.CompanionVisual).Where(v => v != null).ToArray();
                    var actors = new HashSet<Transform>();
                    foreach (var visual in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true)))
                    {
                        var actor = visual.MotionRoot;
                        if (actor == null || visual.Renderer == null || visual.AnimationProfile == null || actor.GetComponent<PlayerMotor>() != null ||
                            visual.AnimationProfile == kaelo || visual.GetComponentInParent<CombatStageActorView>(true) != null ||
                            stagedVisuals.Any(v => visual.transform.IsChildOf(v.transform)) ||
                            actor.GetComponentInParent<WorldEncounterActor>() != null || actor.name.StartsWith("Spectator", StringComparison.Ordinal) ||
                            !actors.Add(actor)) continue;
                        // Staged cutscene doubles are not NPCs in exploration.
                        if (actor.GetComponent<NpcDialogueInteractable>() == null && actor.GetComponent<CompanionFollower>() == null &&
                            actor.GetComponentInParent<Collider>(true) == null) continue;
                        var marker = actor.GetComponent<NpcMapMarker>();
                        Touch(actor.gameObject);
                        if (marker == null) marker = actor.gameObject.AddComponent<NpcMapMarker>(); else Touch(marker);
                        marker.Configure(catalog, visual.Renderer);
                        EditorUtility.SetDirty(marker);
                        patch.actors.Add(actor.name + " [" + AssetDatabase.GetAssetPath(visual.AnimationProfile) + "]");
                    }
                    if (path == ChapterOneCellsArtBuilder.ScenePath)
                    {
                        const string enclosureName = "CellsCameraEnclosure";
                        string prefabPath = ChapterOneCellsArtBuilder.Prefabs + "/" + enclosureName + ".prefab";
                        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                        {
                            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                                ChapterOneCellsArtBuilder.Folder + "/Exports/" + enclosureName + ".obj"));
                            var material = AssetDatabase.LoadAssetAtPath<Material>(ChapterOneCellsArtBuilder.Folder + "/CellsDarkStone.mat");
                            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = material;
                            PrefabUtility.SaveAsPrefabAsset(model, prefabPath); Object.DestroyImmediate(model);
                        }
                        var dressing = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                            .Single(t => t.name == ChapterOneCellsArtBuilder.DressingName);
                        if (dressing.Find(enclosureName) == null)
                        {
                            Touch(dressing);
                            var enclosure = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), dressing);
                            enclosure.name = enclosureName; enclosure.transform.localPosition = Vector3.zero;
                        }
                        var map = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MapSystemController>(true)).Single();
                        map.AreaDefinition.ConfigureIndoorCutaway(true); EditorUtility.SetDirty(map.AreaDefinition);
                        var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerMotor>(true)).Single();
                        var camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ZoneCameraController>(true)).Single();
                        var target = camera.Target;
                        Touch(target.gameObject); Touch(target); Touch(camera); Touch(camera.transform); Touch(camera.GetComponent<Camera>());
                        var framing = target.GetComponent<CellsCameraFraming>();
                        if (framing == null) framing = target.gameObject.AddComponent<CellsCameraFraming>(); else Touch(framing);
                        framing.Configure(player.transform);
                        var profile = AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/CellsCamera.asset");
                        profile.Configure(new Vector3(0, 1.5f, -3.4f), new Vector3(0, 1.2f, .45f), 86, 5, 7);
                        EditorUtility.SetDirty(profile);
                        // Keep the room framed without cutting through side walls or nearby sprites.
                        camera.GetComponent<Camera>().nearClipPlane = .05f;
                        var rearWall = dressing.GetComponentsInChildren<MeshRenderer>(true).Where(r =>
                            r.bounds.size.y > 3 && Mathf.Abs(r.bounds.center.x) < .01f && Mathf.Abs(r.bounds.center.z + 7) < .01f).ToArray();
                        if (rearWall.Length == 0) throw new MissingReferenceException("Cells rear wall cutaway is missing.");
                        framing.ConfigureWallCutaway(camera.GetComponent<Camera>(), rearWall);
                        camera.Configure(target, profile);
                        camera.SnapToActiveProfile();
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed: " + path);
                    report.files.Add(patch);
                }
                AssetDatabase.SaveAssets();
                File.WriteAllText("CellsKitNpcCameraPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("CELLS KIT/NPC/CAMERA BUILT: " + JsonUtility.ToJson(report));
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
