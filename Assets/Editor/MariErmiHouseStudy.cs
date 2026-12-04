using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MariErmiHouseStudy
    {
        public const string Folder = "Assets/Art/Environment/Chapter01/MariErmi";
        public const string ScenePath = "Assets/Scenes/Studies/MariErmiHouseStudy.unity";
        private const string Key = "divinium.mari.ermi.house.review";
        private static readonly Stack<IEnumerator> Routines = new Stack<IEnumerator>();
        private static double deadline;
        private static string Evidence => SessionState.GetString(Key + "directory", "");
        static MariErmiHouseStudy()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += (message, trace, type) => {
                if (!SessionState.GetBool(Key, false)) return;
                if (type == LogType.Exception && trace.Contains("UnityEditor.Search.SearchDatabase"))
                    SessionState.SetBool(Key + "index", true);
                else if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                    SessionState.SetString(Key + "error", message + "\n" + trace);
            };
        }
        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Intact House")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        public static void BuildAndReview()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-mari-ermi-evidence");
                if (index < 0 || index + 1 >= args.Length) throw new InvalidOperationException("Missing durable evidence directory.");
                SessionState.SetString(Key + "directory", args[index + 1]); Directory.CreateDirectory(Evidence);
                AssetDatabase.Refresh();
                var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/Exports/MariErmiHouse.obj");
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/MariErmiHousePalette.png"));
                material.SetFloat("_Smoothness", .15f);
                string matPath = Folder + "/MariErmiHouse.mat";
                var old = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (old == null) AssetDatabase.CreateAsset(material, matPath);
                else { EditorUtility.CopySerialized(material, old); Object.DestroyImmediate(material); material = old; }
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Exports/MariErmiHouse.obj"));
                model.name = "Mari Ermi - casa madre integra, da approvare"; model.transform.localScale = new Vector3(-1, 1, 1);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>()) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                Audit(model);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Suolo neutro della prova";
                ground.transform.localScale = Vector3.one * 12;
                var groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                groundMaterial.SetColor("_BaseColor", new Color(.31f, .35f, .30f));
                string groundPath = Folder + "/StudyGround.mat";
                var oldGround = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
                if (oldGround == null) AssetDatabase.CreateAsset(groundMaterial, groundPath);
                else { EditorUtility.CopySerialized(groundMaterial, oldGround); Object.DestroyImmediate(groundMaterial); groundMaterial = oldGround; }
                ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
                var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
                camera.nearClipPlane = .05f; camera.farClipPlane = 200; camera.fieldOfView = 48;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.48f,.55f,.59f);
                SetCamera(camera, new Vector3(-10, 6, -13), new Vector3(0, 2, 0));
                var sun = new GameObject("Luce neutra di studio").AddComponent<Light>(); sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(42, -32, 0); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.68f,.75f,.79f); RenderSettings.ambientEquatorColor = new Color(.49f,.49f,.45f);
                RenderSettings.ambientGroundColor = new Color(.29f,.31f,.25f);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("House study save failed.");
                ShaderUtil.allowAsyncCompilation = false;
                SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static void Audit(GameObject model)
        {
            int meshes = 0, triangles = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                meshes++; var mesh = filter.sharedMesh; var vertices = mesh.vertices; var indices = mesh.triangles;
                if (indices.Length == 0) throw new InvalidDataException("Empty house component.");
                var edges = new Dictionary<(Vector3,Vector3),int>(); double volume = 0;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    triangles++; var a = vertices[indices[i]]; var b = vertices[indices[i+1]]; var c = vertices[indices[i+2]];
                    if (Vector3.Cross(b-a,c-a).sqrMagnitude < 1e-12f) throw new InvalidDataException("Degenerate house face: " + mesh.name);
                    volume += Vector3.Dot(a,Vector3.Cross(b,c))/6d;
                    foreach (var edge in new[] {(a,b),(b,c),(c,a)}) edges[edge] = edges.TryGetValue(edge,out int count) ? count+1 : 1;
                }
                foreach (var edge in edges) if (!edges.TryGetValue((edge.Key.Item2,edge.Key.Item1),out int count) || count != edge.Value)
                    throw new InvalidDataException("Open or reversed house surface: " + mesh.name);
                // OBJ imports are mirrored in Unity; the instance reverses X to restore outward faces.
                if (Math.Abs(volume) < 1e-9) throw new InvalidDataException("House component has no solid volume: " + mesh.name);
                var r = filter.GetComponent<Renderer>();
                if (r.sharedMaterials.Any(m => m == null || m.mainTexture == null)) throw new InvalidDataException("Untextured house component.");
            }
            File.WriteAllText(Path.Combine(Evidence,"HouseSurfaces.json"),JsonUtility.ToJson(new SurfaceReport { meshes=meshes, triangles=triangles, closed=true, assignedTextures=true },true));
            Debug.Log("MARI ERMI HOUSE GEOMETRY PASSED: " + meshes + " closed textured components; " + triangles + " triangles.");
        }
        [Serializable] private sealed class SurfaceReport { public int meshes, triangles; public bool closed, assignedTextures; }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            { deadline = EditorApplication.timeSinceStartup + 300; Routines.Clear(); Routines.Push(Review()); EditorApplication.update += Tick; }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key,false);
            string error = SessionState.GetString(Key + "error", "");
            Debug.Log(error == "" ? "MARI ERMI HOUSE REVIEW PASSED" : "MARI ERMI HOUSE REVIEW FAILED: " + error); EditorApplication.Exit(error == "" ? 0 : 1);
        }
        private static void Tick()
        {
            try
            {
                if (SessionState.GetBool(Key+"index",false)) { SessionState.SetBool(Key+"index",false); if(EditorApplication.isPaused) EditorApplication.isPaused=false; }
                string error = SessionState.GetString(Key+"error", ""); if (error != "") throw new InvalidOperationException(error);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("House review timed out.");
                if (Routines.Count > 0) { var routine=Routines.Peek(); if(!routine.MoveNext()) (Routines.Pop() as IDisposable)?.Dispose(); else if(routine.Current is IEnumerator nested) Routines.Push(nested); return; }
            }
            catch (Exception error) { SessionState.SetString(Key+"error",error.ToString()); Routines.Clear(); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Frames(int count) { for(int i=0;i<count;i++) yield return null; }
        private static void SetCamera(Camera c, Vector3 position, Vector3 target) { c.transform.position=position; c.transform.LookAt(target); }
        private static IEnumerator Review()
        {
            yield return Frames(30); var camera=Camera.main;
            SetCamera(camera,new Vector3(-10,6,-13),new Vector3(0,2,0)); yield return Shot("Casa_Integra",1600,1000);
            SetCamera(camera,new Vector3(0,3,-13),new Vector3(0,2,0)); yield return Shot("Casa_Facciata",1400,1000);
            SetCamera(camera,new Vector3(10,6,13),new Vector3(0,2,0)); yield return Shot("Casa_Retro",1600,1000);
            SetCamera(camera,new Vector3(.42f,1.2f,-5.4f),new Vector3(.42f,1.2f,-3.6f)); yield return Shot("Porta_Anello",900,900);
            SetCamera(camera,new Vector3(-12,7,-16),new Vector3(0,2,0)); yield return Shot("Casa_Compatta",640,800);
        }
        private static IEnumerator Shot(string name, int width, int height)
        {
            var camera=Camera.main; var target=new RenderTexture(width,height,24); var previous=camera.targetTexture;
            camera.targetTexture=target; yield return Frames(12);
            var active=RenderTexture.active; RenderTexture.active=target;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
            int invalid=image.GetPixels32().Count(p=>p.r>230&&p.b>230&&p.g<40);
            if(invalid>8) throw new InvalidDataException("Missing material in " + name);
            File.WriteAllBytes(Path.Combine(Evidence,name+".png"),image.EncodeToPNG());
            RenderTexture.active=active; camera.targetTexture=previous; Object.Destroy(image); Object.Destroy(target);
        }
    }
}
