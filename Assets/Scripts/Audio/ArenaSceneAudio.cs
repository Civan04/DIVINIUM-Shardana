using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class ArenaSceneAudio : MonoBehaviour
    {
        [SerializeField] private ArenaOpeningDirector director;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip stoneBreak;
        public int BreachesPlayed { get; private set; }
        public AudioSource Source => source;

        public void Configure(ArenaOpeningDirector owner, AudioSource output, AudioClip stone)
        {
            if (director != null) director.BreachOpened -= PlayBreach;
            director = owner; source = output; stoneBreak = stone;
            if (isActiveAndEnabled && director != null) director.BreachOpened += PlayBreach;
        }
        private void OnEnable() { if (director != null) director.BreachOpened += PlayBreach; }
        private void PlayBreach()
        {
            if (source == null || stoneBreak == null || GameSaveSession.IsRestoring ||
                !GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation) return;
            source.PlayOneShot(stoneBreak); BreachesPlayed++;
        }
        private void OnDisable()
        {
            if (director != null) director.BreachOpened -= PlayBreach;
            if (source != null) source.Stop();
        }
    }
}
