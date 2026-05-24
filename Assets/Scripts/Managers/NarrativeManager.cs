// NarrativeManager.cs
// Fires narrative pop-up lines when lifetime earnings cross thresholds.

using System;
using UnityEngine;

namespace OxDev
{
    public class NarrativeManager : MonoBehaviour
    {
        public static NarrativeManager Instance { get; private set; }

        // ---- Events ----
        public event Action<NarrativeEntry> OnNarrativeLine;

        // ---- State ----
        private SaveData _save;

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

            // Subscribe to lifetime earnings changes
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnLifetimeEarned += CheckNarrative;
        }

        private void OnDestroy()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnLifetimeEarned -= CheckNarrative;
        }

        private void CheckNarrative(double lifetimeEarnings)
        {
            int currentIdx = NarrativeConfig.GetCurrentIndex(lifetimeEarnings);
            if (currentIdx > _save.lastNarrativeIndex)
            {
                // Fire all newly triggered entries in order
                for (int i = _save.lastNarrativeIndex + 1; i <= currentIdx; i++)
                {
                    if (i >= 0 && i < NarrativeConfig.All.Count)
                        OnNarrativeLine?.Invoke(NarrativeConfig.All[i]);
                }
                _save.lastNarrativeIndex = currentIdx;
            }
        }

        /// <summary>
        /// Replays the narrative message for the current index (e.g., on fresh load).
        /// </summary>
        public void ReplayCurrentNarrative()
        {
            int idx = _save.lastNarrativeIndex;
            if (idx >= 0 && idx < NarrativeConfig.All.Count)
                OnNarrativeLine?.Invoke(NarrativeConfig.All[idx]);
        }
    }
}
