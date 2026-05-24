// GachaPool.cs
// Defines the 25 unique agent models (5 per company) available from gacha.

using System.Collections.Generic;

namespace OxDev
{
    public static class GachaPool
    {
        // All 25 model names keyed by Company
        private static readonly Dictionary<Company, List<string>> _models =
            new Dictionary<Company, List<string>>
        {
            {
                Company.Meta, new List<string>
                {
                    "Llama-3.1",
                    "Llama-3.2",
                    "Llama-3.3",
                    "Llama-4-Scout",
                    "Llama-4-Maverick"
                }
            },
            {
                Company.DeepSeek, new List<string>
                {
                    "DeepSeek-V1",
                    "DeepSeek-V2",
                    "DeepSeek-V3",
                    "DeepSeek-R1",
                    "DeepSeek-R2"
                }
            },
            {
                Company.Google, new List<string>
                {
                    "Gemini-1.0",
                    "Gemini-1.5",
                    "Gemini-2.0",
                    "Gemini-2.5-Flash",
                    "Gemini-2.5-Pro"
                }
            },
            {
                Company.OpenAI, new List<string>
                {
                    "GPT-3.5",
                    "GPT-4",
                    "GPT-4o",
                    "o1",
                    "o3"
                }
            },
            {
                Company.Anthropic, new List<string>
                {
                    "Claude-1",
                    "Claude-2",
                    "Claude-3-Haiku",
                    "Claude-3-Sonnet",
                    "Claude-3.5-Sonnet"
                }
            }
        };

        public static List<string> GetModels(Company company)
        {
            return _models[company];
        }

        public static string GetRandomModel(Company company)
        {
            var models = _models[company];
            int idx = UnityEngine.Random.Range(0, models.Count);
            return models[idx];
        }

        public static Company GetRandomCompany()
        {
            var companies = new List<Company>
            {
                Company.Meta,
                Company.DeepSeek,
                Company.Google,
                Company.OpenAI,
                Company.Anthropic
            };
            int idx = UnityEngine.Random.Range(0, companies.Count);
            return companies[idx];
        }

        /// <summary>
        /// Total unique models in the pool.
        /// </summary>
        public static int TotalUniqueModels => 25;
    }
}
