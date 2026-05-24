// CheatManager.cs
// Development-only cheat panel. Stripped from release builds via #if UNITY_EDITOR || DEVELOPMENT_BUILD.
// Provides instant money, tickets, fame, and level manipulation for QA.

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public class CheatManager : MonoBehaviour
    {
        [Header("Cheat Panel")]
        [SerializeField] private GameObject      _cheatPanel;
        [SerializeField] private Button          _toggleButton;

        [Header("Money Cheats")]
        [SerializeField] private Button          _add1KButton;
        [SerializeField] private Button          _add1MButton;
        [SerializeField] private Button          _add100MButton;

        [Header("Ticket Cheats")]
        [SerializeField] private Button          _add10TicketsButton;
        [SerializeField] private Button          _add100TicketsButton;

        [Header("Fame Cheats")]
        [SerializeField] private Button          _fameLevelUpButton;
        [SerializeField] private Button          _fillFameXPButton;

        [Header("Upgrade Cheats")]
        [SerializeField] private Button          _maxCodeButton;
        [SerializeField] private Button          _maxReasoningButton;

        [Header("Save Cheats")]
        [SerializeField] private Button          _deleteSaveButton;
        [SerializeField] private Button          _forceSaveButton;

        [Header("Pity Cheat")]
        [SerializeField] private Button          _setPityButton;  // sets pity to 99

        [Header("Status")]
        [SerializeField] private TextMeshProUGUI _statusLabel;

        private bool _panelVisible = false;

        private void Start()
        {
            if (_cheatPanel  != null) _cheatPanel.SetActive(false);
            if (_toggleButton != null) _toggleButton.onClick.AddListener(TogglePanel);

            if (_add1KButton       != null) _add1KButton.onClick.AddListener(       () => AddMoney(1_000));
            if (_add1MButton       != null) _add1MButton.onClick.AddListener(       () => AddMoney(1_000_000));
            if (_add100MButton     != null) _add100MButton.onClick.AddListener(     () => AddMoney(100_000_000));
            if (_add10TicketsButton!= null) _add10TicketsButton.onClick.AddListener(() => AddTickets(10));
            if (_add100TicketsButton!= null)_add100TicketsButton.onClick.AddListener(()=> AddTickets(100));
            if (_fameLevelUpButton != null) _fameLevelUpButton.onClick.AddListener( ForceFameLevelUp);
            if (_fillFameXPButton  != null) _fillFameXPButton.onClick.AddListener(  FillFameXP);
            if (_maxCodeButton     != null) _maxCodeButton.onClick.AddListener(     MaxCodeLevel);
            if (_maxReasoningButton!= null) _maxReasoningButton.onClick.AddListener(MaxReasoningLevel);
            if (_deleteSaveButton  != null) _deleteSaveButton.onClick.AddListener(  DeleteSave);
            if (_forceSaveButton   != null) _forceSaveButton.onClick.AddListener(   ForceSave);
            if (_setPityButton     != null) _setPityButton.onClick.AddListener(     SetPity99);
        }

        private void TogglePanel()
        {
            _panelVisible = !_panelVisible;
            if (_cheatPanel != null) _cheatPanel.SetActive(_panelVisible);
        }

        private void AddMoney(double amount)
        {
            EconomyManager.Instance.AddMoney(amount);
            ShowStatus($"Added {NumberFormatter.FormatMoney(amount)}");
        }

        private void AddTickets(int count)
        {
            GachaManager.Instance.AddTickets(count);
            ShowStatus($"Added {count} tickets");
        }

        private void ForceFameLevelUp()
        {
            // Directly manipulate save data for testing
            SaveData save = SaveManager.Instance.Current;
            save.fameLevel++;
            ShowStatus($"Fame level → {save.fameLevel}");
        }

        private void FillFameXP()
        {
            SaveData save = SaveManager.Instance.Current;
            save.lspAvailable = true;
            save.fameXP = FameManager.Instance.GetXPNeeded();
            ShowStatus("LSP forced available");
        }

        private void MaxCodeLevel()
        {
            // Buy 10 code upgrades
            for (int i = 0; i < 10; i++)
            {
                SaveData save = SaveManager.Instance.Current;
                double cost = Formulas.CodeUpgradeCost(save.codeLevel + 1);
                EconomyManager.Instance.AddMoney(cost);
                UpgradeManager.Instance.BuyCodeUpgrade();
            }
            ShowStatus($"Code level → {UpgradeManager.Instance.CodeLevel}");
        }

        private void MaxReasoningLevel()
        {
            for (int i = 0; i < 10; i++)
            {
                SaveData save = SaveManager.Instance.Current;
                double cost = Formulas.ReasoningUpgradeCost(save.reasoningLevel + 1);
                EconomyManager.Instance.AddMoney(cost);
                UpgradeManager.Instance.BuyReasoningUpgrade();
            }
            ShowStatus($"Reasoning level → {UpgradeManager.Instance.ReasoningLevel}");
        }

        private void DeleteSave()
        {
            SaveManager.Instance.DeleteSave();
            ShowStatus("Save deleted – restart app");
        }

        private void ForceSave()
        {
            SaveManager.Instance.Save();
            ShowStatus("Saved");
        }

        private void SetPity99()
        {
            SaveManager.Instance.Current.pityCounter = 99;
            ShowStatus("Pity set to 99 (next pull = Singularity)");
        }

        private void ShowStatus(string msg)
        {
            if (_statusLabel != null) _statusLabel.text = msg;
            Debug.Log($"[CheatManager] {msg}");
        }
    }
#else
    // Empty stub in release builds to avoid compilation errors on references.
    public class CheatManager : MonoBehaviour { }
#endif
}
