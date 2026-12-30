using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.DTO.Finance;

/// <param name="GroupBy">Day, FeeType or Department; another value means Day.</param>
public sealed record CollectionRequest(DateOnly From, DateOnly To, int? DepartmentId, string? GroupBy);

/// <param name="Name">The day, the fee or the department.</param>
/// <param name="Day">Set when the row is a day.</param>
/// <param name="Payments">How many payments; one that covers two fees counts in both rows.</param>
public sealed record CollectionRowDto(string Name, DateOnly? Day, int Payments, decimal BankBooth, decimal Online)
{
    public decimal Total => BankBooth + Online;
}

/// <summary>The money that arrived (Section 12.1). A payment that was reversed never arrived and is left out.</summary>
/// <param name="Refunded">What went back in the same days; it is not taken off the rows.</param>
public sealed record CollectionReportDto(
    DateOnly From, DateOnly To, string GroupBy, IReadOnlyList<CollectionRowDto> Rows, decimal BankBooth, decimal Online, decimal Refunded, bool CanExport)
{
    public decimal Total => BankBooth + Online;
}

/// <param name="Section">The name of the section.</param>
/// <param name="OnlyOverdue">Only the defaulters.</param>
/// <param name="BySection">One line per section instead of one per student.</param>
public sealed record DuesRequest(int? DepartmentId, int? AdmissionYear, string? Section, bool OnlyOverdue, string? Text = null, int PageNumber = 1, bool BySection = false);

/// <param name="Dues">What is owed for, the oldest first.</param>
/// <param name="OldestDueDate">Of the open dues.</param>
public sealed record StudentDuesDto(
    string StudentId, string Name, string ProgramCode, int AdmissionYear, string SectionName, IReadOnlyList<DueDto> Dues, decimal ToPay, decimal Overdue, DateOnly OldestDueDate);

/// <summary>One section with open dues.</summary>
public sealed record SectionDuesDto(int DepartmentId, string ProgramCode, int AdmissionYear, string SectionName, int Students, int Defaulters, decimal ToPay, decimal Overdue);

/// <param name="Departments">Those that the user may see.</param>
/// <param name="Sections">Null when the report has one line per student.</param>
/// <param name="Students">Null when the report has one line per section.</param>
/// <param name="MayOpenLedger">The names link to the ledger. A Chairman sees no payments.</param>
public sealed record DuesReportDto(
    decimal ToPay, decimal Overdue, int Defaulters, IReadOnlyList<OptionDto> Departments, PagedResult<SectionDuesDto>? Sections, PagedResult<StudentDuesDto>? Students, bool MayOpenLedger,
    bool CanExport);

/// <param name="Amount">Null while the semester fee is not charged yet.</param>
public sealed record WaiverRowDto(
    string StudentId, string Name, string ProgramCode, int AdmissionYear, string SectionName, string Term, string Share, decimal? Amount, string ApprovalReference,
    DateTimeOffset GrantedAt, DateTimeOffset? RevokedAt, string? RevocationReason);

public sealed record WaiverReportDto(
    IReadOnlyList<OfferingTermDto> Terms, OfferingTermDto? Term, decimal InForce, PagedResult<WaiverRowDto> Waivers, bool MayOpenLedger, bool CanExport);

/// <summary>UI-33: for the dashboard of the Accountant. A value is null when the matrix closes the page it comes from.</summary>
/// <param name="ToCheck">Online payments that wait for the Accountant.</param>
/// <param name="RefundsPending">Refunds whose transfer is still to be made.</param>
/// <param name="Departments">The collection of this semester.</param>
public sealed record FinanceSummaryDto(
    decimal CollectedToday, decimal CollectedThisSemester, decimal? Outstanding, decimal? Overdue, int? ToCheck, int? RefundsPending, DateOnly SemesterStart,
    IReadOnlyList<CollectionRowDto> Departments);
