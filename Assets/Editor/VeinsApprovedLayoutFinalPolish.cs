using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public const float ResidualWaterDepth=.08f;
        [Serializable] private sealed class PolishInstance {public string name,path,prefab;public Vector3 position,rotation,scale;}
        [Serializable] private sealed class PolishInspection {public PolishInstance[] instances;}
        internal static float DrainDistance(string zone)
        {
            var tiles=layout.water.Single(z=>z.id==zone).tiles;
            float distance=tiles[0].yLevel-tiles[0].bed-ResidualWaterDepth;
            if(distance<0||tiles.Any(t=>Mathf.Abs(t.yLevel-t.bed-ResidualWaterDepth-distance)>.001f))
                throw new InvalidDataException("Non-uniform residual water depth in "+zone);
            return distance;
        }

        public static void PolishInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ReadLayout();
                if(layout.revision!=9||layout.surfaceRevision!=3)throw new InvalidDataException("Expected R9 surface revision 3.");
                var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);logicRoot=world.Find("Meccanismi e progressione conservata");
                if(artRoot==null||logicRoot==null)throw new InvalidDataException("Missing authored approved layout.");
                foreach(var name in layout.models.Select(m=>m.name).Concat(new[]{"VeinsLamp","VeinsServiceDoor","VeinsConsole","VeinsMaintenanceShelf","VeinsWallTools"}))
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/"+name+".prefab");
                    if(prefab==null)throw new InvalidDataException("Missing canonical prefab "+name);
                    var materials=prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                    if(materials.Length!=1||materials[0]==null)throw new InvalidDataException("Review material ownership for "+name);
                    ImportModel(name,materials[0],prefab.GetComponentInChildren<MeshCollider>(true)!=null);
                }
                ScenicClosures();
                foreach(var gate in layout.plan.gates)
                {
                    var owner=logicRoot.Find(gate.id);
                    if(owner==null||owner.GetComponent<WorldMechanismPresentation>()==null)continue;
                    var leaf=owner.GetComponentsInChildren<Transform>(true).Single(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==Prefabs+"/VeinsFinalGateLeaf.prefab"&&PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject));
                    float width=Vector2.Distance(new Vector2(gate.a[0],gate.a[1]),new Vector2(gate.b[0],gate.b[1]));
                    leaf.localScale=new Vector3(1,leaf.localScale.y,(width-.04f)/4);
                }
                var obsolete=artRoot.Find("Acqua - E_pozze");if(obsolete!=null)Object.DestroyImmediate(obsolete.gameObject);
                WaterGeometry();
                foreach(var motion in logicRoot.GetComponentsInChildren<WorldMechanismPresentation>(true))
                {
                    var serialized=new SerializedObject(motion);var parts=serialized.FindProperty("parts");
                    for(int i=0;i<parts.arraySize;i++)
                    {
                        var part=parts.GetArrayElementAtIndex(i);var target=part.FindPropertyRelative("transform").objectReferenceValue as Transform;
                        if(target==null||!target.name.StartsWith("Acqua - ",StringComparison.Ordinal))continue;
                        var closed=part.FindPropertyRelative("closedPosition").vector3Value;
                        part.FindPropertyRelative("openPosition").vector3Value=closed+Vector3.down*DrainDistance(target.name.Substring(8));
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                WaterfallGeometry();
                foreach(var ambience in world.GetComponentsInChildren<WorldAmbienceAudio>(true))
                {
                    string zone=ambience.name.Substring("Ambiente idraulico - ".Length);
                    var data=new SerializedObject(ambience);data.FindProperty("stopAfterFlag").stringValue=string.Empty;data.ApplyModifiedPropertiesWithoutUndo();
                    ambience.ConfigureDrain(Object.FindFirstObjectByType<ExplorationStateSaveComponent>(),zone=="G"?ChapterOneVeinsContentBuilder.DrainId:ChapterOneVeinsContentBuilder.DamId,zone=="G"?ChapterOneVeinsContentBuilder.DamId:null,.18f);
                    ambience.ConfigureWaterRegions(WaterRegions(layout.water.Single(z=>z.id==zone)),waterByZone[zone][0].transform);
                }
                Physics.SyncTransforms();
                foreach(var item in ReadDetails().items)
                {
                    var prop=world.Find(DetailRootName+"/"+item.room+"/"+item.id);
                    var inward=item.wall=="W"?Vector3.right:item.wall=="E"?Vector3.left:item.wall=="N"?Vector3.back:Vector3.forward;
                    bool wall=!string.IsNullOrEmpty(item.wall);
                    float floor=Height(item.x+(wall?inward.x*.1f:0),item.y-(wall?inward.z*.1f:0));
                    var position=At(item.x,item.y,floor+item.lift);float yaw=item.yaw;
                    if(wall)
                    {
                        var hit=Physics.RaycastAll(position+Vector3.up*.6f+inward*.5f,-inward,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            .Where(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(artRoot)&&Vector3.Dot(h.normal,inward)>.7f).OrderBy(h=>h.distance).FirstOrDefault();
                        if(hit.collider==null)throw new InvalidDataException("No wall for "+item.id);
                        position=new Vector3(hit.point.x,position.y,hit.point.z)+inward*.008f;yaw=Quaternion.LookRotation(inward).eulerAngles.y;
                    }
                    prop.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
                }
                RegisterPolishedVisuals(world);Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save Veins final polish.");
                WritePolishInspection(scene);
                Debug.Log("VEINS FINAL POLISH BUILT: native surfaces, visible scenic doors, residual water, linked G waterfall, wall-backed details; approved cameras and progression retained.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        private static void WaterfallGeometry()
        {
            var t=artRoot.Find("Acqua - raccordo G")??Group(artRoot,"Acqua - raccordo G",At(94.015f,162,-2.15f));
            var filter=t.GetComponent<MeshFilter>();if(filter==null)filter=t.gameObject.AddComponent<MeshFilter>();
            const string asset=Data+"/GWaterfall.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if(mesh==null)
            {
                mesh=new Mesh{name="G water-level link",vertices=new[]{new Vector3(0,0,1),new Vector3(0,0,-1),new Vector3(0,-1,-1),new Vector3(0,-1,1)},uv=new[]{Vector2.up,Vector2.one,Vector2.right,Vector2.zero},triangles=new[]{0,1,2,0,2,3}};
                mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,asset);
            }
            filter.sharedMesh=mesh;t.gameObject.layer=4;
            var renderer=t.GetComponent<MeshRenderer>();if(renderer==null)renderer=t.gameObject.AddComponent<MeshRenderer>();
            var material=ExistingWaterMaterial("GWaterfall",true);
            renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;
            var link=t.GetComponent<WorldWaterfallLink>();if(link==null)link=t.gameObject.AddComponent<WorldWaterfallLink>();
            link.Configure(waterByZone["collector"][0],-2.15f,waterByZone["G"][0],-1.55f,2);
        }
        public static void RefreshWaterfallInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                artRoot=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==LayoutName);
                waterByZone.Clear();foreach(var zone in layout.water)waterByZone[zone.id]=new System.Collections.Generic.List<Renderer>{artRoot.Find("Acqua - "+zone.id).GetComponent<Renderer>()};
                WaterfallGeometry();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the vertical water material.");
                Debug.Log("VEINS RECESSED WATER REFRESHED: original InteractiveStylizedWater shader, drop tucked under the G bank.");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void RegisterPolishedVisuals(Transform world)
        {
            var stage=new SerializedObject(Object.FindFirstObjectByType<CombatWorldStage>());var refs=stage.FindProperty("explorationVisuals");
            var retained=Enumerable.Range(0,refs.arraySize).Select(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null);
            var visuals=retained.Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
            refs.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];stage.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void WritePolishInspection(UnityEngine.SceneManagement.Scene scene)
        {
            string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
            var instances=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
                .Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                .Select(t=>new PolishInstance{name=t.name,path=Hierarchy(t),prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject),position=t.position,rotation=t.eulerAngles,scale=t.lossyScale})
                .Where(i=>i.prefab.StartsWith(Prefabs+"/",StringComparison.Ordinal)).ToArray();
            File.WriteAllText("VeinsRefinementInspection.json",JsonUtility.ToJson(new PolishInspection{instances=instances},true));
        }
        public static void AuditPolishInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();WritePolishInspection(scene);EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
