using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatKnockoutTests
    {
        private CombatView view;
        private CombatantState actor;
        private Scene preview;

        [SetUp]
        public void SetUp()
        {
            view = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath)).GetComponent<CombatView>();
            view.SetVisibleImmediate(true);
            var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
            var stats = definition.CalculateStats(5);
            actor = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 5, stats, stats.maxHealth, 30, 100, "");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(view.gameObject);
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
        }

        private CombatStageActorView Fighter(bool world)
        {
            if (!world)
            {
                var stage = view.partyStageSlots[0]; stage.Apply(actor, view.fallbackFighterSprite, false); return stage;
            }
            preview = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            var battle = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CombatWorldStage>(true)).Single();
            var profile = (PlayerSpriteAnimationProfile)new SerializedObject(battle).FindProperty("fallbackProfile").objectReferenceValue;
            var fighter = battle.PartySlots[0]; fighter.ConfigureWorld(actor, profile, Vector3.right, battle.Camera); return fighter;
        }

        [TestCase(false)] [TestCase(true)]
        public void KnockoutKeepsLogicalPositionsAndRemainsHiddenAcrossHudRefreshes(bool world)
        {
            var fighter = Fighter(world); Vector3 position = fighter.transform.position;
            var bounds = world ? fighter.FramingBounds : new Bounds();
            actor.ApplyDamage(int.MaxValue); fighter.Apply(actor, view.fallbackFighterSprite, false);
            Assert.That(fighter.IsKnockoutHidden, Is.False, "The fatal hit must be visible before the KO cue.");
            Assert.That(fighter.BeginKnockout(), Is.True); fighter.SetKnockoutProgress(.5f);
            Assert.That(fighter.transform.position, Is.EqualTo(position));
            if (world)
            {
                var properties = new MaterialPropertyBlock(); fighter.worldPresenter.Renderer.GetPropertyBlock(properties);
                Assert.That(properties.GetFloat("_CombatSink"), Is.GreaterThan(0));
                Assert.That(fighter.FramingBounds, Is.EqualTo(bounds));
            }
            fighter.SetKnockoutProgress(1);
            fighter.Apply(actor, view.fallbackFighterSprite, false);
            fighter.SetFrame(Color.red, .2f, 1, 0, .58f); fighter.SetOutline(true, Color.red, 2);
            Assert.That(fighter.IsKnockoutHidden, Is.True); Assert.That(fighter.IsOutlined, Is.False);
            Assert.That(fighter.gameObject.activeSelf, Is.True, "Keep the original formation slot.");
            if (world)
            {
                Assert.That(fighter.worldPresenter.Renderer.enabled, Is.False);
                var shadow = fighter.worldPresenter.GetComponentInChildren<CharacterGroundShadow>(true);
                shadow.ShadowRenderer.enabled = true;
                typeof(CharacterGroundShadow).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(shadow, null);
                Assert.That(shadow.ShadowRenderer.enabled, Is.False);
            }
            else Assert.That(fighter.canvasGroup.alpha, Is.Zero);
            Assert.That(actor.CurrentHealth, Is.Zero);
        }

        [TestCase(false)] [TestCase(true)]
        public void RecoveryAndReuseResetTheVisualStateWithoutHealingFromPresentation(bool world)
        {
            var fighter = Fighter(world); actor.ApplyDamage(int.MaxValue); fighter.Apply(actor, view.fallbackFighterSprite, false);
            fighter.SetKnockoutProgress(1);
            Assert.That(actor.CurrentHealth, Is.Zero);
            actor.Revive(1); fighter.Apply(actor, view.fallbackFighterSprite, false);
            Assert.That(fighter.KnockoutProgress, Is.Zero); Assert.That(fighter.IsKnockoutHidden, Is.False);
            if (world) Assert.That(fighter.worldPresenter.Renderer.enabled, Is.True);
            else Assert.That(fighter.canvasGroup.alpha, Is.EqualTo(1));
            fighter.gameObject.SetActive(false); fighter.gameObject.SetActive(true);
            fighter.Apply(actor, view.fallbackFighterSprite, false);
            Assert.That(fighter.IsKnockoutHidden, Is.False);
        }

        [Test]
        public void AlreadyDefeatedPartyMemberStartsHiddenButItsHudStillShowsHealthAndKo()
        {
            actor.ApplyDamage(int.MaxValue); var fighter = Fighter(false);
            var card = Object.Instantiate(view.combatantCardTemplate, view.partyContent); card.gameObject.SetActive(true); card.AttachStage(fighter);
            card.Apply(actor, "Lv.", "HP", "EN", "K.O.", "", false);
            var data = new SerializedObject(card);
            Assert.That(((UnityEngine.UI.Text)data.FindProperty("healthText").objectReferenceValue).text, Does.Contain("0/"));
            Assert.That(((UnityEngine.UI.Text)data.FindProperty("statusText").objectReferenceValue).text, Is.EqualTo("K.O."));
            Assert.That(card.gameObject.activeSelf, Is.True); Assert.That(fighter.IsKnockoutHidden, Is.True);
        }

        [Test]
        public void ResettingPresentationFinishesAnInterruptedKnockout()
        {
            var fighter = Fighter(false); actor.ApplyDamage(int.MaxValue); fighter.Apply(actor, view.fallbackFighterSprite, false);
            var card = Object.Instantiate(view.combatantCardTemplate, view.partyContent); card.AttachStage(fighter);
            fighter.SetKnockoutProgress(.35f);
            view.presentationPlayer.ResetImmediate(new[] { card });
            Assert.That(fighter.IsKnockoutHidden, Is.True); Assert.That(fighter.canvasGroup.alpha, Is.Zero);
        }
    }
}
