using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class CrossroadsStudyBuilder
    {
        private static void BuildVegetation(Transform player)
        {
            var grassShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/ThirdParty/InteractiveGrass/Shaders/Grass.shadergraph");
            var leafShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/ThirdParty/StylizedTrees/Shaders/Leaves.shadergraph");
            if(grassShader==null||leafShader==null)throw new InvalidOperationException("Missing selected vegetation Shader Graphs.");
            var grassMaterial=new Material(grassShader);grassMaterial.SetColor("_Top_Color",new Color(.56f,.61f,.36f));grassMaterial.SetColor("_Bottom_Color",new Color(.23f,.32f,.21f));
            grassMaterial.SetFloat("_Wind_Strength",.08f);grassMaterial.SetFloat("_Wind_Speed",.6f);grassMaterial.SetFloat("_Interaction_Radius",1.1f);grassMaterial.SetFloat("_Interaction_Strength",.28f);grassMaterial.enableInstancing=true;
            grassMaterial=SaveAsset(grassMaterial,"CoastalGrass.mat");
            var leafMaterial=new Material(leafShader);leafMaterial.SetColor("_Inner_Color",new Color(.12f,.20f,.14f));leafMaterial.SetColor("_Outer_Color",new Color(.24f,.32f,.19f));leafMaterial.SetFloat("_Inner_Color_Amount",.7f);
            leafMaterial.SetTexture("_Opacity_Mask",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/StylizedTrees/Textures/T_Leaf_01_Mask.png"));
            leafMaterial.SetFloat("_Wind_Strength",.035f);leafMaterial.SetFloat("_Wind_Speed",.6f);leafMaterial.enableInstancing=true;leafMaterial=SaveAsset(leafMaterial,"CoastalLeaves.mat");
            var trunk=Lit("CoastalTrunk",new Color(.46f,.44f,.34f),AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/StylizedTrees/Textures/T_Trunk_BaseColor.png"));trunk.SetTextureScale("_BaseMap",Vector2.one);trunk.enableInstancing=true;EditorUtility.SetDirty(trunk);
            var root=new GameObject("Boschi approvati - alberi a scala dei personaggi").transform;root.SetParent(terrainRoot,false);
            var grass=new List<Renderer>();var leaves=new List<Renderer>();
            string sourcePath="Assets/ThirdParty/InteractiveGrass/Models/Grass.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(sourcePath);importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<Mesh>().OrderByDescending(m=>m.vertexCount).First();
            var vertices=source.vertices;var normals=source.normals;var uvs=source.uv;var colors=source.colors;
            var random=new System.Random(271126);var positions=new List<Vector3>();
            for(int attempt=0;attempt<7000&&positions.Count<640;attempt++){
                var p=new Vector3(-76+(float)random.NextDouble()*206,0,-68+(float)random.NextDouble()*142);
                if(Height(layout,p.x,p.z)<.6f||PathDistance(p)<2.5f||NearHouse(p))continue;
                positions.Add(OnGround(p));
            }
            for(int chunk=0;chunk<(positions.Count+15)/16;chunk++){
                var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var color=new List<Color>();var triangles=new List<int>();
                foreach(var p in positions.Skip(chunk*16).Take(16)){
                    float scale=(.3f+(float)random.NextDouble()*.3f)/Mathf.Max(.01f,source.bounds.size.y);
                    var rotate=Quaternion.Euler(0,(float)random.NextDouble()*360,0);int first=v.Count;
                    for(int i=0;i<vertices.Length;i++){
                        v.Add(p+rotate*((vertices[i]-Vector3.up*source.bounds.min.y)*scale));
                        n.Add(normals.Length==vertices.Length?rotate*normals[i]:Vector3.up);uv.Add(uvs.Length==vertices.Length?uvs[i]:Vector2.zero);
                        color.Add(colors.Length==vertices.Length?colors[i]:new Color(Mathf.InverseLerp(source.bounds.min.y,source.bounds.max.y,vertices[i].y),0,0,1));
                    }
                    triangles.AddRange(source.triangles.Select(t=>first+t));
                }
                var mesh=new Mesh{name="Grass source clusters "+chunk,indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetColors(color);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                mesh=SaveAsset(mesh,"CoastalGrass"+chunk+".asset");var renderer=Surface("Erba interattiva "+chunk,mesh,new[]{grassMaterial},root);renderer.shadowCastingMode=ShadowCastingMode.Off;grass.Add(renderer);
            }
            BuildScenicTrees(root,trunk,leafMaterial,leaves);
            ForestTrees(root,trunk,leafMaterial,leaves);
            root.gameObject.AddComponent<CoastalVegetationMotion>().Configure(player,grass.ToArray(),leaves.ToArray());
            Debug.Log("COASTAL VEGETATION: "+positions.Count+" source grass clumps in "+grass.Count+" combined batches; "+root.GetComponentsInChildren<LODGroup>().Length+" full-size trees in the approved forest masses; no miniature tree shrubs.");
        }
        private static bool NearHouse(Vector3 p)
        {
            var d=layout.points.Single(n=>n.id=="D").Position;
            return new[]{Vector3.zero,new Vector3(4,0,12),new Vector3(8,0,-12)}.Any(offset=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(d.x+offset.x,d.z+offset.z))<7);
        }
        public static float PathDistance(Vector3 p)
        {
            float result=float.PositiveInfinity;
            foreach(var route in layout.routes)for(int i=1;i<route.points.Length;i++){
                var a=route.points[i-1].Position;var b=route.points[i].Position;var delta=b-a;
                result=Mathf.Min(result,Vector3.Distance(new Vector3(p.x,0,p.z),a+delta*Mathf.Clamp01(Vector3.Dot(p-a,delta)/delta.sqrMagnitude)));
            }
            return result;
        }
    }
}
