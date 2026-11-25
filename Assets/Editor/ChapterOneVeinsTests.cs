using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Party;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneVeinsTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void GatePresentationRespectsReducedMotionAndReconstructsWithoutReplay(bool reduceMotion)
        {
            var previous = GameSettingsStore.Load();
            var settings = previous.Clone(); settings.reduceMotion = reduceMotion;
            GameSettingsStore.Save(settings);
            var root = new GameObject("Mechanism presentation fixture");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var part = new GameObject("Moving part"); part.transform.SetParent(root.transform);
                var collider = part.AddComponent<BoxCollider>();
                var moving = new[] { new MovingMechanismPart { transform = part.transform, blocker = collider,
                    closedPosition = Vector3.zero, openPosition = Vector3.up * 3f } };
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, "test_gate");
                var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition });
                var presentation = root.AddComponent<WorldMechanismPresentation>(); presentation.Configure(set, state, moving);
                Assert.That(collider.enabled, Is.True);
                state.MarkInteractionCompleted("test_gate");
                Assert.That(presentation.IsAnimating, Is.EqualTo(!reduceMotion));
                Assert.That(collider.enabled, Is.EqualTo(!reduceMotion));
                presentation.Configure(set, state, moving);
                Assert.That(presentation.IsAnimating, Is.False);
                Assert.That(collider.enabled, Is.False);
                Assert.That(part.transform.localPosition, Is.EqualTo(Vector3.up * 3f));
            }
            finally { Object.DestroyImmediate(root); GameSettingsStore.Save(previous); }
        }

        [TestCase("BuriedReserveDiscovery", 2)]
        [TestCase("BuriedReservePanel", 1)]
        [TestCase("BuriedReserveContents", 0)]
        [TestCase("PressureGalleryApproach", 4)]
        [TestCase("PressureGalleryRestored", 2)]
        public void OutletAndGalleryPresentationsContainNoRewardsOrHiddenAbilityEvents(string name, int lines)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/" + name + ".asset");
            Assert.That(dialogue, Is.Not.Null);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            Assert.That(dialogue.Nodes.Count(node => node.type == DialogueNodeType.Line), Is.EqualTo(lines));
            Assert.That(dialogue.Nodes.SelectMany(node => node.events), Is.Empty);
            Assert.That(dialogue.Nodes.SelectMany(node => node.choices), Is.Empty);
        }

        [Test]
        public void OutletAndGalleryKeepUniqueSourceAndSeparateAccessConditions()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var actions = roots.SelectMany(root => root.GetComponentsInChildren<ContextualWorldInteractable>(true)).ToArray();
                var ids = actions.Select(action => action.InteractionId).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
                var drain = actions.Single(action => action.InteractionId == ChapterOneVeinsContentBuilder.DrainId.ToLowerInvariant());
                var gallery = actions.Single(action => action.InteractionId == ChapterOneVeinsContentBuilder.GalleryId.ToLowerInvariant());
                Assert.That(drain.IsPerception || gallery.IsPerception, Is.False);
                foreach (var action in new[] { drain, gallery })
                {
                    var serialized = new SerializedObject(action);
                    var requirements = serialized.FindProperty("prerequisites.conditions");
                    Assert.That(requirements.arraySize, Is.EqualTo(1));
                    Assert.That(requirements.GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue, Is.EqualTo(action==drain?ChapterOneVeinsContentBuilder.BuriedDiscoveryId.ToLowerInvariant():"gf01_veins_patrol"));
                    Assert.That(serialized.FindProperty("completionFlag").stringValue, Is.Empty);
                }
                var pickup = roots.SelectMany(root => root.GetComponentsInChildren<WorldPickupInteractable>(true))
                    .Single(value => value.PickupId == ChapterOneVeinsContentBuilder.CorePickupId);
                Assert.That(pickup.ItemQuantity, Is.EqualTo(1)); Assert.That(pickup.Bronze, Is.Zero);
                Assert.That(pickup.ItemId, Is.EqualTo("vein_core")); Assert.That(pickup.IsCritical, Is.True);
                var access = new SerializedObject(pickup).FindProperty("accessConditions.conditions");
                Assert.That(access.arraySize, Is.EqualTo(2));
                Assert.That(Enumerable.Range(0,access.arraySize).Select(i=>access.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue),Is.EquivalentTo(new[]{ChapterOneVeinsContentBuilder.DrainId.ToLowerInvariant(),ChapterOneVeinsContentBuilder.DamId.ToLowerInvariant()}));
                var presentation = roots.SelectMany(root => root.GetComponentsInChildren<WorldMechanismPresentation>(true))
                    .Single(value => value.name == "Verso L");
                var parts = new SerializedObject(presentation).FindProperty("parts");
                Assert.That(parts.arraySize, Is.EqualTo(1));
                Assert.That(parts.GetArrayElementAtIndex(0).FindPropertyRelative("openPosition").vector3Value.y,Is.LessThan(parts.GetArrayElementAtIndex(0).FindPropertyRelative("closedPosition").vector3Value.y));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void DrainPanelAndSourceHaveIndependentPersistentIdentities()
        {
            var root = new GameObject("Outlet identity round-trip");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId);
                var save = new GameSaveData(); state.CaptureSave(save); state.RestoreSave(save);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.DrainId), Is.True);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.ReservePanelId), Is.False);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.BuriedDiscoveryId), Is.False);
                Assert.That(state.IsPickupCollected(ChapterOneVeinsContentBuilder.CorePickupId), Is.False);
                state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.ReservePanelId);
                state.CaptureSave(save); state.RestoreSave(save);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.ReservePanelId), Is.True);
                Assert.That(state.IsPickupCollected(ChapterOneVeinsContentBuilder.CorePickupId), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void BasinVisualAndColliderReactSynchronouslyToStateAndRestore()
        {
            var root = new GameObject("Immediate basin presentation");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                var visual = new GameObject("Water"); visual.transform.SetParent(root.transform); visual.AddComponent<BoxCollider>();
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, "drain");
                var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition });
                var presentation = root.AddComponent<WorldMechanismPresentation>();
                presentation.Configure(set, state, System.Array.Empty<MovingMechanismPart>(), visibleWhenClosed: new[] { visual });
                Assert.That(visual.activeSelf, Is.True);
                state.MarkInteractionCompleted("drain");
                Assert.That(visual.activeSelf, Is.False);
                Assert.That(presentation.IsAnimating, Is.False);
                state.RestoreSave(new GameSaveData());
                Assert.That(visual.activeSelf, Is.True);
                Assert.That(presentation.IsAnimating, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CoreRemainsBattleOnlySixtyEnergyNotAHeal()
        {
            var core = AssetDatabase.LoadAssetAtPath<ConsumableItemDefinition>("Assets/GameData/Items/Consumables/vein_core.asset");
            Assert.That(core.EffectKind, Is.EqualTo(ConsumableEffectKind.RestoreEnergy));
            Assert.That(core.EffectValue, Is.EqualTo(60f));
            Assert.That(core.CanUseIn(ItemUsageContext.Exploration), Is.False);
            Assert.That(core.CanUseIn(ItemUsageContext.Combat), Is.True);
        }

        [TestCase("ValidateStatusRules")]
        [TestCase("ValidateTalismans")]
        [TestCase("ValidateKaeloTechniques")]
        [TestCase("ValidateTimelineTechniques")]
        [TestCase("ValidateRoundConfirmationForAllCommands")]
        [TestCase("ValidateRememberedCombatCommands")]
        public void FrozenIntentionsPreserveExistingCombatDomainChecks(string check)
        {
            var method = typeof(CombatAdvancedSystemsPlayModeSmokeTest).GetMethod(check, BindingFlags.Static | BindingFlags.NonPublic);
            var arguments = method.GetParameters().Select(parameter => {
                if (parameter.ParameterType == typeof(CombatBalanceProfile))
                    return (object)AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
                if (parameter.ParameterType == typeof(CombatContentCatalog))
                    return AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
                if (parameter.ParameterType == typeof(ItemCatalog))
                    return AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
                string id = parameter.Name == "tiriaDefinition" ? "tiria" : parameter.Name == "aruaDefinition" ? "arua" : "kaelo";
                return AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/" + id + ".asset");
            }).ToArray();
            try { method.Invoke(null, arguments); }
            catch (TargetInvocationException error) { Assert.Fail(error.InnerException?.ToString() ?? error.ToString()); }
        }

        [Test]
        public void PatrolRequiresBothCanonicalMembersButAllowsReorderedSlots()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            Assert.That(encounter.AllowsParty(new[] { "kaelo", "jonah" }), Is.True);
            Assert.That(encounter.AllowsParty(new[] { "jonah", "kaelo" }), Is.True);
            Assert.That(encounter.AllowsParty(new[] { "kaelo" }), Is.False);
            Assert.That(encounter.AllowsParty(new[] { "jonah", "jonah" }), Is.False);
            Assert.That(encounter.AllowsParty(new[] { "kaelo", "arua" }), Is.False);
            Assert.That(encounter.AllowsParty(new[] { "kaelo", "jonah", "arua" }), Is.False);
            var hints = encounter.TutorialHints;
            Assert.That(new[] { hints.targetSelection, hints.supportSuggestion, hints.supportDescription,
                hints.timelinePreview, hints.defensePlanned, hints.defenseActive }.Select(text => text.ItalianFallback),
                Is.EqualTo(ChapterOneVeinsContentBuilder.PatrolTutorialLines));
        }

        [Test]
        public void IntentionsExistBeforePlayerInputAndUndoKeepsTheSameChoices()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var party = new[] { "kaelo", "jonah" }.Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(1);
                return CombatantState.CreatePartyMember("party." + id, slot, definition, 1, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var enemies = encounter.Enemies.Select((entry, slot) => CombatantState.CreateEnemy(
                "enemy." + slot, entry.Enemy.DisplayName.ItalianFallback, slot, entry.Enemy, 30, 100)).ToArray();
            var session = new CombatSession(balance, 1102);
            session.Start(encounter, party, enemies);
            var intentions = session.EnemyActions.ToArray();
            Assert.That(intentions.Length, Is.EqualTo(2));
            Assert.That(intentions[0].TargetRuntimeIds.Single(), Is.EqualTo(party[0].RuntimeId));
            Assert.That(intentions[1].Command, Is.EqualTo(CombatCommandType.Defend));
            Assert.That(enemies[1].IsGuarding, Is.False, "Planning defense is not executing it.");
            Assert.That(enemies[1].Energy, Is.EqualTo(30));
            foreach (var member in party)
                Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _), Is.True);
            Assert.That(session.PrepareRound(), Is.True);
            Assert.That(session.ReturnToSelection(), Is.True);
            Assert.That(session.UndoLastPlayerAction(), Is.True);
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(party[1].RuntimeId, CombatCommandType.Dodge), out _), Is.True);
            Assert.That(session.PrepareRound(), Is.True);
            Assert.That(session.EnemyActions, Is.EqualTo(intentions));
            foreach (var intention in intentions) Assert.That(session.Timeline.Contains(intention), Is.True);
            session.BeginResolution();
            foreach (var action in session.Timeline) session.ResolveAction(action);
            Assert.That(enemies[1].IsGuarding, Is.True);
            session.FinishRound();
            Assert.That(session.RoundNumber, Is.EqualTo(2));
            Assert.That(session.PlayerActions, Is.Empty);
            Assert.That(session.EnemyActions.All(action => action.Command == CombatCommandType.Attack &&
                action.TargetRuntimeIds.Single() == party[1].RuntimeId), Is.True);
            Assert.That(session.EnemyActions.Intersect(intentions), Is.Empty);
            enemies[0].IsAnalyzed = true;
            foreach (var combatant in party)
                session.TryQueuePlayerAction(new CombatActionSelection(combatant.RuntimeId, CombatCommandType.Defend), out _);
            session.PrepareRound();
            Assert.That(enemies[0].IsAnalyzed, Is.True, "Analysis should remain available during the next selection.");
            session.ReturnToSelection(); session.PrepareRound();
            Assert.That(enemies[0].IsAnalyzed, Is.True, "Undo must not consume analysis.");
            session.BeginResolution();
            Assert.That(enemies[0].IsAnalyzed, Is.False, "Analysis expires when the next round starts resolving, not battle end.");
        }

        [Test]
        public void KnockedOutRegulatorCannotExecuteItsPlannedDefense()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            var definition = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset").Find("kaelo");
            var stats = definition.CalculateStats(1);
            var member = CombatantState.CreatePartyMember("party.kaelo", 0, definition, 1, stats, stats.maxHealth, 30, 100, "");
            var regulator = CombatantState.CreateEnemy("enemy.regulator", "Regolatore", 0, encounter.Enemies[1].Enemy, 30, 100);
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var session = new CombatSession(balance, 1102);
            session.Start(encounter, new[] { member }, new[] { regulator });
            var intention = session.EnemyActions.Single();
            session.TryQueuePlayerAction(new CombatActionSelection(member.RuntimeId, CombatCommandType.Defend), out _);
            session.PrepareRound(); session.BeginResolution();
            regulator.SetHealthAfterBattle(0);
            session.ResolveAction(intention);
            Assert.That(regulator.IsGuarding, Is.False);
            Assert.That(regulator.Energy, Is.EqualTo(30));
        }

        [Test]
        public void CounselCannotTargetJonahAndOnlyAppliesItsCostAndBuffsWhenExecuted()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var party = new[] { "kaelo", "jonah" }.Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(1);
                return CombatantState.CreatePartyMember("party." + id, slot, definition, 1, stats, 50, 30, 100, "");
            }).ToArray();
            var enemies = encounter.Enemies.Select((entry, slot) => CombatantState.CreateEnemy(
                "enemy." + slot, entry.Enemy.DisplayName.ItalianFallback, slot, entry.Enemy, 30, 100)).ToArray();
            var counsel = party[1].CharacterDefinition.Techniques.Single(technique => technique.TechniqueId == "jonah.fallen_kings_counsel");
            var session = new CombatSession(balance, 1102);
            session.Start(encounter, party, enemies);
            session.TryQueuePlayerAction(new CombatActionSelection(party[0].RuntimeId, CombatCommandType.Defend), out _);
            Assert.That(session.TryQueuePlayerAction(new CombatActionSelection(party[1].RuntimeId, CombatCommandType.Technique,
                new[] { party[1].RuntimeId }, counsel), out _), Is.False);
            var action = new CombatActionSelection(party[1].RuntimeId, CombatCommandType.Technique, new[] { party[0].RuntimeId }, counsel);
            Assert.That(session.TryQueuePlayerAction(action, out _), Is.True);
            Assert.That(party[1].Energy, Is.EqualTo(30));
            Assert.That(party[0].Modifiers, Is.Empty);
            session.PrepareRound(); session.BeginResolution(); session.ResolveAction(action);
            Assert.That(party[1].Energy, Is.EqualTo(5));
            Assert.That(party[0].CurrentHealth, Is.EqualTo(50), "Counsel is not a heal.");
            Assert.That(party[0].GetEffectiveStats().attack, Is.GreaterThan(party[0].BaseStats.attack));
            Assert.That(party[0].GetEffectiveStats().speed, Is.GreaterThan(party[0].BaseStats.speed));
            var eye = party[0].CharacterDefinition.Techniques.Single(technique => technique.TechniqueId == "kaelo.eye_of_the_abyss");
            Assert.That(party[0].GetTechniqueCost(eye), Is.EqualTo(15));
        }

        [Test]
        public void VoluntaryPerceptionRequiresPactAndJonahButNeverAutoCompletes()
        {
            var root = new GameObject("Perception availability");
            try
            {
                var progress = root.AddComponent<GameProgressSaveComponent>();
                var world = root.AddComponent<ExplorationStateSaveComponent>();
                var action = root.AddComponent<ContextualWorldInteractable>();
                var condition = new StoryCondition(); condition.Configure(StoryConditionKind.ProgressFlag, GameProgressFlags.JonahJoined);
                var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition });
                action.Configure("perception_availability", true, new LocalizedWorldText(), new LocalizedWorldText(), set, world);
                Assert.That(action.CanInteract(root), Is.False);
                progress.UnlockFlag(GameProgressFlags.PactActive);
                Assert.That(action.CanInteract(root), Is.False);
                progress.UnlockFlag(GameProgressFlags.JonahJoined);
                Assert.That(action.CanInteract(root), Is.True);
                Assert.That(action.IsCompleted, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(0, false)]
        [TestCase(12, false)]
        [TestCase(0, true)]
        [TestCase(12, true)]
        public void LevelIncreasesNeverHealWoundedOrKnockedOutMembers(int health, bool directLevel)
        {
            var root = new GameObject("No level-up healing");
            try
            {
                var roster = root.AddComponent<PartyRosterComponent>();
                roster.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
                roster.Recruit("kaelo");
                var member = roster.FindMember("kaelo"); member.currentHealth = health; member.experience = 9;
                Assert.That(directLevel ? roster.TryGainLevels("kaelo", 1) : roster.AddExperience("kaelo", 1000), Is.True);
                Assert.That(member.level, Is.GreaterThan(1));
                Assert.That(member.currentHealth, Is.EqualTo(health));
                if (directLevel) Assert.That(member.experience, Is.EqualTo(9));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void FirstBattitoDiscoveryAndRearmAreSeparatePersistentStates()
        {
            var root = new GameObject("First Battito persistence");
            try
            {
                var state = root.AddComponent<ExplorationStateSaveComponent>();
                Assert.That(state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId), Is.True);
                Assert.That(state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId), Is.False);
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId), Is.False);
                var save = new GameSaveData();
                state.CaptureSave(save);
                state.RestoreSave(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(save)));
                Assert.That(state.IsInteractionCompleted(ChapterOneVeinsContentBuilder.FirstDiscoveryId), Is.True);
                var condition = new StoryCondition();
                condition.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, ChapterOneVeinsContentBuilder.FirstBattitoId);
                var conditions = new StoryConditionSet();
                conditions.Configure(StoryConditionMatchMode.All, new[] { condition });
                var context = new StoryConditionContext(null, null, null, null, state, null, null, null);
                Assert.That(StoryConditionEvaluator.Evaluate(conditions, context), Is.False);
                state.MarkInteractionCompleted(ChapterOneVeinsContentBuilder.FirstBattitoId);
                Assert.That(StoryConditionEvaluator.Evaluate(conditions, context), Is.True);
                Assert.That((int)StoryConditionKind.EnvironmentalInteractionCompleted, Is.EqualTo(14));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PatrolUsesOnlyLocalCanonicalProfilesAndRewards()
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            Assert.That(encounter.IsValid(out string error), Is.True, error);
            var enemies = encounter.Enemies.Select(entry => entry.Enemy).ToArray();
            Assert.That(enemies.Select(enemy => enemy.Stats.maxHealth), Is.EqualTo(new[] { 74, 86 }));
            Assert.That(enemies.Select(enemy => enemy.Stats.attack), Is.EqualTo(new[] { 15, 13 }));
            Assert.That(enemies.Select(enemy => enemy.Stats.defense), Is.EqualTo(new[] { 14, 18 }));
            Assert.That(enemies.Select(enemy => enemy.Stats.technique), Is.EqualTo(new[] { 10, 14 }));
            Assert.That(enemies.Select(enemy => enemy.Stats.speed), Is.EqualTo(new[] { 14, 10 }));
            Assert.That(enemies.Select(enemy => enemy.Stats.accuracy), Is.EqualTo(new[] { 96, 99 }));
            Assert.That(enemies.All(enemy => enemy.Level == 1 && enemy.Stats.evasion == 2 &&
                enemy.BaseCriticalChance == 0.03f && enemy.Techniques.Count == 0), Is.True);
            Assert.That(enemies.Sum(enemy => enemy.ExperienceReward), Is.EqualTo(60));
            Assert.That(enemies.Sum(enemy => enemy.BronzeReward), Is.EqualTo(20));
            Assert.That(encounter.Enemies.All(entry => entry.Count == 1), Is.True);
            Assert.That(encounter.ItemRewards.Count, Is.EqualTo(1));
            Assert.That(encounter.ItemRewards[0].ItemId, Is.EqualTo("linen_bandage"));
            Assert.That(encounter.ItemRewards[0].Quantity, Is.EqualTo(1));
            Assert.That(encounter.FieldConditionName.ItalianFallback, Is.Empty);
            Assert.That(encounter.EscapeChance, Is.EqualTo(0.75f));
            Assert.That(enemies[0].BasicAttackType, Is.EqualTo(DamageType.Physical));
            Assert.That(enemies[1].BasicAttackType, Is.EqualTo(DamageType.Angelic));
        }

        [Test]
        public void FirstBattitoPresentationsNeverGrantResourcesOrActivateThePatrol()
        {
            foreach (string name in new[] { "FirstBattitoDiscovery", "FirstBattitoRearm", "FirstBattitoBandages", "VeinsPatrolApproach", "VeinsPatrolVictory" })
            {
                var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/" + name + ".asset");
                Assert.That(dialogue.IsValid(out string error), Is.True, error);
                Assert.That(dialogue.Nodes.SelectMany(node => node.events), Is.Empty);
                Assert.That(dialogue.Nodes.SelectMany(node => node.choices).Count(), Is.EqualTo(name == "FirstBattitoRearm" ? 3 : 0));
                Assert.That(dialogue.Nodes.SelectMany(node => node.choices).SelectMany(choice => choice.events), Is.Empty);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PatrolAiDefendsThenAlternatesLivingTargetsWithoutTechniques(bool reverseSlots)
        {
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(ChapterOneVeinsContentBuilder.PatrolPath);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var party = new[] { "kaelo", "jonah" }.Select((id, slot) => {
                var definition = catalog.Find(id); var stats = definition.CalculateStats(1);
                return CombatantState.CreatePartyMember("party." + id, reverseSlots ? 1 - slot : slot, definition, 1, stats, stats.maxHealth, 30, 100, "");
            }).ToArray();
            var enemies = encounter.Enemies.Select((entry, slot) => CombatantState.CreateEnemy(
                "enemy." + slot, entry.Enemy.DisplayName.ItalianFallback, slot, entry.Enemy, 30, 100)).ToArray();
            var session = new CombatSession(balance, 1102);
            session.Start(encounter, party, enemies);
            var ai = typeof(CombatSession).GetMethod("BuildEnemyAction", BindingFlags.Instance | BindingFlags.NonPublic);
            var round = typeof(CombatSession).GetProperty("RoundNumber");
            for (int number = 1; number <= 3; number++)
            {
                round.SetValue(session, number);
                var guard = (CombatActionSelection)ai.Invoke(session, new object[] { enemies[0] });
                var regulator = (CombatActionSelection)ai.Invoke(session, new object[] { enemies[1] });
                Assert.That(guard.TargetRuntimeIds.Single(), Is.EqualTo(party[(number - 1) % 2].RuntimeId));
                Assert.That(regulator.Command, Is.EqualTo(number == 1 ? CombatCommandType.Defend : CombatCommandType.Attack));
                if (number > 1) Assert.That(regulator.TargetRuntimeIds.Single(), Is.EqualTo(party[(number - 1) % 2].RuntimeId));
                Assert.That(guard.Technique, Is.Null); Assert.That(regulator.Technique, Is.Null);
            }
            party[0].SetHealthAfterBattle(0);
            var fallback = (CombatActionSelection)ai.Invoke(session, new object[] { enemies[0] });
            Assert.That(fallback.TargetRuntimeIds.Single(), Is.EqualTo(party[1].RuntimeId));
        }

        [Test]
        public void JonahIntroductionUsesApprovedChoiceGraphAndCorrectSpeakers()
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneVeinsContentBuilder.IntroductionPath);
            Assert.That(dialogue.IsValid(out string error), Is.True, error);
            Assert.That(dialogue.ConversationId, Is.EqualTo(ChapterOneContentBuilder.JonahIntroductionDialogueId));
            Assert.That(dialogue.Nodes.Count, Is.EqualTo(18));
            var choice = dialogue.Nodes.Single(node => node.type == DialogueNodeType.Choice);
            Assert.That(choice.choices.Select(value => value.text.ItalianFallback), Is.EqualTo(new[] {
                "Voglio uscire da qui.", "Come sei arrivato quaggi\u00f9?", "Perch\u00e9 dovrei fidarmi di te?" }));
            foreach (var option in choice.choices)
            {
                var line = dialogue.FindNode(option.nextNodeId);
                Assert.That(line.speaker.SpeakerId, Is.EqualTo("kaelo"));
                Assert.That(line.text.ItalianFallback, Is.EqualTo(option.text.ItalianFallback));
                Assert.That(dialogue.FindNode(line.nextNodeId).speaker.SpeakerId, Is.EqualTo("jonah"));
            }
            Assert.That(dialogue.Nodes.Where(node => node.type != DialogueNodeType.End).SelectMany(node => node.events), Is.Empty);
            Assert.That(dialogue.Nodes.SelectMany(node => node.choices).SelectMany(value => value.events), Is.Empty);
            Assert.That(dialogue.Nodes[0].text.ItalianFallback, Is.EqualTo("Riesci ad alzarti?"));
            Assert.That(dialogue.StartNodeId, Is.EqualTo(dialogue.Nodes[0].nodeId));
            Assert.That(dialogue.Nodes[0].speaker.DisplayName.ItalianFallback, Is.EqualTo("Sconosciuto"));
        }

        [Test]
        public void RecruitmentKeepsTheTwoExistingEffectIdsAndHasNoRewardsOrHeal()
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(ChapterOneVeinsContentBuilder.IntroductionPath);
            var end = dialogue.Nodes.Last();
            Assert.That(end.type, Is.EqualTo(DialogueNodeType.End));
            Assert.That(end.events.Select(effect => effect.eventId), Is.EqualTo(new[] { "gf01.jonah_joined.flag", "gf01.jonah_joined.party" }));
            Assert.That(end.events.Select(effect => effect.type), Is.EqualTo(new[] { DialogueEventType.UnlockFlag, DialogueEventType.RecruitPartyMember }));
            Assert.That(end.events.All(effect => effect.execution == DialogueEventExecution.OncePerSave), Is.True);
            Assert.That(end.events[1].amount, Is.EqualTo(1));
            Assert.That(dialogue.CompletionMessages.Select(text => text.ItalianFallback),
                Is.EqualTo(new[] { "Jonah si unisce al gruppo." }));
            var repeat = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Chapter01/Data/JonahVeinsRepeat.asset");
            Assert.That(repeat.Nodes.SelectMany(node => node.events), Is.Empty);
            Assert.That(repeat.CompletionMessages, Is.Empty);
        }

        [Test]
        public void RecruitingJonahDoesNotHealKaeloOrResetAnExistingMember()
        {
            var root = new GameObject("C1 recruitment preservation test");
            try
            {
                var roster = root.AddComponent<PartyRosterComponent>();
                roster.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"),
                    AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset"), new[] { "kaelo" });
                Assert.That(roster.Recruit("kaelo"), Is.True);
                var kaelo = roster.FindMember("kaelo");
                kaelo.currentHealth = 12;
                kaelo.experience = 9;
                Assert.That(roster.Recruit("jonah", 1), Is.True);
                var jonah = roster.FindMember("jonah");
                Assert.That(jonah.level, Is.EqualTo(1));
                jonah.currentHealth = 7;
                jonah.experience = 3;
                Assert.That(roster.Recruit("jonah", 1), Is.True);
                Assert.That(roster.Members.Count, Is.EqualTo(2));
                Assert.That(roster.ActiveCharacterIds.Count, Is.EqualTo(2));
                Assert.That(kaelo.currentHealth, Is.EqualTo(12));
                Assert.That(kaelo.experience, Is.EqualTo(9));
                Assert.That(jonah.currentHealth, Is.EqualTo(7));
                Assert.That(jonah.experience, Is.EqualTo(3));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
