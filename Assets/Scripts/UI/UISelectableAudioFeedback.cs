using DiviniumShardana.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Selectable))]
    public sealed class UISelectableAudioFeedback : MonoBehaviour,
        IPointerEnterHandler,
        ISelectHandler
    {
        [SerializeField] private bool playOnPointerEnter = true;
        [SerializeField] private bool playOnSelect = true;

        private Selectable selectable;
        private int lastPlayFrame = -1;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (playOnPointerEnter)
            {
                PlayHover();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (playOnSelect)
            {
                PlayHover();
            }
        }

        private void PlayHover()
        {
            if (lastPlayFrame == Time.frameCount)
            {
                return;
            }
            if (selectable == null)
            {
                selectable = GetComponent<Selectable>();
            }
            if (selectable == null || !selectable.IsInteractable())
            {
                return;
            }

            lastPlayFrame = Time.frameCount;
            UIAudioService.Play(UISound.Hover);
        }
    }
}
