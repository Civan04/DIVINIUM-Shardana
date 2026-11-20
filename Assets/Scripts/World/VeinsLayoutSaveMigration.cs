using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -1000)]
    public sealed class VeinsLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.layout";
        public const string SupportId = "gf01_veins_entrance_support";
        public static readonly Vector3 ExteriorOffset = new Vector3(-32, -3, 51.6f);
        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(e => e != null && e.key == VersionKey);
            data.customData.Add(new SaveKeyValue {key = VersionKey, value = "2"});
        }
        public void RestoreSave(GameSaveData data) => Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if (data == null || data.sceneName != "Chapter01_Veins" ||
                data.customData.Any(e => e?.key == VersionKey && e.value == "2")) return false;
            if (string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))
                data.player.position = new SerializableVector3(SafePosition(data, data.player.position.ToVector3()));
            if (data.checkpoint?.IsValid == true && data.checkpoint.sceneName == "Chapter01_Veins")
                data.checkpoint.position = new SerializableVector3(SafePosition(data, data.checkpoint.position.ToVector3(), data.checkpoint.checkpointId));
            if (Has(data, "world.exploration.interaction.pz_c1_ven_02") && !Has(data, "world.exploration.interaction." + SupportId))
                data.customData.Add(new SaveKeyValue {key="world.exploration.interaction." + SupportId,value="1"});
            data.customData.Add(new SaveKeyValue {key=VersionKey,value="2"});
            return true;
        }
        private static bool Has(GameSaveData d, string key) => d.customData.Any(e => e?.key == key && e.value == "1");
        private static bool Flag(GameSaveData d, string key) => d.unlockedFlags.Any(f => string.Equals(f,key,StringComparison.OrdinalIgnoreCase));
        public static Vector3 SafePosition(GameSaveData d, Vector3 old, string checkpoint = null)
        {
            if (checkpoint == "encounter.gf01_veins_patrol") return new Vector3(-22,-1.5f,-20);
            if (checkpoint == "encounter.gf01_veins_checkpoint") return new Vector3(50,0,30);
            if (checkpoint == "encounter.gf01_veins_outlet_guard") return new Vector3(0,-1.5f,70);
            if (checkpoint == "encounter.gf01_veins_maintenance_elite") return new Vector3(58,0,42);
            if (Flag(d, GameProgressFlags.VeinsCleared)) return old + ExteriorOffset;
            if (Has(d,"world.exploration.interaction.pz_c1_ven_04")) return new Vector3(-26,-3,62);
            if (Has(d,"world.exploration.encounter.gf01_veins_outlet_guard")) return new Vector3(-17,-3,60);
            if (Has(d,"world.puzzle.solved.gf01_veins_flow")) return new Vector3(0,-1.5f,70);
            if (Has(d,"world.exploration.encounter.gf01_veins_checkpoint")) return new Vector3(50,-1.5f,51);
            if (Has(d,"world.exploration.interaction.pz_c1_ven_02")) return new Vector3(50,0,24);
            if (Has(d,"world.exploration.encounter.gf01_veins_patrol")) return new Vector3(-2,-1.5f,2);
            if (Has(d,"world.exploration.interaction.pz_c1_ven_01")) return new Vector3(-22,-1.5f,-20);
            return Flag(d,GameProgressFlags.JonahJoined) ? new Vector3(-38,0,-26) : new Vector3(-38,0,-44);
        }
    }
}
