using System.IO;
using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameMenuHeaderTests
    {
        [Test]
        public void HeaderHasFourEqualTabsWithoutVisibleBrandOrTitle()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(GameMenuHeaderBuilder.PrefabPath).GetComponent<GameMenuView>();
            Assert.That(view.titleText.gameObject.activeSelf, Is.False);
            Assert.That(view.titleText.text, Is.Empty);
            var header = view.titleText.transform.parent;
            Assert.That(header.GetComponentsInChildren<Text>().Any(text => text.name == "Brand"), Is.False);
            var buttons = new[] { view.mapTabButton, view.missionsTabButton, view.inventoryTabButton, view.partyTabButton };
            foreach (var button in buttons)
            {
                var layout = button.GetComponent<LayoutElement>();
                Assert.That(layout.minWidth, Is.Zero); Assert.That(layout.flexibleWidth, Is.EqualTo(1));
                Assert.That(layout.minHeight, Is.EqualTo(64));
            }
            foreach (var label in new[] { view.mapTabLabel, view.missionsTabLabel, view.inventoryTabLabel, view.partyTabLabel })
                Assert.That(label.fontSize, Is.EqualTo(32));
        }

        [Test]
        public void HeaderMigrationIsIdempotent()
        {
            string before = File.ReadAllText(GameMenuHeaderBuilder.PrefabPath);
            GameMenuHeaderBuilder.Build();
            Assert.That(File.ReadAllText(GameMenuHeaderBuilder.PrefabPath), Is.EqualTo(before));
        }
    }
}
