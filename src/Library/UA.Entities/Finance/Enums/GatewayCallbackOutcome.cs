namespace UA.Entities.Finance.Enums;

/// <summary>What was done with a message of the gateway (NFR-INT-01, NFR-INT-02).</summary>
public enum GatewayCallbackOutcome
{
    Applied,
    Repeated,
    Rejected,
    Unknown
}
