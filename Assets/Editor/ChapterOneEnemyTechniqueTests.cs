using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneEnemyTechniqueTests
    {
        private const string Root = "Assets/GameData/Combat/";
        private static readonly string[] StoryIds = {
            "gf01_ordeal", "gf01_veins_patrol", "gf01_veins_checkpoint",
            "gf01_veins_outlet_guard", "gf01_veins_maintenance_elite"
        };
        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CombatContentCatalog Content => Load<CombatContentCatalog>(Root + "CombatContentCatalog.asset");
        private static EncounterDefinition Encounter(string id) => Content.FindEncounter(id);

        private sealed class Fixture
        {
            public CombatSession session;
            public CombatantState[] party, enemies;
            public CombatantState Member(string id) => party.Single(actor => actor.DefinitionId == id);
            public CombatActionSelection Planned(string id) => session.EnemyActions.Single(action =>
                session.FindCombatant(action.ActorRuntimeId).DefinitionId == id);
        }

        private static Fixture Create(string id, bool reverse = false, int seed = 1403)
        {
            var encounter = Encounter(id);
            var characters = Load<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            string[] ids = id == "gf01_ordeal" ? new[] { "kaelo" }
                : reverse ? new[] { "jonah", "kaelo" } : new[] { "kaelo", "jonah" };
            var party = ids.Select((character, slot) => {
                var definition = characters.Find(character); var stats = definition.CalculateStats(3);
                return CombatantState.CreatePartyMember("c1-enemy-test." + character, slot, definition,
                    3, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var definitions = encounter.Enemies.SelectMany(entry => Enumerable.Repeat(entry.Enemy, entry.Count));
            var enemies = definitions.Select((definition, slot) => CombatantState.CreateEnemy(
                "c1-enemy-test.enemy." + slot, definition.DisplayName.ItalianFallback, slot, definition, 30, 100)).ToArray();
            var session = new CombatSession(Load<CombatBalanceProfile>(Root + "CombatBalance_Normal.asset"), seed, Content);
            session.Start(encounter, party, enemies);
            return new Fixture { session = session, party = party, enemies = enemies };
        }

        private static void Begin(Fixture fixture, CombatCommandType command = CombatCommandType.Defend)
        {
            foreach (var member in fixture.party.Where(member => !member.IsDefeated))
                Assert.That(fixture.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, command), out string error), Is.True, error);
            Assert.That(fixture.session.PrepareRound(), Is.True);
            fixture.session.BeginResolution();
        }

        private static List<CombatEvent> Round(Fixture fixture, CombatCommandType command = CombatCommandType.Defend)
        {
            Begin(fixture, command);
            var events = new List<CombatEvent>();
            foreach (var action in fixture.session.Timeline.ToArray())
                events.AddRange(fixture.session.ResolveAction(action).Events);
            events.AddRange(fixture.session.FinishRound().Events);
            return events;
        }

        [TestCase("gf01_ordeal", "ordeal_warrior", false, 36, 11, "")]
        [TestCase("gf01_veins_patrol", "concord_guard_c1_patrol,pressure_regulator_c1_patrol", true, 60, 20, "linen_bandage")]
        [TestCase("gf01_veins_checkpoint", "concord_guard_c1_shield,concord_guard_c1_pole", true, 80, 26, "linen_bandage")]
        [TestCase("gf01_veins_outlet_guard", "pressure_regulator_c1_outlet,vein_pulsator_c1_outlet", true, 100, 34, "linen_bandage")]
        [TestCase("gf01_veins_maintenance_elite", "pressure_regulator_c1_maintenance_elite", false, 90, 36, "white_fragment")]
        public void CanonicalFormationsKeepTheirOwnProfilesEscapeAndRewards(string id, string enemies, bool escape, int experience, int bronze, string item)
        {
            var fixture = Create(id); var encounter = fixture.session.Encounter;
            Assert.That(fixture.enemies.Select(enemy => enemy.DefinitionId), Is.EqualTo(enemies.Split(',')));
            Assert.That(encounter.EscapeAllowed, Is.EqualTo(escape));
            if (escape) Assert.That(encounter.EscapeChance, Is.EqualTo(.75f));
            Assert.That(fixture.session.BaseExperienceReward, Is.EqualTo(experience));
            Assert.That(fixture.session.BronzeReward, Is.EqualTo(bronze));
            Assert.That(encounter.ItemRewards.Select(reward => reward.ItemId),
                Is.EqualTo(string.IsNullOrEmpty(item) ? new string[0] : new[] { item }));
            Assert.That(encounter.ItemRewards.All(reward => reward.Quantity == 1), Is.True);
            if (id != "gf01_ordeal")
            {
                Assert.That(encounter.AllowsParty(new[] { "kaelo", "jonah" }), Is.True);
                Assert.That(encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
                Assert.That(encounter.AllowsParty(new[] { "kaelo" }), Is.False);
                Assert.That(encounter.FieldConditionName.ItalianFallback, Is.Null.Or.Empty);
            }
            // Ordalia's legacy values are not a new canonical reward or a normal victory contract.
        }

        [TestCase("concord_guard_c1_patrol", 1, 74, 15, 14, 10, 14, 96, 2)]
        [TestCase("pressure_regulator_c1_patrol", 1, 86, 13, 18, 14, 10, 99, 2)]
        [TestCase("concord_guard_c1_shield", 2, 90, 17, 18, 10, 13, 96, 2)]
        [TestCase("concord_guard_c1_pole", 2, 78, 19, 12, 10, 18, 96, 5)]
        [TestCase("pressure_regulator_c1_outlet", 3, 110, 18, 24, 18, 12, 99, 2)]
        [TestCase("vein_pulsator_c1_outlet", 3, 90, 17, 14, 22, 18, 99, 6)]
        [TestCase("pressure_regulator_c1_maintenance_elite", 3, 204, 18, 27, 18, 12, 99, 2)]
        public void ApprovedLocalProfilesDoNotReapplyFamilyOrEliteMultipliers(string id, int level,
            int health, int attack, int defense, int technique, int speed, int accuracy, int evasion)
        {
            var enemy = Content.FindEnemy(id); var stats = enemy.Stats;
            Assert.That(enemy.Level, Is.EqualTo(level));
            Assert.That(new[] { stats.maxHealth, stats.attack, stats.defense, stats.technique, stats.speed, stats.accuracy, stats.evasion },
                Is.EqualTo(new[] { health, attack, defense, technique, speed, accuracy, evasion }));
            Assert.That(enemy.BaseCriticalChance, Is.EqualTo(.03f));
            bool elite = id.EndsWith("maintenance_elite");
            Assert.That(enemy.IsElite, Is.EqualTo(elite));
            Assert.That(enemy.StatusResistance, Is.EqualTo(elite ? .25f : 0f));
        }

        [TestCase("concord_guard")]
        [TestCase("pressure_regulator")]
        [TestCase("vein_pulsator")]
        [TestCase("training_sentinel")]
        public void PrototypeOnlyProfilesAreNotPromotedToStoryEnemies(string id)
        {
            Assert.That(Content.FindEnemy(id), Is.Not.Null);
            Assert.That(StoryIds.SelectMany(story => Encounter(story).Enemies)
                .Any(entry => entry.Enemy.EnemyId == id), Is.False);
        }

        [Test]
        public void StoryUsesExactlyEightProfilesAndSevenSpecialTechniques()
        {
            var enemies = StoryIds.SelectMany(id => Encounter(id).Enemies).Select(entry => entry.Enemy).Distinct().ToArray();
            Assert.That(enemies.Length, Is.EqualTo(8));
            Assert.That(enemies.SelectMany(enemy => enemy.Techniques).Distinct().Select(technique => technique.TechniqueId), Is.EquivalentTo(new[] {
                "enemy.ordeal_ritual_slash", "enemy.ordeal_condemned_fury", "c1.checkpoint_lunge", "c1.outlet_discharge",
                "c1.outlet_pressure_impulse", "c1.outlet_redistribution", "c1.maintenance_discharge"
            }));
            foreach (var enemy in enemies)
            {
                int count = enemy.EnemyId == "ordeal_warrior" || enemy.EnemyId == "vein_pulsator_c1_outlet" ? 2
                    : enemy.EnemyId == "concord_guard_c1_patrol" || enemy.EnemyId == "concord_guard_c1_shield" ||
                      enemy.EnemyId == "pressure_regulator_c1_patrol" ? 0 : 1;
                Assert.That(enemy.Techniques.Count, Is.EqualTo(count), enemy.EnemyId);
                Assert.That(enemy.BasicAttackType, Is.EqualTo(enemy.BodyKind == CombatBodyKind.Artificial ? DamageType.Angelic : DamageType.Physical));
            }
        }

        [TestCase("c1_checkpoint_lunge", 25, 1.5f, DamageType.Physical, TechniqueTarget.SingleEnemy)]
        [TestCase("c1_outlet_discharge", 25, 1.4f, DamageType.Angelic, TechniqueTarget.SingleEnemy)]
        [TestCase("c1_maintenance_discharge", 40, 1.8f, DamageType.Neutral, TechniqueTarget.AllEnemies)]
        public void LocalChargesKeepCostsDamageAndNonCriticalNonInfallibleRules(string name, int cost, float coefficient, DamageType type, TechniqueTarget target)
        {
            var technique = Load<TechniqueDefinition>(Root + "Techniques/" + name + ".asset");
            Assert.That(technique.EnergyCost, Is.EqualTo(cost));
            Assert.That(technique.RequiresPreparation && technique.OncePerBattle && !technique.AllowCritical, Is.True);
            Assert.That(technique.Target, Is.EqualTo(target));
            Assert.That(technique.Hits.Count, Is.EqualTo(1));
            var hit = technique.Hits.Single();
            Assert.That(hit.Coefficient, Is.EqualTo(coefficient)); Assert.That(hit.DamageType, Is.EqualTo(type));
            Assert.That(hit.BaseAccuracy, Is.EqualTo(100)); Assert.That(hit.Infallible, Is.False);
            Assert.That(technique.Effects, Is.Empty);
        }

        [TestCase("gf01_veins_checkpoint", "concord_guard_c1_pole", "kaelo", false)]
        [TestCase("gf01_veins_checkpoint", "concord_guard_c1_pole", "kaelo", true)]
        [TestCase("gf01_veins_outlet_guard", "vein_pulsator_c1_outlet", "jonah", false)]
        [TestCase("gf01_veins_outlet_guard", "vein_pulsator_c1_outlet", "jonah", true)]
        public void SingleChargesUseIdentityAndOneActionPerRoundWithoutRepeating(string id, string charger, string target, bool reverse)
        {
            var fixture = Create(id, reverse); var enemy = fixture.enemies.Single(actor => actor.DefinitionId == charger);
            Assert.That(fixture.Planned(charger).TargetRuntimeIds.Single(), Is.EqualTo(fixture.Member(target).RuntimeId));
            Assert.That(fixture.session.PreparedCharges, Is.Empty); Assert.That(enemy.Energy, Is.EqualTo(30));
            var preparation = Round(fixture);
            Assert.That(preparation.Count(e => e.ActorRuntimeId == enemy.RuntimeId && e.Kind == CombatEventKind.ChargePrepared), Is.EqualTo(1));
            Assert.That(preparation.Any(e => e.ActorRuntimeId == enemy.RuntimeId && e.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(enemy.Energy, Is.EqualTo(5));
            Assert.That(fixture.Planned(charger).IsChargeRelease, Is.True);
            var release = Round(fixture);
            Assert.That(release.Count(e => e.ActorRuntimeId == enemy.RuntimeId && e.Kind == CombatEventKind.ChargeReleased), Is.EqualTo(1));
            Assert.That(release.Where(e => e.ActorRuntimeId == enemy.RuntimeId &&
                (e.Kind == CombatEventKind.Damage || e.Kind == CombatEventKind.Miss || e.Kind == CombatEventKind.Dodge))
                .Select(e => e.TargetRuntimeId), Is.EqualTo(new[] { fixture.Member(target).RuntimeId }));
            Assert.That(release.Any(e => e.ActorRuntimeId == enemy.RuntimeId && e.Critical), Is.False);
            Assert.That(enemy.Energy, Is.EqualTo(5)); Assert.That(fixture.session.PreparedCharges, Is.Empty);
            Assert.That(fixture.Planned(charger).Command, Is.EqualTo(CombatCommandType.Attack));
        }

        [TestCase("gf01_veins_checkpoint", "concord_guard_c1_pole", "kaelo", "jonah")]
        [TestCase("gf01_veins_outlet_guard", "vein_pulsator_c1_outlet", "jonah", "kaelo")]
        public void InitialChargeCanFallBackButReleaseCannotRetargetAKnockedOutRecipient(string id, string charger, string preferred, string other)
        {
            var initial = Create(id); initial.Member(preferred).ApplyDamage(initial.Member(preferred).MaximumHealth);
            Round(initial);
            Assert.That(initial.session.PreparedCharges.Single().TargetRuntimeIds.Single(), Is.EqualTo(initial.Member(other).RuntimeId));
            var fixedTarget = Create(id); Round(fixedTarget);
            fixedTarget.Member(preferred).ApplyDamage(fixedTarget.Member(preferred).MaximumHealth);
            var result = Round(fixedTarget);
            var enemy = fixedTarget.enemies.Single(actor => actor.DefinitionId == charger);
            Assert.That(result.Any(e => e.Kind == CombatEventKind.ChargeCancelled && e.ActorRuntimeId == enemy.RuntimeId), Is.True);
            Assert.That(result.Any(e => e.ActorRuntimeId == enemy.RuntimeId && e.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(enemy.Energy, Is.EqualTo(5));
        }

        [TestCase("gf01_veins_checkpoint", "concord_guard_c1_pole")]
        [TestCase("gf01_veins_outlet_guard", "vein_pulsator_c1_outlet")]
        public void KnockedOutChargerHasNoReleaseAndItsPartnerDoesNotRetreat(string id, string charger)
        {
            var fixture = Create(id); Round(fixture);
            var enemy = fixture.enemies.Single(actor => actor.DefinitionId == charger);
            enemy.ApplyDamage(enemy.MaximumHealth);
            var result = Round(fixture);
            Assert.That(fixture.session.Outcome, Is.EqualTo(CombatOutcome.None));
            Assert.That(fixture.session.PreparedCharges, Is.Empty);
            Assert.That(result.Any(e => e.ActorRuntimeId == enemy.RuntimeId && e.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(fixture.enemies.Count(actor => !actor.IsDefeated), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OutletProtectionLastsTwoOrdinaryRoundsEvenIfItsProviderIsDefeated(bool defeatProvider)
        {
            var fixture = Create("gf01_veins_outlet_guard");
            var regulator = fixture.enemies.Single(actor => actor.DefinitionId == "pressure_regulator_c1_outlet");
            var pulsator = fixture.enemies.Single(actor => actor.DefinitionId == "vein_pulsator_c1_outlet");
            Assert.That(fixture.Planned(regulator.DefinitionId).TargetRuntimeIds.Single(), Is.EqualTo(pulsator.RuntimeId));
            Assert.That(pulsator.HasStatus("protected"), Is.False);
            Round(fixture);
            Assert.That(regulator.Energy, Is.EqualTo(5));
            Assert.That(pulsator.FindStatus("protected").RemainingRounds, Is.EqualTo(2));
            Assert.That(pulsator.GetDamageTakenMultiplier(), Is.EqualTo(.8f).Within(.0001f));
            if (defeatProvider) regulator.ApplyDamage(regulator.MaximumHealth);
            Round(fixture); Assert.That(pulsator.FindStatus("protected").RemainingRounds, Is.EqualTo(1));
            Round(fixture); Assert.That(pulsator.HasStatus("protected"), Is.False);
            if (!defeatProvider) Assert.That(fixture.Planned(regulator.DefinitionId).Command, Is.EqualTo(CombatCommandType.Attack));
        }

        [Test]
        public void RedistributionDoesNotSpendEnergyOnARecipientDefeatedBeforeExecution()
        {
            var fixture = Create("gf01_veins_outlet_guard"); Begin(fixture);
            var regulator = fixture.enemies.Single(actor => actor.DefinitionId == "pressure_regulator_c1_outlet");
            var pulsator = fixture.enemies.Single(actor => actor.DefinitionId == "vein_pulsator_c1_outlet");
            pulsator.ApplyDamage(pulsator.MaximumHealth);
            var result = fixture.session.ResolveAction(fixture.Planned(regulator.DefinitionId));
            Assert.That(regulator.Energy, Is.EqualTo(30));
            Assert.That(regulator.HasUsedTechnique("c1.outlet_redistribution"), Is.False);
            Assert.That(string.IsNullOrEmpty(result.ExecutedTechniqueId), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PulsatorEarnsItsImpulseAfterTwoBasicsAndDoesNotRepeatIt(bool reverse)
        {
            var fixture = Create("gf01_veins_outlet_guard", reverse);
            var pulsator = fixture.enemies.Single(actor => actor.DefinitionId == "vein_pulsator_c1_outlet");
            for (int round = 1; round <= 8; round++)
            {
                var action = fixture.Planned(pulsator.DefinitionId);
                if (round == 1) Assert.That(action.Technique.TechniqueId, Is.EqualTo("c1.outlet_discharge"));
                else if (round == 2) Assert.That(action.IsChargeRelease, Is.True);
                else if (round == 5) Assert.That(action.Technique.TechniqueId, Is.EqualTo("c1.outlet_pressure_impulse"));
                else Assert.That(action.Command, Is.EqualTo(CombatCommandType.Attack));
                Round(fixture);
                if (round == 1 || round == 2) Assert.That(pulsator.Energy, Is.EqualTo(5));
                if (round == 4) Assert.That(pulsator.Energy, Is.EqualTo(25));
                if (round == 5) Assert.That(pulsator.Energy, Is.Zero);
            }
            Assert.That(pulsator.HasUsedTechnique("c1.outlet_pressure_impulse"), Is.True);
        }

        [Test]
        public void UnaffordableImpulseFallsBackToBasicAttackWithoutBorrowingEnergy()
        {
            var fixture = Create("gf01_veins_outlet_guard");
            var pulsator = fixture.enemies.Single(actor => actor.DefinitionId == "vein_pulsator_c1_outlet");
            for (int round = 1; round <= 3; round++) Round(fixture);
            pulsator.SpendEnergy(pulsator.Energy); Round(fixture);
            Assert.That(fixture.session.RoundNumber, Is.EqualTo(5));
            Assert.That(pulsator.Energy, Is.EqualTo(10));
            Assert.That(fixture.Planned(pulsator.DefinitionId).Command, Is.EqualTo(CombatCommandType.Attack));
        }

        [TestCase(7)]
        [TestCase(1403)]
        public void ImpulseSlowsOnlyLandedTargetsForOneOrdinaryRound(int seed)
        {
            var fixture = Create("gf01_veins_outlet_guard", seed: seed);
            var pulsator = fixture.enemies.Single(actor => actor.DefinitionId == "vein_pulsator_c1_outlet");
            for (int round = 1; round <= 4; round++) Round(fixture);
            var events = Round(fixture);
            foreach (var member in fixture.party)
            {
                bool hit = events.Any(e => e.ActorRuntimeId == pulsator.RuntimeId && e.TargetRuntimeId == member.RuntimeId && e.Kind == CombatEventKind.Damage);
                Assert.That(member.HasStatus("slowed"), Is.EqualTo(hit));
                if (hit) Assert.That(member.FindStatus("slowed").RemainingRounds, Is.EqualTo(1));
            }
            Round(fixture);
            Assert.That(fixture.party.All(member => !member.HasStatus("slowed")), Is.True);
        }

        [Test]
        public void LocalImpulseAndRedistributionKeepTheirOwnEffectsInsteadOfPrototypeEffects()
        {
            var impulse = Load<TechniqueDefinition>(Root + "Techniques/c1_outlet_pressure_impulse.asset");
            Assert.That(impulse.EnergyCost, Is.EqualTo(25));
            Assert.That(impulse.OncePerBattle && !impulse.RequiresPreparation, Is.True);
            Assert.That(impulse.Target, Is.EqualTo(TechniqueTarget.AllEnemies));
            Assert.That(impulse.Hits.Single().Coefficient, Is.EqualTo(.6f));
            Assert.That(impulse.Hits.Single().ScalingStat, Is.EqualTo(CombatScalingStat.Technique));
            Assert.That(impulse.Hits.Single().DamageType, Is.EqualTo(DamageType.Angelic));
            Assert.That(impulse.Effects.Single().Status.StatusId, Is.EqualTo("slowed"));
            Assert.That(impulse.Effects.Single().DurationRounds, Is.EqualTo(1));
            Assert.That(impulse.Effects.Single().RequiresSuccessfulHit, Is.True);
            var support = Load<TechniqueDefinition>(Root + "Techniques/c1_outlet_redistribution.asset");
            Assert.That(support.EnergyCost, Is.EqualTo(25));
            Assert.That(support.OncePerBattle && !support.RequiresPreparation, Is.True);
            Assert.That(support.Hits, Is.Empty);
            Assert.That(support.Effects.Single().EffectKind, Is.EqualTo(TechniqueEffectKind.ApplyStatus));
            Assert.That(support.Effects.Single().Status.StatusId, Is.EqualTo("protected"));
            Assert.That(support.Effects.Single().DurationRounds, Is.EqualTo(2));
        }

        private static List<CombatEvent> ForcedWarriorRound(Fixture fixture, TechniqueDefinition technique,
            CombatCommandType partyCommand = CombatCommandType.Defend)
        {
            Begin(fixture, partyCommand);
            var timeline = (List<CombatActionSelection>)typeof(CombatSession)
                .GetField("timeline", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(fixture.session);
            var warrior = fixture.enemies.Single();
            var original = timeline.Single(action => action.ActorRuntimeId == warrior.RuntimeId);
            var command = new CombatActionSelection(warrior.RuntimeId, technique == null ? CombatCommandType.Attack : CombatCommandType.Technique,
                new[] { technique != null && technique.Target == TechniqueTarget.Self ? warrior.RuntimeId : fixture.party[0].RuntimeId }, technique);
            timeline[timeline.IndexOf(original)] = command;
            var events = new List<CombatEvent>();
            foreach (var action in timeline.ToArray()) events.AddRange(fixture.session.ResolveAction(action).Events);
            events.AddRange(fixture.session.FinishRound().Events);
            return events;
        }

        [TestCase(CombatCommandType.Defend)]
        [TestCase(CombatCommandType.Dodge)]
        public void WarriorRitualSlashPaysItsLegacyCostAndBleedsOnlyOnSuccessfulHit(CombatCommandType command)
        {
            var slash = Load<TechniqueDefinition>(Root + "EnemyTechniques/ordeal_ritual_slash.asset");
            Assert.That(slash.EnergyCost, Is.EqualTo(25));
            Assert.That(slash.Hits.Single().Coefficient, Is.EqualTo(1.15f));
            Assert.That(slash.Hits.Single().DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(slash.Effects.Single().Status.StatusId, Is.EqualTo("bleeding"));
            Assert.That(slash.Effects.Single().RequiresSuccessfulHit, Is.True);
            for (int seed = 0; seed < 20; seed++)
            {
                var fixture = Create("gf01_ordeal", seed: seed);
                var events = ForcedWarriorRound(fixture, slash, command);
                bool hit = events.Any(e => e.Kind == CombatEventKind.Damage && e.ActorRuntimeId == fixture.enemies[0].RuntimeId);
                Assert.That(fixture.enemies[0].Energy, Is.EqualTo(5));
                Assert.That(fixture.party[0].HasStatus("bleeding"), Is.EqualTo(hit));
            }
        }

        [Test]
        public void WarriorFuryUsesEarnedEnergyAndAppliesOneOrdinarySelfBuffWithoutHealing()
        {
            var fixture = Create("gf01_ordeal"); var warrior = fixture.enemies[0];
            var fury = Load<TechniqueDefinition>(Root + "EnemyTechniques/ordeal_condemned_fury.asset");
            Assert.That(fury.EnergyCost, Is.EqualTo(40)); Assert.That(fury.Hits, Is.Empty);
            Assert.That(fury.Target, Is.EqualTo(TechniqueTarget.Self));
            ForcedWarriorRound(fixture, null);
            Assert.That(warrior.Energy, Is.EqualTo(40));
            int health = warrior.CurrentHealth;
            var events = ForcedWarriorRound(fixture, fury);
            Assert.That(warrior.Energy, Is.Zero); Assert.That(warrior.CurrentHealth, Is.EqualTo(health));
            Assert.That(warrior.HasStatus("vigor"), Is.True);
            Assert.That(warrior.FindStatus("vigor").RemainingRounds, Is.EqualTo(3));
            Assert.That(events.Any(e => e.ActorRuntimeId == warrior.RuntimeId && e.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(fixture.party[0].HasStatus("vigor"), Is.False);
        }

        [TestCase("gf01_veins_patrol")]
        [TestCase("gf01_veins_checkpoint")]
        [TestCase("gf01_veins_outlet_guard")]
        public void EitherEnemyCanBeDefeatedFirstButVictoryRequiresBoth(string id)
        {
            for (int first = 0; first < 2; first++)
            {
                var fixture = Create(id); fixture.enemies[first].ApplyDamage(fixture.enemies[first].MaximumHealth);
                Round(fixture); Assert.That(fixture.session.Outcome, Is.EqualTo(CombatOutcome.None));
                fixture.enemies[1 - first].ApplyDamage(fixture.enemies[1 - first].MaximumHealth);
                Round(fixture); Assert.That(fixture.session.Outcome, Is.EqualTo(CombatOutcome.Victory));
                Assert.That(fixture.session.PreparedCharges, Is.Empty);
            }
        }

        [Test]
        public void VeinsSceneReferencesItsSixApprovedEncountersWithoutRespawn()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var actors = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<WorldEncounterActor>(true)).ToArray();
                Assert.That(actors.Select(actor => actor.Encounter.EncounterId), Is.EquivalentTo(new[] {
                    "gf01_veins_patrol", ChapterOneVeinsContentBuilder.CheckpointId,
                    ChapterOneVeinsContentBuilder.OutletGuardId, VeinsBestiaryContentBuilder.LegacySlotId,
                    "gf01_veins_colony", "gf01_veins_blob" }));
                Assert.That(actors.All(actor => actor.RespawnMode == WorldEncounterRespawnMode.None), Is.True);
                Assert.That(actors.Select(actor => actor.WorldEncounterId).Distinct().Count(), Is.EqualTo(6));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
