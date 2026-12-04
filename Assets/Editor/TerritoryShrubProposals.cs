using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class TerritoryScaleStudyBuilder
    {
        public const string ShrubScenePath = "Assets/Scenes/Studies/MariErmiShrubProposals.unity";
        public const string ShrubPrefabPath = "Assets/Prefabs/Environment/Chapter01/MariErmi/Proposals";
        public static readonly string[] ShrubNames = { "MariErmiCompactShrub", "MariErmiSpreadingShrub" };
        private static void BuildShrubProposalScene()
        {
            var main = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                Directory.CreateDirectory(ShrubPrefabPath); AssetDatabase.Refresh();
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CrossroadsStudyBuilder.Art + "/Textures/CoastalScrubPalette.png"));
                material.SetFloat("_Smoothness", .03f); material = Save(material, "ShrubProposal.mat");
                for (int i = 0; i < ShrubNames.Length; i++)
                {
                    string path = LifeArt + "/Exports/" + ShrubNames[i] + ".obj";
                    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                    importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importNormals = ModelImporterNormals.Import;
                    importer.isReadable = true; importer.SaveAndReimport();
                    var instance = new GameObject(ShrubNames[i]);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    visual.transform.SetParent(instance.transform, false); visual.transform.localScale = new Vector3(-1, 1, 1);
                    foreach (var renderer in visual.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    MariErmiPublicBuildingsStudy.Audit(instance, ShrubNames[i]);
                    PrefabUtility.SaveAsPrefabAsset(instance, ShrubPrefabPath + "/" + ShrubNames[i] + ".prefab");
                    instance.transform.position = new Vector3(i == 0 ? -2 : 2, -.07f, 0);
                }
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Piano neutro di confronto"; ground.transform.localScale = Vector3.one * 5;
                ground.GetComponent<Renderer>().sharedMaterial = Lit("Suolo proposte macchia", new Color(.43f,.48f,.38f));
                var reference = GameObject.CreatePrimitive(PrimitiveType.Capsule); reference.name = "Riferimento altezza 1.9m - non un personaggio";
                reference.transform.position = new Vector3(0,.95f,.65f); reference.transform.localScale = new Vector3(.45f,.95f,.45f);
                reference.GetComponent<Renderer>().sharedMaterial = Lit("Riferimento scala proposte", new Color(.55f,.57f,.58f));
                var sun = new GameObject("Luce neutra proposte").AddComponent<Light>(); sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(42,-32,0); sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientLight = new Color(.65f,.69f,.71f);
                var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.nearClipPlane = .05f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.62f,.69f,.73f);
                camera.transform.position = new Vector3(4,3.2f,-8); camera.transform.LookAt(new Vector3(0,.6f,0)); camera.fieldOfView = 48;
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ShrubScenePath)) throw new IOException("Proposal scene save failed.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(main); }
        }
        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Shrub Proposals")]
        public static void OpenShrubProposals()
        { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ShrubScenePath); }

        public static void RebuildShrubProposals()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); EditorSceneManager.OpenScene(ScenePath);
                BuildShrubProposalScene(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunShrubProposals()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.OpenScene(TerritoryScaleStudyBuilder.ShrubScenePath);
                SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static IEnumerator ReviewShrubProposals()
        {
            yield return Frames(20);
            var camera = Camera.main;
            yield return Shot("Proposte_Macchia_A_B", 1920, 1080);
            foreach (var name in TerritoryScaleStudyBuilder.ShrubNames)
            {
                var model = GameObject.Find(name); MariErmiPublicBuildingsStudy.Audit(model, name);
                MariErmiPublicBuildingsStudy.Frame(camera, MariErmiPublicBuildingsStudy.BoundsOf(model), new Vector3(.8f,.6f,-1), 1280,720);
                yield return Shot(name, 1280,720);
                try { model.SetActive(false); yield return Shot(name + "_Controllo", 1280,720,true); }
                finally { model.SetActive(true); }
                Require(ChangedCentrePixels(name, name + "_Controllo") > 500, "Invisible shrub proposal.");
            }
            Debug.Log("SHRUB PROPOSALS PASSED: two editable alternatives; not installed in the village.");
        }
    }
}
