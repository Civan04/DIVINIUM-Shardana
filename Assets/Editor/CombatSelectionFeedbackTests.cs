using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CombatSelectionFeedbackTests
    {
        private CombatView view;
        private CombatSession session;
        private CombatantState actor, ally, defeated, enemy;
        private readonly List<ScriptableObject> temporary = new List<ScriptableObject>();
        private CombatSelectionFeedback Feedback => view.selectionFeedback;

        [SetUp]
        public void SetUp()
        {
            view = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath)).GetComponent<CombatView>();
            view.SetVisibleImmediate(true);
            var definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/kaelo.asset");
            var stats = definition.CalculateStats(10);
            actor = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 10, stats, stats.maxHealth - 10, 70, 100, "");
            ally = CombatantState.CreatePartyMember("party.ally", 1, definition, 10, stats, stats.maxHealth - 20, 40, 100, "");
            defeated = CombatantState.CreatePartyMember("party.defeated", 2, definition, 10, stats, 0, 0, 100, "");
            var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            enemy = CombatantState.CreateEnemy("enemy.0", "Enemy", 0, content.FindEnemy("training_sentinel"), 30, 100);
            var second = CombatantState.CreateEnemy("enemy.1", "Enemy 2", 1, content.FindEnemy("training_sentinel"), 30, 100);
            session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), 17, content);
            session.Start(content.FindEncounter("gf01_ordeal"), new[] { actor, ally, defeated }, new[] { enemy, second });
            for (int i = 0; i < session.Party.Count; i++) view.partyStageSlots[i].Apply(session.Party[i], view.fallbackFighterSprite, false);
            for (int i = 0; i < session.Enemies.Count; i++) view.enemyStageSlots[i].Apply(session.Enemies[i], view.fallbackFighterSprite, false);
            for (int i = 0; i < session.Party.Count; i++) ((RectTransform)view.partyStageSlots[i].transform).anchoredPosition = new Vector2(-200, i * 50);
            for (int i = 0; i < session.Enemies.Count; i++) ((RectTransform)view.enemyStageSlots[i].transform).anchoredPosition = new Vector2(200, i * 50);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(view.gameObject);
            foreach (var asset in temporary) Object.DestroyImmediate(asset);
            temporary.Clear();
        }

        [Test]
        public void NativeFeedbackIsEditableAndNeverInterceptsInput()
        {
            Assert.That(Feedback.HasCoreReferences, Is.True);
            Assert.That(Feedback.Arrow.raycastTarget, Is.False);
            Assert.That(view.ActiveStageSlots.All(s => s.spriteImage.material.shader.name == "Divinium/UI/Combat Sprite" && !s.selectionMarker.gameObject.activeSelf), Is.True);
            string before = System.IO.File.ReadAllText(CombatCommandHubBuilder.PrefabPath);
            CombatArenaPresentationBuilder.InstallSelectionFeedback();
            Assert.That(System.IO.File.ReadAllText(CombatCommandHubBuilder.PrefabPath), Is.EqualTo(before));
        }

        [Test]
        public void HealingUsesGreenOnCasterAndRecipientAndOneDirectionalArrow()
        {
            Feedback.Preview(session, actor, CombatCommandType.Heal, target: ally);
            Assert.That(Feedback.Recipients[ally.RuntimeId], Is.EqualTo(CombatFeedbackKind.Healing));
            Assert.That(Feedback.ArrowTargetId, Is.EqualTo(ally.RuntimeId));
            var source = view.partyStageSlots[0]; var target = view.partyStageSlots[1];
            Assert.That(source.IsOutlined && target.IsOutlined, Is.True);
            Assert.That(source.OutlineColor.g, Is.GreaterThan(source.OutlineColor.r));
            Assert.That(target.OutlineColor.a, Is.GreaterThan(source.OutlineColor.a));
            Assert.That(Feedback.Arrow.IsVisible, Is.True);
            Assert.That(Feedback.Arrow.Start, Is.Not.EqualTo(Feedback.Arrow.End));
        }

        [Test]
        public void SelfHealDefenseAndDodgeNeverDrawASelfArrow()
        {
            Feedback.Preview(session, actor, CombatCommandType.Heal, target: actor);
            Assert.That(Feedback.ArrowTargetId, Is.Null); Assert.That(Feedback.Arrow.IsVisible, Is.False);
            Assert.That(view.partyStageSlots[0].IsOutlined, Is.True);
            foreach (var command in new[] { CombatCommandType.Defend, CombatCommandType.Dodge })
            {
                Feedback.Preview(session, actor, command);
                Assert.That(Feedback.Recipients, Is.Empty); Assert.That(Feedback.Arrow.IsVisible, Is.False);
                Assert.That(view.ActiveStageSlots.Count(slot => slot.IsOutlined), Is.EqualTo(1));
            }
        }

        [Test]
        public void ChangingActorBackAndHiddenViewsClearPreviousLinks()
        {
            Feedback.Preview(session, actor, CombatCommandType.Attack, target: enemy);
            Assert.That(Feedback.Arrow.IsVisible, Is.True);
            Feedback.Preview(session, ally);
            Assert.That(Feedback.ActorId, Is.EqualTo(ally.RuntimeId));
            Assert.That(Feedback.Recipients, Is.Empty); Assert.That(Feedback.Arrow.IsVisible, Is.False);
            Assert.That(view.partyStageSlots[0].IsOutlined, Is.False);
            view.SetVisibleImmediate(false);
            Assert.That(Feedback.ActorId, Is.Null); Assert.That(view.ActiveStageSlots.Any(slot => slot.IsOutlined), Is.False);
        }

        [Test]
        public void AreaDamageMarksAllLivingEnemiesWithoutMultipleArrowsOrFriendlyDamage()
        {
            var technique = Technique(TechniqueTarget.AllEnemies, new[] { new TechniqueHitProfile() });
            Feedback.Preview(session, actor, CombatCommandType.Technique, technique);
            Assert.That(Feedback.Recipients.Keys, Is.EquivalentTo(session.Enemies.Select(e => e.RuntimeId)));
            Assert.That(Feedback.Recipients.Values.All(k => k == CombatFeedbackKind.Damage), Is.True);
            Assert.That(Feedback.Arrow.IsVisible, Is.False);
        }

        [Test]
        public void MixedAreaAndExcludedCasterKeepDistinctRecipients()
        {
            var heal = new TechniqueEffectProfile(); heal.Configure(TechniqueEffectKind.Heal, TechniqueEffectRecipient.AllAllies, 20, configuredExcludeActor: true);
            var technique = Technique(TechniqueTarget.AllEnemies, new[] { new TechniqueHitProfile() }, new[] { heal });
            Feedback.Preview(session, actor, CombatCommandType.Technique, technique);
            Assert.That(Feedback.Recipients[enemy.RuntimeId], Is.EqualTo(CombatFeedbackKind.Damage));
            Assert.That(Feedback.Recipients[ally.RuntimeId], Is.EqualTo(CombatFeedbackKind.Healing));
            Assert.That(Feedback.Recipients.ContainsKey(actor.RuntimeId) || Feedback.Recipients.ContainsKey(defeated.RuntimeId), Is.False);
            Assert.That(Feedback.Arrow.IsVisible, Is.False);
        }

        [Test]
        public void ReviveAreaItemsMarkOnlyDefeatedMembers()
        {
            var item = ScriptableObject.CreateInstance<ConsumableItemDefinition>(); temporary.Add(item);
            item.Configure("test.revive", "Revive", "Rianima", "", "", ItemRarity.Common, 10, 0,
                ItemUsageContext.Combat, ItemTarget.AllPartyMembers, ConsumableEffectKind.ReviveHealthPercent, 20);
            Feedback.Preview(session, actor, CombatCommandType.Item, item: item);
            Assert.That(Feedback.Recipients.Keys, Is.EquivalentTo(new[] { defeated.RuntimeId }));
            Assert.That(Feedback.Arrow.IsVisible, Is.False);
        }

        [Test]
        public void PreviewsDoNotQueueSpendHealOrAdvanceAnything()
        {
            int hp = actor.CurrentHealth, energy = actor.Energy, round = session.RoundNumber;
            for (int i = 0; i < 10; i++)
            {
                Feedback.Preview(session, actor, CombatCommandType.Heal, target: ally);
                Feedback.Preview(session, actor, CombatCommandType.Attack, target: enemy);
                Feedback.Clear();
            }
            Assert.That(actor.CurrentHealth, Is.EqualTo(hp)); Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(session.RoundNumber, Is.EqualTo(round)); Assert.That(session.PlayerActions, Is.Empty);
            Assert.That(session.PreparedCharges, Is.Empty);
        }

        [Test]
        public void ExecutionUsesActualRecipientAndIgnoresEnergyCosts()
        {
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Heal, new[] { ally.RuntimeId });
            Feedback.Executing(action, new[]
            {
                new CombatEvent(CombatEventKind.Action, actor.RuntimeId, "", 0, ""),
                new CombatEvent(CombatEventKind.Energy, actor.RuntimeId, actor.RuntimeId, -20, ""),
                new CombatEvent(CombatEventKind.Healing, actor.RuntimeId, ally.RuntimeId, 20, "")
            });
            Assert.That(Feedback.ArrowTargetId, Is.EqualTo(ally.RuntimeId));
            Assert.That(Feedback.Recipients.ContainsKey(actor.RuntimeId), Is.False);
            Assert.That(Feedback.Recipients[ally.RuntimeId], Is.EqualTo(CombatFeedbackKind.Healing));
            Feedback.Executing(action, new[] { new CombatEvent(CombatEventKind.Failed, actor.RuntimeId, "", 0, "") });
            Assert.That(Feedback.ActorId, Is.Null); Assert.That(Feedback.Arrow.IsVisible, Is.False);
        }

        [TestCase(CombatEventKind.Modifier)]
        [TestCase(CombatEventKind.StatusRemoved)]
        [TestCase(CombatEventKind.Energy)]
        public void SingleTargetSupportExecutionConnectsOnlyTheChosenRecipient(CombatEventKind kind)
        {
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique, new[] { ally.RuntimeId });
            Feedback.Executing(action, new[]
            {
                new CombatEvent(CombatEventKind.Action, actor.RuntimeId, "", 0, ""),
                new CombatEvent(kind, actor.RuntimeId, ally.RuntimeId, 20, ""),
                new CombatEvent(kind, actor.RuntimeId, actor.RuntimeId, 20, "")
            });
            Assert.That(Feedback.ArrowTargetId, Is.EqualTo(ally.RuntimeId));
            Assert.That(Feedback.Arrow.IsVisible, Is.True);
            Feedback.Executing(action, new[]
            {
                new CombatEvent(CombatEventKind.Action, actor.RuntimeId, "", 0, ""),
                new CombatEvent(kind, actor.RuntimeId, actor.RuntimeId, 20, "")
            });
            Assert.That(Feedback.Arrow.IsVisible, Is.False);
        }

        private TechniqueDefinition Technique(TechniqueTarget target, IReadOnlyList<TechniqueHitProfile> hits,
            IReadOnlyList<TechniqueEffectProfile> effects = null)
        {
            var technique = ScriptableObject.CreateInstance<TechniqueDefinition>(); temporary.Add(technique);
            technique.Configure("test.preview", "Preview", "Anteprima", "", "", 1, 25, 0, target, hits, effects);
            return technique;
        }
    }
}
