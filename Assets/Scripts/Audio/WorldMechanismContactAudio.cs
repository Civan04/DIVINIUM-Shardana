using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class WorldMechanismContactAudio : MonoBehaviour
    {
        [SerializeField] private WorldMechanismPresentation mechanism;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip clip;
        public AudioSource Source => source;
        public int ContactsPlayed { get; private set; }

        public void Configure(WorldMechanismPresentation owner, AudioSource output, AudioClip contact)
        {
            if (mechanism != null) mechanism.OpeningCompleted -= PlayContact;
            mechanism = owner; source = output; clip = contact;
            if (isActiveAndEnabled && mechanism != null) mechanism.OpeningCompleted += PlayContact;
        }

        private void OnEnable()
        { if (mechanism != null) mechanism.OpeningCompleted += PlayContact; }

        private void PlayContact()
        {
            if (source == null || clip == null || !GameSaveSession.IsGameplayReady || GameSaveSession.IsRestoring || CombatController.IsCombatActive) return;
            source.PlayOneShot(clip);
            ContactsPlayed++;
        }

        private void OnDisable()
        {
            if (mechanism != null) mechanism.OpeningCompleted -= PlayContact;
            if (source != null) source.Stop();
        }
    }
}
