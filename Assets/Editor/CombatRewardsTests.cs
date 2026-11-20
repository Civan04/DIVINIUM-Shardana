using System.IO;
using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatRewardsTests
    {
        private GameObject instance;
        private CombatView battle;
        private CombatRewardsView view;

        [SetUp]
        public void Setup()
        {
            instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath));
            battle = instance.GetComponent<CombatView>(); view = battle.rewardsView;
            battle.SetVisibleImmediate(true); battle.SetCommandLayout(false, true);
            battle.resultRoot.SetActive(true); view.Clear();
        }
        [TearDown] public void Teardown() { Object.DestroyImmediate(instance); }

        [TestCase(false)]
        [TestCase(true)]
        public void ResultLayoutDisablesLiveHudAndKeepsTheResultInFront(bool resolving)
        {
            battle.partyContent.gameObject.SetActive(true);
            battle.enemyContent.gameObject.SetActive(true);
            battle.logRoot.SetActive(true);
            battle.resultRoot.transform.SetAsFirstSibling();

            battle.SetCommandLayout(resolving, true);

            Assert.That(battle.partyContent.gameObject.activeSelf, Is.False);
            Assert.That(battle.enemyContent.gameObject.activeSelf, Is.False);
            Assert.That(battle.commandPanel.gameObject.activeSelf, Is.False);
            Assert.That(battle.logRoot.activeSelf, Is.False);
            Assert.That(battle.panels.Page, Is.EqualTo(CombatPanelPage.Hidden));
            Assert.That(battle.panels.inputShield.activeSelf, Is.False);
            Assert.That(battle.resultRoot.transform.GetSiblingIndex(),
                Is.EqualTo(battle.resultRoot.transform.parent.childCount - 1));
            Assert.That(battle.stageBounds.gameObject.activeSelf, Is.True,
                "The battle backdrop must remain available behind the result.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LeavingResultRestoresFormationsForCommandsAndResolution(bool resolving)
        {
            battle.SetCommandLayout(false, true);
            battle.resultRoot.SetActive(false);
            battle.SetCommandLayout(resolving, false);
            Assert.That(battle.partyContent.gameObject.activeSelf, Is.True);
            Assert.That(battle.enemyContent.gameObject.activeSelf, Is.True);
            if (!resolving)
            {
                battle.panels.slideDuration = 0;
                battle.panels.Switch(CombatPanelPage.Commands, null);
                Assert.That(battle.commandPanel.gameObject.activeSelf, Is.True);
                Assert.That(battle.optionsScrollRect.gameObject.activeInHierarchy, Is.True);
            }
        }

        [Test]
        public void NativeLayoutIsEditableAndInstallingAgainChangesNothing()
        {
            Assert.That(view.HasCoreReferences, Is.True);
            Assert.That(view.scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(view.scroll.viewport.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(view.scroll.content.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
            Assert.That(view.rowTemplate.gameObject.activeSelf, Is.False);
            Assert.That(battle.resultContinueLabel.fontSize, Is.GreaterThanOrEqualTo(24));
            Assert.That(battle.resultContinueButton.transform.GetSiblingIndex(), Is.GreaterThan(view.scroll.transform.parent.GetSiblingIndex()));
            string before = File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatRewardsBuilder.Build();
            Assert.That(File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(8)]
        public void ExperienceRowsRenderExactlyTheProvidedMembers(int count)
        {
            for (int i = 0; i < count; i++) view.AddExperience("Member " + i, "Livello 3 -> 5", "+500 ESP", null);
            view.RefreshLayout(true);
            Assert.That(view.Rows.Count, Is.EqualTo(count));
            Assert.That(view.experienceSection.activeSelf, Is.EqualTo(count > 0));
            foreach (var row in view.Rows)
            {
                Assert.That(row.GetComponent<LayoutElement>().ignoreLayout, Is.False);
                Assert.That(row.detailText.text, Is.EqualTo("Livello 3 -> 5"));
                Assert.That(row.amountText.text, Is.EqualTo("+500 ESP"));
            }
        }

        [TestCase("Ricevuti: 0\nIn attesa di spazio: 5", "x5")]
        [TestCase("Ricevuti: 2\nIn attesa di spazio: 3", "x5")]
        [TestCase("Ricevuti: 5", "x5")]
        public void DeliveredAndPendingQuantitiesRemainDistinct(string delivery, string total)
        {
            view.AddItem("Benda", delivery, total, null);
            Assert.That(view.Rows[0].detailText.text, Is.EqualTo(delivery));
            Assert.That(view.Rows[0].amountText.text, Is.EqualTo(total));
            Assert.That(view.Rows[0].icon.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ClearRemovesAllPreviousRewardsAndRetryShowsNoPhantomGrants()
        {
            view.AddExperience("Kaelo", "Livello 30 (MAX)", "+0 ESP", null);
            view.AddItem("Benda", "Ricevuti: 1", "x1", null);
            view.SetBronze("Bronzo", "+30"); view.SetQuests("Missione completata");
            view.Clear(); view.RefreshLayout(true);
            Assert.That(view.Rows, Is.Empty);
            Assert.That(view.scroll.gameObject.activeSelf || view.bronzeSection.activeSelf, Is.False);
            Assert.That(view.experienceSection.activeSelf || view.itemsSection.activeSelf || view.questsSection.activeSelf, Is.False);
            Assert.That(view.questsText.text + view.bronzeValue.text, Is.Empty);
        }

        [Test]
        public void EmptyItemsAndPenaltyDoNotCreateExperienceOrFakeItemRows()
        {
            view.SetEmptyItems("Nessun oggetto ricevuto."); view.RefreshLayout(true);
            Assert.That(view.emptyItemsText.gameObject.activeSelf, Is.True);
            Assert.That(view.Rows, Is.Empty);
            view.Clear(); view.SetBronze("Bronzo perso", "-100"); view.RefreshLayout(true);
            Assert.That(view.bronzeValue.text, Is.EqualTo("-100"));
            Assert.That(view.scroll.gameObject.activeSelf, Is.False);
            Assert.That(view.continueButton.navigation.selectOnUp, Is.Null);
        }

        [Test]
        public void RenderingTwiceDoesNotAccumulateVisibleRows()
        {
            for (int pass = 0; pass < 3; pass++)
            {
                view.Clear(); view.AddExperience("Kaelo", "Livello 3", "+10 ESP", null);
                view.SetQuests("Ricompense missione separate"); view.RefreshLayout(true);
                Assert.That(view.Rows.Count, Is.EqualTo(1));
                Assert.That(view.experienceContent.GetComponentsInChildren<CombatRewardRowView>().Length, Is.EqualTo(1));
            }
        }
    }
}
