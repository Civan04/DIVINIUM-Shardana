using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Placement, 50)]
    public sealed class ScenePlayerPlacementBounds : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private Transform fallback;
        [SerializeField] private Bounds playableBounds;
        [SerializeField] private bool requireSupportedGround;
        private readonly Collider[] overlaps = new Collider[24];

        public Bounds PlayableBounds => playableBounds;

        public void Configure(PlayerMotor actor, Transform safeArrival, Bounds bounds, bool requireGround = false)
        {
            player = actor;
            fallback = safeArrival;
            playableBounds = bounds;
            requireSupportedGround = requireGround;
        }

        public void CaptureSave(GameSaveData data) { }

        public void RestoreSave(GameSaveData data)
        {
            if (player == null || fallback == null || data?.player == null ||
                !string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(data))) return;
            if (IsSafe(player.transform.position)) return;
            var controller = player.GetComponent<CharacterController>();
            bool wasEnabled = controller != null && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            player.transform.SetPositionAndRotation(fallback.position, fallback.rotation);
            if (wasEnabled) controller.enabled = true;
            Physics.SyncTransforms();
            Camera.main?.GetComponent<ZoneCameraController>()?.SnapToActiveProfile();
        }

        public bool IsSafe(Vector3 position)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z) ||
                !playableBounds.Contains(position)) return false;
            var controller = player != null ? player.GetComponent<CharacterController>() : null;
            if (controller == null) return true;
            Vector3 center = position + controller.center;
            float halfSegment = Mathf.Max(0f, controller.height * .5f - controller.radius);
            float radius = Mathf.Max(.01f, controller.radius - controller.skinWidth - .01f);
            Physics.SyncTransforms();
            int count = Physics.OverlapCapsuleNonAlloc(center + Vector3.up * halfSegment,
                center - Vector3.up * halfSegment, radius, overlaps,
                requireSupportedGround ? ~0 : Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // A saturated query is ambiguous; use the known safe arrival instead.
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (overlaps[i] != controller && !overlaps[i].transform.IsChildOf(player.transform)) return false;
            if (requireSupportedGround)
            {
                foreach (var hit in Physics.RaycastAll(position + Vector3.up * .4f, Vector3.down, .9f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (hit.normal.y > .65f && !hit.collider.transform.IsChildOf(player.transform) &&
                        !(hit.collider is CharacterController)) return true;
                return false;
            }
            return true;
        }
    }
}
