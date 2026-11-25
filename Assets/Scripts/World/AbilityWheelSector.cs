using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AbilityWheelSector : MaskableGraphic, ICanvasRaycastFilter, IPointerEnterHandler, ISelectHandler
    {
        public const int Count = 8;
        public const float InnerRadius = 122, OuterRadius = 218;
        public int Index;
        public bool BorderOnly;
        public System.Action<int> Focused;
        public static float CenterAngle(int index) => 90 - index * 45;
        public static Vector2 Direction(int index)
        {
            float angle = CenterAngle(index) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        public static int FromDirection(Vector2 direction) =>
            Mathf.RoundToInt(Mathf.Repeat(90 - Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 360) / 45) % Count;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float start = CenterAngle(Index) - 21;
            if (!BorderOnly) Arc(mesh, start, 42, InnerRadius, OuterRadius);
            else
            {
                Arc(mesh, start, 42, InnerRadius, InnerRadius + 1.5f);
                Arc(mesh, start, 42, OuterRadius - 1.5f, OuterRadius);
                Arc(mesh, start, .45f, InnerRadius, OuterRadius);
                Arc(mesh, start + 41.55f, .45f, InnerRadius, OuterRadius);
            }
        }
        private void Arc(VertexHelper mesh, float start, float span, float inner, float outer)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i <= 16; i++)
            {
                float angle = (start + i * span / 16) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(v * inner, color, Vector2.zero); mesh.AddVert(v * outer, color, Vector2.one);
                if (i == 0) continue; int k = first + i * 2;
                mesh.AddTriangle(k - 2, k - 1, k + 1); mesh.AddTriangle(k - 2, k + 1, k);
            }
        }
        public static bool Contains(int index, Vector2 p) => p.sqrMagnitude >= InnerRadius * InnerRadius &&
            p.sqrMagnitude <= OuterRadius * OuterRadius &&
            Mathf.Abs(Mathf.DeltaAngle(CenterAngle(index), Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg)) <= 21;

        public bool IsRaycastLocationValid(Vector2 screen, Camera camera)
        {
            return !BorderOnly && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, camera, out var p) && Contains(Index, p);
        }
        public void OnPointerEnter(PointerEventData data) => Focused?.Invoke(Index);
        public void OnSelect(BaseEventData data) => Focused?.Invoke(Index);
    }
}
