using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum WorldEnemyPatrolMode
    {
        Stationary,
        Loop,
        PingPong
    }

    [DisallowMultipleComponent]
    public sealed class WorldEnemyPatrolRoute : MonoBehaviour
    {
        [SerializeField] private WorldEnemyPatrolMode patrolMode =
            WorldEnemyPatrolMode.Loop;
        [SerializeField] private List<Transform> waypoints =
            new List<Transform>();

        public WorldEnemyPatrolMode PatrolMode => patrolMode;
        public int Count => waypoints?.Count ?? 0;

        public void Configure(
            WorldEnemyPatrolMode configuredMode,
            IReadOnlyList<Transform> configuredWaypoints)
        {
            patrolMode = configuredMode;
            waypoints = new List<Transform>();
            if (configuredWaypoints == null)
            {
                return;
            }

            for (int i = 0; i < configuredWaypoints.Count; i++)
            {
                Transform waypoint = configuredWaypoints[i];
                if (waypoint != null && !waypoints.Contains(waypoint))
                {
                    waypoints.Add(waypoint);
                }
            }
        }

        public Vector3 GetPosition(int index)
        {
            Transform waypoint = GetWaypoint(index);
            return waypoint != null ? waypoint.position : transform.position;
        }

        public Transform GetWaypoint(int index)
        {
            return index >= 0 && index < Count
                ? waypoints[index]
                : null;
        }

        public int FindClosestIndex(Vector3 position)
        {
            int closestIndex = -1;
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < Count; i++)
            {
                Transform waypoint = waypoints[i];
                if (waypoint == null)
                {
                    continue;
                }

                float distance = (waypoint.position - position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestIndex = i;
                }
            }
            return closestIndex;
        }

        private void OnValidate()
        {
            waypoints ??= new List<Transform>();
            var known = new HashSet<Transform>();
            waypoints.RemoveAll(waypoint =>
                waypoint == null || !known.Add(waypoint));
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                return;
            }

            Gizmos.color = new Color(0.08f, 0.75f, 0.82f, 0.9f);
            for (int i = 0; i < waypoints.Count; i++)
            {
                Transform waypoint = waypoints[i];
                if (waypoint == null)
                {
                    continue;
                }

                Gizmos.DrawSphere(waypoint.position, 0.16f);
                int nextIndex = i + 1;
                if (nextIndex < waypoints.Count &&
                    waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(
                        waypoint.position,
                        waypoints[nextIndex].position);
                }
            }

            if (patrolMode == WorldEnemyPatrolMode.Loop &&
                waypoints.Count > 2 &&
                waypoints[0] != null &&
                waypoints[waypoints.Count - 1] != null)
            {
                Gizmos.DrawLine(
                    waypoints[waypoints.Count - 1].position,
                    waypoints[0].position);
            }
        }
    }
}
