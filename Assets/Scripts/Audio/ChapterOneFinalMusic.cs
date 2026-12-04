using System.Collections;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class ChapterOneFinalMusic : MonoBehaviour
    {
        [SerializeField] private NarrativeMusicPlayer player;
        [SerializeField] private AudioClip shore, village, shelter, credits;
        [SerializeField] private bool interior;
        private AudioClip current;
        private Coroutine transition;
        private bool closing;

        public AudioClip CurrentCue => current;
        public bool IsPlaying => player != null && player.LoopSource != null && player.LoopSource.clip == current && player.LoopSource.isPlaying;
        public void Configure(NarrativeMusicPlayer music, AudioClip shoreCue, AudioClip villageCue,
            AudioClip shelterCue, AudioClip creditsCue, bool house)
        { player = music; shore = shoreCue; village = villageCue; shelter = shelterCue; credits = creditsCue; interior = house; }

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady) return;
            if (LoadingScreen.BlocksScenePresentation)
            {
                if (!closing)
                {
                    if (transition != null) StopCoroutine(transition);
                    transition = null; player.Stop(.6f); closing = true;
                }
                return;
            }
            if (closing) { closing = false; current = null; }
            var ending = FindFirstObjectByType<ChapterOneEndingDirector>();
            AudioClip wanted = ending != null && ending.IsShowing && !ending.IsWaitingForSave ? credits :
                interior ? shelter : FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsShore == true ? shore : village;
            if (wanted == null || wanted == current) return;
            if (transition != null) StopCoroutine(transition);
            transition = StartCoroutine(Change(wanted));
        }

        private IEnumerator Change(AudioClip next)
        {
            bool wasPlaying = current != null;
            current = next;
            if (wasPlaying) { player.Stop(.7f); yield return new WaitForSecondsRealtime(.75f); }
            player.Play(null, next, 1.4f);
            transition = null;
        }

        private void OnDisable()
        {
            if (transition != null) StopCoroutine(transition);
            transition = null; current = null; player?.StopImmediate();
        }
    }
}
