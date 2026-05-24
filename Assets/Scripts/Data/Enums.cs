// Enums.cs
// All enumeration types for 0xDEV.exe

namespace OxDev
{
    public enum Grade
    {
        Prototype,
        Finetuned,
        Aligned,
        Frontier,
        Singularity
    }

    public enum Company
    {
        Meta,
        DeepSeek,
        Google,
        OpenAI,
        Anthropic
    }

    public enum ProjectScale
    {
        Small,
        Medium,
        Large
    }

    public enum ProjectState
    {
        IDLE,
        ACTIVE,
        COMPLETE
    }

    public enum MilestoneTrackType
    {
        Exponential,
        Linear
    }

    public enum MilestoneRewardType
    {
        Tickets,
        Money
    }

    public enum LSPState
    {
        None,
        Active,
        Success,
        Failure
    }
}
