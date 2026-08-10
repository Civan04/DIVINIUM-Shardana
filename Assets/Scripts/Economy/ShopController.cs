using System;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Inventory;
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

        private readonly List<ShopStockButtonView> stockItems =
            new List<ShopStockButtonView>();
        private ShopDefinition activeShop;
        private ShopStockEntry selectedEntry;
        private int purchaseQuantity = 1;
        private string feedbackKey = string.Empty;
        private bool feedbackSuccess;
        private bool isOpen;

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
            instance.CloseShop();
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
            CloseShop(false);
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

            bool keyboardBack = Keyboard.current != null &&
                Keyboard.current.escapeKey.wasPressedThisFrame;
            bool controllerBack = Gamepad.current != null &&
                Gamepad.current.buttonEast.wasPressedThisFrame;
            if (keyboardBack || controllerBack)
            {
                TryHandleBackInput();
            }
        }

        public bool OpenShop(ShopDefinition shop)
        {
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
            selectedEntry = null;
            purchaseQuantity = 1;
            feedbackKey = string.Empty;
            isOpen = true;
            GameplayTimeCoordinator.Pause(this);
            CursorStateCoordinator.RequestVisible(this);
            sceneView.SetVisibleImmediate(true);
            RefreshAll(false);
            SelectFirstStockItem();
            UIAudioService.Play(UISound.Submit);
            return true;
        }

        public void CloseShop()
        {
            CloseShop(true);
        }

        public void IncreaseQuantity()
        {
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
            if (!isOpen || activeShop == null || selectedEntry?.Item == null)
            {
                return;
            }

            ShopPurchaseResult result = shopService.TryPurchase(
                activeShop,
                selectedEntry.Item.ItemId,
                purchaseQuantity);
            feedbackSuccess = result.Success;
            feedbackKey = result.Success
                ? "feedback.purchased"
                : FailureKey(result.Failure);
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
        }

        private void BindInterface()
        {
            sceneView.closeButton.onClick.AddListener(CloseShop);
            sceneView.decreaseQuantityButton.onClick.AddListener(
                DecreaseQuantity);
            sceneView.increaseQuantityButton.onClick.AddListener(
                IncreaseQuantity);
            sceneView.purchaseButton.onClick.AddListener(PurchaseSelected);
        }

        private void CloseShop(bool playSound)
        {
            if (!isOpen)
            {
                CursorStateCoordinator.Release(this);
                return;
            }

            isOpen = false;
            activeShop = null;
            selectedEntry = null;
            feedbackKey = string.Empty;
            ClearStockItems();
            sceneView?.SetVisibleImmediate(false);
            GameplayTimeCoordinator.Resume(this);
            CursorStateCoordinator.Release(this);
            if (playSound)
            {
                UIAudioService.Play(UISound.Back);
            }
        }

        private void RefreshAll(bool preserveSelection)
        {
            if (!isOpen || activeShop == null)
            {
                return;
            }

            string selectedItemId =
                preserveSelection ? selectedEntry?.Item?.ItemId : null;
            sceneView.shopNameText.text =
                activeShop.DisplayName.Resolve();
            sceneView.shopDescriptionText.text =
                activeShop.Description.Resolve();
            sceneView.bronzeLabelText.text = Localize(
                "bronze",
                "Bronze",
                "Bronzo");
            sceneView.stockTitleText.text = Localize(
                "stock",
                "Available goods",
                "Merce disponibile");
            sceneView.closeButtonLabel.text = "X";
            sceneView.ownedLabelText.text = Localize(
                "owned",
                "Owned",
                "Posseduti");
            sceneView.remainingLabelText.text = Localize(
                "remaining",
                "Shop stock",
                "Scorte negozio");
            sceneView.unitPriceLabelText.text = Localize(
                "unit_price",
                "Unit price",
                "Prezzo unitario");
            sceneView.quantityLabelText.text = Localize(
                "quantity",
                "Quantity",
                "Quantita");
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
        }

        private void RebuildStock(string selectedItemId)
        {
            ClearStockItems();
            ShopStockEntry firstVisible = null;
            for (int i = 0; i < activeShop.Stock.Count; i++)
            {
                ShopStockEntry entry = activeShop.Stock[i];
                if (entry?.Item == null)
                {
                    continue;
                }

                bool unlocked = shopService.IsUnlocked(entry);
                if (!unlocked && entry.HideWhenLocked)
                {
                    continue;
                }

                firstVisible ??= entry;
                if (!string.IsNullOrEmpty(selectedItemId) &&
                    string.Equals(
                        selectedItemId,
                        entry.Item.ItemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    selectedEntry = entry;
                }

                ShopStockEntry boundEntry = entry;
                ShopStockButtonView itemView = Instantiate(
                    sceneView.stockItemTemplate,
                    sceneView.stockContent);
                itemView.name = "Stock " + entry.Item.ItemId;
                itemView.Bind(
                    entry.Item.DisplayName.Resolve(),
                    ResolveAvailability(entry, unlocked),
                    ResolvePrice(entry),
                    entry.Item.Icon,
                    entry == selectedEntry,
                    unlocked &&
                    shopService.GetRemainingStock(activeShop, entry) > 0,
                    () => SelectEntry(boundEntry));
                stockItems.Add(itemView);
            }

            selectedEntry ??= firstVisible;
            RefreshStockBindings();
        }

        private void RefreshStockBindings()
        {
            for (int i = 0; i < stockItems.Count; i++)
            {
                ShopStockEntry entry = FindEntryForView(stockItems[i]);
                if (entry != null)
                {
                    stockItems[i].Bind(
                        entry.Item.DisplayName.Resolve(),
                        ResolveAvailability(
                            entry,
                            shopService.IsUnlocked(entry)),
                        ResolvePrice(entry),
                        entry.Item.Icon,
                        entry == selectedEntry,
                        shopService.IsUnlocked(entry) &&
                        shopService.GetRemainingStock(activeShop, entry) > 0,
                        () => SelectEntry(entry));
                }
            }
        }

        private ShopStockEntry FindEntryForView(
            ShopStockButtonView itemView)
        {
            if (itemView == null || activeShop == null)
            {
                return null;
            }

            string prefix = "Stock ";
            return itemView.name.StartsWith(prefix, StringComparison.Ordinal)
                ? activeShop.FindEntry(itemView.name.Substring(prefix.Length))
                : null;
        }

        private void SelectEntry(ShopStockEntry entry)
        {
            if (entry?.Item == null)
            {
                return;
            }
            if (selectedEntry == entry)
            {
                RefreshDetails();
                return;
            }

            selectedEntry = entry;
            purchaseQuantity = 1;
            feedbackKey = string.Empty;
            RefreshStockBindings();
            RefreshDetails();
            SelectStockButton(entry.Item.ItemId);
        }

        private void RefreshDetails()
        {
            if (selectedEntry?.Item == null)
            {
                SetDetailsVisible(false);
                return;
            }

            SetDetailsVisible(true);
            ItemDefinition item = selectedEntry.Item;
            bool unlocked = shopService.IsUnlocked(selectedEntry);
            int remaining = shopService.GetRemainingStock(
                activeShop,
                selectedEntry);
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
                selectedEntry.IsLimited
                    ? remaining.ToString()
                    : Localize("unlimited", "Unlimited", "Illimitate");
            sceneView.unitPriceValueText.text =
                item.PurchasePrice.ToString("N0") + " " +
                Localize("bronze", "Bronze", "Bronzo");
            sceneView.quantityValueText.text = purchaseQuantity.ToString();

            long totalPrice =
                (long)Mathf.Max(0, item.PurchasePrice) * purchaseQuantity;
            sceneView.purchaseButtonLabel.text = Localize(
                "purchase",
                "Purchase - {0} Bronze",
                "Acquista - {0} Bronzo",
                totalPrice);
            sceneView.decreaseQuantityButton.interactable =
                unlocked && maximum > 0 && purchaseQuantity > 1;
            sceneView.increaseQuantityButton.interactable =
                unlocked && maximum > purchaseQuantity;
            sceneView.purchaseButton.interactable =
                unlocked && maximum > 0 && remaining > 0;
            RefreshFeedback(unlocked, remaining);
        }

        private void RefreshFeedback(bool unlocked, int remaining)
        {
            if (!string.IsNullOrEmpty(feedbackKey))
            {
                sceneView.feedbackText.text = feedbackKey ==
                    "feedback.purchased"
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
                sceneView.feedbackText.text = Localize(
                    "locked",
                    "This good is not available yet.",
                    "Questa merce non e ancora disponibile.");
            }
            else if (remaining <= 0)
            {
                sceneView.feedbackText.text = Localize(
                    "out_of_stock",
                    "This good is sold out.",
                    "Questa merce e esaurita.");
            }
            else if (GetMaximumQuantity() <= 0)
            {
                sceneView.feedbackText.text =
                    shopService.Inventory.GetRemainingCapacity(
                        selectedEntry.Item.ItemId) <= 0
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
            return selectedEntry != null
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

        private string ResolvePrice(ShopStockEntry entry)
        {
            return entry?.Item != null
                ? entry.Item.PurchasePrice.ToString("N0") + " " +
                    Localize("bronze", "Bronze", "Bronzo")
                : string.Empty;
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
                        "Questa merce non e ancora disponibile.");
                case "not_purchasable":
                    return Localize(
                        key,
                        "This good cannot be purchased.",
                        "Questa merce non puo essere acquistata.");
                case "out_of_stock":
                    return Localize(
                        key,
                        "This good is sold out.",
                        "Questa merce e esaurita.");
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

        private void SelectStockButton(string itemId)
        {
            for (int i = 0; i < stockItems.Count; i++)
            {
                if (stockItems[i] != null &&
                    string.Equals(
                        stockItems[i].name,
                        "Stock " + itemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    Select(stockItems[i].Button);
                    return;
                }
            }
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
                RefreshAll(true);
            }
        }

        private void HandleShopChanged()
        {
            if (isOpen)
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
