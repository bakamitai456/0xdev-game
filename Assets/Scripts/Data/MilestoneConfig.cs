// MilestoneConfig.cs
// Static configuration for all 8 milestone tracks.

using System.Collections.Generic;
using UnityEngine;

namespace OxDev
{
    [System.Serializable]
    public class MilestoneConfig
    {
        public string            trackName;
        public MilestoneTrackType trackType;
        public MilestoneRewardType rewardType;

        // Exponential track params
        public double expBase;
        public float  expScale;

        // Linear track params
        public long linearBase;
        public long linearStep;

        // Reward per tier
        public int    rewardTickets;
        public double rewardMoney;

        // Optional cap on number of tiers (0 = unlimited within reason)
        public int tierCap;  // 0 means no cap

        // ---- Computed ----

        /// <summary>
        /// Returns target stat value for tier n (1-indexed).
        /// Exponential: base * scale^(n-1)
        /// Linear:      base + step * (n-1)
        /// </summary>
        public long GetTarget(int n)
        {
            if (trackType == MilestoneTrackType.Exponential)
            {
                return (long)(expBase * Mathf.Pow(expScale, n - 1));
            }
            else
            {
                return linearBase + linearStep * (long)(n - 1);
            }
        }

        // ---- Static registry ----
        private static List<MilestoneConfig> _all;

        public static List<MilestoneConfig> All
        {
            get
            {
                if (_all == null) BuildRegistry();
                return _all;
            }
        }

        private static void BuildRegistry()
        {
            _all = new List<MilestoneConfig>
            {
                new MilestoneConfig
                {
                    trackName   = "Money Earned",
                    trackType   = MilestoneTrackType.Exponential,
                    rewardType  = MilestoneRewardType.Tickets,
                    expBase     = 1000,
                    expScale    = 10f,
                    rewardTickets = 1,
                    rewardMoney   = 0,
                    tierCap     = 0
                },
                new MilestoneConfig
                {
                    trackName   = "Projects Completed",
                    trackType   = MilestoneTrackType.Exponential,
                    rewardType  = MilestoneRewardType.Money,
                    expBase     = 5,
                    expScale    = 3f,
                    rewardTickets = 0,
                    rewardMoney   = 500,
                    tierCap     = 0
                },
                new MilestoneConfig
                {
                    trackName   = "LSPs Completed",
                    trackType   = MilestoneTrackType.Linear,
                    rewardType  = MilestoneRewardType.Tickets,
                    linearBase  = 1,
                    linearStep  = 1,
                    rewardTickets = 2,
                    rewardMoney   = 0,
                    tierCap     = 25
                },
                new MilestoneConfig
                {
                    trackName   = "Clicks Made",
                    trackType   = MilestoneTrackType.Exponential,
                    rewardType  = MilestoneRewardType.Money,
                    expBase     = 100,
                    expScale    = 5f,
                    rewardTickets = 0,
                    rewardMoney   = 200,
                    tierCap     = 0
                },
                new MilestoneConfig
                {
                    trackName   = "Cards Pulled",
                    trackType   = MilestoneTrackType.Linear,
                    rewardType  = MilestoneRewardType.Tickets,
                    linearBase  = 1,
                    linearStep  = 5,
                    rewardTickets = 1,
                    rewardMoney   = 0,
                    tierCap     = 0
                },
                new MilestoneConfig
                {
                    trackName   = "Unique Models",
                    trackType   = MilestoneTrackType.Linear,
                    rewardType  = MilestoneRewardType.Money,
                    linearBase  = 1,
                    linearStep  = 1,
                    rewardTickets = 0,
                    rewardMoney   = 1000,
                    tierCap     = 25
                },
                new MilestoneConfig
                {
                    trackName   = "Singularity Models",
                    trackType   = MilestoneTrackType.Linear,
                    rewardType  = MilestoneRewardType.Tickets,
                    linearBase  = 1,
                    linearStep  = 1,
                    rewardTickets = 5,
                    rewardMoney   = 0,
                    tierCap     = 5
                },
                new MilestoneConfig
                {
                    trackName   = "Upgrades Purchased",
                    trackType   = MilestoneTrackType.Linear,
                    rewardType  = MilestoneRewardType.Money,
                    linearBase  = 1,
                    linearStep  = 1,
                    rewardTickets = 0,
                    rewardMoney   = 500,
                    tierCap     = 0
                },
            };
        }

        public static MilestoneConfig GetByName(string name)
        {
            return All.Find(m => m.trackName == name);
        }
    }
}
