using System;
using DiviniumShardana.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class DialogueChoiceButtonView : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Text label;
        [SerializeField] private Image background;

        private Action<int> choose;
        private Action<int> preview;
        private int choiceIndex;
        private bool wired;

        public Button Button => button;
        public Text Label => label;
        public Image Background => background;
        public bool HasCoreReferences => button != null && label != null && background != null;

        private void Awake()
        {
            Wire();
        }

        public void Configure(Button configuredButton, Text configuredLabel, Image configuredBackground)
        {
            button = configuredButton;
            label = configuredLabel;
            background = configuredBackground;
        }

        public void Bind(int index, string text, Action<int> chooseAction, Action<int> previewAction)
        {
            Wire();
            choiceIndex = index;
            choose = chooseAction;
            preview = previewAction;
            label.text = text;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            choose = null;
            preview = null;
            gameObject.SetActive(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            UIAudioService.Play(UISound.Hover);
            preview?.Invoke(choiceIndex);
        }

        public void OnSelect(BaseEventData eventData)
        {
            UIAudioService.Play(UISound.Hover);
            preview?.Invoke(choiceIndex);
        }

        private void Wire()
        {
            if (wired || button == null)
            {
                return;
            }
            wired = true;
            button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            UIAudioService.Play(UISound.Submit);
            choose?.Invoke(choiceIndex);
        }
    }
}
