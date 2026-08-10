using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ScrollRect))]
    public sealed class SettingsScrollView : MonoBehaviour
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField, Min(0f)] private float selectionPadding = 8f;

        private GameObject lastSelected;

        public ScrollRect ScrollRect => scrollRect;
        public RectTransform Viewport => viewport;
        public RectTransform Content => content;

        public void Configure(
            ScrollRect configuredScrollRect,
            RectTransform configuredViewport,
            RectTransform configuredContent)
        {
            scrollRect = configuredScrollRect;
            viewport = configuredViewport;
            content = configuredContent;
            EnsureWheelRaycastSurface();
        }

        public void EnsureVisible(Selectable selectable)
        {
            if (selectable != null)
            {
                EnsureVisible(selectable.transform as RectTransform);
            }
        }

        public void ResetToTop()
        {
            ResolveReferences();
            if (scrollRect == null || viewport == null || content == null)
            {
                return;
            }

            content.anchorMin = new Vector2(content.anchorMin.x, 1f);
            content.anchorMax = new Vector2(content.anchorMax.x, 1f);
            content.pivot = new Vector2(content.pivot.x, 1f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Canvas.ForceUpdateCanvases();
            scrollRect.StopMovement();
            content.anchoredPosition = new Vector2(
                content.anchoredPosition.x,
                0f);
            if (content.rect.height > viewport.rect.height)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
            lastSelected = null;
        }

        public void EnsureVisible(RectTransform target)
        {
            ResolveReferences();
            if (target == null || viewport == null || content == null ||
                !target.IsChildOf(content))
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            if (content.rect.height <= viewport.rect.height)
            {
                content.anchoredPosition = new Vector2(
                    content.anchoredPosition.x,
                    0f);
                return;
            }

            Bounds targetBounds = RectTransformUtility
                .CalculateRelativeRectTransformBounds(viewport, target);
            Rect visibleRect = viewport.rect;
            Vector2 position = content.anchoredPosition;

            float topLimit = visibleRect.yMax - selectionPadding;
            float bottomLimit = visibleRect.yMin + selectionPadding;
            if (targetBounds.max.y > topLimit)
            {
                position.y -= targetBounds.max.y - topLimit;
            }
            else if (targetBounds.min.y < bottomLimit)
            {
                position.y += bottomLimit - targetBounds.min.y;
            }

            float maximumOffset = Mathf.Max(
                0f,
                content.rect.height - viewport.rect.height);
            position.y = Mathf.Clamp(position.y, 0f, maximumOffset);
            scrollRect.StopMovement();
            content.anchoredPosition = position;
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            lastSelected = null;
        }

        private void LateUpdate()
        {
            EventSystem eventSystem = EventSystem.current;
            GameObject selected = eventSystem != null
                ? eventSystem.currentSelectedGameObject
                : null;
            if (selected == null || selected == lastSelected)
            {
                return;
            }

            lastSelected = selected;
            RectTransform selectedRect = selected.transform as RectTransform;
            if (content == null || selectedRect == null ||
                !selectedRect.IsChildOf(content))
            {
                return;
            }

            EnsureVisible(selectedRect);
        }

        private void OnValidate()
        {
            ResolveReferences();
        }

        private void ResolveReferences()
        {
            if (scrollRect == null)
            {
                scrollRect = GetComponent<ScrollRect>();
            }
            if (scrollRect == null)
            {
                return;
            }

            viewport ??= scrollRect.viewport;
            content ??= scrollRect.content;
            EnsureWheelRaycastSurface();
        }

        private void EnsureWheelRaycastSurface()
        {
            Graphic viewportGraphic = viewport != null
                ? viewport.GetComponent<Graphic>()
                : null;
            if (viewportGraphic != null)
            {
                viewportGraphic.raycastTarget = true;
            }
        }
    }
}
