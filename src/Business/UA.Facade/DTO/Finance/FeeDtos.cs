namespace UA.Facade.DTO.Finance;

/// <summary>The fees of one department (FR-FIN-01).</summary>
/// <param name="CanChange">The user may set amounts and days.</param>
/// <param name="HasProvisional">Some amount in force is only for development and testing (Q-03).</param>
public sealed record FeeListDto(int DepartmentId, IReadOnlyList<FeeDto> Fees, bool CanChange, bool HasProvisional);

/// <param name="ChargeUnit">PerSemester, PerCourse, PerApplication, PerRequest or PerEvent.</param>
/// <param name="DueDays">Days from the cause to the due date; null when the date comes from the calendar or the circular.</param>
/// <param name="LapsesUnpaid">The request is cancelled when it is not paid in time.</param>
/// <param name="Rates">Those in force and those to come.</param>
public sealed record FeeDto(int FeeTypeId, string Code, string Name, string ChargeUnit, int? DueDays, bool LapsesUnpaid, IReadOnlyList<FeeRateDto> Rates, string RowVersion);

/// <param name="CourseType">For an examination fee by type of course; null for one amount.</param>
/// <param name="State">In force, Upcoming, Past or Replaced.</param>
public sealed record FeeRateDto(
    int Id, string? CourseType, int FromAdmissionYear, DateOnly EffectiveFrom, decimal Amount, bool IsProvisional, string? ApprovalReference, string State);

/// <summary>One fee with every amount it ever had.</summary>
public sealed record FeeHistoryDto(FeeDto Fee, int? DepartmentId, string? DepartmentCode, IReadOnlyList<FeeRateDto> All, bool CanChange);

/// <param name="DepartmentId">Null only for the application fee.</param>
/// <param name="SemesterYear">The semester from which the amount applies, with <paramref name="SemesterNo"/>.</param>
public sealed record SetFeeRateRequest(
    int FeeTypeId, int? DepartmentId, string? CourseType, int FromAdmissionYear, int SemesterYear, int SemesterNo, decimal Amount, string ApprovalReference);
