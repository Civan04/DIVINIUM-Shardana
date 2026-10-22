using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using DiviniumShardana.Mapping;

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

        private void Start() => Refresh();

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
                string location = MapSystemController.Instance?.AreaDefinition?.DisplayName?.Resolve();
                if (string.IsNullOrWhiteSpace(location))
                    location = ExplorationLocalization.Get("world.location.unknown", "Unknown location", "Luogo sconosciuto");
                string phase = controller.CurrentTimeProfile != null
                    ? controller.CurrentTimeProfile.DisplayName
                    : controller.CurrentPhase.ToString();
                string weather = controller.ActiveWeather != null
                    ? controller.ActiveWeather.DisplayName
                    : "None";
                statusText.text = (location + "\n" + phase + "  |  " + weather).ToUpperInvariant();
            }
        }

        private void HandleLocaleChanged(Locale locale)
        {
            Refresh();
        }
    }
}
