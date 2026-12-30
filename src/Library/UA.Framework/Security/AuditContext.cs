namespace UA.Framework.Security;

/// <summary>
/// What the audit log records about the current request or job beyond the changed rows (FR-SEC-07). One per dependency
/// injection scope: the web host and the Facade fill it in, and the audit interceptor reads it.
/// </summary>
public sealed class AuditContext
{
    /// <summary>Stands in the audit log for a personal or secret value. The same text as the old and the new value still means a change.</summary>
    public const string HiddenValue = "(not shown)";

    /// <summary>The module of the page in use; null lets each table name its own.</summary>
    public string? ModuleCode { get; set; }

    public string? SourceAddress { get; set; }

    /// <summary>Set when a part of the action was allowed only through this appointment: "acting for" (FR-SEC-05).</summary>
    public int? ActingAppointmentId { get; set; }

    /// <summary>Who acts when no one is signed in, for example a person who sets a new password through a link.</summary>
    public int? UserId { get; set; }

    /// <summary>Set by <see cref="RunAs"/>: the person who asked for the running job.</summary>
    public int? JobUserId { get; private set; }

    /// <summary>Why, when no column of the changed row holds the reason.</summary>
    public string? Summary { get; set; }

    /// <summary>
    /// True while the rows of an import file are saved: the changed import batch is logged, and it stands for the new rows, which
    /// refer to it. Changes of existing rows are logged as always.
    /// </summary>
    public bool SkipsNewRows { get; set; }

    /// <summary>A background job that a person asked for writes its rows and audit entries as that person.</summary>
    public void RunAs(int? userId, int? actingAppointmentId)
    {
        UserId = JobUserId = userId;
        ActingAppointmentId = actingAppointmentId;
    }
}
