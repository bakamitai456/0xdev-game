// FameManager.cs
// Manages fame level, fame XP, and LSP-available state.
// Fame level advances ONLY on LSP success.
// lspAvailable is set true when XP bar fills; level does not yet advance.

using System;
using UnityEngine;

namespace OxDev
{
    public class FameManager : MonoBehaviour
    {
        public static FameManager Instance { get; private set; }

        // ---- Events ----
        public event Action<int>   OnFameLevelUp;      // new level
        public event Action<float> OnFameXPChanged;    // current XP
        public event Action        OnLSPAvailable;     // LSP became available

        // ---- State ----
        private SaveData _save;

        public int   FameLevel     => _save.fameLevel;
        public float FameXP        => _save.fameXP;
        public bool  LSPAvailable  => _save.lspAvailable;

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
        /// Returns the XP needed to fill the bar at the current fame level.
        /// fame_xp_needed(f) = 450 * f
        /// Level 0 → 0 (immediately triggers LSP if XP delivered?
        /// But level 0 has xp_needed = 0, so we treat it as: first delivery triggers.)
        /// </summary>
        public float GetXPNeeded()
        {
            // At fameLevel 0, 450*0 = 0, so the bar is always full at level 0.
            // We treat level 0 specially: LSP available after 1 delivery.
            int effectiveLevel = Mathf.Max(1, _save.fameLevel);
            return Formulas.FameXPNeeded(effectiveLevel);
        }

        /// <summary>
        /// Called on project delivery. Awards 200 XP.
        /// If XP fills the bar, sets lspAvailable = true (does NOT level up yet).
        /// No fame is lost ever.
        /// </summary>
        public void AwardDeliveryXP()
        {
            if (_save.lspAvailable) return; // Already pending LSP

            _save.fameXP += Formulas.FameXPPerDelivery;
            OnFameXPChanged?.Invoke(_save.fameXP);

            float needed = GetXPNeeded();
            if (_save.fameXP >= needed)
            {
                _save.fameXP     = needed; // clamp at full
                _save.lspAvailable = true;
                OnLSPAvailable?.Invoke();
            }
        }

        /// <summary>
        /// Awards bonus XP (e.g., from duplicate Singularity pull).
        /// If lspAvailable is already true, the XP is discarded.
        /// </summary>
        public void AddBonusFameXP(float xp)
        {
            if (_save.lspAvailable) return;

            _save.fameXP += xp;
            OnFameXPChanged?.Invoke(_save.fameXP);

            float needed = GetXPNeeded();
            if (_save.fameXP >= needed)
            {
                _save.fameXP      = needed;
                _save.lspAvailable = true;
                OnLSPAvailable?.Invoke();
            }
        }

        /// <summary>
        /// Called by LSPManager on LSP success.
        /// Advances fame_level by 1, resets XP bar, clears lspAvailable.
        /// </summary>
        public void OnLSPSuccess()
        {
            _save.lspAvailable = false;
            _save.fameXP       = 0f;
            _save.fameLevel   += 1;

            OnFameLevelUp?.Invoke(_save.fameLevel);
            OnFameXPChanged?.Invoke(_save.fameXP);
        }

        /// <summary>
        /// Called by LSPManager on LSP failure.
        /// No penalty; lspAvailable remains true (can retry).
        /// </summary>
        public void OnLSPFailure()
        {
            // lspAvailable stays true so the player can retry
            Debug.Log("[FameManager] LSP failed – no penalty, still available.");
        }
    }
}
