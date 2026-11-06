using System.Collections;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Combat;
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
        [SerializeField] private AudioClip intro;
        [SerializeField] private bool stopForCombatMusic;
        [SerializeField] private StoryFlowStateSaveComponent storyState;
        [SerializeField] private string waitForSequenceId;
        [SerializeField, Min(0f)] private float fadeIn = 1.2f;
        [SerializeField, Min(0f)] private float fadeOut = .35f;
        private bool started;
        private bool stopping;
        private Coroutine begin;
        private CombatMusicPlayer combatMusic;
        private bool stoppingForCombat;
        private bool combatBegan;

        public AudioClip Loop => loop;
        public NarrativeMusicPlayer Player => player;
        public AudioClip Intro => intro;
        public bool StopsForCombatMusic => stopForCombatMusic;

        public void Configure(NarrativeMusicPlayer musicPlayer, AudioClip musicLoop,
            StoryFlowStateSaveComponent prerequisiteState = null, string prerequisiteSequence = null)
        {
            player = musicPlayer;
            loop = musicLoop;
            storyState = prerequisiteState;
            waitForSequenceId = prerequisiteSequence;
        }

        public void ConfigureIntro(AudioClip opening, bool stopOnEncounter = false)
        { intro = opening; stopForCombatMusic = stopOnEncounter; }

        private void OnEnable()
        {
            started = stopping = false;
            stoppingForCombat = combatBegan = false;
            combatMusic = null;
            begin = StartCoroutine(Begin());
        }

        private IEnumerator Begin()
        {
            // New Game's prologue owns the music until the world is revealed.
            while (!GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation || NarrativeSlideshowController.IsPlaying ||
                (storyState != null && !string.IsNullOrEmpty(waitForSequenceId) && !storyState.IsSequenceCompleted(waitForSequenceId)))
                yield return null;
            if (player == null || loop == null) yield break;
            player.Play(intro, loop, fadeIn);
            started = true;
            begin = null;
        }

        private void Update()
        {
            if (!started) return;
            if (stoppingForCombat && CombatController.IsCombatActive) combatBegan = true;
            if (stopping)
            {
                // An aborted approach returns to ambience; a completed battle does not replay the ceremony.
                if (stoppingForCombat && !combatBegan && !LoadingScreen.BlocksScenePresentation &&
                    (combatMusic == null || !combatMusic.IsPlaying))
                {
                    player.Play(null, loop, fadeIn);
                    stopping = stoppingForCombat = false;
                }
                return;
            }
            if (stopForCombatMusic && combatMusic == null)
                combatMusic = FindFirstObjectByType<CombatMusicPlayer>();
            bool encounter = stopForCombatMusic && combatMusic != null && combatMusic.IsPlaying;
            if (!LoadingScreen.BlocksScenePresentation && !encounter) return;
            stopping = true;
            stoppingForCombat = encounter;
            combatBegan = CombatController.IsCombatActive;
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
