using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    public sealed class CombatStageActorView : MonoBehaviour
    {
        public Image spriteImage;
        public Image feedbackImage;
        public Image selectionMarker;
        public CanvasGroup canvasGroup;
        public RectTransform visualAnchor;
        public string RuntimeId { get; private set; }
        public bool HasCoreReferences => spriteImage != null && feedbackImage != null && selectionMarker != null && canvasGroup != null && visualAnchor != null;
        public Vector3 FeedbackPosition => visualAnchor.TransformPoint(visualAnchor.rect.center);

        public void Apply(CombatantState actor, Sprite sprite, bool current)
        {
            RuntimeId = actor.RuntimeId;
            gameObject.SetActive(true);
            spriteImage.sprite = sprite; spriteImage.preserveAspect = true;
            spriteImage.color = Color.white;
            feedbackImage.sprite = sprite; feedbackImage.preserveAspect = true;
            selectionMarker.enabled = current;
            SetFrame(Color.clear, 0, 1, 0, actor.IsDefeated ? .45f : 1);
        }

        public void SetFrame(Color color, float opacity, float scale, float rotation, float alpha)
        {
            visualAnchor.localScale = Vector3.one * scale;
            visualAnchor.localRotation = Quaternion.Euler(0, 0, rotation);
            canvasGroup.alpha = alpha;
            feedbackImage.color = new Color(color.r, color.g, color.b, opacity);
        }
    }
}
