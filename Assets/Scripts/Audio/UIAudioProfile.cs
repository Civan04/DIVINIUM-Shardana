using System;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Audio
{
    [Serializable]
    public sealed class UIAudioCue
    {
        [SerializeField] private AudioClip primaryClip;
        [SerializeField] private AudioClip accentClip;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0f, 1f)] private float accentVolume;
        [SerializeField, Min(0f)] private float minimumInterval = 0.05f;

        public AudioClip PrimaryClip => primaryClip;
        public AudioClip AccentClip => accentClip;
        public float Volume => volume;
        public float AccentVolume => accentVolume;
        public float MinimumInterval => minimumInterval;
        public bool IsConfigured => primaryClip != null;
    }

    [CreateAssetMenu(
        fileName = "DiviniumUIAudioProfile",
        menuName = "DIVINIUM/Audio/UI Audio Profile")]
    public sealed class UIAudioProfile : ScriptableObject
    {
        [Header("Routing")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private string mixerGroupName = "UI";

        [Header("Cues")]
        [SerializeField] private UIAudioCue submit = new UIAudioCue();
        [SerializeField] private UIAudioCue back = new UIAudioCue();
        [SerializeField] private UIAudioCue hover = new UIAudioCue();
        [SerializeField] private UIAudioCue error = new UIAudioCue();

        public AudioMixer Mixer => mixer;
        public string MixerGroupName => mixerGroupName;
        public bool HasCoreCues => submit != null && submit.IsConfigured &&
            back != null && back.IsConfigured &&
            hover != null && hover.IsConfigured &&
            error != null && error.IsConfigured;

        public UIAudioCue GetCue(UISound sound)
        {
            switch (sound)
            {
                case UISound.Submit:
                    return submit;
                case UISound.Back:
                    return back;
                case UISound.Hover:
                    return hover;
                case UISound.Error:
                    return error;
                default:
                    return null;
            }
        }
    }
}
