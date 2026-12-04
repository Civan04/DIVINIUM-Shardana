using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyBuilder
    {
        [Serializable] public sealed class ScenicTree {public float x,y,z,height;}
        [Serializable] public sealed class ScenicForestLayout {public ScenicTree[] trees;}
        public static float ScenicHeight(Layout data,float x,float z)
        {
            float baseline=LandscapeHeight(data,x,z);var g=data.grid;
            float distance=new Vector2(Mathf.Max(g.x-x,0,x-g.x-g.columns),Mathf.Max(g.z-z,0,z-g.z-g.rows)).magnitude;
            if(baseline<.55f||distance<90)return baseline;
            float rise=SmoothRange(90,310,distance)*SmoothRange(.55f,.8f,baseline);
            // Keep the distant shoreline low: inland relief must not lift one dry coastal cell into a pillar.
            float shoreDistance=96;
            foreach(float radius in new[]{8f,16,24,32,48,64,80}){
                bool water=false;
                for(int i=0;i<8;i++){
                    float angle=i*Mathf.PI/4;
                    if(LandscapeHeight(data,x+Mathf.Cos(angle)*radius,z+Mathf.Sin(angle)*radius)<.55f){water=true;break;}
                }
                if(water){shoreDistance=radius;break;}
            }
            rise*=SmoothRange(16,96,shoreDistance);
            float hills=6+Mathf.PerlinNoise(x*.009f+30,z*.009f+10)*21;
            return baseline+rise*hills;
        }
        private static void BuildScenicTrees(Transform parent,Material trunk,Material leaf,List<Renderer> leaves)
        {
            const string sourcePath="Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(sourcePath);bool readable=importer.isReadable;
            GameObject source=null;
            try{
                if(!readable){importer.isReadable=true;importer.SaveAndReimport();}
                source=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath));
                var filters=source.GetComponentsInChildren<MeshFilter>();var bounds=filters[0].GetComponent<Renderer>().bounds;
                foreach(var f in filters)bounds.Encapsulate(f.GetComponent<Renderer>().bounds);
                var chunks=new Dictionary<(Vector2Int,bool),List<CombineInstance>>();var records=new List<ScenicTree>();var random=new System.Random(281128);
                var g=layout.grid;
                for(float z=-310;z<370;z+=10.5f)for(float x=-110;x<490;x+=10.5f){
                    var p=new Vector3(x+(float)random.NextDouble()*6,0,z+(float)random.NextDouble()*6);
                    if(p.x>g.x-18&&p.x<g.x+g.columns+18&&p.z>g.z-18&&p.z<g.z+g.rows+18)continue;
                    if(LandscapeHeight(layout,p.x,p.z)<.6f||Mathf.PerlinNoise(p.x*.025f+20,p.z*.025f+20)<.36f)continue;
                    if(ReservedClearing(p,8))continue;
                    p.y=ScenicHeight(layout,p.x,p.z);
                    float height=7+(float)random.NextDouble()*6,scale=height/bounds.size.y;
                    var rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
                    var matrix=Matrix4x4.TRS(p-Vector3.up*bounds.min.y*scale,rotation,Vector3.one*scale);
                    records.Add(new ScenicTree{x=p.x,y=p.y,z=p.z,height=height});
                    foreach(var f in filters){
                        bool bark=f.name.IndexOf("trunk",StringComparison.OrdinalIgnoreCase)>=0;
                        var key=(new Vector2Int(Mathf.FloorToInt(p.x/64),Mathf.FloorToInt(p.z/64)),bark);
                        if(!chunks.TryGetValue(key,out var items))chunks[key]=items=new List<CombineInstance>();
                        items.Add(new CombineInstance{mesh=f.sharedMesh,transform=matrix*f.transform.localToWorldMatrix});
                    }
                }
                var root=new GameObject("Continuita boschiva esterna - solo paesaggio").transform;root.SetParent(parent,false);int index=0;
                foreach(var entry in chunks.OrderBy(e=>e.Key.Item1.x).ThenBy(e=>e.Key.Item1.y).ThenBy(e=>e.Key.Item2)){
                    var mesh=new Mesh{name="Scenic source trees "+index,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(entry.Value.ToArray(),true,true);mesh.RecalculateBounds();
                    mesh=SaveAsset(mesh,"ScenicForest"+index+".asset");
                    var renderer=Surface("Bosco lontano "+index++,mesh,new[]{entry.Key.Item2?trunk:leaf},root);
                    renderer.shadowCastingMode=ShadowCastingMode.Off;if(!entry.Key.Item2)leaves.Add(renderer);
                }
                File.WriteAllText(Data+"/ScenicForestLayout.json",JsonUtility.ToJson(new ScenicForestLayout{trees=records.ToArray()},true));
                Debug.Log("CROSSROADS BACKDROP: "+records.Count+" full-height source LOD2 trees, "+chunks.Count+" spatial/material batches; no new colliders, routes or compressed saplings.");
            }finally{
                if(source!=null)Object.DestroyImmediate(source);
                if(importer.isReadable!=readable){importer.isReadable=readable;importer.SaveAndReimport();}
            }
        }
    }
}
