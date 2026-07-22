using UnityEngine;

namespace DiviniumShardana.World
{
    public enum TimeOfDayPhase
    {
        Dawn,
        Morning,
        Afternoon,
        Sunset,
        Night
    }

    [CreateAssetMenu(menuName = "DIVINIUM/World/Time Of Day Profile", fileName = "TimeOfDay")]
    public sealed class TimeOfDayProfile : ScriptableObject
    {
        [SerializeField] private string profileId;
        [SerializeField] private TimeOfDayPhase phase;
        [SerializeField] private LocalizedWorldText displayName = new LocalizedWorldText();

        [Header("Sun")]
        [SerializeField, Range(0f, 1f)] private float solarTime01;
        [SerializeField] private Vector3 sunEulerAngles = new Vector3(45f, -30f, 0f);
        [SerializeField] private Color sunColor = Color.white;
        [SerializeField, Min(0f)] private float sunIntensity = 1f;
        [SerializeField, Range(0f, 1f)] private float shadowStrength = 1f;

        [Header("Ambient")]
        [SerializeField] private Color ambientSkyColor = new Color(0.21f, 0.23f, 0.26f);
        [SerializeField] private Color ambientEquatorColor = new Color(0.11f, 0.13f, 0.14f);
        [SerializeField] private Color ambientGroundColor = new Color(0.05f, 0.04f, 0.04f);
        [SerializeField, Min(0f)] private float ambientIntensity = 1f;

        [Header("Atmosphere")]
        [SerializeField] private bool fogEnabled;
        [SerializeField] private Color fogColor = new Color(0.35f, 0.38f, 0.42f);
        [SerializeField, Min(0f)] private float fogDensity = 0.005f;
        [SerializeField] private Color cameraBackgroundColor = new Color(0.025f, 0.03f, 0.035f);

        public string ProfileId => profileId;
        public TimeOfDayPhase Phase => phase;
        public string DisplayName => displayName.Resolve();
        public float SolarTime01 => solarTime01;
        public Vector3 SunEulerAngles => sunEulerAngles;
        public Color SunColor => sunColor;
        public float SunIntensity => sunIntensity;
        public float ShadowStrength => shadowStrength;
        public Color AmbientSkyColor => ambientSkyColor;
        public Color AmbientEquatorColor => ambientEquatorColor;
        public Color AmbientGroundColor => ambientGroundColor;
        public float AmbientIntensity => ambientIntensity;
        public bool FogEnabled => fogEnabled;
        public Color FogColor => fogColor;
        public float FogDensity => fogDensity;
        public Color CameraBackgroundColor => cameraBackgroundColor;

        public void Configure(
            string id,
            TimeOfDayPhase configuredPhase,
            LocalizedWorldText configuredName,
            float configuredSolarTime,
            Vector3 configuredSunEulerAngles,
            Color configuredSunColor,
            float configuredSunIntensity,
            float configuredShadowStrength,
            Color skyColor,
            Color equatorColor,
            Color groundColor,
            float configuredAmbientIntensity,
            bool configuredFogEnabled,
            Color configuredFogColor,
            float configuredFogDensity,
            Color backgroundColor)
        {
            profileId = id;
            phase = configuredPhase;
            displayName = configuredName ?? new LocalizedWorldText();
            solarTime01 = Mathf.Clamp01(configuredSolarTime);
            sunEulerAngles = configuredSunEulerAngles;
            sunColor = configuredSunColor;
            sunIntensity = Mathf.Max(0f, configuredSunIntensity);
            shadowStrength = Mathf.Clamp01(configuredShadowStrength);
            ambientSkyColor = skyColor;
            ambientEquatorColor = equatorColor;
            ambientGroundColor = groundColor;
            ambientIntensity = Mathf.Max(0f, configuredAmbientIntensity);
            fogEnabled = configuredFogEnabled;
            fogColor = configuredFogColor;
            fogDensity = Mathf.Max(0f, configuredFogDensity);
            cameraBackgroundColor = backgroundColor;
        }
    }
}
