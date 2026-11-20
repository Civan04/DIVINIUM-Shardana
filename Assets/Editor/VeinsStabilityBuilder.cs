using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsStabilityBuilder
    {
        public const string IntroId="gf01_first_support_approach";
        public const string IntroPath="Assets/Dialogue/Chapter01/Data/FirstSupportApproach.asset";
        [Serializable] private sealed class Patch
        { public List<string> allowedOriginalIds=new List<string>(),removedOriginalIds=new List<string>(),removedGeometry=new List<string>(); }
        public static void BuildInIsolatedProject()
        {
            try
            {
                Guard();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);string before=File.ReadAllText(VeinsDungeonBuilder.ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsDungeonBuilder.RootName);
                var patch=new Patch();
                void Touch(Object obj)
                {
                    if(obj==null)return;string id=GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();if(id!="0"&&!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);
                    var go=(obj as Component)?.gameObject??obj as GameObject;
                    if(go!=null&&PrefabUtility.IsPartOfPrefabInstance(go)){PrefabUtility.RecordPrefabInstancePropertyModifications(obj);var handle=PrefabUtility.GetPrefabInstanceHandle(go);string h=GlobalObjectId.GetGlobalObjectIdSlow(handle).targetObjectId.ToString();if(h!="0"&&!patch.allowedOriginalIds.Contains(h))patch.allowedOriginalIds.Add(h);}
                }
                void Retire(Transform t)
                {
                    if(t==null)return;Touch(t.parent);patch.removedGeometry.Add(t.name+" "+t.position);Object.DestroyImmediate(t.gameObject);
                }
                var early=world.Find(VeinsFirstGalleryBuilder.RootName);var old=world.Find("4 - Galleria delle Pressioni e ritorno");
                var support=early.GetComponentsInChildren<CompanionSupportInteractable>().Single();
                var intro=CreateIntro();Touch(early);Touch(support);
                support.ConfigureRequirements(FirstBattitoLayoutMigration.SupportId,Conditions(
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.FirstDiscoveryId),
                    Condition(StoryConditionKind.DialogueCompleted,IntroId)));
                var triggerObject=new GameObject("Introduzione al primo Sostenere");triggerObject.transform.SetParent(early,false);triggerObject.transform.position=new Vector3(-26.25f,1,-27.5f);
                var box=triggerObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(2.5f,4,2);
                triggerObject.AddComponent<WorldDialogueTrigger>().Configure(intro,Conditions(
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.FirstDiscoveryId),
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,FirstBattitoLayoutMigration.SupportId,true)));
                var reaction=old.Find("Reazione a Sostenere");Touch(reaction);Touch(reaction.parent);reaction.SetParent(early,true);reaction.position=new Vector3(-26.25f,1,-27);
                Touch(reaction.GetComponent<WorldDialogueTrigger>());Touch(reaction.GetComponent<BoxCollider>());reaction.GetComponent<BoxCollider>().size=new Vector3(3,4,4);
                var result=reaction.GetComponent<WorldDialogueTrigger>().Dialogue;UpdateSupportReaction(result);
                reaction.GetComponent<WorldDialogueTrigger>().Configure(result,Conditions(
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,FirstBattitoLayoutMigration.SupportId),Condition(StoryConditionKind.DialogueCompleted,IntroId)));
                var earlyMotion=early.Find("Paratia da sostenere").GetComponent<WorldMechanismPresentation>();reaction.GetComponent<WorldDialogueTrigger>().ConfigureMechanismWait(earlyMotion);
                foreach(string name in new[]{"Esame della trave","Sostenere la trave","Posizione Sostenere Jonah","Sostenere - appoggi stabili"})Retire(old.Find(name));
                var command=old.Find("Comando delle paratie").GetComponent<ContextualWorldInteractable>();Touch(command);Touch(command.transform);
                command.transform.position=new Vector3(46,-.275f,13.96f);
                var commandData=new SerializedObject(command);var requirements=commandData.FindProperty("prerequisites.conditions");requirements.arraySize=1;commandData.ApplyModifiedPropertiesWithoutUndo();
                var shortcut=old.Find("Ingranaggio di Ritorno").GetComponent<WorldShortcutInteractable>();Touch(shortcut);Touch(shortcut.transform);shortcut.transform.position=new Vector3(35,.025f,28.7f);
                foreach(Transform c in shortcut.transform.Cast<Transform>().Where(t=>t.name=="VeinsConsole").ToArray())Retire(c);
                var stone=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);VeinsArrivalRoomBuilder.Import("VeinsWallWinch",stone);RemoveWinchColliders();
                var winch=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/VeinsWallWinch.prefab"))).transform;
                winch.SetParent(shortcut.transform,false);winch.position=new Vector3(35,1.225f,29.99f);winch.rotation=Quaternion.Euler(0,180,0);
                var point=shortcut.InteractionTransform;Touch(point);point.position=new Vector3(35,1.225f,29.7f);point.rotation=Quaternion.Euler(0,180,0);
                var contact=shortcut.GetComponent<SphereCollider>();Touch(contact);contact.center=new Vector3(0,1.2f,1.1f);contact.radius=.45f;
                var drain=world.GetComponentsInChildren<ContextualWorldInteractable>().Single(a=>a.InteractionId==BranchesLayoutSaveMigration.DrainId);Touch(drain.transform);drain.transform.position=new Vector3(12,-1.85f,-21.04f);
                var camera=Object.FindFirstObjectByType<ZoneCameraController>();Touch(camera);camera.ConfigureStability(.3f,42,.3f);
                var collectorProfile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/CollectorBridgeCamera.asset");
                var eastProfile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/PressureBankCamera.asset");
                foreach(var zone in world.GetComponentsInChildren<CameraZone>(true))
                {
                    Touch(zone);zone.ConfigureBoundaryStability(.25f);
                    CameraProfile profile=zone.Profile;
                    if(zone.transform.IsChildOf(world.Find(VeinsCollectorBuilder.RootName)))profile=collectorProfile;
                    if(zone.name=="Camera PressureReturnHall"||zone.name=="Camera PressureWinch")profile=eastProfile;
                    zone.Configure(profile,camera,zone.Priority);
                }
                // The legacy fallback was overhead; uncovered seams must not switch back to it.
                var cameraData=new SerializedObject(camera);cameraData.FindProperty("defaultProfile").objectReferenceValue=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ArrivalCamera.asset");cameraData.ApplyModifiedPropertiesWithoutUndo();
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();Touch(stage);var stageData=new SerializedObject(stage);var list=stageData.FindProperty("explorationVisuals");
                var renderers=Enumerable.Range(0,list.arraySize).Select(i=>list.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o!=null).Concat(winch.GetComponentsInChildren<Renderer>()).Distinct().ToArray();
                list.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];stageData.ApplyModifiedPropertiesWithoutUndo();
                StabilizeReserveCameras();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Stability scene save failed.");
                var after=Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)).ToHashSet();patch.removedOriginalIds=Ids(before).Where(id=>!after.Contains(id)).ToList();File.WriteAllText("VeinsStabilityPatch.json",JsonUtility.ToJson(patch,true));
                Debug.Log("VEINS STABILITY BUILT: first support introduction/reaction, no second obstacle, corridor return and stable zone framing.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static DialogueAsset CreateIntro()
        {
            var original=AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/PressureGalleryApproach.asset");
            var asset=AssetDatabase.LoadAssetAtPath<DialogueAsset>(IntroPath);
            if(asset!=null)throw new InvalidOperationException("Preserve the already authored support introduction.");
            asset=ScriptableObject.CreateInstance<DialogueAsset>();
            var nodes=JsonUtility.FromJson<NodeList>(JsonUtility.ToJson(new NodeList{nodes=original.Nodes.ToList()})).nodes;
            string[] lines={"La paratia blocca l'accesso al vano.","Posso sollevarla e fissarla sui fermi laterali.","E tu come passi?","Quando e' sui fermi resta aperta. Possiamo passare entrambi."};
            int i=0;foreach(var node in nodes.Where(n=>n.type==DialogueNodeType.Line))node.text=Text("ven26.first_support."+i,lines[i++]);
            asset.Configure(IntroId,original.PresentationMode,original.ProtagonistProfile,null,original.StartNodeId,nodes);
            asset.ConfigureCompletionMessages(new[]{Text("ven26.first_support.help","Jonah puo usare Sostenere sugli ostacoli adatti. Usa il comando Interagisci: non serve tenere premuto.")});
            if(!asset.IsValid(out string error))throw new InvalidOperationException(error);AssetDatabase.CreateAsset(asset,IntroPath);return asset;
        }
        [Serializable] private sealed class NodeList{public List<DialogueNodeData> nodes;}
        private static void UpdateSupportReaction(DialogueAsset dialogue)
        {
            var nodes=dialogue.Nodes.ToList();
            foreach(var node in nodes.Where(n=>n.text.ItalianFallback.Contains("sostegno, non io")))node.text=Text("ven26.first_support.stable","Si'. Adesso la tengono i fermi, non io.");
            dialogue.Configure(dialogue.ConversationId,dialogue.PresentationMode,dialogue.ProtagonistProfile,dialogue.VisualNovelBackground,dialogue.StartNodeId,nodes);EditorUtility.SetDirty(dialogue);
        }
        private static LocalizedDialogueText Text(string key,string line){ChapterOneOpeningContentBuilder.AddText("Dialogue",key,line,line);var t=new LocalizedDialogueText();t.Configure(key,line,line);return t;}
        private static StoryCondition Condition(StoryConditionKind kind,string key,bool negate=false){var c=new StoryCondition();c.Configure(kind,key,configuredNegate:negate);return c;}
        private static StoryConditionSet Conditions(params StoryCondition[] values){var s=new StoryConditionSet();s.Configure(StoryConditionMatchMode.All,values);return s;}
        private static IEnumerable<string> Ids(string text)=>Regex.Matches(text,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static void RemoveWinchColliders(){string path=VeinsDungeonBuilder.Prefabs+"/VeinsWallWinch.prefab";var root=PrefabUtility.LoadPrefabContents(path);try{foreach(var c in root.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}}
        private static void Guard(){if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use isolated verification project.");}
        public static void RefreshNativeCollisionInIsolatedProject()
        {
            try
            {
                Guard();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsDungeonBuilder.RootName);
                VeinsBranchesBuilder.RefreshObservationCollision(world.Find(VeinsBranchesBuilder.RootName));
                VeinsPressureGalleryBuilder.WalkRamp(world.Find(VeinsPressureGalleryBuilder.RootName));
                var patch=JsonUtility.FromJson<Patch>(File.ReadAllText("VeinsStabilityPatch.json"));
                foreach(string name in new[]{"VeinsObservation","VeinsGalleryRise"})
                {
                    var t=world.Find((name=="VeinsObservation"?VeinsBranchesBuilder.RootName:VeinsPressureGalleryBuilder.RootName)+"/"+name);
                    foreach(var obj in t.GetComponentsInChildren<MeshCollider>().Cast<Object>().Concat(new[]{PrefabUtility.GetPrefabInstanceHandle(t.gameObject)}))
                    {string id=GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();if(id!="0"&&!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);}
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Collision refresh failed.");
                File.WriteAllText("VeinsStabilityPatch.json",JsonUtility.ToJson(patch,true));
                Debug.Log("VEINS NATIVE COLLISION REFRESHED: continuous ramps retained after canonical face trimming.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void TuneCameraInIsolatedProject()
        {
            try
            {
                Guard();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsDungeonBuilder.RootName);
                var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/PressureReturnSlopeCamera.asset");
                profile.Configure(new Vector3(0,2.5f,-3.2f),new Vector3(0,1.2f,0),62,7,9);EditorUtility.SetDirty(profile);
                var inlet=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ChannelInletCamera.asset");
                inlet.Configure(new Vector3(0,2.7f,4.8f),inlet.LookOffset,inlet.FieldOfView,7,9);EditorUtility.SetDirty(inlet);
                var channel=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ChannelCamera.asset");channel.Configure(new Vector3(0,3.15f,5.8f),channel.LookOffset,channel.FieldOfView,7,9);EditorUtility.SetDirty(channel);
                var outlet=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ChannelOutletCamera.asset");outlet.Configure(new Vector3(0,2.6f,4.4f),outlet.LookOffset,outlet.FieldOfView,7,9);EditorUtility.SetDirty(outlet);
                var bend=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/BendCamera.asset");bend.Configure(new Vector3(-3.8f,2.8f,4),bend.LookOffset,bend.FieldOfView,7,9);EditorUtility.SetDirty(bend);
                var slope=world.Find(VeinsPressureGalleryBuilder.RootName+"/Camera PressureReturnSlope");slope.position=new Vector3(25.5f,1,17);slope.GetComponent<BoxCollider>().size=new Vector3(3,8,14);
                var west=world.GetComponentsInChildren<CameraZone>().Single(z=>z.name=="Camera rampa ovest");
                west.Configure(AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/ColonyReturnCamera.asset"),west.CameraController,west.Priority);
                var patch=JsonUtility.FromJson<Patch>(File.ReadAllText("VeinsStabilityPatch.json"));
                foreach(var obj in new Object[]{slope,slope.GetComponent<BoxCollider>(),west}){string id=GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();if(!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);}
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText("VeinsStabilityPatch.json",JsonUtility.ToJson(patch,true));EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void StabilizeReserveCameras()
        {
            foreach(var entry in new[]{
                ("ReserveRampCamera",new Vector3(0,2.7f,-3.8f)),
                ("ReserveRoomCamera",new Vector3(.4f,3,-3.5f)),
                ("ReserveCommandCamera",new Vector3(.4f,3,-3.5f)),
                ("ReserveBasinCamera",new Vector3(.4f,3.5f,-3.5f))})
            {
                var profile=AssetDatabase.LoadAssetAtPath<CameraProfile>(VeinsDungeonBuilder.Data+"/"+entry.Item1+".asset");
                profile.Configure(entry.Item2,profile.LookOffset,profile.FieldOfView,7,9);EditorUtility.SetDirty(profile);
            }
        }
        public static void FinalizeInIsolatedProject()
        {
            try
            {
                Guard();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                var support=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CompanionSupportInteractable>(true)).Single();
                support.ConfigureRequirements(FirstBattitoLayoutMigration.SupportId,Conditions(
                    Condition(StoryConditionKind.EnvironmentalInteractionCompleted,ChapterOneVeinsContentBuilder.FirstDiscoveryId),
                    Condition(StoryConditionKind.DialogueCompleted,IntroId)));
                var patch=JsonUtility.FromJson<Patch>(File.ReadAllText("VeinsStabilityPatch.json"));
                string id=GlobalObjectId.GetGlobalObjectIdSlow(support).targetObjectId.ToString();
                if(!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);
                StabilizeReserveCameras();AssetDatabase.SaveAssets();
                EditorUtility.SetDirty(support);EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Support requirement save failed.");
                File.WriteAllText("VeinsStabilityPatch.json",JsonUtility.ToJson(patch,true));EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
