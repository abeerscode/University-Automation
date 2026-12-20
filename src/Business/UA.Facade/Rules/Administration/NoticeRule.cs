using System.Linq.Expressions;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Rules.Administration;

/// <summary>FR-SEC-10: when a notice is shown, when it needs an approval and when a new version may be written.</summary>
public static class NoticeRule
{
    /// <summary>The versions that readers see on a day. The last day is included.</summary>
    public static Expression<Func<NoticeVersion, bool>> ShownOn(DateOnly date) => version =>
        version.Status == NoticeStatus.Published && version.Notice.WithdrawnAt == null
        && (version.ExpiresOn == null || version.ExpiresOn >= date);

    /// <summary>What a submitted version becomes: the website shows only what another person approved (FR-WEB-07).</summary>
    public static NoticeStatus Submitted(bool isPublic) => isPublic ? NoticeStatus.PendingApproval : NoticeStatus.Published;

    /// <summary>Returns the reason why this user cannot write a new version or go on with a draft, or null.</summary>
    /// <param name="notice">The notice.</param>
    /// <param name="latest">Its newest version.</param>
    /// <param name="userId">Who wants to write. Only the author changes a draft, so that the approver is never a co-author (BR-43).</param>
    public static string? FindChangeProblem(Notice notice, NoticeVersion latest, int? userId) =>
        notice.WithdrawnAt is not null ? "This notice is withdrawn. Write a new one instead."
        : latest.Status == NoticeStatus.PendingApproval ? "A version of this notice waits for approval. It can be changed after the decision."
        : latest.Status == NoticeStatus.Draft && latest.CreatedBy != userId ? "Someone else is writing a new version of this notice. Ask them to finish it first."
        : null;

    /// <summary>Returns the reason to refuse the last day, or null.</summary>
    public static string? FindExpiryProblem(DateOnly? expiresOn, DateOnly today) =>
        expiresOn < today ? "The last day of the notice has passed, so nobody would see it. Choose today or a later date, or leave it empty." : null;
}
