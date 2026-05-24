// LSPUIController.cs
// Overlay displayed during an active LSP encounter.
// Shows: time remaining, lines progress bar, result feedback.
// During LSP: this panel is shown; project/gacha/upgrade tabs are hidden.

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class LSPUIController : MonoBehaviour
    {
        [Header("Timer")]
        [SerializeField] private TextMeshProUGUI _timerLabel;

        [Header("Progress")]
        [SerializeField] private Slider          _progressSlider;
        [SerializeField] private TextMeshProUGUI _progressLabel;

        [Header("Result")]
        [SerializeField] private GameObject      _resultPanel;
        [SerializeField] private TextMeshProUGUI _resultLabel;
        [SerializeField] private Button          _dismissButton;

        [Header("Reward Preview")]
        [SerializeField] private TextMeshProUGUI _rewardPreviewLabel;

        private void OnEnable()
        {
            LSPManager.Instance.OnLSPStarted   += OnLSPStarted;
            LSPManager.Instance.OnLSPProgress  += OnLSPProgress;
            LSPManager.Instance.OnLSPTimerTick += OnLSPTimerTick;
            LSPManager.Instance.OnLSPSuccess   += OnLSPSuccess;
            LSPManager.Instance.OnLSPFailed    += OnLSPFailed;

            if (_dismissButton != null)
                _dismissButton.onClick.AddListener(OnDismiss);

            if (_resultPanel != null) _resultPanel.SetActive(false);

            // Pre-populate reward preview
            RefreshRewardPreview();
        }

        private void OnDisable()
        {
            if (LSPManager.Instance == null) return;
            LSPManager.Instance.OnLSPStarted   -= OnLSPStarted;
            LSPManager.Instance.OnLSPProgress  -= OnLSPProgress;
            LSPManager.Instance.OnLSPTimerTick -= OnLSPTimerTick;
            LSPManager.Instance.OnLSPSuccess   -= OnLSPSuccess;
            LSPManager.Instance.OnLSPFailed    -= OnLSPFailed;
        }

        private void RefreshRewardPreview()
        {
            if (_rewardPreviewLabel == null) return;
            int fameLevel = FameManager.Instance.FameLevel;
            double money  = Formulas.LSPMoney(fameLevel);
            float lines   = Formulas.LSPLinesNeeded(fameLevel);
            _rewardPreviewLabel.text =
                $"Goal: {NumberFormatter.FormatNumber(lines)} lines in {Formulas.LSPTimeLimit}s\n" +
                $"Reward: {NumberFormatter.FormatMoney(money)} + {Formulas.LSPTickets} tickets";
        }

        // ---- LSP event handlers ----

        private void OnLSPStarted()
        {
            if (_resultPanel != null) _resultPanel.SetActive(false);
            RefreshRewardPreview();

            if (_progressSlider != null)
            {
                _progressSlider.minValue = 0f;
                _progressSlider.maxValue = Formulas.LSPLinesNeeded(FameManager.Instance.FameLevel);
                _progressSlider.value    = 0f;
            }
            if (_timerLabel  != null) _timerLabel.text   = NumberFormatter.FormatTime(Formulas.LSPTimeLimit);
            if (_progressLabel != null) _progressLabel.text = "0 / " + NumberFormatter.FormatNumber(Formulas.LSPLinesNeeded(FameManager.Instance.FameLevel));
        }

        private void OnLSPProgress(float acc, float needed)
        {
            if (_progressSlider != null)
            {
                _progressSlider.maxValue = needed > 0 ? needed : 1f;
                _progressSlider.value    = acc;
            }
            if (_progressLabel != null)
                _progressLabel.text = $"{NumberFormatter.FormatNumber(acc)} / {NumberFormatter.FormatNumber(needed)}";
        }

        private void OnLSPTimerTick(float remaining)
        {
            if (_timerLabel != null)
                _timerLabel.text = NumberFormatter.FormatTime(Mathf.Max(0f, remaining));
        }

        private void OnLSPSuccess(double moneyEarned)
        {
            ShowResult(true, moneyEarned);
        }

        private void OnLSPFailed()
        {
            ShowResult(false, 0);
        }

        private void ShowResult(bool success, double money)
        {
            if (_resultPanel == null) return;
            _resultPanel.SetActive(true);

            if (_resultLabel != null)
            {
                if (success)
                    _resultLabel.text = $"SUCCESS!\n+{NumberFormatter.FormatMoney(money)}\n+{Formulas.LSPTickets} tickets\nFame Level UP!";
                else
                    _resultLabel.text = "FAILED\nNo penalty. Try again!";
            }
        }

        private void OnDismiss()
        {
            if (_resultPanel != null) _resultPanel.SetActive(false);
        }
    }
}
