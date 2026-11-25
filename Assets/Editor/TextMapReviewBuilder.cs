using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Mapping;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class TextMapReviewBuilder
    {
        [Serializable] private sealed class Change { public string path,property,before,after; }
        [Serializable] private sealed class Report { public List<Change> changes=new List<Change>();public string[] arenaNpcs;public float stoneTop,cutawayBottom; }
        private static readonly Report report=new Report();
        private static bool Normalize(Object value,string path)
        {
            if(value==null)return false;
            var serialized=new SerializedObject(value);var p=serialized.GetIterator();bool changed=false;
            while(p.Next(true))if(p.propertyType==SerializedPropertyType.String&&p.name=="italianFallback"){
                string before=p.stringValue,after=ItalianOrthography.Correct(before);
                if(before!=after){report.changes.Add(new Change{path=path,property=p.propertyPath,before=before,after=after});p.stringValue=after;changed=true;}
                var english=serialized.FindProperty(p.propertyPath.Substring(0,p.propertyPath.Length-"italianFallback".Length)+"englishFallback");
                if(english!=null&&english.stringValue!=after&&ItalianOrthography.Correct(english.stringValue)==after){report.changes.Add(new Change{path=path,property=english.propertyPath,before=english.stringValue,after=after});english.stringValue=after;changed=true;}
            }
            if(changed){serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(value);}return changed;
        }
        private static bool Normalize(GameObject root,string path)
        {bool changed=false;foreach(var value in root.GetComponentsInChildren<MonoBehaviour>(true))changed|=Normalize(value,path);return changed;}
        public static void ApplyInIsolatedProject()
        {
            try{
                if(!Application.isBatchMode||Application.companyName!="Divinium Save Verification")throw new InvalidOperationException("Use the isolated verification project.");
                report.changes.Clear();if(File.Exists("Library/TextMapReview/TextChanges.json"))report.changes.AddRange(JsonUtility.FromJson<Report>(File.ReadAllText("Library/TextMapReview/TextChanges.json")).changes);VeinsApprovedLayoutBuilder.ImportTextReviewModels();
                foreach(var collection in LocalizationEditorSettings.GetStringTableCollections())foreach(var table in collection.StringTables.Where(t=>t.LocaleIdentifier.Code=="it")){
                    var english=collection.StringTables.FirstOrDefault(t=>t.LocaleIdentifier.Code=="en");
                    bool dirty=false;foreach(var entry in table.Values){string before=entry.Value,after=ItalianOrthography.Correct(before);var copy=english?.GetEntry(entry.Key);if(copy!=null&&copy.Value!=after&&ItalianOrthography.Correct(copy.Value)==after){report.changes.Add(new Change{path=AssetDatabase.GetAssetPath(english),property=entry.Key,before=copy.Value,after=after});copy.Value=after;EditorUtility.SetDirty(english);}if(before==after)continue;report.changes.Add(new Change{path=AssetDatabase.GetAssetPath(table),property=entry.Key,before=before,after=after});entry.Value=after;dirty=true;}if(dirty)EditorUtility.SetDirty(table);
                }
                foreach(string guid in AssetDatabase.FindAssets("t:ScriptableObject",new[]{"Assets/Dialogue","Assets/GameData","Assets/Resources","Assets/Mapping"})){
                    string path=AssetDatabase.GUIDToAssetPath(guid);foreach(var value in AssetDatabase.LoadAllAssetsAtPath(path))Normalize(value,path);
                }
                foreach(string guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"})){
                    string path=AssetDatabase.GUIDToAssetPath(guid);var root=PrefabUtility.LoadPrefabContents(path);
                    try{if(Normalize(root,path))PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                foreach(string guid in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes/Story/Chapter01"})){
                    string path=AssetDatabase.GUIDToAssetPath(guid);var scene=EditorSceneManager.OpenScene(path);bool changed=false;
                    foreach(var root in scene.GetRootGameObjects())changed|=Normalize(root,path);
                    if(path==VeinsDungeonBuilder.ScenePath){VeinsApprovedLayoutBuilder.MoveTextReviewDetails();changed=true;}
                    if(changed){EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save "+path);}
                }
                var arena=EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);var all=arena.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
                report.arenaNpcs=all.Select(t=>t.GetComponent<NpcMapMarker>()).Where(m=>m!=null).Select(m=>m.name).OrderBy(n=>n).ToArray();
                var stone=all.Single(t=>t.name=="Pietra del Tributo - Blockbench").GetComponentInChildren<Renderer>();report.stoneTop=stone.bounds.max.y;
                var area=AssetDatabase.LoadAssetAtPath<MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Arena.asset");ChapterOneArenaArtBuilder.ConfigureMap(area);EditorUtility.SetDirty(area);report.cutawayBottom=36-area.MapNearClipPlane(36,0);
                if(report.stoneTop>=report.cutawayBottom)throw new InvalidOperationException("The tribute stone is clipped by the map.");
                AssetDatabase.SaveAssets();string directory="Library/TextMapReview";Directory.CreateDirectory(directory);File.WriteAllText(Path.Combine(directory,"TextChanges.json"),JsonUtility.ToJson(report,true));
                Debug.Log("TEXT/MAP REVIEW PASS: "+report.changes.Count+" Italian corrections including untranslated copies, "+report.arenaNpcs.Length+" NPC markers; stone top="+report.stoneTop+", map slice="+report.cutawayBottom+". Existing English translations, IDs and game cameras retained.");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
    public static partial class VeinsApprovedLayoutBuilder
    {
        internal static void ImportTextReviewModels(){var material=AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath);ImportModel("VeinsChannelStraight",material);ImportModel("VeinsBlobPantry",material);}
        internal static void MoveTextReviewDetails()
        {
            ReadLayout();var world=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==RootName);
            foreach(var item in ReadDetails().items.Where(i=>i.id=="channel_pottery"||i.id=="f_pottery"))world.Find(DetailRootName+"/"+item.room+"/"+item.id).position=At(item.x,item.y);
            Physics.SyncTransforms();AuditDetailsCurrentScene(world);VeinsApprovedLayoutChecks.AuditGeometry();
        }
    }
}
