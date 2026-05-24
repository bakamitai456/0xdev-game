// AgentManager.cs
// Manages the agent roster, active agent, and LPS calculation.
// Agent tick is called from GameManager.Update() via Time.deltaTime.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OxDev
{
    public class AgentManager : MonoBehaviour
    {
        public static AgentManager Instance { get; private set; }

        // ---- Events ----
        public event Action<AgentData> OnActiveAgentChanged;
        public event Action<AgentData> OnAgentAdded;

        // ---- State ----
        private SaveData _save;

        public List<AgentData> Roster    => _save.roster;
        public string ActiveAgentId      => _save.activeAgentId;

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
        }

        public AgentData GetActiveAgent()
        {
            if (string.IsNullOrEmpty(_save.activeAgentId))
                return null;
            return _save.roster.Find(a => a.id == _save.activeAgentId);
        }

        /// <summary>
        /// Returns agent lines-per-second considering current reasoning level.
        /// Returns 0 if no agent equipped.
        /// </summary>
        public float GetLinesPerSecond()
        {
            AgentData agent = GetActiveAgent();
            if (agent == null) return 0f;
            return agent.GetEffectiveLPS(_save.reasoningLevel);
        }

        public void SetActiveAgent(string agentId)
        {
            AgentData agent = _save.roster.Find(a => a.id == agentId);
            if (agent == null)
            {
                Debug.LogWarning($"[AgentManager] Agent not found: {agentId}");
                return;
            }
            _save.activeAgentId = agentId;
            OnActiveAgentChanged?.Invoke(agent);
        }

        /// <summary>
        /// Adds or upgrades an agent. Returns the agent in roster.
        /// Handles duplicate logic:
        ///   - If same model+grade and current is Singularity → +250 fameXP (via FameManager)
        ///   - If new grade > existing grade → promote
        ///   - Auto-equip if new effective LPS > current equipped LPS
        /// </summary>
        public AgentData AddOrUpgradeAgent(Company company, string modelName, Grade grade)
        {
            string id = AgentData.MakeId(company.ToString(), modelName);
            AgentData existing = _save.roster.Find(a => a.id == id);

            if (existing == null)
            {
                // New agent
                AgentData newAgent = new AgentData(company, modelName, grade);
                _save.roster.Add(newAgent);
                OnAgentAdded?.Invoke(newAgent);
                MaybeAutoEquip(newAgent);
                return newAgent;
            }
            else
            {
                Grade existingGrade = existing.GetGrade();

                if (grade > existingGrade)
                {
                    // Promote to new grade
                    existing.grade = grade.ToString();
                    // Notify as if added (grade changed)
                    OnAgentAdded?.Invoke(existing);
                    MaybeAutoEquip(existing);
                }
                else
                {
                    // Exact duplicate
                    if (existingGrade == Grade.Singularity)
                    {
                        // Award bonus fameXP
                        FameManager.Instance?.AddBonusFameXP(250f);
                    }
                    else
                    {
                        // Promote grade
                        existing.grade = Formulas.PromoteGrade(existingGrade).ToString();
                        OnAgentAdded?.Invoke(existing);
                        MaybeAutoEquip(existing);
                    }
                }
                return existing;
            }
        }

        private void MaybeAutoEquip(AgentData candidate)
        {
            float candidateLPS = candidate.GetEffectiveLPS(_save.reasoningLevel);
            AgentData current  = GetActiveAgent();

            if (current == null)
            {
                SetActiveAgent(candidate.id);
                return;
            }

            float currentLPS = current.GetEffectiveLPS(_save.reasoningLevel);
            if (candidateLPS > currentLPS)
            {
                SetActiveAgent(candidate.id);
            }
        }

        /// <summary>
        /// Returns the number of unique model IDs in the roster.
        /// </summary>
        public int UniqueModelCount()
        {
            // Each agent has a unique id per company+model (grade not in id)
            HashSet<string> ids = new HashSet<string>();
            foreach (var a in _save.roster)
                ids.Add(a.id);
            return ids.Count;
        }

        /// <summary>
        /// Returns the number of agents with Singularity grade.
        /// </summary>
        public int SingularityCount()
        {
            int count = 0;
            foreach (var a in _save.roster)
                if (a.GetGrade() == Grade.Singularity)
                    count++;
            return count;
        }
    }
}
