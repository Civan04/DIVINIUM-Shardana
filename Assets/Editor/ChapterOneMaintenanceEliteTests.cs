using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Inventory;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneMaintenanceEliteTests
    {
        private sealed class Fixture
        {
            public CombatSession session;
            public CombatantState[] party;
            public CombatantState enemy;
        }

        private static Fixture Create(int seed = 1501, bool reverse = false)
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.MaintenanceElitePath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var party = (reverse ? new[] { "jonah", "kaelo" } : new[] { "kaelo", "jonah" }).Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(3);
                return CombatantState.CreatePartyMember("party." + id, slot, definition, 3, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var enemy = CombatantState.CreateEnemy("enemy.0", "Custode", 0, encounter.Enemies.Single().Enemy, 30, 100);
            var session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), seed,
                AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset"));
            session.Start(encounter, party, new[] { enemy });
            return new Fixture { session = session, party = party, enemy = enemy };
        }

        private static CombatActionSelection EnemyAction(Fixture f) => f.session.EnemyActions.Single();
        private static void Begin(Fixture f, CombatCommandType command = CombatCommandType.Defend)
        {
            foreach (var member in f.party.Where(value => !value.IsDefeated))
                Assert.That(f.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, command), out var error), Is.True, error);
            Assert.That(f.session.PrepareRound(), Is.True); f.session.BeginResolution();
        }
        private static void Round(Fixture f)
        {
            Begin(f); foreach (var action in f.session.Timeline) f.session.ResolveAction(action); f.session.FinishRound();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AreaChargePaysOnceFreezesBothTargetsAndDoesNotRepeat(bool reverse)
        {
            var f = Create(reverse: reverse);
            Assert.That(EnemyAction(f).Command, Is.EqualTo(CombatCommandType.Defend));
            Round(f); Assert.That(f.enemy.Energy, Is.EqualTo(45));
            var planned = EnemyAction(f);
            foreach (var member in f.party)
                Assert.That(f.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _), Is.True);
            Assert.That(f.session.PrepareRound(), Is.True);
            Assert.That(f.session.ReturnToSelection(), Is.True); Assert.That(f.session.UndoLastPlayerAction(), Is.True);
            Assert.That(EnemyAction(f), Is.SameAs(planned)); Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(f.enemy.Energy, Is.EqualTo(45));
            foreach (var member in f.party)
                if (!f.session.PlayerActions.Any(action => action.ActorRuntimeId == member.RuntimeId))
                    Assert.That(f.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _), Is.True);
            Assert.That(f.session.PrepareRound(), Is.True); f.session.BeginResolution();
            var prepared = f.session.ResolveAction(EnemyAction(f));
            Assert.That(prepared.Events.Count(value => value.Kind == CombatEventKind.ChargePrepared), Is.EqualTo(1));
            Assert.That(prepared.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(f.session.PreparedCharges.Single().TargetRuntimeIds, Is.EquivalentTo(f.party.Select(value => value.RuntimeId)));
            Assert.That(f.enemy.Energy, Is.EqualTo(5)); f.session.FinishRound(); Begin(f);
            var released = f.session.ResolveAction(EnemyAction(f));
            Assert.That(released.Events.Count(value => value.Kind == CombatEventKind.ChargeReleased), Is.EqualTo(1));
            Assert.That(released.Events.Where(value => value.Kind == CombatEventKind.Damage || value.Kind == CombatEventKind.Miss ||
                value.Kind == CombatEventKind.Dodge).Select(value => value.TargetRuntimeId), Is.EquivalentTo(f.party.Select(value => value.RuntimeId)));
            Assert.That(released.Events.Any(value => value.Critical), Is.False);
            Assert.That(f.enemy.Energy, Is.EqualTo(5)); Assert.That(f.session.PreparedCharges, Is.Empty);
            f.session.FinishRound();
            for (int round = 4; round <= 10; round++)
            {
                foreach (var member in f.party) member.SetHealthAfterBattle(member.MaximumHealth);
                Assert.That(EnemyAction(f).Command, Is.EqualTo(CombatCommandType.Attack)); Round(f);
            }
            Assert.That(f.enemy.Energy, Is.GreaterThanOrEqualTo(40));
            Assert.That(EnemyAction(f).Command, Is.EqualTo(CombatCommandType.Attack));
        }

        [Test]
        public void FixedAreaTargetsSkipKoAndDoNotAddARecoveredUntargetedMember()
        {
            var f = Create(); Round(f); f.party[1].SetHealthAfterBattle(0); Begin(f);
            f.session.ResolveAction(EnemyAction(f));
            Assert.That(f.session.PreparedCharges.Single().TargetRuntimeIds, Is.EqualTo(new[] { f.party[0].RuntimeId }));
            f.session.FinishRound(); f.party[1].SetHealthAfterBattle(f.party[1].MaximumHealth); Begin(f);
            f.party[0].SetHealthAfterBattle(0);
            var result = f.session.ResolveAction(EnemyAction(f));
            Assert.That(result.Events.Count(value => value.Kind == CombatEventKind.ChargeCancelled), Is.EqualTo(1));
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(f.enemy.Energy, Is.EqualTo(5));
        }

        [Test]
        public void OneFixedTargetKoStillAllowsTheOtherToReceiveTheRelease()
        {
            var f = Create(); Round(f); Round(f); Begin(f); f.party[0].SetHealthAfterBattle(0);
            var result = f.session.ResolveAction(EnemyAction(f));
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.ChargeReleased), Is.True);
            Assert.That(result.Events.Where(value => value.Kind == CombatEventKind.Damage).Select(value => value.TargetRuntimeId),
                Is.EqualTo(new[] { f.party[1].RuntimeId }));
            Assert.That(f.session.PreparedCharges, Is.Empty);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void EarlyKoWinsImmediatelyAndFreshAttemptHasNoOldCharges(int completedRounds)
        {
            var f = Create(); for (int i = 0; i < completedRounds; i++) Round(f);
            Begin(f); f.enemy.SetHealthAfterBattle(0); var result = f.session.ResolveAction(f.session.PlayerActions[0]);
            Assert.That(f.session.Outcome, Is.EqualTo(CombatOutcome.Victory)); Assert.That(f.session.PreparedCharges, Is.Empty);
            if (completedRounds == 2) Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.ChargeCancelled), Is.True);
            var fresh = Create(); f.session.Start(fresh.session.Encounter, fresh.party, new[] { fresh.enemy });
            Assert.That(f.session.RoundNumber, Is.EqualTo(1)); Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(f.session.Enemies.Single().Energy, Is.EqualTo(30));
        }

        [TestCase(CombatCommandType.Defend)]
        [TestCase(CombatCommandType.Dodge)]
        public void DischargeObeysAccuracyStancesAndNeverCritsAcrossSeeds(CombatCommandType stance)
        {
            bool hit = false, miss = false;
            for (int seed = 0; seed < 100; seed++)
            {
                var f = Create(seed); Round(f); Round(f); Begin(f, stance);
                foreach (var action in f.session.PlayerActions) f.session.ResolveAction(action);
                var result = f.session.ResolveAction(EnemyAction(f));
                Assert.That(result.Events.Any(value => value.Critical), Is.False);
                hit |= result.Events.Any(value => value.Kind == CombatEventKind.Damage);
                miss |= result.Events.Any(value => value.Kind == CombatEventKind.Miss || value.Kind == CombatEventKind.Dodge);
                Assert.That(f.enemy.Energy, Is.EqualTo(5));
            }
            Assert.That(hit && miss, Is.True);
        }

        [Test]
        public void LocalStatsRewardsAndEscapeAreCanonical()
        {
            var f = Create(); var enemy = f.enemy.EnemyDefinition;
            Assert.That(f.enemy.MaximumHealth, Is.EqualTo(204));
            Assert.That(new[] { enemy.Stats.attack, enemy.Stats.defense, enemy.Stats.technique, enemy.Stats.speed, enemy.Stats.accuracy, enemy.Stats.evasion },
                Is.EqualTo(new[] { 18, 27, 18, 12, 99, 2 }));
            Assert.That(enemy.IsElite && enemy.StatusResistance == 0.25f && enemy.BaseCriticalChance == 0.03f, Is.True);
            Assert.That(enemy.BodyKind, Is.EqualTo(CombatBodyKind.Artificial)); Assert.That(enemy.Nature, Is.EqualTo(CombatantNature.Unspecified)); Assert.That(enemy.BasicAttackType, Is.EqualTo(DamageType.Angelic));
            var technique = enemy.Techniques.Single(); Assert.That(technique.RequiresPreparation && technique.OncePerBattle && !technique.AllowCritical, Is.True);
            Assert.That(technique.Target, Is.EqualTo(TechniqueTarget.AllEnemies)); Assert.That(technique.EnergyCost, Is.EqualTo(40));
            Assert.That(technique.Hits.Single().DamageType, Is.EqualTo(DamageType.Neutral)); Assert.That(technique.Hits.Single().Coefficient, Is.EqualTo(1.8f));
            Assert.That(f.session.Encounter.EscapeAllowed, Is.False); Assert.That(f.session.BaseExperienceReward, Is.EqualTo(90));
            Assert.That(f.session.CalculateExperienceReward(3), Is.EqualTo(90)); Assert.That(f.session.BronzeReward, Is.EqualTo(36));
            Assert.That(f.session.Encounter.ItemRewards.Single().ItemId, Is.EqualTo("white_fragment"));
            Assert.That(f.session.Encounter.ItemRewards.Single().Quantity, Is.EqualTo(1));
            Assert.That(f.session.Encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
            Assert.That(f.session.Encounter.AllowsParty(new[] { "kaelo" }), Is.False);
            Assert.That(f.session.TryQueuePlayerAction(new CombatActionSelection(f.party[0].RuntimeId, CombatCommandType.Escape), out _), Is.False);
        }

        [Test]
        public void EliteConvertsStunButDoesNotBecomeImmuneToFractureOrMark()
        {
            var apply = typeof(CombatSession).GetMethod("TryApplyStatus", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (string id in new[] { "stunned", "fracture", "abyssal_mark" })
            {
                int accepted = 0;
                for (int seed = 0; seed < 100; seed++)
                {
                    var f = Create(seed); var status = AssetDatabase.LoadAssetAtPath<StatusDefinition>("Assets/GameData/Combat/Statuses/" + id + ".asset");
                    var result = new CombatActionResolution();
                    if ((bool)apply.Invoke(f.session, new object[] { f.party[0], f.enemy, status, 1f, 2, result })) accepted++;
                    Assert.That(f.enemy.HasStatus("stunned"), Is.False);
                    if (id == "stunned" && f.enemy.Statuses.Count > 0) Assert.That(f.enemy.HasStatus("off_balance"), Is.True);
                }
                if (id == "abyssal_mark") Assert.That(accepted, Is.EqualTo(100), "The existing special mark is not a resistible generic debuff.");
                else Assert.That(accepted, Is.InRange(1, 99), id + " must have resistance, not unconditional immunity/success.");
            }
        }

        [Test]
        public void WhiteFragmentOnlyReducesFireAndAirAndIsNotAConsumable()
        {
            var item = AssetDatabase.LoadAssetAtPath<TalismanDefinition>("Assets/GameData/Items/Talismans/white_fragment.asset");
            var f = Create(); var original = f.party[0];
            var equipped = CombatantState.CreatePartyMember(original.RuntimeId, 0, original.CharacterDefinition, original.Level,
                original.BaseStats, original.CurrentHealth, 30, 100, "white_fragment", item);
            Assert.That(item.MaximumQuantity, Is.EqualTo(1));
            Assert.That(equipped.GetElementResistanceMultiplier(CombatElement.Fire), Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(equipped.GetElementResistanceMultiplier(CombatElement.Air), Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(equipped.GetElementResistanceMultiplier(CombatElement.Water), Is.EqualTo(1f));
            Assert.That(equipped.GetElementResistanceMultiplier(CombatElement.None), Is.EqualTo(1f));
        }

        [Test]
        public void ConfirmationIsRepeatableWithDistinctAcceptedAndDeclinedEndsAndNoGameplayEvents()
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/MaintenanceEliteConfirmation.asset");
            Assert.That(asset.IsValid(out var error), Is.True, error);
            Assert.That(asset.Nodes.Any(value => value.text.ItalianFallback.Contains("scontro facoltativo")), Is.True);
            var choice = asset.Nodes.Single(value => value.type == DialogueNodeType.Choice);
            Assert.That(choice.choices.Count, Is.EqualTo(2));
            Assert.That(choice.choices.Select(value => value.nextNodeId), Is.EqualTo(new[] { "accepted", "declined" }));
            Assert.That(asset.FindNode("accepted").type, Is.EqualTo(DialogueNodeType.End));
            Assert.That(asset.FindNode("declined").type, Is.EqualTo(DialogueNodeType.End));
            Assert.That(asset.Nodes.All(value => value.events.Count == 0 && value.choices.All(choice => choice.events.Count == 0)), Is.True);
        }

        [Test]
        public void NicheRemainsOptionalIndependentAndWithinExistingBounds()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<UnityEngine.Transform>(true)).ToArray();
                var actor = nodes.Select(value => value.GetComponent<WorldEncounterActor>()).Single(value => value != null && value.WorldEncounterId == ChapterOneVeinsContentBuilder.MaintenanceEliteId);
                var data = new SerializedObject(actor);
                Assert.That(actor.TriggerMode, Is.EqualTo(WorldEncounterTriggerMode.Interaction)); Assert.That(actor.RespawnMode, Is.EqualTo(WorldEncounterRespawnMode.None));
                Assert.That(data.FindProperty("safeReturnPoint").objectReferenceValue, Is.Not.Null);
                var safe = (UnityEngine.Transform)data.FindProperty("safeReturnPoint").objectReferenceValue;
                VeinsApprovedLayoutBuilder.ReadLayout();
                Assert.That(UnityEngine.Vector3.Distance(safe.position, VeinsApprovedLayoutBuilder.At(112,108) + UnityEngine.Vector3.up * .03f), Is.LessThan(.001f));
                Assert.That(safe.position.z, Is.GreaterThan(actor.transform.position.z + 8), "Recovery must remain outside M and its interaction area.");
                Assert.That(data.FindProperty("confirmationDialogue").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("approachDialogue").objectReferenceValue, Is.Null);
                var conditions = data.FindProperty("activationConditions").FindPropertyRelative("conditions");
                Assert.That(conditions.arraySize, Is.EqualTo(1));
                Assert.That(conditions.GetArrayElementAtIndex(0).FindPropertyRelative("kind").enumValueIndex, Is.EqualTo((int)DiviniumShardana.Story.StoryConditionKind.EnvironmentalInteractionCompleted));
                Assert.That(conditions.GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue, Is.EqualTo(ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant()), "M is reachable before the guards in L, so the chest must not depend on their defeat.");
                Assert.That(UnityEngine.Vector3.Distance(actor.transform.position, VeinsApprovedLayoutBuilder.At(112,117.4f) + UnityEngine.Vector3.up * .025f), Is.LessThan(.001f));
                Assert.That(VeinsApprovedLayoutBuilder.Height(112,117.4f), Is.EqualTo(-4.5f));
                Assert.That(actor.GetComponent<WorldChestPresentation>(), Is.Not.Null);
                Assert.That(actor.Encounter.Enemies.Single().Enemy.EnemyId, Is.EqualTo("infested_chest_c1"));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
