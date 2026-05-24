// OfflineEarningsUIController.cs
// Modal shown on launch if the player was away and earned offline lines.
// Waits for player acknowledgement then calls GameManager.ApplyOfflineEarnings().

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class OfflineEarningsUIController : MonoBehaviour
    {
        [Header("Modal")]
        [SerializeField] private GameObject      _modalPanel;
        [SerializeField] private TextMeshProUGUI _earningsLabel;
        [SerializeField] private Button          _claimButton;

        private float _pendingLines = 0f;

        private void Start()
        {
            if (_modalPanel != null) _modalPanel.SetActive(false);
            if (_claimButton != null) _claimButton.onClick.AddListener(OnClaim);

            // Wait for GameManager to signal offline earnings
            GameManager.Instance.OnGameReady += CheckOffline;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGameReady -= CheckOffline;
        }

        private void CheckOffline()
        {
            if (!GameManager.Instance.OfflineEarningsPending) return;

            _pendingLines = GameManager.Instance.PendingOfflineLines;
            ShowModal(_pendingLines);
        }

        private void ShowModal(float lines)
        {
            if (_modalPanel == null) return;

            // Estimate value: multiply by a nominal offline earnings rate
            // (real conversion happens in GameManager.ApplyOfflineEarnings)
            string linesStr = NumberFormatter.FormatNumber(lines);

            if (_earningsLabel != null)
                _earningsLabel.text =
                    $"Welcome back!\n" +
                    $"Your agents generated {linesStr} lines while you were away.\n" +
                    $"(Capped at 8 hours)";

            _modalPanel.SetActive(true);
        }

        private void OnClaim()
        {
            if (_modalPanel != null) _modalPanel.SetActive(false);
            GameManager.Instance.ApplyOfflineEarnings(_pendingLines);
            _pendingLines = 0f;
        }
    }
}
