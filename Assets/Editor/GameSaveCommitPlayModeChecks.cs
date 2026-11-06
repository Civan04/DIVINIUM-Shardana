using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Called only by the guarded isolated-profile runner; fixtures are runtime objects, not saved assets.
    public static class GameSaveCommitPlayModeChecks
    {
        public static void VerifyCommits(GameSaveSession saveSession)
        {
            GameSaveData baseline = saveSession.CaptureCurrentStateSnapshot();
            InventorySaveComponent inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            PartyRosterComponent party = Object.FindFirstObjectByType<PartyRosterComponent>();
            QuestLogSaveComponent quests = Object.FindFirstObjectByType<QuestLogSaveComponent>();
            QuestRewardCoordinator questRewards = Object.FindFirstObjectByType<QuestRewardCoordinator>();
            ExplorationStateSaveComponent world = Object.FindFirstObjectByType<ExplorationStateSaveComponent>();
            CombatController combat = Object.FindFirstObjectByType<CombatController>();
            QuestCatalog originalCatalog = quests.Catalog;
            QuestCatalog catalog = ScriptableObject.CreateInstance<QuestCatalog>();
            QuestDefinition quest = BuildQuest("durable_test", "durable_test_encounter", "linen_bandage");
            QuestDefinition invalidQuest = BuildQuest("durable_invalid", "unused", "missing_item");
            QuestDefinition standaloneQuest = BuildQuest("durable_standalone", "unused", "linen_bandage");
            catalog.Configure(originalCatalog.Quests.Concat(new[] { quest, invalidQuest, standaloneQuest }).ToArray());
            EncounterDefinition encounter = BuildEncounter(combat.ContentCatalog, "durable_test_encounter", 2);
            GameObject root = new GameObject("Isolated durable encounter test");
            WorldEncounterActor actor = root.AddComponent<WorldEncounterActor>();
            actor.Configure("durable_test_guard", encounter, WorldEncounterTriggerMode.Interaction, true, world, combat);
            string path = GameSaveManager.GetSaveSlotPath(saveSession.ActiveSlotIndex);
            string temporary = path + ".tmp";
            int grantNotifications = 0;
            Action<IReadOnlyList<QuestRewardGrantResult>> onGrant = granted =>
            {
                GameSaveData persisted = GameSaveManager.Load(saveSession.ActiveSlotIndex);
                Require(granted.All(reward => persisted.quests.Any(item => item.questId == reward.QuestId && item.rewardsClaimed)),
                    "Reward UI was notified before the grant was persisted.");
                Require(persisted.customData.Any(entry => entry.key == "world.exploration.encounter.durable_test_guard" && entry.value == "1"),
                    "Reward UI saw a snapshot without the defeated source.");
                if (combat.Session != null)
                    Require(!CombatOutcomeCommitter.Commit(combat.Session, encounter, party, inventory, quests, questRewards, saveSession, actor, combat).CommitSucceeded,
                        "An observer re-entered an unfinished outcome commit.");
                grantNotifications++;
            };
            questRewards.RewardsGranted += onGrant;
            try
            {
                quests.Configure(catalog);
                quests.SetQuestState(quest.QuestId, QuestSaveState.Active);
                inventory.SetBronze(1000);
                int cap = inventory.FindDefinition("linen_bandage").MaximumQuantity;
                inventory.AddItem("linen_bandage", cap);
                Require(saveSession.SaveNow(), "Could not save the pre-combat fixture.");
                string before = File.ReadAllText(path);
                int experienceBefore = party.FindMember("kaelo").experience;
                Require(actor.TryBeginEncounter(), "Could not start the real world encounter.");
                Require(saveSession.IsSavingSuspended && !saveSession.SaveNow() && saveSession.CaptureCurrentStateSnapshot() == null,
                    "Combat allowed a partial ordinary snapshot.");
                CombatSession battle = combat.Session;
                SetOutcome(battle, CombatOutcome.Victory);
                Directory.CreateDirectory(temporary);
                ShowResult(combat);
                Require(!combat.LastOutcomeResult.CommitSucceeded && combat.View.resultRoot.activeInHierarchy,
                    "Failed victory did not leave a retry result on screen.");
                Require(combat.View.rewardsView.Rows.Count == 0 && !combat.View.rewardsView.bronzeSection.activeSelf &&
                    !combat.View.rewardsView.scroll.gameObject.activeSelf, "Failed save displayed phantom reward rows.");
                Require(inventory.Bronze == 1000 && inventory.PendingRewards.Count == 0 &&
                    party.FindMember("kaelo").experience == experienceBefore &&
                    !world.IsEncounterDefeated(actor.WorldEncounterId) && !quests.FindQuest(quest.QuestId).rewardsClaimed,
                    "Failed victory left partial rewards, EXP, quest or world state.");
                Require(File.ReadAllText(path) == before && grantNotifications == 0 && actor.IsEngaged,
                    "Failed victory changed disk, published a grant or released its source.");
                combat.ContinueAfterResultImmediate();
                Require(CombatController.IsCombatActive && !combat.LastOutcomeResult.CommitSucceeded,
                    "Continue released an unpersisted victory.");
                RequireExclusiveResultHud(combat);
                Directory.Delete(temporary);
                combat.ContinueAfterResultImmediate();
                CombatOutcomeCommitResult result = combat.LastOutcomeResult;
                Require(result.CommitSucceeded && result.SaveSucceeded && !CombatController.IsCombatActive && !actor.IsEngaged,
                    "Victory retry did not persist and release combat.");
                Require(grantNotifications == 1 && inventory.Bronze == 1000 + battle.BronzeReward + 40 &&
                    inventory.PendingRewards.Sum(item => item.quantity) == 5 && world.IsEncounterDefeated(actor.WorldEncounterId),
                    "Victory did not grant once with overflow retained.");
                Require(combat.View.rewardsView.Rows.Count == result.Members.Count + result.Items.Count &&
                    combat.View.rewardsView.Rows.Any(row => row.detailText.text.Contains("In attesa di spazio")),
                    "Retried result did not show committed members/items or pending inventory quantities.");
                int bronzeAfter = inventory.Bronze;
                int experienceAfter = party.FindMember("kaelo").experience;
                Require(ReferenceEquals(result, CombatOutcomeCommitter.Commit(battle, encounter, party, inventory, quests, questRewards, saveSession, actor)),
                    "Repeated commit did not return its successful result.");
                Require(inventory.Bronze == bronzeAfter && party.FindMember("kaelo").experience == experienceAfter && grantNotifications == 1,
                    "Repeated commit duplicated a reward.");
                GameSaveData saved = GameSaveManager.Load(saveSession.ActiveSlotIndex);
                Require(saved.customData.Any(entry => entry.key == "world.exploration.encounter.durable_test_guard" && entry.value == "1") &&
                    saved.quests.Single(item => item.questId == quest.QuestId).rewardsClaimed,
                    "Victory snapshot omitted defeated source or quest reward guard.");
                Require(saveSession.LoadActiveSlot() && !actor.CanBeginEncounter && inventory.PendingRewards.Sum(item => item.quantity) == 5,
                    "Load reactivated the defeated source or lost pending items.");

                inventory.RemoveItem("linen_bandage", 1);
                Require(saveSession.SaveNow(), "Could not save the consumed-item fixture.");
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                Require(!inventory.DeliverPendingRewards() && inventory.GetQuantity("linen_bandage") == cap - 1 &&
                    inventory.PendingRewards.Sum(item => item.quantity) == 5 && File.ReadAllText(path) == before,
                    "Failed pending-item delivery lost or duplicated an item.");
                Directory.Delete(temporary);
                Require(inventory.DeliverPendingRewards() && inventory.GetQuantity("linen_bandage") == cap &&
                    inventory.PendingRewards.Sum(item => item.quantity) == 4, "Pending delivery retry failed.");
                Require(saveSession.LoadActiveSlot() && inventory.PendingRewards.Sum(item => item.quantity) == 4 &&
                    inventory.GetQuantity("linen_bandage") == cap && !inventory.DeliverPendingRewards(),
                    "Load/repeated delivery duplicated pending items.");

                quests.SetQuestState(invalidQuest.QuestId, QuestSaveState.Completed);
                Require(questRewards.ClaimPendingRewards().Count == 0 && !quests.FindQuest(invalidQuest.QuestId).rewardsClaimed &&
                    inventory.Bronze == bronzeAfter && party.FindMember("kaelo").experience == experienceAfter && grantNotifications == 1,
                    "Invalid mission reward was marked claimed or partially granted.");
                quests.SetQuestState(invalidQuest.QuestId, QuestSaveState.NotStarted);
                quests.SetQuestState(standaloneQuest.QuestId, QuestSaveState.Completed);
                Require(saveSession.SaveNow(), "Could not prepare standalone quest reward fixture.");
                before = File.ReadAllText(path);
                Directory.CreateDirectory(temporary);
                Require(questRewards.ClaimPendingRewards().Count == 0 && !quests.FindQuest(standaloneQuest.QuestId).rewardsClaimed &&
                    inventory.Bronze == bronzeAfter && grantNotifications == 1 && File.ReadAllText(path) == before,
                    "Failed standalone quest reward was partially applied or published.");
                Directory.Delete(temporary);
                Require(questRewards.ClaimPendingRewards().Count == 1 && inventory.Bronze == bronzeAfter + 40 && grantNotifications == 2,
                    "Standalone quest reward retry did not grant exactly once.");
                Require(saveSession.LoadActiveSlot() && quests.FindQuest(standaloneQuest.QuestId).rewardsClaimed &&
                    questRewards.ClaimPendingRewards().Count == 0 && inventory.Bronze == bronzeAfter + 40,
                    "Standalone quest reward was lost or duplicated on load.");
                VerifyEscapeAndScriptedRecovery(combat, actor, saveSession, inventory, party, world);
                Debug.Log("Durable commits Play Mode passed: failed victory/retry, world defeat, mission rewards, pending delivery/load, escape and scripted recovery.");
            }
            finally
            {
                questRewards.RewardsGranted -= onGrant;
                if (Directory.Exists(temporary)) Directory.Delete(temporary);
                if (CombatController.IsCombatActive)
                    typeof(CombatController).GetMethod("CloseCombat", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(combat, new object[] { false });
                Object.DestroyImmediate(root);
                quests.Configure(originalCatalog);
                Require(GameSaveManager.Save(baseline) && saveSession.LoadActiveSlot(), "Could not restore the isolated fixture baseline.");
                Object.DestroyImmediate(encounter);
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(quest);
                Object.DestroyImmediate(invalidQuest);
                Object.DestroyImmediate(standaloneQuest);
            }
        }

        private static void VerifyEscapeAndScriptedRecovery(CombatController combat, WorldEncounterActor actor,
            GameSaveSession session, InventorySaveComponent inventory, PartyRosterComponent party, ExplorationStateSaveComponent world)
        {
            EncounterDefinition encounter = BuildEncounter(combat.ContentCatalog, "durable_escape_encounter", 0);
            try
            {
                actor.Configure("durable_escape_guard", encounter, WorldEncounterTriggerMode.Interaction, true, world, combat);
                Require(actor.TryBeginEncounter(), "Could not start escape fixture.");
                int bronzeBefore = inventory.Bronze;
                CombatSession escaped = combat.Session;
                SetOutcome(escaped, CombatOutcome.Escaped);
                ShowResult(combat);
                Require(combat.LastOutcomeResult.CommitSucceeded && inventory.Bronze == bronzeBefore - Mathf.CeilToInt(bronzeBefore * 0.1f) &&
                    !world.IsEncounterDefeated(actor.WorldEncounterId), "Escape incorrectly marked victory or lost its penalty.");
                int afterEscape = inventory.Bronze;
                combat.ContinueAfterResultImmediate();
                Require(session.LoadActiveSlot() && inventory.Bronze == afterEscape && actor.CanBeginEncounter,
                    "Escape penalty or source availability did not survive load.");
                party.ApplyCombatState("kaelo", 1, Array.Empty<PartyStatusSaveData>());
                Require(actor.TryBeginEncounter(), "Could not re-engage after escape.");
                Require(combat.Session.CompleteScriptedEncounter(), "Could not complete the scripted recovery fixture.");
                combat.Session.FullyRecoverParty();
                ShowResult(combat);
                Require(combat.LastOutcomeResult.CommitSucceeded && world.IsEncounterDefeated(actor.WorldEncounterId) &&
                    party.FindMember("kaelo").currentHealth > 1 && inventory.Bronze == afterEscape,
                    "Scripted full recovery was lost, granted ordinary rewards or reused the escape guard.");
                int healedHealth = party.FindMember("kaelo").currentHealth;
                combat.ContinueAfterResultImmediate();
                Require(session.LoadActiveSlot() && party.FindMember("kaelo").currentHealth == healedHealth,
                    "Scripted full recovery did not survive load.");
            }
            finally { Object.DestroyImmediate(encounter); }
        }

        private static QuestDefinition BuildQuest(string id, string encounterId, string itemId)
        {
            var objective = new QuestObjectiveDefinition();
            objective.Configure("win", "Win", "Vinci", 1, "", QuestObjectiveKind.CompleteEncounter, encounterId);
            var item = new QuestItemReward();
            item.Configure(itemId, 3);
            var rewards = new QuestRewardDefinition();
            rewards.Configure(5, 0, 40, new[] { item });
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.Configure(id, QuestCategory.Secondary, "Test", "Test", "", "", "", "", 1, new[] { objective }, rewards);
            return quest;
        }

        private static EncounterDefinition BuildEncounter(CombatContentCatalog catalog, string id, int itemQuantity)
        {
            var enemy = new EncounterEnemyEntry();
            enemy.Configure(catalog.Enemies.First(item => item != null), 1);
            var item = new EncounterItemReward();
            item.Configure("linen_bandage", Mathf.Max(1, itemQuantity));
            var encounter = ScriptableObject.CreateInstance<EncounterDefinition>();
            encounter.Configure(id, "Test", "Test", "", "", "", "", new[] { enemy }, true, 1f,
                itemQuantity > 0 ? new[] { item } : Array.Empty<EncounterItemReward>(), 1, EncounterMusicMode.Silent);
            return encounter;
        }

        private static void SetOutcome(CombatSession battle, CombatOutcome outcome) =>
            typeof(CombatSession).GetProperty("Outcome").SetValue(battle, outcome);

        private static void ShowResult(CombatController combat)
        {
            typeof(CombatController).GetMethod("ShowResult", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(combat, null);
            RequireExclusiveResultHud(combat);
        }

        private static void RequireExclusiveResultHud(CombatController combat)
        {
            var view = combat.View;
            Require(view.resultRoot.activeInHierarchy && !view.partyContent.gameObject.activeSelf &&
                !view.enemyContent.gameObject.activeSelf && !view.commandPanel.gameObject.activeSelf &&
                !view.logRoot.activeSelf && !view.panels.inputShield.activeSelf,
                "Result/retry overlaps live combat HUD or is blocked by an obsolete input shield.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
