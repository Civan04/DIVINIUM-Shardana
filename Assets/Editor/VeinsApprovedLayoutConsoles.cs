using System;
using System.IO;
using System.Linq;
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
        public static readonly Vector3 ConsoleBodySize=new Vector3(2.2f,1.86f,1.04f);
        private static bool UsesConsole(CommandDefinition command)=>command.id=="B"||command.mount=="console";
        private static Transform MountConsole(CommandDefinition command,Transform parent,ContextualWorldInteractable action)
        {
            bool wall=command.id=="B";
            var position=At(command.at[0],command.at[1]+(wall?.48f:0));
            var visual=Native(parent,"VeinsConsole",position);
            foreach(var collider in visual.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);
            var body=visual.gameObject.AddComponent<BoxCollider>();body.center=new Vector3(0,.93f,-.05f);body.size=ConsoleBodySize;
            if(wall){
                var sight=parent.Find("Superficie del comando")??Group(parent,"Superficie del comando",Vector3.zero);
                sight.position=position+new Vector3(0,1.1f,-.6f);action.ConfigureLineOfSight(sight);
            }
            return visual;
        }

        public static void RefineConsolesInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);
                ImportModel("VeinsConsole",AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath),false);
                foreach(var pair in new[]{("B",ChapterOneVeinsContentBuilder.FirstBattitoId),("Q",ChapterOneVeinsContentBuilder.DamId)}){
                    var action=world.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(a=>a.InteractionId==pair.Item2.ToLowerInvariant());
                    foreach(var child in action.GetComponentsInChildren<Transform>(true).Where(t=>t.parent==action.transform&&(t.name=="VeinsConsole"||t.name=="VeinsWallCommand")).ToArray())Object.DestroyImmediate(child.gameObject);
                    MountConsole(layout.plan.commands.Single(c=>c.id==pair.Item1),action.transform,action);
                }
                foreach(var item in ReadDetails().items.Where(i=>i.model=="VeinsMaintenanceShelf"))world.Find(DetailRootName+"/"+item.room+"/"+item.id).localScale=Vector3.one*ShelfWorldScale;
                var data=new SerializedObject(Object.FindFirstObjectByType<CombatWorldStage>());var refs=data.FindProperty("explorationVisuals");
                var retained=Enumerable.Range(0,refs.arraySize).Select(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null);
                var visuals=retained.Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();refs.arraySize=visuals.Length;
                for(int i=0;i<visuals.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];data.ApplyModifiedPropertiesWithoutUndo();
                Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save console refinement.");
                Debug.Log("VEINS CONSOLES REFINED: one canonical terminal in B/Q, three shelves scaled in Unity, architecture/lights/logic retained.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
