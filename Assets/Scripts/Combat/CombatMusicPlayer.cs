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
        [SerializeField] private AudioMixerGroup musicMixerGroup;

        [Header("Presentation")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.75f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.45f;

        private Coroutine fadeRoutine;
        private bool isStopping;

        public AudioSource AudioSource => audioSource;
        public AudioClip GenericBattleClip => genericBattleClip;
        public AudioMixerGroup MusicMixerGroup => musicMixerGroup;
        public AudioClip CurrentClip => audioSource != null
            ? audioSource.clip
            : null;
        public bool IsPlaying => audioSource != null && audioSource.isPlaying;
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

        public void PlayEncounter(EncounterDefinition encounter)
        {
            AudioClip clip = encounter != null
                ? encounter.ResolveBattleMusic(genericBattleClip)
                : genericBattleClip;
            if (clip == null)
            {
                Stop();
                return;
            }

            EnsureSource();
            StopFade();
            audioSource.Stop();
            audioSource.clip = clip;
            audioSource.volume = Application.isPlaying &&
                fadeInDuration > 0f
                    ? 0f
                    : volume;
            audioSource.Play();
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
            if (!audioSource.isPlaying)
            {
                StopFade();
                audioSource.volume = volume;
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
                audioSource.volume = volume;
            }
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
            audioSource.ignoreListenerPause = true;
            audioSource.priority = 64;
            audioSource.outputAudioMixerGroup = musicMixerGroup;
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
                audioSource.volume = Mathf.Lerp(
                    startVolume,
                    targetVolume,
                    Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            if (audioSource != null)
            {
                audioSource.volume = targetVolume;
                if (stopWhenComplete)
                {
                    audioSource.Stop();
                    audioSource.volume = volume;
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
