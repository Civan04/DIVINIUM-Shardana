using UnityEngine;

namespace DiviniumShardana.World
{
    public enum WeatherKind
    {
        Clear,
        Overcast,
        Rain,
        Storm,
        Fog
    }

    [CreateAssetMenu(menuName = "DIVINIUM/World/Weather Profile", fileName = "Weather")]
    public sealed class WeatherProfile : ScriptableObject
    {
        [SerializeField] private string weatherId;
        [SerializeField] private WeatherKind kind;
        [SerializeField] private LocalizedWorldText displayName = new LocalizedWorldText();

        [Header("Lighting Modifiers")]
        [SerializeField, Min(0f)] private float sunIntensityMultiplier = 1f;
        [SerializeField] private Color sunColorTint = Color.white;
        [SerializeField, Min(0f)] private float ambientIntensityMultiplier = 1f;
        [SerializeField] private Color ambientColorTint = Color.white;
        [SerializeField] private Color cameraBackgroundTint = Color.white;

        [Header("Atmosphere")]
        [SerializeField] private bool addsFog;
        [SerializeField] private Color fogColor = new Color(0.35f, 0.38f, 0.42f);
        [SerializeField, Min(0f)] private float fogDensity;

        [Header("Effects")]
        [SerializeField, Min(0f)] private float precipitationRate;
        [SerializeField] private Color precipitationColor = new Color(0.65f, 0.78f, 0.9f, 0.72f);
        [SerializeField, Range(0f, 1f)] private float windStrength;
        [SerializeField, Min(0f)] private float lightningFlashesPerMinute;
        [SerializeField, Min(0f)] private float lightningIntensity = 2f;
        [SerializeField] private AudioClip ambienceLoop;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.65f;

        public string WeatherId => weatherId;
        public WeatherKind Kind => kind;
        public string DisplayName => displayName.Resolve();
        public float SunIntensityMultiplier => sunIntensityMultiplier;
        public Color SunColorTint => sunColorTint;
        public float AmbientIntensityMultiplier => ambientIntensityMultiplier;
        public Color AmbientColorTint => ambientColorTint;
        public Color CameraBackgroundTint => cameraBackgroundTint;
        public bool AddsFog => addsFog;
        public Color FogColor => fogColor;
        public float FogDensity => fogDensity;
        public float PrecipitationRate => precipitationRate;
        public Color PrecipitationColor => precipitationColor;
        public float WindStrength => windStrength;
        public float LightningFlashesPerMinute => lightningFlashesPerMinute;
        public float LightningIntensity => lightningIntensity;
        public AudioClip AmbienceLoop => ambienceLoop;
        public float AmbienceVolume => ambienceVolume;

        public void Configure(
            string id,
            WeatherKind configuredKind,
            LocalizedWorldText configuredName,
            float sunMultiplier,
            Color sunTint,
            float ambientMultiplier,
            Color ambientTint,
            Color backgroundTint,
            bool configuredAddsFog,
            Color configuredFogColor,
            float configuredFogDensity,
            float configuredPrecipitationRate,
            Color configuredPrecipitationColor,
            float configuredWindStrength,
            float flashesPerMinute,
            float configuredLightningIntensity,
            AudioClip configuredAmbienceLoop = null,
            float configuredAmbienceVolume = 0.65f)
        {
            weatherId = id;
            kind = configuredKind;
            displayName = configuredName ?? new LocalizedWorldText();
            sunIntensityMultiplier = Mathf.Max(0f, sunMultiplier);
            sunColorTint = sunTint;
            ambientIntensityMultiplier = Mathf.Max(0f, ambientMultiplier);
            ambientColorTint = ambientTint;
            cameraBackgroundTint = backgroundTint;
            addsFog = configuredAddsFog;
            fogColor = configuredFogColor;
            fogDensity = Mathf.Max(0f, configuredFogDensity);
            precipitationRate = Mathf.Max(0f, configuredPrecipitationRate);
            precipitationColor = configuredPrecipitationColor;
            windStrength = Mathf.Clamp01(configuredWindStrength);
            lightningFlashesPerMinute = Mathf.Max(0f, flashesPerMinute);
            lightningIntensity = Mathf.Max(0f, configuredLightningIntensity);
            ambienceLoop = configuredAmbienceLoop;
            ambienceVolume = Mathf.Clamp01(configuredAmbienceVolume);
        }
    }
}
