using System;

namespace DiviniumShardana.Settings
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public float uiVolume = 1f;
        public int audioOutputIndex;
        public string audioOutputDeviceId = string.Empty;
        public bool autoAdvanceDialogues;
        public bool autoAdvanceNarrativeSequences;
        public int dialogueTextSpeedIndex = 1;
        public int autoAdvanceDelayIndex = 1;
        public int fastForwardModeIndex;
        public bool rememberPreviousCombatCommands;
        public int combatPresentationSpeedIndex = 1;
        public int qualityIndex;
        public float renderScale = 1f;
        public int shadowQualityIndex;
        public bool shadowsEnabled = true;
        public bool anisotropicFiltering = true;
        public bool antiAliasing = true;
        public int resolutionIndex;
        public int displayIndex;
        public int screenModeIndex;
        public bool vsync;
        public int fpsCapIndex;
        public int controllerMoveIndex;
        public int textScaleIndex = 1;
        public bool highContrast;
        public bool reduceMotion;
        public bool subtitles = true;
        public string[] keyboardBindings = Array.Empty<string>();
        public string[] controllerBindings = Array.Empty<string>();

        public GameSettingsData Clone()
        {
            return new GameSettingsData
            {
                masterVolume = masterVolume,
                musicVolume = musicVolume,
                sfxVolume = sfxVolume,
                uiVolume = uiVolume,
                audioOutputIndex = audioOutputIndex,
                audioOutputDeviceId = audioOutputDeviceId,
                autoAdvanceDialogues = autoAdvanceDialogues,
                autoAdvanceNarrativeSequences =
                    autoAdvanceNarrativeSequences,
                dialogueTextSpeedIndex = dialogueTextSpeedIndex,
                autoAdvanceDelayIndex = autoAdvanceDelayIndex,
                fastForwardModeIndex = fastForwardModeIndex,
                rememberPreviousCombatCommands =
                    rememberPreviousCombatCommands,
                combatPresentationSpeedIndex =
                    combatPresentationSpeedIndex,
                qualityIndex = qualityIndex,
                renderScale = renderScale,
                shadowQualityIndex = shadowQualityIndex,
                shadowsEnabled = shadowsEnabled,
                anisotropicFiltering = anisotropicFiltering,
                antiAliasing = antiAliasing,
                resolutionIndex = resolutionIndex,
                displayIndex = displayIndex,
                screenModeIndex = screenModeIndex,
                vsync = vsync,
                fpsCapIndex = fpsCapIndex,
                controllerMoveIndex = controllerMoveIndex,
                textScaleIndex = textScaleIndex,
                highContrast = highContrast,
                reduceMotion = reduceMotion,
                subtitles = subtitles,
                keyboardBindings = keyboardBindings != null
                    ? (string[])keyboardBindings.Clone()
                    : Array.Empty<string>(),
                controllerBindings = controllerBindings != null
                    ? (string[])controllerBindings.Clone()
                    : Array.Empty<string>()
            };
        }
    }
}
