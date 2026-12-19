namespace UA.Framework.Exceptions;

/// <summary>A business rule was broken. The message states the cause and what to do (NFR-USA-04).</summary>
public class BusinessRuleException(string ruleId, string message) : Exception(message)
{
    /// <summary>The requirement ID of the rule, for example "BR-18".</summary>
    public string RuleId { get; } = ruleId;
}
