using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        [Serializable] private sealed class CollectorLightAnchor {public string room;public float x,y;}
        [Serializable] private sealed class CollectorLightAnchors {public int layoutRevision;public CollectorLightAnchor[] anchors;}
        public static void RetuneExitCeilingInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var lights=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Where(l=>l.name=="Alba oltre la bocca").ToArray();
                if(lights.Length!=3)throw new InvalidOperationException("Expected the three original exit lights.");
                foreach(var light in lights){ConfigureDawnLight(light,light.transform.position.x+45.5f);EditorUtility.SetDirty(light);EditorUtility.SetDirty(light.transform);}
                VeinsApprovedLayoutChecks.AuditGeometry();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the exit ceiling lighting.");
                Debug.Log("VEINS EXIT CEILING LIGHT PASS: only three existing point lights retuned; no mesh, aperture or collector changes.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void InspectExitRoofInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();EditorSceneManager.OpenScene(ScenePath);Physics.SyncTransforms();var camera=Camera.main;camera.aspect=1920f/1080;camera.fieldOfView=60;
                foreach(float x in new[]{104f,112,120}){
                    camera.transform.position=At(x,22.5f,-6.45f);camera.transform.rotation=Quaternion.LookRotation(new Vector3(0,-1.7f,4));
                    foreach(float horizontal in new[]{.43f,.5f,.57f})foreach(float vertical in new[]{.98f,.995f}){
                        var hit=Physics.RaycastAll(camera.ViewportPointToRay(new Vector3(horizontal,vertical)),30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider).OrderBy(h=>h.distance).FirstOrDefault();
                        if(hit.collider==null)throw new InvalidOperationException("The dark upper edge has no physical surface: "+x+" "+horizontal+","+vertical);
                        Debug.Log("EXIT UPPER EDGE: R"+x+" viewport="+horizontal+","+vertical+" mesh="+hit.collider.transform.parent.name+" point="+hit.point+" normal="+hit.normal);
                    }
                }
                EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void CorrectExitLightInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                var lighting=world.Find("Luci artificiali coerenti");
                foreach(var child in lighting.Cast<Transform>().Where(t=>t.name=="Chiarore d'alba"||t.name=="Alba oltre la bocca"||t.name.StartsWith("Soglia alba R")).ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
                DawnApertures(lighting);
                var stage=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<DiviniumShardana.Combat.CombatWorldStage>());
                var refs=stage.FindProperty("explorationVisuals");
                var retained=Enumerable.Range(0,refs.arraySize).Select(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null);
                var visuals=retained.Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                refs.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];stage.ApplyModifiedPropertiesWithoutUndo();
                VeinsApprovedLayoutChecks.AuditGeometry();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the corrected exit light.");
                Debug.Log("VEINS EXIT LIGHT ONLY PASS: added tunnel pieces removed; three original mouths retained; aperture light raised to cover the top edge; collectors unchanged.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        private static void DawnApertures(Transform root)
        {
            string meshPath=Data+"/ApprovedDawnLight.asset",materialPath=Data+"/ApprovedDawnLight.mat";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(mesh==null){mesh=new Mesh{name="Dawn aperture light"};AssetDatabase.CreateAsset(mesh,meshPath);}
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            var heights=new[]{0f,1,3,5.8f};
            var sky=new[]{new Color(.44f,.48f,.48f),new Color(.80f,.61f,.43f),new Color(.62f,.53f,.59f),new Color(.34f,.51f,.65f)};
            for(int i=0;i<heights.Length;i++){
                vertices.Add(new Vector3(-1.85f,heights[i],0));vertices.Add(new Vector3(1.85f,heights[i],0));colors.Add(sky[i]);colors.Add(sky[i]);
                if(i==0)continue;int a=(i-1)*2;triangles.AddRange(new[]{a,a+2,a+3,a,a+3,a+1});
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="Dawn aperture light"};AssetDatabase.CreateAsset(material,materialPath);}
            material.SetColor("_BaseColor",Color.white);material.SetFloat("_Surface",0);material.SetFloat("_ZWrite",1);material.SetFloat("_Cull",2);material.SetFloat("_ColorMode",0);material.renderQueue=2000;material.SetOverrideTag("RenderType","Opaque");EditorUtility.SetDirty(material);
            foreach(float x in new[]{104f,112,120}){
                var skyRoot=Group(root,"Chiarore d'alba",At(x,13.6f,-9.5f));skyRoot.gameObject.layer=2;skyRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var skyRenderer=skyRoot.gameObject.AddComponent<MeshRenderer>();skyRenderer.sharedMaterial=material;skyRenderer.shadowCastingMode=ShadowCastingMode.Off;skyRenderer.receiveShadows=false;
                var light=Group(root,"Alba oltre la bocca",At(x,16,-6.35f)).gameObject.AddComponent<Light>();ConfigureDawnLight(light,x);
                CellsRenderingOptimizer.ConfigureFixture(light);
            }
        }

        private static void ConfigureDawnLight(Light light,float x)
        {
            light.transform.position=At(x,16,-6.35f);light.type=LightType.Point;light.range=9;light.intensity=4.5f;
            light.color=new Color(1,.82f,.68f);light.shadows=LightShadows.None;
        }

        private static void CollectorLighting(Transform root)
        {
            string path=Data+"/ApprovedCollectorLight.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Hydraulic collector inlay"};AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",new Color(.32f,.58f,.66f));material.SetColor("_EmissionColor",new Color(.28f,.60f,.70f)*.8f);
            material.EnableKeyword("_EMISSION");material.SetFloat("_Surface",0);material.SetFloat("_Smoothness",.3f);material.SetFloat("_Metallic",.1f);material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;EditorUtility.SetDirty(material);
            ImportModel("VeinsCollectorLightBand",material);
            var anchors=JsonUtility.FromJson<CollectorLightAnchors>(File.ReadAllText(Art+"/CollectorLightAnchors.json"));
            if(anchors.layoutRevision!=layout.revision||anchors.anchors.Count(a=>a.room=="I")!=3||anchors.anchors.Count(a=>a.room=="N")!=6)
                throw new InvalidOperationException("Collector light anchors do not match the approved layout.");
            foreach(var anchor in anchors.anchors){
                    var floor=At(anchor.x,anchor.y);
                    var band=Native(root,"VeinsCollectorLightBand",floor);band.name="Incisioni luminose "+anchor.room;
                    foreach(var collider in band.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
                    foreach(var renderer in band.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
                    var light=Group(band,"Chiarore del collettore",floor+Vector3.up*.8f).gameObject.AddComponent<Light>();
                    light.type=LightType.Point;light.range=2.8f;light.intensity=.85f;light.color=new Color(.55f,.80f,.9f);light.shadows=LightShadows.None;
                    CellsRenderingOptimizer.ConfigureFixture(light);
            }
        }
    }
}
