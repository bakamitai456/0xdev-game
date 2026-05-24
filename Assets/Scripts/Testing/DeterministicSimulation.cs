// DeterministicSimulation.cs
// Headless deterministic simulation for QA validation of a 20-hour session.
// Rules:
//   - 1 click/sec, no starter agent equipped
//   - LSP triggered at 15% speed margin above minimum lines-per-second needed
//   - No random: grade rolls are seeded and reproducible (uses fixed seed 42)
//   - Outputs a log of key events for diff comparison
//
// Run via: DeterministicSimulation.RunSimulation(hours: 20)

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OxDev
{
    public static class DeterministicSimulation
    {
        // ---- Simulation state (isolated from real game) ----
        private class SimState
        {
            public double money            = 0.0;
            public double lifetimeEarnings = 0.0;
            public int    fameLevel        = 0;
            public float  fameXP           = 0f;
            public bool   lspAvailable     = false;
            public int    tickets          = 0;
            public int    pityCounter      = 0;
            public int    totalPulls       = 0;
            public int    codeLevel        = 0;
            public int    reasoningLevel   = 0;
            public List<AgentData> roster  = new List<AgentData>();
            public AgentData activeAgent   = null;

            // Current project
            public ProjectTypeConfig activeProject = null;
            public ProjectScale activeScale        = ProjectScale.Small;
            public float linesAcc                 = 0f;
            public float linesRequired            = 0f;
            public bool  projectActive            = false;

            // LSP state
            public bool  lspActive         = false;
            public float lspTimeRemaining  = 0f;
            public float lspLinesAcc       = 0f;
            public float lspLinesNeeded    = 0f;
        }

        // ---- Seeded random (not using Unity's for headless reproducibility) ----
        private static System.Random _rng;

        private static float NextFloat() => (float)_rng.NextDouble();
        private static int   NextInt(int max) => _rng.Next(max);

        // ---- Main entry point ----

        /// <summary>
        /// Run a deterministic 20-hour session simulation.
        /// Returns a log string for QA diff comparison.
        /// </summary>
        public static string RunSimulation(float hours = 20f)
        {
            _rng = new System.Random(42); // fixed seed for reproducibility

            float totalSeconds = hours * 3600f;
            const float TICK   = 1f;   // 1 second per tick (1 click/sec)

            SimState state = new SimState();
            StringBuilder log = new StringBuilder();

            log.AppendLine($"=== 0xDEV.exe Deterministic Simulation ({hours}h) Seed=42 ===");

            float elapsed = 0f;
            int   ticks   = 0;

            while (elapsed < totalSeconds)
            {
                float dt = TICK;
                elapsed += dt;
                ticks++;

                // 1. Agent tick
                float agentLPS = GetAgentLPS(state);

                // 2. LSP tick
                if (state.lspActive)
                {
                    float linesThisTick = agentLPS * dt + GetLinesPerClick(state); // 1 click/sec
                    state.lspLinesAcc  += linesThisTick;
                    state.lspTimeRemaining -= dt;

                    if (state.lspLinesAcc >= state.lspLinesNeeded)
                    {
                        // LSP SUCCESS
                        double lspMoney = Formulas.LSPMoney(state.fameLevel);
                        state.money            += lspMoney;
                        state.lifetimeEarnings += lspMoney;
                        state.tickets          += Formulas.LSPTickets;
                        state.fameLevel        += 1;
                        state.lspAvailable      = false;
                        state.fameXP            = 0f;
                        state.lspActive         = false;

                        log.AppendLine($"t={FormatTime(elapsed)} LSP SUCCESS! money={FormatM(state.money)} fame={state.fameLevel} tickets={state.tickets}");

                        // Auto-spend tickets on pulls
                        while (state.tickets > 0)
                            SimPull(state, log, elapsed);
                    }
                    else if (state.lspTimeRemaining <= 0f)
                    {
                        // LSP FAILURE
                        state.lspActive = false;
                        log.AppendLine($"t={FormatTime(elapsed)} LSP FAILED. Retrying next tick.");
                    }

                    goto EndTick;
                }

                // 3. Project tick
                if (state.projectActive)
                {
                    float lines = agentLPS * dt + GetLinesPerClick(state);
                    state.linesAcc += lines;

                    if (state.linesAcc >= state.linesRequired)
                    {
                        // Project complete
                        double reward = state.activeProject.GetMoneyReward(state.activeScale);
                        state.money            += reward;
                        state.lifetimeEarnings += reward;
                        state.projectActive     = false;

                        // Fame XP
                        state.fameXP += Formulas.FameXPPerDelivery;
                        float needed = GetFameXPNeeded(state.fameLevel);
                        if (state.fameXP >= needed && !state.lspAvailable)
                        {
                            state.lspAvailable = true;
                        }

                        // Pick next project (best unlocked, large scale)
                        StartBestProject(state);
                    }
                }
                else
                {
                    StartBestProject(state);
                }

                // 4. Trigger LSP if available and LPS is 15% above minimum needed
                if (state.lspAvailable && !state.lspActive)
                {
                    float linesNeeded = Formulas.LSPLinesNeeded(state.fameLevel);
                    float timeLimit   = Formulas.LSPTimeLimit;
                    float minLPS      = linesNeeded / timeLimit;
                    float currentLPS  = agentLPS + GetLinesPerClick(state); // 1 click/sec

                    if (currentLPS >= minLPS * 1.15f)
                    {
                        state.lspActive        = true;
                        state.lspLinesAcc      = 0f;
                        state.lspLinesNeeded   = linesNeeded;
                        state.lspTimeRemaining = timeLimit;
                        log.AppendLine($"t={FormatTime(elapsed)} LSP STARTED! Need {linesNeeded:F0} lines, LPS={currentLPS:F2}");
                    }
                }

                EndTick:;

                // Log every hour
                if (ticks % 3600 == 0)
                {
                    log.AppendLine($"--- Hour {ticks / 3600} | money={FormatM(state.money)} lifetime={FormatM(state.lifetimeEarnings)} fame={state.fameLevel} agents={state.roster.Count} code={state.codeLevel} reasoning={state.reasoningLevel} ---");
                }

                // Auto-buy upgrades when affordable
                TryBuyUpgrades(state, log, elapsed);
            }

            log.AppendLine($"=== SIMULATION COMPLETE ===");
            log.AppendLine($"Total time: {hours}h ({ticks} ticks)");
            log.AppendLine($"Final money: {FormatM(state.money)}");
            log.AppendLine($"Lifetime earnings: {FormatM(state.lifetimeEarnings)}");
            log.AppendLine($"Fame level: {state.fameLevel}");
            log.AppendLine($"Agents: {state.roster.Count}");
            log.AppendLine($"Total pulls: {state.totalPulls}");
            log.AppendLine($"Code level: {state.codeLevel}");
            log.AppendLine($"Reasoning level: {state.reasoningLevel}");

            string result = log.ToString();
            Debug.Log(result);
            return result;
        }

        // ---- Helpers ----

        private static float GetAgentLPS(SimState s)
        {
            if (s.activeAgent == null) return 0f;
            return s.activeAgent.GetEffectiveLPS(s.reasoningLevel);
        }

        private static float GetLinesPerClick(SimState s)
        {
            return Formulas.LinesPerClick(s.codeLevel);
        }

        private static float GetFameXPNeeded(int fameLevel)
        {
            return Formulas.FameXPNeeded(Mathf.Max(1, fameLevel));
        }

        private static void StartBestProject(SimState s)
        {
            var unlocked = ProjectTypeConfig.GetUnlocked(s.fameLevel);
            if (unlocked.Count == 0) return;

            // Pick highest-unlocked project, Large scale
            var best = unlocked[unlocked.Count - 1];
            s.activeProject  = best;
            s.activeScale    = ProjectScale.Large;
            s.linesRequired  = best.GetLinesRequired(ProjectScale.Large);
            s.linesAcc       = 0f;
            s.projectActive  = true;
        }

        private static void SimPull(SimState s, StringBuilder log, float elapsed)
        {
            if (s.tickets <= 0) return;
            s.tickets--;
            s.pityCounter++;
            s.totalPulls++;

            Grade grade;
            if (s.pityCounter >= 100)
            {
                grade = Grade.Singularity;
                s.pityCounter = 0;
            }
            else
            {
                float roll = NextFloat();
                if (roll < 0.01f)      { grade = Grade.Singularity; s.pityCounter = 0; }
                else if (roll < 0.05f) { grade = Grade.Frontier; }
                else if (roll < 0.15f) { grade = Grade.Aligned; }
                else if (roll < 0.40f) { grade = Grade.Finetuned; }
                else                   { grade = Grade.Prototype; }
            }

            // Random company + model
            var companies = new[] { Company.Meta, Company.DeepSeek, Company.Google, Company.OpenAI, Company.Anthropic };
            Company company = companies[NextInt(companies.Length)];
            var models = GachaPool.GetModels(company);
            string modelName = models[NextInt(models.Count)];

            string id = AgentData.MakeId(company.ToString(), modelName);
            AgentData existing = s.roster.Find(a => a.id == id);

            AgentData result;
            if (existing == null)
            {
                result = new AgentData(company, modelName, grade);
                s.roster.Add(result);
            }
            else
            {
                Grade existingGrade = existing.GetGrade();
                if (grade > existingGrade)
                    existing.grade = grade.ToString();
                else if (existingGrade == Grade.Singularity)
                    s.fameXP += 250f; // bonus XP for dupe Singularity
                else
                    existing.grade = Formulas.PromoteGrade(existingGrade).ToString();
                result = existing;
            }

            // Auto-equip if better LPS
            float candidateLPS = result.GetEffectiveLPS(s.reasoningLevel);
            float currentLPS   = s.activeAgent != null ? s.activeAgent.GetEffectiveLPS(s.reasoningLevel) : 0f;
            if (candidateLPS > currentLPS)
                s.activeAgent = result;

            log.AppendLine($"t={FormatTime(elapsed)} PULL: {company} {modelName} [{grade}] LPS={result.GetEffectiveLPS(s.reasoningLevel):F2}");
        }

        private static void TryBuyUpgrades(SimState s, StringBuilder log, float elapsed)
        {
            // Buy code upgrade if affordable and would improve productivity
            double codeCost = Formulas.CodeUpgradeCost(s.codeLevel + 1);
            if (s.money >= codeCost * 2) // keep 2x buffer
            {
                s.money -= codeCost;
                s.codeLevel++;
                log.AppendLine($"t={FormatTime(elapsed)} BUY CODE Lv{s.codeLevel} cost={FormatM(codeCost)}");
            }

            double reasonCost = Formulas.ReasoningUpgradeCost(s.reasoningLevel + 1);
            if (s.money >= reasonCost * 2 && s.activeAgent != null)
            {
                s.money -= reasonCost;
                s.reasoningLevel++;
                log.AppendLine($"t={FormatTime(elapsed)} BUY REASONING Lv{s.reasoningLevel} cost={FormatM(reasonCost)}");
            }
        }

        private static string FormatTime(float seconds)
        {
            int h = (int)(seconds / 3600);
            int m = (int)((seconds % 3600) / 60);
            int s = (int)(seconds % 60);
            return $"{h:D2}:{m:D2}:{s:D2}";
        }

        private static string FormatM(double v)
        {
            return NumberFormatter.FormatMoney(v);
        }
    }
}
