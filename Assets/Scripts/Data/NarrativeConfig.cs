// NarrativeConfig.cs
// Narrative lines triggered by lifetime earnings thresholds.

using System.Collections.Generic;

namespace OxDev
{
    [System.Serializable]
    public class NarrativeEntry
    {
        public double threshold;   // lifetime earnings required
        public string text;

        public NarrativeEntry(double threshold, string text)
        {
            this.threshold = threshold;
            this.text      = text;
        }
    }

    public static class NarrativeConfig
    {
        private static List<NarrativeEntry> _entries;

        public static List<NarrativeEntry> All
        {
            get
            {
                if (_entries == null) Build();
                return _entries;
            }
        }

        private static void Build()
        {
            _entries = new List<NarrativeEntry>
            {
                new NarrativeEntry(0,          "You open your laptop. Time to grind."),
                new NarrativeEntry(1000,       "Your first client is impressed. Word spreads."),
                new NarrativeEntry(10000,      "You hire your first AI assistant."),
                new NarrativeEntry(50000,      "Tech blogs mention your work."),
                new NarrativeEntry(250000,     "VCs start sending cold emails."),
                new NarrativeEntry(1000000,    "You decline acquisition offers."),
                new NarrativeEntry(5000000,    "Your tools become industry standard."),
                new NarrativeEntry(25000000,   "You're invited to give keynotes."),
                new NarrativeEntry(100000000,  "The press calls you a 'unicorn founder.'"),
                new NarrativeEntry(250000000,  "You've made it. Or have you?"),
            };
        }

        /// <summary>
        /// Returns the index of the highest threshold that has been crossed,
        /// given lastIndex so we can detect newly triggered entries.
        /// </summary>
        public static int GetCurrentIndex(double lifetimeEarnings)
        {
            int result = 0;
            for (int i = 0; i < All.Count; i++)
            {
                if (lifetimeEarnings >= All[i].threshold)
                    result = i;
                else
                    break;
            }
            return result;
        }
    }
}
