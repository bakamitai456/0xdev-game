// GachaUIController.cs
// Gacha screen: single pull, pity display, roster list, rewarded-ad button.
// Pull button disabled when tickets == 0 or during LSP.
// Ad button hidden if no_ads purchased.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class GachaUIController : MonoBehaviour
    {
        [Header("Pull Controls")]
        [SerializeField] private Button          _pullButton;
        [SerializeField] private TextMeshProUGUI _pullButtonLabel;
        [SerializeField] private TextMeshProUGUI _ticketsLabel;
        [SerializeField] private TextMeshProUGUI _pityLabel;

        [Header("Last Pull Result")]
        [SerializeField] private GameObject      _resultPanel;
        [SerializeField] private TextMeshProUGUI _resultLabel;

        [Header("Rewarded Ad")]
        [SerializeField] private Button          _adButton;
        [SerializeField] private TextMeshProUGUI _adCooldownLabel;

        [Header("Roster")]
        [SerializeField] private Transform       _rosterParent;
        [SerializeField] private GameObject      _rosterEntryPrefab;

        // ---- Internal ----
        private float _adRefreshTimer = 0f;
        private const float AD_REFRESH_INTERVAL = 5f;

        private void OnEnable()
        {
            GachaManager.Instance.OnTicketsChanged += OnTicketsChanged;
            GachaManager.Instance.OnPullResult     += OnPullResult;

            if (_pullButton != null) _pullButton.onClick.AddListener(OnPullClicked);
            if (_adButton   != null) _adButton.onClick.AddListener(OnAdClicked);

            if (_resultPanel != null) _resultPanel.SetActive(false);

            RefreshAll();
        }

        private void OnDisable()
        {
            if (GachaManager.Instance != null)
            {
                GachaManager.Instance.OnTicketsChanged -= OnTicketsChanged;
                GachaManager.Instance.OnPullResult     -= OnPullResult;
            }
        }

        private void Update()
        {
            // Periodically refresh ad cooldown label
            _adRefreshTimer += Time.deltaTime;
            if (_adRefreshTimer >= AD_REFRESH_INTERVAL)
            {
                _adRefreshTimer = 0f;
                RefreshAdButton();
            }
        }

        private void RefreshAll()
        {
            RefreshPullButton();
            RefreshPity();
            RefreshTickets();
            RefreshAdButton();
            RefreshRoster();
        }

        private void RefreshPullButton()
        {
            bool canPull = GachaManager.Instance.CanPull && !LSPManager.Instance.IsLSPActive;
            if (_pullButton != null)    _pullButton.interactable = canPull;
            if (_pullButtonLabel != null) _pullButtonLabel.text  = canPull ? "PULL (1 Ticket)" : "NO TICKETS";
        }

        private void RefreshPity()
        {
            if (_pityLabel != null)
                _pityLabel.text = $"Pity: {GachaManager.Instance.PityCounter}/100";
        }

        private void RefreshTickets()
        {
            if (_ticketsLabel != null)
                _ticketsLabel.text = $"Tickets: {GachaManager.Instance.Tickets}";
        }

        private void RefreshAdButton()
        {
            if (_adButton == null) return;

            bool noAds = SaveManager.Instance.Current.noAdsPurchased;
            _adButton.gameObject.SetActive(!noAds);

            if (noAds) return;

            bool canWatch = GachaManager.Instance.CanWatchAd();
            _adButton.interactable = canWatch;

            if (_adCooldownLabel != null)
            {
                if (canWatch)
                    _adCooldownLabel.text = "Watch Ad (+1 Ticket)";
                else
                    _adCooldownLabel.text = "Ad: " + NumberFormatter.FormatTime(GachaManager.Instance.AdCooldownRemaining());
            }
        }

        private void RefreshRoster()
        {
            if (_rosterParent == null || _rosterEntryPrefab == null) return;

            foreach (Transform child in _rosterParent)
                Destroy(child.gameObject);

            List<AgentData> roster = AgentManager.Instance.Roster;
            string activeId = AgentManager.Instance.ActiveAgentId;

            foreach (var agent in roster)
            {
                GameObject entry = Instantiate(_rosterEntryPrefab, _rosterParent);
                TextMeshProUGUI lbl = entry.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                {
                    string active = (agent.id == activeId) ? " [ACTIVE]" : "";
                    float lps = agent.GetEffectiveLPS(SaveManager.Instance.Current.reasoningLevel);
                    lbl.text = $"{agent.company} | {agent.modelName} [{agent.grade}] {lps:F2}LPS{active}";
                }

                // Equip button
                Button btn = entry.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    string capturedId = agent.id;
                    btn.onClick.AddListener(() => AgentManager.Instance.SetActiveAgent(capturedId));
                }
            }
        }

        // ---- Event handlers ----

        private void OnTicketsChanged(int count)
        {
            RefreshTickets();
            RefreshPullButton();
        }

        private void OnPullResult(AgentData agent, bool _)
        {
            RefreshPity();
            RefreshRoster();

            if (_resultPanel != null && _resultLabel != null)
            {
                _resultPanel.SetActive(true);
                float lps = agent.GetEffectiveLPS(SaveManager.Instance.Current.reasoningLevel);
                _resultLabel.text = $"Got: {agent.company} {agent.modelName}\nGrade: {agent.grade}\nLPS: {lps:F2}";
            }
        }

        // ---- Button handlers ----

        private void OnPullClicked()
        {
            GachaManager.Instance.TryPull();
        }

        private void OnAdClicked()
        {
            // STUB: Integrate Unity Ads or AdMob SDK here.
            // On successful ad completion, call:
            //   GachaManager.Instance.OnRewardedAdCompleted();
            // For now, simulate immediate reward in editor/dev builds:
#if UNITY_EDITOR
            Debug.Log("[GachaUIController] Ad stub: rewarding ticket immediately (editor only).");
            GachaManager.Instance.OnRewardedAdCompleted();
            RefreshAdButton();
#else
            Debug.Log("[GachaUIController] Show rewarded ad via SDK (not implemented).");
#endif
        }
    }
}
