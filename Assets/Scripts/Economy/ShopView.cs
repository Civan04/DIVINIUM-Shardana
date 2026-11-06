using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Economy
{
    [DisallowMultipleComponent]
    public sealed class ShopView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject root;
        public Text shopNameText;
        public Text shopDescriptionText;
        public Text bronzeLabelText;
        public Text bronzeValueText;
        public Button closeButton;
        public Text closeButtonLabel;

        [Header("Stock")]
        public Text stockTitleText;
        public ScrollRect stockScrollRect;
        public RectTransform stockContent;
        public ShopStockButtonView stockItemTemplate;

        [Header("Details")]
        public Image detailIcon;
        public Text detailNameText;
        public Text detailCategoryText;
        public Text detailDescriptionText;
        public Text ownedLabelText;
        public Text ownedValueText;
        public Text remainingLabelText;
        public Text remainingValueText;
        public Text unitPriceLabelText;
        public Text unitPriceValueText;

        [Header("Purchase")]
        public Text quantityLabelText;
        public Button decreaseQuantityButton;
        public Text decreaseQuantityLabel;
        public Text quantityValueText;
        public Button increaseQuantityButton;
        public Text increaseQuantityLabel;
        public Button purchaseButton;
        public Text purchaseButtonLabel;
        public Text feedbackText;
        public Text helpText;

        [Header("Commerce Presentation")]
        public CanvasGroup rootGroup;
        public CanvasGroup commercePanel;
        public Button buyModeButton;
        public Text buyModeLabel;
        public Button sellModeButton;
        public Text sellModeLabel;
        public ScrollRect detailsScrollRect;
        public GameObject detailsContent;
        public Text emptyText;
        public GameObject quantityRoot;

        [Header("Transaction Confirmation")]
        public CanvasGroup confirmationPanel;
        public Text confirmationText;
        public Button confirmButton;
        public Text confirmLabel;
        public Button cancelButton;
        public Text cancelLabel;

        public bool HasCommerceReferences => rootGroup != null && commercePanel != null &&
            buyModeButton != null && buyModeLabel != null && sellModeButton != null && sellModeLabel != null &&
            detailsScrollRect != null && detailsContent != null && emptyText != null && quantityRoot != null &&
            confirmationPanel != null && confirmationText != null && confirmButton != null && confirmLabel != null &&
            cancelButton != null && cancelLabel != null;

        public bool HasCoreReferences =>
            root != null &&
            shopNameText != null &&
            shopDescriptionText != null &&
            bronzeLabelText != null &&
            bronzeValueText != null &&
            closeButton != null &&
            closeButtonLabel != null &&
            stockTitleText != null &&
            stockScrollRect != null &&
            stockContent != null &&
            stockItemTemplate != null &&
            stockItemTemplate.HasCoreReferences &&
            detailIcon != null &&
            detailNameText != null &&
            detailCategoryText != null &&
            detailDescriptionText != null &&
            ownedLabelText != null &&
            ownedValueText != null &&
            remainingLabelText != null &&
            remainingValueText != null &&
            unitPriceLabelText != null &&
            unitPriceValueText != null &&
            quantityLabelText != null &&
            decreaseQuantityButton != null &&
            decreaseQuantityLabel != null &&
            quantityValueText != null &&
            increaseQuantityButton != null &&
            increaseQuantityLabel != null &&
            purchaseButton != null &&
            purchaseButtonLabel != null &&
            feedbackText != null &&
            helpText != null;

        public void SetVisibleImmediate(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
        }
    }
}
