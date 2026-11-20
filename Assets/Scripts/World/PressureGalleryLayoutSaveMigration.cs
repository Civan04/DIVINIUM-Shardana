using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -650)]
    public sealed class PressureGalleryLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey="world.veins.pressure_gallery_layout";
        public const string GalleryId="pz_c1_ven_02";
        public const string ShortcutId="gf01_veins_shortcut";
        public const string CheckpointId="gf01_veins_checkpoint";
        public static readonly Vector3 Origin=new Vector3(22,-1.5f,2);
        public static readonly Vector3 SafeBefore=new Vector3(35,-1.475f,12);
        public static readonly Vector3 SafeJunction=new Vector3(54,.025f,26);
        public static readonly Vector3 SafeCheckpoint=new Vector3(54,.025f,34);
        public static readonly Vector3 SafeAfter=new Vector3(54,.025f,48);
        public static readonly Vector3 ReturnEntry=new Vector3(25.5f,-1.475f,8);
        public static readonly Rect SealedCollectorReturn=Rect.MinMaxRect(20,14,24,16);
        public static readonly Rect[] Footprints={
            Rect.MinMaxRect(22,6,28,10),Rect.MinMaxRect(28,2,52,14),Rect.MinMaxRect(52,10,56,22),
            Rect.MinMaxRect(50,22,58,30),Rect.MinMaxRect(38,24,50,28),Rect.MinMaxRect(30,22,38,30),
            Rect.MinMaxRect(24,24,30,28),Rect.MinMaxRect(24,10,27,24),Rect.MinMaxRect(52,30,56,36),
            Rect.MinMaxRect(48,36,60,46),Rect.MinMaxRect(52,46,64,50),Rect.MinMaxRect(48,46,52,50),Rect.MinMaxRect(45,46,48,51)
        };
        public static readonly Rect[] Retired={
            Rect.MinMaxRect(22,6,28,10),Rect.MinMaxRect(28,-2,52,10),Rect.MinMaxRect(48,10,52,20),
            Rect.MinMaxRect(44,20,56,28),Rect.MinMaxRect(26,20,44,28),Rect.MinMaxRect(28,14,32,20),
            Rect.MinMaxRect(20,12,32,16),Rect.MinMaxRect(48,28,52,31),Rect.MinMaxRect(44,31,56,41),
            Rect.MinMaxRect(48,40,64,44),Rect.MinMaxRect(48,43,52,49)
        };
        private static bool Contains(Rect r,float x,float z)=>x>=r.xMin&&x<=r.xMax&&z>=r.yMin&&z<=r.yMax;
        public static bool Owns(float x,float z)
        {
            if(Contains(SealedCollectorReturn,x,z))return true;
            if(CollectorLayoutSaveMigration.Owns(x,z)&&!CollectorLayoutSaveMigration.IsReturnRamp(x,z))return false;
            if(BranchesLayoutSaveMigration.Owns(x,z))return false;
            return Contains(Rect.MinMaxRect(47.5f,35.5f,60.5f,46.5f),x,z)||Footprints.Concat(Retired).Any(r=>Contains(r,x,z));
        }
        public static bool GroundAt(float x,float z,out float height)
        {
            height=-1.475f;
            // The retained M footprint abuts L: its shared wall is not an extra exit.
            if(x>=60&&x<=60.5f&&z>=36&&z<=46)return false;
            if(z>=46&&z<=46.5f&&(x<52||x>56)&&x>=48&&x<=60.5f)return false;
            if(!Footprints.Any(r=>Contains(r,x,z)))return false;
            if(x>=28&&x<=52&&z>=2&&z<=14)return z>=10||x<=31&&z>=6;
            if(x>=52&&x<=56&&z>=14&&z<=22){height=-1.475f+(z-14)*1.5f/8;return true;}
            if(x>=24&&x<=27&&z>=16&&z<=24){height=-1.475f+(z-16)*1.5f/8;return true;}
            if(x>=45&&x<=48&&z>=46&&z<=51)return true;
            if(x>=48&&x<=52&&z>=46&&z<=50){height=-1.475f+(x-48)*1.5f/4;return true;}
            if(z>=22)height=.025f;
            return true;
        }
        public void CaptureSave(GameSaveData data)
        {data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="2"});}
        public void RestoreSave(GameSaveData data)=>Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if(data==null||data.sceneName!="Chapter01_Veins"||data.customData.Any(e=>e?.key==VersionKey&&e.value=="2"))return false;
            bool Has(string prefix,string id)=>data.customData.Any(e=>e?.key==prefix+id&&e.value=="1");
            bool ready=Has("world.exploration.interaction.",GalleryId);
            bool won=Has("world.exploration.encounter.",CheckpointId),shortcut=Has("world.exploration.shortcut.",ShortcutId);
            bool patrol=Has("world.exploration.encounter.","gf01_veins_patrol");
            Vector3 Safe(Vector3 p)
            {
                if(!Owns(p.x,p.z))return p;
                if(!patrol&&!ready&&!won)return PatrolLayoutSaveMigration.SafeBefore;
                if(Contains(SealedCollectorReturn,p.x,p.z))return ReturnEntry;
                bool beyondSluice=p.x>=47.4f&&p.z>=10&&p.z<=14;
                bool upper=p.z>=22&&p.z<46;
                bool lowerReturn=p.x>=24&&p.x<=27&&p.z<22;
                bool phase=(!beyondSluice||ready)&&(!upper||ready)&&(!(p.z>=46)||won);
                if(lowerReturn&&!shortcut)phase=p.z<21.4f;
                if(phase&&GroundAt(p.x,p.z,out float y)&&Mathf.Abs(p.y-y)<.65f)return new Vector3(p.x,y,p.z);
                if(won)return SafeAfter;
                if(ready)return SafeJunction;
                return SafeBefore;
            }
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(Safe(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName)data.checkpoint.position=new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="2"});return true;
        }
    }
}
