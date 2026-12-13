using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data,-900)]
    public sealed class ApprovedVeinsLayoutSaveMigration : MonoBehaviour,IGameSaveParticipant
    {
        public const string VersionKey="world.veins.approved_layout_20261118";
        public const string SurfaceVersionKey="world.veins.surfaces_20261119";
        public const string StairsVersionKey="world.veins.compact_stairs_20261120";
        public void CaptureSave(GameSaveData data){data.customData.RemoveAll(v=>v?.key==VersionKey||v?.key==SurfaceVersionKey||v?.key==StairsVersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="9"});data.customData.Add(new SaveKeyValue{key=SurfaceVersionKey,value="1"});data.customData.Add(new SaveKeyValue{key=StairsVersionKey,value="1"});}
        public void RestoreSave(GameSaveData data)=>Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if(data==null||data.sceneName!="Chapter01_Veins")return false;
            if(data.customData.Any(v=>v?.key==VersionKey&&v.value=="9")){bool mimic=MigrateMimicCheckpoint(data);bool surfaces=MigrateSurfaces(data);return MigrateStairs(data)||surfaces||mimic;}
            bool Has(string key)=>data.customData.Any(v=>v?.key==key&&v.value=="1");
            bool Done(string id)=>Has("world.exploration.interaction."+id.ToLowerInvariant());
            bool Won(string id)=>Has("world.exploration.encounter."+id);
            void Add(string key){if(!Has(key))data.customData.Add(new SaveKeyValue{key=key,value="1"});}
            foreach(string id in new[]{"pz_c1_ven_01","pz_c1_ven_02","pz_c1_ven_04"})if(Has("world.puzzle.solved."+id))Add("world.exploration.interaction."+id);
            if(Done("pz_c1_ven_01")){
                Add("world.exploration.interaction.gf01_first_battito_niche");Add("world.exploration.interaction."+FirstBattitoLayoutMigration.SupportId);
                if(!data.unlockedFlags.Any(f=>string.Equals(f,GameProgressFlags.VeinsPatrolActive,StringComparison.OrdinalIgnoreCase)))data.unlockedFlags.Add(GameProgressFlags.VeinsPatrolActive);
            }
            bool node=Has("world.puzzle.solved.gf01_veins_flow");
            if(node){Add("world.exploration.interaction."+FinalVeinsLayoutSaveMigration.EntrySupportId);Add("world.exploration.interaction."+FinalVeinsLayoutSaveMigration.ExitSupportId);}
            Vector3 p=Done("pz_c1_ven_04")||Won("gf01_veins_outlet_guard")?new Vector3(66.5f,-4.47f,93.5f):node?new Vector3(64,-4.47f,71.5f):Won("gf01_veins_checkpoint")?new Vector3(66.5f,-4.47f,43.5f):Done("pz_c1_ven_02")?new Vector3(66.5f,-4.47f,30.5f):Won("gf01_veins_patrol")?new Vector3(21.5f,-1.47f,-4.5f):Done("pz_c1_ven_01")?new Vector3(-4.5f,-1.47f,-1.5f):new Vector3(-42,.03f,-44.5f);
            bool exterior=data.unlockedFlags.Any(f=>string.Equals(f,GameProgressFlags.VeinsCleared,StringComparison.OrdinalIgnoreCase))&&data.player.position.z>=100;
            if(!exterior&&string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(p);
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName&&!exterior)data.checkpoint.position=new SerializableVector3(p);
            data.customData.Add(new SaveKeyValue{key=VersionKey,value="9"});MigrateSurfaces(data);MigrateStairs(data);return true;
        }
        private static bool MigrateMimicCheckpoint(GameSaveData data)
        {
            if(data.checkpoint?.IsValid!=true||data.checkpoint.sceneName!=data.sceneName||
                !string.Equals(data.checkpoint.checkpointId,"encounter.gf01_veins_maintenance_elite",StringComparison.OrdinalIgnoreCase))return false;
            var old=new Vector3(66.5f,-4.47f,8.1f);var safe=new Vector3(66.5f,-4.47f,25.5f);bool changed=false;
            // The pre-battle checkpoint needs no victory receipt. Repair only its known rotated anchor.
            if(Vector3.Distance(data.checkpoint.position.ToVector3(),old)<.4f){data.checkpoint.position=new SerializableVector3(safe);changed=true;}
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data))&&Vector3.Distance(data.player.position.ToVector3(),old)<.4f)
            {data.player.position=new SerializableVector3(safe);changed=true;}
            return changed;
        }
        private static bool MigrateStairs(GameSaveData data)
        {
            if(data.customData.Any(v=>v?.key==StairsVersionKey&&v.value=="1"))return false;
            bool drained=data.customData.Any(v=>v?.key=="world.exploration.interaction.pz_c1_ven_04"&&v.value=="1");
            Vector3 Safe(Vector3 p){
                float x=p.x+45.5f,y=133.5f-p.z;
                bool exterior=data.unlockedFlags.Any(f=>string.Equals(f,GameProgressFlags.VeinsCleared,StringComparison.OrdinalIgnoreCase))&&p.z>=100;
                return drained&&!exterior&&x>=108.2f&&x<=115.8f&&y>=25.7f&&y<=38.3f&&p.y< -4.65f&&p.y> -9.15f
                    ?new Vector3(69,-4.47f,91.5f):p;
            }
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(Safe(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName)data.checkpoint.position=new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.RemoveAll(v=>v?.key==StairsVersionKey);data.customData.Add(new SaveKeyValue{key=StairsVersionKey,value="1"});return true;
        }
        private static bool MigrateSurfaces(GameSaveData data)
        {
            if(data.customData.Any(v=>v?.key==SurfaceVersionKey&&v.value=="1"))return false;
            if(string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))data.player.position=new SerializableVector3(SafeBank(data.player.position.ToVector3()));
            if(data.checkpoint?.IsValid==true&&data.checkpoint.sceneName==data.sceneName)data.checkpoint.position=new SerializableVector3(SafeBank(data.checkpoint.position.ToVector3()));
            data.customData.RemoveAll(v=>v?.key==SurfaceVersionKey);data.customData.Add(new SaveKeyValue{key=SurfaceVersionKey,value="1"});return true;
        }
        private static Vector3 SafeBank(Vector3 position)
        {
            float x=position.x+45.5f,y=133.5f-position.z;
            // Only the former dry quarter-corners, plus capsule clearance, became water.
            if(x>=131.65f&&x<=133.35f&&y>=98.65f&&y<=100.35f&&Mathf.Abs(position.y+4.5f)<1)
                return new Vector3(88.25f,-4.47f,34);
            if(x>=76.65f&&x<=78.35f&&y>=161.65f&&y<=163.35f&&Mathf.Abs(position.y+1.5f)<1)
                return new Vector3(30.75f,-1.47f,-29);
            return position;
        }
    }
}
