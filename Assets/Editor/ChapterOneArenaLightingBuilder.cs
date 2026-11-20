using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneArenaLightingBuilder
    {
        public const string GroupName = "Night Lighting - editable";
        public const string MoonName = "Concordia moon through oculus";
        public const string BounceName = "Court reflected warmth";
        public const string ProfilePath = "Assets/World/Story/Chapter01/TimeOfDay_ArenaNight.asset";
        public const string LampPrefab = "Assets/Prefabs/Environment/Chapter01/Cells/CellsWallLamp.prefab";
        public const string InsetMaterialPath = ChapterOneArenaArtBuilder.ArtFolder + "/ArenaLampInset.mat";
        public const string EmissionMaskPath = ChapterOneArenaArtBuilder.ArtFolder + "/ArenaLampEmission.asset";

        [MenuItem("DIVINIUM/Art/Install Concordia Night Lighting")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes before installing Arena lighting.");
            var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
            if (Install(scene) && !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Arena night lighting.");
            AssetDatabase.SaveAssets();
        }

        public static void ApplyFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [Serializable] private sealed class Patch { public string path; public List<string> allowedOriginalIds = new List<string>(); }
        [Serializable] private sealed class Report { public List<Patch> files = new List<Patch>(); }

        // Explicit revision only: ordinary reimports must still preserve Inspector edits.
        public static void RefineFromCommandLine()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var root = scene.GetRootGameObjects().Single(g => g.name == ChapterOneArenaArtBuilder.RootName).transform;
                var group = root.Find(GroupName);
                if (group == null || group.childCount != 9) throw new InvalidOperationException("Expected the existing nine Arena fixtures.");
                var patch = new Patch { path = scene.path };
                void Touch(Object obj)
                {
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                    if (!PrefabUtility.IsPartOfPrefabInstance(obj)) return;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                    id = GlobalObjectId.GetGlobalObjectIdSlow(PrefabUtility.GetPrefabInstanceHandle(obj)).targetObjectId.ToString();
                    if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                }
                foreach (Transform fixture in group)
                {
                    var light = fixture.GetComponentInChildren<Light>();
                    ConfigureLamp(light, fixture.name.StartsWith("Court lamp", StringComparison.Ordinal));
                    Touch(light); Touch(light.transform); Touch(light.gameObject);
                    var additional = light.GetComponent<UniversalAdditionalLightData>();
                    if (additional != null) Touch(additional);
                }
                var bounce = CourtBounce(root);
                Touch(root); Touch(bounce); Touch(bounce.transform);
                var profile = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(ProfilePath);
                ConfigureNightProfile(profile); EditorUtility.SetDirty(profile);
                ApplyPreview(scene);
                Touch(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).Single(l => l.name == MoonName));
                patch.allowedOriginalIds.Add("2");
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Arena lighting save failed.");
                var report = new Report(); report.files.Add(patch);
                File.WriteAllText("ArenaLightPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("ARENA LIGHT REFINED: nine warm point flames, local Court bounce, two 128px shadow cubemaps, softer neutral moon; architecture, cast and cameras retained.");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static bool Install(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == ChapterOneArenaArtBuilder.RootName).transform;
            // Install once. Subsequent imports must retain the author's Inspector lighting edits.
            if (root.Find(GroupName) != null) return false;
            var nodes = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var environment = nodes.Select(n => n.GetComponent<WorldEnvironmentController>()).Single(c => c != null);
            var moon = nodes.Single(n => n.name == "Concordia open-sky key").GetComponent<Light>();
            var profile = CreateProfile();
            var inset = CreateInsetMaterial();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LampPrefab)
                ?? throw new MissingReferenceException("The existing Blockbench wall lamp is required.");
            foreach (var light in nodes.Select(n => n.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Directional))
            {
                light.enabled = light == moon;
                if (PrefabUtility.IsPartOfPrefabInstance(light)) PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            }
            moon.name = MoonName;
            moon.shadows = LightShadows.Soft;
            moon.shadowBias = .035f; moon.shadowNormalBias = .25f;
            var data = new SerializedObject(environment);
            data.FindProperty("sunLight").objectReferenceValue = moon;
            var profiles = data.FindProperty("timeOfDayProfiles");
            bool found = false;
            for (int i = 0; i < profiles.arraySize; i++)
                if (profiles.GetArrayElementAtIndex(i).objectReferenceValue is TimeOfDayProfile time && time.Phase == TimeOfDayPhase.Night)
                { profiles.GetArrayElementAtIndex(i).objectReferenceValue = profile; found = true; }
            if (!found)
            {
                int index = profiles.arraySize++;
                profiles.GetArrayElementAtIndex(index).objectReferenceValue = profile;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(environment);
            var group = new GameObject(GroupName).transform; group.SetParent(root, false);
            for (int angle = 45; angle < 360; angle += 45)
            {
                var rotation = Quaternion.Euler(0, angle, 0);
                var position = ChapterOneArenaArtBuilder.Center + rotation * new Vector3(1.25f, 6.1f, 28.17f);
                Lamp(group, prefab, inset, "Entrance lamp " + angle, position, rotation, false);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Lamp(group, prefab, inset, side < 0 ? "Court lamp left" : "Court lamp right",
                    new Vector3(side * 3.05f, 5.6f, 25.25f), Quaternion.Euler(0, side * 90, 0), true);
            }
            CourtBounce(root);
            ApplyPreview(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("ARENA NIGHT INSTALLED: one explicit moon, local Court/entrance lamps, scene-only night profile; existing geometry, cast and cameras retained.");
            return true;
        }

        private static TimeOfDayProfile CreateProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(ProfilePath);
            if (existing != null) return existing;
            var profile = Object.Instantiate(AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>("Assets/World/Prototype/TimeOfDay/TimeOfDay_Night.asset"));
            profile.name = "TimeOfDay_ArenaNight";
            ConfigureNightProfile(profile);
            AssetDatabase.CreateAsset(profile, ProfilePath);
            return profile;
        }

        private static void ConfigureNightProfile(TimeOfDayProfile profile)
        {
            var data = new SerializedObject(profile);
            data.FindProperty("profileId").stringValue = "concordia_night";
            data.FindProperty("sunEulerAngles").vector3Value = new Vector3(72, -25, 0);
            data.FindProperty("sunColor").colorValue = new Color(.80f, .85f, 1);
            data.FindProperty("sunIntensity").floatValue = .42f;
            data.FindProperty("shadowStrength").floatValue = .65f;
            data.FindProperty("ambientSkyColor").colorValue = new Color(.11f, .12f, .15f);
            data.FindProperty("ambientEquatorColor").colorValue = new Color(.07f, .075f, .085f);
            data.FindProperty("ambientGroundColor").colorValue = new Color(.04f, .04f, .045f);
            data.FindProperty("ambientIntensity").floatValue = 1;
            data.FindProperty("fogDensity").floatValue = .0025f;
            data.FindProperty("fogColor").colorValue = new Color(.028f, .04f, .075f);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material CreateInsetMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(InsetMaterialPath);
            if (existing != null) return existing;
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionMaskPath);
            if (mask == null)
            {
                // Existing CellsProps atlas: three columns/two rows, light inset in bottom-right UV band.
                mask = new Texture2D(3, 2, TextureFormat.RGBA32, false, true) { name = "Lamp inset emission mask", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                mask.SetPixels(new[] { Color.black, Color.black, Color.white, Color.black, Color.black, Color.black });
                mask.Apply(); AssetDatabase.CreateAsset(mask, EmissionMaskPath);
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(LampPrefab).GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var material = new Material(source) { name = "Concordia warm lamp inset" };
            material.SetTexture("_EmissionMap", mask);
            material.SetColor("_EmissionColor", new Color(1.2f, .65f, .24f));
            material.SetFloat("_Smoothness", .1f); material.EnableKeyword("_EMISSION");
            // URP validates _EMISSION from this flag; no realtime GI or lightmap bake is enabled here.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            AssetDatabase.CreateAsset(material, InsetMaterialPath);
            return material;
        }

        private static Light Lamp(Transform parent, GameObject prefab, Material inset, string name, Vector3 position, Quaternion rotation, bool court)
        {
            var fixture = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            fixture.name = name; fixture.transform.SetPositionAndRotation(position, rotation);
            foreach (var renderer in fixture.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = inset;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            var node = new GameObject(); node.transform.SetParent(fixture.transform, false);
            var light = node.AddComponent<Light>(); ConfigureLamp(light, court);
            return light;
        }

        private static void ConfigureLamp(Light light, bool court)
        {
            light.name = court ? "Court flame light" : "Entrance light";
            light.transform.localPosition = new Vector3(0, .49f, -.25f);
            light.transform.localRotation = Quaternion.identity;
            light.color = new Color(1, .70f, .40f); light.type = LightType.Point;
            light.intensity = court ? 1.2f : .8f; light.range = court ? 8.5f : 7.5f;
            light.shadows = court ? LightShadows.Soft : LightShadows.None;
            if (court)
            {
                light.shadowBias = .06f; light.shadowNormalBias = .12f;
                var settings = new SerializedObject(light);
                settings.FindProperty("m_Shadows.m_Resolution").intValue = 128;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var additional = light.GetUniversalAdditionalLightData();
                var data = new SerializedObject(additional);
                data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierCustom;
                data.ApplyModifiedPropertiesWithoutUndo();
                additional.softShadowQuality = SoftShadowQuality.Low;
            }
        }

        private static Light CourtBounce(Transform root)
        {
            var node = root.Find(BounceName);
            if (node == null) { node = new GameObject(BounceName).transform; node.SetParent(root, false); }
            var light = node.GetComponent<Light>();
            if (light == null) light = node.gameObject.AddComponent<Light>();
            // Local reflected warmth keeps faces readable without overdriving near-wall flames.
            node.position = new Vector3(0, 5.3f, 26.7f);
            light.type = LightType.Point; light.color = new Color(1, .78f, .54f);
            light.intensity = 1.25f; light.range = 4.5f; light.shadows = LightShadows.None;
            return light;
        }

        public static void ApplyPreview(Scene scene)
        {
            var profile = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(ProfilePath);
            var moon = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).Single(l => l.name == MoonName);
            moon.transform.rotation = Quaternion.Euler(profile.SunEulerAngles);
            moon.color = profile.SunColor; moon.intensity = profile.SunIntensity; moon.shadowStrength = profile.ShadowStrength;
            RenderSettings.sun = moon; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profile.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = profile.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = profile.AmbientGroundColor;
            RenderSettings.ambientIntensity = profile.AmbientIntensity;
            RenderSettings.fog = profile.FogEnabled; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.FogColor; RenderSettings.fogDensity = profile.FogDensity;
        }
    }
}
