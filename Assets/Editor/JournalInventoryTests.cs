using System.IO;
using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class JournalInventoryTests
    {
        private GameMenuView View => AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();

        [Test] public void InventoryHasAUniformToolbarRowsAndFixedBindingCommands()
        {
            var view = View;
            Assert.That(view.HasInventoryReferences(), Is.True);
            Assert.That(view.inventoryPanel.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            Assert.That(view.inventoryCategoryDropdown.transform.parent, Is.SameAs(view.inventoryUsageDropdown.transform.parent));
            Assert.That(view.inventorySortDropdown.transform.parent, Is.SameAs(view.inventoryUsageDropdown.transform.parent));
            Assert.That(view.inventoryPanel.GetComponentsInChildren<Shadow>(true), Is.Empty);
            Assert.That(view.inventoryItemTemplate.GetComponent<LayoutElement>().preferredHeight, Is.EqualTo(136));
            Assert.That(view.inventoryListScrollRect.GetComponent<SettingsScrollView>(), Is.Not.Null);
            Assert.That(view.inventoryBackButton.GetComponent<UICommandGlyph>().ActionPath, Is.EqualTo("UI/Cancel"));
            Assert.That(view.inventoryUseButton.GetComponent<UICommandGlyph>().AlwaysVisible, Is.True);
            Assert.That(view.inventoryBackButton.transform.IsChildOf(view.inventoryDetailsRoot.transform), Is.False);
        }

        [Test] public void TargetHealthIsAPassiveBarAndConditionsHaveTheirOwnText()
        {
            var view = View;
            Assert.That(view.inventoryTargetHealthSlider.interactable, Is.False);
            Assert.That(view.inventoryTargetHealthSlider.navigation.mode, Is.EqualTo(Navigation.Mode.None));
            Assert.That(view.inventoryTargetStatusText, Is.Not.Null);
            Assert.That(view.inventoryTargetHealthSlider.transform.IsChildOf(view.inventoryTargetRoot.transform), Is.True);
        }

        [Test] public void InventoryMigrationIsIdempotentAndPreservesOtherSystems()
        {
            string[] paths = { GameMenuHeaderBuilder.PrefabPath, "Assets/Prefabs/UI/CombatView.prefab", "Assets/Prefabs/UI/SettingsMenuView.prefab", "Assets/Scenes/CheatRoom.unity", "Assets/GameData/Items/Consumables/linen_bandage.asset" };
            var before = paths.ToDictionary(p => p, File.ReadAllText);
            JournalInventoryBuilder.Apply();
            foreach (var pair in before) Assert.That(File.ReadAllText(pair.Key), Is.EqualTo(pair.Value), pair.Key);
        }
    }
}
