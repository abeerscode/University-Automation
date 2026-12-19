namespace UA.Framework.Time;

/// <summary>The current time in Bangladesh (SR-21, ADR-0008). Inject this instead of reading the system clock.</summary>
public interface IClock
{
    /// <summary>The current instant with the Asia/Dhaka offset.</summary>
    DateTimeOffset Now { get; }

    /// <summary>The current calendar date in Asia/Dhaka.</summary>
    DateOnly Today { get; }
}
