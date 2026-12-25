using UA.Entities.Administration.Enums;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>
/// The single-value parameters of Section 13 with their defaults. IDs follow the position in the list: add new rows
/// at the end and never reorder. The limits are those of Q-13, Q-26 and Q-35; ParameterRule adds the ones that follow from the unit.
/// </summary>
internal static class ConfigurationSeed
{
    /// <summary>Early enough to cover the batches imported at go-live.</summary>
    private static readonly DateOnly EffectiveFrom = new(2000, 1, 1);

    private static readonly Row[] Rows =
    [
        new("ADM.SeatsPerIntake", "Seats per department per intake", "120", ParameterDataType.Integer, "seats", RoleCodes.AdmissionCommittee, null, ParameterAppliesFrom.NextBatch, true, "BR-03", MinValue: 1m),
        new("ADM.ApplicantRetentionYears", "Years to keep the data of applicants not admitted", "2", ParameterDataType.Integer, "years", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "NFR-PRV-03"),
        new("ACA.SectionSize", "Section size", "40", ParameterDataType.Integer, "students", RoleCodes.Registrar, null, ParameterAppliesFrom.NextBatch, true, "BR-03", MinValue: 1m),
        new("ACA.SectionOverflowTolerance", "Students allowed above the section size", "5", ParameterDataType.Integer, "students", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, true, "BR-03"),
        new("ACA.MaximumDurationYears", "Maximum duration of the program", "7", ParameterDataType.Integer, "years", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-02", MinValue: 1m),
        new("ACA.SemesterCreditsMin", "Minimum credits per semester", "15", ParameterDataType.Decimal, "credits", RoleCodes.DepartmentChairman, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, true, "BR-06"),
        new("ACA.SemesterCreditsMax", "Maximum credits per semester", "25", ParameterDataType.Decimal, "credits", RoleCodes.DepartmentChairman, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, true, "BR-06"),
        new("ACA.ProgramCreditsMin", "Minimum credits of a program", "140", ParameterDataType.Decimal, "credits", RoleCodes.DepartmentChairman, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, true, "BR-06"),
        new("ACA.RegistrationDays", "Length of the registration period", "5", ParameterDataType.Integer, "working days", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-09"),
        new("ACA.LateRegistrationDays", "Length of the late registration period", "5", ParameterDataType.Integer, "working days", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-09"),
        new("ACA.LastRegistrationDay", "Last registration day, counted from the start of teaching", "15", ParameterDataType.Integer, "working days", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-09"),
        new("ACA.ExcusedAbsenceWeeks", "Excused absence limit per semester", "3", ParameterDataType.Integer, "weeks", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-10"),
        new("ACA.CollegiateThreshold", "Collegiate attendance threshold", "75", ParameterDataType.Decimal, "%", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-11", MinValue: 75m, MaxValue: 100m),
        new("ACA.DisCollegiateThreshold", "Attendance below which a student is dis-collegiate", "60", ParameterDataType.Decimal, "%", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-11"),
        new("EXM.ClassTestsHeld", "Class tests held, course of 3 or more credits", "4", ParameterDataType.Integer, "tests", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-13"),
        new("EXM.ClassTestsCounted", "Best class tests counted, course of 3 or more credits", "3", ParameterDataType.Integer, "tests", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-13"),
        new("EXM.ClassTestsHeldSmallCourse", "Class tests held, smaller course", "3", ParameterDataType.Integer, "tests", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-13"),
        new("EXM.ClassTestsCountedSmallCourse", "Best class tests counted, smaller course", "2", ParameterDataType.Integer, "tests", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "BR-13"),
        new("EXM.RetakeAttempts", "Retake attempts per course", "2", ParameterDataType.Integer, "attempts", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-19"),
        new("EXM.ImprovementGradeLimit", "Highest grade that may be improved", "C+", ParameterDataType.Text, "grade", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-20"),
        new("EXM.ImprovementCreditLimit", "Improvement credits over the program", "20", ParameterDataType.Decimal, "credits", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-20"),
        new("EXM.SpecialExamCreditLimit", "Failed credits allowed for the special examination", "15", ParameterDataType.Decimal, "credits", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-21"),
        new("EXM.SpecialExamWindowMonths", "Time to hold the special examination after the result", "3", ParameterDataType.Integer, "months", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-21"),
        new("EXM.ThirdExaminerTrigger", "Mark difference that calls a third examiner, of the semester-final maximum", "20", ParameterDataType.Decimal, "%", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-31"),
        new("EXM.TabulatorsPerCommittee", "Tabulators per Examination Committee", "2", ParameterDataType.Integer, "persons", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-32"),
        new("EXM.ResultSubmissionDays", "Time to submit the result after the last examination", "30", ParameterDataType.Integer, "days", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-32"),
        new("EXM.MakeUpDaysMin", "Fewest make-up days after the examination period", "2", ParameterDataType.Integer, "working days", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-34", MinValue: 2m, MaxValue: 3m),
        new("EXM.MakeUpDaysMax", "Most make-up days after the examination period", "3", ParameterDataType.Integer, "working days", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-34", MinValue: 2m, MaxValue: 3m),
        new("EXM.RescrutinyWindowDays", "Time to apply for re-scrutiny after publication", "15", ParameterDataType.Integer, "working days", RoleCodes.ControllerOfExaminations, null, ParameterAppliesFrom.NextSemester, false, "BR-36"),
        new("EXM.CoAttainmentTarget", "Course outcome attainment target", "60", ParameterDataType.Decimal, "%", RoleCodes.DepartmentChairman, null, ParameterAppliesFrom.NextSemester, true, "FR-EXM-28"),
        new("STU.PromotionYear1Gpa", "Lowest GPA for promotion after Year 1", "2.00", ParameterDataType.Decimal, "GPA", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-23"),
        new("STU.PromotionYear2Cgpa", "Lowest CGPA for promotion after Year 2", "2.25", ParameterDataType.Decimal, "CGPA", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-23"),
        new("STU.PromotionYear3Cgpa", "Lowest CGPA for promotion after Year 3", "2.50", ParameterDataType.Decimal, "CGPA", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-23"),
        new("STU.ReadmissionsAllowed", "Readmissions allowed in the program", "2", ParameterDataType.Integer, "times", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-24"),
        new("STU.MedicalCaseDeadlineDays", "Time to hand in a medical certificate after the last examination", "8", ParameterDataType.Integer, "working days", RoleCodes.Registrar, null, ParameterAppliesFrom.NextSemester, false, "BR-24"),
        new("STU.GraduationCgpa", "Lowest CGPA for graduation", "2.50", ParameterDataType.Decimal, "CGPA", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-25"),
        new("STU.DistinctionCgpa", "Lowest CGPA for a degree with distinction", "3.75", ParameterDataType.Decimal, "CGPA", RoleCodes.Registrar, AdministrationSeed.AcademicCouncil, ParameterAppliesFrom.NextBatch, false, "BR-25"),
        new("FAC.GuestAccountExpiryDays", "Life of a guest account after the last result", "30", ParameterDataType.Integer, "days", RoleCodes.SystemAdministrator, null, ParameterAppliesFrom.NextSemester, false, "FR-FAC-02"),
        new("SEC.SessionTimeoutMinutes", "Session timeout without activity", "30", ParameterDataType.Integer, "minutes", RoleCodes.SystemAdministrator, null, ParameterAppliesFrom.Immediately, false, "FR-SEC-01", MinValue: 5m, MaxValue: 30m),
        new("SEC.LockoutFailedAttempts", "Failed sign-ins before an account locks", "5", ParameterDataType.Integer, "attempts", RoleCodes.SystemAdministrator, null, ParameterAppliesFrom.Immediately, false, "FR-SEC-01", MinValue: 3m, MaxValue: 10m),
        new("SEC.LockoutMinutes", "Length of the account lock", "15", ParameterDataType.Integer, "minutes", RoleCodes.SystemAdministrator, null, ParameterAppliesFrom.Immediately, false, "FR-SEC-01", MinValue: 5m, MaxValue: 60m),
        new("SEC.SessionLimitHours", "Session limit after the sign-in, also when active", "8", ParameterDataType.Integer, "hours", RoleCodes.SystemAdministrator, null, ParameterAppliesFrom.Immediately, false, "FR-SEC-01", MinValue: 1m, MaxValue: 8m)
    ];

    public static object[] Parameters { get; } = Rows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        row.DataType,
        row.Unit,
        row.MinValue,
        row.MaxValue,
        OwnerRoleId = AdministrationSeed.RoleId(row.OwnerRole),
        AuthorityBodyId = row.AuthorityBody is null ? (int?)null : AdministrationSeed.ApprovingBodyId(row.AuthorityBody),
        row.AppliesFrom,
        row.IsPerDepartment,
        row.RequirementId,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>Version 1 of each parameter: the university default.</summary>
    public static object[] Values { get; } = Rows.Select((row, index) => (object)new
    {
        Id = index + 1,
        ConfigurationParameterId = index + 1,
        VersionNo = 1,
        Value = row.Default,
        EffectiveFrom,
        IsCurrent = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    private sealed record Row(
        string Code, string Name, string Default, ParameterDataType DataType, string Unit, string OwnerRole, string? AuthorityBody,
        ParameterAppliesFrom AppliesFrom, bool IsPerDepartment, string RequirementId, decimal? MinValue = null,
        decimal? MaxValue = null);
}
