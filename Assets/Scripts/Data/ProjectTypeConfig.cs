// ProjectTypeConfig.cs
// Static configuration for all 10 project types.

using System.Collections.Generic;

namespace OxDev
{
    [System.Serializable]
    public class ProjectTypeConfig
    {
        public string typeName;
        public int    fameRequired;   // fame_level needed to unlock
        public float  baseLines;
        public double baseMoney;

        public ProjectTypeConfig(string typeName, int fameRequired, float baseLines, double baseMoney)
        {
            this.typeName      = typeName;
            this.fameRequired  = fameRequired;
            this.baseLines     = baseLines;
            this.baseMoney     = baseMoney;
        }

        // --- Scale multipliers ---
        public static float GetScaleMult(ProjectScale scale)
        {
            switch (scale)
            {
                case ProjectScale.Small:  return 1.0f;
                case ProjectScale.Medium: return 3.0f;
                case ProjectScale.Large:  return 8.0f;
                default:                  return 1.0f;
            }
        }

        public static float GetMoneyMult(ProjectScale scale)
        {
            switch (scale)
            {
                case ProjectScale.Small:  return 1.0f;
                case ProjectScale.Medium: return 4.5f;
                case ProjectScale.Large:  return 14.0f;
                default:                  return 1.0f;
            }
        }

        public float  GetLinesRequired(ProjectScale scale) => baseLines * GetScaleMult(scale);
        public double GetMoneyReward(ProjectScale scale)   => baseMoney * GetMoneyMult(scale);

        // --- Static registry ---
        private static List<ProjectTypeConfig> _all;

        public static List<ProjectTypeConfig> All
        {
            get
            {
                if (_all == null) BuildRegistry();
                return _all;
            }
        }

        private static void BuildRegistry()
        {
            _all = new List<ProjectTypeConfig>
            {
                new ProjectTypeConfig("Landing Page",          0,  100f,   50.0),
                new ProjectTypeConfig("Mobile App",            1,  300f,   200.0),
                new ProjectTypeConfig("API Integration",       2,  500f,   400.0),
                new ProjectTypeConfig("SaaS Dashboard",        3,  1000f,  900.0),
                new ProjectTypeConfig("E-Commerce Platform",   4,  2000f,  2000.0),
                new ProjectTypeConfig("Real-Time System",      5,  4000f,  5000.0),
                new ProjectTypeConfig("AI Tool",               6,  8000f,  12000.0),
                new ProjectTypeConfig("Crypto Protocol",       7,  15000f, 30000.0),
                new ProjectTypeConfig("Enterprise Suite",      8,  30000f, 80000.0),
                new ProjectTypeConfig("OS/Kernel",             9,  60000f, 200000.0),
            };
        }

        public static ProjectTypeConfig GetByName(string name)
        {
            return All.Find(p => p.typeName == name);
        }

        public static List<ProjectTypeConfig> GetUnlocked(int fameLevel)
        {
            return All.FindAll(p => p.fameRequired <= fameLevel);
        }
    }
}
