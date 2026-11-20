using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneWorldAudioBuilder
    {
        public const string Common = "Assets/Audio/World/Common";
        public const string LoadingPrefab = "Assets/Resources/UI/LoadingScreen.prefab";
        public const string CombatPrefab = "Assets/Prefabs/UI/CombatView.prefab";
        public static readonly string[] Scenes = {
            "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity" };
        [Serializable] public sealed class FilePatch { public string path; public List<string> allowedOriginalIds = new List<string>(); }
        [Serializable] private sealed class Patches { public List<FilePatch> files = new List<FilePatch>(); }
        [Serializable] private sealed class Shadow { public string scene, name, type; public int resolution; }
        [Serializable] private sealed class Lighting { public List<Shadow> shadowLights = new List<Shadow>(); }
        private static FilePatch patch;
        private static AudioMixerGroup sfx;
        private static AudioClip[] steps;

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); AssetDatabase.Refresh();
                sfx = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer").FindMatchingGroups("SFX").Single();
                foreach (var file in Directory.GetFiles(Common).Where(p => p.EndsWith(".wav") || p.EndsWith(".ogg"))) Import(file);
                steps = new[] { "00", "02", "06", "09" }.Select(n => Clip(VeinsClosureBuilder.SfxPath + "/footstep" + n + ".ogg")).ToArray();
                var patches = new Patches(); var lighting = new Lighting();
                foreach (var scenePath in Scenes)
                {
                    patch = new FilePatch { path = scenePath }; patches.files.Add(patch);
                    var scene = EditorSceneManager.OpenScene(scenePath);
                    if (scene.GetRootGameObjects().Any(r => r.name == "Chapter One World Audio")) throw new InvalidOperationException("Preserve the existing audio setup; use explicit tuning.");
                    var root = new GameObject("Chapter One World Audio").transform;
                    var player = Object.FindFirstObjectByType<PlayerMotor>();
                    var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
                    Footsteps(player.gameObject, null, .18f);
                    foreach (var approach in Object.FindObjectsByType<StoryActorApproach>(FindObjectsSortMode.None))
                        if (approach.Actor != null) Footsteps(approach.Actor.gameObject, approach, .13f);
                    if (scenePath == Scenes[0])
                        Ambience(root, "Distant water under the Cells", player.transform, null, null, progress, "", .25f, .25f, .6f, false, "Water_Loop.wav");
                    if (scenePath == Scenes[1])
                    {
                        Ambience(root, "Concordia crowd", player.transform, null, null, progress, "", .35f, .35f, .28f, false, "Crowd_Loop.wav");
                        var director = Object.FindFirstObjectByType<ArenaOpeningDirector>();
                        var source = Output(root, "Ritual stone contact", .32f, true);
                        var data = new SerializedObject(director);
                        source.transform.position = ((GameObject)data.FindProperty("ritualStone").objectReferenceValue).transform.position;
                        source.gameObject.AddComponent<ArenaSceneAudio>().Configure(director, source, Sound("Stone.ogg"));
                    }
                    if (scenePath == Scenes[2])
                    {
                        var used = new HashSet<Renderer>();
                        foreach (var flow in Object.FindObjectsByType<WorldWaterFlowPresentation>(FindObjectsSortMode.None))
                        {
                            var data = new SerializedObject(flow); var values = data.FindProperty("surfaces");
                            var surfaces = Enumerable.Range(0, values.arraySize).Select(i => values.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r => r != null).ToArray();
                            foreach (var surface in surfaces) used.Add(surface);
                            if (surfaces.Length > 0) Ambience(root, flow.name + " - water SFX", player.transform, surfaces, flow, progress, GameProgressFlags.VeinsCleared, .2f, .55f, .55f, true, "Water_Loop.wav");
                        }
                        var otherWater = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                            .Where(r => !used.Contains(r) && r.sharedMaterials.Any(m => m != null && m.name == "ChannelWater") && r.GetComponentInParent<CombatWorldStage>() == null).Cast<Renderer>().ToArray();
                        var drainWater = otherWater.Single(r => r.name == "Acqua mobile dello Sfogo");
                        Ambience(root, "Sfogo - draining water SFX", player.transform, new[] { drainWater }, null, progress, GameProgressFlags.VeinsCleared, .2f, .2f, .55f, true, "Water_Loop.wav")
                            .ConfigureDrain(Object.FindFirstObjectByType<ExplorationStateSaveComponent>(), ChapterOneVeinsContentBuilder.DrainId);
                        var staticWater = otherWater.Where(r => r != drainWater).ToArray();
                        if (staticWater.Length > 0) Ambience(root, "Unregulated channels - water SFX", player.transform, staticWater, null, progress, GameProgressFlags.VeinsCleared, .2f, .2f, .55f, true, "Water_Loop.wav");
                        foreach (var chest in Object.FindObjectsByType<WorldChestPresentation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        {
                            Touch(chest); Touch(chest.transform);
                            chest.ConfigureAudio(Output(chest.transform, "Chest opening - SFX", .22f, true), Sound("Chest.ogg"));
                        }
                    }
                    foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.shadows != LightShadows.None))
                        lighting.shadowLights.Add(new Shadow { scene = scene.name, name = light.transform.parent?.name + "/" + light.name, type = light.type.ToString(), resolution = light.shadowCustomResolution });
                    EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scenePath);
                }
                Prefab(LoadingPrefab, root =>
                {
                    Touch(root); Touch(root.transform);
                    var source = Output(root.transform, "Cinematic transition - SFX", .28f, false);
                    root.AddComponent<CinematicTransitionAudio>().Configure(source, new[] {
                        new CinematicSoundRoute { fromScene = "Chapter01_Cells", toScene = "Chapter01_Arena", clip = Sound("CellsDeparture.wav") },
                        new CinematicSoundRoute { fromScene = "Chapter01_Arena", toScene = "Chapter01_Veins", clip = Sound("Knockout.ogg") } });
                }, patches);
                Prefab(CombatPrefab, root =>
                {
                    var presenter = root.GetComponentInChildren<CombatPresentationPlayer>(true); Touch(presenter);
                    var data = new SerializedObject(presenter);
                    var pairs = new Dictionary<string, string> { ["actionClip"] = "Action.ogg", ["damageClip"] = "Damage.ogg", ["criticalClip"] = "Critical.ogg", ["recoveryClip"] = "Recovery.wav", ["guardClip"] = "Guard.ogg", ["dodgeClip"] = "Action.ogg", ["knockoutClip"] = "Knockout.ogg" };
                    foreach (var pair in pairs) data.FindProperty(pair.Key).objectReferenceValue = Sound(pair.Value);
                    data.FindProperty("failedClip").objectReferenceValue = Clip("Assets/Audio/UI/error_001.wav");
                    var source = (AudioSource)data.FindProperty("audioSource").objectReferenceValue;
                    Touch(source); source.outputAudioMixerGroup = sfx; source.volume = .22f; source.playOnAwake = false; source.spatialBlend = 0; source.dopplerLevel = 0;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }, patches);
                AssetDatabase.SaveAssets(); File.WriteAllText("WorldAudioPatch.json", JsonUtility.ToJson(patches, true));
                File.WriteAllText("WorldAudioLightingBefore.json", JsonUtility.ToJson(lighting, true));
                Debug.Log("C1 WORLD AUDIO BUILT: scene-owned ambience, walkers and scripted approaches, chest/stone/covered transitions and eight combat effects; no story or reward changes.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        private static void Touch(Object value)
        {
            if (value == null) return;
            foreach (var item in new[] { value, PrefabUtility.GetCorrespondingObjectFromOriginalSource(value), PrefabUtility.GetPrefabInstanceHandle(value) })
            {
                if (item == null) continue;
                string id = GlobalObjectId.GetGlobalObjectIdSlow(item).targetObjectId.ToString();
                if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
            }
        }
        public static void TuneShadowsInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var patches = JsonUtility.FromJson<Patches>(File.ReadAllText("WorldAudioPatch.json"));
                var scene = EditorSceneManager.OpenScene(Scenes[2]); patch = patches.files.Single(p => p.path == Scenes[2]);
                var lamp = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(l => l.type == LightType.Point && l.shadows != LightShadows.None);
                Touch(lamp); Touch(lamp.gameObject);
                var data = lamp.GetComponent<UniversalAdditionalLightData>();
                if (data == null) data = lamp.gameObject.AddComponent<UniversalAdditionalLightData>(); else Touch(data);
                var serialized = new SerializedObject(data);
                serialized.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                // Same serialized Custom resolution path already used by CellsRenderingOptimizer.
                var lightSettings = new SerializedObject(lamp);
                lightSettings.FindProperty("m_Shadows.m_Resolution").intValue = 128;
                lightSettings.ApplyModifiedPropertiesWithoutUndo(); lamp.shadowCustomResolution = -1;
                EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Scenes[2]);
                AssetDatabase.SaveAssets(); File.WriteAllText("WorldAudioPatch.json", JsonUtility.ToJson(patches, true));
                Debug.Log("VEINS LOCAL SHADOW BUDGET: same point light/shadows, six 128px faces fit the lowest atlas; no runtime helper or pipeline asset change.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        public static void TuneLevelsInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var patches = JsonUtility.FromJson<Patches>(File.ReadAllText("WorldAudioPatch.json"));
                foreach (var scenePath in Scenes)
                {
                    patch = patches.files.Single(p => p.path == scenePath);
                    var scene = EditorSceneManager.OpenScene(scenePath);
                    foreach (var ambience in Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None))
                    {
                        var data = new SerializedObject(ambience);
                        bool veins = scenePath == Scenes[2];
                        data.FindProperty("quietVolume").floatValue = veins ? .2f : scenePath == Scenes[0] ? .25f : .35f;
                        data.FindProperty("flowingVolume").floatValue = veins && data.FindProperty("flow").objectReferenceValue != null ? .55f : data.FindProperty("quietVolume").floatValue;
                        data.ApplyModifiedPropertiesWithoutUndo();
                    }
                    EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scenePath);
                }
                AssetDatabase.SaveAssets(); File.WriteAllText("WorldAudioPatch.json", JsonUtility.ToJson(patches, true)); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        public static void ConfigureDrainInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var patches = JsonUtility.FromJson<Patches>(File.ReadAllText("WorldAudioPatch.json"));
                patch = patches.files.Single(p => p.path == Scenes[2]);
                sfx = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer").FindMatchingGroups("SFX").Single();
                var scene = EditorSceneManager.OpenScene(Scenes[2]);
                var root = scene.GetRootGameObjects().Single(r => r.name == "Chapter One World Audio").transform;
                if (root.Find("Sfogo - draining water SFX") != null) throw new InvalidOperationException("The drain sound is already configured.");
                var other = root.GetComponentsInChildren<WorldAmbienceAudio>().Single(a => a.name == "Unregulated channels - water SFX");
                var data = new SerializedObject(other); var list = data.FindProperty("waterSurfaces");
                var surfaces = Enumerable.Range(0, list.arraySize).Select(i => (Renderer)list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                var drain = surfaces.Single(r => r.name == "Acqua mobile dello Sfogo");
                var retained = surfaces.Where(r => r != drain).ToArray();
                list.arraySize = retained.Length;
                for (int i = 0; i < retained.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = retained[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                Ambience(root, "Sfogo - draining water SFX", Object.FindFirstObjectByType<PlayerMotor>().transform, new[] { drain }, null,
                    Object.FindFirstObjectByType<GameProgressSaveComponent>(), GameProgressFlags.VeinsCleared, .2f, .2f, .55f, true, "Water_Loop.wav")
                    .ConfigureDrain(Object.FindFirstObjectByType<ExplorationStateSaveComponent>(), ChapterOneVeinsContentBuilder.DrainId);
                EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new IOException(Scenes[2]);
                File.WriteAllText("WorldAudioPatch.json", JsonUtility.ToJson(patches, true));
                Debug.Log("C1 DRAIN AUDIO CONFIGURED: only the Sfogo loop follows its existing saved drain interaction; other water is unchanged.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static void Prefab(string path, Action<GameObject> change, Patches patches)
        {
            patch = new FilePatch { path = path }; patches.files.Add(patch);
            var root = PrefabUtility.LoadPrefabContents(path);
            try { change(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static void Footsteps(GameObject actor, StoryActorApproach approach, float volume)
        {
            var existing = actor.GetComponent<WorldFootstepAudio>();
            if (existing != null) return;
            Touch(actor); Touch(actor.transform);
            var sound = actor.AddComponent<WorldFootstepAudio>();
            sound.Configure(Output(actor.transform, "Footsteps - SFX", volume, true), steps); sound.ConfigureApproach(approach);
        }
        private static WorldAmbienceAudio Ambience(Transform root, string name, Transform target, Renderer[] surfaces,
            WorldWaterFlowPresentation flow, GameProgressSaveComponent progress, string endFlag,
            float quiet, float flowing, float duck, bool spatial, string clip)
        {
            foreach (var surface in surfaces ?? Array.Empty<Renderer>()) Touch(surface);
            var source = Output(root, name, 0, spatial); source.maxDistance = 14;
            var sound = source.gameObject.AddComponent<WorldAmbienceAudio>();
            sound.Configure(source, Sound(clip), target, surfaces, flow, progress, endFlag, quiet, flowing, duck);
            return sound;
        }
        private static AudioSource Output(Transform parent, string name, float volume, bool spatial)
        {
            var child = new GameObject(name).transform; child.SetParent(parent, false);
            var source = child.gameObject.AddComponent<AudioSource>(); source.outputAudioMixerGroup = sfx;
            source.volume = volume; source.playOnAwake = false; source.loop = false; source.spatialBlend = spatial ? 1 : 0;
            source.dopplerLevel = 0; source.minDistance = 1.5f; source.maxDistance = 16; source.rolloffMode = AudioRolloffMode.Linear; return source;
        }
        private static AudioClip Sound(string name) => Clip(Common + "/" + name);
        private static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new IOException("Missing approved sound: " + path);
        private static void Import(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path); importer.forceToMono = !path.Contains("_Loop"); importer.loadInBackground = false;
            var data = new SerializedObject(importer); var normalize = data.FindProperty("m_Normalize") ?? data.FindProperty("normalize");
            if (normalize == null) throw new InvalidOperationException("Inspect normalization for " + path);
            normalize.boolValue = false; data.ApplyModifiedPropertiesWithoutUndo();
            var settings = importer.defaultSampleSettings; settings.preloadAudioData = true; settings.loadType = AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.PCM;
            importer.defaultSampleSettings = settings; importer.SaveAndReimport();
        }
    }
}
