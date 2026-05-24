// ProjectUIController.cs
// Shows available project types, scale selection, current project progress.
// Player cannot start a new project while one is ACTIVE.
// Project types filtered by current fame level.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    public class ProjectUIController : MonoBehaviour
    {
        [Header("Project List")]
        [SerializeField] private Transform         _projectListParent;
        [SerializeField] private GameObject        _projectButtonPrefab; // prefab with Button + TMP

        [Header("Scale Selection")]
        [SerializeField] private Button            _btnSmall;
        [SerializeField] private Button            _btnMedium;
        [SerializeField] private Button            _btnLarge;
        [SerializeField] private TextMeshProUGUI   _selectedProjectLabel;
        [SerializeField] private TextMeshProUGUI   _selectedScaleLabel;
        [SerializeField] private TextMeshProUGUI   _linesReqLabel;
        [SerializeField] private TextMeshProUGUI   _rewardLabel;
        [SerializeField] private Button            _startButton;

        [Header("Active Project")]
        [SerializeField] private GameObject        _activeProjectGroup;
        [SerializeField] private TextMeshProUGUI   _activeProjectNameLabel;
        [SerializeField] private Slider            _progressSlider;
        [SerializeField] private TextMeshProUGUI   _progressLabel;

        // ---- Internal ----
        private string       _selectedType  = null;
        private ProjectScale _selectedScale = ProjectScale.Small;

        private void OnEnable()
        {
            RefreshProjectList();
            RefreshActiveProject();

            ProjectManager.Instance.OnProjectStarted   += OnProjectStarted;
            ProjectManager.Instance.OnProgressChanged  += OnProgressChanged;
            ProjectManager.Instance.OnProjectCompleted += OnProjectCompleted;

            if (_btnSmall  != null) _btnSmall.onClick.AddListener( () => SelectScale(ProjectScale.Small));
            if (_btnMedium != null) _btnMedium.onClick.AddListener(() => SelectScale(ProjectScale.Medium));
            if (_btnLarge  != null) _btnLarge.onClick.AddListener( () => SelectScale(ProjectScale.Large));
            if (_startButton != null) _startButton.onClick.AddListener(OnStartClicked);
        }

        private void OnDisable()
        {
            if (ProjectManager.Instance == null) return;
            ProjectManager.Instance.OnProjectStarted   -= OnProjectStarted;
            ProjectManager.Instance.OnProgressChanged  -= OnProgressChanged;
            ProjectManager.Instance.OnProjectCompleted -= OnProjectCompleted;
        }

        private void RefreshProjectList()
        {
            if (_projectListParent == null || _projectButtonPrefab == null) return;

            // Clear old buttons
            foreach (Transform child in _projectListParent)
                Destroy(child.gameObject);

            int fameLevel = FameManager.Instance.FameLevel;
            List<ProjectTypeConfig> unlocked = ProjectTypeConfig.GetUnlocked(fameLevel);

            foreach (var config in unlocked)
            {
                GameObject btn = Instantiate(_projectButtonPrefab, _projectListParent);
                TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (lbl != null) lbl.text = config.typeName;

                string captured = config.typeName;
                btn.GetComponent<Button>().onClick.AddListener(() => SelectProject(captured));
            }
        }

        private void SelectProject(string typeName)
        {
            _selectedType = typeName;
            UpdateSelectionUI();
        }

        private void SelectScale(ProjectScale scale)
        {
            _selectedScale = scale;
            UpdateSelectionUI();
        }

        private void UpdateSelectionUI()
        {
            if (_selectedProjectLabel != null)
                _selectedProjectLabel.text = _selectedType ?? "—";

            if (_selectedScaleLabel != null)
                _selectedScaleLabel.text = _selectedScale.ToString();

            bool canStart = !string.IsNullOrEmpty(_selectedType) &&
                            ProjectManager.Instance.State != ProjectState.ACTIVE &&
                            !LSPManager.Instance.IsLSPActive;

            if (_startButton != null)
                _startButton.interactable = canStart;

            if (!string.IsNullOrEmpty(_selectedType))
            {
                ProjectTypeConfig cfg = ProjectTypeConfig.GetByName(_selectedType);
                if (cfg != null)
                {
                    if (_linesReqLabel != null)
                        _linesReqLabel.text = $"{NumberFormatter.FormatNumber(cfg.GetLinesRequired(_selectedScale))} lines";
                    if (_rewardLabel != null)
                        _rewardLabel.text = NumberFormatter.FormatMoney(cfg.GetMoneyReward(_selectedScale));
                }
            }
        }

        private void RefreshActiveProject()
        {
            bool isActive = ProjectManager.Instance.State == ProjectState.ACTIVE;
            if (_activeProjectGroup != null) _activeProjectGroup.SetActive(isActive);

            if (isActive)
            {
                var cfg = ProjectManager.Instance.ActiveConfig;
                if (_activeProjectNameLabel != null && cfg != null)
                    _activeProjectNameLabel.text = cfg.typeName + " (" + ProjectManager.Instance.ActiveScale + ")";

                float acc = ProjectManager.Instance.LinesAccumulated;
                float req = ProjectManager.Instance.LinesRequired;

                if (_progressSlider != null)
                {
                    _progressSlider.minValue = 0f;
                    _progressSlider.maxValue = req > 0 ? req : 1f;
                    _progressSlider.value    = acc;
                }

                if (_progressLabel != null)
                    _progressLabel.text = $"{NumberFormatter.FormatNumber(acc)} / {NumberFormatter.FormatNumber(req)}";
            }
        }

        // ---- Event handlers ----

        private void OnProjectStarted(ProjectTypeConfig cfg, ProjectScale scale)
        {
            RefreshActiveProject();
            UpdateSelectionUI();
        }

        private void OnProgressChanged(float acc, float req)
        {
            if (_progressSlider != null)
            {
                _progressSlider.maxValue = req > 0 ? req : 1f;
                _progressSlider.value    = acc;
            }
            if (_progressLabel != null)
                _progressLabel.text = $"{NumberFormatter.FormatNumber(acc)} / {NumberFormatter.FormatNumber(req)}";
        }

        private void OnProjectCompleted(double reward)
        {
            if (_activeProjectGroup != null) _activeProjectGroup.SetActive(false);
            RefreshProjectList();   // unlock new types if fame changed
            UpdateSelectionUI();
        }

        private void OnStartClicked()
        {
            if (string.IsNullOrEmpty(_selectedType)) return;
            ProjectManager.Instance.StartProject(_selectedType, _selectedScale);
        }
    }
}
