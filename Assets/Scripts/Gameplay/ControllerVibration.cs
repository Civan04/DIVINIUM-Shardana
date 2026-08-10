using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiviniumShardana.Gameplay
{
    public static class ControllerVibration
    {
        private static ControllerVibrationDriver driver;
        private static Gamepad activeGamepad;
        private static float stopTime;

        public static bool IsActive => activeGamepad != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            Stop();
            driver = null;
            stopTime = 0f;
        }

        public static void Pulse(
            float lowFrequency,
            float highFrequency,
            float duration)
        {
            float intensity = GameSettingsStore.ControllerVibrationIntensity;
            Gamepad gamepad = Gamepad.current;
            if (intensity <= 0f || gamepad == null ||
                !PlayerInputReader.LastInputWasGamepadGlobally)
            {
                return;
            }

            EnsureDriver();
            if (activeGamepad != null && activeGamepad != gamepad)
            {
                activeGamepad.SetMotorSpeeds(0f, 0f);
            }

            activeGamepad = gamepad;
            activeGamepad.SetMotorSpeeds(
                Mathf.Clamp01(lowFrequency) * intensity,
                Mathf.Clamp01(highFrequency) * intensity);
            stopTime = Mathf.Max(
                stopTime,
                Time.unscaledTime + Mathf.Max(0.02f, duration));
        }

        public static void Stop()
        {
            if (activeGamepad != null)
            {
                activeGamepad.SetMotorSpeeds(0f, 0f);
                activeGamepad = null;
            }
            stopTime = 0f;
        }

        internal static void Tick()
        {
            if (activeGamepad != null &&
                (Time.unscaledTime >= stopTime ||
                 GameSettingsStore.ControllerVibrationIntensity <= 0f))
            {
                Stop();
            }
        }

        private static void EnsureDriver()
        {
            if (driver != null)
            {
                return;
            }

            var driverObject = new GameObject("Controller Vibration");
            driverObject.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(driverObject);
            driver = driverObject.AddComponent<ControllerVibrationDriver>();
        }
    }

    internal sealed class ControllerVibrationDriver : MonoBehaviour
    {
        private void Update()
        {
            ControllerVibration.Tick();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ControllerVibration.Stop();
            }
        }

        private void OnApplicationQuit()
        {
            ControllerVibration.Stop();
        }

        private void OnDestroy()
        {
            ControllerVibration.Stop();
        }
    }
}
