using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatMusicPlayer : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip genericBattleClip;
        [SerializeField] private AudioSource introSource;
        [SerializeField] private AudioClip genericBattleIntro;
        [SerializeField] private AudioMixerGroup musicMixerGroup;

        [Header("Presentation")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.75f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.45f;

        private Coroutine fadeRoutine;
        private bool isStopping;
        private bool narrativeMuted;

        public AudioSource AudioSource => audioSource;
        public AudioSource IntroSource => introSource;
        public AudioClip GenericBattleIntro => genericBattleIntro;
        public double LoopStartsAt { get; private set; }
        public bool IsNarrativeMuted => narrativeMuted;
        public AudioClip GenericBattleClip => genericBattleClip;
        public AudioMixerGroup MusicMixerGroup => musicMixerGroup;
        public AudioClip CurrentClip => audioSource != null
            ? audioSource.clip
            : null;
        public bool IsPlaying => LoopStartsAt > 0 || (audioSource != null && audioSource.isPlaying) ||
            (introSource != null && introSource.isPlaying);
        public bool IsStopping => isStopping;
        public float TargetVolume => volume;
        public float FadeInDuration => fadeInDuration;
        public float FadeOutDuration => fadeOutDuration;

        public void Configure(
            AudioSource configuredSource,
            AudioClip configuredGenericClip,
            AudioMixerGroup configuredMixerGroup,
            float configuredVolume = 1f,
            float configuredFadeIn = 0.75f,
            float configuredFadeOut = 0.45f)
        {
            audioSource = configuredSource;
            genericBattleClip = configuredGenericClip;
            musicMixerGroup = configuredMixerGroup;
            volume = Mathf.Clamp01(configuredVolume);
            fadeInDuration = Mathf.Max(0f, configuredFadeIn);
            fadeOutDuration = Mathf.Max(0f, configuredFadeOut);
            ConfigureSource();
        }

        public void ConfigureIntro(AudioSource source, AudioClip clip)
        {
            if (source != null && source == audioSource)
                throw new System.ArgumentException("Battle intro and loop require distinct sources.");
            introSource = source;
            genericBattleIntro = clip;
            ConfigureSource();
        }

        public void PlayEncounter(EncounterDefinition encounter, bool continueIfPlaying = false)
        {
            AudioClip clip = encounter != null
                ? encounter.ResolveBattleMusic(genericBattleClip)
                : genericBattleClip;
            if (clip == null)
            {
                Stop();
                return;
            }
            if (continueIfPlaying && IsPlaying && !isStopping && CurrentClip == clip) return;

            EnsureSource();
            StopFade();
            audioSource.Stop();
            introSource?.Stop();
            narrativeMuted = false;
            audioSource.clip = clip;
            SetGain(Application.isPlaying &&
                fadeInDuration > 0f
                    ? 0f
                    : volume);
            AudioClip intro = encounter != null
                ? encounter.ResolveBattleMusicIntro(genericBattleIntro) : genericBattleIntro;
            LoopStartsAt = 0;
            if (intro != null && introSource != null)
            {
                double start = AudioSettings.dspTime + .1;
                LoopStartsAt = start + (double)intro.samples / intro.frequency;
                introSource.clip = intro;
                introSource.PlayScheduled(start);
                introSource.SetScheduledEndTime(LoopStartsAt);
                audioSource.PlayScheduled(LoopStartsAt);
            }
            else audioSource.Play();
            isStopping = false;

            if (Application.isPlaying && fadeInDuration > 0f)
            {
                fadeRoutine = StartCoroutine(FadeRoutine(
                    volume,
                    fadeInDuration,
                    false));
            }
        }

        public void Stop(bool immediate = false)
        {
            if (audioSource == null)
            {
                return;
            }
            if (isStopping && !immediate)
            {
                return;
            }
            if (!IsPlaying)
            {
                StopFade();
                SetGain(volume);
                return;
            }
            if (immediate || !Application.isPlaying || !isActiveAndEnabled || fadeOutDuration <= 0f)
            {
                StopImmediate();
                return;
            }

            StopFade();
            isStopping = true;
            fadeRoutine = StartCoroutine(FadeRoutine(
                0f,
                fadeOutDuration,
                true));
        }

        public void StopImmediate()
        {
            StopFade();
            if (audioSource != null)
            {
                audioSource.Stop();
            }
            introSource?.Stop();
            LoopStartsAt = 0;
            narrativeMuted = false;
            SetGain(volume);
        }

        public void SetNarrativeMuted(bool muted)
        {
            if (narrativeMuted == muted) return;
            narrativeMuted = muted;
            if (!IsPlaying || isStopping) return;
            StopFade();
            float target = muted ? 0f : volume;
            if (Application.isPlaying && isActiveAndEnabled)
                fadeRoutine = StartCoroutine(FadeRoutine(target, .35f, false));
            else SetGain(target);
        }

        private void EnsureSource()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
            ConfigureSource();
        }

        private void ConfigureSource()
        {
            if (audioSource == null)
            {
                return;
            }

            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.spatialBlend = 0f;
            // Intro and loop must freeze on the same DSP clock when focus is lost.
            audioSource.ignoreListenerPause = false;
            audioSource.priority = 64;
            audioSource.outputAudioMixerGroup = musicMixerGroup;
            if (introSource != null)
            {
                introSource.playOnAwake = false;
                introSource.loop = false;
                introSource.spatialBlend = 0f;
                introSource.ignoreListenerPause = false;
                introSource.priority = 64;
                introSource.outputAudioMixerGroup = musicMixerGroup;
            }
        }

        private void SetGain(float gain)
        {
            if (audioSource != null) audioSource.volume = gain;
            if (introSource != null) introSource.volume = gain;
        }

        private IEnumerator FadeRoutine(
            float targetVolume,
            float duration,
            bool stopWhenComplete)
        {
            float startVolume = audioSource != null
                ? audioSource.volume
                : 0f;
            float elapsed = 0f;
            while (audioSource != null && elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetGain(Mathf.Lerp(
                    startVolume,
                    targetVolume,
                    Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }

            if (audioSource != null)
            {
                SetGain(targetVolume);
                if (stopWhenComplete)
                {
                    audioSource.Stop();
                    introSource?.Stop();
                    LoopStartsAt = 0;
                    narrativeMuted = false;
                    SetGain(volume);
                }
            }

            fadeRoutine = null;
            isStopping = false;
        }

        private void StopFade()
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            isStopping = false;
        }

        private void OnDisable()
        {
            StopImmediate();
        }

        private void OnValidate()
        {
            volume = Mathf.Clamp01(volume);
            fadeInDuration = Mathf.Max(0f, fadeInDuration);
            fadeOutDuration = Mathf.Max(0f, fadeOutDuration);
            ConfigureSource();
        }
    }
}
