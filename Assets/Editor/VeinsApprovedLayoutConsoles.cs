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
        private static Vector3 FirstBattitoConsolePosition(Room room)=>At(room.box[0]+room.box[2]/2,room.box[1]+.5f);
        private static Transform MountConsole(CommandDefinition command,Transform parent,ContextualWorldInteractable action)
        {
            bool firstBattito=command.id=="B";
            var room=firstBattito?layout.plan.rooms.Single(r=>r.id=="B"):null;
            var position=firstBattito?FirstBattitoConsolePosition(room):At(command.at[0],command.at[1]);
            if(firstBattito)parent.position=position+Vector3.up*1.15f;
            var visual=Native(parent,"VeinsConsole",position);
            foreach(var collider in visual.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);
            var body=visual.gameObject.AddComponent<BoxCollider>();body.center=new Vector3(0,.93f,-.05f);body.size=ConsoleBodySize;
            if(firstBattito){
                var sight=parent.Find("Superficie del comando")??Group(parent,"Superficie del comando",Vector3.zero);
                sight.position=position+new Vector3(0,1.1f,-.6f);action.ConfigureLineOfSight(sight);
            }
            return visual;
        }

        public static void CenterConsoleAndMoveSconcesInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                var action=world.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant());
                var room=layout.plan.rooms.Single(r=>r.id=="B");var position=FirstBattitoConsolePosition(room);
                action.transform.position=position+Vector3.up*1.15f;action.transform.Find("VeinsConsole").position=position;
                action.transform.Find("Superficie del comando").position=position+new Vector3(0,1.1f,-.6f);
                var lighting=world.Find("Luci artificiali coerenti");Physics.SyncTransforms();
                var fixtures=lighting.Cast<Transform>().Where(t=>t.name=="VeinsLamp"&&Mathf.Abs(133.5f-t.position.z-20)<.5f&&t.position.x+45.5f>102&&t.position.x+45.5f<122).OrderBy(t=>t.position.x).ToArray();
                if(fixtures.Length!=2)throw new InvalidOperationException("Expected the two existing northern dam sconces.");
                var lights=lighting.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Luce calda ")).ToArray();
                for(int i=0;i<2;i++){
                    var fixture=fixtures[i];var inward=Vector3.back;
                    var point=lights.Single(l=>Vector3.Distance(l.transform.position,fixture.position+inward*.36f+Vector3.up*.85f)<.02f);
                    var intended=At(i==0?108:116,20,-2.7f);
                    var hit=Physics.RaycastAll(intended+inward*.65f,-inward,1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        .Where(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(world.Find(LayoutName))&&Vector3.Dot(h.normal,inward)>.99f).OrderBy(h=>h.distance).FirstOrDefault();
                    if(hit.collider==null)throw new InvalidOperationException("No flat masonry support between the outlet mouths.");
                    fixture.position=hit.point+inward*.055f;point.transform.position=fixture.position+inward*.36f+Vector3.up*.85f;
                }
                Physics.SyncTransforms();VeinsApprovedLayoutChecks.AuditGeometry();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the centered console and sconces.");
                Debug.Log("VEINS CENTER/SCONCES PASS: B console centered with its interaction, two existing sconces on flat piers; no new lights, dawn/geometry/save identities unchanged.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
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
