using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatArenaPresentationTests
    {
        private static CombatView View => AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();

        [Test]
        public void HudRemovesFieldUndoAndIdleStatusWithoutRemovingRealStatuses()
        {
            Assert.That(View.worldFrame, Is.Not.Null);
            Assert.That(View.fieldConditionText.gameObject.activeSelf, Is.False);
            Assert.That(View.undoButton.gameObject.activeSelf, Is.False);
            var data = new SerializedObject(View.combatantCardTemplate);
            var status = (Text)data.FindProperty("statusText").objectReferenceValue;
            Assert.That(status.text, Is.Empty);
            Assert.That(status.gameObject.activeSelf, Is.False);
            var instance = Object.Instantiate(View.combatantCardTemplate);
            try
            {
                var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
                var stats = definition.CalculateStats(1);
                var actor = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 1, stats, stats.maxHealth, 30, 100, "");
                instance.Apply(actor, "Lv.", "HP", "EN", "Bruciatura", string.Empty, false);
                var actual = (Text)new SerializedObject(instance).FindProperty("statusText").objectReferenceValue;
                Assert.That(actual.gameObject.activeSelf, Is.True); Assert.That(actual.text, Is.EqualTo("Bruciatura"));
                instance.Apply(actor, "Lv.", "HP", "EN", string.Empty, string.Empty, false);
                Assert.That(actual.gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(instance.gameObject); }
        }

        [TestCase("healthSlider")]
        [TestCase("energySlider")]
        public void ResourceBarsHaveOpaqueFillsInsetTracksAndNoDisabledTint(string field)
        {
            var data = new SerializedObject(View.combatantCardTemplate);
            var slider = (Slider)data.FindProperty(field).objectReferenceValue;
            Assert.That(slider.transition, Is.EqualTo(Selectable.Transition.None));
            Assert.That(slider.interactable, Is.False);
            Assert.That(slider.fillRect.parent, Is.Not.EqualTo(slider.transform));
            Assert.That(slider.fillRect.GetComponent<Image>().color.a, Is.EqualTo(1));
            var area = (RectTransform)slider.fillRect.parent;
            Assert.That(area.offsetMin, Is.EqualTo(Vector2.one));
            Assert.That(area.offsetMax, Is.EqualTo(-Vector2.one));
            Assert.That(slider.fillRect.GetComponent<Image>().raycastTarget, Is.False);
        }

        [Test]
        public void SelectionAccentsStayInsideTheirControls()
        {
            foreach (var visual in View.GetComponentsInChildren<DiviniumShardana.UI.MenuSelectionVisual>(true))
            {
                var rect = visual.Accent.rectTransform;
                Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(rect.anchorMax, Is.EqualTo(Vector2.right));
                Assert.That(rect.offsetMin, Is.EqualTo(new Vector2(8, 3)));
                Assert.That(rect.offsetMax, Is.EqualTo(new Vector2(-8, 5)));
            }
        }

        [Test]
        public void CompactCardsReserveStatusSpaceOnlyWhenNeeded()
        {
            var card = Object.Instantiate(View.combatantCardTemplate);
            try
            {
                Assert.That(card.GetComponent<VerticalLayoutGroup>(), Is.Not.Null);
                card.gameObject.SetActive(true);
                card.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 240);
                var status = (Text)new SerializedObject(card).FindProperty("statusText").objectReferenceValue;
                status.gameObject.SetActive(false);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card.RectTransform);
                float empty = LayoutUtility.GetPreferredHeight(card.RectTransform);
                Assert.That(empty, Is.InRange(50, 90), "No reserved empty status band.");
                status.text = "Stordimento"; status.gameObject.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card.RectTransform);
                float withStatus = LayoutUtility.GetPreferredHeight(card.RectTransform);
                Assert.That(withStatus - empty, Is.GreaterThanOrEqualTo(status.preferredHeight));
                status.gameObject.SetActive(false);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card.RectTransform);
                Assert.That(LayoutUtility.GetPreferredHeight(card.RectTransform), Is.EqualTo(empty).Within(.01f));
            }
            finally { Object.DestroyImmediate(card.gameObject); }
        }

        [Test]
        public void FooterCollapsesAndResolutionHidesEmptyCommandPanel()
        {
            var view = Object.Instantiate(View);
            try
            {
                view.SetVisibleImmediate(true); view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.Commands, null);
                view.undoButton.gameObject.SetActive(false); view.confirmButton.gameObject.SetActive(false);
                view.backButton.gameObject.SetActive(false);
                view.SetCommandLayout(false, false); Canvas.ForceUpdateCanvases();
                Assert.That(view.commandPanel.pivot.y, Is.Zero);
                Assert.That(view.commandPanel.anchoredPosition.y, Is.Zero);
                var footer = view.backButton.transform.parent.gameObject;
                Assert.That(footer.activeSelf, Is.False);
                float height = view.commandPanel.rect.height;
                view.backButton.gameObject.SetActive(true);
                view.SetCommandLayout(false, false); Canvas.ForceUpdateCanvases();
                Assert.That(footer.activeSelf, Is.True);
                Assert.That(view.commandPanel.rect.height, Is.GreaterThan(height + 20));
                view.SetCommandLayout(true, false);
                Assert.That(view.commandPanel.gameObject.activeSelf, Is.False);
                view.SetCommandLayout(false, true);
                Assert.That(view.commandPanel.gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [TestCase(700)]
        [TestCase(1800)]
        public void FourColumnsFillTheCurrentViewportIncludingPadding(float width)
        {
            var view = Object.Instantiate(View);
            try
            {
                view.SetVisibleImmediate(true); view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.Commands, null);
                view.commandPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                var grid = view.optionsContent.GetComponent<GridLayoutGroup>();
                grid.padding = new RectOffset(5, 7, 0, 0);
                view.FitOptionColumns(4);
                float occupied = grid.cellSize.x * 4 + grid.spacing.x * 3 + grid.padding.horizontal;
                Assert.That(occupied, Is.EqualTo(view.optionsScrollRect.viewport.rect.width).Within(.1f));
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [Test]
        public void EmptyOrDisabledHelpRowsDoNotReserveSpace()
        {
            var view = Object.Instantiate(View);
            try
            {
                view.SetVisibleImmediate(true); view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.Commands, null);
                view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.List, null);
                view.helpText.text = string.Empty; view.helpText.gameObject.SetActive(true);
                view.SetCommandLayout(false, false);
                var help = view.helpText.transform.parent.parent.gameObject;
                Assert.That(help.activeSelf, Is.False);
                view.helpText.text = "Dettagli del combattente"; view.RefreshCommandSizing();
                Assert.That(help.activeSelf, Is.True);
                view.helpText.gameObject.SetActive(false); view.RefreshCommandSizing();
                Assert.That(help.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [Test]
        public void LongerTechniquePreviewGrowsThePanelWithoutCompressingTutorialText()
        {
            var view = Object.Instantiate(View);
            try
            {
                view.SetVisibleImmediate(true); view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.Commands, null); view.expandedTutorial = true;
                view.instructionText.text = string.Join(" ", Enumerable.Repeat("Seleziona la Tecnica e il bersaglio.", 4));
                view.helpText.text = "Descrizione breve."; view.helpText.gameObject.SetActive(true);
                view.SetCommandLayout(false, false);
                float shortHeight = view.panels.information.rect.height;
                view.helpText.text = string.Join(" ", Enumerable.Repeat("Descrizione della tecnica.", 20));
                view.RefreshCommandSizing(); Canvas.ForceUpdateCanvases();
                Assert.That(view.panels.information.rect.height, Is.GreaterThan(shortHeight + 15));
                Assert.That(view.instructionText.rectTransform.rect.height + 1, Is.GreaterThanOrEqualTo(view.instructionText.preferredHeight));
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [Test]
        public void ArenaStageIsNativeAndRestoresCameraAndOriginalRenderFlags()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var stage = nodes.Select(n => n.GetComponent<CombatWorldStage>()).Single(s => s != null);
                Assert.That(stage, Is.Not.Null); Assert.That(stage.HasCoreReferences, Is.True);
                var controller = nodes.Select(n => n.GetComponent<CombatController>()).Single(s => s != null);
                Assert.That(controller.WorldStage, Is.SameAs(stage));
                var player = nodes.Select(n => n.GetComponent<PlayerMotor>()).Single(s => s != null);
                var renderers = player.GetComponentsInChildren<Renderer>(true);
                var previous = renderers.ToDictionary(r => r, r => r.forceRenderingOff);
                renderers[0].forceRenderingOff = true;
                var position = stage.Camera.transform.position; var rotation = stage.Camera.transform.rotation;
                float fov = stage.Camera.fieldOfView;
                var follow = stage.Camera.GetComponent<ZoneCameraController>(); bool enabled = follow.enabled;
                var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
                var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
                var stats = definition.CalculateStats(1);
                var ally = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 1, stats, stats.maxHealth, 30, 100, "");
                var enemy = CombatantState.CreateEnemy("enemy.warrior", "Warrior", 0, content.FindEnemy("ordeal_warrior"), 30, 100);
                var session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 15, content);
                session.Start(content.FindEncounter("gf01_ordeal"), new[] { ally }, new[] { enemy });
                var view = controller.View;
                try
                {
                    view.SetVisibleImmediate(true); view.panels.slideDuration = 0; view.panels.Switch(CombatPanelPage.Commands, null); Canvas.ForceUpdateCanvases();
                    Assert.That(stage.Begin(session, view), Is.True); view.SetWorldStage(stage);
                    Assert.That(renderers.All(r => r.forceRenderingOff), Is.True);
                    Assert.That(follow.enabled, Is.False);
                    Assert.That(stage.PartySlots.Count(s => s.gameObject.activeSelf), Is.EqualTo(1));
                    Assert.That(stage.EnemySlots.Count(s => s.gameObject.activeSelf), Is.EqualTo(1));
                    Assert.That(stage.PartySlots[0].WorldCamera, Is.SameAs(stage.Camera));
                    Assert.That(view.partyStageSlots.Concat(view.enemyStageSlots).All(s => !s.gameObject.activeSelf), Is.True);
                    Assert.That(stage.PartySlots[0].worldPresenter.GetComponentInChildren<CharacterGroundShadow>(), Is.Not.Null);
                    Assert.That(stage.PartySlots.Concat(stage.EnemySlots).All(s => s.GetComponentsInChildren<Collider>(true).Length == 0), Is.True);
                }
                finally { stage.End(); view.SetWorldStage(null); view.SetVisibleImmediate(false); }
                Assert.That(stage.Camera.transform.position, Is.EqualTo(position));
                Assert.That(Quaternion.Angle(stage.Camera.transform.rotation, rotation), Is.LessThan(.001f));
                Assert.That(stage.Camera.fieldOfView, Is.EqualTo(fov)); Assert.That(follow.enabled, Is.EqualTo(enabled));
                Assert.That(renderers[0].forceRenderingOff, Is.True, "An already hidden renderer must remain hidden.");
                foreach (var entry in previous) entry.Key.forceRenderingOff = entry.Value;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
