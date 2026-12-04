using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Review = DiviniumShardana.Editor.MariErmiPublicBuildingsStudy;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MariErmiAbandonedStudy
    {
        public const string ScenePath = "Assets/Scenes/Studies/MariErmiAbandonedStudy.unity";
        private const string Art = MariErmiHouseStudy.Folder;
        private const string Prefabs = "Assets/Prefabs/Environment/Chapter01/MariErmi/Abandoned";
        private const string Key = "divinium.mari.ermi.abandoned.review";
        private static readonly Stack<IEnumerator> Routines = new Stack<IEnumerator>();
        private static double deadline;
        private static string Evidence => SessionState.GetString(Key + "directory", "");
        [Serializable] private sealed class Model { public string name, label; }
        [Serializable] private sealed class Manifest { public Model[] models; }
        [Serializable] private sealed class RenderResult { public string model; public int changedPixels; }
        [Serializable] private sealed class RenderReport { public RenderResult[] models; }
        private static Manifest Read() => JsonUtility.FromJson<Manifest>(File.ReadAllText(Art + "/AbandonedBuildings.json"));
        static MariErmiAbandonedStudy()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += (message, trace, type) => {
                if (!SessionState.GetBool(Key, false)) return;
                if (type == LogType.Exception && trace.Contains("UnityEditor.Search.SearchDatabase")) SessionState.SetBool(Key + "index", true);
                else if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) SessionState.SetString(Key + "error", message + "\n" + trace);
            };
        }
        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Abandoned Buildings")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        public static void BuildAndReview()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-mari-ermi-evidence");
                if (index < 0 || index + 1 >= args.Length) throw new InvalidOperationException("Missing evidence directory.");
                SessionState.SetString(Key + "directory", args[index + 1]); Directory.CreateDirectory(Evidence); Directory.CreateDirectory(Prefabs); AssetDatabase.Refresh();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var material = new Material(AssetDatabase.LoadAssetAtPath<Material>(Art + "/MariErmiHouse.mat"));
                material.SetColor("_BaseColor", new Color(.92f,.92f,.90f)); material.SetFloat("_Smoothness", .08f);
                var old = AssetDatabase.LoadAssetAtPath<Material>(Art + "/MariErmiAbandoned.mat");
                if (old == null) AssetDatabase.CreateAsset(material, Art + "/MariErmiAbandoned.mat");
                else { EditorUtility.CopySerialized(material,old); Object.DestroyImmediate(material); material=old; }
                var report = new List<Review.Geometry>(); var models = Read().models;
                for (int i=0;i<models.Length;i++)
                {
                    string objPath=Art+"/Exports/"+models[i].name+".obj";
                    var importer=(ModelImporter)AssetImporter.GetAtPath(objPath); importer.materialImportMode=ModelImporterMaterialImportMode.None;
                    importer.importNormals=ModelImporterNormals.Import; importer.isReadable=true; importer.SaveAndReimport();
                    var root=new GameObject(models[i].name);
                    var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(objPath));
                    visual.name=models[i].label; visual.transform.SetParent(root.transform,false); visual.transform.localScale=new Vector3(-1,1,1);
                    foreach(var r in visual.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();
                    report.Add(Review.Audit(root,models[i].name));
                    PrefabUtility.SaveAsPrefabAssetAndConnect(root,Prefabs+"/"+models[i].name+".prefab",InteractionMode.AutomatedAction);
                    root.transform.position=i<4?new Vector3(-15+i*10,0,0):new Vector3(-15+(i-4)*15,0,18);
                }
                File.WriteAllText(Path.Combine(Evidence,"UnityGeometry.json"),JsonUtility.ToJson(new Review.GeometryReport { models=report.ToArray() },true));
                var ground=GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name="Suolo neutro di confronto"; ground.transform.localScale=Vector3.one*40;
                ground.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"/StudyGround.mat");
                var sun=new GameObject("Luce neutra di confronto").AddComponent<Light>(); sun.type=LightType.Directional;
                sun.transform.rotation=Quaternion.Euler(42,-32,0); sun.intensity=1.25f; sun.shadows=LightShadows.Soft;
                RenderSettings.sun=sun; RenderSettings.fog=false; RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.68f,.75f,.79f); RenderSettings.ambientEquatorColor=new Color(.49f,.49f,.45f); RenderSettings.ambientGroundColor=new Color(.29f,.31f,.25f);
                var camera=new GameObject("Main Camera").AddComponent<Camera>(); camera.tag="MainCamera"; camera.nearClipPlane=.05f; camera.farClipPlane=500;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.48f,.55f,.59f); SetComparison(camera,9,25);
                AssetDatabase.SaveAssets(); if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Abandoned study save failed.");
                ShaderUtil.allowAsyncCompilation=false; SessionState.SetBool(Key,true); SessionState.EraseString(Key+"error"); EditorApplication.EnterPlaymode();
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        private static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){deadline=EditorApplication.timeSinceStartup+600;Routines.Clear();Routines.Push(Capture());EditorApplication.update+=Tick;}
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.update-=Tick;SessionState.SetBool(Key,false);string error=SessionState.GetString(Key+"error","");
            Debug.Log(error==""?"MARI ERMI ABANDONED REVIEW PASSED":"MARI ERMI ABANDONED REVIEW FAILED: "+error);EditorApplication.Exit(error==""?0:1);
        }
        private static void Tick()
        {
            try
            {
                if(SessionState.GetBool(Key+"index",false)){SessionState.SetBool(Key+"index",false);if(EditorApplication.isPaused)EditorApplication.isPaused=false;}
                string error=SessionState.GetString(Key+"error","");if(error!="")throw new InvalidOperationException(error);
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Abandoned study timed out.");
                if(Routines.Count>0){var r=Routines.Peek();if(!r.MoveNext())(Routines.Pop() as IDisposable)?.Dispose();else if(r.Current is IEnumerator nested)Routines.Push(nested);return;}
            }
            catch(Exception error){SessionState.SetString(Key+"error",error.ToString());Routines.Clear();}
            EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Frames(int count){for(int i=0;i<count;i++)yield return null;}
        private static void SetComparison(Camera camera,float row,float size)
        {
            camera.orthographic=true;camera.orthographicSize=size;camera.transform.position=new Vector3(4,18,row-34);camera.transform.LookAt(new Vector3(0,1.6f,row));
        }
        private static IEnumerator Capture()
        {
            yield return Frames(30);var records=Read().models;var models=records.Select(m=>GameObject.Find(m.name)).ToArray();var camera=Camera.main;
            for(int i=0;i<models.Length;i++)models[i].SetActive(i<4);SetComparison(camera,0,14);
            yield return Review.Shot("Case_Quattro_Stati",1920,1080,Evidence);
            for(int i=0;i<models.Length;i++)models[i].SetActive(i>=4);SetComparison(camera,18,16);
            yield return Review.Shot("Edifici_Pubblici_Abbandonati",1920,1080,Evidence);
            var pixels=new List<RenderResult>();
            for(int i=0;i<models.Length;i++)
            {
                for(int j=0;j<models.Length;j++)models[j].SetActive(i==j);
                Review.Frame(camera,Review.BoundsOf(models[i]),new Vector3(-1,.65f,-1.3f),1600,1000);
                yield return Review.Shot(records[i].name+"_Frontale",1600,1000,Evidence);
                models[i].SetActive(false);yield return Review.Shot(records[i].name+"_Controllo",1600,1000,Evidence);models[i].SetActive(true);
                pixels.Add(new RenderResult { model=records[i].name,changedPixels=Review.RequireRendered(records[i].name+"_Frontale",records[i].name+"_Controllo",Evidence) });
                Review.Frame(camera,Review.BoundsOf(models[i]),new Vector3(1,.65f,1.3f),1600,1000);yield return Review.Shot(records[i].name+"_Retro",1600,1000,Evidence);
                Review.Frame(camera,Review.BoundsOf(models[i]),new Vector3(-1,.65f,-1.3f),640,800);yield return Review.Shot(records[i].name+"_Compatto",640,800,Evidence);
            }
            File.WriteAllText(Path.Combine(Evidence,"RenderedModels.json"),JsonUtility.ToJson(new RenderReport { models=pixels.ToArray() },true));
            foreach(var model in models)model.SetActive(true);SetComparison(camera,9,25);
            Debug.Log("MARI ERMI ABANDONED GEOMETRY/PIXEL CHECKS PASSED: seven derived variants, two comparisons, desktop and portrait views.");
        }
    }
}
