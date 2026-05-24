// ProjectManager.cs
// Manages the project state machine: IDLE → ACTIVE → COMPLETE.
// Lines accumulate from clicks + agent tick each Update.
// Player CANNOT abandon a mid-project. No switching while ACTIVE.

using System;
using UnityEngine;

namespace OxDev
{
    public class ProjectManager : MonoBehaviour
    {
        public static ProjectManager Instance { get; private set; }

        // ---- Events ----
        public event Action<ProjectTypeConfig, ProjectScale> OnProjectStarted;
        public event Action<float, float>   OnProgressChanged;    // (linesAcc, linesRequired)
        public event Action<double>         OnProjectCompleted;   // money reward

        // ---- State ----
        private SaveData _save;
        private ProjectState _state = ProjectState.IDLE;

        public ProjectState State => _state;

        // Cached config for the active project
        private ProjectTypeConfig _activeConfig;
        private ProjectScale      _activeScale;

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

            // Restore project state from save
            if (!string.IsNullOrEmpty(_save.activeProjectType) &&
                !string.IsNullOrEmpty(_save.activeProjectScale))
            {
                _activeConfig = ProjectTypeConfig.GetByName(_save.activeProjectType);
                if (Enum.TryParse(_save.activeProjectScale, out ProjectScale scale))
                    _activeScale = scale;

                if (_activeConfig != null)
                {
                    if (_save.linesAccumulated >= _save.linesRequired && _save.linesRequired > 0)
                        _state = ProjectState.COMPLETE;
                    else
                        _state = ProjectState.ACTIVE;
                }
            }
        }

        /// <summary>
        /// Called every frame by GameManager with lines earned this frame from agent.
        /// Also adds click lines when player taps.
        /// </summary>
        public void AddLines(float lines)
        {
            if (_state != ProjectState.ACTIVE) return;
            if (lines <= 0f) return;

            _save.linesAccumulated += lines;
            OnProgressChanged?.Invoke(_save.linesAccumulated, _save.linesRequired);

            if (_save.linesAccumulated >= _save.linesRequired)
            {
                _save.linesAccumulated = _save.linesRequired; // clamp
                CompleteProject();
            }
        }

        /// <summary>
        /// Begin a new project. Only callable when state == IDLE.
        /// </summary>
        public bool StartProject(string typeName, ProjectScale scale)
        {
            if (_state == ProjectState.ACTIVE)
            {
                Debug.LogWarning("[ProjectManager] Cannot start while project active.");
                return false;
            }

            // Also blocked during LSP
            if (LSPManager.Instance != null && LSPManager.Instance.IsLSPActive)
            {
                Debug.LogWarning("[ProjectManager] Cannot start project during LSP.");
                return false;
            }

            ProjectTypeConfig config = ProjectTypeConfig.GetByName(typeName);
            if (config == null)
            {
                Debug.LogError($"[ProjectManager] Unknown project type: {typeName}");
                return false;
            }

            _activeConfig = config;
            _activeScale  = scale;

            _save.activeProjectType  = config.typeName;
            _save.activeProjectScale = scale.ToString();
            _save.linesRequired      = config.GetLinesRequired(scale);
            _save.linesAccumulated   = 0f;

            _state = ProjectState.ACTIVE;
            OnProjectStarted?.Invoke(config, scale);
            return true;
        }

        private void CompleteProject()
        {
            _state = ProjectState.COMPLETE;

            double reward = _activeConfig.GetMoneyReward(_activeScale);
            EconomyManager.Instance?.AddMoney(reward);
            FameManager.Instance?.AwardDeliveryXP();
            MilestoneManager.Instance?.IncrementStat("Projects Completed", 1);
            MilestoneManager.Instance?.OnMoneyEarned(reward);

            OnProjectCompleted?.Invoke(reward);

            // Reset save state (COMPLETE → IDLE auto-reset)
            ResetToIdle();
        }

        private void ResetToIdle()
        {
            _state = ProjectState.IDLE;
            _save.activeProjectType  = null;
            _save.activeProjectScale = null;
            _save.linesAccumulated   = 0f;
            _save.linesRequired      = 0f;
            _activeConfig            = null;
        }

        /// <summary>
        /// Acknowledge the COMPLETE state and return to IDLE (called by UI).
        /// </summary>
        public void AcknowledgeComplete()
        {
            if (_state == ProjectState.COMPLETE)
                ResetToIdle();
        }

        public float LinesAccumulated => _save.linesAccumulated;
        public float LinesRequired    => _save.linesRequired;
        public ProjectTypeConfig ActiveConfig => _activeConfig;
        public ProjectScale ActiveScale => _activeScale;
    }
}
