using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class MariErmiVillagePropsStudy
    {
        public const string Art = "Assets/Art/Environment/Chapter01/MariErmi";
        public const string Prefabs = "Assets/Prefabs/Environment/Chapter01/MariErmi/Proposals";
        public const string ScenePath = "Assets/Scenes/Studies/MariErmiVillagePropsStudy.unity";
        public const string GlassPath = Art + "/MariErmiLanternGlass.mat";
        public static readonly string[] Names = { "MariErmiPalisadeIntact", "MariErmiOilLanternPostIntact" };
        public static Material Structure => AssetDatabase.LoadAssetAtPath<Material>(Art + "/MariErmiAbandoned.mat");
        public static Material Glass => AssetDatabase.LoadAssetAtPath<Material>(GlassPath);

        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Palisade and Lantern")]
        public static void Open()
        { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var glass = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                glass.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Textures/MariErmiHousePalette.png"));
                glass.SetColor("_BaseColor",new Color(.83f,.93f,.95f,.24f));
                glass.SetFloat("_Surface",1); glass.SetFloat("_Blend",0); glass.SetFloat("_Smoothness",.32f);
                glass.SetColor("_EmissionColor",Color.black); glass.SetFloat("_AlphaClip",0);
                BaseShaderGUI.SetMaterialKeywords(glass); BaseShaderGUI.SetupMaterialBlendMode(glass);
                glass.SetShaderPassEnabled("ShadowCaster",false);
                var oldGlass = Glass;
                if(oldGlass == null) AssetDatabase.CreateAsset(glass,GlassPath);
                else { EditorUtility.CopySerialized(glass,oldGlass); Object.DestroyImmediate(glass); glass=oldGlass; }
                for(int i=0;i<Names.Length;i++)
                {
                    string path = Art + "/Exports/" + Names[i] + ".obj";
                    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                    var root = new GameObject(Names[i]);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    visual.transform.SetParent(root.transform,false); visual.transform.localScale = new Vector3(-1,1,1);
                    var renderer = visual.GetComponentsInChildren<MeshRenderer>().Single();
                    if(renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount != (i==0?1:2))
                        throw new InvalidDataException("Unexpected native material groups: " + Names[i]);
                    renderer.sharedMaterials = i==0?new[] { Structure }:new[] { Structure,glass };
                    MariErmiPublicBuildingsStudy.Audit(root,Names[i]);
                    if(i==1)
                    {
                        var socket = new GameObject("LightSocket - dormant, no source attached").transform;
                        socket.SetParent(root.transform,false); socket.localPosition = new Vector3(.63f,2.24f,0);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,Prefabs + "/" + Names[i] + ".prefab");
                    root.transform.position = new Vector3(i==0?-2.2f:2,0,0);
                }
                var house = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/Exports/MariErmiHouse.obj"));
                house.name = "Casa integra approvata - riferimento";
                house.transform.localScale = new Vector3(-1,1,1); house.transform.position = new Vector3(0,0,6.8f);
                foreach(var renderer in house.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(AssetDatabase.LoadAssetAtPath<Material>(Art + "/MariErmiHouse.mat"),renderer.sharedMaterials.Length).ToArray();
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Player.prefab"));
                actor.name = "Kaelo - riferimento di scala";
                foreach(var behaviour in actor.GetComponents<MonoBehaviour>().Reverse()) Object.DestroyImmediate(behaviour);
                foreach(var collider in actor.GetComponents<Collider>()) Object.DestroyImmediate(collider);
                actor.transform.position = new Vector3(.1f,0,-.8f);
                var presenter = actor.GetComponentInChildren<PlayerSpritePresenter>();
                presenter.ConfigureSceneActor(presenter.AnimationProfile,actor.transform,presenter.Renderer,presenter.Renderer.transform,Vector3.back);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Suolo neutro";
                ground.transform.localScale = Vector3.one*6;
                ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "/StudyGround.mat");
                var sun = new GameObject("Luce neutra di confronto").AddComponent<Light>(); sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(42,-32,0); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.68f,.75f,.79f); RenderSettings.ambientEquatorColor = new Color(.49f,.49f,.45f);
                RenderSettings.ambientGroundColor = new Color(.29f,.31f,.25f);
                var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
                camera.nearClipPlane = .05f; camera.farClipPlane = 150; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.48f,.55f,.59f); Overview(camera);
                AssetDatabase.SaveAssets();
                if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Village prop study save failed.");
                Debug.Log("VILLAGE PROPS BUILT: intact palisade and unlit oil lantern; palette and house preserved; study only.");
                EditorApplication.Exit(0);
            }
            catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        internal static void Overview(Camera camera)
        {
            camera.fieldOfView = 50; camera.transform.position = new Vector3(9,6.5f,-11);
            camera.transform.LookAt(new Vector3(0,2.1f,2.4f));
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunVillageProps()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.OpenScene(MariErmiVillagePropsStudy.ScenePath);
                SessionState.SetBool(Key,true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static IEnumerator ReviewVillageProps()
        {
            yield return Frames(20);
            var camera = Camera.main; var models = MariErmiVillagePropsStudy.Names.Select(GameObject.Find).ToArray();
            var house = GameObject.Find("Casa integra approvata - riferimento"); var actor = GameObject.Find("Kaelo - riferimento di scala");
            Require(Object.FindFirstObjectByType<PlayerMotor>() == null,"Reference actor must not accept gameplay input.");
            Require(models.All(g=>g.GetComponentsInChildren<Light>(true).Length==0),"Lantern must remain unlit.");
            MariErmiVillagePropsStudy.Overview(camera);
            foreach(var size in new[] { (1920,1080),(640,360),(3440,1440) })
                yield return Shot("Palizzata_Lampione_Casa_" + size.Item1,size.Item1,size.Item2);
            house.SetActive(false);
            for(int i=0;i<models.Length;i++)
            {
                for(int j=0;j<models.Length;j++) models[j].SetActive(i==j);
                actor.SetActive(true); actor.transform.position = models[i].transform.position + new Vector3(i==0?2.45f:-.95f,0,-.15f);
                yield return Frames(5);
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(models[i]); bounds.Encapsulate(MariErmiPublicBuildingsStudy.BoundsOf(actor));
                MariErmiPublicBuildingsStudy.Frame(camera,bounds,new Vector3(.55f,.4f,-1.3f),1920,1080);
                camera.transform.position = bounds.center+(camera.transform.position-bounds.center)*1.10f;
                yield return Shot(MariErmiVillagePropsStudy.Names[i] + "_Con_Kaelo",1920,1080);
                models[i].SetActive(false); yield return Shot(MariErmiVillagePropsStudy.Names[i] + "_Controllo",1920,1080,true);
                models[i].SetActive(true);
                Require(ChangedCentrePixels(MariErmiVillagePropsStudy.Names[i] + "_Con_Kaelo",MariErmiVillagePropsStudy.Names[i] + "_Controllo")>2000,"Model not rendered.");
                actor.SetActive(false);
                MariErmiPublicBuildingsStudy.Frame(camera,MariErmiPublicBuildingsStudy.BoundsOf(models[i]),new Vector3(.8f,.45f,1.3f),1600,1000);
                yield return Shot(MariErmiVillagePropsStudy.Names[i] + "_Retro",1600,1000);
                if(i==1)
                {
                    var lantern = new Bounds(models[i].transform.position+new Vector3(.63f,2.32f,0),new Vector3(.65f,.85f,.65f));
                    MariErmiPublicBuildingsStudy.Frame(camera,lantern,new Vector3(.8f,.25f,-1.4f),1600,1000);
                    yield return Shot("Lanterna_Olio_Spenta_Dettaglio",1600,1000);
                }
            }
            foreach(var model in models) model.SetActive(true);
            house.SetActive(true); actor.SetActive(true); actor.transform.position = new Vector3(.1f,0,-.8f);
            MariErmiVillagePropsStudy.Overview(camera);
            File.WriteAllText(Path.Combine(Evidence,"PropsPlayMode.json"),"{\"modelsRendered\":2,\"lanternUnlit\":true,\"viewportWidths\":[640,1920,3440],\"placedInVillage\":false}");
            Debug.Log("VILLAGE PROPS PLAY CHECKS PASSED: both models rendered, intact parts closed, lantern unlit, three viewport widths; village unchanged.");
        }
    }
}
