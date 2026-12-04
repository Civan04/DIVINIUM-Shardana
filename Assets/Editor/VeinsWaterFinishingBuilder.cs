using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public const string OutletWaterName="Acqua - bocche R";
        public const float OutletWaterDepth=.035f;
        public static float OutletSurfaceHeight(float planY)=>-9.3f+Mathf.Lerp(OutletWaterDepth,ResidualWaterDepth,Mathf.InverseLerp(19,20,planY));

        private static Material ExistingWaterMaterial(string name,bool recessed)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>(Data+"/ChannelWater.mat");
            if(source==null)throw new InvalidDataException("Missing approved InteractiveStylizedWater material.");
            var configured=new Material(source){name=name};
            configured.SetFloat("_WaveAmplitude",recessed?0:.002f);
            configured.SetFloat("_RefractionStrength",0);
            configured.SetFloat("_NormalStrength",recessed?.004f:.006f);
            configured.SetFloat("_Shineness",.025f);
            configured.SetFloat("_InteractionRippleCutoff",1.1f);
            if(recessed)configured.SetColor("_FoamColor",new Color(.18f,.38f,.30f,.3f));
            var asset=Data+"/"+name+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(asset);
            if(existing==null){AssetDatabase.CreateAsset(configured,asset);return configured;}
            EditorUtility.CopySerialized(configured,existing);Object.DestroyImmediate(configured);EditorUtility.SetDirty(existing);return existing;
        }

        private static void OutletWaterGeometry()
        {
            var tiles=layout.ground.Where(t=>t.y<20&&t.x>98&&Mathf.Abs(t.floor+9.3f)<.001f).ToArray();
            if(tiles.Length!=864)throw new InvalidDataException("Review the approved three outlet footprints before adding water.");
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            foreach(var tile in tiles)
            {
                int first=vertices.Count;
                foreach(var corner in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up})
                {
                    float x=tile.x+corner.x*tile.width,y=tile.y+corner.y*tile.height;
                    vertices.Add(At(x,y,OutletSurfaceHeight(y)));uv.Add(new Vector2(x,y)*.2f);
                }
                triangles.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
            }
            var mesh=new Mesh{name="Three walkable outlet water films"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=Data+"/OutletWater.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
            else{EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);}
            var root=artRoot.Find(OutletWaterName)??Group(artRoot,OutletWaterName,Vector3.zero);root.gameObject.layer=4;
            var filter=root.GetComponent<MeshFilter>();if(filter==null)filter=root.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=saved;
            var renderer=root.GetComponent<MeshRenderer>();if(renderer==null)renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ExistingWaterMaterial("OutletWater",false);renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }

        public static void FinishWaterInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);waterByZone.Clear();
                foreach(var zone in layout.water)waterByZone[zone.id]=new List<Renderer>{artRoot.Find("Acqua - "+zone.id).GetComponent<Renderer>()};
                OutletWaterGeometry();WaterfallGeometry();RegisterPolishedVisuals(world);
                Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the approved outlet and recessed G water.");
                Debug.Log("VEINS WATER FINISHED: 3.5 cm walkable film in three R mouths, continuous 8 cm Q join, recessed G flow using the existing water asset; no architectural, light, camera or progression changes.");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
