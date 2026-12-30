using UA.Entities.Finance.Enums;
using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>Reference rows of FIN1. IDs follow the position in the lists: add new rows at the end and never reorder.</summary>
internal static class FinanceSeed
{
    private const int DepartmentCount = 4;

    /// <summary>
    /// The kinds of fee with the provisional amounts of Q-03. No due days: the date comes from the calendar, the circular
    /// or the import file. The amounts are for development and testing only; the go-live check refuses them.
    /// </summary>
    private static readonly (string Code, string Name, FeeChargeUnit Unit, short? DueDays, bool Lapses, decimal? Amount)[] FeeRows =
    [
        ("Application", "Application fee", FeeChargeUnit.PerApplication, null, false, 1200m),
        ("Admission", "Admission fee", FeeChargeUnit.PerEvent, null, false, 6000m),
        ("Semester", "Semester fee", FeeChargeUnit.PerSemester, null, false, 2000m),
        ("Examination", "Examination fee", FeeChargeUnit.PerSemester, null, false, 3000m),
        ("Retake", "Retake fee", FeeChargeUnit.PerCourse, null, false, 1000m),
        ("Improvement", "Improvement fee", FeeChargeUnit.PerCourse, null, false, 1000m),
        ("SpecialExamination", "Special examination fee", FeeChargeUnit.PerCourse, 7, false, 1500m),
        ("NonCollegiateFine", "Non-collegiate fine", FeeChargeUnit.PerEvent, 7, false, 1000m),
        ("Readmission", "Readmission fee", FeeChargeUnit.PerEvent, 15, false, 3000m),
        ("LateFine", "Late fine", FeeChargeUnit.PerEvent, 7, false, 500m),
        ("Rescrutiny", "Re-scrutiny fee", FeeChargeUnit.PerRequest, 7, true, 800m),
        ("Transcript", "Transcript fee", FeeChargeUnit.PerRequest, 15, true, 700m),
        ("Certificate", "Certificate fee", FeeChargeUnit.PerRequest, 15, true, 315m),
        ("DuplicateCertificate", "Duplicate certificate fee", FeeChargeUnit.PerRequest, 15, true, 415m),
        ("IdCard", "ID card fee", FeeChargeUnit.PerRequest, 15, true, 200m),
        ("OpeningBalance", "Opening balance", FeeChargeUnit.PerEvent, null, false, null)
    ];

    private static readonly string[] Accountant = [RoleCodes.Accountant];

    /// <summary>FIN1, "Permissions". IDs from 401.</summary>
    private static readonly (string Code, string Name, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.FeeRateView, "See the fees", [RoleCodes.Accountant, RoleCodes.Registrar]),
        (PermissionCodes.FeeRateManage, "Set the fees", Accountant),
        (PermissionCodes.LedgerView, "See the ledger of a student", Accountant),
        (PermissionCodes.DueView, "See dues and defaulters", [RoleCodes.Accountant, RoleCodes.DepartmentChairman]),
        (PermissionCodes.DueExport, "Export dues and defaulters", [RoleCodes.Accountant, RoleCodes.DepartmentChairman]),
        (PermissionCodes.BankDepositRecord, "Record bank deposits", Accountant),
        (PermissionCodes.PaymentReverse, "Reverse a wrong bank entry", Accountant),
        (PermissionCodes.GatewayReconcile, "Import settlements and end mismatches", Accountant),
        (PermissionCodes.RefundManage, "Record refunds", Accountant),
        (PermissionCodes.WaiverView, "See waivers", [RoleCodes.Accountant, RoleCodes.Registrar]),
        (PermissionCodes.WaiverManage, "Record waivers", Accountant),
        (PermissionCodes.FinanceReportView, "See finance reports", Accountant),
        (PermissionCodes.FinanceReportExport, "Export finance reports", Accountant)
    ];

    private const int FirstPermissionId = 401;

    public static object[] FeeTypes { get; } = FeeRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        ChargeUnit = row.Unit,
        row.DueDays,
        LapsesUnpaid = row.Lapses,
        IsActive = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>One row for the application fee, and one per department for each other fee with an amount. ID = fee type * 10 + department.</summary>
    public static object[] FeeRates { get; } = FeeRows.SelectMany((row, index) =>
        Enumerable.Range(1, DepartmentCount)
            .Where(department => row.Amount is not null && (row.Unit != FeeChargeUnit.PerApplication || department == 1))
            .Select(department => (object)new
            {
                Id = (index + 1) * 10 + department,
                FeeTypeId = index + 1,
                DepartmentId = row.Unit == FeeChargeUnit.PerApplication ? (int?)null : department,
                FromAdmissionYear = (short)2000,
                EffectiveFrom = new DateOnly(2000, 1, 1),
                Amount = row.Amount!.Value,
                IsProvisional = true,
                VersionNo = 1,
                IsCurrent = true,
                SeedDefaults.CreatedAt
            })).ToArray();

    public static object[] Permissions { get; } = PermissionRows.Select((row, index) => (object)new
    {
        Id = FirstPermissionId + index,
        row.Code,
        row.Name,
        IsExport = row.Code.EndsWith(".Export", StringComparison.Ordinal),
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] RolePermissions { get; } = PermissionRows.SelectMany((row, index) => row.Roles.Select(role => (object)new
    {
        Id = (FirstPermissionId + index) * 100 + AdministrationSeed.RoleId(role),
        RoleId = AdministrationSeed.RoleId(role),
        PermissionId = FirstPermissionId + index,
        IsAllowed = true,
        SeedDefaults.CreatedAt
    })).ToArray();
}
