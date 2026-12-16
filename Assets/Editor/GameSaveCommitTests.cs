using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameSaveCommitTests
    {
        private GameObject root;
        private InventorySaveComponent inventory;
        private PartyRosterComponent party;
        private QuestLogSaveComponent quests;
        private ExplorationStateSaveComponent world;
        private QuestRewardCoordinator rewards;
        private UIAudioService previousAudio;
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Commit test owners");
            FieldInfo audioInstance = typeof(UIAudioService).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            previousAudio = (UIAudioService)audioInstance.GetValue(null);
            audioInstance.SetValue(null, root.AddComponent<UIAudioService>());
            inventory = root.AddComponent<InventorySaveComponent>();
            inventory.Configure(AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset"), 100);
            party = root.AddComponent<PartyRosterComponent>();
            var balance = AssetDatabase.LoadAssetAtPath<CombatBalanceProfile>("Assets/GameData/Combat/CombatBalance_Normal.asset");
            party.Configure(AssetDatabase.LoadAssetAtPath<CharacterCatalog>("Assets/GameData/Characters/CharacterCatalog.asset"),
                inventory.Catalog, balance, new[] { "kaelo" });
            party.RestoreSave(new GameSaveData
            {
                party = new PartySaveData
                {
                    members = new List<PartyMemberSaveData> { new PartyMemberSaveData { characterId = "kaelo", level = 1, currentHealth = 50, isAvailable = true } },
                    activeCharacterIds = new List<string> { "kaelo" }
                }
            });
            quests = root.AddComponent<QuestLogSaveComponent>();
            world = root.AddComponent<ExplorationStateSaveComponent>();
            rewards = root.AddComponent<QuestRewardCoordinator>();
            rewards.Configure(quests, party, inventory, balance);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            typeof(UIAudioService).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousAudio);
            foreach (ScriptableObject asset in assets) Object.DestroyImmediate(asset);
            assets.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RejectionOrExceptionRollsBackAllOwnersWithoutNotifications(bool throws)
        {
            int notifications = 0;
            inventory.Changed += () => notifications++;
            world.Changed += () => notifications++;
            Assert.That(GameSaveCommitCoordinator.TryExecute(null, "rejected",
                new IGameSaveParticipant[] { inventory, world }, () =>
                {
                    inventory.AddBronze(20);
                    world.MarkEncounterDefeated("guard");
                    if (throws) throw new InvalidOperationException("rejected effect");
                    return false;
                }, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(inventory.Bronze, Is.EqualTo(100));
            Assert.That(world.IsEncounterDefeated("guard"), Is.False);
            Assert.That(notifications, Is.Zero);
            Assert.That(GameSaveCommitCoordinator.IsCommitting, Is.False);
        }

        [Test]
        public void ObserversReceiveOnlyTheCoherentFinalState()
        {
            int notifications = 0;
            inventory.Changed += () =>
            {
                Assert.That(world.IsEncounterDefeated("guard"), Is.True);
                Assert.That(GameSaveCommitCoordinator.IsCommitting, Is.False);
                notifications++;
            };
            Assert.That(GameSaveCommitCoordinator.TryExecute(null, "success",
                new IGameSaveParticipant[] { inventory, world }, () =>
                {
                    inventory.AddBronze(20);
                    Assert.That(notifications, Is.Zero);
                    world.MarkEncounterDefeated("guard");
                    return true;
                }, out _), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void NestedCommitCannotMutateState()
        {
            Assert.That(GameSaveCommitCoordinator.TryExecute(null, "outer", new[] { inventory }, () =>
            {
                Assert.That(GameSaveCommitCoordinator.TryExecute(null, "inner", new[] { inventory }, () =>
                {
                    inventory.AddBronze(20);
                    return true;
                }, out _), Is.False);
                return true;
            }, out _), Is.True);
            Assert.That(inventory.Bronze, Is.EqualTo(100));
        }

        [TestCase(null)]
        [TestCase("missing_item")]
        public void MissingQuestOrItemDefinitionNeverMarksRewardsClaimed(string itemId)
        {
            if (itemId != null) ConfigureQuest(itemId);
            quests.SetQuestState("test_reward", QuestSaveState.Completed);
            int experience = party.FindMember("kaelo").experience;
            Assert.That(rewards.ClaimPendingRewards().Count, Is.Zero);
            Assert.That(rewards.LastCommitError, Is.Not.Empty);
            Assert.That(quests.FindQuest("test_reward").rewardsClaimed, Is.False);
            Assert.That(inventory.Bronze, Is.EqualTo(100));
            Assert.That(party.FindMember("kaelo").experience, Is.EqualTo(experience));
        }

        [Test]
        public void FullBagPreservesWholeRewardAndDeliversIncrementallyOnlyOnce()
        {
            ConfigureQuest("linen_bandage");
            int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
            inventory.AddItem("linen_bandage", cap);
            quests.SetQuestState("test_reward", QuestSaveState.Completed);
            int published = 0;
            rewards.RewardsGranted += _ => published++;
            Assert.That(rewards.ClaimPendingRewards().Count, Is.EqualTo(1));
            Assert.That(quests.FindQuest("test_reward").rewardsClaimed, Is.True);
            Assert.That(inventory.Bronze, Is.EqualTo(140));
            Assert.That(inventory.PendingRewards[0].quantity, Is.EqualTo(3));
            Assert.That(rewards.ClaimPendingRewards().Count, Is.Zero);
            Assert.That(published, Is.EqualTo(1));

            var save = new GameSaveData();
            inventory.CaptureSave(save);
            inventory.RestoreSave(JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(save)));
            Assert.That(inventory.PendingRewards[0].quantity, Is.EqualTo(3));
            inventory.RemoveItem("linen_bandage", 2);
            Assert.That(inventory.DeliverPendingRewards(), Is.True);
            Assert.That(inventory.GetQuantity("linen_bandage"), Is.EqualTo(cap));
            Assert.That(inventory.PendingRewards[0].quantity, Is.EqualTo(1));
            inventory.RemoveItem("linen_bandage", 1);
            Assert.That(inventory.DeliverPendingRewards(), Is.True);
            Assert.That(inventory.PendingRewards.Count, Is.Zero);
            Assert.That(inventory.DeliverPendingRewards(), Is.False);
            Assert.That(inventory.Bronze, Is.EqualTo(140));
        }

        [Test]
        public void PendingGrantIsRolledBackWithTheRestOfTheReward()
        {
            int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
            inventory.AddItem("linen_bandage", cap);
            Assert.That(GameSaveCommitCoordinator.TryExecute(null, "pending_rejected", new[] { inventory }, () =>
            {
                inventory.TryGrantReward("linen_bandage", 3, out _, out _);
                return false;
            }, out _), Is.False);
            Assert.That(inventory.PendingRewards.Count, Is.Zero);
            Assert.That(inventory.GetQuantity("linen_bandage"), Is.EqualTo(cap));
        }

        [Test]
        public void InvalidRewardNeverBecomesAnUnknownInventoryItem()
        {
            Assert.That(inventory.TryGrantReward("missing_item", 1, out _, out _), Is.False);
            Assert.That(inventory.PendingRewards.Count, Is.Zero);
            Assert.That(inventory.GetQuantity("missing_item"), Is.Zero);
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("invalid")]
        public void MalformedPendingRewardIsRejectedWithoutReplacingTheInventory(string value)
        {
            var save = new GameSaveData { bronze = 0 };
            save.customData.Add(new SaveKeyValue { key = "inventory.pending_reward.linen_bandage", value = value });
            Assert.Throws<InvalidOperationException>(() => inventory.RestoreSave(save));
            Assert.That(inventory.Bronze, Is.EqualTo(100));
        }

        [Test]
        public void DuplicatePendingRewardCannotSilentlyMultiplyOrDropItsQuantity()
        {
            var save = new GameSaveData();
            save.customData.Add(new SaveKeyValue { key = "inventory.pending_reward.linen_bandage", value = "2" });
            save.customData.Add(new SaveKeyValue { key = "inventory.pending_reward.linen_bandage", value = "3" });
            Assert.Throws<InvalidOperationException>(() => inventory.RestoreSave(save));
        }

        private void ConfigureQuest(string itemId)
        {
            var item = new QuestItemReward();
            item.Configure(itemId, 3);
            var grant = new QuestRewardDefinition();
            grant.Configure(5, 0, 40, new[] { item });
            QuestDefinition definition = ScriptableObject.CreateInstance<QuestDefinition>();
            definition.Configure("test_reward", QuestCategory.Secondary, "Test", "Test", "", "", "", "", 1,
                Array.Empty<QuestObjectiveDefinition>(), grant);
            QuestCatalog catalog = ScriptableObject.CreateInstance<QuestCatalog>();
            catalog.Configure(new[] { definition });
            assets.Add(definition);
            assets.Add(catalog);
            quests.Configure(catalog);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DialogueBatchRollsBackEarlierEffectsAndChoiceThenRetriesExactlyOnce(bool missingQuest)
        {
            var state = root.AddComponent<DialogueSaveComponent>();
            var controller = root.AddComponent<DialogueController>();
            controller.Configure(null, state);
            var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
            assets.Add(dialogue);
            dialogue.Configure("test_dialogue", DialoguePresentationMode.Standard, null, null, "start",
                new List<DialogueNodeData> { new DialogueNodeData { nodeId = "start", type = DialogueNodeType.End } });
            typeof(DialogueController).GetField("activeDialogue", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, dialogue);
            var effects = new List<DialogueEventData>
            {
                new DialogueEventData { eventId = "test.variable", type = DialogueEventType.SetVariable, key = "answer", value = "yes" },
                new DialogueEventData { eventId = "test.item", type = missingQuest ? DialogueEventType.SetQuestState :
                    DialogueEventType.GiveItem, key = missingQuest ? "missing_quest" : "missing_item", amount = 3 }
            };
            MethodInfo execute = typeof(DialogueController).GetMethod("ExecuteEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            Action recordChoice = () => state.RecordChoice("test_dialogue", "start", 0);
            Assert.That(execute.Invoke(controller, new object[] { effects, "start", recordChoice, false }), Is.False);
            Assert.That(state.GetVariable("answer"), Is.Empty);
            Assert.That(state.HasExecutedEvent("test.variable"), Is.False);
            var save = new GameSaveData();
            state.CaptureSave(save);
            Assert.That(save.customData.Any(entry => entry.key.StartsWith("dialogue.choice.")), Is.False);
            effects[1].key = "linen_bandage";
            effects[1].type = DialogueEventType.GiveItem;
            int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
            inventory.AddItem("linen_bandage", cap);
            Assert.That(execute.Invoke(controller, new object[] { effects, "start", recordChoice, false }), Is.True);
            Assert.That(state.GetVariable("answer"), Is.EqualTo("yes"));
            Assert.That(state.HasExecutedEvent("test.item"), Is.True);
            Assert.That(inventory.PendingRewards.Single().quantity, Is.EqualTo(3));
            Assert.That(execute.Invoke(controller, new object[] { effects, "start", recordChoice, false }), Is.True);
            Assert.That(inventory.PendingRewards.Single().quantity, Is.EqualTo(3));
        }

        [Test]
        public void DialogueDefersEventNodesUntilTemporarySaveBlockEnds()
        {
            var state = root.AddComponent<DialogueSaveComponent>();
            var controller = root.AddComponent<DialogueController>();
            controller.Configure(null, state);
            var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
            assets.Add(dialogue);
            dialogue.Configure("blocked_dialogue", DialoguePresentationMode.Standard, null, null, "end",
                new List<DialogueNodeData> { new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End,
                    events = new List<DialogueEventData> { new DialogueEventData {
                        type = DialogueEventType.SetVariable, key = "ready", value = "yes" } } } });
            typeof(DialogueController).GetField("activeDialogue", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, dialogue);
            var session = root.AddComponent<GameSaveSession>();
            typeof(GameSaveSession).GetProperty("InitializationState").SetValue(session, GameSaveInitializationState.Ready);
            session.SuspendSaving(root);
            var enter = typeof(DialogueController).GetMethod("EnterNode", BindingFlags.Instance | BindingFlags.NonPublic);
            enter.Invoke(controller, new object[] { "end" });
            controller.AdvanceDialogue();
            Assert.That(controller.LastCommitError, Is.Null);
            Assert.That(state.GetVariable("ready"), Is.Empty);
            Assert.That(state.HasCompleted(dialogue.ConversationId), Is.False);
            Assert.That(typeof(DialogueController).GetField("pendingCommitRetry", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller), Is.Null);
            var pending = (Action)typeof(DialogueController).GetField("pendingSaveContext", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);
            Assert.That(pending, Is.Not.Null);
            session.ResumeSaving(root);
            Object.DestroyImmediate(session);
            pending();
            Assert.That(controller.LastCommitError, Is.Null);
            Assert.That(state.GetVariable("ready"), Is.EqualTo("yes"));
            Assert.That(state.HasCompleted(dialogue.ConversationId), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DialogueWaitsForExternalOwnersButAllowsItsOwnStorySave(bool storyOwned)
        {
            var controller = root.AddComponent<DialogueController>();
            var session = root.AddComponent<GameSaveSession>();
            typeof(GameSaveSession).GetProperty("InitializationState").SetValue(session, GameSaveInitializationState.Ready);
            if (storyOwned)
                typeof(DialogueController).GetField("storyCompletion", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(controller, new Func<Func<bool>, bool>(effect => effect()));
            var blocked = typeof(DialogueController).GetMethod("IsSaveContextBlocked", BindingFlags.Instance | BindingFlags.NonPublic);
            session.SuspendSaving(controller);
            Assert.That(blocked.Invoke(controller, null), Is.EqualTo(!storyOwned));
            session.SuspendSaving(root);
            Assert.That(blocked.Invoke(controller, null), Is.True);
            session.ResumeSaving(root);
            Assert.That(blocked.Invoke(controller, null), Is.EqualTo(!storyOwned));
            session.ResumeSaving(controller);
            Assert.That(blocked.Invoke(controller, null), Is.False);
            session.SuspendSaving(root);
            typeof(DialogueController).GetField("completionMessageIndex", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, 0);
            Assert.That(blocked.Invoke(controller, null), Is.False, "Already committed messages must allow a pending scene transition to finish.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CriticalPickupRetainsOverflowWhileOrdinaryPickupStaysAvailable(bool critical)
        {
            int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
            inventory.AddItem("linen_bandage", cap);
            var pickup = root.AddComponent<WorldPickupInteractable>();
            pickup.Configure("full_bag", "linen_bandage", 2, 5, world, inventory, quests,
                configuredCriticalPickup: critical);
            pickup.Interact(null);
            Assert.That(pickup.IsCollected, Is.EqualTo(critical));
            Assert.That(inventory.PendingRewards.Sum(item => item.quantity), Is.EqualTo(critical ? 2 : 0));
            Assert.That(inventory.Bronze, Is.EqualTo(critical ? 105 : 100));
            pickup.Interact(null);
            Assert.That(inventory.PendingRewards.Sum(item => item.quantity), Is.EqualTo(critical ? 2 : 0));
        }

        [Test]
        public void InvalidPickupQuestBindingRollsBackInventoryBronzeAndSource()
        {
            var binding = new QuestInteractionProgressBinding();
            binding.Configure("missing_quest", "missing_objective");
            var pickup = root.AddComponent<WorldPickupInteractable>();
            pickup.Configure("invalid_binding", "linen_bandage", 2, 10, world, inventory, quests, new[] { binding });
            pickup.Interact(null);
            Assert.That(inventory.GetQuantity("linen_bandage"), Is.Zero);
            Assert.That(inventory.Bronze, Is.EqualTo(100));
            Assert.That(pickup.IsCollected, Is.False);
        }

        [Test]
        public void StoryObserversNeverSeeRolledBackCompletion()
        {
            var state = root.AddComponent<StoryFlowStateSaveComponent>();
            state.BeginSequence("chapter", "sequence");
            int notifications = 0;
            state.Changed += () => notifications++;
            Assert.That(GameSaveCommitCoordinator.TryExecute(null, "story_rejected", new IGameSaveParticipant[] { state },
                () => { state.CompleteSequence("sequence"); return false; }, out _), Is.False);
            Assert.That(state.ActiveSequenceId, Is.EqualTo("sequence"));
            Assert.That(state.IsSequenceCompleted("sequence"), Is.False);
            Assert.That(notifications, Is.Zero);
        }

        [Test]
        public void MissingSavedSequenceIsNotSilentlyCancelled()
        {
            var state = root.AddComponent<StoryFlowStateSaveComponent>();
            state.BeginSequence("chapter", "unknown_sequence");
            var story = root.AddComponent<StoryFlowController>();
            story.Configure(Array.Empty<StoryChapterDefinition>(), state, null, quests, null, null);
            typeof(StoryFlowController).GetMethod("ResumeActiveSequence", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(story, null);
            Assert.That(story.LastCommitError, Does.Contain("unknown_sequence"));
            Assert.That(state.ActiveSequenceId, Is.EqualTo("unknown_sequence"));
            Assert.That(state.IsSequenceCompleted("unknown_sequence"), Is.False);
            Assert.That(story.CompleteActiveSequence("unknown_sequence"), Is.False);
            Assert.That(state.ActiveSequenceId, Is.EqualTo("unknown_sequence"));
        }

        [TestCase("")]
        [TestCase("duplicate")]
        public void PersistentDialogueIdsMustBeExplicitAndUnique(string secondId)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
            assets.Add(dialogue);
            dialogue.Configure("validation", DialoguePresentationMode.Standard, null, null, "start",
                new List<DialogueNodeData> { new DialogueNodeData { nodeId = "start", type = DialogueNodeType.End,
                    events = new List<DialogueEventData> {
                        new DialogueEventData { eventId = "duplicate", type = DialogueEventType.UnlockFlag, key = "a" },
                        new DialogueEventData { eventId = secondId, type = DialogueEventType.UnlockFlag, key = "b" } } } });
            Assert.That(dialogue.IsValid(out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
        }

        [Test]
        public void ExistingDialogueAssetsStillValidate()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueAsset"))
            {
                var dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(dialogue.IsValid(out string error), Is.True, dialogue.name + ": " + error);
            }
        }

        [Test]
        public void KeyItemPickupIsAutomaticallyCritical()
        {
            var item = ScriptableObject.CreateInstance<KeyItemDefinition>();
            item.ConfigureCommon("critical_key", "Key", "Chiave", "", "", ItemCategory.KeyItem, ItemRarity.Unique, 1, -1);
            var catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            catalog.Configure(new[] { item });
            assets.Add(item);
            assets.Add(catalog);
            inventory.Configure(catalog);
            inventory.AddItem(item.ItemId, 1);
            var pickup = root.AddComponent<WorldPickupInteractable>();
            pickup.Configure("key_source", item.ItemId, 1, 0, world, inventory);
            Assert.That(pickup.IsCritical, Is.True);
            pickup.Interact(null);
            Assert.That(pickup.IsCollected, Is.True);
            Assert.That(inventory.PendingRewards.Single().quantity, Is.EqualTo(1));
        }

        [Test]
        public void PickupObtainObjectiveIsNotCountedAgainThroughItsExplicitBinding()
        {
            var objective = new QuestObjectiveDefinition();
            objective.Configure("collect", "Collect", "Raccogli", 2, "", QuestObjectiveKind.ObtainItem, "linen_bandage");
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Configure("collection", QuestCategory.Secondary, "Test", "Test", "", "", "", "", 1,
                new[] { objective }, new QuestRewardDefinition());
            var catalog = ScriptableObject.CreateInstance<QuestCatalog>();
            catalog.Configure(new[] { quest });
            assets.Add(quest);
            assets.Add(catalog);
            quests.Configure(catalog);
            quests.SetQuestState(quest.QuestId, QuestSaveState.Active);
            var binding = new QuestInteractionProgressBinding();
            binding.Configure(quest.QuestId, objective.ObjectiveId);
            var pickup = root.AddComponent<WorldPickupInteractable>();
            pickup.Configure("single_item", "linen_bandage", 1, 0, world, inventory, quests, new[] { binding });
            pickup.Interact(null);
            Assert.That(quests.FindQuest(quest.QuestId).objectives.Single().currentAmount, Is.EqualTo(1));
            Assert.That(quests.FindQuest(quest.QuestId).state, Is.EqualTo(QuestSaveState.Active));
        }
    }
}
