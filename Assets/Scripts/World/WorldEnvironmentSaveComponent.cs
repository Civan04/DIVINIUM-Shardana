using System;
using System.Collections.Generic;
using System.Globalization;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    [RequireComponent(typeof(WorldEnvironmentController))]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Presentation, 0)]
    public sealed class WorldEnvironmentSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        private const string Prefix = "world.environment.";
        private const string DayIdKey = Prefix + "day_id";
        private const string DayNumberKey = Prefix + "day_number";
        private const string PhaseKey = Prefix + "phase";
        private const string SolarTimeKey = Prefix + "solar_time";
        private const string PrincipalWeatherKey = Prefix + "principal_weather";
        private const string WeatherIntensityKey = Prefix + "weather_intensity";
        private const string HasOverrideKey = Prefix + "has_override";
        private const string OverrideWeatherKey = Prefix + "override_weather";

        [SerializeField] private WorldEnvironmentController controller;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<WorldEnvironmentController>();
            }
        }

        public void Configure(WorldEnvironmentController configuredController)
        {
            controller = configuredController;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (controller == null || saveData == null)
            {
                return;
            }
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(entry => entry != null && entry.key != null && entry.key.StartsWith(Prefix, StringComparison.Ordinal));
            WorldEnvironmentState state = controller.CaptureState();
            Add(saveData.customData, DayIdKey, state.dayId);
            Add(saveData.customData, DayNumberKey, state.dayNumber.ToString(CultureInfo.InvariantCulture));
            Add(saveData.customData, PhaseKey, state.phase.ToString());
            Add(saveData.customData, SolarTimeKey, state.solarTime01.ToString("R", CultureInfo.InvariantCulture));
            Add(saveData.customData, PrincipalWeatherKey, state.principalWeatherId);
            Add(saveData.customData, WeatherIntensityKey, state.weatherIntensity.ToString("R", CultureInfo.InvariantCulture));
            Add(saveData.customData, HasOverrideKey, state.hasWeatherOverride ? "1" : "0");
            Add(saveData.customData, OverrideWeatherKey, state.weatherOverrideId);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (controller == null || saveData?.customData == null)
            {
                return;
            }
            string dayId = Find(saveData.customData, DayIdKey);
            if (string.IsNullOrEmpty(dayId))
            {
                return;
            }

            WorldEnvironmentState current = controller.CaptureState();
            var restored = new WorldEnvironmentState
            {
                dayId = dayId,
                dayNumber = ParseInt(Find(saveData.customData, DayNumberKey), current.dayNumber),
                phase = ParseEnum(Find(saveData.customData, PhaseKey), current.phase),
                solarTime01 = ParseFloat(Find(saveData.customData, SolarTimeKey), current.solarTime01),
                principalWeatherId = Find(saveData.customData, PrincipalWeatherKey),
                weatherIntensity = ParseFloat(Find(saveData.customData, WeatherIntensityKey), 1f),
                hasWeatherOverride = Find(saveData.customData, HasOverrideKey) == "1",
                weatherOverrideId = Find(saveData.customData, OverrideWeatherKey)
            };
            controller.RestoreState(restored, true);
        }

        private static void Add(List<SaveKeyValue> data, string key, string value)
        {
            data.Add(new SaveKeyValue { key = key, value = value ?? string.Empty });
        }

        private static string Find(List<SaveKeyValue> data, string key)
        {
            SaveKeyValue entry = data.Find(item => item != null && item.key == key);
            return entry != null ? entry.value : string.Empty;
        }

        private static int ParseInt(string value, int fallback)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : fallback;
        }

        private static float ParseFloat(string value, float fallback)
        {
            return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) ? parsed : fallback;
        }

        private static T ParseEnum<T>(string value, T fallback) where T : struct
        {
            return Enum.TryParse(value, true, out T parsed) ? parsed : fallback;
        }
    }
}
