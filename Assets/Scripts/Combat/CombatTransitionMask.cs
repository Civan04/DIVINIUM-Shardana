using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CombatTransitionMask : MaskableGraphic
    {
        [SerializeField, Range(4, 16)] private int bands = 8;
        [SerializeField, Min(1)] private float pixelStep = 8;
        [SerializeField, Range(0, .5f)] private float stagger = .25f;
        private float coverage;
        public float Coverage => coverage;

        public void SetCoverage(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(coverage, value)) return;
            coverage = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (coverage <= 0 || rect.width <= 0 || rect.height <= 0) return;
            int count = Mathf.Max(1, bands);
            for (int row = 0; row < count; row++)
            {
                float delay = stagger * ((row * 3) % count) / Mathf.Max(1, count - 1);
                float progress = Mathf.Clamp01(coverage * (1 + stagger) - delay);
                if (progress <= 0) continue;
                float width = Mathf.Min(rect.width, Mathf.Ceil(rect.width * progress / Mathf.Max(1, pixelStep)) * Mathf.Max(1, pixelStep));
                float left = row % 2 == 0 ? rect.xMin : rect.xMax - width;
                float bottom = rect.yMin + rect.height * row / count;
                float top = rect.yMin + rect.height * (row + 1) / count;
                int index = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
                mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
                mesh.AddVert(new Vector3(left + width, top), color, Vector2.zero);
                mesh.AddVert(new Vector3(left + width, bottom), color, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
