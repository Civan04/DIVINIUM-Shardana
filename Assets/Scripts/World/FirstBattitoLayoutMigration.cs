using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -900)]
    public sealed class FirstBattitoLayoutMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.first_battito_layout";
        public const string SupportId = "gf01_first_battito_support";
        private const string Prefix = "world.exploration.interaction.";
        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(e => e?.key == VersionKey);
            data.customData.Add(new SaveKeyValue {key=VersionKey,value="1"});
        }
        public void RestoreSave(GameSaveData data) => Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if (data == null || data.sceneName != "Chapter01_Veins" || data.customData.Any(e=>e?.key==VersionKey&&e.value=="1")) return false;
            bool Has(string key) => data.customData.Any(e=>string.Equals(e?.key,key,StringComparison.OrdinalIgnoreCase)&&e.value=="1");
            bool rearmed=Has(Prefix+"pz_c1_ven_01")||Has("world.exploration.encounter.gf01_veins_patrol");
            if (rearmed)
                foreach(string id in new[]{"gf01_first_battito_niche",SupportId,"pz_c1_ven_01"})
                    if(!Has(Prefix+id))data.customData.Add(new SaveKeyValue {key=Prefix+id,value="1"});
            Vector3 Safe(Vector3 p)
            {
                float dx=p.x+27.5f,dz=p.z+34.5f;
                if(dx>=-8&&dx<=0&&dz>=0&&dz<=8)
                {float radius=Mathf.Sqrt(dx*dx+dz*dz);if(radius<=2.5f||radius>=5)return p;}
                bool oldB=p.x>=-47&&p.x<=-29&&p.z>=-30&&p.z<=-18;
                bool oldBC=p.x>=-29&&p.x<=-23&&p.z>=-24&&p.z<=-20;
                bool newRoomOverOldC=p.x>=-23&&p.x<=-18.9f&&p.z>=-23&&p.z<=-21.3f;
                if(!oldB&&!oldBC&&!newRoomOverOldC)return p;
                return rearmed ? new Vector3(-15,.03f,-27.5f) : new Vector3(-22,.03f,-27.5f);
            }
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))
                data.player.position=new SerializableVector3(Safe(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName=="Chapter01_Veins")
                data.checkpoint.position=new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.Add(new SaveKeyValue {key=VersionKey,value="1"});
            return true;
        }
    }
}
