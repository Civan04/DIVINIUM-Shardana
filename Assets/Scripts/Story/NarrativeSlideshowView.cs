using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class NarrativeSlideshowView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject root;
        public Canvas canvas;
        public CanvasGroup rootGroup;
        public CanvasGroup slideGroup;

        [Header("Slide")]
        public Image backgroundImage;
        public Text chapterText;
        public Text titleText;
        public Text bodyText;
        public Text progressText;

        [Header("Actions")]
        public Button continueButton;
        public Text continueLabel;
        public Button skipButton;
        public Text skipLabel;

        public bool HasCoreReferences =>
            root != null &&
            canvas != null &&
            rootGroup != null &&
            slideGroup != null &&
            backgroundImage != null &&
            chapterText != null &&
            titleText != null &&
            bodyText != null &&
            progressText != null &&
            continueButton != null &&
            continueLabel != null &&
            skipButton != null &&
            skipLabel != null;

        public void SetVisibleImmediate(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
            if (rootGroup != null)
            {
                rootGroup.alpha = visible ? 1f : 0f;
                rootGroup.interactable = visible;
                rootGroup.blocksRaycasts = visible;
            }
        }
    }
}
