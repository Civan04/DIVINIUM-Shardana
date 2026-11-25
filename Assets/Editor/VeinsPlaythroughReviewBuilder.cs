using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public static void ReviewPlaythroughInIsolatedProject()
        {
            try
            {
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();
                var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
                foreach(string model in new[]{"VeinsCollectorShell","VeinsPressureGallery","VeinsCheckpointRoom","VeinsThreeCurrents","VeinsChannelStraight","VeinsBlobPantry","VeinsColonyRoom","VeinsReserveRoom","VeinsDamDescent"})ImportModel(model,material);
                var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);logicRoot=world.Find("Logica e incontri mantenuti");
                if(logicRoot==null)logicRoot=world;
                exploration=Object.FindFirstObjectByType<ExplorationStateSaveComponent>();puzzleState=Object.FindFirstObjectByType<PuzzleStateSaveComponent>();
                WaterGeometry();
                var oldBorders=artRoot.Find("Anticaduta dei canali e delle vasche");if(oldBorders!=null)Object.DestroyImmediate(oldBorders.gameObject);CreateBarriers();
                foreach(var data in new[]{("Drenaggio della rete","Q"),("Scarico locale G","G")}){
                    var motion=world.GetComponentsInChildren<WorldMechanismPresentation>(true).Single(m=>m.name==data.Item1);
                    var parts=(data.Item2=="Q"?waterByZone.Where(p=>p.Key!="E_pozze"&&p.Key!="G").SelectMany(p=>p.Value):waterByZone["G"]).Select(r=>new MovingMechanismPart{transform=r.transform,closedPosition=Vector3.zero,openPosition=Vector3.down*6}).ToList();
                    foreach(var old in motion.transform.Cast<Transform>().Where(t=>t.name=="Fermo invisibile del bordo").ToArray())Object.DestroyImmediate(old.gameObject);
                    if(entryBarriers.TryGetValue(data.Item2,out var edges))foreach(var edge in edges){var target=Group(motion.transform,"Fermo invisibile del bordo",edge.transform.position);parts.Add(new MovingMechanismPart{transform=target,closedPosition=target.localPosition,openPosition=target.localPosition,blocker=edge});}
                    var conditions=new StoryConditionSet();conditions.Configure(StoryConditionMatchMode.Any,data.Item2=="G"?new[]{Done(ChapterOneVeinsContentBuilder.DrainId),Done(ChapterOneVeinsContentBuilder.DamId)}:new[]{Done(ChapterOneVeinsContentBuilder.DamId)});
                    motion.Configure(conditions,exploration,parts.ToArray(),3,legacyOwner:puzzleState,blockDuringAnimation:true);EditorUtility.SetDirty(motion);
                }
                artRoot.Find("VeinsDamDescent").gameObject.SetActive(true);
                foreach(var grate in artRoot.Cast<Transform>().Where(t=>t.name=="Grata - condotto idraulico non percorribile").ToArray())Object.DestroyImmediate(grate.gameObject);
                var command=world.GetComponentsInChildren<ContextualWorldInteractable>(true).Single(a=>a.InteractionId==ChapterOneVeinsContentBuilder.FirstBattitoId.ToLowerInvariant());
                var position=FirstBattitoConsolePosition(layout.plan.rooms.Single(r=>r.id=="B"));command.transform.position=position+Vector3.up*1.15f;
                command.transform.Find("VeinsConsole").position=position;command.transform.Find("Superficie del comando").position=position+new Vector3(0,1.1f,-.6f);
                foreach(var item in ReadDetails().items.Where(i=>new[]{"b1_shelf","h_shelf","m_shelf"}.Contains(i.id))){
                    var prop=world.Find(DetailRootName+"/"+item.room+"/"+item.id);var inward=item.wall=="E"?Vector3.left:item.wall=="W"?Vector3.right:Vector3.back;
                    var ray=At(item.x,item.y)+Vector3.up*.6f+inward*.5f;
                    var hit=Physics.RaycastAll(ray,-inward,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(artRoot)&&Vector3.Dot(h.normal,inward)>.7f).OrderBy(h=>h.distance).FirstOrDefault();
                    if(hit.collider==null)throw new InvalidOperationException("Missing shelf wall: "+item.id);
                    prop.SetPositionAndRotation(new Vector3(hit.point.x,At(item.x,item.y).y,hit.point.z)+inward*.008f,Quaternion.LookRotation(inward));
                }
                foreach(var pickup in world.GetComponentsInChildren<WorldPickupInteractable>(true)){
                    int index=pickup.PickupId==ChapterOneVeinsContentBuilder.BandageReserveId?0:pickup.PickupId==ChapterOneVeinsContentBuilder.CorePickupId?1:2;
                    var chest=layout.plan.chests.Single(c=>c.id=="B"+(index+1));pickup.transform.SetPositionAndRotation(At(chest.at[0],chest.at[1],index==1?-3:(float?)null)+Vector3.up*.025f,Quaternion.Euler(0,index==2?-90:180,0));
                }
                var mimic=world.GetComponentsInChildren<WorldEncounterActor>(true).Single(a=>a.WorldEncounterId=="gf01_veins_maintenance_elite");
                mimic.transform.SetPositionAndRotation(At(112,117.4f)+Vector3.up*.025f,Quaternion.Euler(0,180,0));
                foreach(var ambience in world.GetComponentsInChildren<WorldAmbienceAudio>(true)){
                    string zone=ambience.name.Replace("Ambiente idraulico - ","");var spec=layout.water.FirstOrDefault(w=>w.id==zone);if(spec!=null)ambience.ConfigureWaterRegions(WaterRegions(spec));
                }
                var stage=new SerializedObject(Object.FindFirstObjectByType<CombatWorldStage>());var refs=stage.FindProperty("explorationVisuals");
                var retained=Enumerable.Range(0,refs.arraySize).Select(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null);
                var renderers=retained.Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();refs.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];stage.ApplyModifiedPropertiesWithoutUndo();
                var icon=GameIconPixels.Draw("map_npc",32);File.WriteAllBytes(GameIconsBuilder.IconPath("map_npc"),icon.EncodeToPNG());Object.DestroyImmediate(icon);AssetDatabase.ImportAsset(GameIconsBuilder.IconPath("map_npc"),ImportAssetOptions.ForceSynchronousImport);
                Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the playthrough review.");
                Debug.Log("VEINS PLAYTHROUGH PATCH PASS: persistent compact stairs, covered hydraulic channels, three low mouths, wall-centered B, safe dressing/chest fronts; camera profiles and story owners retained.");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
