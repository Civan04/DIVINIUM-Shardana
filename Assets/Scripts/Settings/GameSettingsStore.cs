using System;
using UnityEngine;

namespace DiviniumShardana.Settings
{
    public enum GameSettingsInputDevice
    {
        Keyboard,
        Controller
    }

    public static class GameSettingsKeys
    {
        public const string Prefix = "divinium.settings.";
        public const string SchemaVersion = Prefix + "schema_version";

        public const string MasterVolume = Prefix + "audio.master";
        public const string MusicVolume = Prefix + "audio.music";
        public const string SfxVolume = Prefix + "audio.sfx";
        public const string UiVolume = Prefix + "audio.ui";
        public const string AudioOutputIndex = Prefix + "audio.output";
        public const string AudioOutputDeviceId =
            Prefix + "audio.output_device_id";

        public const string AutoAdvanceDialogues =
            Prefix + "game.auto_advance";
        public const string AutoAdvanceNarrativeSequences =
            Prefix + "game.auto_advance_narrative";
        public const string DialogueTextSpeed =
            Prefix + "game.dialogue_text_speed";
        public const string AutoAdvanceDelay =
            Prefix + "game.auto_advance_delay";
        public const string FastForwardMode =
            Prefix + "game.fast_forward_mode";
        public const string RememberPreviousCombatCommands =
            Prefix + "game.remember_combat_commands";
        public const string CombatPresentationSpeed =
            Prefix + "game.combat_presentation_speed";

        public const string GraphicsQuality = Prefix + "graphics.quality";
        public const string RenderScale = Prefix + "graphics.render_scale";
        public const string ShadowQuality =
            Prefix + "graphics.shadow_quality";
        public const string Shadows = Prefix + "graphics.shadows";
        public const string AnisotropicFiltering =
            Prefix + "graphics.anisotropic";
        public const string AntiAliasing =
            Prefix + "graphics.antialiasing";

        public const string Resolution = Prefix + "display.resolution";
        public const string Monitor = Prefix + "display.monitor";
        public const string ScreenMode = Prefix + "display.mode";
        public const string Vsync = Prefix + "display.vsync";
        public const string FpsCap = Prefix + "display.fps";

        public const string ControllerMove =
            Prefix + "bindings.controller.move";

        public const string TextScale =
            Prefix + "accessibility.text_scale";
        public const string HighContrast =
            Prefix + "accessibility.high_contrast";
        public const string ReduceMotion =
            Prefix + "accessibility.reduce_motion";
        public const string Subtitles =
            Prefix + "accessibility.subtitles";

        public static string Binding(
            GameSettingsInputDevice device,
            string bindingId)
        {
            string deviceName = device == GameSettingsInputDevice.Keyboard
                ? "keyboard."
                : "controller.";
            return Prefix + "bindings." + deviceName + bindingId;
        }
    }

    public static class GameSettingsStore
    {
        public const int CurrentSchemaVersion = 3;

        private static readonly float[] DialogueTextSpeedMultipliers =
        {
            0.7f,
            1f,
            1.6f
        };

        private static readonly float[] AutoAdvanceDelayMultipliers =
        {
            0.65f,
            1f,
            1.5f
        };

        private static readonly float[] CombatPresentationSpeedMultipliers =
        {
            0.75f,
            1f,
            1.5f
        };

        public static event Action<GameSettingsData> SettingsSaved;

        public static int StoredSchemaVersion =>
            PlayerPrefs.GetInt(GameSettingsKeys.SchemaVersion, 0);

        public static bool AutoAdvanceDialogues => ReadBool(
            GameSettingsKeys.AutoAdvanceDialogues,
            false);

        public static bool AutoAdvanceNarrativeSequences => ReadBool(
            GameSettingsKeys.AutoAdvanceNarrativeSequences,
            false);

        public static float DialogueTextSpeedMultiplier =>
            GetOptionMultiplier(
                DialogueTextSpeedMultipliers,
                PlayerPrefs.GetInt(
                    GameSettingsKeys.DialogueTextSpeed,
                    1));

        public static float AutoAdvanceDelayMultiplier =>
            GetOptionMultiplier(
                AutoAdvanceDelayMultipliers,
                PlayerPrefs.GetInt(
                    GameSettingsKeys.AutoAdvanceDelay,
                    1));

        public static bool FastForwardReadLinesOnly =>
            PlayerPrefs.GetInt(
                GameSettingsKeys.FastForwardMode,
                0) == 1;

        public static bool RememberPreviousCombatCommands => ReadBool(
            GameSettingsKeys.RememberPreviousCombatCommands,
            false);

        public static float CombatPresentationSpeedMultiplier =>
            GetOptionMultiplier(
                CombatPresentationSpeedMultipliers,
                PlayerPrefs.GetInt(
                    GameSettingsKeys.CombatPresentationSpeed,
                    1));

        public static bool ReduceMotion => ReadBool(
            GameSettingsKeys.ReduceMotion,
            false);

        public static bool HighContrast => ReadBool(
            GameSettingsKeys.HighContrast,
            false);

        public static bool SubtitlesEnabled => ReadBool(
            GameSettingsKeys.Subtitles,
            true);

        public static GameSettingsData Load(GameSettingsData defaults = null)
        {
            GameSettingsData settings = (defaults ?? new GameSettingsData())
                .Clone();

            settings.masterVolume = PlayerPrefs.GetFloat(
                GameSettingsKeys.MasterVolume,
                settings.masterVolume);
            settings.musicVolume = PlayerPrefs.GetFloat(
                GameSettingsKeys.MusicVolume,
                settings.musicVolume);
            settings.sfxVolume = PlayerPrefs.GetFloat(
                GameSettingsKeys.SfxVolume,
                settings.sfxVolume);
            settings.uiVolume = PlayerPrefs.GetFloat(
                GameSettingsKeys.UiVolume,
                settings.uiVolume);
            settings.audioOutputIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.AudioOutputIndex,
                settings.audioOutputIndex);
            settings.audioOutputDeviceId = PlayerPrefs.GetString(
                GameSettingsKeys.AudioOutputDeviceId,
                settings.audioOutputDeviceId ?? string.Empty);
            settings.autoAdvanceDialogues = ReadBool(
                GameSettingsKeys.AutoAdvanceDialogues,
                settings.autoAdvanceDialogues);
            settings.autoAdvanceNarrativeSequences = ReadBool(
                GameSettingsKeys.AutoAdvanceNarrativeSequences,
                settings.autoAdvanceNarrativeSequences);
            settings.dialogueTextSpeedIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.DialogueTextSpeed,
                settings.dialogueTextSpeedIndex);
            settings.autoAdvanceDelayIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.AutoAdvanceDelay,
                settings.autoAdvanceDelayIndex);
            settings.fastForwardModeIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.FastForwardMode,
                settings.fastForwardModeIndex);
            settings.rememberPreviousCombatCommands = ReadBool(
                GameSettingsKeys.RememberPreviousCombatCommands,
                settings.rememberPreviousCombatCommands);
            settings.combatPresentationSpeedIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.CombatPresentationSpeed,
                settings.combatPresentationSpeedIndex);

            settings.qualityIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.GraphicsQuality,
                settings.qualityIndex);
            settings.renderScale = PlayerPrefs.GetFloat(
                GameSettingsKeys.RenderScale,
                settings.renderScale);
            settings.shadowQualityIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.ShadowQuality,
                settings.shadowQualityIndex);
            settings.shadowsEnabled = ReadBool(
                GameSettingsKeys.Shadows,
                settings.shadowsEnabled);
            settings.anisotropicFiltering = ReadBool(
                GameSettingsKeys.AnisotropicFiltering,
                settings.anisotropicFiltering);
            settings.antiAliasing = ReadBool(
                GameSettingsKeys.AntiAliasing,
                settings.antiAliasing);

            settings.resolutionIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.Resolution,
                settings.resolutionIndex);
            settings.displayIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.Monitor,
                settings.displayIndex);
            settings.screenModeIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.ScreenMode,
                settings.screenModeIndex);
            settings.vsync = ReadBool(
                GameSettingsKeys.Vsync,
                settings.vsync);
            settings.fpsCapIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.FpsCap,
                settings.fpsCapIndex);
            settings.controllerMoveIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.ControllerMove,
                settings.controllerMoveIndex);

            settings.textScaleIndex = PlayerPrefs.GetInt(
                GameSettingsKeys.TextScale,
                settings.textScaleIndex);
            settings.highContrast = ReadBool(
                GameSettingsKeys.HighContrast,
                settings.highContrast);
            settings.reduceMotion = ReadBool(
                GameSettingsKeys.ReduceMotion,
                settings.reduceMotion);
            settings.subtitles = ReadBool(
                GameSettingsKeys.Subtitles,
                settings.subtitles);

            Sanitize(settings);
            return settings;
        }

        public static void Save(GameSettingsData settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            GameSettingsData snapshot = settings.Clone();
            Sanitize(snapshot);

            PlayerPrefs.SetInt(
                GameSettingsKeys.SchemaVersion,
                CurrentSchemaVersion);
            PlayerPrefs.SetFloat(
                GameSettingsKeys.MasterVolume,
                snapshot.masterVolume);
            PlayerPrefs.SetFloat(
                GameSettingsKeys.MusicVolume,
                snapshot.musicVolume);
            PlayerPrefs.SetFloat(
                GameSettingsKeys.SfxVolume,
                snapshot.sfxVolume);
            PlayerPrefs.SetFloat(
                GameSettingsKeys.UiVolume,
                snapshot.uiVolume);
            PlayerPrefs.SetInt(
                GameSettingsKeys.AudioOutputIndex,
                snapshot.audioOutputIndex);
            PlayerPrefs.SetString(
                GameSettingsKeys.AudioOutputDeviceId,
                snapshot.audioOutputDeviceId ?? string.Empty);
            WriteBool(
                GameSettingsKeys.AutoAdvanceDialogues,
                snapshot.autoAdvanceDialogues);
            WriteBool(
                GameSettingsKeys.AutoAdvanceNarrativeSequences,
                snapshot.autoAdvanceNarrativeSequences);
            PlayerPrefs.SetInt(
                GameSettingsKeys.DialogueTextSpeed,
                snapshot.dialogueTextSpeedIndex);
            PlayerPrefs.SetInt(
                GameSettingsKeys.AutoAdvanceDelay,
                snapshot.autoAdvanceDelayIndex);
            PlayerPrefs.SetInt(
                GameSettingsKeys.FastForwardMode,
                snapshot.fastForwardModeIndex);
            WriteBool(
                GameSettingsKeys.RememberPreviousCombatCommands,
                snapshot.rememberPreviousCombatCommands);
            PlayerPrefs.SetInt(
                GameSettingsKeys.CombatPresentationSpeed,
                snapshot.combatPresentationSpeedIndex);

            PlayerPrefs.SetInt(
                GameSettingsKeys.GraphicsQuality,
                snapshot.qualityIndex);
            PlayerPrefs.SetFloat(
                GameSettingsKeys.RenderScale,
                snapshot.renderScale);
            PlayerPrefs.SetInt(
                GameSettingsKeys.ShadowQuality,
                snapshot.shadowQualityIndex);
            WriteBool(GameSettingsKeys.Shadows, snapshot.shadowsEnabled);
            WriteBool(
                GameSettingsKeys.AnisotropicFiltering,
                snapshot.anisotropicFiltering);
            WriteBool(
                GameSettingsKeys.AntiAliasing,
                snapshot.antiAliasing);

            PlayerPrefs.SetInt(
                GameSettingsKeys.Resolution,
                snapshot.resolutionIndex);
            PlayerPrefs.SetInt(
                GameSettingsKeys.Monitor,
                snapshot.displayIndex);
            PlayerPrefs.SetInt(
                GameSettingsKeys.ScreenMode,
                snapshot.screenModeIndex);
            WriteBool(GameSettingsKeys.Vsync, snapshot.vsync);
            PlayerPrefs.SetInt(
                GameSettingsKeys.FpsCap,
                snapshot.fpsCapIndex);
            PlayerPrefs.SetInt(
                GameSettingsKeys.ControllerMove,
                snapshot.controllerMoveIndex);

            PlayerPrefs.SetInt(
                GameSettingsKeys.TextScale,
                snapshot.textScaleIndex);
            WriteBool(
                GameSettingsKeys.HighContrast,
                snapshot.highContrast);
            WriteBool(
                GameSettingsKeys.ReduceMotion,
                snapshot.reduceMotion);
            WriteBool(GameSettingsKeys.Subtitles, snapshot.subtitles);

            PlayerPrefs.Save();
            SettingsSaved?.Invoke(snapshot.Clone());
        }

        public static string LoadBinding(
            GameSettingsInputDevice device,
            string bindingId,
            string defaultPath)
        {
            return PlayerPrefs.GetString(
                GameSettingsKeys.Binding(device, bindingId),
                defaultPath);
        }

        public static void SaveBinding(
            GameSettingsInputDevice device,
            string bindingId,
            string path)
        {
            PlayerPrefs.SetString(
                GameSettingsKeys.Binding(device, bindingId),
                path ?? string.Empty);
        }

        private static void Sanitize(GameSettingsData settings)
        {
            settings.masterVolume = Mathf.Clamp01(settings.masterVolume);
            settings.musicVolume = Mathf.Clamp01(settings.musicVolume);
            settings.sfxVolume = Mathf.Clamp01(settings.sfxVolume);
            settings.uiVolume = Mathf.Clamp01(settings.uiVolume);
            settings.audioOutputIndex = Mathf.Max(0, settings.audioOutputIndex);
            settings.audioOutputDeviceId ??= string.Empty;
            settings.dialogueTextSpeedIndex = Mathf.Clamp(
                settings.dialogueTextSpeedIndex,
                0,
                DialogueTextSpeedMultipliers.Length - 1);
            settings.autoAdvanceDelayIndex = Mathf.Clamp(
                settings.autoAdvanceDelayIndex,
                0,
                AutoAdvanceDelayMultipliers.Length - 1);
            settings.fastForwardModeIndex = Mathf.Clamp(
                settings.fastForwardModeIndex,
                0,
                1);
            settings.combatPresentationSpeedIndex = Mathf.Clamp(
                settings.combatPresentationSpeedIndex,
                0,
                CombatPresentationSpeedMultipliers.Length - 1);
            settings.qualityIndex = Mathf.Max(0, settings.qualityIndex);
            settings.renderScale = Mathf.Clamp(settings.renderScale, 0.5f, 1.5f);
            settings.shadowQualityIndex = Mathf.Max(
                0,
                settings.shadowQualityIndex);
            settings.resolutionIndex = Mathf.Max(0, settings.resolutionIndex);
            settings.displayIndex = Mathf.Max(0, settings.displayIndex);
            settings.screenModeIndex = Mathf.Max(0, settings.screenModeIndex);
            settings.fpsCapIndex = Mathf.Max(0, settings.fpsCapIndex);
            settings.controllerMoveIndex = Mathf.Max(
                0,
                settings.controllerMoveIndex);
            settings.textScaleIndex = Mathf.Max(0, settings.textScaleIndex);
            settings.keyboardBindings ??= Array.Empty<string>();
            settings.controllerBindings ??= Array.Empty<string>();
        }

        private static bool ReadBool(string key, bool defaultValue)
        {
            return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
        }

        private static void WriteBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
        }

        private static float GetOptionMultiplier(
            float[] values,
            int index)
        {
            return values[Mathf.Clamp(index, 0, values.Length - 1)];
        }
    }
}
