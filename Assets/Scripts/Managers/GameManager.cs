// GameManager.cs
// Root singleton that bootstraps all sub-managers, owns the Update loop,
// and drives the agent tick every frame via Time.deltaTime.
// NO InvokeRepeating or coroutines for agent ticking.

using System;
using UnityEngine;

namespace OxDev
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ---- Events ----
        public event Action OnGameReady;

        // ---- Sub-manager references (assign in Inspector or auto-found) ----
        [Header("Sub-Managers (auto-created if null)")]
        [SerializeField] private SaveManager      _saveManager;
        [SerializeField] private EconomyManager   _economyManager;
        [SerializeField] private AgentManager     _agentManager;
        [SerializeField] private FameManager      _fameManager;
        [SerializeField] private ProjectManager   _projectManager;
        [SerializeField] private LSPManager       _lspManager;
        [SerializeField] private GachaManager     _gachaManager;
        [SerializeField] private UpgradeManager   _upgradeManager;
        [SerializeField] private MilestoneManager _milestoneManager;
        [SerializeField] private NarrativeManager _narrativeManager;

        // ---- Pending click lines buffered between frames ----
        private float _pendingProjectClickLines = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureManagers();
        }

        private void Start()
        {
            InitialiseGame();
        }

        // ---- Bootstrap ----

        private void EnsureManagers()
        {
            _saveManager      = GetOrCreate<SaveManager>(_saveManager);
            _economyManager   = GetOrCreate<EconomyManager>(_economyManager);
            _agentManager     = GetOrCreate<AgentManager>(_agentManager);
            _fameManager      = GetOrCreate<FameManager>(_fameManager);
            _projectManager   = GetOrCreate<ProjectManager>(_projectManager);
            _lspManager       = GetOrCreate<LSPManager>(_lspManager);
            _gachaManager     = GetOrCreate<GachaManager>(_gachaManager);
            _upgradeManager   = GetOrCreate<UpgradeManager>(_upgradeManager);
            _milestoneManager = GetOrCreate<MilestoneManager>(_milestoneManager);
            _narrativeManager = GetOrCreate<NarrativeManager>(_narrativeManager);
        }

        private T GetOrCreate<T>(T existing) where T : MonoBehaviour
        {
            if (existing != null) return existing;
            T found = FindObjectOfType<T>();
            if (found != null) return found;
            GameObject go = new GameObject(typeof(T).Name);
            DontDestroyOnLoad(go);
            return go.AddComponent<T>();
        }

        private void InitialiseGame()
        {
            // 1. Load save (computes offline earnings internally)
            _saveManager.OnOfflineEarningsCalculated += HandleOfflineEarnings;
            SaveData save = _saveManager.LoadOrCreate();

            // 2. Init all managers with the loaded save data
            _economyManager.Init(save);
            _agentManager.Init(save);
            _fameManager.Init(save);
            _projectManager.Init(save);
            _lspManager.Init(save);
            _gachaManager.Init(save);
            _upgradeManager.Init(save);
            _milestoneManager.Init(save);
            _narrativeManager.Init(save);  // subscribes to EconomyManager events

            // 3. Fire initial narrative check
            _narrativeManager.ReplayCurrentNarrative();

            OnGameReady?.Invoke();
            Debug.Log("[GameManager] Game ready.");
        }

        // ---- Offline earnings handling ----

        private float _pendingOfflineLines = 0f;
        private bool  _offlinePending      = false;

        private void HandleOfflineEarnings(float offlineLines)
        {
            if (offlineLines <= 0f) return;
            _pendingOfflineLines = offlineLines;
            _offlinePending      = true;
            // UI will display the modal; after acknowledgement, call ApplyOfflineEarnings()
            // For now, store and let OfflineEarningsUIController handle it.
        }

        /// <summary>
        /// Called by OfflineEarningsUIController after the player acknowledges the modal.
        /// Converts offline lines into project progress (if active) or credits money at base rate.
        /// </summary>
        public void ApplyOfflineEarnings(float offlineLines)
        {
            if (offlineLines <= 0f) return;

            if (_projectManager.State == ProjectState.ACTIVE)
            {
                _projectManager.AddLines(offlineLines);
            }
            else
            {
                // No active project: credit a nominal money value.
                // Use $0.10 per line as default offline credit.
                double money = offlineLines * 0.1;
                _economyManager.AddMoney(money);
            }
            _offlinePending = false;
        }

        public float PendingOfflineLines => _pendingOfflineLines;
        public bool  OfflineEarningsPending => _offlinePending;

        // ---- Update (agent tick – NO InvokeRepeating, NO coroutines) ----

        private void Update()
        {
            float dt     = Time.deltaTime;
            float agentLPS = _agentManager.GetLinesPerSecond();

            if (_lspManager.IsLSPActive)
            {
                // During LSP: feed lines to LSP only
                float clickLines = _lspManager.ConsumePendingClickLines();
                _lspManager.Tick(dt, agentLPS, clickLines);
            }
            else
            {
                // Normal tick: lines go to active project
                float linesThisFrame = agentLPS * dt;

                // Consume buffered click lines (added via RegisterClick)
                linesThisFrame += _pendingProjectClickLines;
                _pendingProjectClickLines = 0f;

                if (linesThisFrame > 0f)
                    _projectManager.AddLines(linesThisFrame);
            }
        }

        // ---- Click registration ----

        /// <summary>
        /// Called by UI when the player taps the main click button.
        /// Adds lines_per_click to either LSP or active project.
        /// Tracks milestone click count.
        /// </summary>
        public void RegisterClick()
        {
            float linesPerClick = _upgradeManager.LinesPerClick();
            SaveManager.Instance.Current.totalClicks++;

            _milestoneManager.IncrementStat("Clicks Made", 1);

            if (_lspManager.IsLSPActive)
            {
                _lspManager.AddClickLines(linesPerClick);
            }
            else
            {
                _pendingProjectClickLines += linesPerClick;
            }
        }
    }
}
