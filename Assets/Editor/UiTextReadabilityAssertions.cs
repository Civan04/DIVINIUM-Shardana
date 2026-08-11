using System;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    internal static class UiTextReadabilityAssertions
    {
        private const float GeometryTolerance = 4f;

        public static void AssertVisibleTextFits(
            Component root,
            string context,
            int minimumReadableFontSize = 12)
        {
            if (root == null)
            {
                throw new InvalidOperationException(
                    context + " has no root component.");
            }

            Canvas.ForceUpdateCanvases();
            Text[] texts = root.GetComponentsInChildren<Text>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text == null || string.IsNullOrWhiteSpace(text.text) ||
                    text.font == null || text.color.a <= 0.02f)
                {
                    continue;
                }

                RectTransform rect = text.rectTransform;
                if (rect.rect.width <= 1f || rect.rect.height <= 1f)
                {
                    RectTransform parent = rect.parent as RectTransform;
                    LayoutElement parentLayout = parent != null
                        ? parent.GetComponent<LayoutElement>()
                        : null;
                    throw new InvalidOperationException(
                        context + " contains collapsed text '" +
                        HierarchyPath(text.transform) + "' (rect " +
                        rect.rect.width.ToString("0.0") + "x" +
                        rect.rect.height.ToString("0.0") + ", anchors " +
                        rect.anchorMin + "-" + rect.anchorMax +
                        ", parent " +
                        (parent != null
                            ? parent.rect.width.ToString("0.0") + "x" +
                                parent.rect.height.ToString("0.0") +
                                ", preferred " +
                                LayoutUtility.GetPreferredHeight(parent)
                                    .ToString("0.0") +
                                (parentLayout != null
                                    ? ", element " +
                                        parentLayout.minHeight.ToString("0.0") +
                                        "/" +
                                        parentLayout.preferredHeight
                                            .ToString("0.0") +
                                        ", enabled " + parentLayout.enabled +
                                        ", ignored " +
                                        parentLayout.ignoreLayout +
                                        ", active " +
                                        parent.gameObject.activeInHierarchy
                                    : string.Empty)
                            : "none") + ").");
                }

                TextGenerationSettings settings = text.GetGenerationSettings(
                    new Vector2(rect.rect.width, rect.rect.height));
                text.cachedTextGenerator.Populate(text.text, settings);
                int generatedFontSize = text.resizeTextForBestFit
                    ? text.cachedTextGenerator.fontSizeUsedForBestFit
                    : text.fontSize;
                float canvasScale = text.canvas != null
                    ? Mathf.Max(0.01f, text.canvas.scaleFactor)
                    : 1f;
                int effectiveFontSize = text.resizeTextForBestFit
                    ? Mathf.RoundToInt(generatedFontSize / canvasScale)
                    : generatedFontSize;
                if (effectiveFontSize > 0 &&
                    effectiveFontSize < minimumReadableFontSize)
                {
                    throw new InvalidOperationException(
                        context + " shrinks '" + text.text + "' to " +
                        effectiveFontSize + " px at " + Screen.width + "x" +
                        Screen.height + ".");
                }

                float tolerance = Mathf.Max(
                    GeometryTolerance,
                    effectiveFontSize * 0.25f);
                if (text.preferredHeight > rect.rect.height + tolerance)
                {
                    throw new InvalidOperationException(
                        context + " clips vertically at '" +
                        HierarchyPath(text.transform) + "' (preferred " +
                        text.preferredHeight.ToString("0.0") + ", available " +
                        rect.rect.height.ToString("0.0") + ").");
                }

                AssertLongestWordFits(text, rect, settings, context);
            }
        }

        public static void AssertSiblingTextDoesNotOverlap(
            Component root,
            string context)
        {
            if (root == null)
            {
                throw new InvalidOperationException(
                    context + " has no root component.");
            }

            Canvas.ForceUpdateCanvases();
            Text[] texts = root.GetComponentsInChildren<Text>(false);
            for (int i = 0; i < texts.Length; i++)
            {
                Text left = texts[i];
                if (!IsVisibleText(left))
                {
                    continue;
                }
                for (int j = i + 1; j < texts.Length; j++)
                {
                    Text right = texts[j];
                    if (!IsVisibleText(right) ||
                        left.transform.parent != right.transform.parent)
                    {
                        continue;
                    }

                    Rect leftRect = WorldRect(left.rectTransform);
                    Rect rightRect = WorldRect(right.rectTransform);
                    Rect intersection = Intersect(leftRect, rightRect);
                    if (intersection.width > 1f && intersection.height > 1f)
                    {
                        throw new InvalidOperationException(
                            context + " overlaps sibling texts '" +
                            left.text + "' and '" + right.text + "' at " +
                            Screen.width + "x" + Screen.height + ".");
                    }
                }
            }
        }

        public static void AssertInside(
            RectTransform child,
            RectTransform parent,
            string context)
        {
            if (child == null || parent == null)
            {
                throw new InvalidOperationException(
                    context + " has missing RectTransform references.");
            }

            Rect childRect = WorldRect(child);
            Rect parentRect = WorldRect(parent);
            if (childRect.xMin < parentRect.xMin - GeometryTolerance ||
                childRect.yMin < parentRect.yMin - GeometryTolerance ||
                childRect.xMax > parentRect.xMax + GeometryTolerance ||
                childRect.yMax > parentRect.yMax + GeometryTolerance)
            {
                throw new InvalidOperationException(
                    context + " escapes its parent at " + Screen.width +
                    "x" + Screen.height + ".");
            }
        }

        private static void AssertLongestWordFits(
            Text text,
            RectTransform rect,
            TextGenerationSettings settings,
            string context)
        {
            string[] words = text.text.Split(
                new[] { ' ', '\n', '\r', '\t', '|', '/' },
                StringSplitOptions.RemoveEmptyEntries);
            float availableWidth = rect.rect.width + GeometryTolerance;
            for (int i = 0; i < words.Length; i++)
            {
                float width = text.cachedTextGeneratorForLayout
                    .GetPreferredWidth(words[i], settings) /
                    Mathf.Max(0.01f, text.pixelsPerUnit);
                if (width > availableWidth)
                {
                    throw new InvalidOperationException(
                        context + " cannot fit the word '" + words[i] +
                        "' inside '" + HierarchyPath(text.transform) + "'.");
                }
            }
        }

        private static bool IsVisibleText(Text text)
        {
            return text != null &&
                text.gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(text.text) &&
                text.color.a > 0.02f;
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(
                corners[0].x,
                corners[0].y,
                corners[2].x,
                corners[2].y);
        }

        private static Rect Intersect(Rect left, Rect right)
        {
            float xMin = Mathf.Max(left.xMin, right.xMin);
            float yMin = Mathf.Max(left.yMin, right.yMin);
            float xMax = Mathf.Min(left.xMax, right.xMax);
            float yMax = Mathf.Min(left.yMax, right.yMax);
            return xMax > xMin && yMax > yMin
                ? Rect.MinMaxRect(xMin, yMin, xMax, yMax)
                : Rect.zero;
        }

        private static string HierarchyPath(Transform transform)
        {
            string path = transform != null ? transform.name : "<missing>";
            Transform current = transform?.parent;
            while (current != null)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }
            return path;
        }
    }
}
