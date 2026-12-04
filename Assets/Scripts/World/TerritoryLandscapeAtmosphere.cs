using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class TerritoryLandscapeAtmosphere : MonoBehaviour
    {
        public void ApplyView(int view)
        {
            RenderSettings.fog = view != 0;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.67f, .73f, .75f);
            RenderSettings.fogStartDistance = view == 1 ? 800 : 180;
            RenderSettings.fogEndDistance = view == 1 ? 14000 : 1200;
        }
    }
}
