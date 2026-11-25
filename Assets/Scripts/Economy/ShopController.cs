using System;
using System.Collections.Generic;
using System.Collections;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Economy
{
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class ShopController : MonoBehaviour
    {
        private const string LocalizationTable = "UI_Shop";

        private static ShopController instance;
        private static int backInputConsumedFrame = -1;

        [Header("Scene-Driven UI")]
        [SerializeField] private ShopView sceneView;

        [Header("Services")]
        [SerializeField] private ShopService shopService;

        [Header("Panel Transitions")]
        [SerializeField] private bool usePanelTransitions = true;
        [SerializeField, Min(0f)] private float panelTransitionDuration = .2f;

        private readonly List<ShopStockButtonView> stockItems =
            new List<ShopStockButtonView>();
        private ShopDefinition activeShop;
        private ItemDefinition selectedItem;
        private ShopStockEntry selectedEntry => activeShop?.FindEntry(selectedItem?.ItemId);
        private int purchaseQuantity = 1;
        private string feedbackKey = string.Empty;
        private bool feedbackSuccess;
        private bool isOpen;
        private bool selling;
        private bool closing;
        private bool trading;
        private bool confirming;
        private string quotedItemId;
        private int quotedQuantity;
        private int quotedUnitPrice;
        private PanelTransitionCoordinator transitions;
        private PanelTransitionCoordinator rootTransitions;
        private readonly List<ItemDefinition> listedItems = new List<ItemDefinition>();

        public static bool IsOpen => instance != null && instance.isOpen;
        public static bool CanOpenFromInteraction =>
            instance != null &&
            instance.enabled &&
            instance.sceneView != null &&
            !instance.isOpen &&
            !CombatController.IsCombatActive &&
            !DialogueController.IsDialogueActive &&
            !GameMenuController.IsAnyOpen &&
            !CheatConsole.IsOpen &&
            !LoadingScreen.IsLoading &&
            !GameplayTimeCoordinator.IsPaused;
        public ShopView View => sceneView;
        public ShopDefinition ActiveShop => activeShop;
        public ShopService Service => shopService;
        public bool IsSelling => selling;
        public bool IsConfirming => confirming;
        public bool IsTransitioning => transitions?.IsTransitioning == true || rootTransitions?.IsTransitioning == true;
        private bool CanEdit => isOpen && !closing && !confirming && !IsTransitioning && !trading;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
            backInputConsumedFrame = -1;
        }

        public static bool TryOpen(ShopDefinition shop)
        {
            if (!CanOpenFromInteraction || shop == null)
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }
            return instance.OpenShop(shop);
        }

        public static bool TryHandleBackInput()
        {
            if (backInputConsumedFrame == Time.frameCount)
            {
                return true;
            }
            if (!IsOpen)
            {
                return false;
            }

            backInputConsumedFrame = Time.frameCount;
            if (!instance.IsTransitioning)
            {
                if (instance.confirming) instance.CancelTransaction();
                else instance.CloseShop();
            }
            return true;
        }

        public void Configure(
            ShopView configuredView,
            ShopService configuredService = null)
        {
            sceneView = configuredView;
            shopService = configuredService;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError(
                    "Gameplay contains more than one ShopController.",
                    this);
                enabled = false;
                return;
            }

            instance = this;
            sceneView ??= GetComponentInChildren<ShopView>(true);
            shopService ??= FindFirstObjectByType<ShopService>(
                FindObjectsInactive.Include);
            if (sceneView == null ||
                !sceneView.HasCoreReferences ||
                !sceneView.HasCommerceReferences ||
                shopService == null ||
                shopService.Inventory == null)
            {
                Debug.LogError(
                    "ShopController requires ShopView, ShopService and Inventory references.",
                    this);
                enabled = false;
                return;
            }

            BindInterface();
            transitions = new PanelTransitionCoordinator(this, () => usePanelTransitions,
                () => panelTransitionDuration, () => GameSettingsStore.ReduceMotion);
            rootTransitions = new PanelTransitionCoordinator(this, () => usePanelTransitions,
                () => panelTransitionDuration, () => GameSettingsStore.ReduceMotion);
            sceneView.stockItemTemplate.gameObject.SetActive(false);
            sceneView.SetVisibleImmediate(false);
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged +=
                HandleLocaleChanged;
            if (shopService != null)
            {
                shopService.Changed += HandleShopChanged;
                if (shopService.Inventory != null)
                {
                    shopService.Inventory.Changed += HandleShopChanged;
                }
            }
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -=
                HandleLocaleChanged;
            if (shopService != null)
            {
                shopService.Changed -= HandleShopChanged;
                if (shopService.Inventory != null)
                {
                    shopService.Inventory.Changed -= HandleShopChanged;
                }
            }
            StopAllCoroutines();
            transitions?.Dispose(); rootTransitions?.Dispose();
            FinishClose();
        }

        private void OnDestroy()
        {
            CursorStateCoordinator.Release(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (!isOpen)
            {
                return;
            }

            if (UIInputHints.CancelPressedThisFrame)
            {
                UIInputHints.ConsumeBackInput();
                TryHandleBackInput();
            }
        }

        public bool OpenShop(ShopDefinition shop)
        {
            if (!isActiveAndEnabled || closing || IsTransitioning) return false;
            if (shop == null)
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }
            if (!shop.IsValid(out string error))
            {
                Debug.LogError("Cannot open shop: " + error, shop);
                UIAudioService.Play(UISound.Error);
                return false;
            }
            if (isOpen && activeShop != shop)
            {
                UIAudioService.Play(UISound.Error);
                return false;
            }

            activeShop = shop;
            if (isOpen) return activeShop == shop;
            selectedItem = null;
            selling = confirming = false;
            purchaseQuantity = 1;
            feedbackKey = string.Empty;
            isOpen = true;
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            PanelTransitionCoordinator.SetVisibleImmediate(sceneView.confirmationPanel, false);
            PanelTransitionCoordinator.SetVisibleImmediate(sceneView.commercePanel, true);
            PanelTransitionCoordinator.SetVisibleImmediate(sceneView.rootGroup, false);
            RefreshAll(false);
            rootTransitions.SetVisible(sceneView.rootGroup, true);
            StartCoroutine(FocusAfterTransition(SelectFirstStockItem));
            UIAudioService.Play(UISound.Submit);
            return true;
        }

        public void CloseShop()
        {
            CloseShop(true);
        }

        public void IncreaseQuantity()
        {
            if (!CanEdit) return;
            int maximum = GetMaximumQuantity();
            if (maximum <= 0)
            {
                return;
            }

            purchaseQuantity = Mathf.Clamp(
                purchaseQuantity + 1,
                1,
                maximum);
            feedbackKey = string.Empty;
            RefreshDetails();
            UIAudioService.Play(UISound.Hover);
        }

        public void DecreaseQuantity()
        {
            if (!CanEdit) return;
            if (purchaseQuantity <= 1)
            {
                return;
            }

            purchaseQuantity--;
            feedbackKey = string.Empty;
            RefreshDetails();
            UIAudioService.Play(UISound.Hover);
        }

        public void PurchaseSelected()
        {
            if (!CanEdit || selectedItem == null || GetMaximumQuantity() < purchaseQuantity) return;
            quotedItemId = selectedItem.ItemId;
            quotedQuantity = purchaseQuantity;
            quotedUnitPrice = selling ? selectedItem.SalePrice : selectedItem.PurchasePrice;
            confirming = true;
            RefreshConfirmation();
            transitions.SetVisible(sceneView.commercePanel, false);
            transitions.SetVisible(sceneView.confirmationPanel, true);
            StartCoroutine(FocusAfterTransition(() => Select(sceneView.cancelButton)));
            UIAudioService.Play(UISound.Submit);
        }

        public void ConfirmTransaction()
        {
            if (!isOpen || !confirming || IsTransitioning || trading) return;
            ItemDefinition item = shopService.Inventory.FindDefinition(quotedItemId);
            bool valid = item != null && (selling ? item.SalePrice : item.PurchasePrice) == quotedUnitPrice &&
                GetMaximumQuantity() >= quotedQuantity;
            confirming = false;
            trading = true;
            ShopPurchaseResult result;
            try
            {
                result = !valid ? new ShopPurchaseResult { Failure = ShopPurchaseFailure.InvalidRequest } :
                    selling ? shopService.TrySell(activeShop, quotedItemId, quotedQuantity) :
                    shopService.TryPurchase(activeShop, quotedItemId, quotedQuantity);
            }
            finally { trading = false; }
            feedbackSuccess = result.Success;
            feedbackKey = result.Success
                ? selling ? "feedback.sold" : "feedback.purchased"
                : !valid ? "changed" : FailureKey(result.Failure);
            if (result.Success)
            {
                UIAudioService.Play(UISound.Submit);
            }
            else
            {
                UIAudioService.Play(UISound.Error);
            }

            purchaseQuantity = 1;
            RefreshAll(true);
            ReturnToCommerce();
        }

        public void CancelTransaction()
        {
            if (!isOpen || !confirming || IsTransitioning) return;
            confirming = false;
            RefreshAll(true);
            ReturnToCommerce();
            UIAudioService.Play(UISound.Back);
        }

        public void ShowBuyMode() => ChangeMode(false);
        public void ShowSellMode() => ChangeMode(true);

        private void ChangeMode(bool sell)
        {
            if (!CanEdit || selling == sell) return;
            selling = sell; selectedItem = null; purchaseQuantity = 1; feedbackKey = string.Empty;
            RefreshAll(false);
            sceneView.stockScrollRect.GetComponent<SettingsScrollView>().ResetToTop();
            Select(sell ? sceneView.sellModeButton : sceneView.buyModeButton);
            UIAudioService.Play(UISound.Submit);
        }

        private void ReturnToCommerce()
        {
            quotedItemId = null;
            transitions.SetVisible(sceneView.confirmationPanel, false);
            transitions.SetVisible(sceneView.commercePanel, true);
            StartCoroutine(FocusAfterTransition(() =>
            {
                if (sceneView.purchaseButton.IsInteractable() && sceneView.purchaseButton.gameObject.activeInHierarchy)
                    Select(sceneView.purchaseButton);
                else SelectFirstStockItem();
            }));
        }

        private void RefreshConfirmation()
        {
            var item = shopService.Inventory.FindDefinition(quotedItemId);
            sceneView.confirmationText.text = Localize(selling ? "confirm.sell" : "confirm.buy",
                selling ? "Sell {0} x{1} for {2} Bronze?" : "Buy {0} x{1} for {2} Bronze?",
                selling ? "Vendere {0} x{1} per {2} Bronzo?" : "Acquistare {0} x{1} per {2} Bronzo?",
                item?.DisplayName.Resolve() ?? quotedItemId, quotedQuantity, (long)quotedUnitPrice * quotedQuantity);
        }

        private IEnumerator FocusAfterTransition(Action focus)
        {
            while (IsTransitioning) yield return null;
            if (isOpen && !closing) focus();
        }

        private void BindInterface()
        {
            sceneView.closeButton.onClick.AddListener(CloseShop);
            sceneView.decreaseQuantityButton.onClick.AddListener(
                DecreaseQuantity);
            sceneView.increaseQuantityButton.onClick.AddListener(
                IncreaseQuantity);
            sceneView.purchaseButton.onClick.AddListener(PurchaseSelected);
            sceneView.buyModeButton.onClick.AddListener(ShowBuyMode);
            sceneView.sellModeButton.onClick.AddListener(ShowSellMode);
            sceneView.confirmButton.onClick.AddListener(ConfirmTransaction);
            sceneView.cancelButton.onClick.AddListener(CancelTransaction);
        }

        private void CloseShop(bool playSound)
        {
            if (!isOpen)
            {
                CursorStateCoordinator.Release(this);
                return;
            }

            if (closing) return;
            closing = true; confirming = false;
            transitions?.Dispose();
            rootTransitions.SetVisible(sceneView.rootGroup, false);
            StartCoroutine(FinishClosing());
            if (playSound) UIAudioService.Play(UISound.Back);
        }

        private IEnumerator FinishClosing()
        {
            while (rootTransitions.IsTransitioning) yield return null;
            FinishClose();
        }

        private void FinishClose()
        {
            isOpen = closing = confirming = false;
            activeShop = null;
            selectedItem = null;
            feedbackKey = string.Empty;
            ClearStockItems();
            sceneView?.SetVisibleImmediate(false);
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
        }

        private void RefreshAll(bool preserveSelection)
        {
            if (!isOpen || activeShop == null)
            {
                return;
            }

            string selectedItemId =
                preserveSelection ? selectedItem?.ItemId : null;
            string focusItemId = stockItems.Find(row => row != null &&
                EventSystem.current?.currentSelectedGameObject == row.Button.gameObject)?.ItemId;
            float scrollPosition = sceneView.stockScrollRect.verticalNormalizedPosition;
            sceneView.shopNameText.text =
                activeShop.DisplayName.Resolve();
            sceneView.shopDescriptionText.text =
                activeShop.Description.Resolve();
            sceneView.bronzeLabelText.text = Localize(
                "bronze",
                "Bronze",
                "Bronzo");
            sceneView.stockTitleText.text = selling ? Localize("bag", "Your goods", "La tua borsa") : Localize(
                "stock",
                "Available goods",
                "Merce disponibile");
            sceneView.closeButtonLabel.text = Localize("back", "Back", "Indietro");
            sceneView.buyModeLabel.text = Localize("mode.buy", "Buy", "Acquista");
            sceneView.sellModeLabel.text = Localize("mode.sell", "Sell", "Vendi");
            sceneView.buyModeButton.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Slate(sceneView), selling ? .25f : .8f);
            sceneView.sellModeButton.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Slate(sceneView), selling ? .8f : .25f);
            sceneView.confirmLabel.text = Localize("confirm", "Confirm", "Conferma");
            sceneView.cancelLabel.text = Localize("cancel", "Cancel", "Annulla");
            sceneView.emptyText.text = Localize("empty", "There are no goods here.", "Non ci sono oggetti da mostrare.");
            sceneView.ownedLabelText.text = Localize(
                "owned",
                "Owned",
                "Posseduti");
            sceneView.remainingLabelText.text = Localize(
                "remaining",
                "Shop stock",
                "Scorte negozio");
            sceneView.unitPriceLabelText.text = selling ? Localize("sell_price", "Sale price", "Prezzo di vendita") : Localize(
                "unit_price",
                "Unit price",
                "Prezzo unitario");
            sceneView.quantityLabelText.text = Localize(
                "quantity",
                "Quantity",
                "Quantit\u00e0");
            sceneView.decreaseQuantityLabel.text = "-";
            sceneView.increaseQuantityLabel.text = "+";
            sceneView.helpText.text = Localize(
                "help",
                "Bronze represents weighed fragments and tradable materials.",
                "Il Bronzo rappresenta frammenti pesati e materiali di scambio.");
            sceneView.bronzeValueText.text =
                shopService.Inventory.Bronze.ToString("N0");

            RebuildStock(selectedItemId);
            RefreshDetails();
            if (preserveSelection)
            {
                Canvas.ForceUpdateCanvases();
                sceneView.stockScrollRect.verticalNormalizedPosition = scrollPosition;
                if (!string.IsNullOrEmpty(focusItemId))
                {
                    var row = stockItems.Find(r => r.ItemId == focusItemId) ?? (stockItems.Count > 0 ? stockItems[0] : null);
                    if (row != null) Select(row.Button); else Select(sceneView.sellModeButton);
                }
                var focused = EventSystem.current?.currentSelectedGameObject;
                if (CanEdit && (focused == null || !focused.activeInHierarchy || focused.GetComponent<Selectable>()?.IsInteractable() == false))
                    SelectCurrentStockItem();
            }
        }

        private void RebuildStock(string selectedItemId)
        {
            ClearStockItems();
            listedItems.Clear();
            if (selling)
            {
                foreach (var owned in shopService.Inventory.Items)
                {
                    var item = shopService.Inventory.FindDefinition(owned.itemId);
                    if (item != null && owned.quantity > 0) listedItems.Add(item);
                }
            }
            else
            {
                foreach (var entry in activeShop.Stock)
                {
                    if (entry?.Item != null && (shopService.IsUnlocked(entry) || !entry.HideWhenLocked))
                        listedItems.Add(entry.Item);
                }
            }
            selectedItem = listedItems.Find(item => string.Equals(item.ItemId, selectedItemId, StringComparison.OrdinalIgnoreCase));
            selectedItem ??= listedItems.Count > 0 ? listedItems[0] : null;
            foreach (var item in listedItems)
            {
                ShopStockButtonView itemView = Instantiate(
                    sceneView.stockItemTemplate,
                    sceneView.stockContent);
                itemView.name = "Stock " + item.ItemId;
                itemView.SetItemId(item.ItemId);
                stockItems.Add(itemView);
            }
            sceneView.emptyText.gameObject.SetActive(stockItems.Count == 0);
            RefreshStockBindings();
            WireNavigation();
        }

        private void RefreshStockBindings()
        {
            for (int i = 0; i < stockItems.Count; i++)
            {
                ItemDefinition item = listedItems[i];
                ShopStockEntry entry = activeShop.FindEntry(item.ItemId);
                string availability = selling ? (item.IsSellable ? Localize("sellable_quantity", "{0} available", "{0} disponibili",
                    shopService.Inventory.GetQuantity(item.ItemId)) : Localize("not_sellable", "This good cannot be sold.", "Questo oggetto non pu\u00f2 essere venduto.")) :
                    ResolveAvailability(entry, shopService.IsUnlocked(entry));
                int price = selling ? item.SalePrice : item.PurchasePrice;
                stockItems[i].Bind(item.DisplayName.Resolve(), availability,
                    price >= 0 ? price.ToString("N0") + " " + Localize("bronze", "Bronze", "Bronzo") : string.Empty,
                    item.Icon, item == selectedItem, selling ? item.IsSellable : shopService.IsUnlocked(entry) &&
                    shopService.GetRemainingStock(activeShop, entry) > 0, () => SelectItem(item));
            }
        }

        private void SelectItem(ItemDefinition item)
        {
            if (!CanEdit || item == null) return;
            if (selectedItem == item)
            {
                RefreshDetails();
                return;
            }

            selectedItem = item;
            purchaseQuantity = 1;
            feedbackKey = string.Empty;
            RefreshStockBindings();
            RefreshDetails();
            sceneView.detailsScrollRect.GetComponent<SettingsScrollView>().ResetToTop();
        }

        private void RefreshDetails()
        {
            GameObject focusedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Selectable focused = focusedObject != null ? focusedObject.GetComponent<Selectable>() : null;
            if (selectedItem == null)
            {
                SetDetailsVisible(false);
                WireNavigation();
                return;
            }

            SetDetailsVisible(true);
            ItemDefinition item = selectedItem;
            bool unlocked = selling ? item.IsSellable : shopService.IsUnlocked(selectedEntry);
            int remaining = selling ? shopService.Inventory.GetQuantity(item.ItemId) :
                shopService.GetRemainingStock(activeShop, selectedEntry);
            int maximum = GetMaximumQuantity();
            if (maximum > 0)
            {
                purchaseQuantity = Mathf.Clamp(
                    purchaseQuantity,
                    1,
                    maximum);
            }
            else
            {
                purchaseQuantity = 1;
            }

            sceneView.detailIcon.sprite = item.Icon;
            sceneView.detailIcon.preserveAspect = true;
            sceneView.detailIcon.color = item.Icon != null
                ? Color.white
                : DiviniumUiPalette.NaturalAccent(sceneView);
            sceneView.detailNameText.text = item.DisplayName.Resolve();
            sceneView.detailCategoryText.text =
                ResolveCategory(item.Category) + " | " +
                ResolveRarity(item.Rarity);
            sceneView.detailDescriptionText.text =
                item.Description.Resolve();
            sceneView.ownedValueText.text =
                shopService.Inventory.GetQuantity(item.ItemId).ToString();
            sceneView.remainingValueText.text =
                selling || selectedEntry.IsLimited
                    ? remaining.ToString()
                    : Localize("unlimited", "Unlimited", "Illimitate");
            sceneView.unitPriceValueText.text =
                (selling ? item.IsSellable ? item.SalePrice.ToString("N0") : "-" : item.PurchasePrice.ToString("N0")) + " " +
                Localize("bronze", "Bronze", "Bronzo");
            sceneView.remainingLabelText.transform.parent.gameObject.SetActive(!selling);
            sceneView.quantityValueText.text = purchaseQuantity.ToString();

            long totalPrice =
                (long)Mathf.Max(0, selling ? item.SalePrice : item.PurchasePrice) * purchaseQuantity;
            sceneView.purchaseButtonLabel.text = Localize(
                selling ? "sell" : "purchase",
                selling ? "Sell - {0} Bronze" : "Purchase - {0} Bronze",
                selling ? "Vendi - {0} Bronzo" : "Acquista - {0} Bronzo",
                totalPrice);
            sceneView.decreaseQuantityButton.interactable =
                unlocked && maximum > 0 && purchaseQuantity > 1;
            sceneView.increaseQuantityButton.interactable =
                unlocked && maximum > purchaseQuantity;
            sceneView.purchaseButton.interactable =
                unlocked && maximum > 0 && remaining > 0;
            RefreshFeedback(unlocked, remaining);
            WireNavigation();
            if (CanEdit && focused != null && focused.transform.IsChildOf(sceneView.commercePanel.transform) &&
                (!focused.IsActive() || !focused.IsInteractable()))
            {
                if (sceneView.purchaseButton.interactable) Select(sceneView.purchaseButton);
                else SelectCurrentStockItem();
            }
        }

        private void RefreshFeedback(bool unlocked, int remaining)
        {
            if (!string.IsNullOrEmpty(feedbackKey))
            {
                sceneView.feedbackText.text = feedbackKey == "feedback.sold"
                    ? Localize(feedbackKey, "Sale completed.", "Vendita completata.") : feedbackKey == "feedback.purchased"
                    ? Localize(
                        feedbackKey,
                        "Purchase completed.",
                        "Acquisto completato.")
                    : LocalizeFailure(feedbackKey);
                sceneView.feedbackText.color = feedbackSuccess
                    ? DiviniumUiPalette.NaturalAccent(sceneView)
                    : new Color(0.86f, 0.34f, 0.29f, 1f);
                return;
            }

            feedbackSuccess = false;
            sceneView.feedbackText.color =
                DiviniumUiPalette.InactiveText(sceneView);
            if (!unlocked)
            {
                sceneView.feedbackText.text = selling ? Localize("not_sellable", "This good cannot be sold.", "Questo oggetto non pu\u00f2 essere venduto.") : Localize(
                    "locked",
                    "This good is not available yet.",
                    "Questa merce non \u00e8 ancora disponibile.");
            }
            else if (remaining <= 0)
            {
                sceneView.feedbackText.text = Localize(
                    "out_of_stock",
                    "This good is sold out.",
                    "Questa merce \u00e8 esaurita.");
            }
            else if (GetMaximumQuantity() <= 0)
            {
                sceneView.feedbackText.text =
                    selling ? Localize("bronze_full", "You cannot carry any more Bronze.", "Hai raggiunto il limite di Bronzo.") :
                    shopService.Inventory.GetRemainingCapacity(selectedItem.ItemId) <= 0
                        ? Localize(
                            "inventory_full",
                            "You cannot carry any more of this good.",
                            "Non puoi trasportare altre unita di questa merce.")
                        : Localize(
                            "insufficient_bronze",
                            "Not enough Bronze.",
                            "Bronzo insufficiente.");
            }
            else
            {
                sceneView.feedbackText.text = string.Empty;
            }
        }

        private int GetMaximumQuantity()
        {
            return selling ? shopService.GetMaximumSellableQuantity(selectedItem?.ItemId) : selectedEntry != null
                ? shopService.GetMaximumPurchasableQuantity(
                    activeShop,
                    selectedEntry)
                : 0;
        }

        private string ResolveAvailability(
            ShopStockEntry entry,
            bool unlocked)
        {
            if (!unlocked)
            {
                return Localize("locked_short", "Locked", "Bloccato");
            }

            int remaining = shopService.GetRemainingStock(
                activeShop,
                entry);
            if (remaining <= 0)
            {
                return Localize(
                    "out_of_stock_short",
                    "Sold out",
                    "Esaurito");
            }
            return entry.IsLimited
                ? Localize(
                    "remaining_short",
                    "{0} remaining",
                    "{0} rimasti",
                    remaining)
                : Localize("common_stock", "Common stock", "Scorta comune");
        }

        private string ResolveCategory(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Talisman:
                    return Localize(
                        "category.talisman",
                        "Talisman",
                        "Talismano");
                case ItemCategory.KeyItem:
                    return Localize(
                        "category.key_item",
                        "Key item",
                        "Oggetto chiave");
                default:
                    return Localize(
                        "category.consumable",
                        "Consumable",
                        "Consumabile");
            }
        }

        private string ResolveRarity(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Unique:
                    return Localize("rarity.unique", "Unique", "Unico");
                case ItemRarity.Rare:
                    return Localize("rarity.rare", "Rare", "Raro");
                default:
                    return Localize("rarity.common", "Common", "Comune");
            }
        }

        private string FailureKey(ShopPurchaseFailure failure)
        {
            switch (failure)
            {
                case ShopPurchaseFailure.Locked:
                    return "locked";
                case ShopPurchaseFailure.NotPurchasable:
                    return "not_purchasable";
                case ShopPurchaseFailure.OutOfStock:
                    return "out_of_stock";
                case ShopPurchaseFailure.InventoryFull:
                    return "inventory_full";
                case ShopPurchaseFailure.InsufficientBronze:
                    return "insufficient_bronze";
                case ShopPurchaseFailure.NotSellable:
                    return "not_sellable";
                case ShopPurchaseFailure.BronzeFull:
                    return "bronze_full";
                case ShopPurchaseFailure.InsufficientItems:
                    return "changed";
                default:
                    return "invalid_request";
            }
        }

        private string LocalizeFailure(string key)
        {
            switch (key)
            {
                case "locked":
                    return Localize(
                        key,
                        "This good is not available yet.",
                        "Questa merce non \u00e8 ancora disponibile.");
                case "not_purchasable":
                    return Localize(
                        key,
                        "This good cannot be purchased.",
                        "Questa merce non pu\u00f2 essere acquistata.");
                case "out_of_stock":
                    return Localize(
                        key,
                        "This good is sold out.",
                        "Questa merce \u00e8 esaurita.");
                case "inventory_full":
                    return Localize(
                        key,
                        "You cannot carry any more of this good.",
                        "Non puoi trasportare altre unita di questa merce.");
                case "insufficient_bronze":
                    return Localize(
                        key,
                        "Not enough Bronze.",
                        "Bronzo insufficiente.");
                case "not_sellable":
                    return Localize(key, "This good cannot be sold.", "Questo oggetto non pu\u00f2 essere venduto.");
                case "bronze_full":
                    return Localize(key, "You cannot carry any more Bronze.", "Hai raggiunto il limite di Bronzo.");
                case "changed":
                    return Localize(key, "The goods or price have changed. Check the transaction again.",
                        "Gli oggetti o il prezzo sono cambiati. Ricontrolla la transazione.");
                default:
                    return Localize(
                        key,
                        "The purchase could not be completed.",
                        "Impossibile completare l'acquisto.");
            }
        }

        private void ClearStockItems()
        {
            for (int i = 0; i < stockItems.Count; i++)
            {
                if (stockItems[i] != null)
                {
                    stockItems[i].gameObject.SetActive(false);
                    Destroy(stockItems[i].gameObject);
                }
            }
            stockItems.Clear();
        }

        private void SetDetailsVisible(bool visible)
        {
            sceneView.detailsScrollRect.gameObject.SetActive(visible);
            sceneView.detailsContent.SetActive(visible);
            sceneView.quantityRoot.SetActive(visible);
            sceneView.feedbackText.text = string.Empty;
            if (!visible)
            {
                sceneView.decreaseQuantityButton.interactable = sceneView.increaseQuantityButton.interactable = false;
                sceneView.purchaseButton.interactable = false;
            }
            sceneView.detailIcon.gameObject.SetActive(visible);
            sceneView.detailNameText.gameObject.SetActive(visible);
            sceneView.detailCategoryText.gameObject.SetActive(visible);
            sceneView.detailDescriptionText.gameObject.SetActive(visible);
            sceneView.ownedValueText.gameObject.SetActive(visible);
            sceneView.remainingValueText.gameObject.SetActive(visible);
            sceneView.unitPriceValueText.gameObject.SetActive(visible);
            sceneView.purchaseButton.gameObject.SetActive(visible);
        }

        private void SelectFirstStockItem()
        {
            if (stockItems.Count > 0)
            {
                Select(stockItems[0].Button);
            }
            else
            {
                Select(sceneView.closeButton);
            }
        }

        private void SelectCurrentStockItem()
        {
            var row = stockItems.Find(item => item.ItemId == selectedItem?.ItemId);
            if (row != null) Select(row.Button);
            else SelectFirstStockItem();
        }

        private void WireNavigation()
        {
            Selectable first = stockItems.Count > 0 ? stockItems[0].Button : sceneView.closeButton;
            Selectable quantity = sceneView.decreaseQuantityButton.interactable ? sceneView.decreaseQuantityButton :
                sceneView.increaseQuantityButton.interactable ? sceneView.increaseQuantityButton :
                sceneView.purchaseButton.interactable ? sceneView.purchaseButton : sceneView.closeButton;
            Link(sceneView.buyModeButton, sceneView.sellModeButton, sceneView.sellModeButton, sceneView.closeButton, first);
            Link(sceneView.sellModeButton, sceneView.buyModeButton, sceneView.buyModeButton, sceneView.closeButton, first);
            for (int i = 0; i < stockItems.Count; i++)
                Link(stockItems[i].Button, null, quantity, i == 0 ? selling ? sceneView.sellModeButton : sceneView.buyModeButton : stockItems[i - 1].Button,
                    i + 1 < stockItems.Count ? stockItems[i + 1].Button : sceneView.closeButton);
            Selectable currentRow = stockItems.Find(row => row.ItemId == selectedItem?.ItemId)?.Button ?? first;
            Link(sceneView.decreaseQuantityButton, currentRow, sceneView.increaseQuantityButton.interactable ? sceneView.increaseQuantityButton : sceneView.purchaseButton,
                sceneView.sellModeButton, sceneView.purchaseButton);
            Link(sceneView.increaseQuantityButton, sceneView.decreaseQuantityButton.interactable ? sceneView.decreaseQuantityButton : currentRow,
                currentRow, sceneView.sellModeButton, sceneView.purchaseButton);
            Link(sceneView.purchaseButton, currentRow, sceneView.closeButton, quantity == sceneView.purchaseButton ? currentRow : quantity, sceneView.closeButton);
            Link(sceneView.closeButton, currentRow, currentRow, sceneView.purchaseButton.interactable ? sceneView.purchaseButton : currentRow, sceneView.buyModeButton);
            Link(sceneView.confirmButton, sceneView.cancelButton, sceneView.cancelButton, sceneView.cancelButton, sceneView.cancelButton);
            Link(sceneView.cancelButton, sceneView.confirmButton, sceneView.confirmButton, sceneView.confirmButton, sceneView.confirmButton);
        }

        private static void Link(Selectable control, Selectable left, Selectable right, Selectable up, Selectable down)
        {
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                selectOnUp = up, selectOnDown = down };
        }

        private static void Select(Selectable selectable)
        {
            if (selectable == null || !selectable.IsInteractable())
            {
                return;
            }
            EventSystem.current?.SetSelectedGameObject(
                selectable.gameObject);
        }

        private void HandleLocaleChanged(Locale locale)
        {
            if (isOpen)
            {
                if (confirming)
                {
                    sceneView.confirmLabel.text = Localize("confirm", "Confirm", "Conferma");
                    sceneView.cancelLabel.text = Localize("cancel", "Cancel", "Annulla");
                    RefreshConfirmation();
                }
                else if (!closing) RefreshAll(true);
            }
        }

        private void HandleShopChanged()
        {
            if (isOpen && !trading && !confirming && !closing)
            {
                RefreshAll(true);
            }
        }

        private string Localize(
            string entryKey,
            string englishFallback,
            string italianFallback,
            params object[] arguments)
        {
            string value = string.Empty;
            try
            {
                value =
                    LocalizationSettings.StringDatabase.GetLocalizedString(
                        LocalizationTable,
                        entryKey,
                        LocalizationSettings.SelectedLocale);
            }
            catch (Exception)
            {
                // Saved-language fallbacks cover Localization startup.
            }

            if (string.IsNullOrWhiteSpace(value) ||
                value.StartsWith(
                    "No translation found for",
                    StringComparison.Ordinal))
            {
                string localeCode =
                    LocalizationSettings.SelectedLocale != null
                        ? LocalizationSettings.SelectedLocale.Identifier.Code
                        : PlayerPrefs.GetString(
                            "divinium.language",
                            "en");
                value = localeCode.StartsWith(
                    "it",
                    StringComparison.OrdinalIgnoreCase)
                    ? italianFallback
                    : englishFallback;
            }

            return arguments != null && arguments.Length > 0
                ? string.Format(value, arguments)
                : value;
        }
    }
}
