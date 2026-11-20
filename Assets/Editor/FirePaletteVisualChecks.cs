using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class FirePaletteVisualChecks
    {
        public const string Output="Library/FirePaletteChecks";
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Output);
                foreach(string scenePath in new[]{ChapterOneCellsArtBuilder.ScenePath,VeinsDungeonBuilder.ScenePath})
                {
                    var scene=EditorSceneManager.OpenScene(scenePath);
                    foreach(var canvas in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)))canvas.enabled=false;
                    var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).Single(c=>c.CompareTag("MainCamera"));
                    camera.GetComponent<ZoneCameraController>().enabled=false;
                    if(scenePath==ChapterOneCellsArtBuilder.ScenePath)
                    {
                        var controller=camera.GetComponent<ZoneCameraController>();
                        var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>("Assets/GameData/Story/Chapter01/CellsCamera.asset");
                        camera.transform.position=controller.Target.position+profile.WorldOffset;
                        camera.transform.LookAt(controller.Target.position+profile.LookOffset);camera.fieldOfView=profile.FieldOfView;
                    }
                    else {camera.transform.position=new Vector3(-42,2.2f,-47.1f);camera.transform.LookAt(new Vector3(-42,.9f,-43.2f));camera.fieldOfView=72;}
                    foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                        Capture(camera,scene.name+size.x,size.x,size.y);
                }
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                var c=new GameObject("Art camera").AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.09f,.115f,.13f);
                c.transform.position=new Vector3(2.8f,2.5f,-4.2f);c.transform.LookAt(new Vector3(0,.5f,0));c.fieldOfView=43;
                var light=new GameObject("Art key light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(40,-35,0);
                foreach(var p in new[]{(FirePaletteBuilder.CellsLamp,new Vector3(-1.2f,.1f,0)),(FirePaletteBuilder.VeinsLamp,new Vector3(0,0,0)),("Assets/Prefabs/Environment/Chapter01/Veins/VeinsChestBase.prefab",new Vector3(1.2f,0,0)),("Assets/Prefabs/Environment/Chapter01/Veins/VeinsChestLid.prefab",new Vector3(1.2f,.55f,0))})
                {var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p.Item1));obj.transform.position=p.Item2;}
                Capture(c,"Props",1600,900);
                Debug.Log("FIRE PALETTE VISUAL PASS: native Cells/arrival views in three formats, canonical prop preview; no scene saved.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static Color32[] Capture(Camera camera,string name,int width,int height)
        {
            Directory.CreateDirectory(Output);var previous=RenderTexture.active;var texture=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=texture;camera.aspect=(float)width/height;camera.Render();RenderTexture.active=texture;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();var data=pixels.GetPixels32();
                if(data.Count(v=>v.r>220&&v.b>220&&v.g<70)>data.Length/200)throw new InvalidOperationException("Missing material in "+name);
                if(name.StartsWith("Flame",StringComparison.Ordinal))
                {
                    if(data.Count(v=>v.r>120&&v.r>v.b*2)>data.Length/2||data.Count(v=>v.r>120&&v.r>v.b*2)<200)
                        throw new InvalidOperationException("Flame fixture is empty or incorrectly framed: "+name);
                }
                else if(data.Select(v=>v.r+256*v.g+65536*v.b).Distinct().Count()<40)throw new InvalidOperationException("Blank art view: "+name);
                File.WriteAllBytes(Output+"/"+name+".png",pixels.EncodeToPNG());return data;
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(texture);Object.DestroyImmediate(pixels);}
        }
    }
}
