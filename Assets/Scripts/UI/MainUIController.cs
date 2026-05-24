// MainUIController.cs
// Drives the main HUD: money display, fame bar, click button, LSP trigger button,
// narrative pop-ups, and top-level navigation.

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    /// <summary>
    /// Attach to the root Canvas GameObject.
    /// Wire all UI references in the Inspector.
    /// </summary>
    public class MainUIController : MonoBehaviour
    {
        // ---- HUD ----
        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI _moneyText;
        [SerializeField] private TextMeshProUGUI _ticketsText;
        [SerializeField] private TextMeshProUGUI _fameLevelText;
        [SerializeField] private Slider          _fameXPSlider;
        [SerializeField] private TextMeshProUGUI _fameXPText;
        [SerializeField] private TextMeshProUGUI _lpsText;

        // ---- Click button ----
        [Header("Click")]
        [SerializeField] private Button          _clickButton;
        [SerializeField] private TextMeshProUGUI _clickButtonLabel;

        // ---- LSP button ----
        [Header("LSP")]
        [SerializeField] private Button          _lspButton;
        [SerializeField] private TextMeshProUGUI _lspButtonLabel;

        // ---- Narrative toast ----
        [Header("Narrative Toast")]
        [SerializeField] private GameObject      _narrativePanel;
        [SerializeField] private TextMeshProUGUI _narrativeText;
        [SerializeField] private float           _toastDuration = 4f;

        // ---- Navigation tabs ----
        [Header("Navigation")]
        [SerializeField] private Button _tabProject;
        [SerializeField] private Button _tabGacha;
        [SerializeField] private Button _tabUpgrades;
        [SerializeField] private Button _tabMilestones;

        [Header("Panels")]
        [SerializeField] private GameObject _projectPanel;
        [SerializeField] private GameObject _gachaPanel;
        [SerializeField] private GameObject _upgradePanel;
        [SerializeField] private GameObject _milestonePanel;
        [SerializeField] private GameObject _lspPanel;

        // ---- Internal ----
        private float _toastTimer = 0f;
        private bool  _toastActive = false;

        private void Start()
        {
            // Subscribe to events
            EconomyManager.Instance.OnMoneyChanged     += OnMoneyChanged;
            EconomyManager.Instance.OnLifetimeEarned   += _ => RefreshLPS();
            GachaManager.Instance.OnTicketsChanged      += OnTicketsChanged;
            FameManager.Instance.OnFameLevelUp          += OnFameLevelUp;
            FameManager.Instance.OnFameXPChanged        += OnFameXPChanged;
            FameManager.Instance.OnLSPAvailable         += RefreshLSPButton;
            LSPManager.Instance.OnLSPStarted            += OnLSPStarted;
            LSPManager.Instance.OnLSPSuccess            += _ => OnLSPEnded();
            LSPManager.Instance.OnLSPFailed             += OnLSPEnded;
            NarrativeManager.Instance.OnNarrativeLine   += ShowNarrativeToast;

            // Click button
            if (_clickButton != null)
                _clickButton.onClick.AddListener(OnClickButtonPressed);

            // LSP button
            if (_lspButton != null)
                _lspButton.onClick.AddListener(OnLSPButtonPressed);

            // Navigation tabs
            if (_tabProject   != null) _tabProject.onClick.AddListener(  () => ShowPanel(_projectPanel));
            if (_tabGacha     != null) _tabGacha.onClick.AddListener(    () => ShowPanel(_gachaPanel));
            if (_tabUpgrades  != null) _tabUpgrades.onClick.AddListener( () => ShowPanel(_upgradePanel));
            if (_tabMilestones!= null) _tabMilestones.onClick.AddListener(() => ShowPanel(_milestonePanel));

            RefreshAll();
            ShowPanel(_projectPanel);
        }

        private void OnDestroy()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged   -= OnMoneyChanged;
                EconomyManager.Instance.OnLifetimeEarned -= _ => RefreshLPS();
            }
            if (GachaManager.Instance   != null) GachaManager.Instance.OnTicketsChanged   -= OnTicketsChanged;
            if (FameManager.Instance    != null)
            {
                FameManager.Instance.OnFameLevelUp    -= OnFameLevelUp;
                FameManager.Instance.OnFameXPChanged  -= OnFameXPChanged;
                FameManager.Instance.OnLSPAvailable   -= RefreshLSPButton;
            }
            if (LSPManager.Instance != null)
            {
                LSPManager.Instance.OnLSPStarted  -= OnLSPStarted;
                LSPManager.Instance.OnLSPFailed   -= OnLSPEnded;
            }
            if (NarrativeManager.Instance != null)
                NarrativeManager.Instance.OnNarrativeLine -= ShowNarrativeToast;
        }

        private void Update()
        {
            // Narrative toast fade-out timer
            if (_toastActive)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f)
                {
                    _toastActive = false;
                    if (_narrativePanel != null) _narrativePanel.SetActive(false);
                }
            }
        }

        // ---- Refresh ----

        private void RefreshAll()
        {
            RefreshMoney();
            RefreshTickets();
            RefreshFame();
            RefreshLPS();
            RefreshLSPButton();
        }

        private void RefreshMoney()
        {
            if (_moneyText != null)
                _moneyText.text = NumberFormatter.FormatMoney(EconomyManager.Instance.Money);
        }

        private void RefreshTickets()
        {
            if (_ticketsText != null)
                _ticketsText.text = $"Tickets: {GachaManager.Instance.Tickets}";
        }

        private void RefreshFame()
        {
            int  level  = FameManager.Instance.FameLevel;
            float xp    = FameManager.Instance.FameXP;
            float needed = FameManager.Instance.GetXPNeeded();

            if (_fameLevelText != null)
                _fameLevelText.text = $"Fame Lv.{level}";

            if (_fameXPSlider != null)
            {
                _fameXPSlider.minValue = 0f;
                _fameXPSlider.maxValue = needed > 0f ? needed : 1f;
                _fameXPSlider.value    = xp;
            }

            if (_fameXPText != null)
                _fameXPText.text = $"{(int)xp}/{(int)needed} XP";
        }

        private void RefreshLPS()
        {
            if (_lpsText != null)
            {
                float lps = AgentManager.Instance.GetLinesPerSecond();
                _lpsText.text = $"{lps:F2} LPS";
            }
        }

        private void RefreshLSPButton()
        {
            if (_lspButton == null) return;
            bool available = FameManager.Instance.LSPAvailable && !LSPManager.Instance.IsLSPActive;
            _lspButton.interactable = available;
            if (_lspButtonLabel != null)
                _lspButtonLabel.text = available ? "START LSP" : (LSPManager.Instance.IsLSPActive ? "LSP ACTIVE" : "LSP LOCKED");
        }

        // ---- Event handlers ----

        private void OnMoneyChanged(double newMoney, double delta)
        {
            RefreshMoney();
        }

        private void OnTicketsChanged(int count)
        {
            RefreshTickets();
        }

        private void OnFameLevelUp(int level)
        {
            RefreshFame();
        }

        private void OnFameXPChanged(float xp)
        {
            RefreshFame();
        }

        private void OnLSPStarted()
        {
            RefreshLSPButton();
            // Disable navigation during LSP
            SetNavigation(false);
            if (_lspPanel != null) _lspPanel.SetActive(true);
        }

        private void OnLSPEnded()
        {
            RefreshLSPButton();
            SetNavigation(true);
            if (_lspPanel != null) _lspPanel.SetActive(false);
            ShowPanel(_projectPanel);
        }

        private void SetNavigation(bool enabled)
        {
            if (_tabProject    != null) _tabProject.interactable    = enabled;
            if (_tabGacha      != null) _tabGacha.interactable      = enabled;
            if (_tabUpgrades   != null) _tabUpgrades.interactable   = enabled;
            if (_tabMilestones != null) _tabMilestones.interactable = enabled;
        }

        private void ShowNarrativeToast(NarrativeEntry entry)
        {
            if (_narrativePanel == null || _narrativeText == null) return;
            _narrativeText.text = entry.text;
            _narrativePanel.SetActive(true);
            _toastTimer  = _toastDuration;
            _toastActive = true;
        }

        private void ShowPanel(GameObject panel)
        {
            if (_projectPanel   != null) _projectPanel.SetActive(  _projectPanel   == panel);
            if (_gachaPanel     != null) _gachaPanel.SetActive(    _gachaPanel     == panel);
            if (_upgradePanel   != null) _upgradePanel.SetActive(  _upgradePanel   == panel);
            if (_milestonePanel != null) _milestonePanel.SetActive(_milestonePanel == panel);
        }

        // ---- Button handlers ----

        private void OnClickButtonPressed()
        {
            GameManager.Instance.RegisterClick();
        }

        private void OnLSPButtonPressed()
        {
            LSPManager.Instance.StartLSP();
        }
    }
}
