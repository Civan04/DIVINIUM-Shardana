using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [Serializable]
    public sealed class AudioOutputDeviceInfo
    {
        public string id;
        public string displayName;
        public bool isSystemDefault;
        public bool canApply;
    }

    public interface IAudioOutputDeviceProvider
    {
        string ProviderName { get; }
        bool SupportsDeviceSwitching { get; }
        List<AudioOutputDeviceInfo> GetOutputDevices();
        bool ApplyOutputDevice(AudioOutputDeviceInfo device, out string error);
    }

    public static class AudioOutputDeviceProviderFactory
    {
        public static IAudioOutputDeviceProvider Create()
        {
#if UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            return new LinuxPulseAudioOutputDeviceProvider();
#else
            return new UnityDefaultAudioOutputDeviceProvider();
#endif
        }
    }

    public sealed class UnityDefaultAudioOutputDeviceProvider : IAudioOutputDeviceProvider
    {
        public string ProviderName => "Unity Default Audio";
        public bool SupportsDeviceSwitching => false;

        public List<AudioOutputDeviceInfo> GetOutputDevices()
        {
            return new List<AudioOutputDeviceInfo>
            {
                new AudioOutputDeviceInfo
                {
                    id = string.Empty,
                    displayName = "System Default",
                    isSystemDefault = true,
                    canApply = true
                }
            };
        }

        public bool ApplyOutputDevice(AudioOutputDeviceInfo device, out string error)
        {
            error = string.Empty;
            return device == null || device.isSystemDefault || string.IsNullOrEmpty(device.id);
        }
    }

#if UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
    public sealed class LinuxPulseAudioOutputDeviceProvider : IAudioOutputDeviceProvider
    {
        public string ProviderName => "PulseAudio / PipeWire Pulse";
        public bool SupportsDeviceSwitching => true;

        public List<AudioOutputDeviceInfo> GetOutputDevices()
        {
            var devices = new List<AudioOutputDeviceInfo>
            {
                new AudioOutputDeviceInfo
                {
                    id = string.Empty,
                    displayName = "System Default",
                    isSystemDefault = true,
                    canApply = true
                }
            };

            if (!RunPactl("get-default-sink", out string defaultSink, out _))
            {
                return devices;
            }

            if (!RunPactl("list short sinks", out string sinks, out _))
            {
                return devices;
            }

            string[] lines = sinks.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] columns = lines[i].Split('\t');
                if (columns.Length < 2)
                {
                    continue;
                }

                string sinkName = columns[1].Trim();
                if (string.IsNullOrEmpty(sinkName))
                {
                    continue;
                }

                devices.Add(new AudioOutputDeviceInfo
                {
                    id = sinkName,
                    displayName = sinkName == defaultSink.Trim() ? sinkName + " (Default)" : sinkName,
                    isSystemDefault = false,
                    canApply = true
                });
            }

            return devices;
        }

        public bool ApplyOutputDevice(AudioOutputDeviceInfo device, out string error)
        {
            error = string.Empty;
            if (device == null || device.isSystemDefault || string.IsNullOrEmpty(device.id))
            {
                return true;
            }

            string quotedSink = Quote(device.id);
            if (!RunPactl("set-default-sink " + quotedSink, out _, out error))
            {
                return false;
            }

            MoveCurrentProcessSinkInputs(device.id);
            return true;
        }

        private static void MoveCurrentProcessSinkInputs(string sinkName)
        {
            if (!RunPactl("list sink-inputs", out string sinkInputs, out _))
            {
                return;
            }

            int processId = Process.GetCurrentProcess().Id;
            int sinkInputId = -1;
            bool belongsToThisProcess = false;
            string[] lines = sinkInputs.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("Sink Input #", StringComparison.Ordinal))
                {
                    MoveIfMatched(sinkInputId, belongsToThisProcess, sinkName);
                    sinkInputId = ParseTrailingInt(line, "Sink Input #");
                    belongsToThisProcess = false;
                    continue;
                }

                if (line.Contains("application.process.id", StringComparison.Ordinal) &&
                    line.Contains("\"" + processId.ToString(CultureInfo.InvariantCulture) + "\"", StringComparison.Ordinal))
                {
                    belongsToThisProcess = true;
                }
            }

            MoveIfMatched(sinkInputId, belongsToThisProcess, sinkName);
        }

        private static void MoveIfMatched(int sinkInputId, bool belongsToThisProcess, string sinkName)
        {
            if (sinkInputId < 0 || !belongsToThisProcess)
            {
                return;
            }

            RunPactl("move-sink-input " + sinkInputId.ToString(CultureInfo.InvariantCulture) + " " + Quote(sinkName), out _, out _);
        }

        private static int ParseTrailingInt(string text, string prefix)
        {
            string value = text.Substring(prefix.Length).Trim();
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : -1;
        }

        private static bool RunPactl(string arguments, out string output, out string error)
        {
            output = string.Empty;
            error = string.Empty;

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "pactl",
                    Arguments = arguments,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    UseShellExecute = false
                };

                using (Process process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        error = "Could not start pactl.";
                        return false;
                    }

                    output = process.StandardOutput.ReadToEnd();
                    error = process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(2000))
                    {
                        process.Kill();
                        error = "pactl timed out.";
                        return false;
                    }

                    return process.ExitCode == 0;
                }
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }
#endif
}
