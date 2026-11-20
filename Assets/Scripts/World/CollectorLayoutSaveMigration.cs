using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -800)]
    public sealed class CollectorLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.collector_layout";
        public static readonly Vector3 Origin = new Vector3(-6, -1.5f, -10);
        public static readonly Vector3 Entry = new Vector3(-2.8f, -1.475f, -5.25f);
        public static readonly Vector2 BridgeStart = new Vector2(-2, -6);
        public static readonly Vector2 BridgeEnd = new Vector2(18, 10);
        public static readonly Rect Pool = Rect.MinMaxRect(-1, -5, 17, 9);

        public static bool Owns(float x, float z) =>
            (x >= -6 && x <= 22 && z >= -10 && z <= 14) ||
            (x >= 20 && x <= 24 && z >= 12 && z <= 16) || IsReturnRamp(x, z);

        public static bool IsReturnRamp(float x, float z) => x >= 28 && x <= 32 && z >= 16 && z <= 20;

        public static float BridgeDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            var direction = BridgeEnd - BridgeStart;
            float t = Mathf.Clamp01(Vector2.Dot(p - BridgeStart, direction) / direction.sqrMagnitude);
            return Vector2.Distance(p, BridgeStart + t * direction);
        }

        public static bool GroundAt(float x, float z, out float height)
        {
            height = -1.475f;
            if (!Owns(x, z)) return false;
            if (IsReturnRamp(x, z)) { height = Mathf.Lerp(-1.5f, 0, (z - 16) / 4); return true; }
            // The previous connector owns this shared west-wall return.
            if (x < -5.4f && z >= -3.5f && z <= 0) return false;
            return !Pool.Contains(new Vector2(x, z)) || BridgeDistance(x, z) < 1.4f;
        }

        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(e => e?.key == VersionKey);
            data.customData.Add(new SaveKeyValue { key = VersionKey, value = "1" });
        }

        public void RestoreSave(GameSaveData data) => Migrate(data);

        public static bool HasLegacyClearance(Vector3 point)
        {
            if (!GroundAt(point.x, point.z, out float floor) || Mathf.Abs(point.y - floor) >= .65f) return false;
            var edgeClearance = Rect.MinMaxRect(Pool.xMin - .4f, Pool.yMin - .4f, Pool.xMax + .4f, Pool.yMax + .4f);
            // An old foot point on the deck may still place the player's capsule inside a new rail.
            return !edgeClearance.Contains(new Vector2(point.x, point.z)) || BridgeDistance(point.x, point.z) <= 1;
        }

        public static bool Migrate(GameSaveData data)
        {
            if (data == null || data.sceneName != "Chapter01_Veins" ||
                data.customData.Any(e => e?.key == VersionKey && e.value == "1")) return false;
            bool won = data.customData.Any(e => e?.key == "world.exploration.encounter.gf01_veins_patrol" && e.value == "1");
            Vector3 Safe(Vector3 point)
            {
                if (!Owns(point.x, point.z)) return point;
                if (IsReturnRamp(point.x, point.z) && GroundAt(point.x, point.z, out float rampHeight) && Mathf.Abs(point.y - rampHeight) < .8f)
                    return new Vector3(point.x, rampHeight, point.z);
                if (HasLegacyClearance(point)) return point;
                return won ? Entry : PatrolLayoutSaveMigration.SafeBefore;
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
