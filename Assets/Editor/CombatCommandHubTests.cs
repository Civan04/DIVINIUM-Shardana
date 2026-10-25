using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatCommandHubTests
    {
        private CombatView View => AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();

        [Test]
        public void HubKeepsCoreReferencesAndEightEditableStageSlots()
        {
            var view = View;
            Assert.That(view.HasCoreReferences, Is.True);
            Assert.That(view.partyStageSlots.Length, Is.EqualTo(4));
            Assert.That(view.enemyStageSlots.Length, Is.EqualTo(4));
            var slots = view.partyStageSlots.Concat(view.enemyStageSlots).ToArray();
            Assert.That(slots.Distinct().Count(), Is.EqualTo(8));
            foreach (var slot in slots)
            {
                Assert.That(slot.transform.IsChildOf(view.stageBounds), Is.True);
                Assert.That(slot.spriteImage, Is.Not.Null);
                Assert.That(slot.feedbackImage, Is.Not.Null);
                Assert.That(slot.canvasGroup, Is.Not.Null);
                Assert.That(slot.selectionMarker, Is.Not.Null);
            }
        }

        [Test]
        public void MissingBattleArtUsesExistingSpritesAndMannequinWithoutCopyingArt()
        {
            Assert.That(View.fallbackFighterSprite, Is.Not.Null);
            Assert.That(View.fighterVisuals.Select(v => v.characterId), Is.EquivalentTo(new[] { "kaelo", "jonah", "arua", "silar", "tiria" }));
            Assert.That(View.fighterVisuals.All(v => v.sprites != null), Is.True);
            Assert.That(AssetDatabase.GetAssetPath(View.fallbackFighterSprite), Does.Contain("Mannequin"));
        }

        [Test]
        public void RemovedPanelsStayHiddenButDiagnosticReferencesAreRetained()
        {
            var view = View;
            Assert.That(view.logRoot.activeSelf, Is.False);
            Assert.That(view.logToggleButton.gameObject.activeSelf, Is.False);
            Assert.That(view.encounterTitleText.transform.parent.gameObject.activeSelf, Is.False);
            Assert.That(view.planTitleText.transform.parent.gameObject.activeSelf, Is.False);
            Assert.That(view.confirmButton.transform.IsChildOf(view.commandPanel), Is.True);
            Assert.That(view.backButton.transform.IsChildOf(view.commandPanel), Is.True);
            Assert.That(view.logText, Is.Not.Null);
        }

        [Test]
        public void CommandsUseLayoutGroupsAndSelectionFollowingScroll()
        {
            Assert.That(View.selectionRoot.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            Assert.That(View.optionsScrollRect.GetComponent<SettingsScrollView>(), Is.Not.Null);
            Assert.That(View.optionsContent.GetComponent<GridLayoutGroup>(), Is.Not.Null);
            Assert.That(View.helpText.GetComponentInParent<ScrollRect>(true), Is.Not.Null);
            Assert.That(View.helpText.GetComponentInParent<ScrollRect>(true).verticalScrollbar, Is.Not.Null);
            Assert.That(View.optionsScrollRect.horizontal, Is.False);
            Assert.That(View.partyContent.parent, Is.EqualTo(View.battlefieldBounds));
            Assert.That(View.enemyContent.parent, Is.EqualTo(View.battlefieldBounds));
        }

        [Test]
        public void NativeInstallDoesNotOverwriteExistingInspectorLayout()
        {
            string before = System.IO.File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatCommandHubBuilder.Build();
            Assert.That(System.IO.File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }
    }
}
