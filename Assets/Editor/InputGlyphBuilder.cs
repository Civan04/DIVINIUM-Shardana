using System;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class InputGlyphBuilder
    {
        private const string AtlasPath =
            "Assets/Input Sprites for TextMesh Pro/all_input.png";
        private const string CatalogPath =
            "Assets/Resources/UI/InputGlyphCatalog.asset";
        private const string SettingsPrefabPath =
            "Assets/Prefabs/UI/SettingsMenuView.prefab";
        private const string GlyphObjectName = "Input Glyph";

        private static readonly string[] GameplayScenePaths =
        {
            "Assets/Scenes/CheatRoom.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity",
            "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity"
        };

        [MenuItem("DIVINIUM/UI/Install Input Glyphs")]
        public static void InstallInputGlyphs()
        {
            InputGlyphCatalog catalog = BuildCatalog();
            InstallSettingsGlyphs(catalog);
            InstallInteractionPromptGlyphs(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Input glyphs installed in shared settings and gameplay prompts.");
        }

        private static InputGlyphCatalog BuildCatalog()
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();
            if (sprites.Length == 0)
            {
                throw new MissingReferenceException(
                    "The input icon atlas has no imported sprites.");
            }

            InputGlyphCatalog catalog =
                AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>(
                    CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<
                    InputGlyphCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.ConfigureSprites(sprites);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void InstallSettingsGlyphs(
            InputGlyphCatalog catalog)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(
                SettingsPrefabPath);
            try
            {
                SettingsMenuView view =
                    root.GetComponentInChildren<SettingsMenuView>(true);
                if (view == null)
                {
                    throw new MissingReferenceException(
                        "The shared settings prefab has no SettingsMenuView.");
                }

                SerializedProperty references = new SerializedObject(view)
                    .FindProperty("references");
                InstallBindingRows(
                    references.FindPropertyRelative("keyboardBindingRows"),
                    catalog);
                InstallBindingRows(
                    references.FindPropertyRelative("controllerBindingRows"),
                    catalog);

                Button controllerMove = GetObject<Button>(
                    references,
                    "controllerMoveButton");
                Text controllerMoveText = GetObject<Text>(
                    references,
                    "controllerMoveValueText");
                EnsureGlyphDisplay(
                    controllerMove,
                    controllerMoveText,
                    catalog);

                PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void InstallBindingRows(
            SerializedProperty rows,
            InputGlyphCatalog catalog)
        {
            for (int i = 0; rows != null && i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                Button button = row.FindPropertyRelative("rebindButton")
                    .objectReferenceValue as Button;
                Text valueText = row.FindPropertyRelative("valueText")
                    .objectReferenceValue as Text;
                EnsureGlyphDisplay(button, valueText, catalog);
            }
        }

        private static void EnsureGlyphDisplay(
            Button button,
            Text fallbackText,
            InputGlyphCatalog catalog)
        {
            if (button == null || fallbackText == null)
            {
                throw new MissingReferenceException(
                    "A binding row is missing its button or value text.");
            }

            Transform existing = fallbackText.transform.Find(
                GlyphObjectName);
            if (existing == null)
            {
                existing = button.transform.Find(GlyphObjectName);
            }
            Image icon;
            if (existing != null)
            {
                icon = existing.GetComponent<Image>();
                if (icon == null)
                {
                    icon = existing.gameObject.AddComponent<Image>();
                }
            }
            else
            {
                GameObject iconObject = new GameObject(
                    GlyphObjectName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                iconObject.layer = button.gameObject.layer;
                icon = iconObject.GetComponent<Image>();
            }

            icon.transform.SetParent(fallbackText.transform, false);

            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(38f, 38f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = Color.white;
            icon.gameObject.SetActive(false);
            icon.transform.SetAsLastSibling();

            InputGlyphDisplay display =
                button.GetComponent<InputGlyphDisplay>();
            if (display == null)
            {
                display = button.gameObject.AddComponent<InputGlyphDisplay>();
            }
            display.Configure(catalog, icon, fallbackText);
            EditorUtility.SetDirty(display);
        }

        private static void InstallInteractionPromptGlyphs(
            InputGlyphCatalog catalog)
        {
            for (int i = 0; i < GameplayScenePaths.Length; i++)
            {
                Scene scene = EditorSceneManager.OpenScene(
                    GameplayScenePaths[i],
                    OpenSceneMode.Single);
                InteractionPromptView view = UnityEngine.Object
                    .FindFirstObjectByType<InteractionPromptView>(
                        FindObjectsInactive.Include);
                if (view == null)
                {
                    throw new MissingReferenceException(
                        GameplayScenePaths[i] +
                        " has no InteractionPromptView.");
                }

                SerializedObject serializedView = new SerializedObject(view);
                GameObject promptRoot = serializedView
                    .FindProperty("promptRoot").objectReferenceValue
                    as GameObject;
                Text promptText = serializedView
                    .FindProperty("promptText").objectReferenceValue
                    as Text;
                if (promptRoot == null || promptText == null)
                {
                    throw new MissingReferenceException(
                        GameplayScenePaths[i] +
                        " has an incomplete interaction prompt.");
                }

                Image icon = EnsurePromptIcon(promptRoot);
                promptText.alignment = TextAnchor.MiddleLeft;
                view.ConfigureGlyphs(icon, catalog);
                EditorUtility.SetDirty(promptText);
                EditorUtility.SetDirty(view);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static Image EnsurePromptIcon(GameObject promptRoot)
        {
            Transform existing = promptRoot.transform.Find(GlyphObjectName);
            Image icon;
            if (existing != null)
            {
                icon = existing.GetComponent<Image>();
                if (icon == null)
                {
                    icon = existing.gameObject.AddComponent<Image>();
                }
            }
            else
            {
                GameObject iconObject = new GameObject(
                    GlyphObjectName,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                iconObject.layer = promptRoot.layer;
                iconObject.transform.SetParent(promptRoot.transform, false);
                icon = iconObject.GetComponent<Image>();
            }

            RectTransform rect = icon.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(38f, 0f);
            rect.sizeDelta = new Vector2(46f, 46f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = Color.white;
            icon.gameObject.SetActive(false);
            icon.transform.SetAsLastSibling();
            return icon;
        }

        private static T GetObject<T>(
            SerializedProperty parent,
            string propertyName)
            where T : UnityEngine.Object
        {
            return parent.FindPropertyRelative(propertyName)
                .objectReferenceValue as T;
        }
    }
}
