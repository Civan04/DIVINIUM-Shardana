using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsDungeonBuilder
    {
        public const string ScenePath="Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity";
        public const string RootName="Vene di Atlantide - dungeon modulare";
        public const string Data="Assets/GameData/Story/Chapter01/VeinsDungeon";
        public const string Art="Assets/Art/Environment/Chapter01/Veins";
        public const string Prefabs="Assets/Prefabs/Environment/Chapter01/Veins";
        public static readonly string[] Models={"VeinsWall4","VeinsArch4","VeinsPier","VeinsBank4","VeinsBridge4",
            "VeinsStair1_5","VeinsCounterweight","VeinsParatia4","VeinsConsole","VeinsChestBase","VeinsChestLid",
            "VeinsLamp","VeinsDamCrown","VeinsDebris","VeinsChannel4","VeinsSupportBeam","VeinsBeamCradle"};
        public sealed class Region
        {
            public string id; public Rect rect; public float y,end; public int slope; public bool bridge;
            public Region(string key,float x0,float z0,float x1,float z1,float floor,float finish=float.NaN,int axis=0,bool deck=false)
            {id=key;rect=Rect.MinMaxRect(x0,z0,x1,z1);y=floor;end=float.IsNaN(finish)?floor:finish;slope=axis;bridge=deck;}
            public float Height(float x,float z) => slope==0 ? y : Mathf.Lerp(y,end,
                Mathf.InverseLerp(slope==1?rect.xMin:rect.yMin,slope==1?rect.xMax:rect.yMax,slope==1?x:z));
        }
        public static readonly Region[] Regions={
            new Region("A",-45,-48,-31,-36,0),new Region("AB",-40,-36,-36,-30,0),
            new Region("B",-47,-30,-29,-18,0),new Region("BC",-29,-24,-23,-20,0,-1.5f,1),
            new Region("C",-23,-23,-11,-13,-1.5f),new Region("CD1",-11,-20,0,-16,-1.5f),new Region("CD2",-4,-16,0,-10,-1.5f),
            new Region("D",-6,-10,22,14,-1.5f),new Region("D_bridge",-6,0,22,4,-1.5f,deck:true),
            new Region("DE",-18,2,-6,6,-3,-1.5f,1),new Region("E",-31,1,-17,11,-3),
            new Region("EF",-26,11,-22,19,-3),new Region("F",-30,19,-18,29,-3),
            new Region("FD1",-18,20,2,24,-3),new Region("FD2",-2,14,2,20,-1.5f,-3,2),
            new Region("DG",6,-21,10,-10,-3,-1.5f,2),new Region("G",2,-31,14,-21,-3),
            new Region("G_bed",4,-29,12,-24,-3.8f),new Region("G_steps",6,-24,10,-22,-3.8f,-3,2),
            new Region("DH1",22,-8,30,-4,-1.5f),new Region("DH2",28,-14,32,-4,-1.5f),new Region("H",26,-18,34,-10,-1.5f),
            new Region("DS1",14,14,18,20,-1.5f,0,2),new Region("S",12,20,20,26,0),
            new Region("DI",22,6,28,10,-1.5f),new Region("I",28,-2,52,10,-1.5f),
            new Region("IJ",48,10,52,16,-1.5f,0,2),new Region("IJ2",48,16,52,20,0),new Region("J",44,20,56,28,0),
            new Region("JK",34,22,44,26,0),new Region("K",26,20,34,28,0),
            new Region("KD1",28,14,32,20,-1.5f,0,2),new Region("KD2",20,12,32,16,-1.5f),
            new Region("JL",48,28,52,31,0),new Region("L",44,31,56,41,0),
            new Region("LM",48,40,64,44,0),new Region("M",59,40,69,48,0),
            new Region("LN",48,43,52,49,0,-1.5f,2),new Region("N",28,49,52,69,-1.5f),
            new Region("O",24,49,28,69,-1.5f),new Region("OP1",34,69,38,76,-1.5f),
            new Region("OP2",-2,72,38,76,-1.5f),new Region("OP3",-2,66,2,72,-1.5f),
            new Region("P",-9,54,5,66,-1.5f),new Region("PQ",-15,58,-9,62,-3,-1.5f,1),
            new Region("Q",-37,55,-15,69,-3),new Region("QR",-34,69,-30,84,-3)
        };
        public static readonly Rect[] Pools={Rect.MinMaxRect(2,-4,16,8),Rect.MinMaxRect(-29,4,-21,8),
            Rect.MinMaxRect(32,-2,48,6),Rect.MinMaxRect(28,53,52,65)};
        public static bool GroundAt(float x,float z,out float height)
        {
            var matching=Regions.Where(r=>r.rect.Contains(new Vector2(x,z))).ToArray();
            height=matching.Length==0 ? 0 : matching.Last().Height(x,z);
            if(matching.Length==0)return false;
            return !Pools.Any(r=>r.Contains(new Vector2(x,z)))||matching.Any(r=>r.bridge);
        }
        private static void EnsureFolder(string path)
        { string current="Assets";foreach(string part in path.Split('/').Skip(1)){string next=current+"/"+part;if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,part);current=next;} }
        private static T Require<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: "+path);
        private static T Get<T>(string path) where T:ScriptableObject
        {var a=AssetDatabase.LoadAssetAtPath<T>(path);if(a!=null)return a;EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\','/'));a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);return a;}
        private static Transform Group(Transform parent,string name,Vector3 position=default)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;}
        private static Transform Place(Transform parent,string name,Vector3 position,float yaw=0,Vector3? scale=null)
        {
            var t=((GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Prefabs+"/"+name+".prefab"))).transform;
            t.SetParent(parent,false);t.localPosition=position;t.localRotation=Quaternion.Euler(0,yaw,0);if(scale.HasValue)t.localScale=scale.Value;
            if(name=="VeinsArch4"||name=="VeinsPier"||name=="VeinsCounterweight"||name=="VeinsDebris")
                foreach(var filter in t.GetComponentsInChildren<MeshFilter>())filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            return t;
        }
        private static BoxCollider Box(Transform parent,string name,Vector3 position,Vector3 size,bool trigger=false)
        {var t=Group(parent,name,position);var c=t.gameObject.AddComponent<BoxCollider>();c.size=size;c.isTrigger=trigger;return c;}
        private static void Set(Object obj,string field,Object value)
        {var data=new SerializedObject(obj);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
        private static void ImportModels()
        {
            EnsureFolder(Prefabs);EnsureFolder(Data);
            var stone=Require<Material>(ChapterOneCellsArtBuilder.Folder+"/VeinsMossStone.mat");
            foreach(string name in Models)
            {
                string path=Art+"/Exports/"+name+".obj";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.globalScale=1;importer.materialImportMode=ModelImporterMaterialImportMode.None;
                importer.importAnimation=false;importer.importNormals=ModelImporterNormals.Import;importer.isReadable=true;importer.SaveAndReimport();
                if(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/"+name+".prefab")!=null)continue;
                var prefab=new GameObject(name);
                try
                {
                    var mesh=(GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(path));mesh.transform.SetParent(prefab.transform,false);
                    foreach(var r in mesh.GetComponentsInChildren<Renderer>())r.sharedMaterials=Enumerable.Repeat(stone,r.sharedMaterials.Length).ToArray();
                    PrefabUtility.SaveAsPrefabAsset(prefab,Prefabs+"/"+name+".prefab");
                }
                finally {Object.DestroyImmediate(prefab);}
            }
        }
        private static Material CreateWater()
        {
            const string shaderPath="Assets/ThirdParty/InteractiveStylizedWater/Assets/Shaders/StylizedWater.shadergraph";
            var shader=Require<Shader>(shaderPath);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Data+"/VeinsStylizedWater.mat");
            var upstream=Require<Material>("Assets/ThirdParty/InteractiveStylizedWater/Assets/Materials/M_StylizedWater.mat");
            if(material==null){material=new Material(upstream);AssetDatabase.CreateAsset(material,Data+"/VeinsStylizedWater.mat");}
            else material.CopyPropertiesFromMaterial(upstream);
            material.SetColor("_ShallowWater",new Color(.10f,.28f,.22f,.78f));material.SetColor("_DeepWater",new Color(.025f,.10f,.09f,.90f));
            material.SetColor("_FoamColor",new Color(.43f,.58f,.42f,.65f));
            material.SetFloat("_WaveAmplitude",.035f);material.SetFloat("_WaveFrequency",.8f);material.SetFloat("_WaveSpeed",.35f);
            material.SetFloat("_NormalStrength",.04f);material.SetFloat("_RefractionStrength",.004f);material.SetFloat("_FoamAmount",8);
            material.SetFloat("_Shineness",.15f);
            material.SetFloat("_WaterDepth",2.5f);material.SetFloat("_MovementSpeed",.04f);EditorUtility.SetDirty(material);return material;
        }
        private static Transform Water(Transform parent,string name,Vector3 position,Vector2 size,Material material)
        {
            var t=Group(parent,name,position);var mesh=Quad(size.x,size.y);
            if(name.StartsWith("Fondo"))mesh.uv=new[]{new Vector2(8f/256,248f/256),new Vector2(8f/256,216f/256),
                new Vector2(40f/256,216f/256),new Vector2(40f/256,248f/256)};
            string path=Data+"/"+name.Replace(' ','_')+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);}
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;return t;
        }
        private static Mesh Quad(float width,float depth)
        {
            var m=new Mesh();m.vertices=new[]{new Vector3(-width/2,0,-depth/2),new Vector3(-width/2,0,depth/2),new Vector3(width/2,0,depth/2),new Vector3(width/2,0,-depth/2)};
            m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static void BattleSurroundings(Transform parent)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int x=-40;x<40;x++)for(int z=-40;z<40;z++)
            {
                if(x>=-14&&x<14&&z>=3&&z<11)continue;
                int start=vertices.Count;
                foreach(var p in new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)})
                {vertices.Add(new Vector3(x+p.x,-.06f,z+p.y));uv.Add(new Vector2((8+p.x*32)/256,1-(8+p.y*32)/256));}
                triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var mesh=new Mesh{name="Vene - pavimento dello scenario",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=Data+"/BattleWalkways.asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(previous==null)AssetDatabase.CreateAsset(mesh,path);
            else{EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);mesh=previous;EditorUtility.SetDirty(mesh);}
            var floor=Group(parent,"Banchine continue fuori inquadratura");floor.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            floor.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Require<Material>(ChapterOneCellsArtBuilder.Folder+"/VeinsMossStone.mat");
            for(int x=-40;x<=40;x+=4)Place(parent,"VeinsWall4",new Vector3(x,-.1f,16),scale:new Vector3(1,5,1));
        }
        private static void Geometry(Transform root,Material water)
        {
            var floor=Group(root,"00 - Banchine e collegamenti asciutti");
            var cells=new Dictionary<Vector2Int,float>();
            var vertices=new List<Vector3>();var uvs=new List<Vector2>();var triangles=new List<int>();
            for(int x=-48;x<70;x++)for(int z=-49;z<84;z++)
            {
                if(!GroundAt(x+.5f,z+.5f,out float h))continue;
                cells.Add(new Vector2Int(x,z),h);int start=vertices.Count;
                var region=Regions.Last(r=>r.rect.Contains(new Vector2(x+.5f,z+.5f)));
                foreach(var v in new[]{new Vector2(x,z),new Vector2(x,z+1),new Vector2(x+1,z+1),new Vector2(x+1,z)})
                {vertices.Add(new Vector3(v.x,region.Height(v.x,v.y),v.y));uvs.Add(new Vector2((8+(v.x-x)*32)/256,1-(8+(v.y-z)*32)/256));}
                triangles.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var mesh=new Mesh {name="Vene - rete asciutta",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var previous=AssetDatabase.LoadAssetAtPath<Mesh>(Data+"/DryWalkways.asset");
            if(previous==null)AssetDatabase.CreateAsset(mesh,Data+"/DryWalkways.asset");
            else {EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);mesh=previous;EditorUtility.SetDirty(mesh);}
            floor.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;floor.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Require<Material>(ChapterOneCellsArtBuilder.Folder+"/VeinsMossStone.mat");
            floor.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            var edges=Group(root,"01 - Pareti, sponde e archi");
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up};
            foreach(var cell in cells)
                foreach(var d in directions)
                {
                    if(cells.ContainsKey(cell.Key+d))continue;
                    Vector3 p=new Vector3(cell.Key.x+.5f+d.x*.5f,cell.Value,cell.Key.y+.5f+d.y*.5f);
                    bool basin=Pools.Any(b=>b.Contains(new Vector2(p.x+d.x*.5f,p.z+d.y*.5f)));
                    float height=basin ? .7f : d.y<0 ? 1.4f : 3.25f;
                    var wall=Place(edges,basin?"VeinsBank4":"VeinsWall4",p,d.x!=0?90:0,new Vector3(.25f,basin?1:height/3.25f,1));
                    float localHeight=basin?.7f:3.25f;
                    var c=wall.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*(localHeight/2);c.size=new Vector3(4,localHeight,.6f);
                }
            foreach(var r in Regions.Where(r=>r.slope!=0 && (r.rect.width==6||r.rect.height==6)))
            {
                bool x=r.slope==1;bool rising=r.end>r.y;float yaw=x?(rising?90:-90):(rising?0:180);
                Vector3 low=new Vector3(x?(rising?r.rect.xMin:r.rect.xMax):r.rect.center.x,Mathf.Max(r.y,r.end),x?r.rect.center.y:(rising?r.rect.yMin:r.rect.yMax));
                Place(edges,"VeinsStair1_5",low,yaw);
            }
            foreach(var r in Regions.Where(r=>r.id.Length==1))
            {
                var center=r.rect.center;var p=new Vector3(center.x,r.y,center.y);
                if(r.id!="D" && r.id!="N" && r.id!="Q")Place(edges,"VeinsArch4",p+Vector3.forward*2);
                Lamp(edges,p+new Vector3(-2,0,2),new Color(.94f,.72f,.40f),5,8);
            }
            for(int x=0;x<=16;x+=8)for(int z=-6;z<=10;z+=16)Place(edges,"VeinsPier",new Vector3(x,-1.5f,z));
            foreach(float z in new[]{-8,2,12})Place(edges,"VeinsArch4",new Vector3(-3.7f,-1.5f,z));
            foreach(float x in new[]{32,40,48})Place(edges,"VeinsCounterweight",new Vector3(x,-2.4f,0));
            Place(edges,"VeinsDebris",new Vector3(45,-2.3f,57));Place(edges,"VeinsDebris",new Vector3(37,-2.3f,60));
            foreach(float x in new[]{-34,-26,-18}){Place(edges,"VeinsDamCrown",new Vector3(x,.5f,68));Place(edges,"VeinsPier",new Vector3(x,-3,66));}
            Water(root,"Acqua Collettore",new Vector3(9,-2.05f,2),new Vector2(14,12),water);
            Water(root,"Acqua Colonia",new Vector3(-25,-3.35f,6),new Vector2(8,4),water);
            Water(root,"Acqua Galleria",new Vector3(40,-2.0f,2),new Vector2(16,8),water);
            Water(root,"Acqua Nodo",new Vector3(40,-2.1f,59),new Vector2(24,12),water);
            foreach(var pool in Pools)
            {
                float y=pool.xMin<0?-4.2f:-3.4f;
                var bed=Water(root,"Fondo "+pool.xMin+" "+pool.yMin,new Vector3(pool.center.x,y,pool.center.y),pool.size,
                    Require<Material>(ChapterOneCellsArtBuilder.Folder+"/VeinsMossStone.mat"));
                bed.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.On;
            }
        }
        private static void Lamp(Transform root,Vector3 position,Color color,float intensity,float range)
        {
            Place(root,"VeinsLamp",position);var node=Group(root,"Luce di servizio",position+Vector3.up*1.7f);
            var light=node.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
        }
    }
}
