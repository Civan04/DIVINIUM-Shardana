using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsDungeonVisualChecks
    {
        public static void Run()
        {
            try
            {
                if(Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated project.");
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).Single(c=>c.CompareTag("MainCamera"));
                camera.GetComponent<ZoneCameraController>().enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.04f,.03f);
                foreach(var c in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)))c.gameObject.SetActive(false);
                Directory.CreateDirectory("Library/VeinsDungeon/Screenshots");
                var shots=new[]{("Ingresso",new Vector3(-38,0,-42)),("PrimoBattito",new Vector3(-38,0,-24)),
                    ("Collettore",new Vector3(8,-1.5f,2)),("Colonia",new Vector3(-24,-3,6)),
                    ("Galleria",new Vector3(40,-1.5f,8)),("Nodo",new Vector3(38,-1.5f,59)),("Diga",new Vector3(-26,-3,62))};
                foreach(var shot in shots)
                {
                    camera.transform.position=shot.Item2+new Vector3(0,12,-15);camera.transform.LookAt(shot.Item2+Vector3.up);
                    camera.fieldOfView=52;
                    foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})Capture(camera,shot.Item1,size.x,size.y);
                }
                var stage=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatWorldStage>(true)).Single();
                using(var f=new VeinsBestiaryValidation.Fixture())
                {
                    var view=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CombatView>(true)).Single();
                    view.gameObject.SetActive(true);view.SetVisibleImmediate(true);Canvas.ForceUpdateCanvases();
                    foreach(var canvas in view.GetComponentsInChildren<Canvas>(true))canvas.enabled=false;
                    foreach(int count in new[]{1,2,4})
                    {
                        f.Start("gf01_veins_patrol");
                        var allies=Enumerable.Range(0,count).Select(i=>{
                            var actor=f.Allies[i%f.Allies.Length];
                            return CombatantState.CreatePartyMember("preview.party."+i,i,actor.CharacterDefinition,actor.Level,
                                actor.BaseStats,actor.MaximumHealth,30,100,"");}).ToArray();
                        var enemies=Enumerable.Range(0,count).Select(i=>CombatantState.CreateEnemy("preview.enemy."+i,"Guardia",i,
                            f.Enemies[i%f.Enemies.Length].EnemyDefinition,30,100)).ToArray();
                        f.Session.Start(f.Session.Encounter,allies,enemies);
                        if(!stage.Begin(f.Session,view))throw new InvalidOperationException("Battle stage references are incomplete.");
                        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(640,480),new Vector2Int(2560,1080)})
                            Capture(camera,"Combattimento"+count+"v"+count+"_",size.x,size.y);
                        foreach(var slot in stage.PartySlots.Concat(stage.EnemySlots).Where(s=>s.gameObject.activeSelf))
                        {
                            Vector3 point=camera.WorldToViewportPoint(slot.FramingBounds.center);
                            if(point.z<=0||point.x<0||point.x>1||point.y<0||point.y>1)
                                throw new InvalidOperationException("Battle actor outside camera: "+slot.name);
                        }
                        stage.End();
                    }
                }
                Debug.Log("VEINS VISUAL PASS: GPU views of seven sectors and native battle stage in three aspect ratios. Not a hardware input or traversal test.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Capture(Camera camera,string name,int width,int height)
        {
            var previous=RenderTexture.active;var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                if(pixels.GetPixels32().Select(c=>c.r+c.g*256+c.b*65536).Distinct().Count()<40)throw new InvalidOperationException("Blank preview: "+name);
                File.WriteAllBytes("Library/VeinsDungeon/Screenshots/"+name+width+".png",pixels.EncodeToPNG());
                if(name=="Combattimento4v4_"&&width==1920)
                {
                    Color32 sample=pixels.GetPixel(200,height-330),background=camera.backgroundColor;
                    if(Mathf.Abs(sample.r-background.r)+Mathf.Abs(sample.g-background.g)+Mathf.Abs(sample.b-background.b)<6)
                        throw new InvalidOperationException("Battle canal has an unsealed edge exposing the camera background.");
                }
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(pixels);}
        }
    }
}
