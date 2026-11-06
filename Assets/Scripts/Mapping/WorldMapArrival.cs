using DiviniumShardana.Story;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    // Explicit destination identity, separate from ordinary POIs and narrative scene transfers.
    [DisallowMultipleComponent]
    public sealed class WorldMapArrival : MonoBehaviour
    {
        [SerializeField] private InnInteractable inn;
        [SerializeField] private SceneArrivalPoint arrival;
        [SerializeField] private string destinationId;
        public InnInteractable Inn => inn;
        public SceneArrivalPoint Arrival => arrival;
        public string DestinationId => inn != null ? inn.City?.CityId : destinationId;

        public void Configure(string id, SceneArrivalPoint point, InnInteractable innService = null)
        { destinationId = id; arrival = point; inn = innService; }
    }
}
