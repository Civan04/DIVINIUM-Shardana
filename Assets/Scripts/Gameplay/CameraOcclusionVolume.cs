using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class CameraOcclusionVolume : MonoBehaviour
    {
        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
