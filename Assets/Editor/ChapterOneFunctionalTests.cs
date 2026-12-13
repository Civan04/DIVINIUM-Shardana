using System;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneFunctionalTests
    {
        [Test] public void EarnedRecoveryAllowsAnUnchangedSnapshot()
        {
            var before = Fixture();
            Assert.DoesNotThrow(() => ChapterOneFunctionalChecks.AssertPersistent(before, Clone(before), "unchanged"));
        }

        [TestCase("identity")] [TestCase("scene")] [TestCase("money")] [TestCase("inventory")]
        [TestCase("health")] [TestCase("status")] [TestCase("experience")] [TestCase("flag")] [TestCase("receipt")]
        public void EarnedRecoveryRejectsLostOrDuplicatedDurableState(string change)
        {
            var before = Fixture(); var after = Clone(before);
            switch (change)
            {
                case "identity": after.saveId = "different"; break;
                case "scene": after.sceneName = "MainMenu"; break;
                case "money": after.bronze++; break;
                case "inventory": after.inventory[0].quantity++; break;
                case "health": after.party.members[0].currentHealth++; break;
                case "status": after.party.members[0].statuses.Add(new PartyStatusSaveData { statusId = "poisoned" }); break;
                case "experience": after.party.members[0].experience++; break;
                case "flag": after.unlockedFlags.Clear(); break;
                case "receipt": after.customData.Clear(); break;
            }
            Assert.Throws<InvalidOperationException>(() => ChapterOneFunctionalChecks.AssertPersistent(before, after, change));
        }

        private static GameSaveData Fixture()
        {
            var data = new GameSaveData { saveId = "earned-fixture", sceneName = "Chapter01_Veins", bronze = 31 };
            data.party.members.Add(new PartyMemberSaveData { characterId = "kaelo", currentHealth = 17, experience = 41 });
            data.inventory.Add(new InventoryItemSaveData { itemId = "linen_bandage", quantity = 2 });
            data.unlockedFlags.Add("earned.flag");
            data.customData.Add(new SaveKeyValue { key = "save.commit.earned", value = "1" });
            return data;
        }
        private static GameSaveData Clone(GameSaveData data) => JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
    }
}
