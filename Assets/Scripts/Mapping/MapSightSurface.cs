using UnityEngine;

namespace DiviniumShardana.Mapping
{
    // Overrides sight only: a grate can remain physically solid while allowing vision.
    [DisallowMultipleComponent]
    public sealed class MapSightSurface : MonoBehaviour
    {
        [SerializeField] private bool blocksSight;
        public bool BlocksSight => blocksSight;
    }
}
