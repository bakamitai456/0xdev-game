// AgentData.cs
// Runtime data for a single agent card in the player's roster.

using System;

namespace OxDev
{
    [Serializable]
    public class AgentData
    {
        // Unique identifier: "Company|ModelName"  e.g. "Anthropic|Claude-3.5-Sonnet"
        public string id;

        public string company;      // Company enum name
        public string modelName;
        public string grade;        // Grade enum name

        // Computed at runtime from Formulas (not serialised separately)
        // Use AgentData.GetEffectiveLPS() after deserialization.

        public AgentData() { }

        public AgentData(Company company, string modelName, Grade grade)
        {
            this.company    = company.ToString();
            this.modelName  = modelName;
            this.grade      = grade.ToString();
            this.id         = MakeId(company.ToString(), modelName);
        }

        public static string MakeId(string company, string modelName)
        {
            return company + "|" + modelName;
        }

        public Grade GetGrade()
        {
            return (Grade)Enum.Parse(typeof(Grade), grade);
        }

        public Company GetCompany()
        {
            return (Company)Enum.Parse(typeof(Company), company);
        }

        /// <summary>
        /// Returns lines-per-second for this agent given the current reasoning level.
        /// agent_lps = company_base * grade_mult * reasoning_mult(reasoningLevel)
        /// </summary>
        public float GetEffectiveLPS(int reasoningLevel)
        {
            return Formulas.AgentLPS(GetCompany(), GetGrade(), reasoningLevel);
        }
    }
}
