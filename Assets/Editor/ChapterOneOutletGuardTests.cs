using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneOutletGuardTests
    {
        private sealed class Fixture
        {
            public CombatSession session;
            public CombatantState[] party;
            public CombatantState[] enemies;
            public CombatantState Regulator => enemies[0];
            public CombatantState Pulsator => enemies[1];
            public CombatantState Jonah => party.Single(value => value.DefinitionId == "jonah");
        }

        private static Fixture Create(int seed = 1403, bool reverse = false)
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.OutletGuardPath);
            Assert.That(encounter, Is.Not.Null);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var ids = reverse ? new[] { "jonah", "kaelo" } : new[] { "kaelo", "jonah" };
            var party = ids.Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(1);
                return CombatantState.CreatePartyMember("party." + id, slot, definition, 1, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var enemies = encounter.Enemies.Select((entry, slot) => CombatantState.CreateEnemy("enemy." + slot,
                entry.Enemy.DisplayName.ItalianFallback, slot, entry.Enemy, 30, 100)).ToArray();
            var session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), seed);
            session.Start(encounter, party, enemies);
            return new Fixture { session = session, party = party, enemies = enemies };
        }

        private static void BeginRound(Fixture f, CombatCommandType command = CombatCommandType.Defend)
        {
            foreach (var member in f.party.Where(value => !value.IsDefeated))
                Assert.That(f.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, command), out var error), Is.True, error);
            Assert.That(f.session.PrepareRound(), Is.True); f.session.BeginResolution();
        }

        private static CombatActionSelection Action(Fixture f, CombatantState actor) =>
            f.session.EnemyActions.Single(value => value.ActorRuntimeId == actor.RuntimeId);

        private static void Round(Fixture f)
        {
            BeginRound(f);
            foreach (var action in f.session.Timeline) f.session.ResolveAction(action);
            f.session.FinishRound();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FrozenIntentTargetsJonahRegardlessOfSlotWithoutPayingDuringPlanning(bool reverse)
        {
            var f = Create(reverse: reverse); var intent = Action(f, f.Pulsator);
            Assert.That(intent.TargetRuntimeIds.Single(), Is.EqualTo(f.Jonah.RuntimeId));
            Assert.That(Action(f, f.Regulator).TargetRuntimeIds.Single(), Is.EqualTo(f.Pulsator.RuntimeId));
            BeginRound(f); f.session.ReturnToSelection(); f.session.UndoLastPlayerAction();
            Assert.That(Action(f, f.Pulsator), Is.SameAs(intent));
            Assert.That(f.enemies.All(value => value.Energy == 30), Is.True);
            Assert.That(f.session.PreparedCharges, Is.Empty); Assert.That(f.Pulsator.HasStatus("protected"), Is.False);
        }

        [Test]
        public void ActualPreparationFallsBackToKaeloButReleaseNeverRetargetsOrRepays()
        {
            var f = Create(); BeginRound(f); f.Jonah.SetHealthAfterBattle(0);
            var prepared = f.session.ResolveAction(Action(f, f.Pulsator));
            Assert.That(prepared.Events.Single(value => value.Kind == CombatEventKind.ChargePrepared).TargetRuntimeId, Is.EqualTo("party.kaelo"));
            Assert.That(f.Pulsator.Energy, Is.EqualTo(5));
            Assert.That(prepared.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            f.session.FinishRound(); f.Jonah.SetHealthAfterBattle(f.Jonah.MaximumHealth);
            f.party.Single(value => value.DefinitionId == "kaelo").SetHealthAfterBattle(0); BeginRound(f);
            var release = f.session.ResolveAction(Action(f, f.Pulsator));
            Assert.That(release.Events.Count(value => value.Kind == CombatEventKind.ChargeCancelled), Is.EqualTo(1));
            Assert.That(release.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(f.Pulsator.Energy, Is.EqualTo(5)); Assert.That(f.session.PreparedCharges, Is.Empty);
        }

        [Test]
        public void ProtectionSurvivesRegulatorKoAndExpiresOnlyAfterItsTwoFollowingRounds()
        {
            var f = Create(); BeginRound(f);
            var result = f.session.ResolveAction(Action(f, f.Regulator));
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.StatusApplied && value.Detail == "protected"), Is.True);
            Assert.That(f.Regulator.Energy, Is.EqualTo(5)); f.Regulator.SetHealthAfterBattle(0);
            Assert.That(f.Pulsator.HasStatus("protected"), Is.True);
            f.session.FinishRound(); Assert.That(f.Pulsator.Statuses.Single().RemainingRounds, Is.EqualTo(2));
            Round(f); Assert.That(f.Pulsator.Statuses.Single().RemainingRounds, Is.EqualTo(1));
            Round(f); Assert.That(f.Pulsator.HasStatus("protected"), Is.False);
        }

        [Test]
        public void InvalidSupportDoesNotSpendEnergyAndCasterKoCancelsChargeImmediately()
        {
            var f = Create(); BeginRound(f); f.Pulsator.SetHealthAfterBattle(0);
            f.session.ResolveAction(Action(f, f.Regulator)); Assert.That(f.Regulator.Energy, Is.EqualTo(30));
            Assert.That(f.Regulator.HasStatus("protected"), Is.False);
            f = Create(); Round(f); BeginRound(f); f.Pulsator.SetHealthAfterBattle(0);
            var result = f.session.ResolveAction(f.session.PlayerActions[0]);
            Assert.That(result.Events.Count(value => value.Kind == CombatEventKind.ChargeCancelled), Is.EqualTo(1));
            Assert.That(f.session.PreparedCharges, Is.Empty);
        }

        [Test]
        public void ImpulseUsesRecoveredEnergyNoEarlierThanRoundFiveAndOnlyOnce()
        {
            var f = Create(); Round(f); Assert.That(f.Pulsator.Energy, Is.EqualTo(5));
            Round(f); Assert.That(f.Pulsator.Energy, Is.EqualTo(5));
            for (int round = 3; round <= 4; round++)
            {
                Assert.That(Action(f, f.Pulsator).Command, Is.EqualTo(CombatCommandType.Attack)); Round(f);
            }
            Assert.That(f.session.RoundNumber, Is.EqualTo(5)); Assert.That(f.Pulsator.Energy, Is.EqualTo(25));
            Assert.That(Action(f, f.Pulsator).Technique.TechniqueId, Is.EqualTo("c1.outlet_pressure_impulse"));
            BeginRound(f); var result = f.session.ResolveAction(Action(f, f.Pulsator));
            Assert.That(f.Pulsator.Energy, Is.Zero);
            foreach (var applied in result.Events.Where(value => value.Kind == CombatEventKind.StatusApplied && value.Detail == "slowed"))
            {
                Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.Damage && value.TargetRuntimeId == applied.TargetRuntimeId), Is.True);
                Assert.That(f.session.FindCombatant(applied.TargetRuntimeId).Statuses.Single(value => value.Definition.StatusId == "slowed").RemainingRounds, Is.EqualTo(1));
            }
            f.session.FinishRound(); Assert.That(Action(f, f.Pulsator).Command, Is.EqualTo(CombatCommandType.Attack));
            Round(f); Assert.That(f.party.All(value => !value.HasStatus("slowed")), Is.True);
            for (int round = 7; round <= 9; round++)
            {
                foreach (var member in f.party) member.SetHealthAfterBattle(member.MaximumHealth);
                Assert.That(Action(f, f.Pulsator).Command, Is.EqualTo(CombatCommandType.Attack)); Round(f);
            }
            Assert.That(f.Pulsator.Energy, Is.GreaterThanOrEqualTo(25));
            Assert.That(Action(f, f.Pulsator).Command, Is.EqualTo(CombatCommandType.Attack), "Enough Energy must not allow a second impulse.");
        }

        [Test]
        public void ImpulseNeverSlowsMissedTargetsAcrossSeeds()
        {
            bool hit = false, missed = false;
            for (int seed = 0; seed < 150; seed++)
            {
                var f = Create(seed);
                while (f.session.RoundNumber < 5)
                {
                    foreach (var member in f.party) member.SetHealthAfterBattle(member.MaximumHealth);
                    Round(f);
                }
                BeginRound(f, CombatCommandType.Dodge);
                foreach (var action in f.session.PlayerActions) f.session.ResolveAction(action);
                var result = f.session.ResolveAction(Action(f, f.Pulsator));
                foreach (var member in f.party)
                {
                    bool damaged = result.Events.Any(value => value.TargetRuntimeId == member.RuntimeId && value.Kind == CombatEventKind.Damage);
                    Assert.That(member.HasStatus("slowed"), Is.EqualTo(damaged), "Seed " + seed);
                    if (damaged) hit = true; else missed = true;
                }
            }
            Assert.That(hit && missed, Is.True);
        }

        [TestCase(CombatCommandType.Defend)]
        [TestCase(CombatCommandType.Dodge)]
        public void ScaricaObeysAccuracyAndNeverCrits(CombatCommandType stance)
        {
            bool missed = false, hit = false;
            for (int seed = 0; seed < 150; seed++)
            {
                var f = Create(seed); Round(f); BeginRound(f, stance);
                foreach (var action in f.session.PlayerActions) f.session.ResolveAction(action);
                var result = f.session.ResolveAction(Action(f, f.Pulsator));
                Assert.That(result.Events.Any(value => value.Critical), Is.False);
                Assert.That(f.Pulsator.Energy, Is.EqualTo(5));
                hit |= result.Events.Any(value => value.Kind == CombatEventKind.Damage);
                missed |= result.Events.Any(value => value.Kind == CombatEventKind.Miss || value.Kind == CombatEventKind.Dodge);
            }
            Assert.That(hit && missed, Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void EitherKillOrderWinsWithoutWaitingForImpulseAndFreshAttemptClearsState(int first)
        {
            var f = Create(); Round(f); BeginRound(f); f.enemies[first].SetHealthAfterBattle(0);
            f.session.ResolveAction(f.session.PlayerActions[0]); Assert.That(f.session.Outcome, Is.EqualTo(CombatOutcome.None));
            f.enemies[1 - first].SetHealthAfterBattle(0); f.session.ResolveAction(f.session.PlayerActions[1]);
            Assert.That(f.session.Outcome, Is.EqualTo(CombatOutcome.Victory));
            var fresh = Create(); f.session.Start(fresh.session.Encounter, fresh.party, fresh.enemies);
            Assert.That(f.session.PreparedCharges, Is.Empty); Assert.That(f.session.RoundNumber, Is.EqualTo(1));
            Assert.That(f.session.Enemies.All(value => value.Energy == 30 && value.Statuses.Count == 0), Is.True);
        }

        [Test]
        public void LocalDefinitionsRewardsAndFormationAreCanonical()
        {
            var f = Create(); Assert.That(f.Regulator.MaximumHealth, Is.EqualTo(110)); Assert.That(f.Pulsator.MaximumHealth, Is.EqualTo(90));
            Assert.That(new[] { f.Regulator.BaseStats.attack, f.Regulator.BaseStats.defense, f.Regulator.BaseStats.technique,
                f.Regulator.BaseStats.speed, f.Regulator.BaseStats.accuracy, f.Regulator.BaseStats.evasion }, Is.EqualTo(new[] { 18, 24, 18, 12, 99, 2 }));
            Assert.That(new[] { f.Pulsator.BaseStats.attack, f.Pulsator.BaseStats.defense, f.Pulsator.BaseStats.technique,
                f.Pulsator.BaseStats.speed, f.Pulsator.BaseStats.accuracy, f.Pulsator.BaseStats.evasion }, Is.EqualTo(new[] { 17, 14, 22, 18, 99, 6 }));
            Assert.That(f.enemies.All(value => value.Level == 3 && value.EnemyDefinition.BodyKind == CombatBodyKind.Artificial &&
                value.EnemyDefinition.BasicAttackType == DamageType.Angelic && value.EnemyDefinition.BaseCriticalChance == 0.03f), Is.True);
            var discharge = f.Pulsator.EnemyDefinition.Techniques.Single(value => value.RequiresPreparation);
            Assert.That(discharge.EnergyCost, Is.EqualTo(25)); Assert.That(discharge.AllowCritical, Is.False);
            Assert.That(discharge.Hits.Single().Coefficient, Is.EqualTo(1.4f));
            Assert.That(discharge.Hits.Single().ScalingStat, Is.EqualTo(CombatScalingStat.Technique));
            Assert.That(discharge.Hits.Single().DamageType, Is.EqualTo(DamageType.Angelic));
            Assert.That(discharge.Hits.Single().BaseAccuracy, Is.EqualTo(100));
            var impulse = f.Pulsator.EnemyDefinition.Techniques.Single(value => !value.RequiresPreparation);
            Assert.That(impulse.EnergyCost, Is.EqualTo(25)); Assert.That(impulse.OncePerBattle, Is.True);
            Assert.That(impulse.Target, Is.EqualTo(TechniqueTarget.AllEnemies)); Assert.That(impulse.Hits.Single().Coefficient, Is.EqualTo(0.6f));
            Assert.That(impulse.Effects.Single().DurationRounds, Is.EqualTo(1)); Assert.That(impulse.Effects.Single().RequiresSuccessfulHit, Is.True);
            Assert.That(f.session.BaseExperienceReward, Is.EqualTo(100)); Assert.That(f.session.BronzeReward, Is.EqualTo(34));
            Assert.That(f.session.Encounter.EscapeChance, Is.EqualTo(0.75f));
            Assert.That(f.session.Encounter.ItemRewards.Single().ItemId, Is.EqualTo("linen_bandage"));
            Assert.That(f.session.Encounter.ItemRewards.Single().Quantity, Is.EqualTo(1));
            Assert.That(f.session.Encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
            Assert.That(f.session.Encounter.AllowsParty(new[] { "kaelo" }), Is.False);
            Assert.That(f.session.Encounter.AllowsParty(new[] { "kaelo", "arua" }), Is.False);
            Assert.That(AssetDatabase.LoadAssetAtPath<StatusDefinition>("Assets/GameData/Combat/Statuses/slowed.asset").DefaultDurationRounds, Is.EqualTo(2));
        }

        [Test]
        public void VisibleGuardHasSafePreparationAndCannotCompleteDamOrExit()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var actor = nodes.Select(value => value.GetComponent<WorldEncounterActor>()).Single(value => value != null && value.WorldEncounterId == ChapterOneVeinsContentBuilder.OutletGuardId);
                var data = new SerializedObject(actor);
                Assert.That(data.FindProperty("safeReturnPoint").objectReferenceValue, Is.Not.Null);
                var safe = (Transform)data.FindProperty("safeReturnPoint").objectReferenceValue;
                VeinsApprovedLayoutBuilder.ReadLayout();
                Assert.That(Vector3.Distance(safe.position, VeinsApprovedLayoutBuilder.At(109.5f,62) + Vector3.up * .03f), Is.LessThan(.001f));
                Assert.That(safe.position.z, Is.LessThan(actor.transform.position.z - 5), "The approved approach is south of the P contact volume.");
                Assert.That(actor.transform.position.z, Is.GreaterThan(nodes.Single(value => value.name == "Uscita Nodo").position.z));
                var visible = actor.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled &&
                    renderer.GetComponent<DiviniumShardana.Gameplay.CharacterGroundShadow>() == null).ToArray();
                Assert.That(visible.Length, Is.EqualTo(2));
                Assert.That(visible.All(renderer => renderer is SpriteRenderer), Is.True);
                Assert.That(nodes.Select(value => value.GetComponent<ContextualWorldInteractable>()).Single(a => a != null && a.InteractionId == ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant())
                    .GetComponent<StorySequenceInteractable>(), Is.Null);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/OutletGuardApproach.asset");
            Assert.That(dialogue.Nodes.Count(value => value.type == DialogueNodeType.Line), Is.EqualTo(3));
            Assert.That(dialogue.Nodes.SelectMany(value => value.events), Is.Empty);
        }
    }
}
