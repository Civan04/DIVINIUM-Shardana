using System.IO;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    public static class LoadingSpiralBuilder
    {
        private const string LoadingPrefabPath =
            "Assets/Resources/UI/LoadingScreen.prefab";
        private const string SpiralTexturePath =
            "Assets/Art/UI/Loading/DiviniumLoadingSpiral.png";
        private const string ThemePath =
            "Assets/Art/UI/DiviniumUiTheme.asset";
        private const int TextureSize = 256;
        private const int Supersampling = 4;

        [MenuItem("DIVINIUM/UI/Rebuild Loading Transition")]
        public static void RebuildLoadingTransition()
        {
            GenerateSpiralTexture();
            ConfigureSpiralImporter();
            ApplyLoadingPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Loading spiral and New Game transition prefab rebuilt.");
        }

        public static void ApplyFromCommandLine()
        {
            RebuildLoadingTransition();
        }

        private static void GenerateSpiralTexture()
        {
            string directory = Path.GetDirectoryName(SpiralTexturePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            int workingSize = TextureSize * Supersampling;
            var mask = new float[workingSize * workingSize];
            float center = (workingSize - 1) * 0.5f;
            float maximumTheta = Mathf.PI * 4.6f;
            const int spiralSamples = 1100;
            for (int i = 0; i < spiralSamples; i++)
            {
                float normalized = i / (spiralSamples - 1f);
                float theta = normalized * maximumTheta;
                float radius = Mathf.Lerp(
                    workingSize * 0.015f,
                    workingSize * 0.365f,
                    normalized);
                float x = center + Mathf.Cos(theta) * radius;
                float y = center + Mathf.Sin(theta) * radius;
                StampCircle(mask, workingSize, x, y, workingSize * 0.026f);
            }

            float outerRadius = workingSize * 0.415f;
            for (int arc = 0; arc < 3; arc++)
            {
                float centerAngle = arc * Mathf.PI * 2f / 3f +
                    Mathf.PI / 9f;
                float halfArc = Mathf.PI * 0.16f;
                const int arcSamples = 180;
                for (int i = 0; i < arcSamples; i++)
                {
                    float angle = Mathf.Lerp(
                        centerAngle - halfArc,
                        centerAngle + halfArc,
                        i / (arcSamples - 1f));
                    float x = center + Mathf.Cos(angle) * outerRadius;
                    float y = center + Mathf.Sin(angle) * outerRadius;
                    StampCircle(
                        mask,
                        workingSize,
                        x,
                        y,
                        workingSize * 0.017f);
                }
            }

            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float alpha = 0f;
                    for (int sampleY = 0; sampleY < Supersampling; sampleY++)
                    {
                        int sourceY = y * Supersampling + sampleY;
                        for (int sampleX = 0; sampleX < Supersampling; sampleX++)
                        {
                            int sourceX = x * Supersampling + sampleX;
                            alpha += mask[sourceY * workingSize + sourceX];
                        }
                    }

                    alpha /= Supersampling * Supersampling;
                    pixels[y * TextureSize + x] = new Color32(
                        255,
                        255,
                        255,
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            var texture = new Texture2D(
                TextureSize,
                TextureSize,
                TextureFormat.RGBA32,
                false,
                true);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
                File.WriteAllBytes(
                    SpiralTexturePath,
                    texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(
                SpiralTexturePath,
                ImportAssetOptions.ForceSynchronousImport |
                ImportAssetOptions.ForceUpdate);
        }

        private static void StampCircle(
            float[] mask,
            int size,
            float centerX,
            float centerY,
            float radius)
        {
            int minimumX = Mathf.Max(0, Mathf.FloorToInt(centerX - radius - 2f));
            int maximumX = Mathf.Min(size - 1, Mathf.CeilToInt(centerX + radius + 2f));
            int minimumY = Mathf.Max(0, Mathf.FloorToInt(centerY - radius - 2f));
            int maximumY = Mathf.Min(size - 1, Mathf.CeilToInt(centerY + radius + 2f));
            for (int y = minimumY; y <= maximumY; y++)
            {
                for (int x = minimumX; x <= maximumX; x++)
                {
                    float distance = Vector2.Distance(
                        new Vector2(x, y),
                        new Vector2(centerX, centerY));
                    float coverage = Mathf.Clamp01(radius + 1.5f - distance);
                    int index = y * size + x;
                    if (coverage > mask[index])
                    {
                        mask[index] = coverage;
                    }
                }
            }
        }

        private static void ConfigureSpiralImporter()
        {
            TextureImporter importer = AssetImporter.GetAtPath(
                SpiralTexturePath) as TextureImporter;
            if (importer == null)
            {
                throw new MissingReferenceException(
                    "The generated loading spiral has no TextureImporter.");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = TextureSize;
            importer.spritePixelsPerUnit = 100f;
            importer.SaveAndReimport();
        }

        private static void ApplyLoadingPrefab()
        {
            Sprite spiralSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                SpiralTexturePath);
            DiviniumUiTheme theme = AssetDatabase.LoadAssetAtPath<
                DiviniumUiTheme>(ThemePath);
            if (spiralSprite == null || theme == null ||
                theme.MenuFont == null || theme.BodyFont == null)
            {
                throw new MissingReferenceException(
                    "Loading transition assets could not be loaded.");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(
                LoadingPrefabPath);
            try
            {
                LoadingScreenView view = root.GetComponentInChildren<
                    LoadingScreenView>(true);
                Transform frame = FindDescendant(
                    root.transform,
                    "Loading Frame");
                if (view == null || frame == null)
                {
                    throw new MissingReferenceException(
                        "LoadingScreen prefab is missing its view or frame.");
                }

                CanvasGroup contentGroup = frame.GetComponent<CanvasGroup>();
                if (contentGroup == null)
                {
                    contentGroup = frame.gameObject.AddComponent<CanvasGroup>();
                }
                contentGroup.alpha = 1f;
                contentGroup.interactable = false;
                contentGroup.blocksRaycasts = false;

                Transform existing = view.transform.Find("Spiral Indicator");
                GameObject spiralObject = existing != null
                    ? existing.gameObject
                    : new GameObject(
                        "Spiral Indicator",
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image),
                        typeof(CanvasGroup),
                        typeof(Shadow));
                spiralObject.transform.SetParent(view.transform, false);
                spiralObject.transform.SetAsLastSibling();

                RectTransform spiralRect = spiralObject.GetComponent<
                    RectTransform>();
                spiralRect.anchorMin = new Vector2(0.5f, 0.5f);
                spiralRect.anchorMax = new Vector2(0.5f, 0.5f);
                spiralRect.pivot = new Vector2(0.5f, 0.5f);
                spiralRect.anchoredPosition = new Vector2(-225f, 150f);
                spiralRect.sizeDelta = new Vector2(88f, 88f);
                spiralRect.localScale = Vector3.one;
                spiralRect.localRotation = Quaternion.identity;

                Image spiralImage = spiralObject.GetComponent<Image>();
                spiralImage.sprite = spiralSprite;
                spiralImage.color = theme.MutedGold;
                spiralImage.preserveAspect = true;
                spiralImage.raycastTarget = false;

                CanvasGroup spiralGroup = spiralObject.GetComponent<
                    CanvasGroup>();
                spiralGroup.alpha = 1f;
                spiralGroup.interactable = false;
                spiralGroup.blocksRaycasts = false;

                Shadow shadow = spiralObject.GetComponent<Shadow>();
                shadow.effectColor = WithAlpha(theme.Bronze, 0.22f);
                shadow.effectDistance = new Vector2(1f, -1f);
                shadow.useGraphicAlpha = true;

                CanvasScaler scaler = view.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.matchWidthOrHeight = 1f;
                }

                StyleLoadingScreen(view, frame, theme);
                view.Configure(
                    view.Canvas,
                    view.CanvasGroup,
                    view.TitleText,
                    view.ProgressText,
                    view.TipText,
                    view.ProgressFill,
                    contentGroup,
                    spiralImage,
                    spiralGroup);

                PrefabUtility.SaveAsPrefabAsset(root, LoadingPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleLoadingScreen(
            LoadingScreenView view,
            Transform frame,
            DiviniumUiTheme theme)
        {
            view.TitleText.font = theme.MenuFont;
            view.TitleText.color = theme.MutedGold;
            view.ProgressText.font = theme.BodyFont;
            view.ProgressText.color = theme.PrimaryText;
            view.TipText.font = theme.BodyFont;
            view.TipText.color = WithAlpha(theme.InactiveText, 0.9f);

            Image background = FindImage(view.transform, "Background");
            if (background != null)
            {
                background.color = Color.black;
            }
            Image frameImage = frame.GetComponent<Image>();
            if (frameImage != null)
            {
                frameImage.color = WithAlpha(theme.Abyss, 0f);
            }
            Image progressTrack = FindImage(view.transform, "Progress Track");
            if (progressTrack != null)
            {
                progressTrack.color = WithAlpha(theme.Slate, 0.92f);
            }
            Image progressFill = view.ProgressFill.GetComponent<Image>();
            if (progressFill != null)
            {
                progressFill.color = theme.MutedGold;
            }
        }

        private static Image FindImage(Transform root, string name)
        {
            Transform target = FindDescendant(root, name);
            return target != null ? target.GetComponent<Image>() : null;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(
                true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == name)
                {
                    return transforms[i];
                }
            }
            return null;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
