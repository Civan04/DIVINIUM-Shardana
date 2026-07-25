using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WorldEnvironmentDebugView : MonoBehaviour
    {
        [SerializeField] private WorldEnvironmentController controller;
        [SerializeField] private Text statusText;
        [SerializeField] private bool developmentBuildOnly;

        public Text StatusText => statusText;

        private void Awake()
        {
            if (developmentBuildOnly && !Application.isEditor && !Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }
            if (controller == null)
            {
                controller = GetComponentInParent<WorldEnvironmentController>();
            }
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.StateChanged += Refresh;
            }
            LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
            Refresh();
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.StateChanged -= Refresh;
            }
            LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        }

        public void Configure(WorldEnvironmentController configuredController, Text configuredStatusText, bool configuredDevelopmentBuildOnly = false)
        {
            controller = configuredController;
            statusText = configuredStatusText;
            developmentBuildOnly = configuredDevelopmentBuildOnly;
        }

        public void Refresh()
        {
            if (statusText != null && controller != null)
            {
                string day = controller.CurrentDay != null
                    ? controller.CurrentDay.DisplayName
                    : "Day " + controller.CurrentDayNumber;
                string phase = controller.CurrentTimeProfile != null
                    ? controller.CurrentTimeProfile.DisplayName
                    : controller.CurrentPhase.ToString();
                string weather = controller.ActiveWeather != null
                    ? controller.ActiveWeather.DisplayName
                    : "None";
                statusText.text = (day + "  |  " + phase + "\n" +
                    weather + "  |  " + Mathf.RoundToInt(controller.WeatherIntensity * 100f) + "%").ToUpperInvariant();
            }
        }

        private void HandleLocaleChanged(Locale locale)
        {
            Refresh();
        }
    }
}
