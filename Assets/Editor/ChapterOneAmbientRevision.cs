using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneAmbientRevision
    {
        public const string Folder = "Assets/Audio/World/Exterior";
        public const string RootName = "Ambienti sonori C1 - esterni e rifugio";
        public static void Build()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); AssetDatabase.Refresh();
                foreach (var path in Directory.GetFiles(Folder,"*.wav"))
                {
                    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                    var settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings; importer.SaveAndReimport();
                }
                ApplyToExistingScenes(); AssetDatabase.SaveAssets();
                Debug.Log("C1 AMBIENT REVISION BUILT: authorized exterior field recordings, approved final music preserved."); EditorApplication.Exit(0);
            }
            catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        internal static void ApplyToExistingScenes()
        {
            foreach(var path in new[]{ChapterOneTerritoryBuilder.ScenePath,ChapterOneAlphaClosureBuilder.House})
                Apply(path,path==ChapterOneAlphaClosureBuilder.House);
            Credits();
            ChapterOneFinalMusicRevision.ApplyToExistingScenes();
        }
        private static void Apply(string path,bool house)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var nodes = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach(var old in nodes.Where(t=>t.name==RootName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var legacy = nodes.Where(t=>t!=null&&t.name=="Audio finale C1").Select(t=>t.GetComponent<WorldAmbienceAudio>()).FirstOrDefault(a=>a!=null);
            if(legacy!=null) { var source=legacy.Source; Object.DestroyImmediate(legacy); if(source!=null) Object.DestroyImmediate(source); }
            var root=new GameObject(RootName).transform;
            var player=nodes.Where(t=>t!=null).Select(t=>t.GetComponent<PlayerMotor>()).Single(p=>p!=null);
            var progress=nodes.Where(t=>t!=null).Select(t=>t.GetComponent<GameProgressSaveComponent>()).Single(p=>p!=null);
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer").FindMatchingGroups("SFX").Single();
            WorldAmbienceAudio Layer(string name,string clip,float gain,Bounds[] regions=null,bool daylight=false,Vector2 calls=default)
            {
                var go=new GameObject(name); go.transform.SetParent(root,false);
                var source=go.AddComponent<AudioSource>(); source.playOnAwake=false; source.spatialBlend=0; source.dopplerLevel=0;
                source.volume=0; source.outputAudioMixerGroup=mixer; source.maxDistance=32;
                var ambience=go.AddComponent<WorldAmbienceAudio>();
                ambience.Configure(source,AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"/"+clip+".wav"),player.transform,null,null,progress,"",gain,gain,.5f);
                ambience.ConfigureExterior(true,daylight,calls,regions!=null);
                if(regions!=null) ambience.ConfigureWaterRegions(regions);
                return ambience;
            }
            if(house) Layer("Vento filtrato attraverso le imposte","IndoorWind_Loop",.13f);
            else
            {
                var layout=TerritoryScaleStudyBuilder.Read();
                var trees=TerritoryScaleStudyBuilder.ReadDressing().woods.SelectMany(w=>w.trees).Select(t=>t.position);
                var regions=trees.GroupBy(p=>new Vector2Int(Mathf.FloorToInt(p.x/32),Mathf.FloorToInt(p.z/32))).Select(group=>{
                    var b=new Bounds(group.First(),Vector3.zero);foreach(var p in group)b.Encapsulate(p);
                    b.Expand(new Vector3(12,120,12));return b;}).ToArray();
                Layer("Vento delle radure","Wind_Loop",.23f);
                Layer("Fruscii ai margini dei boschi","Foliage_Loop",.19f,regions);
                Layer("Richiami diurni occasionali","Birds_Call",.15f,regions,true,new Vector2(24,42));
                Layer("Acqua calma della laguna","Lagoon_Loop",.34f,new[]{new Bounds(layout.shore.origin,new Vector3(100,120,100))});
                Layer("Acqua sulla costa di Mari Ermi","Lagoon_Loop",.22f,new[]{new Bounds(new Vector3(-155,0,0),new Vector3(24,120,180))});
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
        }
        private static void Credits()
        {
            foreach(var collectionName in new[]{"UI_Credits","UI_Story"})
            {
                var collection=LocalizationEditorSettings.GetStringTableCollection(collectionName);
                if(collection==null) continue;
                foreach(var table in collection.StringTables)
                {
                    bool italian=table.LocaleIdentifier.Code=="it";
                    foreach(var entry in table.Values.Where(e=>e.LocalizedValue.Contains("Nox_Sound")&&!e.LocalizedValue.Contains("Thimras")).ToArray())
                        ((StringTableEntry)entry).Value = entry.LocalizedValue + (italian ? "\nAmbienti esterni: Thimras (OpenGameArt Park ambiences), TRP (Freesound 573163), Anya_Media (523389), otad (266601) - CC0. Estratti adattati; non registrazioni sarde." :
                            "\nOutdoor ambience: Thimras (OpenGameArt Park ambiences), TRP (Freesound 573163), Anya_Media (523389), otad (266601) - CC0. Adapted excerpts; not Sardinian recordings.");
                    EditorUtility.SetDirty(table);
                }
            }
        }
    }
}
