using UA.Entities.Finance;
using UA.Entities.Finance.Enums;

namespace UA.Facade.Rules.Finance;

/// <summary>BR-39, BR-40, FR-FIN-08, FR-FIN-10: what is still to pay for a due, and when it is overdue.</summary>
public static class DueRule
{
    public const string RuleId = "BR-39";

    /// <summary>Section 12.2: how long before the due date the student is reminded.</summary>
    public const int RemindDaysBefore = 3;

    /// <summary>The amount less the free-studentship and the payments in force. The due is settled when nothing is left.</summary>
    /// <param name="due">With its waivers and allocations.</param>
    public static decimal ToPay(Due due) => due.Status == DueStatus.Cancelled ? 0 : due.Amount - Waived(due) - Paid(due);

    public static decimal Waived(Due due) => due.Waivers.Where(w => w.RevokedAt is null).Sum(w => w.Amount ?? 0);

    public static decimal Paid(Due due) => due.Allocations.Where(a => a.ReleasedAt is null).Sum(a => a.Amount);

    /// <summary>A due is overdue from the day after its due date.</summary>
    public static bool IsOverdue(DueStatus status, DateOnly dueDate, DateOnly today) => status == DueStatus.Open && dueDate < today;

    /// <summary>BR-40: what a full or half free-studentship takes off the semester fee.</summary>
    public static decimal Reduction(WaiverShare share, decimal fee) =>
        share == WaiverShare.Full ? fee : Math.Round(fee / 2, 2, MidpointRounding.AwayFromZero);
}
