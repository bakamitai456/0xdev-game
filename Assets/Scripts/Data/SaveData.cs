// SaveData.cs
// Serializable save-game schema (JSON via JsonUtility).
// version: "1.0"

using System;
using System.Collections.Generic;

namespace OxDev
{
    [Serializable]
    public class SaveData
    {
        // ---- Economy ----
        public double money;
        public double lifetimeEarnings;

        // ---- Fame ----
        public int   fameLevel;
        public float fameXP;
        public bool  lspAvailable;

        // ---- Active Project ----
        // null / empty string when IDLE
        public string activeProjectType;
        public string activeProjectScale;
        public float  linesAccumulated;
        public float  linesRequired;

        // ---- Upgrades ----
        public int codeLevel;       // 0 = no upgrade purchased
        public int reasoningLevel;  // 0 = no upgrade purchased

        // ---- Agents ----
        public List<AgentData> roster = new List<AgentData>();
        public string activeAgentId;  // "Company|ModelName" or empty

        // ---- Gacha ----
        public int pityCounter;
        public int totalPulls;
        public int tickets;

        // ---- Ads / IAP ----
        public bool   noAdsPurchased;
        public long   lastAdTimestampUtc;   // seconds since epoch

        // ---- Milestones ----
        // key = milestone track name, value = current tier (0-indexed, 0 means none claimed)
        public SerializableDictionary milestoneTiers   = new SerializableDictionary();
        // key = milestone track name, value = accumulated stat value
        public SerializableDictionary milestoneStats   = new SerializableDictionary();

        // ---- Narrative ----
        public int lastNarrativeIndex;

        // ---- Persistence meta ----
        public long   saveTimestampUtc;
        public string saveVersion = "1.0";

        // ---- LSP in-progress guard ----
        // If true on load, LSP was interrupted → treat as abandoned
        public bool lspWasActive;
        public float lspTimeRemaining;

        // ---- Click tracking (for milestones) ----
        public long totalClicks;

        // ---- Cards pulled tracking ----
        public long totalCardsPulled;

        // ---- Upgrades purchased tracking ----
        public long totalUpgradesPurchased;
    }

    /// <summary>
    /// JsonUtility cannot serialize Dictionary<K,V> directly.
    /// We use parallel lists and reconstruct at runtime.
    /// </summary>
    [Serializable]
    public class SerializableDictionary
    {
        public List<string> keys   = new List<string>();
        public List<long>   values = new List<long>();

        public void Set(string key, long value)
        {
            int idx = keys.IndexOf(key);
            if (idx >= 0)
                values[idx] = value;
            else
            {
                keys.Add(key);
                values.Add(value);
            }
        }

        public long Get(string key, long defaultValue = 0)
        {
            int idx = keys.IndexOf(key);
            return idx >= 0 ? values[idx] : defaultValue;
        }

        public bool ContainsKey(string key) => keys.Contains(key);

        public void Clear()
        {
            keys.Clear();
            values.Clear();
        }
    }
}
