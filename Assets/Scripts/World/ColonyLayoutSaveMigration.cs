using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -750)]
    public sealed class ColonyLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.colony_layout";
        public static readonly Vector3 Origin = new Vector3(-31, -3, 1);
        public static readonly Vector3 SafeColony = new Vector3(-20, -2.975f, 4);
        public static readonly Vector3 SafePantry = new Vector3(-20, -2.975f, 22);
        public static readonly Rect Pool = Rect.MinMaxRect(-28, 3.5f, -23, 7.5f);
        public static readonly Rect[] Footprints = {
            Rect.MinMaxRect(-31,1,-17,11), Rect.MinMaxRect(-17,2,-6,6),
            Rect.MinMaxRect(-27.5f,11,-22,19), Rect.MinMaxRect(-30,19,-18,29),
            Rect.MinMaxRect(-18,20,2,24), Rect.MinMaxRect(-2,14,2,20)
        };
        public static bool Owns(float x, float z) => Footprints.Any(r =>
            x >= r.xMin && x <= r.xMax && z >= r.yMin && z <= r.yMax);
        public static bool GroundAt(float x, float z, out float height)
        {
            height = -2.975f;
            if (!Owns(x, z)) return false;
            if (x >= -17 && x <= -6 && z >= 2 && z <= 6)
                height = Mathf.Lerp(-2.975f, -1.475f, (x + 17) / 11);
            if (x >= -2 && x <= 2 && z >= 14 && z <= 20)
                height = Mathf.Lerp(-1.475f, -2.975f, (z - 14) / 6);
            bool bridge = x >= -28.1f && x <= -25.3f && z >= 20.5f && z <= 23;
            bool channel = x >= -27.5f && x <= -25.5f && z >= 11 && z <= 29;
            return !Pool.Contains(new Vector2(x, z)) && (!channel || bridge);
        }
        public static bool HasLegacyClearance(Vector3 point)
        {
            if (!GroundAt(point.x, point.z, out _)) return false;
            if (Rect.MinMaxRect(Pool.xMin-.55f,Pool.yMin-.55f,Pool.xMax+.55f,Pool.yMax+.55f).Contains(new Vector2(point.x,point.z))) return false;
            bool nearChannel = point.x > -28.05f && point.x < -25.2f && point.z >= 10.6f && point.z <= 29;
            return !nearChannel || (point.z >= 20.9f && point.z <= 22.6f);
        }
        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(e => e?.key == VersionKey);
            data.customData.Add(new SaveKeyValue { key = VersionKey, value = "1" });
        }
        public void RestoreSave(GameSaveData data) => Migrate(data);
        public static bool Migrate(GameSaveData data)
        {
            if (data == null || data.sceneName != "Chapter01_Veins" || data.customData.Any(e => e?.key == VersionKey && e.value == "1")) return false;
            bool patrolWon = data.customData.Any(e => e?.key == "world.exploration.encounter.gf01_veins_patrol" && e.value == "1");
            Vector3 Safe(Vector3 point)
            {
                if (!Owns(point.x, point.z)) return point;
                if (HasLegacyClearance(point) && GroundAt(point.x, point.z, out float floor) && Mathf.Abs(point.y-floor)<.8f)
                    return new Vector3(point.x, floor, point.z);
                return !patrolWon ? PatrolLayoutSaveMigration.SafeBefore : point.z >= 19 ? SafePantry : SafeColony;
            }
            if (string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))
                data.player.position = new SerializableVector3(Safe(data.player.position.ToVector3()));
            if (data.checkpoint?.IsValid == true && data.checkpoint.sceneName == data.sceneName)
                data.checkpoint.position = new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.Add(new SaveKeyValue { key = VersionKey, value = "1" });
            return true;
        }
    }
}
