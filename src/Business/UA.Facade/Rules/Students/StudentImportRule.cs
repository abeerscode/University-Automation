using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>The batches and dates of a migrated student.</summary>
/// <param name="AdmissionYear">The year of the batch of the admission, from the student ID.</param>
/// <param name="CurrentYear">The admission year of the batch the student belongs to now.</param>
/// <param name="JoinedOn">The day the student came to the present batch; null for the batch of the admission.</param>
public sealed record MigratedStudent(int AdmissionYear, int CurrentYear, DateOnly AdmittedOn, DateOnly? JoinedOn, int EarlierReadmissions);

/// <summary>The status of a migrated student.</summary>
/// <param name="Since">The day the status began.</param>
public sealed record MigratedStatus(StudentStatus Status, DateOnly? Since, string? ApprovalReference, DateOnly? SuspendedUntil, int? ReturnYear, int? ReturnSemester);

/// <summary>FR-SEC-14, IMPORT-2: what must fit together in the row of a migrated student (STU1, open points 3 and 8).</summary>
public static class StudentImportRule
{
    /// <summary>BR-24: a readmitted student joins a later batch. Returns the reason to refuse, or null.</summary>
    /// <param name="maxReadmissions">The parameter STU.ReadmissionsAllowed.</param>
    public static string? FindBatchProblem(MigratedStudent student, int maxReadmissions, DateOnly today)
    {
        var moved = student.CurrentYear != student.AdmissionYear;
        if (student.CurrentYear < student.AdmissionYear)
            return $"The student was admitted in {student.AdmissionYear}, so the batch of {student.CurrentYear} is too early. Correct the batch or the student ID.";
        if (moved && student.EarlierReadmissions == 0)
            return $"The student was admitted with the batch of {student.AdmissionYear} and is now in the batch of {student.CurrentYear}, so there was at least one readmission. Enter the number.";
        if (student.EarlierReadmissions > maxReadmissions)
            return $"At most {maxReadmissions} readmissions are allowed (BR-24). Correct the number.";
        if (student.AdmittedOn > today)
            return "The date of the admission is in the future. Correct it.";
        if (student.AdmittedOn.Year != student.AdmissionYear && student.AdmittedOn.Year != student.AdmissionYear - 1)
            return $"The student ID says that the student was admitted for {student.AdmissionYear}, so the date of the admission must lie in {student.AdmissionYear - 1} or {student.AdmissionYear}. Correct the date or the ID.";
        if (moved && student.JoinedOn is null)
            return $"Enter the day on which the student joined the batch of {student.CurrentYear}.";
        if (!moved && student.JoinedOn is not null)
            return "The student is still in the batch of the admission. Leave the day of joining the batch empty.";
        if (student.JoinedOn < student.AdmittedOn || student.JoinedOn > today)
            return "The day of joining the batch must lie between the admission and today. Correct it.";
        return student.JoinedOn?.Year < student.CurrentYear
            ? $"The batch of {student.CurrentYear} did not exist yet on the day of joining it. Correct the day or the batch."
            : null;
    }

    /// <summary>BR-41, BR-44: every status but Active was decided on paper. Returns the reason to refuse, or null.</summary>
    /// <param name="joinedOn">The day the student came to the present batch; for the batch of the admission, the day of the admission.</param>
    public static string? FindStatusProblem(MigratedStatus status, DateOnly joinedOn, DateOnly today)
    {
        var returns = status.Status is StudentStatus.AwaitingReadmission or StudentStatus.Suspended;
        if (status.Status == StudentStatus.Active)
            return status is { Since: null, ApprovalReference: null, SuspendedUntil: null, ReturnYear: null, ReturnSemester: null }
                ? null
                : "An active student has no date, approval, end of suspension or return semester of the status. Leave these columns empty.";
        if (status.Since is null || status.ApprovalReference is null)
            return "Every status other than Active needs the day it began and the approval reference (type STAT). Enter both.";
        if (status.Since < joinedOn || status.Since > today)
            return "The status must have begun between the day the student joined the present batch and today. Correct the date.";
        if (returns != status.ReturnYear is not null || returns != status.ReturnSemester is not null)
            return returns
                ? "Enter the year and the semester in which the student is expected back."
                : "Only a student who awaits readmission or is suspended has a return semester. Leave these columns empty.";
        if (status.Status == StudentStatus.Suspended && !(status.SuspendedUntil > status.Since))
            return "Enter the last day of the suspension. It must be later than the day the suspension began.";
        return status.Status != StudentStatus.Suspended && status.SuspendedUntil is not null
            ? "Only a suspended student has an end of the suspension. Leave this column empty."
            : null;
    }

    /// <summary>
    /// Excel drops the zero in front of a number, and 1712345678 would still look like a mobile number. Returns the reason to refuse,
    /// or null.
    /// </summary>
    public static string? FindLostZeroProblem(string mobile) => mobile.StartsWith('0') || mobile.StartsWith('+') || mobile.StartsWith("880", StringComparison.Ordinal)
        ? null
        : "The number does not begin with 0, 880 or +, so Excel has probably removed the zero. Format the column as text and enter the number again, for example 01712345678.";
}
