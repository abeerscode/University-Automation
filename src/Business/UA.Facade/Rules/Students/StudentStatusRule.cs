using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Rules.Common;
using UA.Framework.Security;

namespace UA.Facade.Rules.Students;

/// <summary>What a row of the status history says.</summary>
/// <param name="SuspendedUntil">The last day of a suspension; only for Suspended.</param>
/// <param name="ReturnYear">The calendar year of the expected return, for Awaiting readmission and Suspended (FR-STU-04).</param>
/// <param name="ReturnSemester">1 or 2.</param>
public sealed record StatusValues(StudentStatus Status, DateOnly EffectiveDate, DateOnly? SuspendedUntil, int? ReturnYear, int? ReturnSemester)
{
    public static StatusValues Of(StudentStatusHistory row) => new(row.NewStatus, row.EffectiveDate, row.SuspendedUntil, row.ReturnYear, row.ReturnSemester);
}

/// <summary>
/// BR-44 and Section 6: which status follows which, and whose office decides. BR-42: a wrong status is taken back and a wrong date
/// is corrected with a new row; nothing is changed or deleted (STU1).
/// </summary>
public static class StudentStatusRule
{
    public const string RuleId = "BR-44";

    /// <summary>The state diagram of Section 6.</summary>
    private static readonly Dictionary<StudentStatus, StudentStatus[]> Changes = new()
    {
        [StudentStatus.Active] =
        [
            StudentStatus.AwaitingReadmission, StudentStatus.Suspended, StudentStatus.Withdrawn, StudentStatus.StudentshipCancelled, StudentStatus.Expelled,
            StudentStatus.Graduated
        ],
        [StudentStatus.AwaitingReadmission] = [StudentStatus.Active, StudentStatus.Withdrawn, StudentStatus.StudentshipCancelled],
        [StudentStatus.Suspended] = [StudentStatus.Active, StudentStatus.AwaitingReadmission, StudentStatus.StudentshipCancelled, StudentStatus.Expelled],
        [StudentStatus.Graduated] = [StudentStatus.Alumni]
    };

    public static bool IsAllowed(StudentStatus from, StudentStatus to) => Changes.TryGetValue(from, out var next) && next.Contains(to);

    /// <summary>
    /// The changes that need nothing but the paper decision. The others belong to a step that checks more: the readmission
    /// (FR-STU-07, FR-STU-10), the return from a suspension (FR-STU-11), the withdrawal after all clearances (FR-STU-12), the
    /// graduation (FR-STU-20) and the conferment (FR-STU-21).
    /// </summary>
    public static IReadOnlyList<StudentStatus> NextByDecision(StudentStatus from) =>
        [.. Changes.GetValueOrDefault(from, []).Where(to => to is StudentStatus.Suspended or StudentStatus.StudentshipCancelled or StudentStatus.Expelled)];

    /// <summary>BR-44: only the Registrar changes a status, or the Controller for Graduated.</summary>
    public static string OfficeFor(StudentStatus status) => status == StudentStatus.Graduated ? Roles.ControllerOfExaminations : Roles.Registrar;

    /// <summary>A correction belongs to the Controller as soon as the wrong or the right status is Graduated.</summary>
    public static string OfficeForCorrection(StudentStatus wrong, StudentStatus right) => OfficeFor(wrong == StudentStatus.Graduated ? wrong : right);

    /// <summary>A new status on a paper decision. Returns the reason to refuse, or null.</summary>
    /// <param name="rows">The whole history of the student.</param>
    /// <param name="values">What starts on the effective date.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindChangeProblem(IReadOnlyCollection<StudentStatusHistory> rows, StatusValues values, DateOnly today)
    {
        var current = StudentHistory.Standing(rows)[^1];
        if (current.NewStatus == values.Status)
            return "The student has this status already. Choose another one, or correct the last entry.";
        if (!IsAllowed(current.NewStatus, values.Status))
            return $"A student with the status {StudentStatusText.Of(current.NewStatus)} cannot become {StudentStatusText.Of(values.Status)}. If the present status is wrong, take it back first.";
        if (!NextByDecision(current.NewStatus).Contains(values.Status))
            return $"The change to {StudentStatusText.Of(values.Status)} belongs to a step of its own, which checks more than the decision. It cannot be entered here.";
        return StudentHistory.FindDateProblem(values.EffectiveDate, current.EffectiveDate, null, today) ?? FindValuesProblem(values);
    }

    /// <summary>Whether the row can still be corrected: it counts, and it has a value of its own that can be wrong.</summary>
    public static bool IsCorrectable(IReadOnlyCollection<StudentStatusHistory> rows, StudentStatusHistory row, bool isMigrated) =>
        FindEntryProblem(rows, row, isMigrated) is null;

    /// <summary>The first status of a migrated student may itself be wrong, as long as no other row follows (STU1).</summary>
    public static bool MayCorrectStatusItself(IReadOnlyCollection<StudentStatusHistory> rows, StudentStatusHistory row, bool isMigrated) =>
        row.OldStatus is null && isMigrated && StudentHistory.Standing(rows).Count == 1;

    /// <summary>
    /// Another date, end of the suspension or return semester for a row of the history. The first row of a migrated student may also
    /// get another status while no other row follows, because it has no earlier status to go back to. Returns the reason to refuse,
    /// or null.
    /// </summary>
    /// <param name="rows">The whole history of the student.</param>
    /// <param name="wrong">The row with the wrong value.</param>
    /// <param name="values">What the row should say.</param>
    /// <param name="isMigrated">Whether the student came with the data import.</param>
    /// <param name="joined">The day the student joined the first batch in the system.</param>
    /// <param name="today">The date in Dhaka.</param>
    public static string? FindCorrectionProblem(
        IReadOnlyCollection<StudentStatusHistory> rows, StudentStatusHistory wrong, StatusValues values, bool isMigrated, DateOnly joined, DateOnly today)
    {
        if (FindEntryProblem(rows, wrong, isMigrated) is { } problem)
            return problem;
        if (values == StatusValues.Of(wrong))
            return "This is what the entry says already. Enter the right value.";
        var standing = StudentHistory.Standing(rows).ToList();
        var position = standing.IndexOf(wrong);
        if (values.Status != wrong.NewStatus && !MayCorrectStatusItself(rows, wrong, isMigrated))
            return "Only the date, the end of a suspension and the return can be corrected here. Take a wrong status back, or enter a new one.";
        if (IsTakeBack(rows, wrong) && values.EffectiveDate != wrong.EffectiveDate)
            return $"This entry took a wrong status back, so it begins with that status on {DateText.Show(wrong.EffectiveDate)}. Leave the date as it is.";
        if (values.Status == StudentStatus.Active && values.EffectiveDate != joined)
            return $"An active student has this status since the day of joining the batch. Enter {DateText.Show(joined)}.";
        return StudentHistory.FindDateProblem(values.EffectiveDate, position == 0 ? joined : standing[position - 1].EffectiveDate,
                position < standing.Count - 1 ? standing[position + 1].EffectiveDate : null, today)
            ?? FindValuesProblem(values);
    }

    /// <summary>Taking back the newest status. Returns the reason to refuse, or null.</summary>
    public static string? FindReversalProblem(IReadOnlyCollection<StudentStatusHistory> rows)
    {
        var standing = StudentHistory.Standing(rows);
        var wrong = standing[^1];
        if (wrong.OldStatus is null)
            return "This is the first status of the student, so there is no earlier one to go back to. Correct the entry instead.";
        if (IsTakeBack(rows, wrong))
            return "The last entry has taken back a wrong status already. Enter the right status as a new change.";
        return standing[^2] is { NewStatus: StudentStatus.Suspended, SuspendedUntil: { } until } && until <= wrong.EffectiveDate
            ? $"The suspension ended on {DateText.Show(until)}, before the wrong status began. Correct the date of the wrong entry to a day before that, then take it back."
            : null;
    }

    /// <summary>
    /// What the row that takes back the newest status says: the earlier status with its end and return, from the day of the wrong
    /// one, because that never held.
    /// </summary>
    public static StatusValues Restored(IReadOnlyCollection<StudentStatusHistory> rows)
    {
        var standing = StudentHistory.Standing(rows);
        return StatusValues.Of(standing[^2]) with { EffectiveDate = standing[^1].EffectiveDate };
    }

    /// <summary>
    /// Whether the row took a wrong status back, also after a correction. A suspension that it restored still ends and still has an
    /// expected return, so a later decision can move them.
    /// </summary>
    private static bool IsTakeBack(IReadOnlyCollection<StudentStatusHistory> rows, StudentStatusHistory row)
    {
        while (row.CorrectsId is { } earlier)
            row = rows.Single(r => r.Id == earlier);
        return row.ReversesId is not null;
    }

    private static string? FindEntryProblem(IReadOnlyCollection<StudentStatusHistory> rows, StudentStatusHistory row, bool isMigrated)
    {
        var standing = StudentHistory.Standing(rows);
        if (!standing.Contains(row))
            return "This entry has been corrected already. Correct the entry that replaced it.";
        if (rows.Any(r => r.ReversesId == row.Id) || (IsTakeBack(rows, row) && row.NewStatus is not (StudentStatus.Suspended or StudentStatus.AwaitingReadmission)))
            return "This entry belongs to a wrong status that was taken back, so there is nothing to correct.";
        return row.OldStatus is null && row.NewStatus == StudentStatus.Active && !MayCorrectStatusItself(rows, row, isMigrated)
            ? "The first status began with the admission, so it has no date of its own to correct."
            : null;
    }

    /// <summary>The end of a suspension and the expected return (FR-STU-04). Returns the reason to refuse, or null.</summary>
    private static string? FindValuesProblem(StatusValues values)
    {
        var isSuspended = values.Status == StudentStatus.Suspended;
        var returns = isSuspended || values.Status == StudentStatus.AwaitingReadmission;
        if (!isSuspended && values.SuspendedUntil is not null)
            return "Only a suspension has a last day. Leave it empty.";
        if (isSuspended && !(values.SuspendedUntil > values.EffectiveDate))
            return "Enter the last day of the suspension. It must be later than the day the suspension begins.";
        if (!returns)
            return values.ReturnYear is null && values.ReturnSemester is null
                ? null
                : "Only a student who awaits readmission or is suspended has an expected return. Leave it empty.";
        if (values.ReturnYear is not (>= 2000 and <= 2100) || values.ReturnSemester is not (1 or 2))
            return "Enter the year and the semester in which the student is expected back.";

        var free = values.SuspendedUntil?.AddDays(1) ?? values.EffectiveDate;
        var first = (free.Year, Semester: free.Month < 7 ? 1 : 2);
        return (values.ReturnYear.Value, values.ReturnSemester.Value).CompareTo(first) < 0
            ? $"The student cannot be back before {first.Year}, semester {first.Semester}. Choose that semester or a later one."
            : null;
    }
}
