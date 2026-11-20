using UnityEngine;

namespace DiviniumShardana.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class StylizedWaterEnvironment : MonoBehaviour
    {
        private void OnEnable() => EnsureDefaults();

        public static void EnsureDefaults()
        {
            // The upstream interaction camera normally supplies this divisor. Dry-bank scenes have no interactor.
            float projection = Shader.GetGlobalFloat("_ProjectionSize");
            if (projection > 0f && !float.IsInfinity(projection)) return;
            Shader.SetGlobalFloat("_ProjectionSize", 1f);
            Shader.SetGlobalVector("_Position", Vector4.zero);
            Shader.SetGlobalTexture("_GlobalEffectRT", Texture2D.blackTexture);
        }
    }
}
