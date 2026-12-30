using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class GameSaveStorageTests
    {
        private GameSaveStorage storage;
        private object previousStorage;
        private bool hadActiveSlot;
        private int previousActiveSlot;
        private static readonly FieldInfo StorageOverride = typeof(GameSaveManager)
            .GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);

        [SetUp]
        public void SetUp()
        {
            storage = new GameSaveStorage(Path.Combine(Path.GetTempPath(),
                "divinium-save-tests-" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(storage.DirectoryPath);
            previousStorage = StorageOverride.GetValue(null);
            StorageOverride.SetValue(null, storage);
            hadActiveSlot = PlayerPrefs.HasKey(GameSaveManager.ActiveSlotPreferenceKey);
            previousActiveSlot = GameSaveManager.ActiveSlotIndex;
        }

        [TearDown]
        public void TearDown()
        {
            StorageOverride.SetValue(null, previousStorage);
            if (hadActiveSlot)
            {
                GameSaveManager.ActiveSlotIndex = previousActiveSlot;
            }
            else
            {
                PlayerPrefs.DeleteKey(GameSaveManager.ActiveSlotPreferenceKey);
                PlayerPrefs.Save();
            }
            Directory.Delete(storage.DirectoryPath, true);
        }

        [Test]
        public void NewGameRoundTripsWithoutChangingSchemaOrCustomData()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            Assert.That(save, Is.Not.Null);
            save.customData.Add(new SaveKeyValue { key = "unknown.owner", value = "keep" });
            save.bronze = 25;
            Assert.That(GameSaveManager.Save(save), Is.True);
            GameSaveData loaded = GameSaveManager.Load(0);
            Assert.That(loaded.saveId, Is.EqualTo(save.saveId));
            Assert.That(loaded.schemaVersion, Is.EqualTo(7));
            Assert.That(loaded.customData[0].value, Is.EqualTo("keep"));
            Assert.That(loaded.bronze, Is.EqualTo(25));
            Assert.That(GameSaveManager.ActiveSlotIndex, Is.Zero);
            Assert.That(File.Exists(storage.GetPath(0) + ".tmp"), Is.False);
        }

        [TestCase(QuestSaveState.Active, 44, 44)]
        [TestCase(QuestSaveState.Active, 100, 99)]
        [TestCase(QuestSaveState.Completed, 0, 100)]
        [TestCase(QuestSaveState.NotStarted, 80, 0)]
        public void SaveMenusResolveOldZeroProgressFromEachSlotWithoutRewritingIt(QuestSaveState state, int percent, int expected)
        {
            var save = GameSaveManager.CreateNewGame(0, "Chapter01_Veins", "Vene");
            save.quests.Add(new QuestSaveData { questId = ChapterOneContentBuilder.QuestId, state = state, progressPercent = percent });
            save.progressPercent = 0;
            Assert.That(GameSaveManager.Save(save), Is.True);
            string original = File.ReadAllText(storage.GetPath(0));
            var other = GameSaveManager.CreateNewGame(1, "Chapter01_Arena", "Arena");
            other.quests.Add(new QuestSaveData { questId = ChapterOneContentBuilder.QuestId, state = QuestSaveState.Active, progressPercent = 22 });
            Assert.That(GameSaveManager.Save(other), Is.True);
            Assert.That(GameSaveManager.GetMetadata(0).progressPercent, Is.EqualTo(expected));
            Assert.That(GameSaveManager.GetMetadata(1).progressPercent, Is.EqualTo(22));
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(original));
            Assert.That(GameSaveManager.Load(0).progressPercent, Is.Zero);
        }

        [Test]
        public void ConfiguredNewGameArrivalIsAlreadyPersistedInTheFirstSave()
        {
            GameSaveData data = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle", "cells_start");
            Assert.That(data, Is.Not.Null);
            Assert.That(DiviniumShardana.Story.SceneArrivalCoordinator.GetPendingArrival(data), Is.EqualTo("cells_start"));
            Assert.That(DiviniumShardana.Story.SceneArrivalCoordinator.GetPendingArrival(GameSaveManager.Load(0)), Is.EqualTo("cells_start"));
        }

        [Test]
        public void ReplacementKeepsPreviousCompleteSaveAsBackup()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            string previous = File.ReadAllText(storage.GetPath(0));
            save.bronze = 10;
            Assert.That(GameSaveManager.Save(save), Is.True);
            Assert.That(File.ReadAllText(storage.GetPath(0) + ".bak"), Is.EqualTo(previous));
            save.bronze = 20;
            Assert.That(GameSaveManager.Save(save), Is.True);
            Assert.That(GameSaveManager.Load(0).bronze, Is.EqualTo(20));
        }

        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("{\"sceneName\":\"Cells\",\"player\":{}}")]
        [TestCase("{\"sceneName\":\"Cells\",\"player\":{},\"schemaVersion\":7}")]
        [TestCase("{\"sceneName\":\"Cells\",\"player\":{},\"schemaVersion\":\"7\"}")]
        [TestCase("{\"sceneName\":\"Cells\",\"saveId\":\"id\",\"player\":{},\"schemaVersion\":7}")]
        [TestCase("{\"sceneName\":\"Cells\",\"player\":{},\"schemaVersion\":1,\"schemaVersion\":1}")]
        public void CorruptFilesAreOccupiedNotEmpty(string json)
        {
            File.WriteAllText(storage.GetPath(0), json);
            Assert.That(GameSaveManager.LoadWithStatus(0).Status, Is.EqualTo(GameSaveLoadStatus.Corrupt));
            GameSaveMetadata metadata = GameSaveManager.GetMetadata(0);
            Assert.That(metadata.exists, Is.True);
            Assert.That(metadata.CanLoad, Is.False);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(json));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidOrMissingPrimaryRecoversBackupWithoutRewritingFiles(bool missing)
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            save.bronze = 20;
            Assert.That(GameSaveManager.Save(save), Is.True);
            if (missing) File.Delete(storage.GetPath(0));
            else File.WriteAllText(storage.GetPath(0), "{");
            GameSaveLoadResult result = GameSaveManager.LoadWithStatus(0);
            Assert.That(result.Status, Is.EqualTo(GameSaveLoadStatus.RecoveredBackup));
            Assert.That(result.Data.bronze, Is.Zero);
            Assert.That(GameSaveManager.GetMetadata(0).CanLoad, Is.True);
            Assert.That(GameSaveManager.HasSave(0), Is.True);
            Assert.That(File.Exists(storage.GetPath(0)), Is.EqualTo(!missing));
        }

        [Test]
        public void SavingRecoveredDataPreservesValidBackupAndDamagedOriginal()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            Assert.That(GameSaveManager.Save(save), Is.True);
            string backup = File.ReadAllText(storage.GetPath(0) + ".bak");
            File.WriteAllText(storage.GetPath(0), "{");
            Assert.That(GameSaveManager.Save(GameSaveManager.Load(0)), Is.True);
            Assert.That(File.ReadAllText(storage.GetPath(0) + ".bak"), Is.EqualTo(backup));
            string[] preserved = Directory.GetFiles(storage.DirectoryPath, "*.rejected.*");
            Assert.That(preserved.Length, Is.EqualTo(1));
            Assert.That(File.ReadAllText(preserved[0]), Is.EqualTo("{"));
        }

        [Test]
        public void FutureVersionBlocksLoadSaveAndNewGameWithoutChangingFilesOrActiveSlot()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            Assert.That(GameSaveManager.Save(save), Is.True);
            save.schemaVersion = 8;
            string future = JsonUtility.ToJson(save);
            File.WriteAllText(storage.GetPath(0), future);
            GameSaveManager.ActiveSlotIndex = 2;
            Assert.That(GameSaveManager.LoadWithStatus(0).Status,
                Is.EqualTo(GameSaveLoadStatus.UnsupportedVersion));
            Assert.Throws<InvalidOperationException>(() => save.EnsureDefaults());
            Assert.That(GameSaveManager.Clone(save), Is.Null);
            ExpectWriteFailure();
            Assert.That(GameSaveManager.Save(save), Is.False);
            ExpectWriteFailure();
            Assert.That(GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle"), Is.Null);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(future));
            Assert.That(GameSaveManager.ActiveSlotIndex, Is.EqualTo(2));
        }

        [Test]
        public void FailedTemporaryWritePreservesSaveBackupCheckpointAndActiveSlot()
        {
            GameSaveData save = CreateCheckpoint();
            Assert.That(GameSaveManager.Save(save), Is.True);
            string primary = File.ReadAllText(storage.GetPath(0));
            string backup = File.ReadAllText(storage.GetPath(0) + ".bak");
            string checkpoint = File.ReadAllText(storage.GetPath(0, true));
            Directory.CreateDirectory(storage.GetPath(0) + ".tmp");
            GameSaveManager.ActiveSlotIndex = 2;
            ExpectWriteFailure();
            Assert.That(GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle"), Is.Null);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(storage.GetPath(0) + ".bak"), Is.EqualTo(backup));
            Assert.That(File.ReadAllText(storage.GetPath(0, true)), Is.EqualTo(checkpoint));
            Assert.That(GameSaveManager.ActiveSlotIndex, Is.EqualTo(2));
        }

        [Test]
        public void FailedReplacementPreservesPrimaryAndCheckpoint()
        {
            CreateCheckpoint();
            string primary = File.ReadAllText(storage.GetPath(0));
            string checkpoint = File.ReadAllText(storage.GetPath(0, true));
            Directory.CreateDirectory(storage.GetPath(0) + ".bak");
            ExpectWriteFailure();
            Assert.That(GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle"), Is.Null);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(storage.GetPath(0, true)), Is.EqualTo(checkpoint));
            Assert.That(File.Exists(storage.GetPath(0) + ".tmp"), Is.False);
        }

        [Test]
        public void SuccessfulNewGameInvalidatesOldCheckpointOnlyAfterCommit()
        {
            GameSaveData previous = CreateCheckpoint();
            GameSaveData replacement = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            Assert.That(replacement.saveId, Is.Not.EqualTo(previous.saveId));
            Assert.That(GameSaveManager.LoadCheckpointSnapshot(0), Is.Null);
            Assert.That(File.Exists(storage.GetPath(0, true)), Is.False);
            Assert.That(File.Exists(storage.GetPath(0) + ".bak"), Is.True);
        }

        [Test]
        public void ExistingLegacyMigrationRunsOnCopyAndKeepsOriginal()
        {
            string legacy = "{\"schemaVersion\":1,\"sceneName\":\"Gameplay\",\"player\":{\"playerId\":\"player\",\"level\":3,\"currentHealth\":42,\"maxHealth\":118}}";
            File.WriteAllText(storage.GetPath(0), legacy);
            GameSaveData loaded = GameSaveManager.Load(0);
            Assert.That(loaded.schemaVersion, Is.EqualTo(7));
            Assert.That(loaded.sceneName, Is.EqualTo("CheatRoom"));
            Assert.That(loaded.party.members[0].currentHealth, Is.EqualTo(42));
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(legacy));
            Assert.That(GameSaveManager.Load(0).saveId, Is.EqualTo(loaded.saveId));
            Assert.That(GameSaveManager.Save(loaded), Is.True);
            Assert.That(File.ReadAllText(storage.GetPath(0) + ".bak"), Is.EqualTo(legacy));
            Assert.That(GameSaveManager.Load(0).saveId, Is.EqualTo(loaded.saveId));
        }

        [Test]
        public void StaleTemporaryFileIsNeverPromotedByLoad()
        {
            File.WriteAllText(storage.GetPath(0) + ".tmp", "{}");
            Assert.That(GameSaveManager.LoadWithStatus(0).Status, Is.EqualTo(GameSaveLoadStatus.Missing));
            Assert.That(GameSaveManager.HasSave(0), Is.False);
        }

        [Test]
        public void ADirectoryInPlaceOfASaveIsAnOccupiedReadError()
        {
            Directory.CreateDirectory(storage.GetPath(0));
            Assert.That(GameSaveManager.LoadWithStatus(0).Status, Is.EqualTo(GameSaveLoadStatus.ReadError));
            Assert.That(GameSaveManager.GetMetadata(0).exists, Is.True);
            Assert.That(GameSaveManager.HasSave(0), Is.True);
        }

        [TestCase("{\"schemaVersion\":1,\"schemaVersion\":8,\"sceneName\":\"Cells\",\"player\":{}}")]
        [TestCase("{\"schemaVersion\":\"1\",\"schemaVersion\":8}")]
        [TestCase("{\"schemaVersion\":8.0}")]
        [TestCase("{\"schemaVersion\":2147483648}")]
        public void UnsupportedVersionCannotBeHiddenByOtherInvalidFields(string json)
        {
            File.WriteAllText(storage.GetPath(0), json);
            Assert.That(GameSaveManager.LoadWithStatus(0).Status,
                Is.EqualTo(GameSaveLoadStatus.UnsupportedVersion));
            ExpectWriteFailure();
            Assert.That(GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle"), Is.Null);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(json));
        }

        [Test]
        public void FailedSaveDoesNotPublishANewTimestamp()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            long timestamp = save.savedAtUtcTicks;
            Directory.CreateDirectory(storage.GetPath(0) + ".tmp");
            ExpectWriteFailure();
            Assert.That(GameSaveManager.Save(save), Is.False);
            Assert.That(save.savedAtUtcTicks, Is.EqualTo(timestamp));
        }

        [Test]
        public void NewGameCannotDeleteAnUnsupportedCheckpoint()
        {
            GameSaveData save = CreateCheckpoint();
            string primary = File.ReadAllText(storage.GetPath(0));
            save.schemaVersion = 8;
            string checkpoint = JsonUtility.ToJson(save);
            File.WriteAllText(storage.GetPath(0, true), checkpoint);
            GameSaveManager.ActiveSlotIndex = 2;
            ExpectWriteFailure();
            Assert.That(GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle"), Is.Null);
            Assert.That(File.ReadAllText(storage.GetPath(0)), Is.EqualTo(primary));
            Assert.That(File.ReadAllText(storage.GetPath(0, true)), Is.EqualTo(checkpoint));
            Assert.That(GameSaveManager.ActiveSlotIndex, Is.EqualTo(2));
        }

        private GameSaveData CreateCheckpoint()
        {
            GameSaveData save = GameSaveManager.CreateNewGame(0, "Chapter01_Cells", "Celle");
            save.checkpoint.checkpointId = "cells_start";
            save.checkpoint.sceneName = "Chapter01_Cells";
            save.checkpoint.valid = true;
            Assert.That(GameSaveManager.SaveCheckpointSnapshot(save), Is.True);
            return save;
        }

        private static void ExpectWriteFailure()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Could not write save slot"));
        }
    }
}
