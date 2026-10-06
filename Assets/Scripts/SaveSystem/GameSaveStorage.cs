using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public enum GameSaveLoadStatus
    {
        Loaded,
        Missing,
        RecoveredBackup,
        Corrupt,
        UnsupportedVersion,
        ReadError
    }

    public sealed class GameSaveLoadResult
    {
        public GameSaveLoadStatus Status { get; }
        public GameSaveData Data { get; }
        public string Error { get; }
        public bool CanLoad => Data != null;

        internal GameSaveLoadResult(GameSaveLoadStatus status,
            GameSaveData data = null, string error = null)
        {
            Status = status;
            Data = data;
            Error = error;
        }
    }

    // The directory is explicit so tests never need to use a player's saves.
    public sealed class GameSaveStorage
    {
        private static readonly object WriteLock = new object();
        public string DirectoryPath { get; }

        public GameSaveStorage(string directoryPath)
        {
            DirectoryPath = directoryPath;
        }

        public string GetPath(int slotIndex, bool checkpoint = false)
        {
            return Path.Combine(DirectoryPath,
                (checkpoint ? "checkpoint_slot_" : "slot_") +
                (slotIndex + 1) + ".json");
        }

        public bool HasSlot(int slotIndex)
        {
            string path = GetPath(slotIndex);
            return File.Exists(path) || File.Exists(path + ".bak") ||
                Directory.Exists(path) || Directory.Exists(path + ".bak");
        }

        public GameSaveLoadResult Read(int slotIndex, bool checkpoint = false)
        {
            string path = GetPath(slotIndex, checkpoint);
            GameSaveLoadResult primary = ReadFile(path, slotIndex);
            if (primary.CanLoad ||
                primary.Status == GameSaveLoadStatus.UnsupportedVersion ||
                primary.Status == GameSaveLoadStatus.ReadError)
            {
                return primary;
            }

            GameSaveLoadResult backup = ReadFile(path + ".bak", slotIndex);
            if (backup.CanLoad)
            {
                return new GameSaveLoadResult(
                    GameSaveLoadStatus.RecoveredBackup, backup.Data);
            }
            return backup.Status == GameSaveLoadStatus.Missing
                ? primary : backup;
        }

        public bool Write(GameSaveData data, out string error,
            bool checkpoint = false, bool overwrite = false)
        {
            error = null;
            if (data == null || !GameSaveManager.IsValidSlot(data.slotIndex))
            {
                error = "Invalid save slot.";
                return false;
            }

            lock (WriteLock)
            {
                string path = GetPath(data.slotIndex, checkpoint);
                string temporary = path + ".tmp";
                try
                {
                    if (data.schemaVersion > GameSaveData.CurrentSchemaVersion ||
                        data.schemaVersion < 0)
                    {
                        throw new InvalidDataException("Unsupported save version.");
                    }

                    GameSaveLoadResult primary = ReadFile(path, data.slotIndex);
                    GameSaveLoadResult backup = ReadFile(path + ".bak", data.slotIndex);
                    if (primary.Status == GameSaveLoadStatus.UnsupportedVersion ||
                        backup.Status == GameSaveLoadStatus.UnsupportedVersion ||
                        primary.Status == GameSaveLoadStatus.ReadError ||
                        backup.Status == GameSaveLoadStatus.ReadError)
                    {
                        throw new InvalidDataException(
                            "The existing save cannot safely be replaced.");
                    }

                    GameSaveData previous = primary.Data ?? backup.Data;
                    if (!overwrite &&
                        ((previous != null && previous.saveId != data.saveId) ||
                         (primary.Status == GameSaveLoadStatus.Corrupt && previous == null)))
                    {
                        throw new InvalidDataException(
                            "Replacing this save requires an explicit new-game confirmation.");
                    }

                    GameSaveData snapshot = GameSaveManager.Clone(data);
                    snapshot.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                    string json = JsonUtility.ToJson(snapshot, true);
                    Directory.CreateDirectory(DirectoryPath);
                    byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                    using (var stream = new FileStream(temporary,
                        FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(true);
                    }

                    GameSaveLoadResult verified = ReadFile(temporary, data.slotIndex);
                    if (!verified.CanLoad || verified.Data.saveId != snapshot.saveId ||
                        File.ReadAllText(temporary) != json)
                    {
                        throw new InvalidDataException("Temporary save verification failed.");
                    }

                    if (File.Exists(path))
                    {
                        // A damaged primary must not replace the last valid backup.
                        if (!primary.CanLoad)
                        {
                            File.Copy(path, path + ".rejected." + Guid.NewGuid().ToString("N"));
                        }
                        File.Replace(temporary, path,
                            primary.CanLoad ? path + ".bak" : null);
                    }
                    else
                    {
                        File.Move(temporary, path);
                    }
                    data.savedAtUtcTicks = snapshot.savedAtUtcTicks;
                    return true;
                }
                catch (Exception exception)
                {
                    error = exception.Message;
                    return false;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(temporary))
                        {
                            File.Delete(temporary);
                        }
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static GameSaveLoadResult ReadFile(string path, int slotIndex)
        {
            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (FileNotFoundException)
            {
                return new GameSaveLoadResult(GameSaveLoadStatus.Missing);
            }
            catch (DirectoryNotFoundException)
            {
                return new GameSaveLoadResult(GameSaveLoadStatus.Missing);
            }
            catch (Exception exception)
            {
                return new GameSaveLoadResult(GameSaveLoadStatus.ReadError,
                    error: exception.Message);
            }

            try
            {
                // JsonUtility supplies defaults even for {}; validate structure first.
                XElement root;
                using (XmlDictionaryReader reader = JsonReaderWriterFactory.CreateJsonReader(
                    Encoding.UTF8.GetBytes(json), XmlDictionaryReaderQuotas.Max))
                {
                    root = XElement.Load(reader);
                }
                if ((string)root.Attribute("type") != "object")
                {
                    throw new InvalidDataException("A save must be a JSON object.");
                }
                // Do not let a duplicate version field hide a newer save format.
                bool unsupportedVersion = root.Elements("schemaVersion").Any(element =>
                    (string)element.Attribute("type") == "number" &&
                    double.TryParse(element.Value, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out double candidate) &&
                    (candidate > GameSaveData.CurrentSchemaVersion || candidate < 0));
                if (unsupportedVersion)
                {
                    return new GameSaveLoadResult(GameSaveLoadStatus.UnsupportedVersion);
                }
                XElement versionElement = root.Element("schemaVersion");
                if (versionElement == null ||
                    (string)versionElement.Attribute("type") != "number" ||
                    !int.TryParse(versionElement.Value, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int version))
                {
                    throw new InvalidDataException("Invalid schema version.");
                }
                if (root.Elements().GroupBy(element => element.Name).Any(group => group.Count() > 1) ||
                    (string)root.Element("sceneName")?.Attribute("type") != "string" ||
                    string.IsNullOrWhiteSpace(root.Element("sceneName")?.Value) ||
                    (string)root.Element("player")?.Attribute("type") != "object" ||
                    (version >= 2 && (!HasType(root, "saveId", "string") ||
                        string.IsNullOrWhiteSpace(root.Element("saveId")?.Value))))
                {
                    throw new InvalidDataException("Incomplete save structure.");
                }
                if (version == GameSaveData.CurrentSchemaVersion &&
                    (!HasType(root, "party", "object") ||
                     !HasType(root, "checkpoint", "object") ||
                     !HasType(root, "quests", "array") ||
                     !HasType(root, "inventory", "array") ||
                     !HasType(root, "unlockedFlags", "array") ||
                     !HasType(root, "customData", "array") ||
                     !HasType(root, "shopPurchases", "array") ||
                     !HasType(root.Element("party"), "members", "array") ||
                     !HasType(root.Element("party"), "activeCharacterIds", "array")))
                {
                    throw new InvalidDataException("Incomplete current-version save.");
                }

                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                data.schemaVersion = version <= 0 ? 1 : version;
                if (version <= 1 && string.IsNullOrWhiteSpace(data.saveId))
                {
                    // Legacy files have no identity; repeated reads must migrate identically.
                    using (SHA256 hash = SHA256.Create())
                    {
                        data.saveId = new Guid(hash.ComputeHash(Encoding.UTF8.GetBytes(json))
                            .Take(16).ToArray()).ToString("N");
                    }
                }
                if ((data.savedAtUtcTicks < 0 || data.savedAtUtcTicks > DateTime.MaxValue.Ticks) ||
                    (data.createdAtUtcTicks < 0 || data.createdAtUtcTicks > DateTime.MaxValue.Ticks) ||
                    double.IsNaN(data.playtimeSeconds) || double.IsInfinity(data.playtimeSeconds))
                {
                    throw new InvalidDataException("Invalid save metadata.");
                }
                data.slotIndex = slotIndex;
                data.EnsureDefaults();
                return new GameSaveLoadResult(GameSaveLoadStatus.Loaded, data);
            }
            catch (Exception exception)
            {
                return new GameSaveLoadResult(GameSaveLoadStatus.Corrupt,
                    error: exception.Message);
            }
        }

        private static bool HasType(XElement parent, string name, string type)
        {
            return (string)parent?.Element(name)?.Attribute("type") == type;
        }
    }
}
