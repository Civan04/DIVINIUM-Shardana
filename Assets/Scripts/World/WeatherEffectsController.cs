using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WeatherEffectsController : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 12f, 0f);
        [SerializeField] private ParticleSystem precipitation;
        [SerializeField] private WindZone windZone;
        [SerializeField] private Light lightningLight;
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField, Min(0.01f)] private float lightningFlashDuration = 0.12f;

        private float precipitationRate;
        private float windStrength;
        private float lightningFlashesPerMinute;
        private float lightningIntensity;
        private float lightningTimer = float.PositiveInfinity;
        private float flashRemaining;

        public ParticleSystem Precipitation => precipitation;
        public float CurrentPrecipitationRate => precipitationRate;
        public float CurrentWindStrength => windStrength;
        public bool IsLightningVisible => lightningLight != null && lightningLight.intensity > 0.01f;

        private void Awake()
        {
            if (followTarget == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                followTarget = player != null ? player.transform : null;
            }
            if (lightningLight != null)
            {
                lightningLight.intensity = 0f;
            }
        }

        private void Update()
        {
            UpdateLightning(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (followTarget != null)
            {
                transform.position = followTarget.position + followOffset;
            }
        }

        public void Configure(
            Transform configuredFollowTarget,
            ParticleSystem configuredPrecipitation,
            WindZone configuredWindZone,
            Light configuredLightningLight,
            AudioSource configuredAmbienceSource)
        {
            followTarget = configuredFollowTarget;
            precipitation = configuredPrecipitation;
            windZone = configuredWindZone;
            lightningLight = configuredLightningLight;
            ambienceSource = configuredAmbienceSource;
        }

        public void Apply(
            float targetPrecipitationRate,
            Color precipitationColor,
            float targetWindStrength,
            float targetLightningFlashesPerMinute,
            float targetLightningIntensity,
            AudioClip ambienceClip,
            float ambienceVolume)
        {
            precipitationRate = Mathf.Max(0f, targetPrecipitationRate);
            windStrength = Mathf.Clamp01(targetWindStrength);
            lightningFlashesPerMinute = Mathf.Max(0f, targetLightningFlashesPerMinute);
            lightningIntensity = Mathf.Max(0f, targetLightningIntensity);

            if (precipitation != null)
            {
                ParticleSystem.EmissionModule emission = precipitation.emission;
                emission.rateOverTime = precipitationRate;
                ParticleSystem.MainModule main = precipitation.main;
                main.startColor = precipitationColor;
                if (precipitationRate > 0.5f)
                {
                    if (!precipitation.isPlaying)
                    {
                        precipitation.Play();
                    }
                }
                else if (precipitation.isPlaying)
                {
                    precipitation.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (windZone != null)
            {
                windZone.windMain = windStrength * 1.7f;
                windZone.windTurbulence = windStrength * 0.8f;
            }

            ApplyAmbience(ambienceClip, ambienceVolume);
            if (lightningFlashesPerMinute <= 0f)
            {
                lightningTimer = float.PositiveInfinity;
                flashRemaining = 0f;
                if (lightningLight != null)
                {
                    lightningLight.intensity = 0f;
                }
            }
            else if (float.IsPositiveInfinity(lightningTimer))
            {
                ScheduleLightning();
            }
        }

        public void TriggerLightningForTest()
        {
            if (lightningLight == null)
            {
                return;
            }
            flashRemaining = lightningFlashDuration;
            lightningLight.intensity = lightningIntensity;
        }

        private void ApplyAmbience(AudioClip clip, float volume)
        {
            if (ambienceSource == null)
            {
                return;
            }
            if (ambienceSource.clip != clip)
            {
                ambienceSource.Stop();
                ambienceSource.clip = clip;
                if (clip != null)
                {
                    ambienceSource.Play();
                }
            }
            ambienceSource.volume = Mathf.Clamp01(volume);
            if (clip == null && ambienceSource.isPlaying)
            {
                ambienceSource.Stop();
            }
        }

        private void UpdateLightning(float deltaTime)
        {
            if (deltaTime <= 0f || lightningLight == null)
            {
                return;
            }

            if (flashRemaining > 0f)
            {
                flashRemaining -= deltaTime;
                lightningLight.intensity = lightningIntensity * Mathf.Clamp01(flashRemaining / lightningFlashDuration);
                if (flashRemaining <= 0f)
                {
                    lightningLight.intensity = 0f;
                    ScheduleLightning();
                }
                return;
            }

            if (lightningFlashesPerMinute <= 0f)
            {
                return;
            }

            lightningTimer -= deltaTime;
            if (lightningTimer <= 0f)
            {
                TriggerLightningForTest();
            }
        }

        private void ScheduleLightning()
        {
            if (lightningFlashesPerMinute <= 0f)
            {
                lightningTimer = float.PositiveInfinity;
                return;
            }
            float averageInterval = 60f / lightningFlashesPerMinute;
            lightningTimer = Random.Range(averageInterval * 0.55f, averageInterval * 1.45f);
        }
    }
}
