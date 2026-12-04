using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using DiviniumShardana.Story;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneCheckpointTests
    {
        private sealed class Fixture
        {
            public CombatSession session;
            public CombatantState[] party;
            public CombatantState[] enemies;
            public CombatantState Pole => enemies[1];
        }

        private static Fixture Create(int seed = 1202, bool reverse = false)
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.CheckpointPath);
            Assert.That(encounter, Is.Not.Null);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var ids = reverse ? new[] { "jonah", "kaelo" } : new[] { "kaelo", "jonah" };
            var party = ids.Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(1);
                return CombatantState.CreatePartyMember("party." + id, slot, definition, 1, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var enemies = encounter.Enemies.Select((entry, slot) => CombatantState.CreateEnemy(
                "enemy." + slot, entry.Enemy.DisplayName.ItalianFallback, slot, entry.Enemy, 30, 100)).ToArray();
            var session = new CombatSession(AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), seed);
            session.Start(encounter, party, enemies);
            return new Fixture { session = session, party = party, enemies = enemies };
        }

        private static void BeginRound(Fixture fixture, CombatCommandType command = CombatCommandType.Defend)
        {
            foreach (var member in fixture.party.Where(member => !member.IsDefeated))
                Assert.That(fixture.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, command), out string error), Is.True, error);
            Assert.That(fixture.session.PrepareRound(), Is.True);
            fixture.session.BeginResolution();
            Assert.That(fixture.session.Phase, Is.EqualTo(CombatPhase.Resolving));
        }

        private static void PrepareCharge(Fixture fixture)
        {
            BeginRound(fixture);
            foreach (var action in fixture.session.Timeline) fixture.session.ResolveAction(action);
            Assert.That(fixture.session.PreparedCharges.Count, Is.EqualTo(1));
            fixture.session.FinishRound();
            Assert.That(fixture.session.RoundNumber, Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlanningAndUndoDoNotPreparePayOrChangeTheIdentityTarget(bool reverse)
        {
            var f = Create(reverse: reverse);
            var intention = f.session.EnemyActions.Single(action => action.ActorRuntimeId == f.Pole.RuntimeId);
            Assert.That(intention.TargetRuntimeIds.Single(), Is.EqualTo("party.kaelo"));
            Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(f.Pole.Energy, Is.EqualTo(30));
            foreach (var member in f.party) f.session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _);
            f.session.PrepareRound(); f.session.ReturnToSelection(); f.session.UndoLastPlayerAction();
            f.session.TryQueuePlayerAction(new CombatActionSelection(f.party[1].RuntimeId, CombatCommandType.Dodge), out _);
            f.session.PrepareRound();
            Assert.That(f.session.EnemyActions.Contains(intention), Is.True);
            Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(f.Pole.Energy, Is.EqualTo(30));
        }

        [Test]
        public void ChargeUsesTwoActionsPaysOnlyPreparationAndNeverRepeats()
        {
            var f = Create(); BeginRound(f);
            var action = f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId);
            var preparation = f.session.ResolveAction(action);
            Assert.That(preparation.Events.Count(value => value.Kind == CombatEventKind.ChargePrepared), Is.EqualTo(1));
            Assert.That(preparation.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(preparation.ExecutedTechniqueId, Is.Null);
            Assert.That(f.Pole.Energy, Is.EqualTo(5));
            f.session.FinishRound(); BeginRound(f);
            var release = f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId);
            Assert.That(release.IsChargeRelease, Is.True);
            var resolution = f.session.ResolveAction(release);
            Assert.That(resolution.Events.Count(value => value.Kind == CombatEventKind.ChargeReleased), Is.EqualTo(1));
            Assert.That(f.Pole.Energy, Is.EqualTo(5));
            Assert.That(f.session.PreparedCharges, Is.Empty);
            f.session.FinishRound();
            Assert.That(f.session.EnemyActions.All(value => value.Command == CombatCommandType.Attack), Is.True);
        }

        [Test]
        public void PreparationFallsBackToJonahIfKaeloIsAlreadyKnockedOut()
        {
            var f = Create(); f.party[0].SetHealthAfterBattle(0); BeginRound(f);
            var result = f.session.ResolveAction(f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId));
            Assert.That(result.Events.Single(value => value.Kind == CombatEventKind.ChargePrepared).TargetRuntimeId, Is.EqualTo("party.jonah"));
        }

        [Test]
        public void KnockedOutFixedTargetCancelsReleaseWithoutRetargetOrRefund()
        {
            var f = Create(); PrepareCharge(f); f.party[0].SetHealthAfterBattle(0); BeginRound(f);
            int jonahHealth = f.party[1].CurrentHealth;
            var result = f.session.ResolveAction(f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId));
            Assert.That(result.Events.Count(value => value.Kind == CombatEventKind.ChargeCancelled), Is.EqualTo(1));
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(f.party[1].CurrentHealth, Is.EqualTo(jonahHealth));
            Assert.That(f.Pole.Energy, Is.EqualTo(5));
            Assert.That(f.session.PreparedCharges, Is.Empty);
        }

        [Test]
        public void CasterKnockoutCancelsImmediatelyBeforeItsReleaseSlot()
        {
            var f = Create(); PrepareCharge(f); BeginRound(f);
            f.Pole.SetHealthAfterBattle(0);
            var resolution = f.session.ResolveAction(f.session.PlayerActions[0]);
            Assert.That(resolution.Events.Count(value => value.Kind == CombatEventKind.ChargeCancelled), Is.EqualTo(1));
            Assert.That(f.session.PreparedCharges, Is.Empty);
            var release = f.session.ResolveAction(f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId));
            Assert.That(release.Events.Any(value => value.Kind == CombatEventKind.ChargeCancelled || value.Kind == CombatEventKind.Damage), Is.False);
            Assert.That(f.Pole.Energy, Is.EqualTo(5));
        }

        [TestCase(CombatCommandType.Defend)]
        [TestCase(CombatCommandType.Dodge)]
        public void ReleaseCanMissAndNeverCritsAcrossSeeds(CombatCommandType stance)
        {
            bool missed = false; bool damaged = false;
            for (int seed = 0; seed < 150; seed++)
            {
                var f = Create(seed); PrepareCharge(f); BeginRound(f, stance);
                foreach (var action in f.session.PlayerActions) f.session.ResolveAction(action);
                var result = f.session.ResolveAction(f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId));
                Assert.That(result.Events.Any(value => value.Critical), Is.False, "Seed " + seed);
                missed |= result.Events.Any(value => value.Kind == CombatEventKind.Miss || value.Kind == CombatEventKind.Dodge);
                damaged |= result.Events.Any(value => value.Kind == CombatEventKind.Damage);
            }
            Assert.That(missed && damaged, Is.True, "The lunge must obey accuracy and dodge, not become infallible.");
        }

        [Test]
        public void RestartClearsChargeAndRestoresOnlyFreshAttemptState()
        {
            var f = Create(); PrepareCharge(f);
            var fresh = Create();
            f.session.Start(fresh.session.Encounter, fresh.party, fresh.enemies);
            Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(f.session.RoundNumber, Is.EqualTo(1));
            Assert.That(f.session.EnemyActions.Single(value => value.ActorRuntimeId == fresh.Pole.RuntimeId).IsChargeRelease, Is.False);
            Assert.That(fresh.Pole.Energy, Is.EqualTo(30));
        }

        [Test]
        public void CasterKnockedOutBeforePreparationNeverPaysOrCreatesACharge()
        {
            var f = Create(); BeginRound(f); f.Pole.SetHealthAfterBattle(0);
            var result = f.session.ResolveAction(f.session.EnemyActions.Single(value => value.ActorRuntimeId == f.Pole.RuntimeId));
            Assert.That(f.Pole.Energy, Is.EqualTo(30));
            Assert.That(f.session.PreparedCharges, Is.Empty);
            Assert.That(result.Events.Any(value => value.Kind == CombatEventKind.ChargePrepared), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void EitherKillOrderWinsWithoutWaitingForTheTutorialOrRelease(int firstEnemy)
        {
            var f = Create(); PrepareCharge(f); BeginRound(f);
            f.enemies[firstEnemy].SetHealthAfterBattle(0);
            f.session.ResolveAction(f.session.PlayerActions[0]);
            Assert.That(f.session.Outcome, Is.EqualTo(CombatOutcome.None));
            f.enemies[1 - firstEnemy].SetHealthAfterBattle(0);
            f.session.ResolveAction(f.session.PlayerActions[1]);
            Assert.That(f.session.Outcome, Is.EqualTo(CombatOutcome.Victory));
            Assert.That(f.session.PreparedCharges, Is.Empty);
        }

        [Test]
        public void OrdinaryTechniquesKeepTheirExistingDefaults()
        {
            var newKitIds = ExpandedCombatRosterBuilder.ReadContract().techniques.Select(move => move.id)
                .Concat(VeinsBestiaryContentBuilder.ReadContract().moves.Select(move => move.id)).ToArray();
            var techniques = AssetDatabase.FindAssets("t:TechniqueDefinition", new[] { "Assets/GameData/Combat" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<TechniqueDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(technique => !newKitIds.Contains(technique.TechniqueId))
                .Where(technique => technique.TechniqueId != "c1.checkpoint_lunge" && technique.TechniqueId != "c1.outlet_discharge" &&
                    technique.TechniqueId != "c1.maintenance_discharge");
            foreach (var technique in techniques)
            {
                Assert.That(technique.RequiresPreparation, Is.False, technique.TechniqueId);
                Assert.That(technique.AllowCritical, Is.True, technique.TechniqueId);
            }
        }

        [Test]
        public void LegacyShortcutMarkerCannotPhysicallyBypassAnIncompleteGallery()
        {
            var root = new GameObject("Legacy shortcut access fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                state.MarkShortcutUnlocked(ChapterOneVeinsContentBuilder.ReturnShortcutId);
                var locked = new GameObject("Gate"); locked.transform.SetParent(root.transform);
                var blocker = locked.AddComponent<BoxCollider>();
                var opened = new GameObject("Threshold"); opened.transform.SetParent(root.transform);
                var control = new GameObject("Winch"); control.transform.SetParent(root.transform); control.SetActive(false);
                var shortcut = control.AddComponent<WorldShortcutInteractable>();
                shortcut.Configure(ChapterOneVeinsContentBuilder.ReturnShortcutId, new LocalizedWorldText(), state,
                    control.transform, locked, opened, new Collider[] { blocker }, System.Array.Empty<Collider>());
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, ChapterOneVeinsContentBuilder.GalleryId);
                var requirements = new StoryConditionSet(); requirements.Configure(StoryConditionMatchMode.All, new[] { condition });
                shortcut.ConfigureAccess(requirements, new LocalizedWorldText(), new LocalizedWorldText(), new LocalizedWorldText());
                control.SetActive(true);
                typeof(WorldShortcutInteractable).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(shortcut, null);
                Assert.That(shortcut.IsUnlocked, Is.True, "Do not erase the legacy marker.");
                Assert.That(blocker.enabled && locked.activeSelf, Is.True);
                Assert.That(opened.activeSelf, Is.False);
                Assert.That(shortcut.CanInteract(root), Is.False);
                state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.GalleryId);
                Assert.That(blocker.enabled || locked.activeSelf, Is.False);
                Assert.That(opened.activeSelf, Is.True);
                var save = new GameSaveData(); state.CaptureSave(save); state.RestoreSave(save);
                Assert.That(opened.activeSelf, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CanonicalDefinitionsKeepLocalStatsRewardsAndRequiredFormation()
        {
            var f = Create(); var encounter = f.session.Encounter;
            Assert.That(f.enemies[0].MaximumHealth, Is.EqualTo(90)); Assert.That(f.enemies[1].MaximumHealth, Is.EqualTo(78));
            Assert.That(f.enemies[0].BaseStats.speed, Is.EqualTo(13)); Assert.That(f.enemies[1].BaseStats.speed, Is.EqualTo(18));
            Assert.That(f.session.BaseExperienceReward, Is.EqualTo(80)); Assert.That(f.session.BronzeReward, Is.EqualTo(26));
            Assert.That(encounter.ItemRewards.Single().ItemId, Is.EqualTo("linen_bandage"));
            Assert.That(encounter.ItemRewards.Single().Quantity, Is.EqualTo(1));
            Assert.That(encounter.EscapeChance, Is.EqualTo(0.75f)); Assert.That(encounter.EscapeAllowed, Is.True);
            Assert.That(encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
            Assert.That(encounter.AllowsParty(new[] { "kaelo" }), Is.False);
            var lunge = f.Pole.EnemyDefinition.Techniques.Single();
            Assert.That(lunge.RequiresPreparation && lunge.OncePerBattle, Is.True);
            Assert.That(lunge.AllowCritical || lunge.Hits.Single().Infallible, Is.False);
            Assert.That(lunge.Hits.Single().Coefficient, Is.EqualTo(1.5f)); Assert.That(lunge.EnergyCost, Is.EqualTo(25));
        }

        [Test]
        public void ShortcutAndCheckpointRemainDistinctAndBothRoutesRejoinBeforeBlockade()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var shortcut = roots.SelectMany(root => root.GetComponentsInChildren<ContextualWorldInteractable>(true))
                    .Single(value => value.InteractionId == ChapterOneVeinsContentBuilder.ReturnShortcutId);
                var data = new SerializedObject(shortcut);
                Assert.That(data.FindProperty("prerequisites.conditions").GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue, Is.EqualTo(ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant()));
                var command=VeinsApprovedLayoutBuilder.ReadLayout().plan.commands.Single(c=>c.id=="K");
                var expected=VeinsApprovedLayoutBuilder.At(command.at[0],command.at[1]);
                Assert.That(Vector2.Distance(new Vector2(shortcut.transform.position.x,shortcut.transform.position.z),new Vector2(expected.x,expected.z)),Is.LessThan(.1f));
                var actor = roots.SelectMany(root => root.GetComponentsInChildren<WorldEncounterActor>(true))
                    .Single(value => value.WorldEncounterId == ChapterOneVeinsContentBuilder.CheckpointId);
                Assert.That(actor.TriggerMode, Is.EqualTo(WorldEncounterTriggerMode.Contact));
                Assert.That(actor.PersistVictory, Is.True); Assert.That(actor.RespawnMode, Is.EqualTo(WorldEncounterRespawnMode.None));
                Assert.That(actor.transform.position.z, Is.GreaterThan(9.4f));
                Assert.That(new SerializedObject(actor).FindProperty("safeReturnPoint").objectReferenceValue, Is.Not.Null);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
