using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    internal static class CombatPanelDeckPlayModeChecks
    {
        public static IEnumerator Verify(CombatController controller, bool world)
        {
            var view = controller.View; var deck = view.panels; deck.slideDuration = .16f;
            yield return null;
            yield return CombatInspectionInputPlayModeChecks.Verify(controller);
            int round = controller.Session.RoundNumber;
            var values = controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).ToArray();
            CombatOptionButtonView Find(string en, string it) => view.root.GetComponentsInChildren<CombatOptionButtonView>()
                .First(option => option.Title == en || option.Title == it);
            var stale = Find("Action", "Azione"); Press(stale.Button);
            Require(deck.IsTransitioning && deck.inputShield.activeSelf, "Outgoing panel did not lock input: page=" + deck.Page +
                ", active=" + deck.isActiveAndEnabled + ", reduced=" + DiviniumShardana.Settings.GameSettingsStore.ReduceMotion +
                ", selection=" + controller.CurrentSelectionMode + ", action=" + controller.IsActionMenuOpen + ", frame=" + Time.frameCount);
            stale.Button.onClick.Invoke();
            yield return null;
            stale.Button.onClick.Invoke();
            Require(controller.Session.PlayerActions.Count == 0, "Repeated input committed during panel exchange.");
            yield return Wait(deck);
            Require(controller.IsActionMenuOpen && deck.Page == CombatPanelPage.Actions && !deck.inspection.gameObject.activeSelf,
                "Action list did not replace the old panel.");
            Require(view.actorText.text == Find("Attack", "Attacca").Title && !view.instructionText.gameObject.activeSelf,
                "Action preview repeats the actor's name or a generic instruction.");
            yield return Capture("Actions", world, controller, () => UiTextReadabilityAssertions.AssertVisibleTextFits(view.commandPanel, "Action drawer"));
            Press(Find("Attack", "Attacca").Button); yield return Wait(deck);
            var options = view.root.GetComponentsInChildren<CombatOptionButtonView>();
            Require(deck.Page == CombatPanelPage.Targets && !view.commandPanel.gameObject.activeSelf && !deck.inspection.gameObject.activeSelf &&
                options.Length == controller.Session.Enemies.Count && options.All(option => option.GetComponentInParent<CombatantCardView>() != null),
                "Target selection kept the list open or lacks direct card targets.");
            yield return Capture("Targets", world, controller, () => UiTextReadabilityAssertions.AssertVisibleTextFits(deck.targets, "Target prompt"));
            Press(deck.targetBack); yield return Wait(deck);
            Require(deck.Page == CombatPanelPage.Actions && EventSystem.current.currentSelectedGameObject == Find("Attack", "Attacca").gameObject,
                "Back did not restore the selected list option.");
            Press(view.ContextBackButton); yield return Wait(deck);
            typeof(CombatController).GetMethod("ShowItems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(controller, new object[] { controller.Session.GetNextUnplannedPartyCombatant() });
            yield return Wait(deck);
            Require((view.actorText.text == "Bag" || view.actorText.text == "Borsa") && !view.instructionText.gameObject.activeSelf,
                "The shared Bag still has an actor-specific title or generic instruction.");
            Require(view.optionsContent.GetComponentsInChildren<CombatOptionButtonView>()
                .Where(option => option.Button.interactable).All(option => option.IconImage != null && option.IconImage.sprite != null),
                "A usable Bag item has no icon.");
            yield return Capture("Bag", world, controller, () => UiTextReadabilityAssertions.AssertVisibleTextFits(view.commandPanel, "Bag icons"));
            // Additional native rows exercise the scroll without changing any game catalog.
            var create = typeof(CombatController).GetMethod("CreateOption", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            CombatOptionButtonView tail = null;
            for (int i = 0; i < 12; i++) tail = (CombatOptionButtonView)create.Invoke(controller,
                new object[] { "Diagnostic row " + i, "", true, null, null, Color.white });
            Canvas.ForceUpdateCanvases(); yield return null;
            float beforeWheel = view.optionsScrollRect.verticalNormalizedPosition;
            ExecuteEvents.Execute(view.optionsScrollRect.gameObject, new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down * 4 }, ExecuteEvents.scrollHandler);
            yield return null;
            Require(view.optionsScrollRect.verticalNormalizedPosition < beforeWheel, "Mouse wheel cannot scroll the command list.");
            EventSystem.current.SetSelectedGameObject(tail.gameObject); yield return null;
            float savedScroll = view.optionsScrollRect.verticalNormalizedPosition;
            Require(savedScroll < .1f, "Directional focus did not reveal the last list row.");
            var card = view.partyContent.GetComponentsInChildren<CombatantCardView>().First();
            ExecuteEvents.Execute(card.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return Wait(deck);
            Require(deck.Page == CombatPanelPage.Inspection && !view.commandPanel.gameObject.activeSelf && !deck.targets.gameObject.activeSelf,
                "Inspection overlapped the previous panel.");
            Require(deck.inspectionView.identityIcons != null && deck.inspectionView.identityIcons.NatureIcon.sprite != null &&
                deck.inspectionView.identityIcons.ElementIcon.sprite != null, "Inspection identity symbols are missing.");
            yield return Capture("Identity", world, controller, () => UiTextReadabilityAssertions.AssertVisibleTextFits(deck.inspection, "Identity icons"));
            Press(deck.inspectionView.closeButton); yield return Wait(deck);
            Require(deck.Page == CombatPanelPage.List && EventSystem.current.currentSelectedGameObject == tail.gameObject &&
                Mathf.Abs(view.optionsScrollRect.verticalNormalizedPosition - savedScroll) < .01f,
                "Inspection did not preserve the previous action selection.");
            Press(view.ContextBackButton); yield return Wait(deck);
            Require(deck.Page == CombatPanelPage.Commands && controller.Session.RoundNumber == round && controller.Session.PlayerActions.Count == 0 &&
                controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).SequenceEqual(values),
                "Browsing changed battle values or did not return to the command hub.");
            var settings = DiviniumShardana.Settings.GameSettingsStore.Load(); settings.reduceMotion = true;
            DiviniumShardana.Settings.GameSettingsStore.Save(settings);
            Press(Find("Action", "Azione").Button); yield return null;
            Require(!deck.IsTransitioning && !deck.inputShield.activeSelf && deck.Page == CombatPanelPage.Actions,
                "Reduced motion did not switch panels immediately.");
            Press(view.ContextBackButton); yield return null;
            settings.reduceMotion = false; DiviniumShardana.Settings.GameSettingsStore.Save(settings);
            deck.slideDuration = 0;
            if (controller.Session.Party.Count == 4) yield return VerifyApproach(controller, world);
            Debug.Log("COMBAT DRAWERS PASS: sequential slides, input lock, direct targets and focus restoration.");
        }

        private static IEnumerator VerifyApproach(CombatController controller, bool world)
        {
            var view = controller.View;
            var cards = view.root.GetComponentsInChildren<CombatantCardView>();
            var snapshots = cards.Select(card => card.StageActor.MotionPosition).ToArray();
            var before = controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).ToArray();
            foreach (var side in new[] { CombatSide.Party, CombatSide.Enemy })
            {
                var actor = cards.First(card => card.Side == side); var target = cards.First(card => card.Side != side);
                var origin = actor.StageActor.MotionPosition;
                var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Attack, new[] { target.RuntimeId });
                var events = new[] { new CombatEvent(CombatEventKind.Damage, actor.RuntimeId, target.RuntimeId, 12, "diagnostic") };
                view.presentationPlayer.StartCoroutine(view.presentationPlayer.PlayAction(action, events, cards, "Attack", _ => "12", 2));
                double end = EditorApplication.timeSinceStartup + 6;
                while (Vector3.Distance(origin, actor.StageActor.MotionPosition) < (world ? .2f : 15))
                { Require(EditorApplication.timeSinceStartup < end, "The attacker did not approach its target."); yield return null; }
                Require(Vector3.Distance(actor.StageActor.MotionPosition, target.StageActor.MotionPosition) < Vector3.Distance(origin, target.StageActor.MotionPosition),
                    "The attacker moved away from its target.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatApproach_" + (world ? "World_" : "UI_") + side + ".png", 1920, 1080, null);
                while (view.presentationPlayer.IsPresenting)
                { Require(EditorApplication.timeSinceStartup < end, "Approach did not return to rest."); yield return null; }
                Require(Vector3.Distance(origin, actor.StageActor.MotionPosition) < .01f, "Approach left a permanent displacement.");
            }
            var first = cards[0]; first.StageActor.SetApproachOffset(Vector3.right * (world ? .5f : 20));
            view.presentationPlayer.ResetImmediate(cards);
            Require(cards.Select(card => card.StageActor.MotionPosition).Zip(snapshots, (a, b) => Vector3.Distance(a, b) < .01f).All(value => value),
                "Presentation reset left an approach offset.");
            Require(controller.Session.Party.Concat(controller.Session.Enemies).Select(actor => actor.CurrentHealth + ":" + actor.Energy).SequenceEqual(before) &&
                controller.Session.PlayerActions.Count == 0, "Visual approach changed the combat state.");
        }

        private static IEnumerator Capture(string page, bool world, CombatController controller, Action check)
        {
            foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("CombatDrawer_" + page + "_" + (world ? "World_" : "UI_") +
                    controller.Session.Party.Count + "v" + controller.Session.Enemies.Count + "_" + size.x + ".png", size.x, size.y, () =>
                    {
                        check?.Invoke();
                        var view = controller.View;
                        if (view.panels.information.gameObject.activeInHierarchy)
                        {
                            Require(view.panels.information.anchorMin.x > view.partyContent.anchorMax.x &&
                                view.panels.information.anchorMax.x < view.enemyContent.anchorMin.x, "Information overlaps the side HUD columns.");
                            UiTextReadabilityAssertions.AssertVisibleTextFits(view.panels.information, "Central information");
                        }
                    });
        }
        private static IEnumerator Wait(CombatPanelDeck deck)
        {
            double end = EditorApplication.timeSinceStartup + 3;
            while (deck.IsTransitioning)
            { Require(EditorApplication.timeSinceStartup < end, "Panel transition did not finish."); yield return null; }
            yield return null;
        }
        private static void Press(Button button) => ExecuteEvents.Execute(button.gameObject,
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
