using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyBuilder
    {
        private static Material GroundMaterial()
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"/CoastalGround.shader");
            if(shader==null)throw new InvalidOperationException("Missing coastal ground shader.");
            var material=new Material(shader);
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/InteractiveGrass/Textures/T_Terrain_BaseColor.png"));
            return SaveAsset(material,"CoastalGround.mat");
        }
        private static Color GroundWeights(Vector3 p)
        {
            float path=SurfacePathDistance(p),edge=Mathf.PerlinNoise(p.x*.32f+50,p.z*.32f+50)*.42f;
            float road=1-SmoothRange(.65f+edge,1.75f+edge,path);
            float shore=1-SmoothRange(.1f,.82f,p.y);
            var g=layout.grid;
            if(p.x>=g.x&&p.x<=g.x+g.columns&&p.z>=g.z&&p.z<=g.z+g.rows){
                int c=Mathf.Clamp(Mathf.RoundToInt(p.x-g.x),0,g.columns),r=Mathf.Clamp(Mathf.RoundToInt(p.z-g.z),0,g.rows);
                if(layout.surfaces[r*(g.columns+1)+c]==1)shore=Mathf.Max(shore,.8f);
            }
            float patch=SmoothRange(.2f,.8f,Mathf.PerlinNoise(p.x*.055f+200,p.z*.055f+200));
            return new Color(road,shore,patch,1);
        }
        private static float SmoothRange(float min,float max,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(min,max,value));
        private static float SurfacePathDistance(Vector3 p)
        {
            float result=PathDistance(p);
            foreach(var route in layout.routes.Where(r=>r.id!="riva_case")){
                var a=route.points[route.points.Length-1].Position;
                var direction=(a-route.points[route.points.Length-2].Position).normalized;
                float along=Mathf.Clamp(Vector3.Dot(p-a,direction),0,400);
                result=Mathf.Min(result,Vector2.Distance(new Vector2(p.x,p.z),new Vector2(a.x+direction.x*along,a.z+direction.z*along)));
            }
            return result;
        }
        public static float LandscapeHeight(Layout data,float x,float z)
        {
            var s=data.surroundings;
            if(x>=data.grid.x&&x<=data.grid.x+data.grid.columns&&z>=data.grid.z&&z<=data.grid.z+data.grid.rows)return Height(data,x,z);
            int c=Array.BinarySearch(s.x,x);
            if(c<0)c=~c-1;c=Mathf.Clamp(c,0,s.x.Length-2);
            int r=Array.BinarySearch(s.z,z);if(r<0)r=~r-1;r=Mathf.Clamp(r,0,s.z.Length-2);
            int i=r*s.x.Length+c;float u=Mathf.InverseLerp(s.x[c],s.x[c+1],x),v=Mathf.InverseLerp(s.z[r],s.z[r+1],z);
            return Mathf.Lerp(Mathf.Lerp(s.heights[i],s.heights[i+1],u),Mathf.Lerp(s.heights[i+s.x.Length],s.heights[i+s.x.Length+1],u),v);
        }
        private static void BuildSurroundings()
        {
            var s=layout.surroundings;if(s==null||s.heights.Length!=s.x.Length*s.z.Length)throw new InvalidOperationException("Regenerate the geographic surroundings first.");
            var vertices=new Vector3[s.heights.Length];var colors=new Color[vertices.Length];var triangles=new List<int>();var g=layout.grid;
            for(int r=0;r<s.z.Length;r++)for(int c=0;c<s.x.Length;c++){
                int i=r*s.x.Length+c;vertices[i]=new Vector3(s.x[c],ScenicHeight(layout,s.x[c],s.z[r]),s.z[r]);colors[i]=GroundWeights(vertices[i]);
                if(r==s.z.Length-1||c==s.x.Length-1)continue;
                if(s.x[c]>=g.x&&s.x[c+1]<=g.x+g.columns&&s.z[r]>=g.z&&s.z[r+1]<=g.z+g.rows)continue;
                int next=i+s.x.Length;triangles.AddRange(new[]{i,next,i+1,i+1,next,next+1});
            }
            var mesh=new Mesh{name="Geographic surroundings, visual only",indexFormat=IndexFormat.UInt32};mesh.vertices=vertices;mesh.colors=colors;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var normals=mesh.normals;var main=AssetDatabase.LoadAssetAtPath<Mesh>(Data+"/CoastalTerrain.asset");var mainNormals=main.normals;
            for(int r=0;r<s.z.Length;r++)for(int c=0;c<s.x.Length;c++){
                float x=s.x[c],z=s.z[r];
                if(x>=g.x&&x<=g.x+g.columns&&z>=g.z&&z<=g.z+g.rows&&(x==g.x||x==g.x+g.columns||z==g.z||z==g.z+g.rows))
                    normals[r*s.x.Length+c]=mainNormals[Mathf.RoundToInt(z-g.z)*(g.columns+1)+Mathf.RoundToInt(x-g.x)];
            }
            mesh.normals=normals;mesh=SaveAsset(mesh,"CoastalSurroundings.asset");
            Surface("Paesaggio esterno - non percorribile",mesh,new[]{AssetDatabase.LoadAssetAtPath<Material>(Data+"/CoastalGround.mat")});
        }
        private static void BuildCoastalDetails()
        {
            var root=new GameObject("Pietre costiere - fuori dai sentieri").transform;root.SetParent(terrainRoot,false);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/RubbleRock.prefab");
            var material=Lit("CoastalLimestone",new Color(.52f,.56f,.51f));material.enableInstancing=true;EditorUtility.SetDirty(material);
            var random=new System.Random(271127);int count=0;
            for(int attempt=0;attempt<3000&&count<85;attempt++){
                var p=new Vector3(-78+(float)random.NextDouble()*190,0,-66+(float)random.NextDouble()*140);
                p.y=Height(layout,p.x,p.z);if(p.y<.55f||PathDistance(p)<3.3f||NearHouse(p))continue;
                var stone=(GameObject)PrefabUtility.InstantiatePrefab(prefab);stone.name="Pietra costiera "+count++;stone.transform.SetParent(root,false);
                float size=.25f+(float)random.NextDouble()*.75f;
                stone.transform.SetPositionAndRotation(p,Quaternion.Euler(0,(float)random.NextDouble()*360,0));stone.transform.localScale=new Vector3(size*1.4f,size*.4f,size);
                foreach(var collider in stone.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);
                var renderers=stone.GetComponentsInChildren<MeshRenderer>();foreach(var renderer in renderers)renderer.sharedMaterial=material;
                var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                stone.transform.position+=Vector3.up*(p.y-bounds.min.y-.035f);
            }
        }
    }
}
