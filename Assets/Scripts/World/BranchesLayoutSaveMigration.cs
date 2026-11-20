using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -700)]
    public sealed class BranchesLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.branches_layout";
        public const string DrainId = "inv_c1_ven_opt_01";
        public static readonly Vector3 Origin = new Vector3(2, -3, -31);
        public static readonly Vector3 SafeReserve = new Vector3(12, -2.975f, -22.5f);
        public static readonly Vector3 SafeStore = new Vector3(32, -1.475f, -6);
        public static readonly Vector3 SafeObservation = new Vector3(6, .025f, 16);
        public static readonly Rect Pool = Rect.MinMaxRect(5, -28.25f, 11, -24.25f);
        public static readonly Rect[] NewFootprints = {
            Rect.MinMaxRect(2,-31,14,-21), Rect.MinMaxRect(6,-21,10,-10),
            Rect.MinMaxRect(22,-8,28,-4), Rect.MinMaxRect(28,-9.5f,36,-2.5f),
            Rect.MinMaxRect(3,14,18,18)
        };
        public static readonly Rect[] Retired = {
            Rect.MinMaxRect(22,-8,30,-4),Rect.MinMaxRect(28,-14,32,-4),Rect.MinMaxRect(26,-18,34,-10),
            Rect.MinMaxRect(14,14,18,20),Rect.MinMaxRect(12,20,20,26)
        };
        private static bool Contains(Rect r,float x,float z) => x>=r.xMin&&x<=r.xMax&&z>=r.yMin&&z<=r.yMax;
        public static bool Owns(float x,float z) => NewFootprints.Concat(Retired).Any(r=>Contains(r,x,z));
        public static bool GroundAt(float x,float z,bool drained,out float height)
        {
            height=-2.975f;
            if(!NewFootprints.Any(r=>Contains(r,x,z)))return false;
            if(x>=22){height=-1.475f;return true;}
            if(z>=14)
            {
                if(z<14.6f && x<14)return false;
                height=x>=14?-1.475f:x<=9?.025f:-1.475f+(14-x)*1.5f/5;
                return true;
            }
            if(z>=-21){height=Mathf.Lerp(-2.975f,-1.475f,(z+21)/11);return true;}
            if(x>=9&&x<=11&&z>=-27&&z<=-23)
            {if(!drained && z< -23)return false;height=Mathf.Lerp(-4.075f,-2.975f,(z+27)/4);return true;}
            if(Contains(Pool,x,z)){height=-4.075f;return drained;}
            return true;
        }
        public void CaptureSave(GameSaveData data)
        {data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="1"});}
        public void RestoreSave(GameSaveData data)=>Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if(data==null||data.sceneName!="Chapter01_Veins"||data.customData.Any(e=>e?.key==VersionKey&&e.value=="1"))return false;
            bool won=data.customData.Any(e=>e?.key=="world.exploration.encounter.gf01_veins_patrol"&&e.value=="1");
            bool drained=data.customData.Any(e=>e?.key=="world.exploration.interaction."+DrainId&&e.value=="1");
            Vector3 Safe(Vector3 p)
            {
                if(!Owns(p.x,p.z))return p;
                bool edge=Rect.MinMaxRect(4.5f,-28.75f,11.5f,-23.75f).Contains(new Vector2(p.x,p.z));
                if(GroundAt(p.x,p.z,drained,out float floor)&&Mathf.Abs(p.y-floor)<.8f&&(!edge||drained&&p.x>5.5f&&p.x<10.5f&&p.z>-27.75f&&p.z< -24.75f))
                    return new Vector3(p.x,floor,p.z);
                return !won?PatrolLayoutSaveMigration.SafeBefore:p.z>=14?SafeObservation:p.x>=22?SafeStore:SafeReserve;
            }
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(Safe(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName)data.checkpoint.position=new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.Add(new SaveKeyValue{key=VersionKey,value="1"});return true;
        }
    }
}
