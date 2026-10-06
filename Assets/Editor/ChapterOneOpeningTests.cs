using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Audio;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneOpeningTests
    {
        private GameObject root;
        private ExplorationStateSaveComponent world;
        private UIAudioService previousAudio;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Protected object tests");
            var instance = typeof(UIAudioService).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            previousAudio = (UIAudioService)instance.GetValue(null);
            instance.SetValue(null, root.AddComponent<UIAudioService>());
            world = root.AddComponent<ExplorationStateSaveComponent>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            typeof(UIAudioService).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousAudio);
        }

        [Test]
        public void WeightIsOutsideTheBagAndCollectedOnlyOnceEvenWithAFullBag()
        {
            var inventory = root.AddComponent<InventorySaveComponent>();
            inventory.Configure(AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"), 12);
            var bandage = inventory.FindDefinition("linen_bandage");
            inventory.AddItem(bandage.ItemId, bandage.MaximumQuantity);
            var before = new GameSaveData();
            inventory.CaptureSave(before);
            int notifications = 0;
            world.Changed += () => notifications++;
            var inspection = CreateInspection();
            Assert.That(inspection.Interact(null), Is.EqualTo("inspection\ncollected"));
            Assert.That(inspection.IsCollected, Is.True);
            Assert.That(inspection.Interact(null), Is.EqualTo("repeat"));
            var after = new GameSaveData();
            inventory.CaptureSave(after);
            Assert.That(JsonUtility.ToJson(after), Is.EqualTo(JsonUtility.ToJson(before)));
            Assert.That(inventory.FindDefinition(ChapterOneOpeningContentBuilder.WeightId), Is.Null);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(world.CollectedPickupIds.Count, Is.EqualTo(1));
        }

        [Test]
        public void RoundTripKeepsTheSameProtectedIdentityAndDoesNotTouchUnknownData()
        {
            var inspection = CreateInspection();
            inspection.Interact(null);
            var data = new GameSaveData();
            data.customData.Add(new SaveKeyValue { key = "future.unknown", value = "preserve" });
            world.CaptureSave(data);
            Assert.That(data.customData.Any(entry => entry.key == "world.exploration.pickup.gf01_inscribed_weight"), Is.True);
            world.RestoreSave(new GameSaveData());
            Assert.That(inspection.IsCollected, Is.False);
            world.RestoreSave(data);
            Assert.That(inspection.IsCollected, Is.True);
            Assert.That(inspection.Interact(null), Is.EqualTo("repeat"));
            world.CaptureSave(data);
            Assert.That(data.customData.Single(entry => entry.key == "future.unknown").value, Is.EqualTo("preserve"));
        }

        [Test]
        public void FailedPrerequisiteCannotCollectTheObjectOrShowACollectionConfirmation()
        {
            var condition = new StoryCondition();
            condition.Configure(StoryConditionKind.StorySequenceCompleted, "gf01_prologue");
            var set = new StoryConditionSet();
            set.Configure(StoryConditionMatchMode.All, new[] { condition });
            var inspection = CreateInspection(set);
            Assert.That(inspection.CanInteract(null), Is.False);
            Assert.That(inspection.Interact(null), Does.Not.Contain("collected"));
            Assert.That(inspection.IsCollected, Is.False);
        }

        [Test]
        public void DoorRequiresWeightButNotOptionalInspectionsWithoutChangingEnumValues()
        {
            Assert.That((int)StoryConditionKind.InvestigationCompleted, Is.EqualTo(12));
            Assert.That((int)StoryConditionKind.PickupCollected, Is.EqualTo(13));
            var departure = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/CellsDeparture.asset");
            var story = root.AddComponent<StoryFlowStateSaveComponent>();
            var data = new GameSaveData();
            data.customData.Add(new SaveKeyValue { key = "story.flow.completed.gf01_prologue", value = "1" });
            story.RestoreSave(data);
            var context = new StoryConditionContext(null, null, null, story, world, null, null, null);
            var ids = new[] { "gf01_cell_wall", "gf01_cell_bowl", "gf01_cell_chains", "gf01_neighboring_cell" };
            foreach (string id in ids) world.MarkPointOfInterestDiscovered(id);
            Assert.That(StoryConditionEvaluator.Evaluate(departure.Prerequisites, context), Is.False);
            world.MarkPickupCollected(ChapterOneOpeningContentBuilder.WeightId);
            Assert.That(StoryConditionEvaluator.Evaluate(departure.Prerequisites, context), Is.True);
            foreach (string missing in ids)
            {
                world.RestoreSave(new GameSaveData());
                world.MarkPickupCollected(ChapterOneOpeningContentBuilder.WeightId);
                foreach (string id in ids.Where(id => id != missing)) world.MarkPointOfInterestDiscovered(id);
                Assert.That(StoryConditionEvaluator.Evaluate(departure.Prerequisites, context), Is.True, missing);
            }
            world.RestoreSave(new GameSaveData());
            world.MarkPickupCollected(ChapterOneOpeningContentBuilder.WeightId);
            Assert.That(StoryConditionEvaluator.Evaluate(departure.Prerequisites, context), Is.True);
            story.RestoreSave(new GameSaveData());
            Assert.That(StoryConditionEvaluator.Evaluate(departure.Prerequisites, context), Is.False);
        }

        [Test]
        public void GuardsUseExactlyTheTwoApprovedLinesAndPreserveTheDestination()
        {
            var departure = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/CellsDeparture.asset");
            Assert.That(departure.DestinationSceneName, Is.EqualTo("Chapter01_Arena"));
            Assert.That(departure.DestinationArrivalId, Is.EqualTo("arena_entry"));
            Assert.That(departure.Slideshow.Slides.Count, Is.EqualTo(2));
            Assert.That(departure.Slideshow.Slides[0].Body.EntryKey, Is.EqualTo("TXT_ND_C1_004_01"));
            Assert.That(departure.Slideshow.Slides[0].Body.ItalianFallback, Is.EqualTo("È il tuo turno."));
            Assert.That(departure.Slideshow.Slides[1].Body.EntryKey, Is.EqualTo("TXT_ND_C1_004_02"));
            Assert.That(departure.Slideshow.Slides[1].Body.ItalianFallback, Is.EqualTo("Attento al gradino."));
        }

        [Test]
        public void PactKeepsAllSixApprovedLinesAndSeparatesMentalAndSpokenChannels()
        {
            var pact = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>("Assets/GameData/Story/Chapter01/Slideshows/ArenaPact.asset");
            Assert.That(pact.Slides.Count, Is.EqualTo(6));
            for (int i = 0; i < pact.Slides.Count; i++)
            {
                Assert.That(pact.Slides[i].Body.EntryKey, Is.EqualTo("TXT_ND_C1_005_" + (i + 1).ToString("00")));
                Assert.That(pact.Slides[i].Body.ItalianFallback, Is.EqualTo(ChapterOneOpeningContentBuilder.PactLines[i]));
                Assert.That(pact.Slides[i].Title.ItalianFallback, Is.EqualTo(i % 2 == 0 ? "Voce sconosciuta - nella mente" : "Kaelo - ad alta voce"));
            }
            var fall = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>("Assets/GameData/Story/Chapter01/Slideshows/ArenaPactAndFall.asset");
            Assert.That(fall.Slides.Count, Is.EqualTo(2));
            Assert.That(fall.Slides[0].Body.EntryKey, Is.EqualTo("TXT_ND_C1_005_07"));
            Assert.That(fall.Slides[1].Body.ItalianFallback, Is.EqualTo("Kaelo raggiunge l'apertura e salta."));
        }

        [TestCase(0, false)]
        [TestCase(24, false)]
        [TestCase(25, true)]
        public void RequiredEyeLeavesRecoveryCommandsAvailableUntilAffordable(int energy, bool required)
        {
            CreateOrdeal(energy, out var session, out var actor, out _, out var director, out _);
            Assert.That(director.TryGetRequiredTechniqueId(session.Encounter, session, actor, out _), Is.EqualTo(required));
            Assert.That(actor.Energy, Is.EqualTo(energy), "Tutorial must not grant Energy.");
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void OnlyExecutedEyeAllowsTheWarriorToEndTheOrdeal(bool loseEnergy, bool knockout, bool silence)
        {
            CreateOrdeal(30, out var session, out var actor, out var enemy, out var director, out var eye);
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, eye);
            Assert.That(session.TryQueuePlayerAction(action, out var error), Is.True, error);
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
            if (loseEnergy) actor.SpendEnergy(30);
            if (knockout) actor.ApplyDamage(actor.MaximumHealth);
            if (silence)
            {
                var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
                var status = content.Statuses.First(definition => definition.Effects.Any(effect => effect.EffectKind == StatusEffectKind.PreventTechniques));
                actor.AddStatus(status, 1f, 2, session.RoundNumber, enemy.RuntimeId);
                Assert.That(director.TryGetRequiredTechniqueId(session.Encounter, session, actor, out _), Is.False);
            }
            var resolution = session.ResolveAction(action);
            director.TryCreateNarrativeRequest(session.Encounter, session, action, resolution, out _);
            bool executed = !loseEnergy && !knockout && !silence;
            Assert.That(resolution.ExecutedTechniqueId == eye.TechniqueId, Is.EqualTo(executed));
            if (executed)
            {
                Assert.That(actor.Energy, Is.EqualTo(5));
                Assert.That(enemy.HasStatus("abyssal_mark") && enemy.IntentRevealed, Is.True);
            }
            if (silence) Assert.That(actor.Energy, Is.EqualTo(30), "A blocked technique spent Energy.");
            var attack = new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Attack, new[] { actor.RuntimeId });
            var offensive = session.ResolveAction(attack);
            Assert.That(director.TryCreateNarrativeRequest(session.Encounter, session, attack, offensive, out var request), Is.EqualTo(executed));
            if (executed) Assert.That(request.FullyRecoverPartyOnCompletion, Is.True);
        }

        [Test]
        public void NeighborRepeatIsTactileAndDoesNotRevealAPrisonerName()
        {
            var point = root.AddComponent<WorldPointOfInterestInteractable>();
            point.Configure("gf01_neighboring_cell", Text("cell"), Text("old"), world, null);
            ChapterOneOpeningContentBuilder.ConfigureCellObservations(point);
            Assert.That(point.Description.Resolve(), Is.EqualTo("Una catena striscia oltre il muro. Qualcuno respira."));
            Assert.That(point.RepeatDescription.Resolve(), Is.EqualTo("Il respiro continua, dall'altra parte."));
            point.Interact(null);
            Assert.That(point.Interact(null), Does.Contain("Il respiro continua, dall'altra parte."));
        }

        [Test]
        public void BlockedWarriorAttackDoesNotBreakTheStoneEvenAfterExecutedEye()
        {
            CreateOrdeal(30, out var session, out var actor, out var enemy, out var director, out var eye);
            var action = new CombatActionSelection(actor.RuntimeId, CombatCommandType.Technique, new[] { enemy.RuntimeId }, eye);
            Assert.That(session.TryQueuePlayerAction(action, out _), Is.True);
            Assert.That(session.PrepareRound(), Is.True);
            session.BeginResolution();
            var resolution = session.ResolveAction(action);
            Assert.That(director.TryCreateNarrativeRequest(session.Encounter, session, action, resolution, out _), Is.False);
            var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            var block = content.Statuses.First(status => status.Effects.Any(effect => effect.EffectKind == StatusEffectKind.SkipAction));
            enemy.AddStatus(block, 1f, 2, session.RoundNumber, actor.RuntimeId);
            var attack = new CombatActionSelection(enemy.RuntimeId, CombatCommandType.Attack, new[] { actor.RuntimeId });
            var failed = session.ResolveAction(attack);
            Assert.That(failed.Events.Any(entry => entry.Kind == CombatEventKind.Failed), Is.True);
            Assert.That(director.TryCreateNarrativeRequest(session.Encounter, session, attack, failed, out _), Is.False);
        }

        private void CreateOrdeal(int energy, out CombatSession session, out CombatantState actor,
            out CombatantState enemy, out CombatNarrativeDirector director, out TechniqueDefinition eye)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset");
            var content = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            var kaelo = catalog.Find("kaelo");
            eye = kaelo.Techniques.Single(technique => technique.TechniqueId == "kaelo.eye_of_the_abyss");
            actor = CombatantState.CreatePartyMember("party.kaelo", 0, kaelo, 1, kaelo.CalculateStats(1), kaelo.CalculateStats(1).maxHealth, energy, 100, "");
            var warrior = content.FindEnemy("ordeal_warrior");
            enemy = CombatantState.CreateEnemy("enemy.warrior", "Guerriero", 0, warrior, 30, 100);
            session = new CombatSession(balance, 1101, content);
            session.Start(content.FindEncounter("gf01_ordeal"), new[] { actor }, new[] { enemy });
            director = root.AddComponent<CombatNarrativeDirector>();
            var beat = new CombatNarrativeBeat();
            beat.Configure("gf01_arena_pact_and_fall", CombatNarrativeFlow.CompleteEncounter, CombatNarrativeTriggerKind.OffensiveAction,
                CombatSide.Enemy, "ordeal_warrior", configuredRequiredObservedTechniqueId: eye.TechniqueId, configuredFullyRecoverPartyOnCompletion: true);
            director.Configure(session.Encounter, new[] { beat });
            director.OnCombatEncounterStarted(session.Encounter, session);
        }

        private StoryObjectInspectionInteractable CreateInspection(StoryConditionSet requirements = null)
        {
            var inspection = root.AddComponent<StoryObjectInspectionInteractable>();
            inspection.Configure(ChapterOneOpeningContentBuilder.WeightId, Text("deposit"), Text("inspection"),
                Text("collected"), Text("repeat"), world, requirements);
            return inspection;
        }

        private static LocalizedWorldText Text(string value)
        {
            var text = new LocalizedWorldText();
            text.Configure("", value, value);
            return text;
        }
    }
}
