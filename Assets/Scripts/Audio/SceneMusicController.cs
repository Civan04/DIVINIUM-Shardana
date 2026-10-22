using System.Collections;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class SceneMusicController : MonoBehaviour
    {
        [SerializeField] private NarrativeMusicPlayer player;
        [SerializeField] private AudioClip loop;
        [SerializeField] private StoryFlowStateSaveComponent storyState;
        [SerializeField] private string waitForSequenceId;
        [SerializeField, Min(0f)] private float fadeIn = 1.2f;
        [SerializeField, Min(0f)] private float fadeOut = .35f;
        private bool started;
        private bool stopping;
        private Coroutine begin;

        public AudioClip Loop => loop;
        public NarrativeMusicPlayer Player => player;

        public void Configure(NarrativeMusicPlayer musicPlayer, AudioClip musicLoop,
            StoryFlowStateSaveComponent prerequisiteState = null, string prerequisiteSequence = null)
        {
            player = musicPlayer;
            loop = musicLoop;
            storyState = prerequisiteState;
            waitForSequenceId = prerequisiteSequence;
        }

        private void OnEnable()
        {
            started = stopping = false;
            begin = StartCoroutine(Begin());
        }

        private IEnumerator Begin()
        {
            // New Game's prologue owns the music until the world is revealed.
            while (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading || NarrativeSlideshowController.IsPlaying ||
                (storyState != null && !string.IsNullOrEmpty(waitForSequenceId) && !storyState.IsSequenceCompleted(waitForSequenceId)))
                yield return null;
            if (player == null || loop == null) yield break;
            player.Play(null, loop, fadeIn);
            started = true;
            begin = null;
        }

        private void Update()
        {
            if (!started || stopping || !LoadingScreen.IsLoading) return;
            stopping = true;
            player.Stop(fadeOut);
        }

        private void OnDisable()
        {
            if (begin != null) StopCoroutine(begin);
            begin = null;
            player?.StopImmediate();
        }
    }
}
