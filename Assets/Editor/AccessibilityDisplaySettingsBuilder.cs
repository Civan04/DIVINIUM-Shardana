using System;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class AccessibilityDisplaySettingsBuilder
    {
        private const string MixerPath =
            "Assets/Audio/MainAudioMixer.mixer";
        private const string DialoguePrefabPath =
            "Assets/Prefabs/UI/DialogueSystem.prefab";
        private const string NarrativePrefabPath =
            "Assets/Resources/UI/NarrativeSlideshow.prefab";

        [MenuItem(
            "DIVINIUM/Settings/Install Accessibility and Display Settings")]
        public static void Install()
        {
            SharedSettingsMenuBuilder.AddGameplaySettings();
            ConfigureDialogueSubtitleBackground();
            ConfigureNarrativeSubtitleBackground();
            ConfigureDynamicRangeCompressor();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Accessibility, display, subtitle, and dynamic range " +
                "settings installed.");
        }

        private static void ConfigureDialogueSubtitleBackground()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                DialoguePrefabPath);
            try
            {
                DialogueView view = root.GetComponentInChildren<
                    DialogueView>(true);
                Transform panel = FindDescendant(
                    root.transform,
                    "Dialogue Panel");
                Image background = panel != null
                    ? panel.GetComponent<Image>()
                    : null;
                if (view == null || background == null)
                {
                    throw new MissingReferenceException(
                        "DialogueSystem is missing its dialogue panel.");
                }

                var serialized = new SerializedObject(view);
                serialized.FindProperty("subtitleBackground")
                    .objectReferenceValue = background;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, DialoguePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureNarrativeSubtitleBackground()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                NarrativePrefabPath);
            try
            {
                NarrativeSlideshowView view = root.GetComponentInChildren<
                    NarrativeSlideshowView>(true);
                Transform band = FindDescendant(
                    root.transform,
                    "Text Band");
                Image background = band != null
                    ? band.GetComponent<Image>()
                    : null;
                if (view == null || background == null)
                {
                    throw new MissingReferenceException(
                        "NarrativeSlideshow is missing its text band.");
                }

                view.subtitleBackground = background;
                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(root, NarrativePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureDynamicRangeCompressor()
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(
                MixerPath);
            if (mixer == null)
            {
                throw new MissingReferenceException(
                    "MainAudioMixer is missing.");
            }

            Assembly editorAssembly = typeof(AudioImporter).Assembly;
            Type controllerType = editorAssembly.GetType(
                "UnityEditor.Audio.AudioMixerController");
            Type groupType = editorAssembly.GetType(
                "UnityEditor.Audio.AudioMixerGroupController");
            Type effectType = editorAssembly.GetType(
                "UnityEditor.Audio.AudioMixerEffectController");
            Type pathType = editorAssembly.GetType(
                "UnityEditor.Audio.AudioEffectParameterPath");
            if (controllerType == null || groupType == null ||
                effectType == null || pathType == null ||
                !controllerType.IsInstanceOfType(mixer))
            {
                throw new InvalidOperationException(
                    "This Unity version does not expose the expected " +
                    "AudioMixer editor API.");
            }

            object controller = mixer;
            object masterGroup = controllerType.GetProperty(
                    "masterGroup")
                ?.GetValue(controller);
            PropertyInfo effectsProperty = groupType.GetProperty("effects");
            Array effects = effectsProperty?.GetValue(masterGroup) as Array;
            if (masterGroup == null || effects == null)
            {
                throw new InvalidOperationException(
                    "MainAudioMixer has no valid master group.");
            }

            PropertyInfo effectName = effectType.GetProperty("effectName");
            object compressor = null;
            for (int i = 0; i < effects.Length; i++)
            {
                object candidate = effects.GetValue(i);
                if (string.Equals(
                        effectName?.GetValue(candidate) as string,
                        "Compressor",
                        StringComparison.Ordinal))
                {
                    compressor = candidate;
                    break;
                }
            }

            if (compressor == null)
            {
                compressor = Activator.CreateInstance(
                    effectType,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    new object[] { "Compressor" },
                    null);
                if (compressor is not UnityEngine.Object compressorObject)
                {
                    throw new InvalidOperationException(
                        "Could not create the AudioMixer compressor.");
                }

                AssetDatabase.AddObjectToAsset(compressorObject, mixer);
                MethodInfo insertEffect = groupType.GetMethod(
                    "InsertEffect",
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic);
                insertEffect?.Invoke(
                    masterGroup,
                    new[] { compressor, (object)effects.Length });
            }

            PropertyInfo targetSnapshot = controllerType.GetProperty(
                "TargetSnapshot");
            MethodInfo setValue = effectType.GetMethod(
                "SetValueForParameter",
                BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic);
            object snapshot = targetSnapshot?.GetValue(controller);
            setValue?.Invoke(
                compressor,
                new[] { controller, snapshot, "Threshold", (object)(-0.01f) });
            setValue?.Invoke(
                compressor,
                new[] { controller, snapshot, "Make up gain", (object)0.01f });

            ExposeParameter(
                controller,
                masterGroup,
                compressor,
                "Threshold",
                "DynamicRangeThreshold",
                controllerType,
                effectType,
                pathType);

            ExposeParameter(
                controller,
                masterGroup,
                compressor,
                "Make up gain",
                "DynamicRangeMakeupGain",
                controllerType,
                effectType,
                pathType);

            setValue?.Invoke(
                compressor,
                new[] { controller, snapshot, "Threshold", (object)0f });
            setValue?.Invoke(
                compressor,
                new[] { controller, snapshot, "Make up gain", (object)0f });

            EditorUtility.SetDirty(mixer);
            EditorUtility.SetDirty((UnityEngine.Object)masterGroup);
            EditorUtility.SetDirty((UnityEngine.Object)compressor);
        }

        private static void ExposeParameter(
            object controller,
            object group,
            object effect,
            string parameterName,
            string exposedName,
            Type controllerType,
            Type effectType,
            Type pathType)
        {
            object parameterGuid = effectType.GetMethod(
                    "GetGUIDForParameter")
                ?.Invoke(effect, new object[] { parameterName });
            MethodInfo contains = controllerType.GetMethod(
                "ContainsExposedParameter");
            bool alreadyExposed = parameterGuid != null &&
                (bool)(contains?.Invoke(
                    controller,
                    new[] { parameterGuid }) ?? false);
            if (!alreadyExposed)
            {
                object path = Activator.CreateInstance(
                    pathType,
                    BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic,
                    null,
                    new[] { group, effect, parameterGuid },
                    null);
                controllerType.GetMethod(
                        "AddExposedParameter",
                        BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic)
                    ?.Invoke(controller, new[] { path });
            }

            PropertyInfo exposedProperty = controllerType.GetProperty(
                "exposedParameters");
            Array exposed = exposedProperty?.GetValue(controller) as Array;
            if (exposed == null)
            {
                return;
            }

            Type exposedType = exposed.GetType().GetElementType();
            FieldInfo guidField = exposedType?.GetField("guid");
            FieldInfo nameField = exposedType?.GetField("name");
            for (int i = 0; i < exposed.Length; i++)
            {
                object item = exposed.GetValue(i);
                if (!Equals(guidField?.GetValue(item), parameterGuid))
                {
                    continue;
                }

                nameField?.SetValue(item, exposedName);
                exposed.SetValue(item, i);
                exposedProperty.SetValue(controller, exposed);
                return;
            }
        }

        private static Transform FindDescendant(
            Transform root,
            string objectName)
        {
            if (root == null)
            {
                return null;
            }
            if (root.name == objectName)
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(
                    root.GetChild(i),
                    objectName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
