// SaveManager.cs
// Handles persistence using PlayerPrefs + JSON (JsonUtility).
// Auto-saves every 30 seconds and on application pause/quit.
// Primary key: "SaveData"
// Offline earnings are calculated on load.

using System;
using UnityEngine;

namespace OxDev
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private const string SAVE_KEY     = "SaveData";
        private const float  AUTO_SAVE_INTERVAL = 30f;

        private float _autoSaveTimer = 0f;

        // ---- Events ----
        public event Action<float> OnOfflineEarningsCalculated; // param: offline_lines

        // ---- Internal ----
        private SaveData _current;
        public  SaveData Current => _current;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // Called by GameManager after all managers are ready.
        public SaveData LoadOrCreate()
        {
            if (PlayerPrefs.HasKey(SAVE_KEY))
            {
                string json = PlayerPrefs.GetString(SAVE_KEY);
                try
                {
                    _current = JsonUtility.FromJson<SaveData>(json);
                    if (_current == null)
                        _current = CreateFresh();
                }
                catch
                {
                    Debug.LogWarning("[SaveManager] Failed to parse save data. Starting fresh.");
                    _current = CreateFresh();
                }
            }
            else
            {
                _current = CreateFresh();
            }

            // Handle LSP-was-active guard
            if (_current.lspWasActive)
            {
                // Treat as abandoned: clear LSP flag, no penalty
                _current.lspWasActive      = false;
                _current.lspTimeRemaining  = 0f;
                Debug.Log("[SaveManager] LSP was active on previous save; treating as abandoned.");
            }

            // Compute offline earnings
            float offlineLines = ComputeOfflineEarnings(_current);
            if (offlineLines > 0f)
            {
                OnOfflineEarningsCalculated?.Invoke(offlineLines);
            }

            // Update save timestamp
            _current.saveTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            return _current;
        }

        private float ComputeOfflineEarnings(SaveData save)
        {
            if (save.saveTimestampUtc == 0)
                return 0f;

            long nowUtc       = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            float timeOffline = (float)(nowUtc - save.saveTimestampUtc);

            if (timeOffline <= 0f)
                return 0f;

            // Need active agent to earn offline
            if (string.IsNullOrEmpty(save.activeAgentId))
                return 0f;

            // Find agent in roster
            AgentData agent = save.roster.Find(a => a.id == save.activeAgentId);
            if (agent == null)
                return 0f;

            float agentLPS = agent.GetEffectiveLPS(save.reasoningLevel);
            return Formulas.OfflineLines(agentLPS, timeOffline);
        }

        private SaveData CreateFresh()
        {
            return new SaveData
            {
                money              = 0.0,
                lifetimeEarnings   = 0.0,
                fameLevel          = 0,
                fameXP             = 0f,
                lspAvailable       = false,
                activeProjectType  = null,
                activeProjectScale = null,
                linesAccumulated   = 0f,
                linesRequired      = 0f,
                codeLevel          = 0,
                reasoningLevel     = 0,
                roster             = new System.Collections.Generic.List<AgentData>(),
                activeAgentId      = "",
                pityCounter        = 0,
                totalPulls         = 0,
                tickets            = 0,
                noAdsPurchased     = false,
                lastAdTimestampUtc = 0L,
                milestoneTiers     = new SerializableDictionary(),
                milestoneStats     = new SerializableDictionary(),
                lastNarrativeIndex = -1,
                saveTimestampUtc   = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                saveVersion        = "1.0",
                lspWasActive       = false,
                lspTimeRemaining   = 0f,
                totalClicks        = 0L,
                totalCardsPulled   = 0L,
                totalUpgradesPurchased = 0L,
            };
        }

        public void Save()
        {
            if (_current == null) return;

            _current.saveTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _current.saveVersion      = "1.0";

            string json = JsonUtility.ToJson(_current);
            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();
        }

        private void Update()
        {
            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= AUTO_SAVE_INTERVAL)
            {
                _autoSaveTimer = 0f;
                Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        /// <summary>Delete all save data (for testing/reset).</summary>
        public void DeleteSave()
        {
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();
            _current = CreateFresh();
        }
    }
}
