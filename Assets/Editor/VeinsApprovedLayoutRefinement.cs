using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public static void RefineSurfacesInIsolatedProject()=>RefineSurfaces(true);
        public static void RelightInIsolatedProject()=>RefineSurfaces(false);
        private static void RefineSurfaces(bool rebuildGeometry)
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                layout=ReadLayout();if(layout.revision!=9||layout.surfaceRevision!=1)throw new InvalidOperationException("Unexpected surface revision.");
                var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);if(artRoot==null)throw new InvalidOperationException("The approved R9 scene is required.");
                logicRoot=world.Find("Meccanismi e progressione conservata");
                var oldEdges=artRoot.Find("Anticaduta dei canali e delle vasche");
                var oldLights=world.Find("Luci artificiali coerenti");
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();var stageData=new SerializedObject(stage);
                var stageRefs=stageData.FindProperty("explorationVisuals");
                var retained=Enumerable.Range(0,stageRefs.arraySize).Select(i=>stageRefs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null&&!r.transform.IsChildOf(oldLights)).ToArray();

                if(rebuildGeometry){
                    ImportModels();WaterGeometry();
                    oldEdges.name="Anticaduta da sostituire";CreateBarriers();
                    ReconnectDrainEdges("Drenaggio della rete","Q",oldEdges);
                    ReconnectDrainEdges("Scarico locale G","G",oldEdges);
                    Object.DestroyImmediate(oldEdges.gameObject);
                    foreach(var ambience in world.GetComponentsInChildren<WorldAmbienceAudio>(true)){
                        var zone=layout.water.Single(z=>ambience.name=="Ambiente idraulico - "+z.id);
                        ambience.ConfigureWaterRegions(WaterRegions(zone));EditorUtility.SetDirty(ambience);
                    }
                }
                Object.DestroyImmediate(oldLights.gameObject);Lighting(world);
                var visuals=retained.Where(r=>r!=null).Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();stageData.Update();stageRefs=stageData.FindProperty("explorationVisuals");
                stageRefs.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)stageRefs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];stageData.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the refined Veins scene.");
                Debug.Log(rebuildGeometry?"VEINS SURFACE REFINEMENT BUILT: inward foundations, square water elbows, flush F grille, supported wall sconces and additional lighting; story owners retained.":"VEINS RELIGHT BUILT: wall-mounted fixture placement updated without rebuilding geometry or story owners.");
                EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        private static void ReconnectDrainEdges(string motionName,string zone,Transform oldEdges)
        {
            var motion=logicRoot.Find(motionName).GetComponent<WorldMechanismPresentation>();
            var data=new SerializedObject(motion);var parts=data.FindProperty("parts");
            var kept=new List<MovingMechanismPart>();var obsolete=new List<GameObject>();
            for(int i=0;i<parts.arraySize;i++){
                var p=parts.GetArrayElementAtIndex(i);var blocker=p.FindPropertyRelative("blocker").objectReferenceValue as Collider;
                var transform=p.FindPropertyRelative("transform").objectReferenceValue as Transform;
                if(blocker!=null&&blocker.transform.IsChildOf(oldEdges)){
                    if(transform!=null&&!transform.IsChildOf(oldEdges))obsolete.Add(transform.gameObject);
                    continue;
                }
                kept.Add(new MovingMechanismPart{transform=transform,blocker=blocker,
                    closedPosition=p.FindPropertyRelative("closedPosition").vector3Value,
                    openPosition=p.FindPropertyRelative("openPosition").vector3Value,delay=p.FindPropertyRelative("delay").floatValue});
            }
            if(!entryBarriers.TryGetValue(zone,out var edges))throw new InvalidOperationException("Missing drain access edges: "+zone);
            kept.AddRange(edges.Select(c=>new MovingMechanismPart{transform=c.transform,blocker=c,closedPosition=c.transform.localPosition,openPosition=c.transform.localPosition}));
            parts.arraySize=kept.Count;
            for(int i=0;i<kept.Count;i++){
                var p=parts.GetArrayElementAtIndex(i);var part=kept[i];
                p.FindPropertyRelative("transform").objectReferenceValue=part.transform;p.FindPropertyRelative("blocker").objectReferenceValue=part.blocker;
                p.FindPropertyRelative("closedPosition").vector3Value=part.closedPosition;p.FindPropertyRelative("openPosition").vector3Value=part.openPosition;p.FindPropertyRelative("delay").floatValue=part.delay;
            }
            data.ApplyModifiedPropertiesWithoutUndo();foreach(var go in obsolete)Object.DestroyImmediate(go);
        }
    }
}
