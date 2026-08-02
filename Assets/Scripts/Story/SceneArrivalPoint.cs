using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class SceneArrivalPoint : MonoBehaviour
    {
        [SerializeField] private string arrivalId;
        [SerializeField] private LocalizedGameText locationName =
            new LocalizedGameText();

        public string ArrivalId => arrivalId;
        public LocalizedGameText LocationName => locationName;
        public Vector3 ArrivalPosition => transform.position;
        public Quaternion ArrivalRotation => transform.rotation;

        public void Configure(
            string configuredArrivalId,
            LocalizedGameText configuredLocationName)
        {
            arrivalId = NormalizeId(configuredArrivalId);
            locationName = configuredLocationName ??
                new LocalizedGameText();
        }

        private void OnValidate()
        {
            arrivalId = NormalizeId(arrivalId);
            locationName ??= new LocalizedGameText();
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
