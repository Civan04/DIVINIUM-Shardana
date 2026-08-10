using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Settings
{
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    public sealed class AccessibilityRuntimeController : MonoBehaviour
    {
        private static AccessibilityRuntimeController instance;

        private Volume calibrationVolume;
        private VolumeProfile calibrationProfile;
        private ColorAdjustments colorAdjustments;
        private GameSettingsData settings;
        private bool applicationFocused = true;
        private bool applicationPaused;
        private bool mutedForFocus;
        private bool listenerWasPaused;
        private float listenerVolumeBeforeFocus = 1f;

        public static float CurrentExposure => instance != null &&
            instance.colorAdjustments != null
                ? instance.colorAdjustments.postExposure.value
                : GameSettingsStore.BrightnessExposure;
        public static bool IsAudioMutedForFocus =>
            instance != null && instance.mutedForFocus;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance().ApplySettings(GameSettingsStore.Load());
        }

        public static void Apply(GameSettingsData newSettings)
        {
            if (!Application.isPlaying || newSettings == null)
            {
                return;
            }

            EnsureInstance().ApplySettings(newSettings);
        }

        private static AccessibilityRuntimeController EnsureInstance()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<
                AccessibilityRuntimeController>(
                    FindObjectsInactive.Include);
            if (instance != null)
            {
                return instance;
            }

            var runtimeObject = new GameObject(
                "Accessibility Runtime");
            instance = runtimeObject.AddComponent<
                AccessibilityRuntimeController>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            applicationFocused = Application.isFocused;
            CreateCalibrationVolume();
            GameSettingsStore.SettingsSaved += HandleSettingsSaved;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            GameSettingsStore.SettingsSaved -= HandleSettingsSaved;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            RestoreAudioFocusState();
            if (calibrationProfile != null)
            {
                Destroy(calibrationProfile);
            }
            if (instance == this)
            {
                instance = null;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            applicationFocused = hasFocus;
            ApplyAudioFocusState();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            applicationPaused = pauseStatus;
            ApplyAudioFocusState();
        }

        private void HandleSettingsSaved(GameSettingsData newSettings)
        {
            ApplySettings(newSettings);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsurePostProcessingCameras();
        }

        private void ApplySettings(GameSettingsData newSettings)
        {
            settings = newSettings.Clone();
            if (colorAdjustments != null)
            {
                colorAdjustments.postExposure.Override(
                    GameSettingsStore.GetBrightnessExposure(
                        settings.brightnessIndex));
            }
            EnsurePostProcessingCameras();
            ApplyAudioFocusState();
        }

        private void CreateCalibrationVolume()
        {
            calibrationProfile = ScriptableObject.CreateInstance<
                VolumeProfile>();
            calibrationProfile.name = "Runtime Display Calibration";
            colorAdjustments = calibrationProfile.Add<
                ColorAdjustments>(true);
            colorAdjustments.postExposure.Override(0f);

            calibrationVolume = gameObject.AddComponent<Volume>();
            calibrationVolume.isGlobal = true;
            calibrationVolume.priority = 10000f;
            calibrationVolume.weight = 1f;
            calibrationVolume.sharedProfile = calibrationProfile;
        }

        private static void EnsurePostProcessingCameras()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;
            }

            Camera[] cameras = FindObjectsByType<Camera>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null || camera.targetTexture != null ||
                    camera.cameraType != CameraType.Game)
                {
                    continue;
                }

                if (!camera.TryGetComponent(
                        out UniversalAdditionalCameraData cameraData))
                {
                    cameraData = camera.gameObject.AddComponent<
                        UniversalAdditionalCameraData>();
                }
                cameraData.renderPostProcessing = true;
            }
        }

        private void ApplyAudioFocusState()
        {
            bool shouldMute = settings != null &&
                settings.muteAudioWhenUnfocused &&
                (!applicationFocused || applicationPaused);
            if (shouldMute == mutedForFocus)
            {
                if (shouldMute)
                {
                    AudioListener.pause = true;
                    AudioListener.volume = 0f;
                }
                return;
            }

            if (shouldMute)
            {
                listenerWasPaused = AudioListener.pause;
                listenerVolumeBeforeFocus = AudioListener.volume;
                AudioListener.pause = true;
                AudioListener.volume = 0f;
                mutedForFocus = true;
                return;
            }

            RestoreAudioFocusState();
        }

        private void RestoreAudioFocusState()
        {
            if (!mutedForFocus)
            {
                return;
            }

            AudioListener.pause = listenerWasPaused;
            AudioListener.volume = listenerVolumeBeforeFocus;
            listenerWasPaused = false;
            listenerVolumeBeforeFocus = 1f;
            mutedForFocus = false;
        }
    }
}
