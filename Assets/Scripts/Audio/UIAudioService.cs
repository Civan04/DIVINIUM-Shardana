using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Audio
{
    public enum UISound
    {
        Submit,
        Back,
        Hover,
        Error
    }

    [DisallowMultipleComponent]
    public sealed class UIAudioService : MonoBehaviour
    {
        private const string DefaultProfileResourcePath =
            "UI/DiviniumUIAudioProfile";
        private static UIAudioService instance;

        private AudioSource source;
        private UIAudioProfile activeProfile;
        private readonly float[] lastPlayTimes =
        {
            float.NegativeInfinity,
            float.NegativeInfinity,
            float.NegativeInfinity,
            float.NegativeInfinity
        };

        public static bool IsConfigured => instance != null &&
            instance.activeProfile != null &&
            instance.activeProfile.HasCoreCues &&
            instance.source != null &&
            instance.source.outputAudioMixerGroup != null;
        public static string OutputGroupName => IsConfigured
            ? instance.source.outputAudioMixerGroup.name
            : string.Empty;
        public static UIAudioProfile ActiveProfile => instance != null
            ? instance.activeProfile
            : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static void Configure(
            UIAudioProfile profile,
            AudioMixer fallbackMixer = null)
        {
            UIAudioService service = GetOrCreate();
            service.ApplyProfile(profile, fallbackMixer);
        }

        public static void Play(UISound sound, float volume = 1f)
        {
            UIAudioService service = GetOrCreate();
            if (service.source == null || service.activeProfile == null)
            {
                return;
            }

            UIAudioCue cue = service.activeProfile.GetCue(sound);
            if (cue == null || !cue.IsConfigured)
            {
                return;
            }

            int soundIndex = (int)sound;
            if (soundIndex < 0 || soundIndex >= service.lastPlayTimes.Length)
            {
                return;
            }
            if (Time.unscaledTime - service.lastPlayTimes[soundIndex] <
                cue.MinimumInterval)
            {
                return;
            }

            service.lastPlayTimes[soundIndex] = Time.unscaledTime;
            float requestedVolume = Mathf.Clamp01(volume);
            service.source.PlayOneShot(
                cue.PrimaryClip,
                requestedVolume * cue.Volume);
            if (cue.AccentClip != null && cue.AccentVolume > 0f)
            {
                service.source.PlayOneShot(
                    cue.AccentClip,
                    requestedVolume * cue.AccentVolume);
            }
        }

        private static UIAudioService GetOrCreate()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<UIAudioService>(FindObjectsInactive.Include);
            if (instance == null)
            {
                GameObject serviceObject = new GameObject("UI Audio Service");
                instance = serviceObject.AddComponent<UIAudioService>();
            }

            DontDestroyOnLoad(instance.gameObject);
            instance.EnsureSource();
            instance.EnsureProfile();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSource();
            EnsureProfile();
        }

        private void EnsureSource()
        {
            if (source == null)
            {
                source = GetComponent<AudioSource>();
            }
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.bypassReverbZones = true;
            source.dopplerLevel = 0f;
            source.priority = 32;
        }

        private void EnsureProfile()
        {
            if (activeProfile == null)
            {
                ApplyProfile(
                    Resources.Load<UIAudioProfile>(
                        DefaultProfileResourcePath),
                    null);
            }
        }

        private void ApplyProfile(
            UIAudioProfile profile,
            AudioMixer fallbackMixer)
        {
            activeProfile = profile != null
                ? profile
                : Resources.Load<UIAudioProfile>(
                    DefaultProfileResourcePath);
            if (activeProfile == null)
            {
                RouteToMixer(fallbackMixer, "UI");
                return;
            }

            AudioMixer mixer = activeProfile.Mixer != null
                ? activeProfile.Mixer
                : fallbackMixer;
            RouteToMixer(mixer, activeProfile.MixerGroupName);
        }

        private void RouteToMixer(
            AudioMixer mixer,
            string mixerGroupName)
        {
            EnsureSource();
            if (mixer == null || string.IsNullOrEmpty(mixerGroupName))
            {
                source.outputAudioMixerGroup = null;
                return;
            }

            AudioMixerGroup[] matches = mixer.FindMatchingGroups(mixerGroupName);
            AudioMixerGroup selected = null;
            for (int i = 0; i < matches.Length; i++)
            {
                if (matches[i] != null && matches[i].name == mixerGroupName)
                {
                    selected = matches[i];
                    break;
                }
            }

            source.outputAudioMixerGroup = selected ?? (matches.Length > 0 ? matches[0] : null);
            if (source.outputAudioMixerGroup == null)
            {
                Debug.LogWarning("UIAudioService could not find AudioMixer group '" + mixerGroupName + "'.");
            }
        }

    }
}
