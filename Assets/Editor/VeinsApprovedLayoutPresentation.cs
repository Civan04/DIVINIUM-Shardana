using System;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class VeinsApprovedLayoutBuilder
    {
        private static void Cameras(Transform world,PlayerMotor player)
        {
            var controller=Object.FindFirstObjectByType<ZoneCameraController>();
            CameraProfile Profile(string name,Vector3 offset){string path=Data+"/Approved"+name+"Camera.asset";var p=AssetDatabase.LoadAssetAtPath<CameraProfile>(path);if(p==null){p=ScriptableObject.CreateInstance<CameraProfile>();AssetDatabase.CreateAsset(p,path);}p.Configure(offset,new Vector3(0,1.1f,0),60,7,8);EditorUtility.SetDirty(p);return p;}
            var fallback=Profile("Default",new Vector3(0,2.8f,-4));controller.Configure(player.transform,fallback,true);controller.ConfigureStability(.22f,42,.25f);
            foreach(var room in layout.plan.rooms){var b=room.box;var c=At(b[0]+b[2]/2,b[1]+b[3]/2);var offset=room.id=="C"||room.id=="I"?new Vector3(-4,2.8f,0):new Vector3(0,room.id=="D"?3.3f:2.8f,room.id=="D"?-5:-3.5f);
                var t=Group(world,"Camera "+room.id,c+Vector3.up);var box=t.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(b[2],16,b[3]);var zone=t.gameObject.AddComponent<CameraZone>();zone.Configure(Profile(room.id,offset),controller,100);zone.ConfigureBoundaryStability(.3f);
            }
            foreach(var data in new[]{new[]{14f,141f,8f,94f},new[]{78f,106f,4f,8f},new[]{89f,100f,22f,4f},new[]{94f,76f,4f,32f},new[]{130f,76f,4f,32f},new[]{132f,116f,8f,32f}}){bool horizontal=data[2]>data[3];var t=Group(world,"Camera corridoio "+data[0]+" "+data[1],At(data[0],data[1])+Vector3.up);var b=t.gameObject.AddComponent<BoxCollider>();b.isTrigger=true;b.size=new Vector3(data[2],16,data[3]);var z=t.gameObject.AddComponent<CameraZone>();z.Configure(Profile("Corridor"+data[0]+"_"+data[1],horizontal?new Vector3(3.3f,2.7f,0):new Vector3(0,2.7f,-3.5f)),controller,80);z.ConfigureBoundaryStability(.35f);}
            foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.CompareTag("MainCamera"))){var data=c.GetUniversalAdditionalCameraData();data.requiresDepthTexture=true;data.requiresColorTexture=true;data.renderPostProcessing=true;}
        }
        private static void Lighting(Transform world)
        {
            var root=Group(world,"Luci artificiali coerenti",Vector3.zero);
            Physics.SyncTransforms();var mounted=new System.Collections.Generic.List<Vector3>();
            void Lamp(float x,float y,Vector3 inward,float range=12){
                float floor=Height(x+inward.x*.1f,y-inward.z*.1f);
                var intended=At(x,y,floor)+Vector3.up*1.8f;
                if(mounted.Any(p=>Vector3.Distance(p,intended)<5.5f))return;
                var hit=Physics.RaycastAll(intended+inward*.65f,-inward,1.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Where(h=>h.collider is MeshCollider&&Vector3.Dot(h.normal,inward)>.8f).OrderBy(h=>h.distance).FirstOrDefault();
                if(hit.collider==null)return;
                var pos=hit.point+inward*.055f;int index=mounted.Count;mounted.Add(pos);
                var fixture=Native(root,"VeinsLamp",pos,Quaternion.LookRotation(inward).eulerAngles.y);foreach(var c in fixture.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
                var flame=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Shared/LowPolyFlame.prefab");if(flame!=null&&fixture.GetComponentInChildren<WorldFlamePresentation>()==null){var f=(GameObject)PrefabUtility.InstantiatePrefab(flame);f.transform.SetParent(fixture,false);f.transform.localPosition=new Vector3(0,.49f,.31f);}
                var l=Group(root,"Luce calda "+index,pos+inward*.36f+Vector3.up*.85f).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.78f,.52f);l.range=range;l.intensity=6.5f;l.shadows=index==0?LightShadows.Soft:LightShadows.None;l.shadowCustomResolution=128;l.shadowBias=.035f;
                CellsRenderingOptimizer.ConfigureFixture(l);
            }
            foreach(var r in layout.plan.rooms){var b=r.box;bool large=Mathf.Max(b[2],b[3])>=20;
                if(Mathf.Max(b[2],b[3])<12){Lamp(b[0],b[1]+1.5f,Vector3.right);Lamp(b[0]+b[2],b[1]+b[3]-1.5f,Vector3.left);continue;}
                foreach(float fraction in large?new[]{.25f,.75f}:new[]{.5f}){
                    float range=large?15:12;
                    Lamp(b[0],b[1]+b[3]*fraction,Vector3.right,range);Lamp(b[0]+b[2],b[1]+b[3]*fraction,Vector3.left,range);
                    float northX=r.id=="Q"?(fraction<.5f?108:116):b[0]+b[2]*fraction;
                    Lamp(northX,b[1],Vector3.back,range);Lamp(b[0]+b[2]*fraction,b[1]+b[3],Vector3.forward,range);
                }
            }
            int side=0;for(float y=98;y<188;y+=9){bool west=side++%2==0;Lamp(west?10:18,y,west?Vector3.right:Vector3.left);}
            foreach(var p in new[]{new Vector2(70,110),new Vector2(70,158),new Vector2(84,98),new Vector2(96,98)})Lamp(p.x,p.y,Vector3.back);
            foreach(var p in new[]{new Vector2(86,118),new Vector2(86,166),new Vector2(104,92),new Vector2(120,92)})Lamp(p.x,p.y,Vector3.forward);
            foreach(var p in new[]{new Vector2(128,108),new Vector2(128,120),new Vector2(92,70),new Vector2(92,82),new Vector2(108,50)})Lamp(p.x,p.y,Vector3.right);
            foreach(var p in new[]{new Vector2(136,114),new Vector2(136,132),new Vector2(132,70),new Vector2(132,82),new Vector2(116,56)})Lamp(p.x,p.y,Vector3.left);
            DawnApertures(root);
            CollectorLighting(root);
            Debug.Log("VEINS LIGHTING: "+mounted.Count+" warm wall fixtures, fitted dawn aperture lights and nine steady collector accents; one shadow-casting point.");
        }
        private static void Map(Transform world,PlayerMotor player)
        {
            var map=Object.FindFirstObjectByType<MapSystemController>();var area=map.AreaDefinition;
            area.Configure("gf01_veins_approved_20261118",new Bounds(new Vector3(18,-4,33),new Vector3(146,40,186)),22,45,12,256,new Color(.08f,.11f,.1f));area.ConfigureIndoorCutaway(true,2.5f);
            var markers=layout.plan.rooms.Select(r=>{var m=new MapMarkerDefinition();m.Configure("veins.room."+r.id,"veins.room."+r.id,CreatureRoomName(r),CreatureRoomName(r),"veins.room.description","","",At(r.at[0],r.at[1]),MapMarkerCategory.Landmark,new Color(.7f,.55f,.32f),false,false,true);return m;}).ToArray();area.SetMarkers(markers);EditorUtility.SetDirty(area);
        }
        private static void Audio(Transform world,PlayerMotor player)
        {
            var existing=Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsInactive.Include,FindObjectsSortMode.None);if(existing.Length==0)return;
            var original=existing[0];var data=new SerializedObject(original);var clip=data.FindProperty("loop").objectReferenceValue as AudioClip;
            foreach(var zone in waterByZone.Where(z=>z.Key!="E_pozze")){
            var copy=Object.Instantiate(original.gameObject,world);copy.name="Ambiente idraulico - "+zone.Key;var a=copy.GetComponent<WorldAmbienceAudio>();
            var flow=logicRoot.GetComponents<WorldWaterFlowPresentation>().FirstOrDefault(f=>{var refs=new SerializedObject(f).FindProperty("surfaces");return Enumerable.Range(0,refs.arraySize).Any(i=>zone.Value.Contains(refs.GetArrayElementAtIndex(i).objectReferenceValue as Renderer));});
            a.Configure(copy.GetComponent<AudioSource>(),clip,player.transform,zone.Value.ToArray(),flow,Object.FindFirstObjectByType<GameProgressSaveComponent>(),GameProgressFlags.VeinsCleared,.015f,.055f,.6f);
            a.ConfigureDrain(exploration,zone.Key=="G"?ChapterOneVeinsContentBuilder.DrainId:ChapterOneVeinsContentBuilder.DamId,zone.Key=="G"?ChapterOneVeinsContentBuilder.DamId:null);
            a.ConfigureWaterRegions(WaterRegions(layout.water.Single(z=>z.id==zone.Key)));}
            foreach(var old in existing)Object.DestroyImmediate(old.gameObject);
            var contact=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/World/Veins/impactMetal_light_000.ogg");
            var mixer=player.GetComponentInChildren<WorldFootstepAudio>().Source.outputAudioMixerGroup;
            foreach(var motion in motions.Values){var output=motion.gameObject.AddComponent<AudioSource>();output.outputAudioMixerGroup=mixer;output.playOnAwake=false;output.spatialBlend=1;output.maxDistance=12;output.volume=.2f;output.dopplerLevel=0;motion.gameObject.AddComponent<WorldMechanismContactAudio>().Configure(motion,output,contact);}
        }
        private static Bounds[] WaterRegions(WaterZone zone)
        {
            return zone.tiles.GroupBy(t=>Mathf.FloorToInt(t.x/3)+","+Mathf.FloorToInt(t.y/3)).Select(group=>{
                var first=group.First();var bounds=new Bounds(At(first.x,first.y,first.yLevel),Vector3.zero);
                foreach(var tile in group){bounds.Encapsulate(At(tile.x,tile.y,tile.yLevel));bounds.Encapsulate(At(tile.x+tile.width,tile.y+tile.height,tile.yLevel));}return bounds;
            }).ToArray();
        }
    }
}
