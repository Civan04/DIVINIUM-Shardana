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
        [SerializeField] private bool developmentBuildOnly = true;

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

        public void Configure(WorldEnvironmentController configuredController, Text configuredStatusText)
        {
            controller = configuredController;
            statusText = configuredStatusText;
        }

        public void Refresh()
        {
            if (statusText != null && controller != null)
            {
                statusText.text = controller.GetStateSummary().ToUpperInvariant();
            }
        }

        private void HandleLocaleChanged(Locale locale)
        {
            Refresh();
        }
    }
}
