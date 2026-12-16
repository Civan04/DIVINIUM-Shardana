using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class TerritoryOptimizationBuilder
    {
        public const string Data = "Assets/Art/Environment/TerritoryStudy/Unity/Performance";
        public const string ForestRoot = "Boschi ottimizzati - geometria condivisa, collisioni conservate";
        [Serializable] private sealed class Report
        {
            public int convertedTrees, collidersBefore, collidersAfter, meshesWithLods;
            public List<string> lodAssets = new List<string>();
        }
        public static void Apply()
        {
            try
            {
                if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode required.");
                var scene = EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
                ConfigureScene(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        public static void ConfigureScene(Scene scene)
        {
            Directory.CreateDirectory(Data); AssetDatabase.Refresh();
            var report = new Report();
            Physics.SyncTransforms();
            var all = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            var before = all.SelectMany(t=>t.GetComponents<Collider>()).ToArray(); report.collidersBefore=before.Length;
            var originalBounds = before.ToDictionary(c=>c.GetInstanceID(),c=>c.bounds);
            var roots = all.Where(t=>t.name.StartsWith("Albero ",StringComparison.Ordinal) &&
                t.GetComponentsInChildren<MeshFilter>(true).Any(f=>AssetDatabase.GetAssetPath(f.sharedMesh).Contains("StylizedTrees/Models/Tree_01_LOD2"))).ToArray();
            if(roots.Length>0)
            {
                var parent = new GameObject(ForestRoot).transform;
                parent.SetParent(roots[0].root,false);
                var collisionRoot = new GameObject("Collisioni originali degli alberi").transform;collisionRoot.SetParent(parent,false);
                var template = roots[0];
                var parts=template.GetComponentsInChildren<MeshFilter>().Select(f=>new TerritoryForestRenderer.Part{
                    mesh=f.sharedMesh,material=f.GetComponent<MeshRenderer>().sharedMaterial,
                    local=template.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
                parts=CombineParts(parts,"OriginalForest");
                var transforms=roots.Select(t=>t.localToWorldMatrix).ToArray();
                foreach(var batch in transforms.GroupBy(m=>new Vector2Int(Mathf.FloorToInt(m.m03/64),Mathf.FloorToInt(m.m23/64))))
                {
                    var matrices=batch.ToArray();var group=new GameObject("Istanze "+batch.Key).AddComponent<TerritoryForestRenderer>();group.transform.SetParent(parent,false);
                    group.Configure(parts,matrices,new Vector3(matrices.Average(m=>m.m03),matrices.Average(m=>m.m13),matrices.Average(m=>m.m23)));
                }
                foreach(var root in roots)
                {
                    foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                    {
                        if(collider.transform==root)throw new InvalidDataException("Unexpected collider on source tree root.");
                        collider.transform.SetParent(collisionRoot,true);
                    }
                    Object.DestroyImmediate(root.gameObject);
                }
                report.convertedTrees=roots.Length;
            }
            var forests=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TerritoryForestRenderer>(true)).ToArray();
            foreach(var group in forests)
            {
                var parts=Read<TerritoryForestRenderer.Part[]>(group,"parts");
                string signature=string.Join(";",parts.Select(p=>{
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(p.mesh,out string guid,out long id);
                    return guid+":"+id+":"+AssetDatabase.GetAssetPath(p.material)+":"+JsonUtility.ToJson(p.local);
                }));
                var merged=parts.Length==1||parts.All(p=>AssetDatabase.GetAssetPath(p.mesh).StartsWith(Data,StringComparison.Ordinal))
                    ?parts:CombineParts(parts,"Shared_"+Hash128.Compute(signature));
                group.Configure(merged,Read<Matrix4x4[]>(group,"trees"),Read<Vector3>(group,"centre"));EditorUtility.SetDirty(group);
            }
            foreach(var motion in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CoastalVegetationMotion>(true)))
            {
                var data=new SerializedObject(motion);
                foreach(string field in new[]{"grass","leaves"})
                {
                    var array=data.FindProperty(field);var valid=Enumerable.Range(0,array.arraySize).Select(i=>array.GetArrayElementAtIndex(i).objectReferenceValue).Where(v=>v!=null).ToArray();
                    array.arraySize=valid.Length;for(int i=0;i<valid.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=valid[i];
                }
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var filters=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
            var meshes=filters.Select(f=>f.sharedMesh).Concat(forests.SelectMany(f=>{
                var array=new SerializedObject(f).FindProperty("parts");return Enumerable.Range(0,array.arraySize).Select(i=>(Mesh)array.GetArrayElementAtIndex(i).FindPropertyRelative("mesh").objectReferenceValue);
            })).Concat(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TerritoryGrassRenderer>(true)).Select(g=>(Mesh)new SerializedObject(g).FindProperty("mesh").objectReferenceValue)).Where(m=>m!=null).Distinct().ToArray();
            var imports=new HashSet<string>();
            foreach(var mesh in meshes)
            {
                string path=AssetDatabase.GetAssetPath(mesh);
                if(!path.StartsWith("Assets/Art/",StringComparison.Ordinal)&&!path.StartsWith("Assets/Prefabs/Environment/",StringComparison.Ordinal))continue;
                if(Enumerable.Range(0,mesh.subMeshCount).Sum(s=>(long)mesh.GetIndexCount(s))<768)continue;
                if(path.EndsWith(".asset",StringComparison.Ordinal))
                {
                    if(mesh.lodCount<=1){MeshLodUtility.GenerateMeshLods(mesh,4);EditorUtility.SetDirty(mesh);}
                    if(mesh.lodCount>1)report.lodAssets.Add(path);
                }
                else imports.Add(path);
            }
            foreach(var path in imports)
            {
                if(AssetImporter.GetAtPath(path) is not ModelImporter importer)continue;
                if(!importer.generateMeshLods){importer.generateMeshLods=true;importer.maximumMeshLod=3;importer.SaveAndReimport();}
                if(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Any(m=>m.lodCount>1))report.lodAssets.Add(path);
            }
            report.meshesWithLods=report.lodAssets.Count;
            Physics.SyncTransforms();
            var after=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Collider>(true)).ToArray();report.collidersAfter=after.Length;
            if(before.Length!=after.Length||after.Any(c=>!originalBounds.TryGetValue(c.GetInstanceID(),out var box)||Vector3.Distance(box.center,c.bounds.center)>.02f||Vector3.Distance(box.size,c.bounds.size)>.02f))
                throw new InvalidDataException("Optimization changed collision geometry.");
            EditorSceneManager.MarkSceneDirty(scene);
            File.WriteAllText("Logs/TerritoryOptimization.json",JsonUtility.ToJson(report,true));
            Debug.Log("TERRITORY OPTIMIZATION: "+report.convertedTrees+" original trees instanced; "+report.meshesWithLods+" assets with native LODs; "+after.Length+" unchanged colliders.");
        }
        private static T Read<T>(TerritoryForestRenderer group,string field) =>
            (T)typeof(TerritoryForestRenderer).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(group);
        private static TerritoryForestRenderer.Part[] CombineParts(TerritoryForestRenderer.Part[] parts,string prefix)
        {
            return parts.GroupBy(p=>p.material).Select((group,index)=>{
                string path=Data+"/"+prefix+"_"+index+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null)
                {
                    mesh=new Mesh{name=prefix+"_"+index,indexFormat=IndexFormat.UInt32};
                    mesh.CombineMeshes(group.Select(p=>new CombineInstance{mesh=p.mesh,transform=p.local}).ToArray(),true,true);
                    mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
                }
                group.Key.enableInstancing=true;EditorUtility.SetDirty(group.Key);
                return new TerritoryForestRenderer.Part{mesh=mesh,material=group.Key,local=Matrix4x4.identity};
            }).ToArray();
        }
    }
}
