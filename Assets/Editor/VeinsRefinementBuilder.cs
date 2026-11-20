using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class VeinsRefinementBuilder
    {
        [Serializable] private sealed class Instance
        {
            public string name, path, prefab;
            public Vector3 position, rotation, scale;
        }
        [Serializable] private sealed class Inspection { public Instance[] instances; }
        [Serializable] private sealed class Patch
        {
            public List<string> allowedOriginalIds=new List<string>();
            public List<string> removedOriginalIds=new List<string>();
            public List<string> removedGeometry=new List<string>();
        }

        public static void BuildInIsolatedProject()
        {
            try
            {
                Guard();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                var world=nodes.Single(t=>t.name==VeinsDungeonBuilder.RootName);
                var patch=new Patch();
                void Touch(UnityEngine.Object obj)
                {
                    if(obj==null)return;
                    string id=GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if(id!="0"&&!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);
                    var go=obj as GameObject??(obj as Component)?.gameObject;
                    if(go!=null&&PrefabUtility.IsPartOfPrefabInstance(go))
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                        var handle=PrefabUtility.GetPrefabInstanceHandle(go);
                        string handleId=GlobalObjectId.GetGlobalObjectIdSlow(handle).targetObjectId.ToString();
                        if(handleId!="0"&&!patch.allowedOriginalIds.Contains(handleId))patch.allowedOriginalIds.Add(handleId);
                    }
                }
                var branches=world.Find(VeinsBranchesBuilder.RootName);
                var outline=branches.Find("Sfogo Sepolto/Riserva percepita");
                var persistent=outline.GetComponent<WorldMechanismPresentation>();
                if(persistent!=null){Touch(outline.gameObject);UnityEngine.Object.DestroyImmediate(persistent);}
                foreach(Transform child in outline){Touch(child.gameObject);child.gameObject.SetActive(true);}
                foreach(var action in world.GetComponentsInChildren<ContextualWorldInteractable>(true).Where(a=>a.IsPerception))
                {
                    Touch(action);
                    var visual=(GameObject)new SerializedObject(action).FindProperty("discoveredVisual").objectReferenceValue;
                    if(action.InteractionId==ChapterOneVeinsContentBuilder.BuriedDiscoveryId)visual=outline.gameObject;
                    if(visual==null)throw new InvalidOperationException("Missing Perception visual: "+action.InteractionId);
                    Touch(visual);action.ConfigurePerceptionPreview(visual,4f);
                }
                var gate=branches.Find("Sfogo Sepolto/VeinsReserveGate");
                if(gate!=null)
                {
                    var motion=branches.Find("Sfogo Sepolto").GetComponent<WorldMechanismPresentation>();Touch(motion);
                    var data=new SerializedObject(motion);var part=data.FindProperty("parts").GetArrayElementAtIndex(1);
                    if(part.FindPropertyRelative("transform").objectReferenceValue==gate)
                    {gate.localPosition=part.FindPropertyRelative("closedPosition").vector3Value;Touch(gate);}
                    var movingVisual=gate.GetChild(0);movingVisual.localPosition=Vector3.zero;Touch(movingVisual);
                    part.FindPropertyRelative("transform").objectReferenceValue=movingVisual;
                    part.FindPropertyRelative("closedPosition").vector3Value=Vector3.zero;
                    part.FindPropertyRelative("openPosition").vector3Value=Vector3.down*1.5f;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                var chest=branches.Find("B3 - Deposito asciutto");chest.rotation=Quaternion.Euler(0,90,0);Touch(chest);

                var geometry=world.Find("01 - Pareti, sponde e archi");
                foreach(var t in geometry.Cast<Transform>().Where(t=>t.name=="VeinsWall4").ToArray())
                {
                    var p=t.position;
                    bool remove=Mathf.Abs(p.x-20)<.01f&&(Mathf.Abs(p.z-14.5f)<.01f||Mathf.Abs(p.z-15.5f)<.01f)||
                        p.x>=20.49f&&p.x<=23.51f&&Mathf.Abs(p.z-16)<.01f||
                        (Mathf.Abs(p.x-22.5f)<.01f||Mathf.Abs(p.x-23.5f)<.01f)&&Mathf.Abs(p.z-12)<.01f;
                    if(remove)
                    {
                        foreach(var component in t.GetComponentsInChildren<Component>(true))
                            if(component is MonoBehaviour&&!(component is DiviniumShardana.Mapping.MapSightSurface))throw new InvalidOperationException("Functional geometry deletion refused.");
                        Touch(t.parent);patch.removedGeometry.Add(t.name+" "+p);UnityEngine.Object.DestroyImmediate(t.gameObject);
                    }
                    else if(Mathf.Abs(p.x-22.5f)<.01f&&(Mathf.Abs(p.z-6)<.01f||Mathf.Abs(p.z-10)<.01f))
                    {
                        var scale=t.localScale;scale.x*=.4f;t.localScale=scale;t.position=new Vector3(22.8f,p.y,p.z);Touch(t);
                    }
                }
                VeinsBranchesBuilder.RefreshObservationCollision(branches);
                var stage=UnityEngine.Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);
                var stageData=new SerializedObject(stage);var visuals=stageData.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,visuals.arraySize).Select(i=>visuals.GetArrayElementAtIndex(i).objectReferenceValue).Where(v=>v!=null).ToArray();
                visuals.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)visuals.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];stageData.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Refinement scene save failed.");
                var afterIds=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                patch.removedOriginalIds=Ids(before).Where(id=>!afterIds.Contains(id)).ToList();
                File.WriteAllText("VeinsRefinementPatch.json",JsonUtility.ToJson(patch,true));
                WriteInspection(nodes.Where(t=>t!=null));
                Debug.Log("VEINS REFINEMENT BUILT: transient Perception, stationary safety blocker, descending grate, rotated B3 and corrected native joins.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        private static IEnumerable<string> Ids(string s)=>Regex.Matches(s,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        public static void CorrectWaterDetailsInIsolatedProject()
        {
            try
            {
                Guard();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);var patch=new Patch();
                void Touch(UnityEngine.Object obj)
                {
                    string id=GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
                    if(id!="0"&&!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);
                }
                var branches=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BranchesLayoutSaveMigration>(true)).Single().transform;
                var sfogo=branches.Find("Sfogo Sepolto");
                var oldGate=sfogo.Find("VeinsReserveGate");
                var barrier=sfogo.Find(VeinsBranchesBuilder.WaterBarrierName);
                if(barrier==null)
                {
                    if(oldGate==null)throw new InvalidOperationException("Missing water safety collider.");
                    Touch(sfogo);barrier=new GameObject(VeinsBranchesBuilder.WaterBarrierName).transform;
                    barrier.SetParent(sfogo,false);barrier.position=oldGate.position;barrier.gameObject.layer=2;
                    EditorUtility.CopySerialized(oldGate.GetComponent<BoxCollider>(),barrier.gameObject.AddComponent<BoxCollider>());
                }
                var motion=sfogo.GetComponent<WorldMechanismPresentation>();Touch(motion);
                var data=new SerializedObject(motion);var parts=data.FindProperty("parts");parts.arraySize=1;
                parts.GetArrayElementAtIndex(0).FindPropertyRelative("blocker").objectReferenceValue=barrier.GetComponent<BoxCollider>();
                data.ApplyModifiedPropertiesWithoutUndo();
                if(oldGate!=null){Touch(sfogo);patch.removedGeometry.Add("VeinsReserveGate (visual gate replaced by invisible water barrier)");UnityEngine.Object.DestroyImmediate(oldGate.gameObject);}
                var water=AssetDatabase.LoadAssetAtPath<Mesh>(VeinsDungeonBuilder.Data+"/ReserveWater.asset");
                var updated=VeinsBranchesBuilder.CreateReserveWaterMesh();EditorUtility.CopySerialized(updated,water);
                UnityEngine.Object.DestroyImmediate(updated);EditorUtility.SetDirty(water);
                var stage=UnityEngine.Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);
                var stageData=new SerializedObject(stage);var list=stageData.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(v=>v!=null).ToArray();
                list.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];stageData.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Water detail scene save failed.");
                foreach(string file in new[]{VeinsDungeonBuilder.Prefabs+"/VeinsReserveGate.prefab",VeinsDungeonBuilder.Art+"/Exports/VeinsReserveGate.obj",
                    VeinsDungeonBuilder.Art+"/Exports/VeinsReserveGate.mtl",VeinsDungeonBuilder.Art+"/Sources/VeinsReserveGate.bbmodel"})
                    if(File.Exists(file)&&!AssetDatabase.DeleteAsset(file))throw new IOException("Could not remove unused gate "+file);
                AssetDatabase.SaveAssets();
                var remaining=new HashSet<string>(Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)));
                patch.removedOriginalIds=Ids(before).Where(id=>!remaining.Contains(id)).ToList();
                File.WriteAllText("VeinsWaterDetailsPatch.json",JsonUtility.ToJson(patch,true));
                WriteInspection(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)));
                Debug.Log("VEINS WATER DETAILS BUILT: continuous ramp water, invisible drain-controlled barrier and obsolete gate removed.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void WriteInspection(IEnumerable<Transform> nodes)
        {
            var models=nodes.Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                .Select(t=>new Instance{name=t.name,path=Hierarchy(t),prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject),
                    position=t.position,rotation=t.eulerAngles,scale=t.lossyScale})
                .Where(v=>v.prefab.StartsWith(VeinsDungeonBuilder.Prefabs+"/",StringComparison.Ordinal)).ToArray();
            File.WriteAllText("VeinsRefinementInspection.json",JsonUtility.ToJson(new Inspection{instances=models},true));
        }

        public static void InspectInIsolatedProject()
        {
            try
            {
                Guard();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var nodes=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true));
                var models=nodes.Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                    .Select(t=>new Instance{name=t.name,path=Hierarchy(t),prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject),
                        position=t.position,rotation=t.eulerAngles,scale=t.lossyScale})
                    .Where(v=>v.prefab.StartsWith(VeinsDungeonBuilder.Prefabs+"/",StringComparison.Ordinal)).ToArray();
                File.WriteAllText("VeinsRefinementInspection.json",JsonUtility.ToJson(new Inspection{instances=models},true));
                Debug.Log("VEINS GEOMETRY INSPECTION: "+models.Length+" native prefab instances.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        private static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
        internal static void Guard()
        {
            if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
        }
    }
}
