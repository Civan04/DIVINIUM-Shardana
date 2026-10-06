using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using DiviniumShardana.SaveSystem;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class WorldEnvironmentController : MonoBehaviour
    {
        private struct VisualState
        {
            public Quaternion sunRotation;
            public Color sunColor;
            public float sunIntensity;
            public float shadowStrength;
            public Color ambientSky;
            public Color ambientEquator;
            public Color ambientGround;
            public float ambientIntensity;
            public Color fogColor;
            public float fogDensity;
            public Color cameraBackground;
            public float solarTime01;
            public float precipitationRate;
            public Color precipitationColor;
            public float windStrength;
            public float lightningFlashesPerMinute;
            public float lightningIntensity;
            public AudioClip ambienceLoop;
            public float ambienceVolume;

            public static VisualState Lerp(VisualState from, VisualState to, float t)
            {
                t = Mathf.Clamp01(t);
                return new VisualState
                {
                    sunRotation = Quaternion.Slerp(from.sunRotation, to.sunRotation, t),
                    sunColor = Color.Lerp(from.sunColor, to.sunColor, t),
                    sunIntensity = Mathf.Lerp(from.sunIntensity, to.sunIntensity, t),
                    shadowStrength = Mathf.Lerp(from.shadowStrength, to.shadowStrength, t),
                    ambientSky = Color.Lerp(from.ambientSky, to.ambientSky, t),
                    ambientEquator = Color.Lerp(from.ambientEquator, to.ambientEquator, t),
                    ambientGround = Color.Lerp(from.ambientGround, to.ambientGround, t),
                    ambientIntensity = Mathf.Lerp(from.ambientIntensity, to.ambientIntensity, t),
                    fogColor = Color.Lerp(from.fogColor, to.fogColor, t),
                    fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t),
                    cameraBackground = Color.Lerp(from.cameraBackground, to.cameraBackground, t),
                    solarTime01 = Mathf.Lerp(from.solarTime01, to.solarTime01, t),
                    precipitationRate = Mathf.Lerp(from.precipitationRate, to.precipitationRate, t),
                    precipitationColor = Color.Lerp(from.precipitationColor, to.precipitationColor, t),
                    windStrength = Mathf.Lerp(from.windStrength, to.windStrength, t),
                    lightningFlashesPerMinute = Mathf.Lerp(from.lightningFlashesPerMinute, to.lightningFlashesPerMinute, t),
                    lightningIntensity = Mathf.Lerp(from.lightningIntensity, to.lightningIntensity, t),
                    ambienceLoop = t < 0.5f ? from.ambienceLoop : to.ambienceLoop,
                    ambienceVolume = Mathf.Lerp(from.ambienceVolume, to.ambienceVolume, t)
                };
            }
        }

        private static WorldEnvironmentController instance;

        [Header("Scene References")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Camera environmentCamera;
        [SerializeField] private WeatherEffectsController weatherEffects;

        [Header("World Definitions")]
        [SerializeField] private StoryDayDefinition defaultDay;
        [SerializeField] private List<StoryDayDefinition> storyDays = new List<StoryDayDefinition>();
        [SerializeField] private List<TimeOfDayProfile> timeOfDayProfiles = new List<TimeOfDayProfile>();
        [SerializeField] private List<WeatherProfile> weatherProfiles = new List<WeatherProfile>();

        [Header("Narrative Transitions")]
        [SerializeField, Min(0f)] private float defaultTransitionDuration = 3f;
        [SerializeField] private int deterministicWeatherSeed = 7319;

        private readonly Dictionary<TimeOfDayPhase, TimeOfDayProfile> timeProfilesByPhase = new Dictionary<TimeOfDayPhase, TimeOfDayProfile>();
        private readonly Dictionary<string, WeatherProfile> weatherProfilesById = new Dictionary<string, WeatherProfile>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StoryDayDefinition> storyDaysById = new Dictionary<string, StoryDayDefinition>(StringComparer.OrdinalIgnoreCase);

        private StoryDayDefinition currentDay;
        private int currentDayNumber = 1;
        private TimeOfDayPhase currentPhase;
        private WeatherProfile principalWeather;
        private WeatherProfile weatherOverride;
        private float weatherIntensity = 1f;
        private VisualState visualState;
        private VisualState transitionStart;
        private VisualState transitionTarget;
        private float transitionElapsed;
        private float transitionDuration;
        private bool visualStateInitialized;
        private bool isTransitioning;

        public static WorldEnvironmentController Instance => instance;
        public StoryDayDefinition CurrentDay => currentDay;
        public int CurrentDayNumber => currentDayNumber;
        public TimeOfDayPhase CurrentPhase => currentPhase;
        public TimeOfDayProfile CurrentTimeProfile => FindTimeProfile(currentPhase);
        public WeatherProfile PrincipalWeather => principalWeather;
        public WeatherProfile ActiveWeather => weatherOverride != null ? weatherOverride : principalWeather;
        public bool HasWeatherOverride => weatherOverride != null;
        public float WeatherIntensity => weatherIntensity;
        public float CurrentSolarTime01 => visualState.solarTime01;
        public bool IsTransitioning => isTransitioning;
        public WeatherEffectsController WeatherEffects => weatherEffects;
        public IReadOnlyList<StoryDayDefinition> StoryDays => storyDays;
        public event Action StateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError("Gameplay contains more than one WorldEnvironmentController.", this);
                enabled = false;
                return;
            }
            instance = this;
            ResolveSceneReferences();
            BuildLookups();
            InitializeDefaultState();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (!isTransitioning)
            {
                return;
            }

            transitionElapsed += Time.deltaTime;
            float progress = transitionDuration <= 0f ? 1f : Mathf.Clamp01(transitionElapsed / transitionDuration);
            visualState = VisualState.Lerp(transitionStart, transitionTarget, Smooth(progress));
            ApplyVisualState(visualState);
            if (progress >= 1f)
            {
                visualState = transitionTarget;
                isTransitioning = false;
                ApplyVisualState(visualState);
            }
        }

        public void Configure(
            Light configuredSunLight,
            Camera configuredCamera,
            WeatherEffectsController configuredEffects,
            StoryDayDefinition configuredDefaultDay,
            List<StoryDayDefinition> configuredDays,
            List<TimeOfDayProfile> configuredTimeProfiles,
            List<WeatherProfile> configuredWeatherProfiles,
            float configuredTransitionDuration = 3f,
            int configuredWeatherSeed = 7319)
        {
            sunLight = configuredSunLight;
            environmentCamera = configuredCamera;
            weatherEffects = configuredEffects;
            defaultDay = configuredDefaultDay;
            storyDays = configuredDays ?? new List<StoryDayDefinition>();
            timeOfDayProfiles = configuredTimeProfiles ?? new List<TimeOfDayProfile>();
            weatherProfiles = configuredWeatherProfiles ?? new List<WeatherProfile>();
            defaultTransitionDuration = Mathf.Max(0f, configuredTransitionDuration);
            deterministicWeatherSeed = configuredWeatherSeed;
        }

        public bool BeginDay(string dayId, float duration = -1f)
        {
            if (string.IsNullOrWhiteSpace(dayId) || !storyDaysById.TryGetValue(dayId, out StoryDayDefinition day))
            {
                return false;
            }
            return BeginDay(day, duration, true);
        }

        public bool BeginNextConfiguredDay(float duration = -1f)
        {
            if (storyDays.Count == 0)
            {
                return false;
            }
            int index = currentDay != null ? storyDays.IndexOf(currentDay) : -1;
            index = (index + 1) % storyDays.Count;
            return BeginDay(storyDays[index], duration, true);
        }

        public bool SetPhase(TimeOfDayPhase phase, float duration = -1f)
        {
            if (!timeProfilesByPhase.ContainsKey(phase))
            {
                return false;
            }
            currentPhase = phase;
            TransitionToCurrentState(duration);
            GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
            return true;
        }

        public bool TrySetPhase(string phaseName, float duration = -1f)
        {
            return Enum.TryParse(phaseName, true, out TimeOfDayPhase phase) && SetPhase(phase, duration);
        }

        public bool AdvancePhase(float duration = -1f)
        {
            TimeOfDayPhase next = currentPhase switch
            {
                TimeOfDayPhase.Dawn => TimeOfDayPhase.Morning,
                TimeOfDayPhase.Morning => TimeOfDayPhase.Afternoon,
                TimeOfDayPhase.Afternoon => TimeOfDayPhase.Sunset,
                TimeOfDayPhase.Sunset => TimeOfDayPhase.Night,
                _ => TimeOfDayPhase.Night
            };
            return next != currentPhase && SetPhase(next, duration);
        }

        public bool SetWeatherOverride(string weatherId, float duration = -1f)
        {
            WeatherProfile weather = FindWeatherProfile(weatherId);
            if (weather == null)
            {
                return false;
            }
            weatherOverride = weather;
            TransitionToCurrentState(duration);
            GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
            return true;
        }

        public void ClearWeatherOverride(float duration = -1f)
        {
            if (weatherOverride == null)
            {
                return;
            }
            weatherOverride = null;
            TransitionToCurrentState(duration);
            GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
        }

        public void SetWeatherIntensity(float intensity, float duration = -1f)
        {
            weatherIntensity = Mathf.Clamp01(intensity);
            TransitionToCurrentState(duration);
            GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
        }

        public WeatherProfile FindWeatherProfile(string weatherId)
        {
            if (string.IsNullOrWhiteSpace(weatherId))
            {
                return null;
            }
            weatherProfilesById.TryGetValue(weatherId, out WeatherProfile profile);
            return profile;
        }

        public TimeOfDayProfile FindTimeProfile(TimeOfDayPhase phase)
        {
            timeProfilesByPhase.TryGetValue(phase, out TimeOfDayProfile profile);
            return profile;
        }

        public WorldEnvironmentState CaptureState()
        {
            return new WorldEnvironmentState
            {
                dayId = currentDay != null ? currentDay.DayId : string.Empty,
                dayNumber = currentDayNumber,
                phase = currentPhase,
                solarTime01 = CurrentSolarTime01,
                principalWeatherId = principalWeather != null ? principalWeather.WeatherId : string.Empty,
                weatherIntensity = weatherIntensity,
                hasWeatherOverride = weatherOverride != null,
                weatherOverrideId = weatherOverride != null ? weatherOverride.WeatherId : string.Empty
            };
        }

        public bool RestoreState(WorldEnvironmentState state, bool immediate = true)
        {
            if (state == null)
            {
                return false;
            }

            StoryDayDefinition restoredDay = null;
            if (!string.IsNullOrEmpty(state.dayId))
            {
                storyDaysById.TryGetValue(state.dayId, out restoredDay);
            }
            currentDay = restoredDay != null ? restoredDay : defaultDay;
            currentDayNumber = Mathf.Max(1, state.dayNumber > 0 ? state.dayNumber : currentDay != null ? currentDay.DayNumber : 1);
            currentPhase = timeProfilesByPhase.ContainsKey(state.phase)
                ? state.phase
                : currentDay != null ? currentDay.StartingPhase : TimeOfDayPhase.Morning;
            principalWeather = FindWeatherProfile(state.principalWeatherId) ?? SelectWeatherForDay(currentDay);
            weatherIntensity = Mathf.Clamp01(state.weatherIntensity);
            weatherOverride = state.hasWeatherOverride ? FindWeatherProfile(state.weatherOverrideId) : null;
            TransitionToCurrentState(immediate ? 0f : defaultTransitionDuration);
            GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
            return true;
        }

        public string GetStateSummary()
        {
            string day = currentDay != null ? currentDay.DisplayName : "Day " + currentDayNumber;
            string phase = CurrentTimeProfile != null ? CurrentTimeProfile.DisplayName : currentPhase.ToString();
            string weather = ActiveWeather != null ? ActiveWeather.DisplayName : "None";
            return day + " | " + phase + " | " + weather + " | " + Mathf.RoundToInt(weatherIntensity * 100f) + "%";
        }

        private void InitializeDefaultState()
        {
            StoryDayDefinition day = defaultDay != null ? defaultDay : storyDays.Count > 0 ? storyDays[0] : null;
            if (day == null)
            {
                Debug.LogError("WorldEnvironmentController has no default StoryDayDefinition.", this);
                enabled = false;
                return;
            }
            BeginDay(day, 0f, false);
        }

        private bool BeginDay(StoryDayDefinition day, float duration, bool notify)
        {
            if (day == null)
            {
                Debug.LogError("Cannot begin a null story day.", this);
                return false;
            }
            if (!day.IsValid(out string error))
            {
                Debug.LogError("Cannot begin story day: " + error, day);
                return false;
            }
            currentDay = day;
            currentDayNumber = day.DayNumber;
            currentPhase = day.StartingPhase;
            principalWeather = SelectWeatherForDay(day);
            weatherOverride = null;
            weatherIntensity = 1f;
            TransitionToCurrentState(duration);
            if (notify)
            {
                GameSaveSession.PublishAfterRestore(() => StateChanged?.Invoke());
            }
            return true;
        }

        private WeatherProfile SelectWeatherForDay(StoryDayDefinition day)
        {
            if (day == null)
            {
                return weatherProfiles.Count > 0 ? weatherProfiles[0] : null;
            }
            if (day.WeatherSelection == DailyWeatherSelection.Fixed)
            {
                return day.FixedWeather;
            }

            float totalWeight = 0f;
            for (int i = 0; i < day.WeatherOptions.Count; i++)
            {
                WeightedWeatherOption option = day.WeatherOptions[i];
                if (option != null && option.weather != null)
                {
                    totalWeight += Mathf.Max(0f, option.weight);
                }
            }
            if (totalWeight <= 0f)
            {
                return weatherProfiles.Count > 0 ? weatherProfiles[0] : null;
            }

            float selection = StableValue01(day.DayId, deterministicWeatherSeed) * totalWeight;
            WeatherProfile lastValidWeather = null;
            for (int i = 0; i < day.WeatherOptions.Count; i++)
            {
                WeightedWeatherOption option = day.WeatherOptions[i];
                if (option == null || option.weather == null)
                {
                    continue;
                }
                lastValidWeather = option.weather;
                selection -= Mathf.Max(0f, option.weight);
                if (selection <= 0f)
                {
                    return option.weather;
                }
            }
            return lastValidWeather;
        }

        private void BuildLookups()
        {
            timeProfilesByPhase.Clear();
            weatherProfilesById.Clear();
            storyDaysById.Clear();

            for (int i = 0; i < timeOfDayProfiles.Count; i++)
            {
                TimeOfDayProfile profile = timeOfDayProfiles[i];
                if (profile != null)
                {
                    timeProfilesByPhase[profile.Phase] = profile;
                }
            }
            for (int i = 0; i < weatherProfiles.Count; i++)
            {
                WeatherProfile profile = weatherProfiles[i];
                if (profile != null && !string.IsNullOrWhiteSpace(profile.WeatherId))
                {
                    weatherProfilesById[profile.WeatherId] = profile;
                }
            }
            for (int i = 0; i < storyDays.Count; i++)
            {
                StoryDayDefinition day = storyDays[i];
                if (day != null && !string.IsNullOrWhiteSpace(day.DayId))
                {
                    storyDaysById[day.DayId] = day;
                }
            }
            if (defaultDay != null && !string.IsNullOrWhiteSpace(defaultDay.DayId))
            {
                storyDaysById[defaultDay.DayId] = defaultDay;
            }
        }

        private void ResolveSceneReferences()
        {
            if (sunLight == null)
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Directional)
                    {
                        sunLight = lights[i];
                        if (lights[i].name.IndexOf("Directional", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            break;
                        }
                    }
                }
            }
            if (environmentCamera == null)
            {
                environmentCamera = Camera.main;
            }
            if (weatherEffects == null)
            {
                weatherEffects = GetComponentInChildren<WeatherEffectsController>(true);
            }
        }

        private void TransitionToCurrentState(float requestedDuration)
        {
            if (GameSaveCommitCoordinator.IsCommitting)
            {
                GameSaveCommitCoordinator.Publish(() => TransitionToCurrentState(requestedDuration));
                return;
            }
            TimeOfDayProfile timeProfile = FindTimeProfile(currentPhase);
            if (timeProfile == null)
            {
                Debug.LogError("No TimeOfDayProfile is configured for " + currentPhase + ".", this);
                return;
            }
            VisualState target = BuildVisualState(timeProfile, ActiveWeather, weatherIntensity);
            float duration = requestedDuration < 0f ? defaultTransitionDuration : Mathf.Max(0f, requestedDuration);
            if (!visualStateInitialized || duration <= 0f)
            {
                visualState = target;
                transitionTarget = target;
                visualStateInitialized = true;
                isTransitioning = false;
                ApplyVisualState(visualState);
                return;
            }

            transitionStart = visualState;
            transitionTarget = target;
            transitionElapsed = 0f;
            transitionDuration = duration;
            isTransitioning = true;
        }

        private static VisualState BuildVisualState(TimeOfDayProfile time, WeatherProfile weather, float intensity)
        {
            intensity = Mathf.Clamp01(intensity);
            float sunMultiplier = weather != null ? Mathf.Lerp(1f, weather.SunIntensityMultiplier, intensity) : 1f;
            Color sunTint = weather != null ? Color.Lerp(Color.white, weather.SunColorTint, intensity) : Color.white;
            float ambientMultiplier = weather != null ? Mathf.Lerp(1f, weather.AmbientIntensityMultiplier, intensity) : 1f;
            Color ambientTint = weather != null ? Color.Lerp(Color.white, weather.AmbientColorTint, intensity) : Color.white;
            Color backgroundTint = weather != null ? Color.Lerp(Color.white, weather.CameraBackgroundTint, intensity) : Color.white;
            float baseFogDensity = time.FogEnabled ? time.FogDensity : 0f;
            float weatherFogDensity = weather != null && weather.AddsFog ? weather.FogDensity * intensity : 0f;
            float fogBlend = weather != null && weather.AddsFog ? intensity : 0f;

            return new VisualState
            {
                sunRotation = Quaternion.Euler(time.SunEulerAngles),
                sunColor = Multiply(time.SunColor, sunTint),
                sunIntensity = time.SunIntensity * sunMultiplier,
                shadowStrength = time.ShadowStrength,
                ambientSky = Multiply(time.AmbientSkyColor, ambientTint),
                ambientEquator = Multiply(time.AmbientEquatorColor, ambientTint),
                ambientGround = Multiply(time.AmbientGroundColor, ambientTint),
                ambientIntensity = time.AmbientIntensity * ambientMultiplier,
                fogColor = Color.Lerp(time.FogColor, weather != null ? weather.FogColor : time.FogColor, fogBlend),
                fogDensity = Mathf.Max(baseFogDensity, weatherFogDensity),
                cameraBackground = Multiply(time.CameraBackgroundColor, backgroundTint),
                solarTime01 = time.SolarTime01,
                precipitationRate = weather != null ? weather.PrecipitationRate * intensity : 0f,
                precipitationColor = weather != null ? weather.PrecipitationColor : Color.clear,
                windStrength = weather != null ? weather.WindStrength * intensity : 0f,
                lightningFlashesPerMinute = weather != null ? weather.LightningFlashesPerMinute * intensity : 0f,
                lightningIntensity = weather != null ? weather.LightningIntensity * intensity : 0f,
                ambienceLoop = weather != null ? weather.AmbienceLoop : null,
                ambienceVolume = weather != null ? weather.AmbienceVolume * intensity : 0f
            };
        }

        private void ApplyVisualState(VisualState state)
        {
            if (sunLight != null)
            {
                sunLight.transform.rotation = state.sunRotation;
                sunLight.color = state.sunColor;
                sunLight.intensity = state.sunIntensity;
                sunLight.shadowStrength = state.shadowStrength;
                RenderSettings.sun = sunLight;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = state.ambientSky;
            RenderSettings.ambientEquatorColor = state.ambientEquator;
            RenderSettings.ambientGroundColor = state.ambientGround;
            RenderSettings.ambientIntensity = state.ambientIntensity;
            RenderSettings.fog = state.fogDensity > 0.00001f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = state.fogColor;
            RenderSettings.fogDensity = state.fogDensity;

            if (environmentCamera == null)
            {
                environmentCamera = Camera.main;
            }
            if (environmentCamera != null)
            {
                environmentCamera.backgroundColor = state.cameraBackground;
            }

            weatherEffects?.Apply(
                state.precipitationRate,
                state.precipitationColor,
                state.windStrength,
                state.lightningFlashesPerMinute,
                state.lightningIntensity,
                state.ambienceLoop,
                state.ambienceVolume);
        }

        private static Color Multiply(Color first, Color second)
        {
            return new Color(first.r * second.r, first.g * second.g, first.b * second.b, first.a * second.a);
        }

        private static float StableValue01(string value, int seed)
        {
            unchecked
            {
                uint hash = 2166136261u;
                string input = seed + "|" + value;
                for (int i = 0; i < input.Length; i++)
                {
                    hash ^= input[i];
                    hash *= 16777619u;
                }
                return (hash & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
