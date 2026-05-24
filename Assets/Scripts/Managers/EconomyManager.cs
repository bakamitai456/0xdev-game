// EconomyManager.cs
// Handles all money transactions.
// money can NEVER go below 0.
// All money values are double.

using System;
using UnityEngine;

namespace OxDev
{
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        // ---- Events ----
        public event Action<double, double> OnMoneyChanged;       // (newMoney, delta)
        public event Action<double>         OnLifetimeEarned;     // (total lifetime)

        // ---- State ----
        private SaveData _save;

        public double Money           => _save.money;
        public double LifetimeEarnings => _save.lifetimeEarnings;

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

        /// <summary>
        /// Adds the given amount to money and lifetime earnings.
        /// Negative amounts are clamped to avoid going below 0.
        /// </summary>
        public void AddMoney(double amount)
        {
            if (amount <= 0) return;

            double prev    = _save.money;
            _save.money   += amount;
            _save.lifetimeEarnings += amount;

            OnMoneyChanged?.Invoke(_save.money, amount);
            OnLifetimeEarned?.Invoke(_save.lifetimeEarnings);
        }

        /// <summary>
        /// Deducts amount from money. Returns true if successful.
        /// Will never allow money to go below 0.
        /// </summary>
        public bool SpendMoney(double amount)
        {
            if (amount <= 0) return true;
            if (_save.money < amount) return false;

            double prev   = _save.money;
            _save.money  -= amount;
            if (_save.money < 0) _save.money = 0;

            OnMoneyChanged?.Invoke(_save.money, -amount);
            return true;
        }

        /// <summary>
        /// Directly apply offline-earnings lines to money (converted via project if active,
        /// or credited directly by GameManager).
        /// This simply adds the given money to balance without lifetime credit
        /// (lifetime credit happens in AddMoney).
        /// </summary>
        public void ApplyOfflineEarningsMoney(double amount)
        {
            AddMoney(amount);
        }

        public bool CanAfford(double amount) => _save.money >= amount;
    }
}
