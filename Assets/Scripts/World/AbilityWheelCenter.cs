using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AbilityWheelCenter : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); mesh.AddVert(Vector3.zero, color, Vector2.zero);
            for (int i = 0; i <= 64; i++)
            {
                float angle = i * Mathf.PI * 2 / 64;
                mesh.AddVert(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 118, color, Vector2.zero);
                if (i > 0) mesh.AddTriangle(0, i, i + 1);
            }
        }
    }
}
