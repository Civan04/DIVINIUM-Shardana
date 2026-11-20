using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsClosureBuilder
    {
        public const string Model="VeinsBattleBackdrop";
        public const string OldBackdrop="Fondale - banchina del Collettore";
        public const string MusicRoot="Veins Music";
        public const string LoopPath="Assets/Audio/Music/Veins/Veins_Loop.wav";
        public const string SfxPath="Assets/Audio/World/Veins";
        [Serializable] private sealed class Patch {public List<string> allowedOriginalIds=new List<string>(),removedOriginalIds=new List<string>();}
        private static Patch patch;
        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard();AssetDatabase.Refresh();var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);var before=Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)).ToArray();patch=new Patch();
                var stage=Object.FindFirstObjectByType<CombatWorldStage>();var old=stage.transform.Find(OldBackdrop);
                if(stage.transform.Find(Model)!=null)throw new InvalidOperationException("Preserve the already authored backdrop; use explicit tuning.");
                if(old==null)throw new InvalidOperationException("Inspect the existing stage before replacing its scenery.");
                foreach(var c in old.GetComponentsInChildren<Component>(true))if(!(c is Transform||c is Renderer||c is MeshFilter||c is Collider||c is Light))throw new InvalidOperationException("Refuse to delete a functional component: "+c.GetType());
                Touch(stage.transform);Object.DestroyImmediate(old.gameObject);
                VeinsArrivalRoomBuilder.Import(Model,AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath));
                var model=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs+"/"+Model+".prefab"))).transform;model.SetParent(stage.transform,false);
                Water(stage.transform);Light(stage.transform,"Battle soft stone light",new Vector3(-6,5,-1),new Color(.91f,.83f,.67f),11,26);Light(stage.transform,"Battle canal reflection",new Vector3(5,4,11),new Color(.57f,.74f,.69f),9,28);
                var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");var musicGroup=mixer.FindMatchingGroups("Music").Single();var loop=PrologueMusicBuilder.Import(LoopPath);
                if(scene.GetRootGameObjects().Any(g=>g.name==MusicRoot))throw new InvalidOperationException("Preserve existing music configuration.");
                var music=new GameObject(MusicRoot);var player=music.AddComponent<NarrativeMusicPlayer>();player.Configure(music.AddComponent<AudioSource>(),music.AddComponent<AudioSource>(),musicGroup);
                var controller=music.AddComponent<SceneMusicController>();controller.Configure(player,loop);controller.ConfigureIntro(null,true);controller.ConfigureExplorationPolicy(true,GameProgressFlags.VeinsCleared);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save Veins closure patch.");
                var after=Ids(File.ReadAllText(VeinsDungeonBuilder.ScenePath)).ToHashSet();patch.removedOriginalIds=before.Where(id=>!after.Contains(id)).ToList();File.WriteAllText("VeinsClosurePatch.json",JsonUtility.ToJson(patch,true));
                Debug.Log("VEINS CLOSURE BUILT: founded native battle quay, preserved eight fighters/camera/HUD and approved scene-owned exploration music.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Touch(Object o){string id=GlobalObjectId.GetGlobalObjectIdSlow(o).targetObjectId.ToString();if(id!="0"&&!patch.allowedOriginalIds.Contains(id))patch.allowedOriginalIds.Add(id);}
        public static void ReimportBackdropInIsolatedProject()
        {
            try { VeinsRefinementBuilder.Guard();AssetDatabase.Refresh();VeinsArrivalRoomBuilder.Import(Model,AssetDatabase.LoadAssetAtPath<Material>(VeinsArrivalRoomBuilder.MaterialPath));AssetDatabase.SaveAssets();EditorApplication.Exit(0); }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void ConfigureApprovedImportsInIsolatedProject()
        {
            try { VeinsRefinementBuilder.Guard();AssetDatabase.Refresh();foreach(var p in Directory.GetFiles(SfxPath,"*.ogg"))ImportEffect(p);AssetDatabase.SaveAssets();EditorApplication.Exit(0); }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void AddApprovedEffectsInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); AssetDatabase.Refresh();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                patch=JsonUtility.FromJson<Patch>(File.ReadAllText("VeinsClosurePatch.json"));
                var group=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer").FindMatchingGroups("SFX").Single();
                var steps=new[]{"00","02","06","09"}.Select(n=>ImportEffect(SfxPath+"/footstep"+n+".ogg")).ToArray();
                var metal=ImportEffect(SfxPath+"/impactMetal_light_000.ogg");
                foreach(var actor in new[]{Object.FindFirstObjectByType<PlayerMotor>().gameObject,Object.FindFirstObjectByType<CompanionFollower>().gameObject})
                {
                    if(actor.GetComponent<WorldFootstepAudio>()!=null)throw new InvalidOperationException("Preserve existing footstep configuration.");
                    Touch(actor);Touch(actor.transform);
                    var output=Output(actor.transform,"Footsteps - SFX",group,actor.GetComponent<PlayerMotor>()!=null?.18f:.1f);
                    actor.AddComponent<WorldFootstepAudio>().Configure(output,steps);
                }
                int count=0;
                foreach(var mechanism in Object.FindObjectsByType<WorldMechanismPresentation>(FindObjectsSortMode.None))
                {
                    var data=new SerializedObject(mechanism);var parts=data.FindProperty("parts");
                    var moving=Enumerable.Range(0,parts.arraySize).Select(i=>parts.GetArrayElementAtIndex(i)).FirstOrDefault(p=>p.FindPropertyRelative("blocker").objectReferenceValue!=null);
                    if(moving==null)continue;
                    var part=(Transform)moving.FindPropertyRelative("transform").objectReferenceValue;if(part==null)continue;
                    Touch(mechanism.transform);
                    var output=Output(mechanism.transform,"Opening contact - SFX",group,.24f);output.transform.position=part.position+Vector3.up*.5f;
                    output.gameObject.AddComponent<WorldMechanismContactAudio>().Configure(mechanism,output,metal);count++;
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save approved world effects.");
                File.WriteAllText("VeinsClosurePatch.json",JsonUtility.ToJson(patch,true));
                Debug.Log("VEINS APPROVED EFFECTS BUILT: two distance-driven footstep emitters, "+count+" mechanical completion contacts. No water effect.");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static AudioClip ImportEffect(string path)
        {
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;
            var serialized=new SerializedObject(importer);
            var normalize=serialized.FindProperty("m_Normalize")??serialized.FindProperty("normalize");
            if(normalize==null)throw new InvalidOperationException("Inspect this Unity importer's normalization property before changing the approved audio.");
            normalize.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();
            var settings=importer.defaultSampleSettings;settings.preloadAudioData=true;settings.compressionFormat=AudioCompressionFormat.PCM;settings.loadType=AudioClipLoadType.DecompressOnLoad;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        private static AudioSource Output(Transform parent,string name,AudioMixerGroup group,float volume)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);var output=t.gameObject.AddComponent<AudioSource>();output.outputAudioMixerGroup=group;output.playOnAwake=false;output.loop=false;output.spatialBlend=1;output.volume=volume;output.dopplerLevel=0;output.minDistance=1.5f;output.maxDistance=14;output.rolloffMode=AudioRolloffMode.Linear;return output;
        }
        private static IEnumerable<string> Ids(string s)=>Regex.Matches(s,@"^--- !u!\d+ &(-?\d+)",RegexOptions.Multiline).Cast<Match>().Select(m=>m.Groups[1].Value);
        private static void Light(Transform root,string name,Vector3 position,Color color,float intensity,float range)
        {var t=new GameObject(name).transform;t.SetParent(root,false);t.localPosition=position;var light=t.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;}
        private static void Water(Transform root)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int x=-39;x<39;x+=2)for(float z=7.5f;z<13.5f;z+=2){int k=v.Count;foreach(var p in new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}){v.Add(new Vector3(x+p.x*2,-.62f,z+p.y*2));uv.Add(new Vector2(x*.5f+p.x,z*.5f+p.y));}triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
            var mesh=new Mesh{name="Vene - battle canal"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeinsDungeonBuilder.Data+"/BattleCanal.asset");
            var t=new GameObject("Battle canal - shared stylized water").transform;t.SetParent(root,false);t.gameObject.layer=4;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(VeinsDungeonBuilder.Data+"/ChannelWater.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
