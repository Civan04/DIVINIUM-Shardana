using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class MariErmiFoliageShrubStudy
    {
        public const string Name = "MariErmiFoliageShrub";
        public const string Art = "Assets/Art/Environment/Chapter01/MariErmi";
        public const string ModelPath = Art + "/Exports/" + Name + ".obj";
        public const string PrefabPath = "Assets/Prefabs/Environment/Chapter01/MariErmi/Proposals/" + Name + ".prefab";
        public const string ScenePath = "Assets/Scenes/Studies/MariErmiFoliageShrubStudy.unity";
        public const string TreePath = "Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx";
        public const string MaterialFolder = "Assets/Art/Environment/TerritoryStudy/Unity/";
        public static string MeshPath(string part) => "Assets/Prefabs/Environment/Chapter01/MariErmi/Proposals/" + Name + "_" + part + ".asset";
        public static Material Leaves => AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "DressingLeaves.mat");
        public static Material Bark => AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "DressingTrunk.mat");

        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Foliage Shrub Prototype")]
        public static void Open()
        { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.isReadable = true; importer.SaveAndReimport();
                var shrub = new GameObject(Name);
                var imported = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<MeshFilter>().Single().sharedMesh;
                if (imported.subMeshCount != 2) throw new InvalidDataException("Expected wood and foliage as two native material submeshes.");
                var visual = new GameObject("Native foliage model");
                visual.transform.SetParent(shrub.transform, false); visual.transform.localScale = new Vector3(-1,1,1);
                foreach (int index in new[] { 0,1 })
                {
                    bool wood = index == 0; string part = wood ? "BasalBranches" : "LeafCanopy";
                    var item = new GameObject(part,typeof(MeshFilter),typeof(MeshRenderer)); item.transform.SetParent(visual.transform,false);
                    item.GetComponent<MeshFilter>().sharedMesh = ExtractPart(imported,index,part);
                    var renderer = item.GetComponent<MeshRenderer>(); renderer.sharedMaterial = wood ? Bark : Leaves;
                    renderer.shadowCastingMode = wood ? ShadowCastingMode.On : ShadowCastingMode.TwoSided;
                    if (wood) MariErmiPublicBuildingsStudy.Audit(renderer.gameObject, "Closed basal branches");
                }
                shrub.AddComponent<CoastalVegetationMotion>().Configure(null, Array.Empty<Renderer>(),
                    visual.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial == Leaves).ToArray());
                PrefabUtility.SaveAsPrefabAsset(shrub, PrefabPath);

                var tree = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TreePath));
                tree.name = "Albero di riferimento - 10 metri";
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(tree); float scale = 10 / bounds.size.y;
                tree.transform.localScale = Vector3.one * scale;
                tree.transform.position = new Vector3(4.5f,-bounds.min.y * scale,2);
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = Enumerable.Repeat(renderer.name.IndexOf("trunk",StringComparison.OrdinalIgnoreCase) >= 0 ? Bark : Leaves, renderer.sharedMaterials.Length).ToArray();
                tree.AddComponent<CoastalVegetationMotion>().Configure(null, Array.Empty<Renderer>(),
                    tree.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterial == Leaves).ToArray());

                var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/Player.prefab"));
                actor.name = "Kaelo - riferimento di scala, nessun comando";
                foreach (var behaviour in actor.GetComponents<MonoBehaviour>().Reverse()) Object.DestroyImmediate(behaviour);
                foreach (var collider in actor.GetComponents<Collider>()) Object.DestroyImmediate(collider);
                actor.transform.position = new Vector3(-1.85f,0,-.1f);
                var presenter = actor.GetComponentInChildren<PlayerSpritePresenter>();
                var sprite = presenter.Renderer;
                presenter.ConfigureSceneActor(presenter.AnimationProfile,actor.transform,sprite,sprite.transform,Vector3.back);

                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Suolo neutro di confronto";
                ground.transform.localScale = Vector3.one * 6;
                ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "/StudyGround.mat");
                var sun = new GameObject("Luce neutra di confronto").AddComponent<Light>(); sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(42,-32,0); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.68f,.75f,.79f);
                RenderSettings.ambientEquatorColor = new Color(.49f,.49f,.45f); RenderSettings.ambientGroundColor = new Color(.29f,.31f,.25f);
                var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
                camera.nearClipPlane = .05f; camera.farClipPlane = 100;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.48f,.55f,.59f);
                CloseView(camera);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new IOException("Foliage shrub study save failed.");
                Debug.Log("FOLIAGE SHRUB BUILT: new low branching anatomy, existing tree materials, two mesh parts; study only.");
                EditorApplication.Exit(0);
            }
            catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static Mesh ExtractPart(Mesh source,int submesh,string name)
        {
            var indices = source.GetTriangles(submesh); var used = indices.Distinct().ToArray();
            var vertices = source.vertices; var normals = source.normals; var uv = source.uv;
            var map = used.Select((original,index)=>(original,index)).ToDictionary(p=>p.original,p=>p.index);
            var mesh = new Mesh { name = name, vertices = used.Select(i=>vertices[i]).ToArray(),
                normals = used.Select(i=>normals[i]).ToArray(), uv = used.Select(i=>uv[i]).ToArray(),
                triangles = indices.Select(i=>map[i]).ToArray() };
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            string path = MeshPath(name); var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing == null) AssetDatabase.CreateAsset(mesh,path);
            else { EditorUtility.CopySerialized(mesh,existing); Object.DestroyImmediate(mesh); mesh = existing; }
            return mesh;
        }

        internal static void CloseView(Camera camera)
        {
            camera.fieldOfView = 48; camera.transform.position = new Vector3(2.8f,2.1f,-5.7f);
            camera.transform.LookAt(new Vector3(-.6f,.85f,0));
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunFoliageShrub()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.OpenScene(MariErmiFoliageShrubStudy.ScenePath);
                SessionState.SetBool(Key,true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static IEnumerator ReviewFoliageShrub()
        {
            yield return Frames(20);
            var camera = Camera.main; var shrub = GameObject.Find(MariErmiFoliageShrubStudy.Name);
            Require(shrub != null && Object.FindFirstObjectByType<PlayerMotor>() == null, "Missing static shrub study.");
            var leaves = shrub.GetComponentsInChildren<MeshRenderer>().Single(r => r.sharedMaterial == MariErmiFoliageShrubStudy.Leaves);
            var wood = shrub.GetComponentsInChildren<MeshRenderer>().Single(r => r.sharedMaterial == MariErmiFoliageShrubStudy.Bark);
            MariErmiPublicBuildingsStudy.Audit(wood.gameObject, "Basal branches");
            MariErmiFoliageShrubStudy.CloseView(camera);
            yield return Shot("Cespuglio_Fogliame_Con_Kaelo",1920,1080);
            yield return Shot("Cespuglio_Fogliame_Con_Kaelo_640",640,360);
            yield return Shot("Cespuglio_Fogliame_Con_Kaelo_3440",3440,1440);
            float timeScale = Time.timeScale; Time.timeScale = 0;
            try
            {
                yield return Shot("Cespuglio_Fogliame_Render",1920,1080);
                leaves.enabled = false; yield return Shot("Cespuglio_Solo_Rami",1920,1080);
            }
            finally { leaves.enabled = true; Time.timeScale = timeScale; }
            Require(ChangedCentrePixels("Cespuglio_Fogliame_Render","Cespuglio_Solo_Rami") > 10000,"Foliage cards not rendered.");
            var bounds = MariErmiPublicBuildingsStudy.BoundsOf(shrub);
            foreach(var angle in new[] { ("Laterale",new Vector3(1,.4f,.1f)), ("Retro",new Vector3(-.6f,.5f,1)) })
            {
                MariErmiPublicBuildingsStudy.Frame(camera,bounds,angle.Item2,1600,1000);
                yield return Shot("Cespuglio_" + angle.Item1,1600,1000);
            }
            camera.fieldOfView = 48; camera.transform.position = new Vector3(7,5.5f,-17);
            camera.transform.LookAt(new Vector3(1.3f,4.2f,1));
            yield return Shot("Cespuglio_Confronto_Albero_10m",1920,1080);
            MariErmiFoliageShrubStudy.CloseView(camera);
            File.WriteAllText(Path.Combine(Evidence,"FoliagePlayMode.json"),"{\"leafCardsRendered\":true,\"woodClosed\":true,\"existingTreeMaterials\":true,\"viewportWidths\":[640,1920,3440],\"placedInVillage\":false}");
            Debug.Log("FOLIAGE SHRUB PLAY CHECKS PASSED: leaf material rendered, closed basal branches, front/side/back and scale references; not planted in the village.");
        }
    }
}
