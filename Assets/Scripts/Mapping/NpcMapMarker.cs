using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    [DisallowMultipleComponent]
    public sealed class NpcMapMarker : MonoBehaviour
    {
        private static readonly HashSet<NpcMapMarker> active = new HashSet<NpcMapMarker>();
        [SerializeField] private GameIconCatalog icons;
        [SerializeField] private Renderer presentation;
        [SerializeField] private bool showOnMinimap = true;
        [SerializeField] private bool showOnZoneMap = true;
        private CompanionFollower follower;
        private MapMarkerDefinition definition;
        public static IEnumerable<NpcMapMarker> Active => active;
        public bool IsAvailable => isActiveAndEnabled && GetComponent<PlayerMotor>() == null &&
            (follower == null || !follower.IsFollowing && !follower.IsAvailable) &&
            (presentation == null || presentation.enabled && !presentation.forceRenderingOff && presentation.gameObject.activeInHierarchy);
        public MapMarkerDefinition Definition => definition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => active.Clear();

        public void Configure(GameIconCatalog catalog, Renderer visiblePresentation)
        { icons = catalog; presentation = visiblePresentation; follower = GetComponentInParent<CompanionFollower>(); BuildDefinition(); }
        private void OnEnable()
        {
            follower = GetComponentInParent<CompanionFollower>();
            if (icons == null) icons = Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            BuildDefinition(); active.Add(this);
        }
        private void OnDisable() => active.Remove(this);
        private void BuildDefinition()
        {
            definition = new MapMarkerDefinition();
            definition.Configure("npc." + GetInstanceID(), "", "NPC", "Personaggio", "", "", "", transform.position,
                MapMarkerCategory.Npc, DiviniumUiPalette.MutedGold(this), false, showOnMinimap, showOnZoneMap, false, icons != null ? icons.Find("map_npc") : null);
            definition.Track(transform);
        }
    }
}
