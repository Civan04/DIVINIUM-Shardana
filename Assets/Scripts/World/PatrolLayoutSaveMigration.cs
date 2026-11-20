using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, -850)]
    public sealed class PatrolLayoutSaveMigration : MonoBehaviour, IGameSaveParticipant
    {
        public const string VersionKey = "world.veins.patrol_layout";
        public static readonly Vector3 Origin = new Vector3(-18, -1.5f, -23);
        public static readonly Vector3 ChestPosition = Origin + new Vector3(-5.7f, .025f, 6.6f);
        public static readonly Vector3 PatrolPosition = Origin + new Vector3(2.75f, 0, 12);
        public static readonly Vector3 SafeBefore = Origin + new Vector3(2.75f, .025f, 1.5f);
        public static readonly Vector3 SafeAfter = Origin + new Vector3(5.25f, .025f, 17.5f);
        public static readonly Rect[] Retired = {
            Rect.MinMaxRect(-23,-23,-11,-13), Rect.MinMaxRect(-11,-20,0,-16),
            Rect.MinMaxRect(-4,-16,0,-10), Rect.MinMaxRect(-6,-7,-4,-3.5f)
        };

        public static bool Owns(float x, float z)
        {
            float a = x - Origin.x, b = z - Origin.z;
            return (a >= -.6f && a <= 12.6f && b >= 0 && b <= 16) ||
                (a >= -7.6f && a <= 0 && b >= 1.9f && b <= 8.1f) ||
                (a >= 3.2f && a <= 14 && b >= 16 && b <= 19.8f) ||
                (a >= 12 && a <= 12.6f && b >= 19.5f && b <= 23) ||
                Retired.Any(r => r.Contains(new Vector2(x, z)));
        }

        public static bool GroundAt(float x, float z, out float height)
        {
            float a = x - Origin.x, b = z - Origin.z;
            height = Origin.y + .025f;
            if (a > -7 && a < -2 && b > 2.5f && b < 7.5f) return true;
            if (a >= -2 && a <= 0 && b > 3.75f && b < 6.25f) return true;
            if (a >= 3.5f && a < 14 && b >= 16 && b < 19.5f) return true;
            return a > 0 && a < 12 && b >= 0 && b < 16 &&
                !(a >= 7 && a <= 9.5f) && !(a <= 3.5f && b >= 7 && b <= 8);
        }

        public void CaptureSave(GameSaveData data)
        {
            data.customData.RemoveAll(e => e?.key == VersionKey);
            data.customData.Add(new SaveKeyValue {key = VersionKey, value = "1"});
        }

        public void RestoreSave(GameSaveData data) => Migrate(data);

        public static bool Migrate(GameSaveData data)
        {
            if (data == null || data.sceneName != "Chapter01_Veins" ||
                data.customData.Any(e => e?.key == VersionKey && e.value == "1")) return false;
            bool won = data.customData.Any(e => e?.key == "world.exploration.encounter.gf01_veins_patrol" && e.value == "1");
            Vector3 Safe(Vector3 p)
            {
                // Upper-floor saves belong to the already rebuilt First Battito room.
                if (p.y > -.5f || !Owns(p.x, p.z)) return p;
                if (GroundAt(p.x, p.z, out float floor) && Mathf.Abs(p.y - floor) < .65f) return p;
                return won ? SafeAfter : SafeBefore;
            }
            if (string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data)))
                data.player.position = new SerializableVector3(Safe(data.player.position.ToVector3()));
            if (data.checkpoint?.IsValid == true && data.checkpoint.sceneName == "Chapter01_Veins")
                data.checkpoint.position = new SerializableVector3(Safe(data.checkpoint.position.ToVector3()));
            data.customData.Add(new SaveKeyValue {key = VersionKey, value = "1"});
            return true;
        }
    }
}
