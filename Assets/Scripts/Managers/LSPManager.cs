// LSPManager.cs
// Manages the Large Scale Project (LSP) boss encounter.
// Timer: 150 seconds flat. Lines from clicks + agent contribute.
// Success: award money + tickets + fame_level++
// Failure: no penalty, lspAvailable remains true.
// During LSP: no new projects, no upgrade shop, no gacha.
// If killed during LSP: abandoned on relaunch (handled in SaveManager).

using System;
using UnityEngine;

namespace OxDev
{
    public class LSPManager : MonoBehaviour
    {
        public static LSPManager Instance { get; private set; }

        // ---- Events ----
        public event Action           OnLSPStarted;
        public event Action<float, float> OnLSPProgress;   // (linesAcc, linesNeeded)
        public event Action<float>    OnLSPTimerTick;      // time remaining
        public event Action<double>   OnLSPSuccess;        // money reward
        public event Action           OnLSPFailed;

        // ---- State ----
        private SaveData _save;

        private bool  _isActive      = false;
        private float _timeRemaining = 0f;
        private float _linesAcc      = 0f;
        private float _linesNeeded   = 0f;

        public bool  IsLSPActive    => _isActive;
        public float TimeRemaining  => _timeRemaining;
        public float LinesAcc       => _linesAcc;
        public float LinesNeeded    => _linesNeeded;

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
            // LSP-was-active is already handled by SaveManager; state here is clean.
        }

        /// <summary>
        /// Called by GameManager each frame.
        /// Ticks timer and accumulates lines from agent.
        /// </summary>
        public void Tick(float deltaTime, float agentLPS, float linesFromClicks)
        {
            if (!_isActive) return;

            // Accumulate lines
            float linesThisFrame = agentLPS * deltaTime + linesFromClicks;
            _linesAcc += linesThisFrame;
            OnLSPProgress?.Invoke(_linesAcc, _linesNeeded);

            if (_linesAcc >= _linesNeeded)
            {
                SucceedLSP();
                return;
            }

            // Tick timer
            _timeRemaining -= deltaTime;
            OnLSPTimerTick?.Invoke(_timeRemaining);

            if (_timeRemaining <= 0f)
            {
                FailLSP();
            }
        }

        /// <summary>
        /// Start the LSP encounter. Only callable if lspAvailable == true and not currently active.
        /// </summary>
        public bool StartLSP()
        {
            if (_isActive)
            {
                Debug.LogWarning("[LSPManager] LSP already active.");
                return false;
            }
            if (!_save.lspAvailable)
            {
                Debug.LogWarning("[LSPManager] LSP not available.");
                return false;
            }

            _linesNeeded   = Formulas.LSPLinesNeeded(_save.fameLevel);
            _linesAcc      = 0f;
            _timeRemaining = Formulas.LSPTimeLimit;
            _isActive      = true;

            // Mark in save so a kill/crash is treated as abandoned
            _save.lspWasActive    = true;
            _save.lspTimeRemaining = _timeRemaining;

            OnLSPStarted?.Invoke();
            return true;
        }

        private void SucceedLSP()
        {
            _isActive = false;
            _save.lspWasActive = false;

            double money = Formulas.LSPMoney(_save.fameLevel);
            EconomyManager.Instance?.AddMoney(money);

            GachaManager.Instance?.AddTickets(Formulas.LSPTickets);
            FameManager.Instance?.OnLSPSuccess();

            MilestoneManager.Instance?.IncrementStat("LSPs Completed", 1);
            MilestoneManager.Instance?.OnMoneyEarned(money);

            OnLSPSuccess?.Invoke(money);
        }

        private void FailLSP()
        {
            _isActive = false;
            _save.lspWasActive = false;

            FameManager.Instance?.OnLSPFailure();
            OnLSPFailed?.Invoke();
        }

        /// <summary>
        /// Add lines from a click during LSP (called by GameManager.RegisterClick).
        /// </summary>
        public void AddClickLines(float lines)
        {
            // Lines are injected via Tick(linesFromClicks) on the next frame;
            // store them in a pending buffer.
            _pendingClickLines += lines;
        }

        // Pending click lines to inject on next Tick call
        private float _pendingClickLines = 0f;

        /// <summary>
        /// Called by GameManager to consume pending click lines.
        /// </summary>
        public float ConsumePendingClickLines()
        {
            float v = _pendingClickLines;
            _pendingClickLines = 0f;
            return v;
        }
    }
}
