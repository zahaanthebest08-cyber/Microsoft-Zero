MissionSaveStore
 · CS
using System;
using System.IO;
using System.Text;
using Minecraft.Mission.Platform;
using UnityEngine;
 
namespace Minecraft.Mission.Save
{
    /// <summary>
    /// What survives a relaunch. Deliberately NOT here: timers, camera shake,
    /// input buffer, engagedEnemies, fall state, Score (derived from enemies).
    /// </summary>
    [Serializable]
    public class MissionSaveData
    {
        public int version = 1;
        public Vector3 resumePosition;   // lastSafePosition, never a Falling position
        public int health;
        public string[] loot = new string[0];
        public string[] chestsOpened = new string[0];   // only the opened IDs
        public string[] enemies = new string[0];
        public string objective = "";
    }
 
    /// <summary>
    /// Crash-safe save/load. Only SavePlatform primitives, no System.IO writes.
    /// File layout: magic(4) | length(4) | checksum(4) | json.
    /// </summary>
    public static class MissionSaveStore
    {
        private const int CurrentVersion = 1;
        private const int HeaderSize = 12;
        private static readonly byte[] Magic = { (byte)'M', (byte)'S', (byte)'A', (byte)'V' };
 
        /// <summary>
        /// write temp -> move over live -> commit.
        /// If WriteBytes throws, Move is never reached, so the live file is untouched.
        /// Commit() exceptions are not caught on purpose.
        /// </summary>
        public static void Save(MissionSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.version = CurrentVersion;
 
            byte[] bytes = Encode(data);
 
            SavePlatform.WriteBytes(SavePlatform.TempSaveFileName, bytes);                          // 1
            SavePlatform.Move(SavePlatform.TempSaveFileName, SavePlatform.LiveSaveFileName, true);  // 2
            SavePlatform.Commit();                                                                  // 3
        }
 
        /// <summary>
        /// Reads only the live file. A leftover temp file is garbage and is deleted.
        /// Returns false (fresh mission) if the live file is missing or invalid.
        /// </summary>
        public static bool TryLoad(out MissionSaveData data)
        {
            data = null;
 
            try { SavePlatform.Delete(SavePlatform.TempSaveFileName); }
            catch (IOException e) { Debug.LogWarning($"Could not delete stale temp save: {e.Message}"); }
 
            if (!SavePlatform.Exists(SavePlatform.LiveSaveFileName)) return false;
 
            byte[] bytes;
            try { bytes = SavePlatform.ReadBytes(SavePlatform.LiveSaveFileName); }
            catch (IOException e)
            {
                Debug.LogWarning($"Live save unreadable, starting fresh: {e.Message}");
                return false;
            }
 
            if (!TryDecode(bytes, out data))
            {
                Debug.LogWarning("Live save failed validation, starting fresh.");
                data = null;
                return false;
            }
            return true;
        }
 
        // ---- encoding -------------------------------------------------
 
        internal static byte[] Encode(MissionSaveData data)
        {
            byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
            var bytes = new byte[HeaderSize + json.Length];
            Buffer.BlockCopy(Magic, 0, bytes, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(json.Length), 0, bytes, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(Fnv1a(json)), 0, bytes, 8, 4);
            Buffer.BlockCopy(json, 0, bytes, HeaderSize, json.Length);
            return bytes;
        }
 
        internal static bool TryDecode(byte[] bytes, out MissionSaveData data)
        {
            data = null;
            if (bytes == null || bytes.Length < HeaderSize) return false;
            for (int i = 0; i < 4; i++) if (bytes[i] != Magic[i]) return false;
 
            int length = BitConverter.ToInt32(bytes, 4);
            uint checksum = BitConverter.ToUInt32(bytes, 8);
            if (length < 0 || length != bytes.Length - HeaderSize) return false;
 
            var json = new byte[length];
            Buffer.BlockCopy(bytes, HeaderSize, json, 0, length);
            if (Fnv1a(json) != checksum) return false;
 
            try { data = JsonUtility.FromJson<MissionSaveData>(Encoding.UTF8.GetString(json)); }
            catch (ArgumentException) { return false; }
 
            if (data == null || data.version != CurrentVersion) { data = null; return false; }
            data.loot = data.loot ?? new string[0];
            data.chestsOpened = data.chestsOpened ?? new string[0];
            data.enemies = data.enemies ?? new string[0];
            data.objective = data.objective ?? "";
            return true;
        }
 
        private static uint Fnv1a(byte[] bytes)
        {
            uint hash = 2166136261;
            for (int i = 0; i < bytes.Length; i++)
            {
                hash ^= bytes[i];
                hash *= 16777619;
            }
            return hash;
        }
    }
}
