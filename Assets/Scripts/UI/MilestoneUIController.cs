// MilestoneUIController.cs
// Shows milestone progress for all 8 tracks and fires toast on tier completion.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class MilestoneUIController : MonoBehaviour
    {
        [Header("Milestone List")]
        [SerializeField] private Transform  _listParent;
        [SerializeField] private GameObject _entryPrefab;   // prefab with TextMeshProUGUI

        [Header("Toast")]
        [SerializeField] private GameObject      _toastPanel;
        [SerializeField] private TextMeshProUGUI _toastLabel;
        [SerializeField] private float           _toastDuration = 3f;

        private float _toastTimer = 0f;
        private bool  _toastActive = false;

        // Map from track name to the entry's label (for live updates)
        private Dictionary<string, TextMeshProUGUI> _entryLabels
            = new Dictionary<string, TextMeshProUGUI>();

        private void OnEnable()
        {
            MilestoneManager.Instance.OnMilestoneClaimed += OnMilestoneClaimed;
            BuildList();
        }

        private void OnDisable()
        {
            if (MilestoneManager.Instance != null)
                MilestoneManager.Instance.OnMilestoneClaimed -= OnMilestoneClaimed;
        }

        private void Update()
        {
            if (_toastActive)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f)
                {
                    _toastActive = false;
                    if (_toastPanel != null) _toastPanel.SetActive(false);
                }
            }

            // Refresh stats live
            RefreshStats();
        }

        private void BuildList()
        {
            if (_listParent == null || _entryPrefab == null) return;

            foreach (Transform child in _listParent)
                Destroy(child.gameObject);
            _entryLabels.Clear();

            foreach (var cfg in MilestoneManager.Instance.GetAllConfigs())
            {
                GameObject entry = Instantiate(_entryPrefab, _listParent);
                TextMeshProUGUI lbl = entry.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null)
                    _entryLabels[cfg.trackName] = lbl;
            }
        }

        private void RefreshStats()
        {
            foreach (var cfg in MilestoneConfig.All)
            {
                if (!_entryLabels.TryGetValue(cfg.trackName, out TextMeshProUGUI lbl))
                    continue;

                long stat   = MilestoneManager.Instance.GetStat(cfg.trackName);
                int  tier   = MilestoneManager.Instance.GetTiersClaimed(cfg.trackName);
                long next   = MilestoneManager.Instance.GetNextTarget(cfg.trackName);

                string reward = cfg.rewardType == MilestoneRewardType.Tickets
                    ? $"{cfg.rewardTickets} ticket(s)"
                    : NumberFormatter.FormatMoney(cfg.rewardMoney);

                if (next < 0)
                    lbl.text = $"{cfg.trackName}: MAXED (Tier {tier})";
                else
                    lbl.text = $"{cfg.trackName}: {NumberFormatter.FormatNumber(stat)}/{NumberFormatter.FormatNumber(next)}  [Tier {tier}]  → {reward}";
            }
        }

        private void OnMilestoneClaimed(MilestoneConfig cfg, int tier, int tickets, double money)
        {
            ShowToast(cfg, tier, tickets, money);
        }

        private void ShowToast(MilestoneConfig cfg, int tier, int tickets, double money)
        {
            if (_toastPanel == null || _toastLabel == null) return;

            string reward = tickets > 0
                ? $"+{tickets} ticket(s)"
                : $"+{NumberFormatter.FormatMoney(money)}";

            _toastLabel.text = $"Milestone: {cfg.trackName} Tier {tier}!\n{reward}";
            _toastPanel.SetActive(true);
            _toastTimer  = _toastDuration;
            _toastActive = true;
        }
    }
}
