using System;
using DiviniumShardana.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PartyStatRadarGraphic : MaskableGraphic
    {
        public const int AxisCount = 6;
        private const float LevelHundredDefenseScale = 1.4f;

        [Serializable]
        public struct ScaleReference
        {
            [Min(1)] public int attack;
            [Min(1)] public int defense;
            [Min(1)] public int technique;
            [Min(1)] public int speed;
            [Min(1)] public int accuracy;
            [Min(1)] public int evasion;

            public ScaleReference(
                int attack,
                int defense,
                int technique,
                int speed,
                int accuracy,
                int evasion)
            {
                this.attack = attack;
                this.defense = defense;
                this.technique = technique;
                this.speed = speed;
                this.accuracy = accuracy;
                this.evasion = evasion;
            }
        }

        [Header("Appearance")]
        [SerializeField, Range(2, 6)] private int ringCount = 4;
        [SerializeField, Min(0.5f)] private float gridLineWidth = 1.2f;
        [SerializeField, Min(0.5f)] private float outlineWidth = 2.4f;
        [SerializeField, Min(1f)] private float pointRadius = 3.5f;
        [SerializeField, Min(0f)] private float edgePadding = 8f;
        [SerializeField] private Color gridColor =
            new Color(0.345f, 0.459f, 0.427f, 0.35f);
        [SerializeField] private Color axisColor =
            new Color(0.345f, 0.459f, 0.427f, 0.55f);
        [SerializeField] private Color fillColor =
            new Color(0.663f, 0.471f, 0.235f, 0.28f);
        [SerializeField] private Color outlineColor =
            new Color(0.78f, 0.631f, 0.357f, 0.95f);
        [SerializeField] private Color pointColor =
            new Color(0.953f, 0.91f, 0.808f, 1f);

        [Header("Level-aware scale reference")]
        [Tooltip("Level of the existing reference values, not the game's level cap.")]
        [SerializeField, Min(1)] private int maximumLevel = 30;
        [SerializeField, Min(0)] private int accuracyBaseline = 90;
        [SerializeField] private ScaleReference levelOneReference =
            new ScaleReference(26, 28, 29, 29, 105, 13);
        [SerializeField] private ScaleReference maximumLevelReference =
            new ScaleReference(91, 106, 100, 91, 110, 24);

        private readonly float[] normalizedValues = new float[AxisCount];

        public bool HasData { get; private set; }
        public int RingCount => ringCount;

        public float GetNormalizedValue(int axisIndex)
        {
            return axisIndex >= 0 && axisIndex < AxisCount
                ? normalizedValues[axisIndex]
                : 0f;
        }

        public void SetStats(CombatStatBlock stats, int level)
        {
            float progress = (Mathf.Clamp(level, 1, CombatBalanceProfile.SupportedMaximumLevel) - 1) /
                (float)Mathf.Max(1, maximumLevel - 1);
            ScaleReference reference = InterpolateReference(progress);
            normalizedValues[0] = Normalize(stats.attack, reference.attack);
            normalizedValues[1] = Normalize(stats.defense, reference.defense);
            normalizedValues[2] = Normalize(
                stats.technique,
                reference.technique);
            normalizedValues[3] = Normalize(stats.speed, reference.speed);
            normalizedValues[4] = NormalizeFromBaseline(
                stats.accuracy,
                reference.accuracy,
                accuracyBaseline);
            normalizedValues[5] = Normalize(stats.evasion, reference.evasion);
            HasData = true;
            SetVerticesDirty();
        }

        public void ClearStats()
        {
            Array.Clear(normalizedValues, 0, normalizedValues.Length);
            HasData = false;
            SetVerticesDirty();
        }

        public void ConfigureAppearance(
            Color configuredGridColor,
            Color configuredAxisColor,
            Color configuredFillColor,
            Color configuredOutlineColor,
            Color configuredPointColor)
        {
            gridColor = configuredGridColor;
            axisColor = configuredAxisColor;
            fillColor = configuredFillColor;
            outlineColor = configuredOutlineColor;
            pointColor = configuredPointColor;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Max(
                0f,
                Mathf.Min(rect.width, rect.height) * 0.5f - edgePadding);
            if (radius <= 1f)
            {
                return;
            }

            Vector2 center = rect.center;
            for (int ring = 1; ring <= ringCount; ring++)
            {
                float ringRadius = radius * ring / ringCount;
                DrawPolygon(
                    vertexHelper,
                    center,
                    ringRadius,
                    gridLineWidth,
                    gridColor);
            }

            for (int axis = 0; axis < AxisCount; axis++)
            {
                AddLine(
                    vertexHelper,
                    center,
                    AxisPoint(center, radius, axis),
                    gridLineWidth,
                    axisColor);
            }

            if (!HasData)
            {
                return;
            }

            var points = new Vector2[AxisCount];
            for (int axis = 0; axis < AxisCount; axis++)
            {
                points[axis] = AxisPoint(
                    center,
                    radius * normalizedValues[axis],
                    axis);
            }

            int centerIndex = AddVertex(vertexHelper, center, fillColor);
            int firstPointIndex = vertexHelper.currentVertCount;
            for (int axis = 0; axis < AxisCount; axis++)
            {
                AddVertex(vertexHelper, points[axis], fillColor);
            }
            for (int axis = 0; axis < AxisCount; axis++)
            {
                vertexHelper.AddTriangle(
                    centerIndex,
                    firstPointIndex + axis,
                    firstPointIndex + (axis + 1) % AxisCount);
            }

            for (int axis = 0; axis < AxisCount; axis++)
            {
                AddLine(
                    vertexHelper,
                    points[axis],
                    points[(axis + 1) % AxisCount],
                    outlineWidth,
                    outlineColor);
                AddDiamond(
                    vertexHelper,
                    points[axis],
                    pointRadius,
                    pointColor);
            }
        }

        private ScaleReference InterpolateReference(float progress)
        {
            return new ScaleReference(
                Interpolate(levelOneReference.attack,
                    maximumLevelReference.attack, progress),
                progress <= 1 ? Interpolate(levelOneReference.defense, maximumLevelReference.defense, progress) :
                    Interpolate(maximumLevelReference.defense, Mathf.RoundToInt(maximumLevelReference.defense * LevelHundredDefenseScale),
                        Mathf.InverseLerp(1, (CombatBalanceProfile.SupportedMaximumLevel - 1f) / Mathf.Max(1, maximumLevel - 1), progress)),
                Interpolate(levelOneReference.technique,
                    maximumLevelReference.technique, progress),
                Interpolate(levelOneReference.speed,
                    maximumLevelReference.speed, progress),
                Interpolate(levelOneReference.accuracy,
                    maximumLevelReference.accuracy, Mathf.Clamp01(progress)),
                Interpolate(levelOneReference.evasion,
                    maximumLevelReference.evasion, Mathf.Clamp01(progress)));
        }

        private static int Interpolate(int start, int end, float progress)
        {
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.LerpUnclamped(
                start,
                end,
                progress)));
        }

        private static float Normalize(int value, int reference)
        {
            return Mathf.Clamp01(Mathf.Max(0, value) /
                (float)Mathf.Max(1, reference));
        }

        private static float NormalizeFromBaseline(
            int value,
            int reference,
            int baseline)
        {
            return Mathf.Clamp01(
                (Mathf.Max(baseline, value) - baseline) /
                (float)Mathf.Max(1, reference - baseline));
        }

        private static Vector2 AxisPoint(
            Vector2 center,
            float radius,
            int axisIndex)
        {
            float angle = Mathf.PI * 0.5f -
                axisIndex * Mathf.PI * 2f / AxisCount;
            return center + new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)) * radius;
        }

        private static void DrawPolygon(
            VertexHelper vertexHelper,
            Vector2 center,
            float radius,
            float width,
            Color color)
        {
            for (int axis = 0; axis < AxisCount; axis++)
            {
                AddLine(
                    vertexHelper,
                    AxisPoint(center, radius, axis),
                    AxisPoint(center, radius, (axis + 1) % AxisCount),
                    width,
                    color);
            }
        }

        private static void AddLine(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 end,
            float width,
            Color color)
        {
            Vector2 direction = end - start;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector2 normal = new Vector2(-direction.y, direction.x)
                .normalized * width * 0.5f;
            int index = vertexHelper.currentVertCount;
            AddVertex(vertexHelper, start - normal, color);
            AddVertex(vertexHelper, start + normal, color);
            AddVertex(vertexHelper, end + normal, color);
            AddVertex(vertexHelper, end - normal, color);
            vertexHelper.AddTriangle(index, index + 1, index + 2);
            vertexHelper.AddTriangle(index, index + 2, index + 3);
        }

        private static void AddDiamond(
            VertexHelper vertexHelper,
            Vector2 center,
            float radius,
            Color color)
        {
            int index = vertexHelper.currentVertCount;
            AddVertex(vertexHelper, center + Vector2.up * radius, color);
            AddVertex(vertexHelper, center + Vector2.right * radius, color);
            AddVertex(vertexHelper, center + Vector2.down * radius, color);
            AddVertex(vertexHelper, center + Vector2.left * radius, color);
            vertexHelper.AddTriangle(index, index + 1, index + 2);
            vertexHelper.AddTriangle(index, index + 2, index + 3);
        }

        private static int AddVertex(
            VertexHelper vertexHelper,
            Vector2 position,
            Color color)
        {
            int index = vertexHelper.currentVertCount;
            vertexHelper.AddVert(position, color, Vector2.zero);
            return index;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            ringCount = Mathf.Clamp(ringCount, 2, 6);
            maximumLevel = Mathf.Max(1, maximumLevel);
            accuracyBaseline = Mathf.Max(0, accuracyBaseline);
            gridLineWidth = Mathf.Max(0.5f, gridLineWidth);
            outlineWidth = Mathf.Max(0.5f, outlineWidth);
            pointRadius = Mathf.Max(1f, pointRadius);
            edgePadding = Mathf.Max(0f, edgePadding);
            SetVerticesDirty();
        }
#endif
    }
}
