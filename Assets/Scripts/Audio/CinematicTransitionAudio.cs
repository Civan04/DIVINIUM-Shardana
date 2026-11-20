using System;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [Serializable]
    public sealed class CinematicSoundRoute
    {
        public string fromScene;
        public string toScene;
        public AudioClip clip;
    }

    [DisallowMultipleComponent]
    public sealed class CinematicTransitionAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private CinematicSoundRoute[] routes = Array.Empty<CinematicSoundRoute>();
        public AudioSource Source => source;
        public int CuesPlayed { get; private set; }
        public void Configure(AudioSource output, CinematicSoundRoute[] sounds)
        { source = output; routes = sounds ?? Array.Empty<CinematicSoundRoute>(); }

        // Called only after the source is covered and the asynchronous load was accepted.
        public float PlayCoveredTransition(string from, string to)
        {
            if (source == null) return 0;
            source.Stop();
            foreach (var route in routes)
            {
                if (route == null || route.fromScene != from || route.toScene != to || route.clip == null) continue;
                source.PlayOneShot(route.clip); CuesPlayed++;
                return route.clip.length + .05f;
            }
            return 0;
        }

        private void OnDisable() { if (source != null) source.Stop(); }
    }
}
