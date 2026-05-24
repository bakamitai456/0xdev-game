// UpgradeUIController.cs
// Shows the upgrade shop: code_level and reasoning_level upgrades.
// Blocked during LSP (buttons disabled).

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class UpgradeUIController : MonoBehaviour
    {
        [Header("Code Upgrade")]
        [SerializeField] private Button          _codeUpgradeButton;
        [SerializeField] private TextMeshProUGUI _codeLevelLabel;
        [SerializeField] private TextMeshProUGUI _codeCostLabel;
        [SerializeField] private TextMeshProUGUI _codeLPCLabel;   // lines per click

        [Header("Reasoning Upgrade")]
        [SerializeField] private Button          _reasoningUpgradeButton;
        [SerializeField] private TextMeshProUGUI _reasoningLevelLabel;
        [SerializeField] private TextMeshProUGUI _reasoningCostLabel;
        [SerializeField] private TextMeshProUGUI _reasoningMultLabel;

        [Header("Status")]
        [SerializeField] private TextMeshProUGUI _statusLabel;

        private void OnEnable()
        {
            UpgradeManager.Instance.OnCodeLevelChanged      += _ => RefreshAll();
            UpgradeManager.Instance.OnReasoningLevelChanged += _ => RefreshAll();
            UpgradeManager.Instance.OnUpgradeFailed        += OnUpgradeFailed;
            EconomyManager.Instance.OnMoneyChanged          += (_, __) => RefreshButtons();

            if (_codeUpgradeButton     != null) _codeUpgradeButton.onClick.AddListener(OnBuyCode);
            if (_reasoningUpgradeButton!= null) _reasoningUpgradeButton.onClick.AddListener(OnBuyReasoning);

            RefreshAll();
        }

        private void OnDisable()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnCodeLevelChanged      -= _ => RefreshAll();
                UpgradeManager.Instance.OnReasoningLevelChanged -= _ => RefreshAll();
                UpgradeManager.Instance.OnUpgradeFailed         -= OnUpgradeFailed;
            }
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= (_, __) => RefreshButtons();
        }

        private void RefreshAll()
        {
            RefreshCode();
            RefreshReasoning();
            RefreshButtons();
        }

        private void RefreshCode()
        {
            int level = UpgradeManager.Instance.CodeLevel;
            if (_codeLevelLabel != null)
                _codeLevelLabel.text = $"Code Level: {level}";

            double cost = UpgradeManager.Instance.NextCodeCost();
            if (_codeCostLabel != null)
                _codeCostLabel.text = NumberFormatter.FormatMoney(cost);

            float lpc = Formulas.LinesPerClick(level);
            if (_codeLPCLabel != null)
                _codeLPCLabel.text = $"Lines/Click: {lpc:F0}";
        }

        private void RefreshReasoning()
        {
            int level = UpgradeManager.Instance.ReasoningLevel;
            if (_reasoningLevelLabel != null)
                _reasoningLevelLabel.text = $"Reasoning Level: {level}";

            double cost = UpgradeManager.Instance.NextReasoningCost();
            if (_reasoningCostLabel != null)
                _reasoningCostLabel.text = NumberFormatter.FormatMoney(cost);

            float mult = Formulas.ReasoningMult(level);
            if (_reasoningMultLabel != null)
                _reasoningMultLabel.text = $"LPS Multiplier: x{mult:F2}";
        }

        private void RefreshButtons()
        {
            bool lspActive = LSPManager.Instance != null && LSPManager.Instance.IsLSPActive;

            if (_codeUpgradeButton != null)
            {
                double cost   = UpgradeManager.Instance.NextCodeCost();
                bool canBuy   = !lspActive && EconomyManager.Instance.CanAfford(cost);
                _codeUpgradeButton.interactable = canBuy;
            }

            if (_reasoningUpgradeButton != null)
            {
                double cost   = UpgradeManager.Instance.NextReasoningCost();
                bool canBuy   = !lspActive && EconomyManager.Instance.CanAfford(cost);
                _reasoningUpgradeButton.interactable = canBuy;
            }
        }

        private void OnUpgradeFailed(string reason)
        {
            if (_statusLabel != null)
                _statusLabel.text = reason;
        }

        private void OnBuyCode()
        {
            if (_statusLabel != null) _statusLabel.text = "";
            UpgradeManager.Instance.BuyCodeUpgrade();
        }

        private void OnBuyReasoning()
        {
            if (_statusLabel != null) _statusLabel.text = "";
            UpgradeManager.Instance.BuyReasoningUpgrade();
        }
    }
}
