namespace UA.Framework.Constants;

/// <summary>
/// Codes of the lists and reports that can be exported (FR-SEC-12). The audit log names an export by this code
/// (sec.AuditEntry.EntityName).
/// </summary>
public static class ReportCodes
{
    public const string AuditLog = "SEC.AuditLog";
    public const string Students = "STU.Students";
    public const string Registrations = "ACA.Registrations";
    public const string ClassList = "ACA.ClassList";
    public const string Routine = "ACA.Routine";
    public const string Attendance = "ACA.Attendance";
    public const string Dues = "FIN.Dues";
    public const string Collection = "FIN.Collection";
    public const string GatewayReconciliation = "FIN.GatewayReconciliation";
    public const string Refunds = "FIN.Refunds";
    public const string Waivers = "FIN.Waivers";
    public const string TeachingLoad = "FAC.TeachingLoad";
}
