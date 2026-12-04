using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisLandmarkBuilder
    {
        public const string Art="Assets/Art/Environment/Atlantis";
        public const string Prefabs="Assets/Prefabs/Environment/Atlantis";
        public const string Landmark=Prefabs+"/AtlantisLandmark.prefab";
        public const float StudyScale=.55f;
        [Serializable] public sealed class BridgeEnd {public string name;public float x,z,dx,dz;}
        [Serializable] public sealed class Manifest {public BridgeEnd[] bridgeEnds;public bool nativeReload,closedOrientedParts;}

        public static void Build()
        {
            Directory.CreateDirectory(Art+"/Unity");Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/AtlantisPalette.png");
            if(texture==null)throw new InvalidDataException("Build the canonical Blockbench sources first.");
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="AtlantisPalette"};
            material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",Color.white);
            material.SetFloat("_Metallic",.05f);material.SetFloat("_Smoothness",.18f);
            material.enableInstancing=true;material=Save(material,"AtlantisPalette.mat");
            foreach(string name in new[]{"AtlantisLandmark","AtlantisCauseway","AtlantisCausewayJoint"})BuildPrefab(name,material);
            AssetDatabase.SaveAssets();
        }
        private static T Save<T>(T value,string name)where T:Object
        {
            string path=Art+"/Unity/"+name;var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(old==null){AssetDatabase.CreateAsset(value,path);return value;}
            EditorUtility.CopySerialized(value,old);Object.DestroyImmediate(value);EditorUtility.SetDirty(old);return old;
        }
        private static void BuildPrefab(string name,Material material)
        {
            string path=Art+"/Exports/"+name+".obj";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;
            importer.isReadable=true;importer.SaveAndReimport();
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var root=new GameObject(name);
            try{
                var filters=model.GetComponentsInChildren<MeshFilter>();
                if(filters.Length==0)throw new InvalidDataException("Missing native geometry: "+name);
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(filters.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=model.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);
                mesh.RecalculateBounds();mesh=Save(mesh,name+"_LOD0.asset");
                var geo=new GameObject("Geometria nativa",typeof(MeshFilter),typeof(MeshRenderer));geo.transform.SetParent(root.transform,false);
                geo.transform.localScale=new Vector3(-1,1,1);
                geo.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=geo.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
                AssetDatabase.DeleteAsset(Art+"/Unity/"+name+"_LOD1.asset");
                PrefabUtility.SaveAsPrefabAsset(root,Prefabs+"/"+name+".prefab");
            }finally{Object.DestroyImmediate(model);Object.DestroyImmediate(root);}
        }
        public static Transform PlaceStudy(Transform parent,CrossroadsStudyBuilder.Layout data)
        {
            var root=new GameObject("Atlantide - modello 3D dall'artwork").transform;root.SetParent(parent,false);
            root.position=data.atlantide.Position;root.localScale=Vector3.one*StudyScale;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Landmark));model.transform.SetParent(root,false);
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Art+"/Landmark.json"));
            foreach(var end in manifest.bridgeEnds)ExtendBridge(root,data,end);
            return root;
        }
        private static void ExtendBridge(Transform root,CrossroadsStudyBuilder.Layout data,BridgeEnd end)
        {
            var localStart=new Vector3(end.x,0,end.z);var start=root.TransformPoint(localStart);
            var bearing=new Vector3(end.dx,0,end.dz).normalized;
            var boundary=CrossroadsStudyBuilder.ReadDressing().boundary;
            Vector3 goal=default;float best=float.PositiveInfinity;
            for(int degrees=-75;degrees<=75;degrees+=5)for(float distance=2;distance<=90;distance+=1){
                var p=start+Quaternion.Euler(0,degrees,0)*bearing*distance;
                if(CrossroadsStudyBuilder.Inside(boundary,p))continue;
                if(CrossroadsStudyBuilder.LandscapeHeight(data,p.x,p.z)<.7f)continue;
                if(new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}.Any(v=>CrossroadsStudyBuilder.LandscapeHeight(data,p.x+v.x,p.z+v.z)<.55f))continue;
                float cost=distance+Mathf.Abs(degrees)*.14f;
                if(cost<best){best=cost;goal=p;}break;
            }
            if(!float.IsFinite(best))throw new InvalidDataException("No dry bridge landing: "+end.name);
            var direction=(goal-start).normalized;float length=Vector3.Distance(start,goal);
            int count=Mathf.CeilToInt(length/(3.3f*StudyScale));float span=length/count;
            var group=new GameObject("Raccordo a terra - "+end.name).transform;group.SetParent(root,false);
            var bay=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/AtlantisCauseway.prefab");
            for(int i=0;i<count;i++){
                var go=(GameObject)PrefabUtility.InstantiatePrefab(bay);go.transform.SetParent(group,false);
                go.transform.position=start+direction*(span*i);go.transform.rotation=Quaternion.LookRotation(direction);
                go.transform.localScale=new Vector3(1,1,span/(3.3f*StudyScale));
            }
            var joint=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/AtlantisCausewayJoint.prefab"));
            joint.transform.SetParent(group,false);joint.transform.position=start;
            group.name+=" - approdo asciutto";
        }
    }
}
