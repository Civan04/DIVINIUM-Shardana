using System;
using System.Collections.Generic;
using DiviniumShardana.Settings;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameSettingsStoreTests
    {
        private readonly List<Action> restorePreferences =
            new List<Action>();

        [SetUp]
        public void SetUp()
        {
            BackupInt(GameSettingsKeys.SchemaVersion);
            BackupFloat(GameSettingsKeys.MasterVolume);
            BackupFloat(GameSettingsKeys.MusicVolume);
            BackupFloat(GameSettingsKeys.SfxVolume);
            BackupFloat(GameSettingsKeys.UiVolume);
            BackupFloat(GameSettingsKeys.RenderScale);
            BackupInt(GameSettingsKeys.AudioOutputIndex);
            BackupInt(GameSettingsKeys.AutoAdvanceDialogues);
            BackupInt(GameSettingsKeys.AutoAdvanceNarrativeSequences);
            BackupInt(GameSettingsKeys.DialogueTextSpeed);
            BackupInt(GameSettingsKeys.AutoAdvanceDelay);
            BackupInt(GameSettingsKeys.FastForwardMode);
            BackupInt(GameSettingsKeys.RememberPreviousCombatCommands);
            BackupInt(GameSettingsKeys.CombatPresentationSpeed);
            BackupInt(GameSettingsKeys.GraphicsQuality);
            BackupInt(GameSettingsKeys.ShadowQuality);
            BackupInt(GameSettingsKeys.Shadows);
            BackupInt(GameSettingsKeys.AnisotropicFiltering);
            BackupInt(GameSettingsKeys.AntiAliasing);
            BackupInt(GameSettingsKeys.Resolution);
            BackupInt(GameSettingsKeys.Monitor);
            BackupInt(GameSettingsKeys.ScreenMode);
            BackupInt(GameSettingsKeys.Vsync);
            BackupInt(GameSettingsKeys.FpsCap);
            BackupInt(GameSettingsKeys.ControllerMove);
            BackupInt(GameSettingsKeys.TextScale);
            BackupInt(GameSettingsKeys.HighContrast);
            BackupInt(GameSettingsKeys.ReduceMotion);
            BackupInt(GameSettingsKeys.Subtitles);
            BackupString(GameSettingsKeys.AudioOutputDeviceId);
            BackupString(GameSettingsKeys.Binding(
                GameSettingsInputDevice.Keyboard,
                "interact"));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = restorePreferences.Count - 1; i >= 0; i--)
            {
                restorePreferences[i]();
            }
            restorePreferences.Clear();
            PlayerPrefs.Save();
        }

        [Test]
        public void LoadPreservesLegacyKeysAndUsesProvidedDefaults()
        {
            PlayerPrefs.DeleteKey(GameSettingsKeys.SchemaVersion);
            PlayerPrefs.SetFloat(GameSettingsKeys.MasterVolume, 0.42f);
            PlayerPrefs.SetInt(GameSettingsKeys.AutoAdvanceDialogues, 1);
            PlayerPrefs.DeleteKey(GameSettingsKeys.MusicVolume);
            PlayerPrefs.DeleteKey(GameSettingsKeys.ReduceMotion);

            GameSettingsData defaults = new GameSettingsData
            {
                masterVolume = 0.9f,
                musicVolume = 0.63f,
                autoAdvanceDialogues = false,
                reduceMotion = true
            };

            GameSettingsData loaded = GameSettingsStore.Load(defaults);

            Assert.That(loaded.masterVolume, Is.EqualTo(0.42f).Within(0.001f));
            Assert.That(loaded.musicVolume, Is.EqualTo(0.63f).Within(0.001f));
            Assert.That(loaded.autoAdvanceDialogues, Is.True);
            Assert.That(loaded.reduceMotion, Is.True);
            Assert.That(GameSettingsStore.StoredSchemaVersion, Is.Zero);
        }

        [Test]
        public void SaveNormalizesValuesVersionsDataAndRaisesEvent()
        {
            GameSettingsData notification = null;
            void Capture(GameSettingsData settings)
            {
                notification = settings;
            }

            GameSettingsStore.SettingsSaved += Capture;
            try
            {
                GameSettingsStore.Save(new GameSettingsData
                {
                    masterVolume = 2f,
                    musicVolume = -1f,
                    renderScale = 2f,
                    qualityIndex = -3,
                audioOutputIndex = -2,
                resolutionIndex = -1,
                textScaleIndex = -1,
                autoAdvanceDialogues = true,
                autoAdvanceNarrativeSequences = true,
                dialogueTextSpeedIndex = 8,
                autoAdvanceDelayIndex = -2,
                fastForwardModeIndex = 9,
                rememberPreviousCombatCommands = true,
                combatPresentationSpeedIndex = 8,
                highContrast = true,
                reduceMotion = true
                });
            }
            finally
            {
                GameSettingsStore.SettingsSaved -= Capture;
            }

            Assert.That(
                GameSettingsStore.StoredSchemaVersion,
                Is.EqualTo(GameSettingsStore.CurrentSchemaVersion));
            Assert.That(
                PlayerPrefs.GetFloat(GameSettingsKeys.MasterVolume),
                Is.EqualTo(1f).Within(0.001f));
            Assert.That(
                PlayerPrefs.GetFloat(GameSettingsKeys.MusicVolume),
                Is.EqualTo(0f).Within(0.001f));
            Assert.That(
                PlayerPrefs.GetFloat(GameSettingsKeys.RenderScale),
                Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(GameSettingsStore.AutoAdvanceDialogues, Is.True);
            Assert.That(
                GameSettingsStore.AutoAdvanceNarrativeSequences,
                Is.True);
            Assert.That(
                GameSettingsStore.DialogueTextSpeedMultiplier,
                Is.EqualTo(1.6f).Within(0.001f));
            Assert.That(
                GameSettingsStore.AutoAdvanceDelayMultiplier,
                Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(GameSettingsStore.FastForwardReadLinesOnly, Is.True);
            Assert.That(
                GameSettingsStore.RememberPreviousCombatCommands,
                Is.True);
            Assert.That(
                GameSettingsStore.CombatPresentationSpeedMultiplier,
                Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(GameSettingsStore.HighContrast, Is.True);
            Assert.That(GameSettingsStore.ReduceMotion, Is.True);
            Assert.That(notification, Is.Not.Null);
            Assert.That(notification.masterVolume, Is.EqualTo(1f));
            Assert.That(notification.qualityIndex, Is.Zero);
            Assert.That(notification.resolutionIndex, Is.Zero);
            Assert.That(notification.textScaleIndex, Is.Zero);
        }

        [Test]
        public void BindingHelpersKeepExistingPreferencePaths()
        {
            const string bindingId = "interact";
            const string path = "<Keyboard>/f";
            string expectedKey =
                "divinium.settings.bindings.keyboard.interact";

            GameSettingsStore.SaveBinding(
                GameSettingsInputDevice.Keyboard,
                bindingId,
                path);

            Assert.That(
                GameSettingsKeys.Binding(
                    GameSettingsInputDevice.Keyboard,
                    bindingId),
                Is.EqualTo(expectedKey));
            Assert.That(PlayerPrefs.GetString(expectedKey), Is.EqualTo(path));
            Assert.That(
                GameSettingsStore.LoadBinding(
                    GameSettingsInputDevice.Keyboard,
                    bindingId,
                    "<Keyboard>/e"),
                Is.EqualTo(path));
        }

        private void BackupInt(string key)
        {
            bool existed = PlayerPrefs.HasKey(key);
            int value = PlayerPrefs.GetInt(key);
            restorePreferences.Add(() => RestoreInt(key, existed, value));
        }

        private void BackupFloat(string key)
        {
            bool existed = PlayerPrefs.HasKey(key);
            float value = PlayerPrefs.GetFloat(key);
            restorePreferences.Add(() => RestoreFloat(key, existed, value));
        }

        private void BackupString(string key)
        {
            bool existed = PlayerPrefs.HasKey(key);
            string value = PlayerPrefs.GetString(key);
            restorePreferences.Add(() => RestoreString(key, existed, value));
        }

        private static void RestoreInt(string key, bool existed, int value)
        {
            if (existed)
            {
                PlayerPrefs.SetInt(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static void RestoreFloat(string key, bool existed, float value)
        {
            if (existed)
            {
                PlayerPrefs.SetFloat(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static void RestoreString(string key, bool existed, string value)
        {
            if (existed)
            {
                PlayerPrefs.SetString(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }
    }
}
