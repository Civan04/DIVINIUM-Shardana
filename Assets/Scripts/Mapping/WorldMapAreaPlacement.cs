using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    [Serializable]
    public sealed class WorldMapPositionSegment
    {
        [SerializeField] private Vector2 worldStart;
        [SerializeField] private Vector2 worldEnd;
        [SerializeField] private Vector2 mapStart;
        [SerializeField] private Vector2 mapEnd;

        public WorldMapPositionSegment(Vector2 from, Vector2 to, Vector2 mapFrom, Vector2 mapTo)
        { worldStart = from; worldEnd = to; mapStart = mapFrom; mapEnd = mapTo; }

        internal bool TryProject(Vector2 point, out float distanceSquared, out Vector2 position)
        {
            position = default; distanceSquared = float.PositiveInfinity;
            Vector2 direction = worldEnd - worldStart;
            if (!Finite(worldStart) || !Finite(worldEnd) || !Finite(mapStart) || !Finite(mapEnd) || direction.sqrMagnitude < .0001f)
                return false;
            float t = Mathf.Clamp01(Vector2.Dot(point - worldStart, direction) / direction.sqrMagnitude);
            distanceSquared = (point - (worldStart + direction * t)).sqrMagnitude;
            position = Vector2.Lerp(mapStart, mapEnd, t);
            return Finite(position) && position.x >= 0 && position.x <= 1 && position.y >= 0 && position.y <= 1;
        }

        internal static bool Finite(Vector2 point) =>
            !float.IsNaN(point.x) && !float.IsNaN(point.y) && !float.IsInfinity(point.x) && !float.IsInfinity(point.y);
    }

    [Serializable]
    public sealed class WorldMapAreaPlacement
    {
        [SerializeField] private MapAreaDefinition area;
        [SerializeField] private string revealedLocationId;
        [SerializeField] private Rect mapRegion;
        [SerializeField] private List<WorldMapPositionSegment> routeSegments = new List<WorldMapPositionSegment>();

        public MapAreaDefinition Area => area;
        public string RevealedLocationId => revealedLocationId;
        public IReadOnlyList<WorldMapPositionSegment> RouteSegments => routeSegments;

        public WorldMapAreaPlacement(MapAreaDefinition definition, Rect region, string locationId = "")
        { area = definition; mapRegion = region; revealedLocationId = locationId; }

        public WorldMapAreaPlacement(MapAreaDefinition definition, IEnumerable<WorldMapPositionSegment> segments)
        { area = definition; routeSegments = new List<WorldMapPositionSegment>(segments); }

        public bool TryProject(Vector3 worldPosition, out Vector2 position)
        {
            position = default;
            Vector2 point = new Vector2(worldPosition.x, worldPosition.z);
            if (area == null || !WorldMapPositionSegment.Finite(point) ||
                !area.WorldBounds.Contains(new Vector3(point.x, area.WorldBounds.center.y, point.y))) return false;
            if (routeSegments.Count == 0)
            {
                if (mapRegion.width <= 0 || mapRegion.height <= 0) return false;
                Vector2 uv = area.WorldToNormalized(worldPosition);
                position = new Vector2(Mathf.Lerp(mapRegion.xMin, mapRegion.xMax, uv.x),
                    Mathf.Lerp(mapRegion.yMin, mapRegion.yMax, uv.y));
                return WorldMapPositionSegment.Finite(position) && position.x >= 0 && position.x <= 1 && position.y >= 0 && position.y <= 1;
            }
            // Nearest calibrated segment supports branches and walking back without quest-based progress.
            float nearest = float.PositiveInfinity;
            bool found = false;
            foreach (var segment in routeSegments)
                if (segment != null && segment.TryProject(point, out float distance, out Vector2 projected) && distance < nearest)
                { nearest = distance; position = projected; found = true; }
            return found;
        }
    }
}
