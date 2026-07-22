using System;

namespace DiviniumShardana.World
{
    [Serializable]
    public sealed class WorldEnvironmentState
    {
        public string dayId;
        public int dayNumber = 1;
        public TimeOfDayPhase phase = TimeOfDayPhase.Morning;
        public float solarTime01;
        public string principalWeatherId;
        public float weatherIntensity = 1f;
        public bool hasWeatherOverride;
        public string weatherOverrideId;
    }
}
