using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Mapping;
using DiviniumShardana.Quests;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public const string DetailRootName="Dettagli ambientali - non interattivi";
        public const float ShelfWorldScale=1.6f;
        [Serializable] public sealed class AmbientDetail {public string id,room,model,wall;public float x,y,lift,yaw;}
        [Serializable] public sealed class AmbientDetailLayout {public int schemaVersion,layoutRevision;public string[] models;public AmbientDetail[] items;}
        public static AmbientDetailLayout ReadDetails()=>JsonUtility.FromJson<AmbientDetailLayout>(File.ReadAllText(Art+"/AmbientDetails.json"));

        public static void BuildDetailsInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);if(artRoot==null)throw new InvalidOperationException("The approved R9 scene is required.");
                ApplyCreatureNames();AmbientDetails(world);
                var stage=new SerializedObject(Object.FindFirstObjectByType<CombatWorldStage>());var refs=stage.FindProperty("explorationVisuals");
                var retained=Enumerable.Range(0,refs.arraySize).Select(i=>refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r=>r!=null);
                var visuals=retained.Concat(world.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
                refs.arraySize=visuals.Length;for(int i=0;i<visuals.Length;i++)refs.GetArrayElementAtIndex(i).objectReferenceValue=visuals[i];stage.ApplyModifiedPropertiesWithoutUndo();
                AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the Veins details.");
                Debug.Log("VEINS DETAILS BUILT: approved creature names, canonical non-interactive dressing, original architecture/lights/gameplay retained.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }

        private static void AmbientDetails(Transform world)
        {
            var source=ReadDetails();
            if(source.schemaVersion!=1||source.layoutRevision!=layout.revision||source.items.Select(i=>i.id).Distinct().Count()!=source.items.Length)
                throw new InvalidDataException("Invalid ambient detail layout.");
            var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);
            foreach(string model in source.models)ImportModel(model,material,false);
            var old=world.Find(DetailRootName);if(old!=null)Object.DestroyImmediate(old.gameObject);
            var root=Group(world,DetailRootName,Vector3.zero);Physics.SyncTransforms();
            foreach(var item in source.items)PlaceDetail(root,item);
        }

        private static void PlaceDetail(Transform root,AmbientDetail item)
        {
                var room=root.Find(item.room)??Group(root,item.room,Vector3.zero);
                var inward=item.wall=="W"?Vector3.right:item.wall=="E"?Vector3.left:item.wall=="N"?Vector3.back:Vector3.forward;
                float floor=Height(item.x+(!string.IsNullOrEmpty(item.wall)?inward.x*.1f:0),item.y-(!string.IsNullOrEmpty(item.wall)?inward.z*.1f:0));
                var position=At(item.x,item.y,floor+item.lift);float yaw=item.yaw;
                if(!string.IsNullOrEmpty(item.wall)){
                    var ray=position+Vector3.up*.6f+inward*.5f;
                    var hit=Physics.RaycastAll(ray,-inward,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        .Where(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(artRoot)&&Vector3.Dot(h.normal,inward)>.7f).OrderBy(h=>h.distance).FirstOrDefault();
                    if(hit.collider==null)throw new InvalidOperationException("No supporting wall for "+item.id);
                    position=new Vector3(hit.point.x,position.y,hit.point.z)+inward*.008f;yaw=Quaternion.LookRotation(inward).eulerAngles.y;
                }
                var prop=Native(room,item.model,position,yaw);prop.name=item.id;
                foreach(var child in prop.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
                foreach(var renderer in prop.GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;}
                if(item.model=="VeinsMaintenanceShelf"){
                    prop.localScale=Vector3.one*ShelfWorldScale;
                    var box=prop.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.58f,.22f);box.size=new Vector3(1.44f,1.16f,.44f);
                }
        }

        private static string CreatureRoomName(Room room)=>room.id=="F"?"Fr\u00e0zigu":room.id=="M"?"C\u00e0scia Mac\u00e8dda":room.name;
        internal static void AuditDetailsCurrentScene(Transform world)
        {
            void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
            var source=ReadDetails();var root=world.Find(DetailRootName);Require(root!=null,"Missing ambient detail root.");
            var grid=layout.ground.ToDictionary(t=>Mathf.RoundToInt(t.x*4)+","+Mathf.RoundToInt(t.y*4));
            foreach(var item in source.items){
                var prop=root.Find(item.room+"/"+item.id);Require(prop!=null,"Missing detail "+item.id);
                Require(!prop.GetComponentsInChildren<MonoBehaviour>(true).Any(m=>m is DiviniumShardana.Gameplay.IInteractable),"Decorative detail gained an interaction: "+item.id);
                Require(prop.GetComponentsInChildren<Light>(true).Length==0,"Dressing must not alter the approved lights.");
                foreach(var collider in prop.GetComponentsInChildren<Collider>(true))Require(item.model=="VeinsMaintenanceShelf"&&collider is BoxCollider&&!collider.isTrigger&&collider.gameObject.layer==2,"Unexpected decorative collider: "+item.id);
                foreach(var renderer in prop.GetComponentsInChildren<MeshRenderer>(true)){
                    Require(renderer.sharedMaterials.All(m=>m!=null&&m.renderQueue<3000&&(!m.HasProperty("_Surface")||m.GetFloat("_Surface")==0)),"Transparent or missing decorative material: "+item.id);
                    if(string.IsNullOrEmpty(item.wall)||item.model=="VeinsMaintenanceShelf"){
                        var bounds=renderer.bounds;
                        foreach(float x in new[]{bounds.min.x+.035f,bounds.center.x,bounds.max.x-.035f})foreach(float z in new[]{bounds.min.z+.035f,bounds.center.z,bounds.max.z-.035f}){
                            string key=Mathf.FloorToInt((x+45.5f)*4)+","+Mathf.FloorToInt((133.5f-z)*4);
                            Require(grid.TryGetValue(key,out var tile)&&string.IsNullOrEmpty(tile.water),"Detail overlaps water or the outer wall: "+item.id+" at "+key);
                            Require(Mathf.Abs(bounds.min.y-tile.floor)<.06f,"Floating or buried floor detail: "+item.id);
                        }
                    }
                }
                if(!string.IsNullOrEmpty(item.wall)){
                    var inward=prop.forward;var hit=Physics.RaycastAll(prop.position+inward*.3f+Vector3.up*.6f,-inward,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        .Any(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(world.Find(LayoutName))&&Vector3.Dot(h.normal,inward)>.7f);
                    Require(hit,"Unsupported wall detail: "+item.id);
                    foreach(var filter in prop.GetComponentsInChildren<MeshFilter>(true))
                    foreach(var vertex in filter.sharedMesh.vertices)
                    {
                        var local=prop.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                        var wallPoint=prop.TransformPoint(new Vector3(local.x,local.y,0));
                        bool backed=Physics.RaycastAll(wallPoint+inward*.9f,-inward,1.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            .Any(h=>h.collider is MeshCollider&&h.collider.transform.IsChildOf(world.Find(LayoutName))&&Vector3.Dot(h.normal,inward)>.7f);
                        Require(backed,"Wall detail extends beyond its backing: "+item.id+" at "+wallPoint);
                    }
                }
            }
            int shelves=source.items.Count(i=>i.model=="VeinsMaintenanceShelf");
            Require(root.GetComponentsInChildren<Collider>(true).Length==shelves,"Only the open shelves may add solid collision.");
            Debug.Log("VEINS AMBIENT AUDIT PASS: "+source.items.Length+" details, dry supported footprints, real wall anchors, opaque materials, no interactions, "+shelves+" corner shelf colliders.");
        }
        private static void ApplyCreatureNames()
        {
            void Table(string table,string key,string text,string previous=null){
                var collection=LocalizationEditorSettings.GetStringTableCollection(table)??throw new InvalidOperationException("Missing table "+table);
                foreach(var language in collection.StringTables){
                    var entry=language.GetEntry(key);
                    if(entry!=null&&entry.Value!=text&&entry.Value!=previous)throw new InvalidOperationException("Review the local translation before renaming "+key);
                    if(entry==null)language.AddEntry(key,text);else entry.Value=text;EditorUtility.SetDirty(language);
                }
                EditorUtility.SetDirty(collection.SharedData);
            }
            foreach(var creature in VeinsBestiaryContentBuilder.ReadContract().creatures){
                var enemy=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(VeinsBestiaryContentBuilder.Root+"/Enemies/"+creature.id+".asset");
                if(enemy==null||enemy.EnemyId!=creature.id)throw new InvalidOperationException("Missing creature "+creature.id);
                string previous=creature.id=="water_slime_c1"?"Slime d'Acqua":creature.id=="cheese_blob_c1"?"Blob del formaggio":"Baule infestato";
                enemy.DisplayName.Configure(enemy.DisplayName.EntryKey,creature.nameIt,creature.nameIt);Table("GameData",enemy.DisplayName.EntryKey,creature.nameIt,previous);
                if(creature.id=="cheese_blob_c1"){enemy.Description.Configure(enemy.Description.EntryKey,creature.descriptionIt,creature.descriptionIt);Table("GameData",enemy.Description.EntryKey,creature.descriptionIt,"Materia organica animata, con crosta e larve: lenta e resistente, distinta dagli slime di risonanza.");}
                EditorUtility.SetDirty(enemy);
            }
            var chest=AssetDatabase.LoadAssetAtPath<EncounterDefinition>(VeinsBestiaryContentBuilder.Root+"/Encounters/gf01_veins_infested_chest.asset");
            string chestName="C\u00e0scia Mac\u00e8dda";chest.DisplayName.Configure(chest.DisplayName.EntryKey,chestName,chestName);Table("GameData",chest.DisplayName.EntryKey,chestName,"Baule infestato");EditorUtility.SetDirty(chest);
            var speaker=AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/VeinsSlime.asset");
            speaker.DisplayName.Configure(speaker.DisplayName.EntryKey,"Limarra","Limarra");Table("Dialogue",speaker.DisplayName.EntryKey,"Limarra","Slime");EditorUtility.SetDirty(speaker);
            var quest=AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/VeinsQuietWaters.asset");
            var objective=quest.Objectives.Single(o=>o.ObjectiveId=="gf01_colony_return");string back="Torna alla vasca e avvicinati ai Limarra.";
            objective.Description.Configure(objective.Description.EntryKey,back,back);Table("GameData",objective.Description.EntryKey,back,"Torna alla vasca e avvicinati agli slime.");EditorUtility.SetDirty(quest);
            foreach(var rest in Object.FindObjectsByType<WorldRestSiteInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.DisplayName.EntryKey=="ven26.colony.name")){
                rest.DisplayName.Configure("ven26.colony.name","la vasca dei Limarra","la vasca dei Limarra","UI_Exploration");EditorUtility.SetDirty(rest);
            }
            Table("UI_Exploration","ven26.colony.name","la vasca dei Limarra","la vasca degli slime");
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration","ven26.colony.approach","Approach the Limarra","Avvicinati al Limarra");
            var area=Object.FindFirstObjectByType<MapSystemController>().AreaDefinition;
            foreach(var room in layout.plan.rooms.Where(r=>r.id=="F"||r.id=="M")){
                var marker=area.Markers.Single(m=>m.MarkerId=="veins.room."+room.id);string name=CreatureRoomName(room);
                marker.DisplayName.Configure(marker.DisplayName.EntryKey,name,name);Table("GameData",marker.DisplayName.EntryKey,name,room.name);EditorUtility.SetDirty(area);
            }
        }
    }
}
