using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Economy;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ShopTradeTests
    {
        private const string UnlockFlag = "trade_test.unlocked";
        private readonly List<Object> temporary = new List<Object>();
        private readonly List<ItemDefinition> definitions = new List<ItemDefinition>();
        private InventorySaveComponent inventory;
        private GameProgressSaveComponent progress;
        private ShopService service;
        private ItemCatalog catalog;
        private ConsumableItemDefinition consumable;
        private TalismanDefinition talisman;
        private KeyItemDefinition keyItem;
        private ShopDefinition shop;
        private ShopDefinition otherShop;
        private ShopStockEntry entry;
        private ShopStockEntry otherEntry;

        [SetUp]
        public void SetUp()
        {
            consumable = CreateItem<ConsumableItemDefinition>(
                "trade_consumable", ItemCategory.Consumable, 20, 40, 20);
            talisman = CreateItem<TalismanDefinition>(
                "trade_talisman", ItemCategory.Talisman, 1, -1, 1000);
            keyItem = CreateItem<KeyItemDefinition>(
                "trade_key", ItemCategory.KeyItem, 1, -1, 1000);
            catalog = Track(ScriptableObject.CreateInstance<ItemCatalog>());
            catalog.Configure(definitions);
            CreateOwners(out inventory, out service, out progress);
            inventory.Configure(catalog, 1000);
            progress.LocationName = "Trade test";
            progress.ProgressPercent = 17;
            progress.UnlockFlag("trade_test.existing");
            shop = CreateShop("trade_shop", out entry);
            otherShop = CreateShop("other_trade_shop", out otherEntry);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = temporary.Count - 1; index >= 0; index--)
            {
                if (temporary[index] != null) Object.DestroyImmediate(temporary[index]);
            }
            temporary.Clear();
            definitions.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SuccessfulTradePublishesOneCoherentInventoryAndShopNotification(bool selling)
        {
            inventory.AddItem(consumable.ItemId, 4);
            SeedPurchases(2, 1);
            int expectedBronze = selling ? 1040 : 920;
            int expectedQuantity = selling ? 2 : 6;
            int expectedPurchased = selling ? 2 : 4;
            var inventoryStates = new List<string>();
            var shopStates = new List<string>();
            int progressNotifications = 0;
            Action observe = () =>
            {
                Assert.That(inventory.Bronze, Is.EqualTo(expectedBronze));
                Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(expectedQuantity));
                Assert.That(service.GetPurchasedQuantity(shop, entry), Is.EqualTo(expectedPurchased));
                Assert.That(service.GetRemainingStock(shop, entry), Is.EqualTo(6 - expectedPurchased));
                Assert.That(service.GetPurchasedQuantity(otherShop, otherEntry), Is.EqualTo(1));
            };
            inventory.Changed += () =>
            {
                observe();
                inventoryStates.Add(StateJson());
            };
            service.Changed += () =>
            {
                observe();
                shopStates.Add(StateJson());
            };
            progress.Changed += () => progressNotifications++;

            ShopPurchaseResult result = Trade(selling, shop, consumable.ItemId, 2);

            AssertSuccess(result, consumable.ItemId, 2, selling ? 40 : 80);
            Assert.That(inventoryStates, Is.EqualTo(new[] { StateJson() }));
            Assert.That(shopStates, Is.EqualTo(new[] { StateJson() }));
            Assert.That(progressNotifications, Is.Zero);
        }

        // Approved metadata is an in-memory fixture, not a dependency on the asset migration.
        [TestCase("linen_bandage", 40, 20)]
        [TestCase("medicinal_poultice", 110, 55)]
        [TestCase("clear_infusion", 60, 30)]
        [TestCase("purified_salt", 150, 75)]
        [TestCase("waking_salts", 220, 110)]
        [TestCase("still_water", 90, 45)]
        [TestCase("golden_sip", 100, 50)]
        [TestCase("resonant_fragment", 250, 125)]
        [TestCase("taut_cord", 100, 50)]
        [TestCase("bronze_powder", 90, 45)]
        [TestCase("three_villages_preparation", 280, 140)]
        public void PurchasableConsumableTradesAtItsConfiguredHalfPrice(
            string itemId, int purchasePrice, int salePrice)
        {
            var item = CreateItem<ConsumableItemDefinition>(
                itemId, ItemCategory.Consumable, 20, purchasePrice, salePrice);
            RefreshCatalog();
            entry.Configure(item, 6);
            int notifications = 0;
            inventory.Changed += () => notifications++;

            Assert.That(item.IsPurchasable, Is.True);
            Assert.That(item.IsSellable, Is.True);
            Assert.That(item.SalePrice, Is.EqualTo(purchasePrice / 2));
            AssertSuccess(service.TryPurchase(shop, itemId, 2), itemId, 2, purchasePrice * 2);
            AssertSuccess(service.TrySell(shop, itemId, 1), itemId, 1, salePrice);

            Assert.That(inventory.Bronze, Is.EqualTo(1000 - purchasePrice * 2 + salePrice));
            Assert.That(inventory.GetQuantity(itemId), Is.EqualTo(1));
            Assert.That(service.GetPurchasedQuantity(shop, entry), Is.EqualTo(2));
            Assert.That(notifications, Is.EqualTo(2));
        }

        [TestCase("vein_core", 150)]
        [TestCase("preserved_breath", 200)]
        [TestCase("memory_fragment", 250)]
        public void NonPurchasableConsumableCanBeSoldWithoutAShopStockEntry(string itemId, int salePrice)
        {
            var item = CreateItem<ConsumableItemDefinition>(
                itemId, ItemCategory.Consumable, 20, -1, salePrice);
            RefreshCatalog();
            inventory.AddItem(itemId, 3);
            var unavailable = new ShopStockEntry();
            unavailable.Configure(item);
            Assert.That(item.IsPurchasable, Is.False);
            Assert.That(item.IsSellable, Is.True);
            Assert.That(shop.FindEntry(itemId), Is.Null);
            Assert.That(service.GetMaximumPurchasableQuantity(shop, unavailable), Is.Zero);
            Assert.That(service.GetMaximumSellableQuantity(itemId), Is.EqualTo(3));
            string before = StateJson();
            int notifications = 0;
            inventory.Changed += () => notifications++;

            AssertSuccess(service.TrySell(shop, itemId, 2), itemId, 2, salePrice * 2);

            var expected = JsonUtility.FromJson<GameSaveData>(before);
            expected.bronze += salePrice * 2;
            expected.inventory.Single(value => value.itemId == itemId).quantity = 1;
            Assert.That(StateJson(), Is.EqualTo(JsonUtility.ToJson(expected)));
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void FreePurchaseStillPublishesExactlyOneInventoryChange()
        {
            consumable.ConfigureCommon(consumable.ItemId, "Test", "Test", "", "",
                ItemCategory.Consumable, ItemRarity.Common, 20, 0);
            inventory.SetBronze(0);
            int notifications = 0;
            inventory.Changed += () =>
            {
                Assert.That(inventory.Bronze, Is.Zero);
                Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(2));
                Assert.That(service.GetPurchasedQuantity(shop, entry), Is.EqualTo(2));
                notifications++;
            };

            AssertSuccess(service.TryPurchase(shop, consumable.ItemId, 2), consumable.ItemId, 2, 0);
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void PurchaseCanSpendTheExactBalanceAndFillTheLastAvailableSlots()
        {
            inventory.AddItem(consumable.ItemId, 18);
            inventory.SetBronze(80);

            AssertSuccess(service.TryPurchase(shop, consumable.ItemId, 2), consumable.ItemId, 2, 80);

            Assert.That(inventory.Bronze, Is.Zero);
            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(20));
            Assert.That(service.GetMaximumPurchasableQuantity(shop, entry), Is.Zero);
        }

        [Test]
        public void SellingTheLastUnitsRemovesTheBagEntry()
        {
            inventory.AddItem(consumable.ItemId, 2);
            inventory.AddItem(talisman.ItemId, 1);

            AssertSuccess(service.TrySell(shop, consumable.ItemId, 2), consumable.ItemId, 2, 40);

            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.Zero);
            Assert.That(inventory.Items.Any(value => value.itemId == consumable.ItemId), Is.False);
            Assert.That(inventory.GetQuantity(talisman.ItemId), Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(39)]
        [TestCase(79)]
        public void UnaffordablePurchaseDoesNotPartiallyBuyOrSpend(int bronze)
        {
            inventory.SetBronze(bronze);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 2),
                ShopPurchaseFailure.InsufficientBronze);
        }

        [TestCase(19)]
        [TestCase(20)]
        public void PurchaseExceedingBagCapacityIsRejectedInFull(int owned)
        {
            inventory.AddItem(consumable.ItemId, owned);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 2),
                ShopPurchaseFailure.InventoryFull);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LockedPurchaseRequiresItsFlagRegardlessOfVisibility(bool hideWhenLocked)
        {
            entry.Configure(consumable, 6, UnlockFlag, hideWhenLocked);
            Assert.That(service.IsUnlocked(entry), Is.False);
            Assert.That(service.GetMaximumPurchasableQuantity(shop, entry), Is.Zero);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 1),
                ShopPurchaseFailure.Locked);

            progress.UnlockFlag(UnlockFlag);
            Assert.That(service.IsUnlocked(entry), Is.True);
            AssertSuccess(service.TryPurchase(shop, consumable.ItemId, 1), consumable.ItemId, 1, 40);
        }

        [Test]
        public void NonPurchasableStockIsRejectedButRemainsSellable()
        {
            consumable.ConfigureCommon(consumable.ItemId, "Test", "Test", "", "",
                ItemCategory.Consumable, ItemRarity.Common, 20, -1);
            inventory.AddItem(consumable.ItemId, 2);
            Assert.That(service.GetMaximumPurchasableQuantity(shop, entry), Is.Zero);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 1),
                ShopPurchaseFailure.NotPurchasable);
            AssertSuccess(service.TrySell(shop, consumable.ItemId, 1), consumable.ItemId, 1, 20);
        }

        [TestCase(5, 2)]
        [TestCase(6, 1)]
        public void PurchaseCannotExceedTheFiniteRemainingQuota(int purchased, int requested)
        {
            SeedPurchases(purchased, 1);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, requested),
                ShopPurchaseFailure.OutOfStock);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SellingDoesNotReplenishAnyShopQuotaOrChangeAnyProgressFlag(bool unlocked)
        {
            entry.Configure(consumable, 2, UnlockFlag);
            SeedPurchases(2, 3);
            inventory.AddItem(consumable.ItemId, 3);
            if (unlocked) progress.UnlockFlag(UnlockFlag);
            var expected = CaptureState();
            expected.bronze += 20;
            expected.inventory.Single(value => value.itemId == consumable.ItemId).quantity--;
            int progressNotifications = 0;
            progress.Changed += () => progressNotifications++;

            AssertSuccess(service.TrySell(shop, consumable.ItemId, 1), consumable.ItemId, 1, 20);

            Assert.That(StateJson(), Is.EqualTo(JsonUtility.ToJson(expected)));
            Assert.That(service.GetRemainingStock(shop, entry), Is.Zero);
            Assert.That(service.GetRemainingStock(otherShop, otherEntry), Is.EqualTo(3));
            Assert.That(service.IsUnlocked(entry), Is.EqualTo(unlocked));
            Assert.That(progress.HasFlag(UnlockFlag), Is.EqualTo(unlocked));
            Assert.That(progressNotifications, Is.Zero);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 1),
                unlocked ? ShopPurchaseFailure.OutOfStock : ShopPurchaseFailure.Locked);
        }

        [Test]
        public void UnlimitedStockDoesNotCreatePurchaseQuotaRecordsOnBuyOrSell()
        {
            entry.Configure(consumable);
            AssertSuccess(service.TryPurchase(shop, consumable.ItemId, 3), consumable.ItemId, 3, 120);
            AssertSuccess(service.TrySell(shop, consumable.ItemId, 1), consumable.ItemId, 1, 20);

            Assert.That(CaptureState().shopPurchases, Is.Empty);
            Assert.That(service.GetPurchasedQuantity(shop, entry), Is.Zero);
            Assert.That(service.GetRemainingStock(shop, entry), Is.EqualTo(int.MaxValue));
        }

        [TestCase(ItemCategory.Talisman)]
        [TestCase(ItemCategory.KeyItem)]
        public void TalismanAndKeyItemCannotBeSoldEvenWithAPositiveSalePrice(ItemCategory category)
        {
            ItemDefinition item = category == ItemCategory.Talisman ? (ItemDefinition)talisman : keyItem;
            inventory.AddItem(item.ItemId, 1);
            Assert.That(item.SalePrice, Is.GreaterThan(0));
            Assert.That(item.IsSellable, Is.False);
            Assert.That(service.GetMaximumSellableQuantity(item.ItemId), Is.Zero);
            AssertRejected(() => service.TrySell(shop, item.ItemId, 1), ShopPurchaseFailure.NotSellable);
        }

        [TestCase(int.MinValue, -1)]
        [TestCase(-2, -1)]
        [TestCase(-1, -1)]
        [TestCase(0, 0)]
        public void NonPositiveSalePriceDisablesSellingWithoutMutation(int configured, int expected)
        {
            consumable.ConfigureSalePrice(configured);
            inventory.AddItem(consumable.ItemId, 2);
            Assert.That(consumable.SalePrice, Is.EqualTo(expected));
            Assert.That(consumable.IsSellable, Is.False);
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId), Is.Zero);
            AssertRejected(() => service.TrySell(shop, consumable.ItemId, 1), ShopPurchaseFailure.NotSellable);
        }

        [TestCase(1)]
        [TestCase(20)]
        [TestCase(int.MaxValue)]
        public void PositiveSalePriceEnablesConsumableSellingIndependentlyOfPurchasePrice(int price)
        {
            consumable.ConfigureCommon(consumable.ItemId, "Test", "Test", "", "",
                ItemCategory.Consumable, ItemRarity.Common, 20, -1);
            consumable.ConfigureSalePrice(price);
            Assert.That(consumable.SalePrice, Is.EqualTo(price));
            Assert.That(consumable.IsSellable, Is.True);
            Assert.That(consumable.IsPurchasable, Is.False);
        }

        [TestCase(int.MaxValue, 1)]
        [TestCase(int.MaxValue - 15, 1)]
        [TestCase(int.MaxValue - 20, 2)]
        public void BronzeCapRejectsTheWholeSaleInsteadOfClampingOrPartiallySelling(int bronze, int quantity)
        {
            inventory.SetBronze(bronze);
            inventory.AddItem(consumable.ItemId, 3);
            AssertRejected(() => service.TrySell(shop, consumable.ItemId, quantity), ShopPurchaseFailure.BronzeFull);
        }

        [Test]
        public void SaleMayReachTheExactBronzeCapButTheNextSaleFailsWithoutMutation()
        {
            inventory.SetBronze(int.MaxValue - 40);
            inventory.AddItem(consumable.ItemId, 3);
            int notifications = 0;
            inventory.Changed += () => notifications++;
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId), Is.EqualTo(2));

            AssertSuccess(service.TrySell(shop, consumable.ItemId, 2), consumable.ItemId, 2, 40);

            Assert.That(inventory.Bronze, Is.EqualTo(int.MaxValue));
            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(1));
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId), Is.Zero);
            AssertRejected(() => service.TrySell(shop, consumable.ItemId, 1), ShopPurchaseFailure.BronzeFull);
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void SalePriceMultiplicationCannotOverflowIntoAWalletCreditOrItemRemoval()
        {
            consumable.ConfigureSalePrice(int.MaxValue);
            inventory.SetBronze(0);
            inventory.AddItem(consumable.ItemId, 2);
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId), Is.EqualTo(1));
            AssertRejected(() => service.TrySell(shop, consumable.ItemId, 2), ShopPurchaseFailure.BronzeFull);
        }

        [Test]
        public void PurchasePriceMultiplicationCannotOverflowIntoAFreePurchase()
        {
            consumable.ConfigureCommon(consumable.ItemId, "Test", "Test", "", "",
                ItemCategory.Consumable, ItemRarity.Common, int.MaxValue, int.MaxValue);
            entry.Configure(consumable);
            inventory.SetBronze(int.MaxValue);
            AssertRejected(() => service.TryPurchase(shop, consumable.ItemId, 2),
                ShopPurchaseFailure.InsufficientBronze);
        }

        [Test]
        public void MaximumIntegerQuantityCanBeSoldWhenItsEntireValueFits()
        {
            consumable.ConfigureCommon(consumable.ItemId, "Test", "Test", "", "",
                ItemCategory.Consumable, ItemRarity.Common, int.MaxValue, 1);
            consumable.ConfigureSalePrice(1);
            inventory.SetBronze(0);
            inventory.AddItem(consumable.ItemId, int.MaxValue);
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId, int.MaxValue), Is.EqualTo(int.MaxValue));

            AssertSuccess(service.TrySell(shop, consumable.ItemId, int.MaxValue),
                consumable.ItemId, int.MaxValue, int.MaxValue);

            Assert.That(inventory.Bronze, Is.EqualTo(int.MaxValue));
            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.Zero);
        }

        [TestCase(0, 1)]
        [TestCase(2, 3)]
        [TestCase(2, int.MaxValue)]
        public void SaleRequiresTheEntireRequestedQuantityInTheBag(int owned, int requested)
        {
            inventory.AddItem(consumable.ItemId, owned);
            AssertRejected(() => service.TrySell(shop, consumable.ItemId, requested),
                ShopPurchaseFailure.InsufficientItems);
        }

        [TestCase(false, 0)]
        [TestCase(false, -1)]
        [TestCase(false, int.MinValue)]
        [TestCase(true, 0)]
        [TestCase(true, -1)]
        [TestCase(true, int.MinValue)]
        public void NonPositiveTradeQuantityIsInvalidAndCannotMutateAnything(bool selling, int quantity)
        {
            inventory.AddItem(consumable.ItemId, 3);
            SeedPurchases(1, 2);
            AssertRejected(() => Trade(selling, shop, consumable.ItemId, quantity), ShopPurchaseFailure.InvalidRequest);
        }

        [TestCase(false, null)]
        [TestCase(false, "")]
        [TestCase(false, "   ")]
        [TestCase(false, "missing_item")]
        [TestCase(true, null)]
        [TestCase(true, "")]
        [TestCase(true, "   ")]
        [TestCase(true, "missing_item")]
        public void MissingOrUnknownItemIdIsInvalidWithoutMutation(bool selling, string itemId)
        {
            inventory.AddItem(consumable.ItemId, 3);
            SeedPurchases(1, 2);
            AssertRejected(() => Trade(selling, shop, itemId, 1), ShopPurchaseFailure.InvalidRequest);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NullShopCannotTrade(bool selling)
        {
            inventory.AddItem(consumable.ItemId, 3);
            AssertRejected(() => Trade(selling, null, consumable.ItemId, 1), ShopPurchaseFailure.InvalidRequest);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingInventoryCannotTrade(bool selling)
        {
            inventory.AddItem(consumable.ItemId, 3);
            service.Configure(null, progress);
            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId), Is.Zero);
            Assert.That(service.GetMaximumPurchasableQuantity(shop, entry), Is.Zero);
            AssertRejected(() => Trade(selling, shop, consumable.ItemId, 1), ShopPurchaseFailure.InvalidRequest);
        }

        [TestCase(0, 0, 99, 0)]
        [TestCase(2, 0, 99, 2)]
        [TestCase(20, 0, 3, 3)]
        [TestCase(20, int.MaxValue - 45, 99, 2)]
        [TestCase(20, int.MaxValue - 19, 99, 0)]
        [TestCase(20, int.MaxValue, 99, 0)]
        [TestCase(20, 0, 0, 1)]
        [TestCase(20, 0, -2, 1)]
        public void MaximumSellableQuantityRespectsOwnedUnitsWalletHeadroomAndDisplayLimit(
            int owned, int bronze, int displayLimit, int expected)
        {
            inventory.AddItem(consumable.ItemId, owned);
            inventory.SetBronze(bronze);
            string before = StateJson();

            Assert.That(service.GetMaximumSellableQuantity(consumable.ItemId, displayLimit), Is.EqualTo(expected));
            Assert.That(StateJson(), Is.EqualTo(before));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("missing_item")]
        public void MaximumSellableQuantityForAnInvalidIdIsZero(string itemId)
        {
            Assert.That(service.GetMaximumSellableQuantity(itemId), Is.Zero);
        }

        [TestCase(1000, 0, 0, 99, 6)]
        [TestCase(79, 0, 0, 99, 1)]
        [TestCase(1000, 19, 0, 99, 1)]
        [TestCase(1000, 0, 5, 99, 1)]
        [TestCase(1000, 0, 0, 2, 2)]
        [TestCase(0, 0, 0, 99, 0)]
        [TestCase(1000, 20, 0, 99, 0)]
        [TestCase(1000, 0, 6, 99, 0)]
        public void MaximumPurchasableQuantityRespectsBalanceCapacityQuotaAndDisplayLimit(
            int bronze, int owned, int purchased, int displayLimit, int expected)
        {
            inventory.SetBronze(bronze);
            inventory.AddItem(consumable.ItemId, owned);
            SeedPurchases(purchased, 1);
            string before = StateJson();

            Assert.That(service.GetMaximumPurchasableQuantity(shop, entry, displayLimit), Is.EqualTo(expected));
            Assert.That(StateJson(), Is.EqualTo(before));
        }

        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(false, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, true)]
        public void NotificationCannotReenterEitherTradeAndTheGuardIsReleasedAfterwards(
            bool sellOuter, bool sellNested, bool fromShopNotification)
        {
            inventory.AddItem(consumable.ItemId, 4);
            SeedPurchases(1, 2);
            bool attempted = false;
            ShopPurchaseResult nested = null;
            int inventoryNotifications = 0;
            int shopNotifications = 0;
            inventory.Changed += () => inventoryNotifications++;
            service.Changed += () => shopNotifications++;
            Action attempt = () =>
            {
                if (attempted) return;
                attempted = true;
                string before = StateJson();
                nested = Trade(sellNested, shop, consumable.ItemId, 1);
                Assert.That(StateJson(), Is.EqualTo(before));
            };
            if (fromShopNotification) service.Changed += attempt;
            else inventory.Changed += attempt;

            ShopPurchaseResult result;
            try
            {
                result = Trade(sellOuter, shop, consumable.ItemId, 1);
            }
            finally
            {
                if (fromShopNotification) service.Changed -= attempt;
                else inventory.Changed -= attempt;
            }

            AssertSuccess(result, consumable.ItemId, 1, sellOuter ? 20 : 40);
            Assert.That(attempted, Is.True);
            Assert.That(nested, Is.Not.Null);
            Assert.That(nested.Success, Is.False);
            Assert.That(nested.Failure, Is.EqualTo(ShopPurchaseFailure.InvalidRequest));
            Assert.That(nested.TotalPrice, Is.Zero);
            Assert.That(inventory.Bronze, Is.EqualTo(sellOuter ? 1020 : 960));
            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(sellOuter ? 3 : 5));
            Assert.That(service.GetPurchasedQuantity(shop, entry), Is.EqualTo(sellOuter ? 1 : 2));
            Assert.That(service.GetPurchasedQuantity(otherShop, otherEntry), Is.EqualTo(2));
            Assert.That(inventoryNotifications, Is.EqualTo(1));
            Assert.That(shopNotifications, Is.EqualTo(1));

            AssertSuccess(Trade(sellNested, shop, consumable.ItemId, 1),
                consumable.ItemId, 1, sellNested ? 20 : 40);
            Assert.That(inventoryNotifications, Is.EqualTo(2));
            Assert.That(shopNotifications, Is.EqualTo(2));
        }

        [Test]
        public void ComponentRoundTripPreservesTradeStateAndDoesNotDeliverPendingRewardsOrReplenishStock()
        {
            GameSaveData saved = PrepareRoundTripState();
            string expected = JsonUtility.ToJson(saved);
            GameSaveData copy = JsonUtility.FromJson<GameSaveData>(expected);

            RestoreOwners(copy, out var restoredInventory, out var restoredService, out var restoredProgress);

            AssertRestoredTradeState(expected, restoredInventory, restoredService, restoredProgress);
            copy.bronze = 0;
            copy.inventory.Single(value => value.itemId == consumable.ItemId).quantity = 1;
            copy.shopPurchases.Clear();
            copy.unlockedFlags.Clear();
            copy.customData.Clear();
            Assert.That(JsonUtility.ToJson(CaptureState(restoredInventory, restoredService, restoredProgress)),
                Is.EqualTo(expected), "Restored owners must not retain mutable save lists or quantities.");
        }

        [Test]
        public void GameSaveStorageDiskRoundTripPreservesEconomyPendingRewardsAndExhaustedQuotas()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "divinium-shop-trade-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                GameSaveData saved = PrepareRoundTripState();
                string expected = JsonUtility.ToJson(saved);
                saved.slotIndex = 0;
                saved.saveId = Guid.NewGuid().ToString("N");
                saved.sceneName = GameSaveData.CheatRoomSceneName;
                saved.createdAtUtcTicks = DateTime.UtcNow.Ticks;
                saved.savedAtUtcTicks = saved.createdAtUtcTicks;
                var storage = new GameSaveStorage(directory);

                Assert.That(storage.Write(saved, out string error), Is.True, error);
                Assert.That(File.Exists(storage.GetPath(0)), Is.True);
                Assert.That(File.Exists(storage.GetPath(0) + ".tmp"), Is.False);
                GameSaveLoadResult loaded = storage.Read(0);
                Assert.That(loaded.Status, Is.EqualTo(GameSaveLoadStatus.Loaded), loaded.Error);
                Assert.That(loaded.CanLoad, Is.True);
                Assert.That(loaded.Data.saveId, Is.EqualTo(saved.saveId));

                RestoreOwners(loaded.Data, out var restoredInventory, out var restoredService, out var restoredProgress);
                AssertRestoredTradeState(expected, restoredInventory, restoredService, restoredProgress);

                GameSaveLoadResult readAgain = storage.Read(0);
                Assert.That(readAgain.Status, Is.EqualTo(GameSaveLoadStatus.Loaded), readAgain.Error);
                restoredProgress.RestoreSave(readAgain.Data);
                restoredInventory.RestoreSave(readAgain.Data);
                restoredService.RestoreSave(readAgain.Data);
                AssertRestoredTradeState(expected, restoredInventory, restoredService, restoredProgress);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        private GameSaveData PrepareRoundTripState()
        {
            inventory.AddItem(consumable.ItemId, 20);
            inventory.AddItem(talisman.ItemId, 1);
            inventory.AddItem(keyItem.ItemId, 1);
            Assert.That(inventory.TryGrantReward(consumable.ItemId, 7, out int accepted, out int pending), Is.True);
            Assert.That(accepted, Is.Zero);
            Assert.That(pending, Is.EqualTo(7));
            SeedPurchases(4, 3);
            progress.UnlockFlag(UnlockFlag);
            AssertSuccess(service.TrySell(shop, consumable.ItemId, 2), consumable.ItemId, 2, 40);
            AssertSuccess(service.TryPurchase(shop, consumable.ItemId, 2), consumable.ItemId, 2, 80);
            AssertSuccess(service.TrySell(shop, consumable.ItemId, 3), consumable.ItemId, 3, 60);
            Assert.That(inventory.Bronze, Is.EqualTo(1020));
            Assert.That(inventory.GetQuantity(consumable.ItemId), Is.EqualTo(17));
            Assert.That(inventory.PendingRewards.Single().quantity, Is.EqualTo(7));
            Assert.That(service.GetRemainingStock(shop, entry), Is.Zero);
            return CaptureState();
        }

        private void AssertRestoredTradeState(string expected, InventorySaveComponent restoredInventory,
            ShopService restoredService, GameProgressSaveComponent restoredProgress)
        {
            Assert.That(JsonUtility.ToJson(CaptureState(restoredInventory, restoredService, restoredProgress)),
                Is.EqualTo(expected));
            Assert.That(restoredInventory.Bronze, Is.EqualTo(1020));
            Assert.That(restoredInventory.GetQuantity(consumable.ItemId), Is.EqualTo(17));
            Assert.That(restoredInventory.GetRemainingCapacity(consumable.ItemId), Is.EqualTo(3));
            Assert.That(restoredInventory.PendingRewards.Count, Is.EqualTo(1));
            Assert.That(restoredInventory.PendingRewards[0].itemId, Is.EqualTo(consumable.ItemId));
            Assert.That(restoredInventory.PendingRewards[0].quantity, Is.EqualTo(7));
            Assert.That(restoredService.GetPurchasedQuantity(shop, entry), Is.EqualTo(6));
            Assert.That(restoredService.GetRemainingStock(shop, entry), Is.Zero);
            Assert.That(restoredService.GetPurchasedQuantity(otherShop, otherEntry), Is.EqualTo(3));
            Assert.That(restoredService.GetRemainingStock(otherShop, otherEntry), Is.EqualTo(3));
            Assert.That(restoredService.GetMaximumPurchasableQuantity(shop, entry), Is.Zero);
            Assert.That(restoredProgress.HasFlag(UnlockFlag), Is.True);
            int inventoryNotifications = 0;
            int shopNotifications = 0;
            Action inventoryChanged = () => inventoryNotifications++;
            Action shopChanged = () => shopNotifications++;
            restoredInventory.Changed += inventoryChanged;
            restoredService.Changed += shopChanged;
            try
            {
                ShopPurchaseResult result = restoredService.TryPurchase(shop, consumable.ItemId, 1);
                Assert.That(result.Success, Is.False);
                Assert.That(result.Failure, Is.EqualTo(ShopPurchaseFailure.OutOfStock));
                Assert.That(result.TotalPrice, Is.Zero);
                Assert.That(inventoryNotifications, Is.Zero);
                Assert.That(shopNotifications, Is.Zero);
                Assert.That(JsonUtility.ToJson(CaptureState(restoredInventory, restoredService, restoredProgress)),
                    Is.EqualTo(expected), "Restore and rejected purchases must not replenish stock or deliver pending items.");
            }
            finally
            {
                restoredInventory.Changed -= inventoryChanged;
                restoredService.Changed -= shopChanged;
            }
        }

        private void AssertRejected(Func<ShopPurchaseResult> attempt, ShopPurchaseFailure failure)
        {
            string before = StateJson();
            int inventoryNotifications = 0;
            int shopNotifications = 0;
            int progressNotifications = 0;
            Action inventoryChanged = () => inventoryNotifications++;
            Action shopChanged = () => shopNotifications++;
            Action progressChanged = () => progressNotifications++;
            inventory.Changed += inventoryChanged;
            service.Changed += shopChanged;
            progress.Changed += progressChanged;
            try
            {
                ShopPurchaseResult result = attempt();
                Assert.That(result, Is.Not.Null);
                Assert.That(result.Success, Is.False);
                Assert.That(result.Failure, Is.EqualTo(failure));
                Assert.That(result.TotalPrice, Is.Zero);
                Assert.That(StateJson(), Is.EqualTo(before));
                Assert.That(inventoryNotifications, Is.Zero);
                Assert.That(shopNotifications, Is.Zero);
                Assert.That(progressNotifications, Is.Zero);
            }
            finally
            {
                inventory.Changed -= inventoryChanged;
                service.Changed -= shopChanged;
                progress.Changed -= progressChanged;
            }
        }

        private static void AssertSuccess(ShopPurchaseResult result, string itemId, int quantity, int totalPrice)
        {
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Success, Is.True);
            Assert.That(result.Failure, Is.EqualTo(ShopPurchaseFailure.None));
            Assert.That(result.ItemId, Is.EqualTo(itemId));
            Assert.That(result.Quantity, Is.EqualTo(quantity));
            Assert.That(result.TotalPrice, Is.EqualTo(totalPrice));
        }

        private ShopPurchaseResult Trade(bool selling, ShopDefinition targetShop, string itemId, int quantity)
        {
            return selling ? service.TrySell(targetShop, itemId, quantity) : service.TryPurchase(targetShop, itemId, quantity);
        }

        private void SeedPurchases(int purchased, int otherPurchased)
        {
            service.RestoreSave(new GameSaveData
            {
                shopPurchases = new List<ShopPurchaseSaveData>
                {
                    new ShopPurchaseSaveData { shopId = shop.ShopId, itemId = consumable.ItemId, purchasedQuantity = purchased },
                    new ShopPurchaseSaveData { shopId = otherShop.ShopId, itemId = consumable.ItemId, purchasedQuantity = otherPurchased }
                }
            });
        }

        private void CreateOwners(out InventorySaveComponent ownerInventory,
            out ShopService ownerService, out GameProgressSaveComponent ownerProgress)
        {
            var root = Track(new GameObject("Shop trade test owners"));
            // Never activate: no scene discovery, update loop, session, or automatic pending delivery.
            root.SetActive(false);
            ownerInventory = root.AddComponent<InventorySaveComponent>();
            ownerInventory.Configure(catalog);
            ownerProgress = root.AddComponent<GameProgressSaveComponent>();
            ownerService = root.AddComponent<ShopService>();
            ownerService.Configure(ownerInventory, ownerProgress);
        }

        private void RestoreOwners(GameSaveData saved, out InventorySaveComponent ownerInventory,
            out ShopService ownerService, out GameProgressSaveComponent ownerProgress)
        {
            CreateOwners(out ownerInventory, out ownerService, out ownerProgress);
            ownerProgress.RestoreSave(saved);
            ownerInventory.RestoreSave(saved);
            ownerService.RestoreSave(saved);
        }

        private T CreateItem<T>(string itemId, ItemCategory category, int maximum, int purchasePrice, int salePrice)
            where T : ItemDefinition
        {
            T item = Track(ScriptableObject.CreateInstance<T>());
            item.ConfigureCommon(itemId, itemId, itemId, "", "", category, ItemRarity.Common, maximum, purchasePrice);
            item.ConfigureSalePrice(salePrice);
            definitions.Add(item);
            return item;
        }

        private ShopDefinition CreateShop(string shopId, out ShopStockEntry stockEntry)
        {
            stockEntry = new ShopStockEntry();
            stockEntry.Configure(consumable, 6);
            var definition = Track(ScriptableObject.CreateInstance<ShopDefinition>());
            definition.Configure(shopId, shopId, shopId, "", "", new[] { stockEntry });
            return definition;
        }

        private void RefreshCatalog()
        {
            catalog.Configure(definitions);
            inventory.Configure(catalog, inventory.Bronze);
        }

        private T Track<T>(T value) where T : Object
        {
            value.hideFlags = HideFlags.HideAndDontSave;
            temporary.Add(value);
            return value;
        }

        private GameSaveData CaptureState() => CaptureState(inventory, service, progress);
        private string StateJson() => JsonUtility.ToJson(CaptureState());

        private static GameSaveData CaptureState(InventorySaveComponent ownerInventory,
            ShopService ownerService, GameProgressSaveComponent ownerProgress)
        {
            var saved = new GameSaveData();
            ownerInventory.CaptureSave(saved);
            ownerService.CaptureSave(saved);
            ownerProgress.CaptureSave(saved);
            return saved;
        }
    }
}
