// Formulas.cs
// Central location for all game formulas.
// All money values use double; lines use float; time uses float (seconds).

using UnityEngine;

namespace OxDev
{
    public static class Formulas
    {
        // ---- Fame ----

        /// <summary>fame_xp_needed(f) = 450 * f</summary>
        public static float FameXPNeeded(int fameLevel)
        {
            return 450f * fameLevel;
        }

        public const float FameXPPerDelivery = 200f;

        // ---- LSP ----

        /// <summary>lsp_lines_needed(f) = (2.0 + f * 1.5) * 150</summary>
        public static float LSPLinesNeeded(int fameLevel)
        {
            return (2.0f + fameLevel * 1.5f) * 150f;
        }

        public const float LSPTimeLimit = 150f; // seconds, flat

        /// <summary>lsp_money(f) = 800 * f^2.2</summary>
        public static double LSPMoney(int fameLevel)
        {
            return 800.0 * Mathf.Pow(fameLevel, 2.2f);
        }

        public const int LSPTickets = 2;

        // ---- Upgrades ----

        /// <summary>
        /// code_cost(n) = 200 * 2.2^(n-1)   n is 1-indexed
        /// </summary>
        public static double CodeUpgradeCost(int n)
        {
            return 200.0 * Mathf.Pow(2.2f, n - 1);
        }

        /// <summary>
        /// reasoning_cost(n) = 400 * 2.8^(n-1)   n is 1-indexed
        /// </summary>
        public static double ReasoningUpgradeCost(int n)
        {
            return 400.0 * Mathf.Pow(2.8f, n - 1);
        }

        /// <summary>
        /// reasoning_mult(n) = 1 + 0.25 * n
        /// n = 0 → 1.0 (no upgrade)
        /// </summary>
        public static float ReasoningMult(int reasoningLevel)
        {
            return 1f + 0.25f * reasoningLevel;
        }

        /// <summary>
        /// lines_per_click(code_level) = 1 + code_level * 3
        /// code_level = 0 → 1 line per click
        /// </summary>
        public static float LinesPerClick(int codeLevel)
        {
            return 1f + codeLevel * 3f;
        }

        // ---- Agent LPS ----

        public static float CompanyBase(Company company)
        {
            switch (company)
            {
                case Company.Meta:      return 1.00f;
                case Company.DeepSeek:  return 1.10f;
                case Company.Google:    return 1.20f;
                case Company.OpenAI:    return 1.40f;
                case Company.Anthropic: return 1.60f;
                default:                return 1.00f;
            }
        }

        public static float GradeMult(Grade grade)
        {
            switch (grade)
            {
                case Grade.Prototype:   return 1.00f;
                case Grade.Finetuned:   return 1.90f;
                case Grade.Aligned:     return 3.60f;
                case Grade.Frontier:    return 6.80f;
                case Grade.Singularity: return 13.00f;
                default:                return 1.00f;
            }
        }

        /// <summary>
        /// agent_lps = company_base * grade_mult * reasoning_mult(reasoningLevel)
        /// </summary>
        public static float AgentLPS(Company company, Grade grade, int reasoningLevel)
        {
            return CompanyBase(company) * GradeMult(grade) * ReasoningMult(reasoningLevel);
        }

        // ---- Milestones ----

        /// <summary>Exponential: target = base * scale^(n-1)</summary>
        public static long MilestoneTargetExp(double expBase, float expScale, int n)
        {
            return (long)(expBase * Mathf.Pow(expScale, n - 1));
        }

        /// <summary>Linear: target = linearBase + step * (n-1)</summary>
        public static long MilestoneTargetLin(long linearBase, long step, int n)
        {
            return linearBase + step * (long)(n - 1);
        }

        // ---- Offline earnings ----

        /// <summary>
        /// offline_lines = agent_lps * min(time_offline_seconds, 28800)
        /// Returns 0 if no agent equipped.
        /// </summary>
        public static float OfflineLines(float agentLPS, float timeOfflineSeconds)
        {
            float effectiveTime = Mathf.Min(timeOfflineSeconds, 28800f);
            return agentLPS * effectiveTime;
        }

        // ---- Promote Grade ----

        public static Grade PromoteGrade(Grade current)
        {
            if (current < Grade.Singularity)
                return current + 1;
            return Grade.Singularity;
        }
    }
}
