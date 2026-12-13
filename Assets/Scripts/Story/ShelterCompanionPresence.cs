using System;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class ShelterCompanionPresence : MonoBehaviour
    {
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private GameObject visual;
        [SerializeField] private GameObject[] stagedVisuals = Array.Empty<GameObject>();
        [SerializeField] private WorldPreparationInteractable preparation;

        public bool IsVisible => visual != null && visual.activeInHierarchy;
        public GameObject Visual => visual;

        public void Configure(PartyRosterComponent roster, GameObject actor,
            GameObject[] cinematicActors, WorldPreparationInteractable work)
        { party = roster; visual = actor; stagedVisuals = cinematicActors; preparation = work; }

        private void LateUpdate()
        {
            bool show = GameSaveSession.IsGameplayReady && !GameSaveSession.IsRestoring &&
                !LoadingScreen.IsLoading && !NarrativeSlideshowController.IsPlaying &&
                party != null && party.FindMember("jonah")?.isAvailable == true &&
                (preparation == null || !preparation.IsPreparing);
            // Story staging owns its actor first; the free-play presence never duplicates it.
            foreach (var actor in stagedVisuals)
                if (actor != null && actor.activeInHierarchy) show = false;
            if (visual != null && visual.activeSelf != show) visual.SetActive(show);
        }

        private void OnDisable() { if (visual != null) visual.SetActive(false); }
    }
}
