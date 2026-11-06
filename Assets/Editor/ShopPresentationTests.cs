using System.IO;
using System.Linq;
using DiviniumShardana.Economy;
using DiviniumShardana.Inventory;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ShopPresentationTests
    {
        private ShopView View => AssetDatabase.LoadAssetAtPath<GameObject>(ShopPresentationBuilder.PrefabPath).GetComponent<ShopView>();

        [Test] public void ShopKeepsAuthoredReferencesScrollableContentAndEffectiveCommands()
        {
            var view = View;
            Assert.That(view.HasCoreReferences && view.HasCommerceReferences, Is.True);
            Assert.That(view.root.activeSelf || view.confirmationPanel.gameObject.activeSelf, Is.False);
            Assert.That(view.commercePanel.transform.parent, Is.SameAs(view.confirmationPanel.transform.parent));
            Assert.That(view.commercePanel.transform.Find("Shop Body").GetComponent<HorizontalLayoutGroup>().childForceExpandHeight, Is.True);
            Assert.That(view.stockItemTemplate.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(176));
            foreach (var scroll in new[] { view.stockScrollRect, view.detailsScrollRect })
            {
                Assert.That(scroll.verticalScrollbar, Is.Not.Null);
                Assert.That(scroll.GetComponent<SettingsScrollView>().Content, Is.SameAs(scroll.content));
                Assert.That(scroll.content.GetComponent<ContentSizeFitter>().verticalFit, Is.EqualTo(ContentSizeFitter.FitMode.PreferredSize));
            }
            Assert.That(view.closeButton.GetComponent<UICommandGlyph>().ActionPath, Is.EqualTo("UI/Cancel"));
            Assert.That(view.cancelButton.GetComponent<UICommandGlyph>().AlwaysVisible, Is.True);
            Assert.That(view.confirmButton.GetComponent<UICommandGlyph>().ActionPath, Is.EqualTo("UI/Submit"));
            foreach (var button in new[] { view.buyModeButton, view.sellModeButton, view.closeButton, view.confirmButton, view.cancelButton })
                Assert.That(button.GetComponent<LayoutElement>().minHeight, Is.GreaterThanOrEqualTo(52));
        }

        [Test] public void ApprovedSaleMetadataDoesNotConfusePurchaseAvailabilityOrProtectedObjects()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            var consumables = catalog.Items.Where(item => item.Category == ItemCategory.Consumable).ToArray();
            Assert.That(consumables.Length, Is.EqualTo(14));
            Assert.That(consumables.All(item => item.IsSellable), Is.True);
            Assert.That(consumables.Where(item => item.IsPurchasable).All(item => item.SalePrice == item.PurchasePrice / 2), Is.True);
            Assert.That(catalog.Find("vein_core").SalePrice, Is.EqualTo(150));
            Assert.That(catalog.Find("preserved_breath").SalePrice, Is.EqualTo(200));
            Assert.That(catalog.Find("memory_fragment").SalePrice, Is.EqualTo(250));
            Assert.That(catalog.Items.Where(item => item.Category != ItemCategory.Consumable).All(item => !item.IsSellable), Is.True);
        }

        [Test] public void BothScrollbarsHaveAFixedLaneOutsideTheirViewports()
        {
            foreach (var scroll in new[] { View.stockScrollRect, View.detailsScrollRect })
            {
                var rect = (RectTransform)scroll.verticalScrollbar.transform;
                Assert.That(rect.anchorMin.x, Is.EqualTo(1), scroll.name);
                Assert.That(rect.anchorMax.x, Is.EqualTo(1), scroll.name);
                Assert.That(rect.sizeDelta.x, Is.EqualTo(10), scroll.name);
                Assert.That(scroll.viewport.offsetMax.x, Is.LessThanOrEqualTo(-18), scroll.name);
            }
        }

        [Test] public void MigrationIsIdempotentAndDoesNotRebuildOtherScreensOrScenes()
        {
            var paths = new[] { ShopPresentationBuilder.PrefabPath, "Assets/Prefabs/UI/GameMenuView.prefab",
                "Assets/Prefabs/UI/CombatView.prefab", "Assets/Scenes/CheatRoom.unity", "Assets/GameData/Items/ItemCatalog.asset" };
            var before = paths.ToDictionary(path => path, File.ReadAllText);
            ShopPresentationBuilder.Apply();
            foreach (var pair in before) Assert.That(File.ReadAllText(pair.Key), Is.EqualTo(pair.Value), pair.Key);
        }
    }
}
