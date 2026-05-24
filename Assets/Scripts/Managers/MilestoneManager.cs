// MilestoneManager.cs
// Tracks milestone stats and awards rewards when tiers are crossed.
// Uses SerializableDictionary from SaveData for persistence.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OxDev
{
    public class MilestoneManager : MonoBehaviour
    {
        public static MilestoneManager Instance { get; private set; }

        // ---- Events ----
        public event Action<MilestoneConfig, int, int, double> OnMilestoneClaimed;
        // (config, tier, ticketsEarned, moneyEarned)

        // ---- State ----
        private SaveData _save;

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

        public void Init(SaveData save)
        {
            _save = save;
        }

        // ---- Stat tracking ----

        /// <summary>
        /// Increment a stat by delta and check for new tier completions.
        /// </summary>
        public void IncrementStat(string trackName, long delta)
        {
            long current = _save.milestoneStats.Get(trackName, 0L);
            _save.milestoneStats.Set(trackName, current + delta);
            CheckMilestone(trackName);
        }

        /// <summary>
        /// Set stat to an absolute value (e.g., unique models count).
        /// </summary>
        public void SetStat(string trackName, long value)
        {
            long current = _save.milestoneStats.Get(trackName, 0L);
            if (value <= current) return; // never go backwards
            _save.milestoneStats.Set(trackName, value);
            CheckMilestone(trackName);
        }

        /// <summary>
        /// Called by EconomyManager/ProjectManager when money is earned.
        /// Tracks lifetime money for "Money Earned" milestone.
        /// </summary>
        public void OnMoneyEarned(double amount)
        {
            long lifetimeLong = (long)EconomyManager.Instance.LifetimeEarnings;
            SetStat("Money Earned", lifetimeLong);
        }

        // ---- Tier checking ----

        private void CheckMilestone(string trackName)
        {
            MilestoneConfig config = MilestoneConfig.GetByName(trackName);
            if (config == null) return;

            long stat     = _save.milestoneStats.Get(trackName, 0L);
            int  tiersClaimed = (int)_save.milestoneTiers.Get(trackName, 0L);

            // Award all newly completed tiers
            while (true)
            {
                int nextTier = tiersClaimed + 1;

                // Enforce cap
                if (config.tierCap > 0 && nextTier > config.tierCap)
                    break;

                long target = config.GetTarget(nextTier);
                if (stat < target)
                    break;

                // Award tier
                tiersClaimed++;
                _save.milestoneTiers.Set(trackName, tiersClaimed);

                int    ticketsEarned = config.rewardTickets;
                double moneyEarned   = config.rewardMoney;

                if (ticketsEarned > 0)
                    GachaManager.Instance?.AddTickets(ticketsEarned);

                if (moneyEarned > 0)
                    EconomyManager.Instance?.AddMoney(moneyEarned);

                OnMilestoneClaimed?.Invoke(config, tiersClaimed, ticketsEarned, moneyEarned);
            }
        }

        // ---- Queries ----

        public int GetTiersClaimed(string trackName)
        {
            return (int)_save.milestoneTiers.Get(trackName, 0L);
        }

        public long GetStat(string trackName)
        {
            return _save.milestoneStats.Get(trackName, 0L);
        }

        /// <summary>
        /// Returns the target for the NEXT unclaimed tier, or -1 if capped.
        /// </summary>
        public long GetNextTarget(string trackName)
        {
            MilestoneConfig config = MilestoneConfig.GetByName(trackName);
            if (config == null) return -1;

            int claimed = GetTiersClaimed(trackName);
            int next    = claimed + 1;

            if (config.tierCap > 0 && next > config.tierCap)
                return -1; // Fully capped

            return config.GetTarget(next);
        }

        public List<MilestoneConfig> GetAllConfigs() => MilestoneConfig.All;
    }
}
