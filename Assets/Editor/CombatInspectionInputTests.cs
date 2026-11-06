using System.Linq;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatInspectionInputTests
    {
        [Test]
        public void NativeCardHasARaycastSurfaceAndASelectableForRealInput()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
            var card = view.combatantCardTemplate;
            var data = new SerializedObject(card);
            var background = (Image)data.FindProperty("background").objectReferenceValue;
            Assert.That(background.raycastTarget, Is.True, "Direct event dispatch cannot detect a missing graphic raycast target.");
            Assert.That(card.InspectionButton, Is.Not.Null);
            Assert.That(card.InspectionButton.targetGraphic, Is.SameAs(background));
            Assert.That(card.GetComponentsInChildren<Graphic>(true).Count(graphic => graphic.raycastTarget), Is.EqualTo(1),
                "Only the card surface should receive clicks, not its decorative labels, icons or bars.");
        }
    }
}
