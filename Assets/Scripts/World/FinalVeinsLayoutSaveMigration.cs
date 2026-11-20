using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -550)]
    public sealed class FinalVeinsLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey="world.veins.final_layout";
        public const string EntrySupportId="gf01_veins_node_entry_support",ExitSupportId="gf01_veins_node_exit_support";
        public const string NodeId="gf01_veins_flow",DiscoveryId="gf01_three_currents_discovery";
        public static readonly Vector3 ExteriorDelta=new Vector3(-6,0,22);
        public static readonly Vector3 SafeFork=new Vector3(54,.025f,48),SafeNode=new Vector3(44,-1.475f,64);
        public static readonly Vector3 SafeService=new Vector3(50.6f,-1.475f,70),SafePlatform=new Vector3(36,-1.475f,78);
        public static readonly Vector3 SafePresidio=new Vector3(14,-1.475f,78),SafeDam=new Vector3(-19.5f,-2.975f,82);
        public static readonly Rect[] Footprints={
            R(52,46,64,50),R(64,46,68,50),R(68,44,78,52),R(42,46,52,50),R(42,50,46,58),R(42,58,46,62),
            R(24,62,48,80),R(48,63,48.6f,66),R(48.6f,63,52.6f,80),R(48,76,48.6f,79),R(8,76,24,80),
            R(-6,72,8,84),R(-14,76,-6,80),R(-18,76,-14,80),R(-40,72,-18,86),R(-32,86,-28,94),
            R(-40,90,-32,94),R(-40,94,-36,102),R(-42,102,-34,108)};
        public static readonly Rect[] Retired={R(59,40,69,48),R(28,49,52,69),R(24,49,28,69),R(34,69,38,76),R(-2,72,38,76),R(-2,66,2,72),R(-9,54,5,66),R(-15,58,-9,62),R(-37,55,-15,69),R(-34,69,-30,84),R(45,46,52,51)};
        [Serializable] private sealed class DiscoveryPayload {public int version=1;public int resolution;public string discoveredBits;}
        private static Rect R(float a,float b,float c,float d)=>Rect.MinMaxRect(a,b,c,d);
        private static bool In(Rect r,float x,float z)=>x>=r.xMin&&x<=r.xMax&&z>=r.yMin&&z<=r.yMax;
        public static bool Owns(float x,float z)
        {
            if(x>=47.4f&&x<=60.6f&&z<46)return false;
            return Footprints.Concat(Retired).Any(r=>In(r,x,z));
        }
        public static bool GroundAt(float x,float z,out float y)
        {
            y=-1.475f;if(!Footprints.Any(r=>In(r,x,z)))return false;
            if(z>=46&&z<=46.6f&&x>=48&&x<=60.6f&&(x<52||x>56))return false;
            if(In(R(24,62,48,80),x,z)&&z>66&&z<76&&!(x>=42&&x<=46&&(z<=68||z>=73)))return false;
            if(In(R(-37,74,-21,80),x,z))return false;
            if(x>=42&&x<=46&&z>=50&&z<=58){y=.025f-(z-50)*1.5f/8;return true;}
            if(z<=50||In(R(68,44,78,52),x,z)){y=.025f;return true;}
            if(In(R(-14,76,-6,80),x,z)){y=-2.975f+(x+14)*1.5f/8;return true;}
            if(x<=-14)y=-2.975f;return true;
        }
        public void CaptureSave(GameSaveData data)
        {data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="1"});}
        public void RestoreSave(GameSaveData data)=>Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if(data==null||data.sceneName!="Chapter01_Veins"||data.customData.Any(e=>e?.key==VersionKey&&e.value=="1"))return false;
            bool Has(string key)=>data.customData.Any(e=>e?.key==key&&e.value=="1");
            bool Interaction(string id)=>Has("world.exploration.interaction."+id);
            bool Won(string id)=>Has("world.exploration.encounter."+id);
            bool node=Has("world.puzzle.solved."+NodeId),checkpoint=Won("gf01_veins_checkpoint"),outlet=Won("gf01_veins_outlet_guard"),dam=Interaction("pz_c1_ven_04");
            // A previously completed Nodo already earned its return route; no new reward or rearm.
            if(node)foreach(string id in new[]{EntrySupportId,ExitSupportId})if(!Interaction(id))data.customData.Add(new SaveKeyValue{key="world.exploration.interaction."+id,value="1"});
            bool cleared=data.unlockedFlags.Any(f=>string.Equals(f,GameProgressFlags.VeinsCleared,StringComparison.OrdinalIgnoreCase));
            ReprojectDiscovery(data,cleared);
            Vector3 Safe(Vector3 p)
            {
                if(cleared&&p.z>=84)return p+ExteriorDelta;
                if(!Owns(p.x,p.z))return p;
                if(!checkpoint)return PressureGalleryLayoutSaveMigration.SafeJunction;
                bool entry=Interaction(EntrySupportId),exit=Interaction(ExitSupportId);
                bool phase=!(p.x>47.8f&&p.z>=63&&p.z<=80&&!entry)&&!(p.x<24&&p.z>=72&&!node)&&
                    !(p.x<-6&&p.z>=72&&!outlet)&&!(p.z>85.5f&&p.x<-20&&!dam);
                bool inMechanism=(Mathf.Abs(p.x-48.3f)<.6f&&((p.z>=62.7f&&p.z<=66.3f&&!entry)||(p.z>=75.7f&&p.z<=79.3f&&!exit)))||
                    (Mathf.Abs(p.x-24)<.6f&&p.z>=75.7f&&p.z<=80.3f&&!node)||
                    (Mathf.Abs(p.x+6)<.6f&&p.z>=75.7f&&p.z<=80.3f&&!outlet)||
                    (Mathf.Abs(p.z-86)<.6f&&p.x>=-32.3f&&p.x<=-27.7f&&!dam);
                if(phase&&!inMechanism&&GroundAt(p.x,p.z,out float floor)&&Mathf.Abs(p.y-floor)<.5f&&p.z<105.5f)return new Vector3(p.x,floor,p.z);
                if(outlet)return SafeDam;if(node)return SafePresidio;if(exit)return SafePlatform;if(entry)return SafeService;
                return p.z>=58?SafeNode:SafeFork;
            }
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(Safe(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName)data.checkpoint.position=new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="1"});return true;
        }
        private static void ReprojectDiscovery(GameSaveData data,bool cleared)
        {
            var entry=data.customData.FirstOrDefault(e=>e?.key=="map.discovery.gf01_veins_layout2");if(entry==null||string.IsNullOrEmpty(entry.value))return;
            try
            {
                var p=JsonUtility.FromJson<DiscoveryPayload>(entry.value);if(p==null||p.resolution<32||p.resolution>256||string.IsNullOrEmpty(p.discoveredBits))return;
                byte[] old=Convert.FromBase64String(p.discoveredBits);int n=p.resolution;if(old.Length*8<n*n)return;var next=new byte[(n*n+7)/8];
                for(int z=0;z<n;z++)for(int x=0;x<n;x++)
                {
                    float wx=-84+(x+.5f)*168/n,wz=-52+(z+.5f)*200/n;
                    if(cleared&&wz>=84){if(wz<106)continue;wx-=ExteriorDelta.x;wz-=ExteriorDelta.z;}
                    if(wx<-84||wx>=76||wz<-52||wz>=124)continue;
                    int sx=Mathf.FloorToInt((wx+84)/160*n),sz=Mathf.FloorToInt((wz+52)/176*n),source=sz*n+sx;
                    if((old[source>>3]&(1<<(source&7)))!=0){int target=z*n+x;next[target>>3]|=(byte)(1<<(target&7));}
                }
                p.discoveredBits=Convert.ToBase64String(next);entry.value=JsonUtility.ToJson(p);
            }
            catch(ArgumentException){ /* The regular map restore handles an invalid payload. */ }
            catch(FormatException){ /* Preserve corrupt legacy data for the regular restore guard. */ }
        }
    }
}
