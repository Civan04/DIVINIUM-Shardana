using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatTargetArrow : MaskableGraphic
    {
        [SerializeField, Min(1)] private float thickness = 2.5f;
        [SerializeField, Min(1)] private float headLength = 10;
        [SerializeField, Min(1)] private float headWidth = 9;
        [SerializeField, Min(0)] private float archHeight = 28;
        private Vector2 start, end;
        public bool IsVisible { get; private set; }
        public Vector2 Start => start;
        public Vector2 End => end;

        public void Show(Vector2 from, Vector2 to, Color tint)
        {
            IsVisible = true; start = from; end = to; color = tint;
            if (!enabled) enabled = true;
            SetVerticesDirty();
        }

        public void Hide()
        { IsVisible = false; if (enabled) enabled = false; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!IsVisible || (end - start).sqrMagnitude < 1) return;
            const int segments = 16;
            Vector2 control = (start + end) * .5f + Vector2.up * Mathf.Min(archHeight, Vector2.Distance(start, end) * .2f);
            Vector2 tipDirection = (end - control).normalized;
            Vector2 neck = end - tipDirection * headLength;
            Vector2 previous = start;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 point = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * control + t * t * neck;
                Vector2 side = Vector2.Perpendicular(point - previous).normalized * thickness * .5f;
                int vertex = mesh.currentVertCount;
                mesh.AddVert(previous - side, color, Vector2.zero); mesh.AddVert(previous + side, color, Vector2.zero);
                mesh.AddVert(point + side, color, Vector2.zero); mesh.AddVert(point - side, color, Vector2.zero);
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2); mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
                previous = point;
            }
            Vector2 headSide = Vector2.Perpendicular(tipDirection) * headWidth * .5f;
            int head = mesh.currentVertCount;
            mesh.AddVert(neck - headSide, color, Vector2.zero); mesh.AddVert(neck + headSide, color, Vector2.zero);
            mesh.AddVert(end, color, Vector2.zero); mesh.AddTriangle(head, head + 1, head + 2);
        }
    }
}
