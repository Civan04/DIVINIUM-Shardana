using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [Serializable]
    public sealed class NarrativeSlide
    {
        [SerializeField] private Sprite image;
        [SerializeField] private LocalizedGameText title =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText body =
            new LocalizedGameText();
        [SerializeField, Min(0f)] private float minimumDuration = 0.6f;
        [SerializeField, Min(0f)] private float autoAdvanceDelay;

        public Sprite Image => image;
        public LocalizedGameText Title => title;
        public LocalizedGameText Body => body;
        public float MinimumDuration => minimumDuration;
        public float AutoAdvanceDelay => autoAdvanceDelay;

        public void Configure(
            Sprite configuredImage,
            LocalizedGameText configuredTitle,
            LocalizedGameText configuredBody,
            float configuredMinimumDuration = 0.6f,
            float configuredAutoAdvanceDelay = 0f)
        {
            image = configuredImage;
            title = configuredTitle ?? new LocalizedGameText();
            body = configuredBody ?? new LocalizedGameText();
            minimumDuration = Mathf.Max(
                0f,
                configuredMinimumDuration);
            autoAdvanceDelay = Mathf.Max(
                0f,
                configuredAutoAdvanceDelay);
        }

        private void OnValidate()
        {
            title ??= new LocalizedGameText();
            body ??= new LocalizedGameText();
            minimumDuration = Mathf.Max(0f, minimumDuration);
            autoAdvanceDelay = Mathf.Max(0f, autoAdvanceDelay);
        }
    }

    [CreateAssetMenu(
        menuName = "DIVINIUM/Story/Narrative Slideshow",
        fileName = "NarrativeSlideshow")]
    public sealed class NarrativeSlideshowDefinition : ScriptableObject
    {
        [SerializeField] private string slideshowId;
        [SerializeField] private bool skippable = true;
        [SerializeField] private bool worldOverlay;
        [SerializeField] private bool fadeThroughBlack;
        [Header("Music (optional)")]
        [SerializeField] private AudioClip musicIntro;
        [SerializeField] private AudioClip musicLoop;
        [SerializeField] private List<NarrativeSlide> slides =
            new List<NarrativeSlide>();

        public string SlideshowId => slideshowId;
        public bool Skippable => skippable;
        public bool WorldOverlay => worldOverlay;
        public bool FadeThroughBlack => fadeThroughBlack;
        public AudioClip MusicIntro => musicIntro;
        public AudioClip MusicLoop => musicLoop;
        public IReadOnlyList<NarrativeSlide> Slides => slides;

        public void Configure(
            string configuredSlideshowId,
            bool configuredSkippable,
            IReadOnlyList<NarrativeSlide> configuredSlides)
        {
            slideshowId = NormalizeId(configuredSlideshowId);
            skippable = configuredSkippable;
            slides = configuredSlides != null
                ? new List<NarrativeSlide>(configuredSlides)
                : new List<NarrativeSlide>();
        }

        public void ConfigureWorldOverlay(bool enabled)
        {
            worldOverlay = enabled;
        }

        public void ConfigureBlackTransitions(bool enabled) => fadeThroughBlack = enabled;

        public void ConfigureMusic(AudioClip intro, AudioClip loop)
        {
            musicIntro = intro;
            musicLoop = loop;
        }

        public bool IsValid(out string error)
        {
            if (musicIntro != null && musicLoop == null)
            {
                error = "Slideshow music intro requires a loop.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(slideshowId))
            {
                error = "Slideshow ID is empty.";
                return false;
            }
            if (slides == null || slides.Count == 0)
            {
                error = "Slideshow has no slides.";
                return false;
            }
            for (int i = 0; i < slides.Count; i++)
            {
                if (slides[i] == null)
                {
                    error = "Slideshow contains an empty slide.";
                    return false;
                }
                if (worldOverlay && slides[i].Image == null)
                {
                    error = "World overlay slide has no logo image.";
                    return false;
                }
            }
            error = string.Empty;
            return true;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            slideshowId = NormalizeId(slideshowId);
            slides ??= new List<NarrativeSlide>();
        }
    }
}
