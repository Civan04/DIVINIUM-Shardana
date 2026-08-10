using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LayoutElement))]
    public sealed class SettingsRowLayout : MonoBehaviour
    {
        public const float DefaultHeight = 60f;

        [SerializeField, Min(1f)] private float rowHeight = DefaultHeight;
        [SerializeField] private LayoutElement layoutElement;

        public float RowHeight => rowHeight;
        public LayoutElement LayoutElement => layoutElement;

        public void Configure(float height)
        {
            rowHeight = Mathf.Max(1f, height);
            ApplyHeight();
        }

        private void Reset()
        {
            ResolveReferences();
            ApplyHeight();
        }

        private void Awake()
        {
            ResolveReferences();
            ApplyHeight();
        }

        private void OnValidate()
        {
            ResolveReferences();
            ApplyHeight();
        }

        private void ResolveReferences()
        {
            if (layoutElement == null)
            {
                layoutElement = GetComponent<LayoutElement>();
            }
        }

        private void ApplyHeight()
        {
            if (layoutElement == null)
            {
                return;
            }

            rowHeight = Mathf.Max(1f, rowHeight);
            layoutElement.minHeight = rowHeight;
            layoutElement.preferredHeight = rowHeight;
            layoutElement.flexibleHeight = 0f;
            layoutElement.flexibleWidth = 1f;
        }
    }
}
