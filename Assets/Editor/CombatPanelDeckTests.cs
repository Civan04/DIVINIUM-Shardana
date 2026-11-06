using DiviniumShardana.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DiviniumShardana.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatPanelDeckTests
    {
        private GameObject root;
        private CombatView view;
        [SetUp] public void Setup()
        {
            root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath));
            view = root.GetComponent<CombatView>(); view.panels.slideDuration = 0;
        }
        [TearDown] public void Cleanup() { Object.DestroyImmediate(root); }
        [Test] public void NativeDeckHasCompleteReferencesAndNoVisiblePanelAtRest()
        {
            Assert.That(view.HasCoreReferences, Is.True);
            Assert.That(view.panels.commands.gameObject.activeSelf || view.panels.inspection.gameObject.activeSelf ||
                view.panels.targets.gameObject.activeSelf || view.panels.inputShield.activeSelf, Is.False);
            Assert.That(view.panels.inspectionView.scroll.content.childCount, Is.Zero);
        }
        [TestCase(CombatPanelPage.Commands)] [TestCase(CombatPanelPage.List)] [TestCase(CombatPanelPage.Actions)] [TestCase(CombatPanelPage.Techniques)] [TestCase(CombatPanelPage.Targets)] [TestCase(CombatPanelPage.Inspection)]
        public void ImmediateSwitchKeepsOnlyTheRequestedPanelActive(CombatPanelPage page)
        {
            view.panels.Switch(CombatPanelPage.Commands, null); view.panels.Switch(page, null);
            bool commandPage = page == CombatPanelPage.Commands || page == CombatPanelPage.List || page == CombatPanelPage.Actions || page == CombatPanelPage.Techniques;
            Assert.That(view.panels.commands.gameObject.activeSelf, Is.EqualTo(commandPage));
            Assert.That(view.panels.information.gameObject.activeSelf, Is.EqualTo(commandPage));
            Assert.That(view.panels.inspection.gameObject.activeSelf, Is.EqualTo(page == CombatPanelPage.Inspection));
            Assert.That(view.panels.targets.gameObject.activeSelf, Is.EqualTo(page == CombatPanelPage.Targets));
            Assert.That(view.panels.IsTransitioning || view.panels.inputShield.activeSelf, Is.False);
        }
        [Test] public void HideResetsEveryPanelAndTheInputShield()
        {
            view.panels.Switch(CombatPanelPage.Inspection, null); view.panels.HideImmediate();
            Assert.That(view.panels.Page, Is.EqualTo(CombatPanelPage.Hidden));
            Assert.That(view.panels.inspection.gameObject.activeSelf || view.panels.commands.gameObject.activeSelf || view.panels.targets.gameObject.activeSelf, Is.False);
        }
        [Test] public void FocusingACardDoesNotOpenInspectionButExplicitSubmitDoes()
        {
            var card = view.combatantCardTemplate; int calls = 0; card.SetInspection(() => calls++); card.gameObject.SetActive(true);
            ExecuteEvents.Execute(card.gameObject, new BaseEventData(null), ExecuteEvents.selectHandler);
            ExecuteEvents.Execute(card.gameObject, new PointerEventData(null), ExecuteEvents.pointerEnterHandler);
            Assert.That(calls, Is.Zero);
            ExecuteEvents.Execute(card.gameObject, new BaseEventData(null), ExecuteEvents.submitHandler);
            Assert.That(calls, Is.EqualTo(1));
        }
        [Test] public void TargetOverlaysDoNotEnterTheCardVerticalLayout()
        {
            var option = Object.Instantiate(view.optionTemplate);
            try
            {
                option.Bind("Target", "HP", true, null, null, Color.white); option.UseAsTargetOverlay(view.combatantCardTemplate.RectTransform);
                Assert.That(option.GetComponent<LayoutElement>().ignoreLayout, Is.True);
                Assert.That(option.GetComponentsInChildren<Text>(false), Is.Empty);
                Assert.That(option.Title, Is.EqualTo("Target"));
            }
            finally { Object.DestroyImmediate(option.gameObject); }
        }
        [Test] public void InstallerPreservesExistingInspectorConfiguration()
        {
            string path = CombatCommandHubBuilder.PrefabPath; byte[] before = System.IO.File.ReadAllBytes(path);
            CombatPanelDeckBuilder.Compact(); AssetDatabase.SaveAssets(); Assert.That(System.IO.File.ReadAllBytes(path), Is.EqualTo(before));
        }

        [Test] public void NativeBindingsCoverBackAndConfirmation()
        {
            var hints = root.GetComponent<CombatBindingHints>();
            Assert.That(hints.backGlyphs.Length, Is.EqualTo(3)); Assert.That(hints.confirmGlyphs.Length, Is.EqualTo(2));
            foreach (var glyph in hints.backGlyphs) Assert.That(glyph.Catalog, Is.Not.Null);
            Assert.That(view.panels.targetConfirmLabel.transform.parent.GetComponent<LayoutElement>().minWidth, Is.GreaterThanOrEqualTo(180));
        }

        [Test] public void EmptyInstructionsLeaveNoRowButTutorialsRemainVisible()
        {
            view.SetVisibleImmediate(true); view.panels.Switch(CombatPanelPage.Actions, null);
            view.actorText.text = "Attack"; view.instructionText.text = string.Empty;
            view.SetCommandLayout(false, false);
            Assert.That(view.actorText.gameObject.activeSelf, Is.True);
            Assert.That(view.instructionText.gameObject.activeSelf, Is.False);
            view.instructionText.text = "Required tutorial"; view.RefreshCommandSizing();
            Assert.That(view.instructionText.gameObject.activeSelf, Is.True);
        }

        [Test] public void NameOnlyOptionsUseTheFullTitleAreaAndRestoreAuthoredLayout()
        {
            var option = view.optionTemplate;
            var data = new SerializedObject(option);
            var title = (Text)data.FindProperty("titleText").objectReferenceValue;
            var detail = (Text)data.FindProperty("detailText").objectReferenceValue;
            var min = title.rectTransform.anchorMin; var max = title.rectTransform.anchorMax; var alignment = title.alignment;
            option.Bind("Technique", string.Empty, true, null, null, Color.white);
            Assert.That(detail.gameObject.activeSelf, Is.False);
            Assert.That(title.rectTransform.anchorMin, Is.EqualTo(new Vector2(min.x, 0)));
            Assert.That(title.rectTransform.anchorMax, Is.EqualTo(new Vector2(max.x, 1)));
            option.Bind("Technique", "Unavailable", false, null, null, Color.white);
            Assert.That(detail.gameObject.activeSelf, Is.True);
            Assert.That(title.rectTransform.anchorMin, Is.EqualTo(min));
            Assert.That(title.rectTransform.anchorMax, Is.EqualTo(max));
            Assert.That(title.alignment, Is.EqualTo(alignment));
        }

        [Test] public void InspectionCanOmitDuplicateVitalsWithoutLosingIdentity()
        {
            var details = view.panels.inspectionView;
            details.Begin("Kaelo", "HP 100/100", "Identity", string.Empty, "No effects");
            Assert.That(details.vitals.gameObject.activeSelf, Is.True);
            details.Begin("Kaelo", string.Empty, "Identity", "Known affinities", "No effects");
            Assert.That(details.vitals.gameObject.activeSelf, Is.False);
            Assert.That(details.vitals.text, Is.Empty);
            Assert.That(details.identity.text, Is.EqualTo("Identity"));
            Assert.That(details.analysis.gameObject.activeSelf && details.emptyEffects.gameObject.activeSelf, Is.True);
        }

        [Test] public void GlyphResolutionFollowsBindingOverridesAndDevice()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>(); var gamepad = InputSystem.AddDevice<Gamepad>();
            using (var action = new InputAction("Cancel", InputActionType.Button))
            try
            {
                action.AddBinding("<Keyboard>/escape"); action.AddBinding("<Gamepad>/buttonEast"); action.Enable();
                Assert.That(InputGlyphCatalog.GetGlyphNameForControlPath(CombatBindingHints.ResolvePath(action, false)), Is.EqualTo("esc"));
                action.ApplyBindingOverride(0, "<Keyboard>/q");
                Assert.That(InputGlyphCatalog.GetGlyphNameForControlPath(CombatBindingHints.ResolvePath(action, false)), Is.EqualTo("q"));
                Assert.That(CombatBindingHints.ResolvePath(action, true), Does.EndWith("/buttonEast"));
            }
            finally { InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(gamepad); }
        }

        [TestCase(true)] [TestCase(false)] public void UiApproachReturnsExactlyToItsStartingPosition(bool party)
        {
            var stage = party ? view.partyStageSlots[0] : view.enemyStageSlots[0];
            var origin = stage.MotionPosition;
            var localOrigin = stage.visualAnchor.localPosition;
            stage.SetApproachOffset(new Vector3(party ? 100 : -100, 20, 0));
            Assert.That(stage.visualAnchor.localPosition - localOrigin, Is.EqualTo(new Vector3(party ? 100 : -100, 20, 0)));
            stage.ResetApproach(); stage.ResetApproach();
            Assert.That(stage.MotionPosition, Is.EqualTo(origin));
        }
    }
}
