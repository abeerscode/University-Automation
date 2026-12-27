namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-06, UI-67: which kind of label a status gets, in one place for every page. Black filled for active or done, black
/// outline for waiting, gray for not active, red outline for refused, ended, locked, overdue or failed.
/// </summary>
public static class StatusLabels
{
    public static LabelState For(string status) => status switch
    {
        "Active" or "In force" or "Published" or "Succeeded" or "Completed" or "Sent" or "Imported" or "Approved" => LabelState.On,
        "PendingVerification" or "PendingApproval" or "Draft" or "Upcoming" or "Queued" or "Running" or "Sending"
            or "Uploaded" or "Validated" => LabelState.Wait,
        "Ended" or "Left" or "Revoked" or "Rejected" or "Failed" or "Withdrawn" or "Cancelled" or "Locked" or "Overdue" => LabelState.Bad,
        _ => LabelState.Off // Deactivated, Replaced, Past and every other state that is simply not active
    };
}
