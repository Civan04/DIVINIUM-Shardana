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
        private const float HoverCooldown = 0.035f;
        private static UIAudioService instance;

        private AudioSource source;
        private AudioClip submitClip;
        private AudioClip backClip;
        private AudioClip hoverClip;
        private AudioClip errorClip;
        private float lastHoverTime = float.NegativeInfinity;

        public static bool IsConfigured => instance != null && instance.source != null && instance.source.outputAudioMixerGroup != null;
        public static string OutputGroupName => IsConfigured ? instance.source.outputAudioMixerGroup.name : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static void Configure(
            AudioMixer mixer,
            string mixerGroupName,
            AudioClip submit,
            AudioClip back,
            AudioClip hover,
            AudioClip error)
        {
            UIAudioService service = GetOrCreate();
            service.submitClip = submit != null ? submit : service.submitClip;
            service.backClip = back != null ? back : service.backClip;
            service.hoverClip = hover != null ? hover : service.hoverClip;
            service.errorClip = error != null ? error : service.errorClip;
            service.RouteToMixer(mixer, mixerGroupName);
        }

        public static void Play(UISound sound, float volume = 1f)
        {
            if (instance == null || instance.source == null)
            {
                return;
            }

            if (sound == UISound.Hover)
            {
                if (Time.unscaledTime - instance.lastHoverTime < HoverCooldown)
                {
                    return;
                }
                instance.lastHoverTime = Time.unscaledTime;
            }

            AudioClip clip = instance.GetClip(sound);
            if (clip != null)
            {
                instance.source.PlayOneShot(clip, Mathf.Clamp01(volume));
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
        }

        private void RouteToMixer(AudioMixer mixer, string mixerGroupName)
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

        private AudioClip GetClip(UISound sound)
        {
            switch (sound)
            {
                case UISound.Submit:
                    return submitClip;
                case UISound.Back:
                    return backClip;
                case UISound.Hover:
                    return hoverClip;
                case UISound.Error:
                    return errorClip != null ? errorClip : backClip;
                default:
                    return null;
            }
        }
    }
}
