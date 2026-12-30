using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>The registration dates of a semester, as the academic calendar has them (FR-ACA-05).</summary>
/// <param name="Open">Days 1 to 5.</param>
/// <param name="Late">Days 6 to 10, with the late fine.</param>
/// <param name="LastDay">Day 15: the last day on which a registration is confirmed.</param>
/// <param name="FeeDue">The last day to pay the semester fee.</param>
public sealed record RegistrationWindow(DayRange Open, DayRange Late, DateOnly LastDay, DateOnly FeeDue);

public enum RegistrationPhase
{
    /// <summary>Before the first day.</summary>
    Ahead,
    Open,

    /// <summary>Students submit with the late fine.</summary>
    Late,

    /// <summary>Nobody submits any more, but who has submitted can still pay.</summary>
    PaymentOnly,

    /// <summary>After the last registration day: who is not confirmed is unregistered.</summary>
    Closed
}

/// <summary>BR-09, FR-ACA-08, FR-ACA-09: when a student registers, what blocks the registration, and when it is confirmed.</summary>
public static class RegistrationRule
{
    public const string RuleId = "BR-09";

    /// <summary>The state of a student who is not confirmed after the last registration day (FR-ACA-09).</summary>
    public const string Unregistered = "Unregistered";

    /// <summary>The state of an Active student for whom no registration was opened yet.</summary>
    public const string NotOpened = "NotOpened";

    /// <summary>A day without work between the two windows belongs to the late one: the first has ended.</summary>
    public static RegistrationPhase PhaseOn(RegistrationWindow window, DateOnly today) =>
        today < window.Open.Start ? RegistrationPhase.Ahead
        : today <= window.Open.End ? RegistrationPhase.Open
        : today <= window.Late.End ? RegistrationPhase.Late
        : today <= window.LastDay ? RegistrationPhase.PaymentOnly
        : RegistrationPhase.Closed;

    /// <summary>Returns the reason why the student cannot submit the registration now, or null.</summary>
    /// <param name="overdue">The names of the overdue dues that are not of this registration.</param>
    public static string? FindSubmitProblem(RegistrationStatus status, RegistrationPhase phase, IReadOnlyCollection<string> overdue) => status switch
    {
        RegistrationStatus.Submitted or RegistrationStatus.Confirmed => "You have submitted this registration already. Nothing needs to be done.",
        RegistrationStatus.Cancelled => "This registration is cancelled. Ask the Registrar's office.",
        _ when phase == RegistrationPhase.Ahead => "The registration is not open yet. Come back on the first day of the registration.",
        _ when phase is RegistrationPhase.PaymentOnly or RegistrationPhase.Closed => "The late registration has ended, so this registration can no longer be submitted. Ask the Registrar's office what to do.",
        _ when overdue.Count > 0 => $"Your registration is blocked by overdue dues: {string.Join("; ", overdue)}. Pay them first, then submit the registration.",
        _ => null
    };

    /// <summary>The dues of the registration are settled, nothing older is overdue, and the last registration day has not passed.</summary>
    public static bool MayConfirm(RegistrationStatus status, RegistrationPhase phase, bool ownDuesSettled, bool hasEarlierOverdue) =>
        status == RegistrationStatus.Submitted && phase != RegistrationPhase.Closed && ownDuesSettled && !hasEarlierOverdue;

    /// <summary>ACA2: the status that a cancelled registration gets back when the student returns in the same semester.</summary>
    public static RegistrationStatus Restored(DateTimeOffset? submittedAt, DateTimeOffset? confirmedAt) =>
        confirmedAt is not null ? RegistrationStatus.Confirmed : submittedAt is not null ? RegistrationStatus.Submitted : RegistrationStatus.Provisional;

    /// <summary>
    /// ACA2, open point 12: who becomes Active after the last day to submit is submitted by the Registrar in the same step, without a late fine.
    /// The same holds for a student whose registration was cancelled before that day.
    /// </summary>
    /// <param name="cancelledOn">When the registration of a returning student was cancelled; null for a new one.</param>
    public static bool IsSubmittedByOffice(RegistrationWindow window, RegistrationPhase phase, DateOnly? cancelledOn) =>
        phase == RegistrationPhase.PaymentOnly && (cancelledOn is null || cancelledOn <= window.Late.End);

    /// <summary>What a list shows (FR-ACA-09).</summary>
    /// <param name="status">Null for a student without a registration.</param>
    public static string StateOf(RegistrationStatus? status, bool isClosed) => status switch
    {
        RegistrationStatus.Confirmed or RegistrationStatus.Cancelled => status.Value.ToString(),
        _ when isClosed => Unregistered,
        null => NotOpened,
        _ => status.Value.ToString()
    };
}
