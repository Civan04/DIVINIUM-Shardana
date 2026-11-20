using System;
using System.Collections;
using System.IO;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class FireAnimationPlayModeChecks
    {
        private const string Key="divinium.fire.visual";
        private static IEnumerator routine;
        private static string error;
        private static Camera camera;
        [Serializable] private sealed class Report {public string status,error;public int animatedPixels,reducedPixels;public string scope="Native isolated Play Mode visual fixture, not a gameplay traversal or artistic approval.";}
        private static Report report;
        static FireAnimationPlayModeChecks(){EditorApplication.playModeStateChanged+=State;}
        public static void Run()
        {
            VeinsRefinementBuilder.Guard();SessionState.SetBool(Key,true);
            SessionState.SetBool(Key+".had",PlayerPrefs.HasKey(GameSettingsKeys.ReduceMotion));
            SessionState.SetInt(Key+".old",PlayerPrefs.GetInt(GameSettingsKeys.ReduceMotion));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);EditorApplication.EnterPlaymode();
        }
        private static void State(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){error=null;report=new Report();routine=Check();EditorApplication.update+=Tick;}
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                if(SessionState.GetBool(Key+".had",false))PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion,SessionState.GetInt(Key+".old",0));else PlayerPrefs.DeleteKey(GameSettingsKeys.ReduceMotion);
                SessionState.SetBool(Key,false);report.status=string.IsNullOrEmpty(error)?"passed":"failed";report.error=error;
                File.WriteAllText("FireAnimation.json",JsonUtility.ToJson(report,true));Debug.Log("FIRE NATIVE ANIMATION: "+report.status);
                EditorApplication.Exit(string.IsNullOrEmpty(error)?0:1);
            }
        }
        private static void Tick()
        {
            try{if(routine.MoveNext())return;}catch(Exception e){error=e.ToString();}
            (routine as IDisposable)?.Dispose();EditorApplication.update-=Tick;EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Check()
        {
            Time.timeScale=1;PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion,0);
            camera=new GameObject("Flame verification camera").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.04f,.06f,.075f);camera.fieldOfView=42;
            camera.transform.position=new Vector3(0,.55f,-2.4f);camera.transform.LookAt(new Vector3(0,.5f,0));
            var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FirePaletteBuilder.FlamePrefab));
            var flame=root.GetComponentInChildren<WorldFlamePresentation>();
            double until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
            var first=FirePaletteVisualChecks.Capture(camera,"FlameAnimatedA",800,600);
            until=EditorApplication.timeSinceStartup+.45;while(EditorApplication.timeSinceStartup<until)yield return null;
            var second=FirePaletteVisualChecks.Capture(camera,"FlameAnimatedB",800,600);
            report.animatedPixels=Changed(first,second);if(report.animatedPixels<20)throw new InvalidOperationException("The flame is not moving in the native render.");
            PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion,1);
            until=EditorApplication.timeSinceStartup+.2;while(EditorApplication.timeSinceStartup<until)yield return null;
            first=FirePaletteVisualChecks.Capture(camera,"FlameReducedA",800,600);
            until=EditorApplication.timeSinceStartup+.45;while(EditorApplication.timeSinceStartup<until)yield return null;
            second=FirePaletteVisualChecks.Capture(camera,"FlameReducedB",800,600);
            report.reducedPixels=Changed(first,second);
            if(flame.MotionScale!=0||report.reducedPixels!=0)throw new InvalidOperationException("Reduce motion did not stop the flame deformation.");
            Object.Destroy(root);Object.Destroy(camera.gameObject);
        }
        private static int Changed(Color32[] a,Color32[] b){int changed=0;for(int i=0;i<a.Length;i++)if(a[i].r!=b[i].r||a[i].g!=b[i].g||a[i].b!=b[i].b)changed++;return changed;}
    }
}
