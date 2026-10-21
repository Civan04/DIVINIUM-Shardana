using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class NarrativeMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource introSource;
        [SerializeField] private AudioSource loopSource;
        [SerializeField] private AudioMixerGroup musicMixerGroup;
        private Coroutine fadeRoutine;

        public AudioSource IntroSource => introSource;
        public AudioSource LoopSource => loopSource;
        public AudioMixerGroup MusicMixerGroup => musicMixerGroup;
        public double LoopStartsAt { get; private set; }

        public void Configure(AudioSource intro, AudioSource loop, AudioMixerGroup group)
        {
            introSource = intro;
            loopSource = loop;
            musicMixerGroup = group;
            ConfigureSource(introSource, false);
            ConfigureSource(loopSource, true);
        }

        public void Play(AudioClip intro, AudioClip loop, float fadeInDuration)
        {
            StopImmediate();
            if (loop == null) return;
            if (introSource == null || loopSource == null || introSource == loopSource || musicMixerGroup == null)
            {
                Debug.LogError("Narrative music requires two sources routed to the Music mixer.", this);
                return;
            }
            ConfigureSource(introSource, false);
            ConfigureSource(loopSource, true);
            double start = AudioSettings.dspTime + 0.1;
            LoopStartsAt = start;
            if (intro != null)
            {
                introSource.clip = intro;
                introSource.PlayScheduled(start);
                LoopStartsAt += (double)intro.samples / intro.frequency;
                introSource.SetScheduledEndTime(LoopStartsAt);
            }
            loopSource.clip = loop;
            loopSource.PlayScheduled(LoopStartsAt);
            SetGain(fadeInDuration > 0f ? 0f : 1f);
            if (fadeInDuration > 0f) fadeRoutine = StartCoroutine(Fade(1f, fadeInDuration, false));
        }

        public void Stop(float duration)
        {
            CancelFade();
            if (!isActiveAndEnabled || duration <= 0f) StopImmediate();
            else fadeRoutine = StartCoroutine(Fade(0f, duration, true));
        }

        public void StopImmediate()
        {
            CancelFade();
            if (introSource != null) { introSource.Stop(); introSource.clip = null; }
            if (loopSource != null) { loopSource.Stop(); loopSource.clip = null; }
            LoopStartsAt = 0;
            SetGain(1f);
        }

        private void ConfigureSource(AudioSource source, bool loop)
        {
            if (source == null) return;
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            // Keep both DSP scheduling and playback frozen together on focus loss.
            source.ignoreListenerPause = false;
            source.priority = 64;
            source.outputAudioMixerGroup = musicMixerGroup;
        }

        private IEnumerator Fade(float target, float duration, bool stop)
        {
            float from = loopSource != null ? loopSource.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetGain(Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            SetGain(target);
            fadeRoutine = null;
            if (stop) StopImmediate();
        }

        private void SetGain(float gain)
        {
            if (introSource != null) introSource.volume = gain;
            if (loopSource != null) loopSource.volume = gain;
        }

        private void CancelFade()
        {
            if (fadeRoutine == null) return;
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        private void OnDisable() => StopImmediate();
    }
}
