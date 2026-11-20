using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CellsLightSeatBuilder
    {
        public const string NightPath = "Assets/GameData/Story/Chapter01/CellsTorchNight.asset";
        [Serializable] private sealed class Patch { public string path; public List<string> allowedOriginalIds = new List<string>(); }
        [Serializable] private sealed class Report { public List<Patch> files = new List<Patch>(); }
        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.OpenScene(ChapterOneCellsArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var patch = new Patch { path = scene.path };
                void Touch(Object obj)
                {
                    string id = GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                    if (PrefabUtility.IsPartOfPrefabInstance(obj))
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                        var handle = PrefabUtility.GetPrefabInstanceHandle(obj);
                        id = GlobalObjectId.GetGlobalObjectIdSlow(handle).targetObjectId.ToString();
                        if (id != "0" && !patch.allowedOriginalIds.Contains(id)) patch.allowedOriginalIds.Add(id);
                    }
                }
                foreach (var light in nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null))
                {
                    Touch(light);
                    if (light.name == "Fixture Light")
                    {
                        bool cell = light.transform.parent.position.z < 0;
                        light.type = LightType.Point;
                        light.color = new Color(1, .70f, .40f); light.intensity = cell ? 3 : 1.5f; light.range = cell ? 5 : 4.2f;
                        light.shadows = cell ? LightShadows.Soft : LightShadows.None;
                        light.transform.localPosition = new Vector3(0, .49f, -.17f); light.transform.localRotation = Quaternion.identity; Touch(light.transform);
                        light.shadowBias = .06f; light.shadowNormalBias = .12f;
                        CellsRenderingOptimizer.ConfigureFixture(light);
                        Touch(light.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>());
                    }
                    else if (light.type == LightType.Directional) { light.intensity = 0; light.shadows = LightShadows.None; }
                    else if (light.name == "Cell Indirect Fill") { light.color = new Color(1, .73f, .47f); light.intensity = 1.8f; }
                }
                var opening = nodes.Select(t => t.GetComponent<CellsOpeningDirector>()).Single(d => d != null); Touch(opening);
                var openingData = new SerializedObject(opening);
                var offset = openingData.FindProperty("seatedVisualOffset").vector3Value; offset.y = .1875f;
                openingData.FindProperty("seatedVisualOffset").vector3Value = offset; openingData.ApplyModifiedPropertiesWithoutUndo();
                var environment = nodes.Select(t => t.GetComponent<WorldEnvironmentController>()).Single(c => c != null); Touch(environment);
                var envData = new SerializedObject(environment); var profiles = envData.FindProperty("timeOfDayProfiles");
                for (int i = 0; i < profiles.arraySize; i++)
                {
                    var old = profiles.GetArrayElementAtIndex(i).objectReferenceValue as TimeOfDayProfile;
                    if (old == null || old.Phase != TimeOfDayPhase.Night) continue;
                    var profile = AssetDatabase.LoadAssetAtPath<TimeOfDayProfile>(NightPath);
                    if (profile == null) { profile = Object.Instantiate(old); AssetDatabase.CreateAsset(profile, NightPath); }
                    var data = new SerializedObject(profile);
                    data.FindProperty("profileId").stringValue = "cells_torch_night";
                    data.FindProperty("sunIntensity").floatValue = 0;
                    data.FindProperty("ambientSkyColor").colorValue = new Color(.14f, .105f, .075f);
                    data.FindProperty("ambientEquatorColor").colorValue = new Color(.10f, .075f, .055f);
                    data.FindProperty("ambientGroundColor").colorValue = new Color(.055f, .04f, .03f);
                    data.FindProperty("ambientIntensity").floatValue = 1;
                    data.FindProperty("fogEnabled").boolValue = false; data.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(profile); profiles.GetArrayElementAtIndex(i).objectReferenceValue = profile;
                    RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = profile.AmbientSkyColor;
                    RenderSettings.ambientEquatorColor = profile.AmbientEquatorColor; RenderSettings.ambientGroundColor = profile.AmbientGroundColor;
                }
                envData.ApplyModifiedPropertiesWithoutUndo();
                // RenderSettings is the scene record with native class ID 104.
                patch.allowedOriginalIds.Add("2");
                AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cells light/seat save failed.");
                var report = new Report(); report.files.Add(patch);
                File.WriteAllText("CellsLightSeatPatch.json", JsonUtility.ToJson(report, true));
                Debug.Log("CELLS LIGHT/SEAT BUILT: warm point flames, one 128px cubemap shadow, scene-owned night ambient, six-pixel seated lift.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
