using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace BFL
{
    public enum SaveSource { New, Primary, Backup, Legacy }

    /// <summary>A small, versioned PlayerPrefs slot. Use from Unity's main thread.</summary>
    public sealed class VersionedSaveSlot<T> where T : class, new()
    {
        [Serializable]
        private sealed class Record
        {
            public int version;
            public string json;
            public string checksum;
        }

        private readonly string primary, backup, legacyKey;
        private readonly int version;
        private readonly Func<int, string, string> upgradeOneVersion;

        /// <summary>Binds a slot name to a schema version, optional migration and legacy key.</summary>
        public VersionedSaveSlot(string slot, int version, Func<int, string, string> upgradeOneVersion = null,
            string legacyKey = null)
        {
            if (string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("A slot name is required.", nameof(slot));
            if (version < 1) throw new ArgumentOutOfRangeException(nameof(version));
            string prefix = "BFL.slot." + Convert.ToBase64String(Encoding.UTF8.GetBytes(slot));
            primary = prefix + ".current";
            backup = prefix + ".backup";
            this.version = version;
            this.upgradeOneVersion = upgradeOneVersion;
            this.legacyKey = legacyKey;
        }

        /// <summary>Reads the current record, falling back to a verified backup or legacy record.</summary>
        public T Load(out SaveSource source)
        {
            if (TryRead(primary, out var record))
            {
                source = SaveSource.Primary;
                return Decode(record);
            }
            if (TryRead(backup, out record))
            {
                source = SaveSource.Backup;
                return Decode(record);
            }
            if (PlayerPrefs.HasKey(primary) || PlayerPrefs.HasKey(backup))
                throw new InvalidDataException("Neither copy of the save slot is intact.");
            if (legacyKey != null && PlayerPrefs.HasKey(legacyKey))
            {
                source = SaveSource.Legacy;
                return Decode(new Record { version = 0, json = PlayerPrefs.GetString(legacyKey) });
            }
            source = SaveSource.New;
            return new T();
        }

        /// <summary>Writes a checksummed record while retaining the last intact backup.</summary>
        public void Save(T value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            var next = new Record { version = version, json = JsonUtility.ToJson(value) };
            next.checksum = Checksum(next);
            string serialized = JsonUtility.ToJson(next);

            if (TryRead(primary, out _))
                PlayerPrefs.SetString(backup, PlayerPrefs.GetString(primary));
            else if (!TryRead(backup, out _))
                PlayerPrefs.SetString(backup, serialized);
            PlayerPrefs.SetString(primary, serialized);
            PlayerPrefs.Save();
        }

        /// <summary>Validates a stored record and rejects saves written by a newer schema.</summary>
        private bool TryRead(string key, out Record record)
        {
            record = null;
            if (!PlayerPrefs.HasKey(key)) return false;
            try { record = JsonUtility.FromJson<Record>(PlayerPrefs.GetString(key)); }
            catch (ArgumentException) { return false; }
            if (record == null || record.version < 1 || string.IsNullOrEmpty(record.json) ||
                record.checksum != Checksum(record)) return false;
            if (record.version > version)
                throw new NotSupportedException($"Save version {record.version} requires a newer reader than {version}.");
            return true;
        }

        /// <summary>Applies consecutive schema migrations before deserializing the payload.</summary>
        private T Decode(Record record)
        {
            string json = record.json;
            for (int from = record.version; from < version; from++)
            {
                if (upgradeOneVersion == null)
                    throw new NotSupportedException($"No migration supplied for version {from}.");
                json = upgradeOneVersion(from, json);
                if (string.IsNullOrEmpty(json)) throw new InvalidDataException($"Empty migration result for version {from}.");
            }
            return JsonUtility.FromJson<T>(json) ?? throw new InvalidDataException("Empty save payload.");
        }

        /// <summary>Computes the integrity checksum over the schema version and JSON.</summary>
        private static string Checksum(Record record)
        {
            using (var sha = SHA256.Create())
            {
                string content = record.version.ToString(CultureInfo.InvariantCulture) + "\n" + record.json;
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(content)));
            }
        }
    }
}
