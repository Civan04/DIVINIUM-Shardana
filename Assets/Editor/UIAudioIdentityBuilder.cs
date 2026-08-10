using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class UIAudioIdentityBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string ProfilePath =
            "Assets/Resources/UI/DiviniumUIAudioProfile.asset";
        private const string MixerPath = "Assets/Audio/MainAudioMixer.mixer";
        private const string SubmitClipPath = "Assets/Audio/UI/click_001.ogg";
        private const string BackClipPath = "Assets/Audio/UI/back_001.ogg";
        private const string HoverClipPath = "Assets/Audio/UI/select_001.ogg";
        private const string ErrorClipPath = "Assets/Audio/UI/error_001.wav";

        private static readonly string[] UiClipPaths =
        {
            SubmitClipPath,
            BackClipPath,
            HoverClipPath,
            ErrorClipPath
        };

        [MenuItem("DIVINIUM/Audio/Apply UI Audio Identity")]
        public static void ApplyUiAudioIdentity()
        {
            EnsureProfile();
            ConfigureUiClipImporters();
            AssignProfileToScene<MainMenuController>(MainMenuScenePath);
            AssignProfileToScene<PauseMenuController>(CheatRoomScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Shared UI audio profile applied to MainMenu and Gameplay.");
        }

        public static void ApplyFromCommandLine()
        {
            ApplyUiAudioIdentity();
        }

        private static UIAudioProfile EnsureProfile()
        {
            UIAudioProfile profile = AssetDatabase.LoadAssetAtPath<
                UIAudioProfile>(ProfilePath);
            bool created = profile == null;
            if (created)
            {
                profile = ScriptableObject.CreateInstance<UIAudioProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(
                MixerPath);
            AudioClip submit = LoadClip(SubmitClipPath);
            AudioClip back = LoadClip(BackClipPath);
            AudioClip hover = LoadClip(HoverClipPath);
            AudioClip error = LoadClip(ErrorClipPath);
            if (mixer == null)
            {
                throw new MissingReferenceException(
                    "MainAudioMixer could not be loaded.");
            }

            var serializedProfile = new SerializedObject(profile);
            SerializedProperty mixerProperty = serializedProfile.FindProperty(
                "mixer");
            if (mixerProperty.objectReferenceValue == null)
            {
                mixerProperty.objectReferenceValue = mixer;
            }
            SerializedProperty groupProperty = serializedProfile.FindProperty(
                "mixerGroupName");
            if (string.IsNullOrWhiteSpace(groupProperty.stringValue))
            {
                groupProperty.stringValue = "UI";
            }

            ConfigureCue(
                serializedProfile.FindProperty("submit"),
                submit,
                hover,
                0.82f,
                0.18f,
                0.07f,
                created);
            ConfigureCue(
                serializedProfile.FindProperty("back"),
                back,
                null,
                0.68f,
                0f,
                0.08f,
                created);
            ConfigureCue(
                serializedProfile.FindProperty("hover"),
                hover,
                null,
                0.32f,
                0f,
                0.05f,
                created);
            ConfigureCue(
                serializedProfile.FindProperty("error"),
                error,
                null,
                0.78f,
                0f,
                0.12f,
                created);

            serializedProfile.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static AudioClip LoadClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                throw new MissingReferenceException(
                    "UI audio clip could not be loaded: " + path);
            }
            return clip;
        }

        private static void ConfigureCue(
            SerializedProperty cue,
            AudioClip primary,
            AudioClip accent,
            float volume,
            float accentVolume,
            float minimumInterval,
            bool applyDefaults)
        {
            if (cue == null)
            {
                throw new MissingReferenceException(
                    "UI audio profile contains an invalid cue.");
            }

            SerializedProperty primaryProperty = cue.FindPropertyRelative(
                "primaryClip");
            if (primaryProperty.objectReferenceValue == null)
            {
                primaryProperty.objectReferenceValue = primary;
            }
            if (!applyDefaults)
            {
                return;
            }

            cue.FindPropertyRelative("accentClip").objectReferenceValue = accent;
            cue.FindPropertyRelative("volume").floatValue = volume;
            cue.FindPropertyRelative("accentVolume").floatValue = accentVolume;
            cue.FindPropertyRelative("minimumInterval").floatValue =
                minimumInterval;
        }

        private static void ConfigureUiClipImporters()
        {
            for (int i = 0; i < UiClipPaths.Length; i++)
            {
                AudioImporter importer = AssetImporter.GetAtPath(
                    UiClipPaths[i]) as AudioImporter;
                if (importer == null)
                {
                    throw new MissingReferenceException(
                        "UI AudioImporter is missing: " + UiClipPaths[i]);
                }

                AudioImporterSampleSettings settings =
                    importer.defaultSampleSettings;
                bool changed = !importer.forceToMono ||
                    !settings.preloadAudioData ||
                    importer.loadInBackground ||
                    settings.loadType != AudioClipLoadType.DecompressOnLoad ||
                    settings.compressionFormat != AudioCompressionFormat.PCM;
                if (!changed)
                {
                    continue;
                }

                importer.forceToMono = true;
                importer.loadInBackground = false;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.sampleRateSetting =
                    AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static void AssignProfileToScene<T>(
            string scenePath)
            where T : Component
        {
            Scene scene = EditorSceneManager.OpenScene(
                scenePath,
                OpenSceneMode.Single);
            T controller = Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
            if (controller == null)
            {
                throw new MissingReferenceException(
                    scenePath + " does not contain " + typeof(T).Name + ".");
            }

            UIAudioProfile profile = AssetDatabase.LoadAssetAtPath<
                UIAudioProfile>(ProfilePath);
            if (profile == null)
            {
                throw new MissingReferenceException(
                    "The shared UI audio profile could not be reloaded.");
            }

            var serializedController = new SerializedObject(controller);
            SerializedProperty profileProperty = serializedController
                .FindProperty("uiAudioProfile");
            if (profileProperty == null)
            {
                throw new MissingReferenceException(
                    typeof(T).Name + " has no UI audio profile field.");
            }
            profileProperty.objectReferenceValue = profile;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
