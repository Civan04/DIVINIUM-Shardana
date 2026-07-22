using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum DailyWeatherSelection
    {
        Fixed,
        DeterministicWeighted
    }

    [Serializable]
    public sealed class WeightedWeatherOption
    {
        public WeatherProfile weather;
        [Min(0f)] public float weight = 1f;
    }

    [CreateAssetMenu(menuName = "DIVINIUM/World/Story Day Definition", fileName = "StoryDay")]
    public sealed class StoryDayDefinition : ScriptableObject
    {
        [SerializeField] private string dayId;
        [SerializeField, Min(1)] private int dayNumber = 1;
        [SerializeField] private LocalizedWorldText displayName = new LocalizedWorldText();
        [SerializeField] private TimeOfDayPhase startingPhase = TimeOfDayPhase.Morning;
        [SerializeField] private DailyWeatherSelection weatherSelection;
        [SerializeField] private WeatherProfile fixedWeather;
        [SerializeField] private List<WeightedWeatherOption> weatherOptions = new List<WeightedWeatherOption>();

        public string DayId => dayId;
        public int DayNumber => dayNumber;
        public string DisplayName => displayName.Resolve();
        public TimeOfDayPhase StartingPhase => startingPhase;
        public DailyWeatherSelection WeatherSelection => weatherSelection;
        public WeatherProfile FixedWeather => fixedWeather;
        public IReadOnlyList<WeightedWeatherOption> WeatherOptions => weatherOptions;

        public void Configure(
            string id,
            int number,
            LocalizedWorldText configuredName,
            TimeOfDayPhase configuredStartingPhase,
            DailyWeatherSelection selection,
            WeatherProfile configuredFixedWeather,
            List<WeightedWeatherOption> configuredOptions = null)
        {
            dayId = id;
            dayNumber = Mathf.Max(1, number);
            displayName = configuredName ?? new LocalizedWorldText();
            startingPhase = configuredStartingPhase;
            weatherSelection = selection;
            fixedWeather = configuredFixedWeather;
            weatherOptions = configuredOptions ?? new List<WeightedWeatherOption>();
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(dayId))
            {
                error = "Story day ID is empty.";
                return false;
            }
            if (weatherSelection == DailyWeatherSelection.Fixed && fixedWeather == null)
            {
                error = "Fixed story day has no weather profile.";
                return false;
            }
            if (weatherSelection == DailyWeatherSelection.DeterministicWeighted)
            {
                float totalWeight = 0f;
                for (int i = 0; i < weatherOptions.Count; i++)
                {
                    WeightedWeatherOption option = weatherOptions[i];
                    if (option != null && option.weather != null)
                    {
                        totalWeight += Mathf.Max(0f, option.weight);
                    }
                }
                if (totalWeight <= 0f)
                {
                    error = "Deterministic story day has no weighted weather options.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}
