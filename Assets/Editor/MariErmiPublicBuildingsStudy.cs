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

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MariErmiPublicBuildingsStudy
    {
        public const string ScenePath = "Assets/Scenes/Studies/MariErmiPublicBuildingsStudy.unity";
        private const string Art = MariErmiHouseStudy.Folder;
        private const string Prefabs = "Assets/Prefabs/Environment/Chapter01/MariErmi";
        private const string Key = "divinium.mari.ermi.public.review";
        private static readonly Stack<IEnumerator> Routines = new Stack<IEnumerator>();
        private static double deadline;
        private static string Evidence => SessionState.GetString(Key + "directory", "");
        private static readonly string[] Names = { "MariErmiHouse", "MariErmiMarket", "MariErmiCivicHouse", "MariErmiFishingStore" };
        private static readonly string[] Labels = { "Casa approvata", "Mercato", "Casa comune", "Deposito della pesca" };
        private static readonly float[] Offsets = { -22, -7, 9, 23 };
        [Serializable] internal sealed class Geometry { public string model; public int triangles; public Vector3 size; public bool closed; }
        [Serializable] internal sealed class GeometryReport { public Geometry[] models; }
        static MariErmiPublicBuildingsStudy()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += (message, trace, type) => {
                if (!SessionState.GetBool(Key, false)) return;
                if (type == LogType.Exception && trace.Contains("UnityEditor.Search.SearchDatabase")) SessionState.SetBool(Key + "index", true);
                else if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) SessionState.SetString(Key + "error", message + "\n" + trace);
            };
        }
        [MenuItem("DIVINIUM/Studies/Open Mari Ermi Public Buildings")]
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
                var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "/MariErmiHouse.mat");
                if (material == null || material.mainTexture == null) throw new InvalidDataException("Missing approved shared house material.");
                var report = new List<Geometry>();
                for (int i = 0; i < Names.Length; i++)
                {
                    string objPath = Art + "/Exports/" + Names[i] + ".obj";
                    if (i > 0)
                    {
                        var importer = (ModelImporter)AssetImporter.GetAtPath(objPath); importer.materialImportMode = ModelImporterMaterialImportMode.None;
                        importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.SaveAndReimport();
                    }
                    var root = new GameObject(Names[i]);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(objPath));
                    visual.name = Labels[i]; visual.transform.SetParent(root.transform, false); visual.transform.localScale = new Vector3(-1, 1, 1);
                    foreach (var r in visual.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
                    report.Add(Audit(root, Names[i]));
                    if (i > 0) PrefabUtility.SaveAsPrefabAssetAndConnect(root, Prefabs + "/" + Names[i] + ".prefab", InteractionMode.AutomatedAction);
                    root.transform.position = Vector3.right * Offsets[i];
                }
                File.WriteAllText(Path.Combine(Evidence, "UnityGeometry.json"), JsonUtility.ToJson(new GeometryReport { models = report.ToArray() }, true));
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Suolo neutro di confronto"; ground.transform.localScale = Vector3.one * 40;
                ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art + "/StudyGround.mat");
                var sun = new GameObject("Luce neutra di confronto").AddComponent<Light>(); sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(42, -32, 0); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.68f,.75f,.79f); RenderSettings.ambientEquatorColor = new Color(.49f,.49f,.45f); RenderSettings.ambientGroundColor = new Color(.29f,.31f,.25f);
                var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.nearClipPlane = .05f; camera.farClipPlane = 500;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.48f,.55f,.59f); ComparisonCamera(camera);
                AssetDatabase.SaveAssets(); if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Public building study save failed.");
                ShaderUtil.allowAsyncCompilation = false; SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        internal static Bounds BoundsOf(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(); var bounds = rs[0].bounds; foreach (var r in rs.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        internal static Geometry Audit(GameObject root, string name)
        {
            int triangles = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh; var vertices = mesh.vertices; var indices = mesh.triangles; var edges = new Dictionary<(Vector3,Vector3),int>();
                if (indices.Length == 0) throw new InvalidDataException("Empty model: " + name);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    triangles++; var a = vertices[indices[i]]; var b = vertices[indices[i+1]]; var c = vertices[indices[i+2]];
                    if (Vector3.Cross(b-a,c-a).sqrMagnitude < 1e-12f) throw new InvalidDataException("Degenerate face: " + name);
                    foreach (var edge in new[] {(a,b),(b,c),(c,a)}) edges[edge] = edges.TryGetValue(edge,out int n) ? n+1 : 1;
                }
                foreach (var edge in edges) if (!edges.TryGetValue((edge.Key.Item2,edge.Key.Item1),out int n) || n != edge.Value) throw new InvalidDataException("Open or reversed component: " + name);
                if (f.GetComponent<Renderer>().sharedMaterials.Any(m => m == null || m.mainTexture == null || !m.shader.isSupported)) throw new InvalidDataException("Missing model material: " + name);
            }
            return new Geometry { model = name, triangles = triangles, size = BoundsOf(root).size, closed = true };
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode) { deadline = EditorApplication.timeSinceStartup + 420; Routines.Clear(); Routines.Push(Review()); EditorApplication.update += Tick; }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key,false); string error = SessionState.GetString(Key + "error", "");
            Debug.Log(error == "" ? "MARI ERMI PUBLIC REVIEW PASSED" : "MARI ERMI PUBLIC REVIEW FAILED: " + error); EditorApplication.Exit(error == "" ? 0 : 1);
        }
        private static void Tick()
        {
            try
            {
                if (SessionState.GetBool(Key+"index",false)) { SessionState.SetBool(Key+"index",false); if (EditorApplication.isPaused) EditorApplication.isPaused=false; }
                string error = SessionState.GetString(Key+"error", ""); if (error != "") throw new InvalidOperationException(error);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Public building review timed out.");
                if (Routines.Count > 0) { var routine = Routines.Peek(); if (!routine.MoveNext()) (Routines.Pop() as IDisposable)?.Dispose(); else if (routine.Current is IEnumerator nested) Routines.Push(nested); return; }
            }
            catch (Exception error) { SessionState.SetString(Key+"error",error.ToString()); Routines.Clear(); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Frames(int count) { for (int i=0;i<count;i++) yield return null; }
        private static void ComparisonCamera(Camera c)
        {
            c.orthographic = true; c.orthographicSize = 18; c.transform.position = new Vector3(5,18,-35); c.transform.LookAt(new Vector3(1,1.8f,0));
        }
        internal static void Frame(Camera c, Bounds bounds, Vector3 direction, int width, int height)
        {
            c.orthographic = false; c.fieldOfView = 48; c.aspect = width/(float)height;
            float vertical = c.fieldOfView*Mathf.Deg2Rad, horizontal = 2*Mathf.Atan(Mathf.Tan(vertical/2)*c.aspect);
            float distance = bounds.extents.magnitude/Mathf.Sin(Mathf.Min(vertical,horizontal)/2)*1.14f;
            c.transform.position = bounds.center+direction.normalized*distance; c.transform.LookAt(bounds.center);
            for (int i=0;i<8;i++)
            {
                var p = bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var v = c.WorldToViewportPoint(p);
                if (v.z<=0 || v.x<.045f || v.x>.955f || v.y<.045f || v.y>.955f) throw new InvalidOperationException("Model does not fit the requested frame.");
            }
        }
        private static IEnumerator Review()
        {
            yield return Frames(30); var camera = Camera.main; var models = Names.Select(GameObject.Find).ToArray();
            ComparisonCamera(camera); yield return Shot("Confronto_Casa_Mercato_Comune_Deposito",1920,1080);
            for (int i=1;i<models.Length;i++)
            {
                for (int j=0;j<models.Length;j++) models[j].SetActive(i==j);
                Frame(camera,BoundsOf(models[i]),new Vector3(-1,.55f,-1.3f),1600,1000); yield return Shot(Names[i]+"_Frontale",1600,1000);
                models[i].SetActive(false); yield return Shot(Names[i]+"_Controllo",1600,1000); models[i].SetActive(true);
                RequireRendered(Names[i]+"_Frontale",Names[i]+"_Controllo");
                Frame(camera,BoundsOf(models[i]),new Vector3(1,.55f,1.3f),1600,1000); yield return Shot(Names[i]+"_Retro",1600,1000);
                Frame(camera,BoundsOf(models[i]),new Vector3(-1,.55f,-1.3f),640,800); yield return Shot(Names[i]+"_Compatto",640,800);
            }
            foreach (var model in models) model.SetActive(true); ComparisonCamera(camera);
            Debug.Log("MARI ERMI PUBLIC GEOMETRY/PIXEL CHECKS PASSED: three prototypes, desktop/portrait framing, opaque materials and visible rendered models.");
        }
        internal static int RequireRendered(string first, string second, string directory = null)
        {
            var a = new Texture2D(2,2); var b = new Texture2D(2,2);
            try
            {
                a.LoadImage(File.ReadAllBytes(Path.Combine(directory ?? Evidence,first+".png"))); b.LoadImage(File.ReadAllBytes(Path.Combine(directory ?? Evidence,second+".png")));
                var aa = a.GetPixels32(); var bb = b.GetPixels32(); int changed = 0;
                for (int i=0;i<aa.Length;i++) if (Mathf.Abs(aa[i].r-bb[i].r)+Mathf.Abs(aa[i].g-bb[i].g)+Mathf.Abs(aa[i].b-bb[i].b)>24) changed++;
                if (changed<2000) throw new InvalidDataException("Counted model did not render: " + first);
                Debug.Log("PUBLIC MODEL RENDER DIFFERENCE " + first + ": " + changed + " pixels.");
                return changed;
            }
            finally { Object.Destroy(a); Object.Destroy(b); }
        }
        internal static IEnumerator Shot(string name, int width, int height, string directory = null)
        {
            var camera=Camera.main; var previous=camera.targetTexture; var target=new RenderTexture(width,height,24);
            camera.targetTexture=target; camera.aspect=width/(float)height; yield return Frames(12);
            var active=RenderTexture.active; RenderTexture.active=target; var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
            if (image.GetPixels32().Count(p=>p.r>230&&p.b>230&&p.g<40)>8) throw new InvalidDataException("Missing texture in " + name);
            File.WriteAllBytes(Path.Combine(directory ?? Evidence,name+".png"),image.EncodeToPNG()); RenderTexture.active=active; camera.targetTexture=previous; Object.Destroy(image); Object.Destroy(target);
        }
    }
}
