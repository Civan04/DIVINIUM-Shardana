using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        public static void BuildClosurePresentationInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ReadLayout();var scene=EditorSceneManager.OpenScene(ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==RootName);
                artRoot=world.Find(LayoutName);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"/VeinsArrivalRoom.prefab");
                ImportModel("VeinsArrivalRoom",prefab.GetComponentInChildren<Renderer>().sharedMaterial,true);
                var details=world.Find(DetailRootName);
                foreach(var item in ReadDetails().items.Where(i=>i.id=="a_shelf"||i.id=="a_seep"))
                    if(details.Find(item.room+"/"+item.id)==null)PlaceDetail(details,item);
                ConfigureEncounterEntrances(Object.FindObjectsByType<WorldEncounterActor>(FindObjectsInactive.Include,FindObjectsSortMode.None));
                RegisterPolishedVisuals(world);Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the Veins presentation closure.");
                Debug.Log("VEINS PRESENTATION CLOSURE BUILT: clean canonical A shell, full-scale shared shelf, wall seep, four encounter entrances; plan/camera/light/gameplay ownership retained.");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }

        private static void ConfigureEncounterEntrances(WorldEncounterActor[] actors)
        {
            foreach(var actor in actors)
            {
                var style=actor.WorldEncounterId=="gf01_veins_colony"?EncounterEntranceStyle.Limarra:
                    actor.WorldEncounterId=="gf01_veins_blob"?EncounterEntranceStyle.Blob:
                    actor.GetComponent<WorldChestPresentation>()!=null?EncounterEntranceStyle.InfestedChest:EncounterEntranceStyle.Atlantean;
                Transform cover=null;Transform[] bodies;
                if(style==EncounterEntranceStyle.InfestedChest)
                {
                    cover=new SerializedObject(actor.GetComponent<WorldChestPresentation>()).FindProperty("lid").objectReferenceValue as Transform;
                    var movement=actor.transform.Find("Movimento visivo d'ingresso");
                    if(movement==null)
                    {
                        movement=new GameObject("Movimento visivo d'ingresso").transform;movement.SetParent(actor.transform,false);
                        foreach(var child in actor.transform.Cast<Transform>().Where(t=>t!=movement&&t.GetComponentInChildren<Renderer>(true)!=null).ToArray())child.SetParent(movement,true);
                    }
                    bodies=new[]{movement};
                }
                else
                {
                    bodies=actor.GetComponentsInChildren<PlayerSpritePresenter>(true).Select(p=>p.MotionRoot).Distinct().ToArray();
                    if(bodies.Length==0)
                    {
                        var visual=new SerializedObject(actor).FindProperty("visualRoot").objectReferenceValue as Transform;
                        if(visual==null||visual==actor.transform)throw new InvalidOperationException("Missing independent entrance visual for "+actor.WorldEncounterId);
                        bodies=new[]{visual};
                    }
                }
                var entrance=actor.GetComponent<CombatEncounterEntrance>()??actor.gameObject.AddComponent<CombatEncounterEntrance>();
                entrance.Configure(style,bodies,cover);
                Debug.Log("VEINS ENTRANCE: "+actor.WorldEncounterId+" = "+style+"; bodies="+string.Join(",",bodies.Select(b=>b.name)));
            }
        }
    }
}
