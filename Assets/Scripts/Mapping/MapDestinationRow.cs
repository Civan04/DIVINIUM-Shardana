using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Mapping
{
    public sealed class MapDestinationRow : MonoBehaviour, ISelectHandler
    {
        public Image icon;
        public Text label;
        public void OnSelect(BaseEventData data)
        {
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.viewport == null || scroll.content == null) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, transform);
            var viewport = scroll.viewport.rect;
            float offset = bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y :
                bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y : 0;
            scroll.content.anchoredPosition += new Vector2(0, offset);
        }
    }
}
