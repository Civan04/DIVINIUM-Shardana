using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    // A bounded radial fan avoids a physics query for every fog texel.
    public sealed class MapVisibilityField
    {
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private float[] distances;
        private Vector3 origin;
        private float range;
        public int QueryCount { get; private set; }

        public void Rebuild(Vector3 eye, float radius, int samples, LayerMask layers)
        {
            samples = Mathf.Clamp(samples, 128, 2048);
            if (distances == null || distances.Length != samples) distances = new float[samples];
            origin = eye; range = Mathf.Max(.01f, radius); QueryCount = 0;
            for (int i = 0; i < samples; i++)
            {
                float angle = i * Mathf.PI * 2 / samples;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                int count = Physics.RaycastNonAlloc(eye, direction, hits, range, layers, QueryTriggerInteraction.Ignore);
                QueryCount++;
                float closest = range;
                // Rare crowded intersections must not silently omit a wall when the buffer fills.
                var results = count == hits.Length
                    ? Physics.RaycastAll(eye, direction, range, layers, QueryTriggerInteraction.Ignore) : hits;
                if (results != hits) count = results.Length;
                for (int h = 0; h < count; h++)
                    if (BlocksSight(results[h].collider)) closest = Mathf.Min(closest, results[h].distance);
                distances[i] = closest;
            }
        }

        public bool IsVisible(Vector3 position)
        {
            if (distances == null) return false;
            Vector2 delta = new Vector2(position.x - origin.x, position.z - origin.z);
            if (delta.sqrMagnitude < .0001f) return true;
            float angle = Mathf.Repeat(Mathf.Atan2(delta.y, delta.x), Mathf.PI * 2);
            float sample = angle / (Mathf.PI * 2) * distances.Length;
            int left = Mathf.FloorToInt(sample) % distances.Length;
            int right = (left + 1) % distances.Length;
            // Conservative at silhouettes: blending the two distances leaks light through corners.
            float limit = Mathf.Min(distances[left], distances[right]);
            return delta.sqrMagnitude <= limit * limit;
        }

        private static bool BlocksSight(Collider collider)
        {
            if (collider == null || !collider.enabled || collider.isTrigger) return false;
            var surface = collider.GetComponentInParent<MapSightSurface>();
            if (surface != null) return surface.BlocksSight;
            return !(collider is CharacterController) &&
                collider.GetComponentInParent<PlayerMotor>() == null &&
                collider.GetComponentInParent<NpcDialogueInteractable>() == null &&
                collider.GetComponentInParent<WorldEncounterActor>() == null &&
                collider.GetComponentInChildren<PlayerSpritePresenter>() == null;
        }
    }
}
