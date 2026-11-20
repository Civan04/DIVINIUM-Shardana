using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AbilityWheelSector : MaskableGraphic, ICanvasRaycastFilter
    {
        public bool RightSide;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); float start = RightSide ? -88 : 92;
            for (int i = 0; i <= 48; i++)
            {
                float angle = (start + i * 176f / 48) * Mathf.Deg2Rad;
                var v = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(v * 66, color, Vector2.zero); mesh.AddVert(v * 188, color, Vector2.one);
                if (i == 0) continue; int k = i * 2;
                mesh.AddTriangle(k - 2, k - 1, k + 1); mesh.AddTriangle(k - 2, k + 1, k);
            }
        }
        public bool IsRaycastLocationValid(Vector2 screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, camera, out var p);
            return p.sqrMagnitude >= 66 * 66 && p.sqrMagnitude <= 188 * 188 && (RightSide ? p.x > 3 : p.x < -3);
        }
    }
}
