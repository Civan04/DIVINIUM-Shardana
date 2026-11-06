using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameOverView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject root;
        public Canvas canvas;
        public CanvasGroup rootGroup;

        [Header("Content")]
        public Text titleText;
        public Text bodyText;
        public Text checkpointLabelText;
        public Text checkpointNameText;
        public Text lastSaveLabelText;
        public Text lastSaveNameText;

        [Header("Actions")]
        public Button retryCheckpointButton;
        public Text retryCheckpointLabel;
        public Button loadLastSaveButton;
        public Text loadLastSaveLabel;
        public Button mainMenuButton;
        public Text mainMenuLabel;

        public bool HasCoreReferences =>
            root != null &&
            canvas != null &&
            rootGroup != null &&
            titleText != null &&
            bodyText != null &&
            checkpointLabelText != null &&
            checkpointNameText != null &&
            retryCheckpointButton != null &&
            retryCheckpointLabel != null &&
            loadLastSaveButton != null &&
            loadLastSaveLabel != null &&
            mainMenuButton != null &&
            mainMenuLabel != null;

        public void SetVisibleImmediate(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
        }

        public void SetActionsInteractable(bool interactable)
        {
            if (retryCheckpointButton != null)
            {
                retryCheckpointButton.interactable = interactable;
            }
            if (loadLastSaveButton != null)
            {
                loadLastSaveButton.interactable = interactable;
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.interactable = interactable;
            }
        }
    }
}
