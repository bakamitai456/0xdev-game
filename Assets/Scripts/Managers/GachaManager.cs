// GachaManager.cs
// Gacha pull resolution with pity counter.
// pityCounter is int, increments by exactly 1 per pull.
// Singularity pull always resets pityCounter to 0.
// 0 tickets → pull button disabled (enforced here and in UI).

using System;
using UnityEngine;

namespace OxDev
{
    public class GachaManager : MonoBehaviour
    {
        public static GachaManager Instance { get; private set; }

        // ---- Events ----
        public event Action<AgentData, bool> OnPullResult; // (agent, isNew/upgrade)
        public event Action<int>             OnTicketsChanged; // new ticket count

        // ---- State ----
        private SaveData _save;

        public int Tickets      => _save.tickets;
        public int PityCounter  => _save.pityCounter;
        public int TotalPulls   => _save.totalPulls;

        // Rewarded ad tracking
        private const long AD_COOLDOWN_SECONDS = 4 * 3600; // 4 hours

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

        public bool CanPull => _save.tickets > 0;

        /// <summary>
        /// Attempt a single gacha pull. Returns false if no tickets.
        /// Blocked during LSP.
        /// </summary>
        public bool TryPull()
        {
            if (_save.tickets <= 0)
            {
                Debug.LogWarning("[GachaManager] No tickets.");
                return false;
            }
            if (LSPManager.Instance != null && LSPManager.Instance.IsLSPActive)
            {
                Debug.LogWarning("[GachaManager] Cannot pull during LSP.");
                return false;
            }

            _save.tickets--;
            OnTicketsChanged?.Invoke(_save.tickets);

            ResolvePull();
            return true;
        }

        public void AddTickets(int count)
        {
            _save.tickets += count;
            OnTicketsChanged?.Invoke(_save.tickets);
        }

        // ---- Core pull resolution (spec-exact) ----
        private void ResolvePull()
        {
            _save.pityCounter += 1;
            _save.totalPulls  += 1;
            _save.totalCardsPulled += 1;

            Grade grade;
            if (_save.pityCounter >= 100)
            {
                grade = Grade.Singularity;
                _save.pityCounter = 0;
            }
            else
            {
                float roll = UnityEngine.Random.value;
                if (roll < 0.01f)
                {
                    grade = Grade.Singularity;
                    _save.pityCounter = 0;
                }
                else if (roll < 0.05f)
                {
                    grade = Grade.Frontier;
                }
                else if (roll < 0.15f)
                {
                    grade = Grade.Aligned;
                }
                else if (roll < 0.40f)
                {
                    grade = Grade.Finetuned;
                }
                else
                {
                    grade = Grade.Prototype;
                }
            }

            // Random company + model
            Company company   = GachaPool.GetRandomCompany();
            string  modelName = GachaPool.GetRandomModel(company);

            // Add/upgrade via AgentManager (handles duplicates, auto-equip)
            AgentData result = AgentManager.Instance.AddOrUpgradeAgent(company, modelName, grade);

            // Milestone tracking
            MilestoneManager.Instance?.IncrementStat("Cards Pulled", 1);
            MilestoneManager.Instance?.SetStat("Unique Models", AgentManager.Instance.UniqueModelCount());
            MilestoneManager.Instance?.SetStat("Singularity Models", AgentManager.Instance.SingularityCount());

            OnPullResult?.Invoke(result, true);
        }

        // ---- Rewarded Ad ----

        public bool CanWatchAd()
        {
            if (_save.noAdsPurchased) return false;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return (now - _save.lastAdTimestampUtc) >= AD_COOLDOWN_SECONDS;
        }

        public float AdCooldownRemaining()
        {
            if (_save.noAdsPurchased) return float.MaxValue;
            long now     = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long elapsed = now - _save.lastAdTimestampUtc;
            float remaining = AD_COOLDOWN_SECONDS - (float)elapsed;
            return Mathf.Max(0f, remaining);
        }

        /// <summary>
        /// Called after a rewarded ad is successfully watched.
        /// Awards 1 ticket and starts cooldown.
        /// </summary>
        public void OnRewardedAdCompleted()
        {
            _save.lastAdTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            AddTickets(1);
        }
    }
}
