using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Combat;
using UnityEngine;

namespace DiviniumShardana.World
{
    // Presentation only. The existing pickup/encounter remains the sole reward owner.
    public sealed class WorldChestPresentation : MonoBehaviour
    {
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private string completedId;
        [SerializeField] private bool encounter;
        [SerializeField] private Transform lid;
        [SerializeField] private bool infested;
        private bool initialized;
        private float opening;
        [SerializeField] private AudioSource openingSource;
        [SerializeField] private AudioClip openingClip;
        private bool openingSoundPending;
        private bool wasOpen;
        private CombatEncounterEntrance entrance;
        public int OpeningSoundsPlayed { get; private set; }
        private void Awake()=>entrance=GetComponent<CombatEncounterEntrance>();
        public bool IsOpen => state != null && (encounter ? state.IsEncounterDefeated(completedId) : state.IsPickupCollected(completedId));
        public void Configure(ExplorationStateSaveComponent owner, string id, Transform cover, bool battle = false)
        {
            if (state != null) state.Restored -= ResetPresentation;
            state = owner; completedId = id; lid = cover; encounter = battle; infested = battle;
            if (isActiveAndEnabled && state != null) state.Restored += ResetPresentation;
        }
        public void ConfigureAudio(AudioSource output, AudioClip sound) { openingSource = output; openingClip = sound; }
        private void OnEnable() { ResetPresentation(); if (state != null) state.Restored += ResetPresentation; }
        private void ResetPresentation() { initialized = openingSoundPending = false; openingSource?.Stop(); }
        private void OnDisable() { if (state != null) state.Restored -= ResetPresentation; ResetPresentation(); }
        private void LateUpdate()
        {
            if (lid == null || !GameSaveSession.IsGameplayReady || CombatController.IsCombatActive) return;
            float target = IsOpen ? 1 : 0;
            if (initialized && target > 0 && !wasOpen && !GameSaveSession.IsRestoring) openingSoundPending = true;
            opening = !initialized || GameSaveSession.IsRestoring || GameSettingsStore.ReduceMotion
                ? target : Mathf.MoveTowards(opening, target, Time.unscaledDeltaTime * 2.5f);
            initialized = true;
            wasOpen = target > 0;
            float tremble = infested && entrance == null && target == 0 && !GameSettingsStore.ReduceMotion
                ? Mathf.Sin(Time.time * 13f) * Mathf.Max(0, Mathf.Sin(Time.time * .7f) - .65f) * 4 : 0;
            lid.localRotation = Quaternion.Euler(opening * 72, 0, tremble);
            if (openingSoundPending && opening >= 1)
            {
                openingSoundPending = false;
                if (openingSource != null && openingClip != null)
                { openingSource.PlayOneShot(openingClip); OpeningSoundsPlayed++; }
            }
        }
    }
}
