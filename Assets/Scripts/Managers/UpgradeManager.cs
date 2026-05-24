// UpgradeManager.cs
// Manages code_level and reasoning_level upgrades.
// code_level starts at 0 (no upgrades purchased).
// Purchasing level n sets code_level = n (1-indexed).
// During LSP: upgrade shop is blocked.

using System;
using UnityEngine;

namespace OxDev
{
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        // ---- Events ----
        public event Action<int>    OnCodeLevelChanged;
        public event Action<int>    OnReasoningLevelChanged;
        public event Action<string> OnUpgradeFailed; // reason message

        // ---- State ----
        private SaveData _save;

        public int CodeLevel      => _save.codeLevel;
        public int ReasoningLevel => _save.reasoningLevel;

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

        // ---- Queries ----

        /// <summary>
        /// Returns cost to buy the next code upgrade level.
        /// Next level = codeLevel + 1 (1-indexed).
        /// </summary>
        public double NextCodeCost()
        {
            int nextLevel = _save.codeLevel + 1;
            return Formulas.CodeUpgradeCost(nextLevel);
        }

        /// <summary>
        /// Returns cost to buy the next reasoning upgrade level.
        /// </summary>
        public double NextReasoningCost()
        {
            int nextLevel = _save.reasoningLevel + 1;
            return Formulas.ReasoningUpgradeCost(nextLevel);
        }

        public float LinesPerClick()
        {
            return Formulas.LinesPerClick(_save.codeLevel);
        }

        // ---- Purchases ----

        public bool BuyCodeUpgrade()
        {
            if (LSPManager.Instance != null && LSPManager.Instance.IsLSPActive)
            {
                OnUpgradeFailed?.Invoke("Cannot upgrade during LSP.");
                return false;
            }

            double cost = NextCodeCost();
            if (!EconomyManager.Instance.CanAfford(cost))
            {
                OnUpgradeFailed?.Invoke("Not enough money.");
                return false;
            }

            EconomyManager.Instance.SpendMoney(cost);
            _save.codeLevel += 1;
            _save.totalUpgradesPurchased += 1;

            MilestoneManager.Instance?.IncrementStat("Upgrades Purchased", 1);

            OnCodeLevelChanged?.Invoke(_save.codeLevel);
            return true;
        }

        public bool BuyReasoningUpgrade()
        {
            if (LSPManager.Instance != null && LSPManager.Instance.IsLSPActive)
            {
                OnUpgradeFailed?.Invoke("Cannot upgrade during LSP.");
                return false;
            }

            double cost = NextReasoningCost();
            if (!EconomyManager.Instance.CanAfford(cost))
            {
                OnUpgradeFailed?.Invoke("Not enough money.");
                return false;
            }

            EconomyManager.Instance.SpendMoney(cost);
            _save.reasoningLevel += 1;
            _save.totalUpgradesPurchased += 1;

            MilestoneManager.Instance?.IncrementStat("Upgrades Purchased", 1);

            OnReasoningLevelChanged?.Invoke(_save.reasoningLevel);
            return true;
        }
    }
}
