using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public const string RootName="Vene di Atlantide - dungeon modulare";
        public const string LayoutName="Pianta approvata 18 novembre - A R";
        private const string Art="Assets/Art/Environment/Chapter01/Veins";
        private const string Prefabs="Assets/Prefabs/Environment/Chapter01/Veins";
        private const string Data="Assets/GameData/Story/Chapter01/VeinsDungeon";
        [Serializable] public sealed class Model {public string name;public float[] origin;}
        [Serializable] public sealed class Tile {public float x,y,width,height,floor,bed,yLevel;public float[] heights;public string water,covered;}
        [Serializable] public sealed class WaterZone {public string id;public Tile[] tiles;}
        [Serializable] public sealed class Barrier {public float[] a,b;public float floor;public string zone;public bool stairEntry;}
        [Serializable] public sealed class Room {public string id,level,name;public float[] box,at;}
        [Serializable] public sealed class CommandDefinition {public string id,mount,wall;public float[] at;}
        [Serializable] public sealed class GateDefinition {public string id,kind;public float[] a,b;}
        [Serializable] public sealed class Chest {public string id;public float[] at;}
        [Serializable] public sealed class Bridge {public string id;public float[] box;}
        [Serializable] public sealed class Plan {public Room[] rooms;public CommandDefinition[] commands;public GateDefinition[] gates;public Chest[] chests;public Bridge[] bridges;}
        [Serializable] public sealed class Manifest {public int revision,surfaceRevision;public Model[] models;public Tile[] ground;public WaterZone[] water;public Barrier[] barriers;public Plan plan;}
        private static Manifest layout;
        private static Transform artRoot,logicRoot;
        private static readonly Dictionary<string,List<Renderer>> waterByZone=new Dictionary<string,List<Renderer>>();
        private static readonly Dictionary<string,List<Collider>> entryBarriers=new Dictionary<string,List<Collider>>();
        public static Manifest ReadLayout()=>layout=JsonUtility.FromJson<Manifest>(File.ReadAllText(Art+"/ApprovedLayout.json"));
        public static Vector3 At(float x,float y,float? floor=null)=>new Vector3(x-45.5f,floor??Height(x,y),133.5f-y);
        public static float Height(float x,float y)
        {
            if((x>=76&&x<102&&y>=98&&y<102)||(x>=76&&x<80&&y>=100&&y<110))
            {float d=y>102?22+y-102:Mathf.Clamp(102-x,0,22);return -4.5f+3*d/30;}
            if(y<20&&x>98)return -9.3f;
            var r=layout?.plan.rooms.FirstOrDefault(v=>Inside(v.box,x,y));
            if(r!=null)return r.level=="arrivo"?0:r.level=="D"?-1.5f:r.level=="I"?-3:-4.5f;
            if(x<34&&y>=121||(x>=10&&x<18&&y>=91&&y<194)||x<10)return 0;
            if(x>=34&&x<39&&y>=134&&y<=142)return -(x-34)*1.5f/5;
            if(x>=94&&x<100&&y>=134&&y<=142)return -1.5f-(x-94)*1.5f/6;
            if(x>=128&&y>=100)return y<106?-4.5f:y<111?-4.5f+(y-106)*1.5f/5:-3;
            if(x>=124&&y>=134)return -3;
            if(y<106&&x>=92||x>=108&&x<=116&&y<118)return -4.5f;
            return -1.5f;
        }
        private static bool Inside(float[] b,float x,float y)=>x>=b[0]&&x<b[0]+b[2]&&y>=b[1]&&y<b[1]+b[3];
        private static Transform Group(Transform parent,string name,Vector3 p)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=p;return t;}
        private static void Set(Object target,string field,Object value){var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);}
        private static void Set(Object target,string field,bool value){var s=new SerializedObject(target);s.FindProperty(field).boolValue=value;s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);}
        private static Transform Native(Transform parent,string name,Vector3 p,float yaw=0)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/"+name+".prefab");
            if(prefab==null)throw new InvalidOperationException("Missing canonical prefab "+name);
            var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;t.SetParent(parent,true);t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));return t;
        }
        private static void ImportModels()
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
            foreach(var entry in layout.models.Concat(new[]{new Model{name="VeinsLamp"}}))ImportModel(entry.name,material);
        }
        private static void ImportModel(string name,Material material,bool addColliders=true)
        {
                string asset=Art+"/Exports/"+name+".obj";AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport);
                var importer=(ModelImporter)AssetImporter.GetAtPath(asset);importer.globalScale=1;importer.importAnimation=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;importer.isReadable=true;importer.SaveAndReimport();
                var root=new GameObject(name);
                try{
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(asset));model.transform.SetParent(root.transform,false);model.transform.localScale=new Vector3(-1,1,1);
                    foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();
                    if(addColliders)foreach(var m in model.GetComponentsInChildren<MeshFilter>())m.gameObject.AddComponent<MeshCollider>().sharedMesh=m.sharedMesh;
                    PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"/"+name+".prefab");
                }finally{Object.DestroyImmediate(root);}
        }
        private static void Geometry(Transform parent)
        {
            artRoot=Group(parent,LayoutName,Vector3.zero);
            foreach(var model in layout.models)Native(artRoot,model.name,new Vector3(model.origin[0],model.origin[1],model.origin[2]));
            WaterGeometry();CreateBarriers();
        }
        private static void WaterGeometry()
        {
            var waterMaterial=AssetDatabase.LoadAssetAtPath<Material>(Data+"/ChannelWater.mat");
            waterByZone.Clear();
            foreach(var zone in layout.water){
                var t=artRoot.Find("Acqua - "+zone.id)??Group(artRoot,"Acqua - "+zone.id,Vector3.zero);var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
                foreach(var tile in zone.tiles){int start=v.Count,k=0;foreach(var q in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up}){float x=tile.x+q.x*tile.width,y=tile.y+q.y*tile.height;v.Add(At(x,y,tile.heights!=null&&tile.heights.Length==4?tile.heights[k]:tile.yLevel));uv.Add(new Vector2(x*.2f,y*.2f));k++;}triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}
                var mesh=new Mesh{name="ApprovedWater_"+zone.id};if(v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                string asset=Data+"/ApprovedWater_"+zone.id+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(previous==null)AssetDatabase.CreateAsset(mesh,asset);else{EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);mesh=previous;}
                t.gameObject.layer=4;(t.GetComponent<MeshFilter>()??t.gameObject.AddComponent<MeshFilter>()).sharedMesh=mesh;
                var renderer=t.GetComponent<MeshRenderer>()??t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=waterMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;
                waterByZone[zone.id]=new List<Renderer>{renderer};
            }
            OutletWaterGeometry();
        }
        private static void CreateBarriers()
        {
            entryBarriers.Clear();
            var barrierRoot=Group(artRoot,"Anticaduta dei canali e delle vasche",Vector3.zero);
            foreach(var b in layout.barriers){Vector3 a=At(b.a[0],b.a[1],b.floor),z=At(b.b[0],b.b[1],b.floor);var t=Group(barrierRoot,"Bordo sicuro "+b.zone,(a+z)/2+Vector3.up);
                // Physical safety edges are not visible obstructions for the camera or interaction rays.
                t.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
                var box=t.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(Mathf.Abs(a.x-z.x)+.08f,2.4f,Mathf.Abs(a.z-z.z)+.08f);t.gameObject.AddComponent<MapSightSurface>();
                if(b.stairEntry){if(!entryBarriers.ContainsKey(b.zone))entryBarriers[b.zone]=new List<Collider>();entryBarriers[b.zone].Add(box);}
            }
        }
    }
}
