using System.Globalization;
using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>The parameters of Section 13 that the calendar uses, as they are in force on the first day of the semester.</summary>
/// <param name="RegistrationDays">Working days of the registration period (BR-09).</param>
/// <param name="LateRegistrationDays">Working days of the late registration that follows it (BR-09).</param>
/// <param name="LastRegistrationDay">The working day of teaching after which nobody registers (BR-09).</param>
/// <param name="MakeUpDaysMin">Fewest working days for make-up examinations after the examination period (BR-34, Q-35).</param>
/// <param name="ResultDays">Days to submit the result after the last examination (BR-32).</param>
public sealed record CalendarParameters(
    int RegistrationDays, int LateRegistrationDays, int LastRegistrationDay, int MakeUpDaysMin, int MakeUpDaysMax, int ResultDays);

/// <summary>
/// FR-ACA-05: the dates of a semester. The registration dates follow from BR-09, the start of teaching, the holidays and the
/// parameters; the Registrar sets the others, and they must follow each other.
/// </summary>
public static class AcademicCalendarRule
{
    public const string RuleId = "FR-ACA-05";
    public const string RegistrationRuleId = "BR-09";

    /// <summary>The dates that the Registrar sets, in the order of the semester.</summary>
    public static IReadOnlyList<CalendarEventType> SetByRegistrar { get; } =
    [
        CalendarEventType.Teaching, CalendarEventType.SemesterFeeDue, CalendarEventType.AttendanceLock, CalendarEventType.ExamEntryForm,
        CalendarEventType.LateExamEntryForm, CalendarEventType.ExaminationFeeDue, CalendarEventType.PreparatoryLeave,
        CalendarEventType.ExaminationPeriod, CalendarEventType.MakeUpDays, CalendarEventType.ResultDue
    ];

    /// <summary>The dates of a special examination (BR-21), set by the Registrar only when there is one. They may lie in the next semester.</summary>
    public static IReadOnlyList<CalendarEventType> Optional { get; } = [CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination];

    /// <summary>The dates that BR-09 gives.</summary>
    public static IReadOnlyList<CalendarEventType> Calculated { get; } =
        [CalendarEventType.Registration, CalendarEventType.LateRegistration, CalendarEventType.LastRegistrationDay];

    public static bool IsSingleDay(CalendarEventType type) => type is CalendarEventType.LastRegistrationDay or CalendarEventType.AttendanceLock
        or CalendarEventType.ResultDue or CalendarEventType.SemesterFeeDue or CalendarEventType.ExaminationFeeDue;

    /// <summary>BR-02: 1 January to 30 June, or 1 July to 31 December.</summary>
    public static DayRange Semester(int year, int semesterNo) => semesterNo == 1
        ? new DayRange(new DateOnly(year, 1, 1), new DateOnly(year, 6, 30))
        : new DayRange(new DateOnly(year, 7, 1), new DateOnly(year, 12, 31));

    /// <summary>
    /// BR-09: registration in the first working days, late registration in the next ones, and none after the last registration
    /// day. They are counted from the day teaching starts, which counts itself when it is a working day (Q-34). Null when the
    /// start of teaching, the parameters or the holidays leave no such days in the semester.
    /// </summary>
    public static IReadOnlyDictionary<CalendarEventType, DayRange>? Registration(
        DayRange semester, DateOnly teachingStart, WorkingDays days, CalendarParameters values)
    {
        if (!semester.Contains(teachingStart) || values.RegistrationDays < 1 || values.LateRegistrationDays < 1
            || values.LastRegistrationDay < values.RegistrationDays + values.LateRegistrationDays)
            return null;
        if (days.Find(teachingStart, 1) is not { } first
            || days.Find(teachingStart, values.RegistrationDays) is not { } end
            || days.Find(teachingStart, values.RegistrationDays + 1) is not { } lateStart
            || days.Find(teachingStart, values.RegistrationDays + values.LateRegistrationDays) is not { } lateEnd
            || days.Find(teachingStart, values.LastRegistrationDay) is not { } last
            || last > semester.End)
            return null;
        return new Dictionary<CalendarEventType, DayRange>
        {
            [CalendarEventType.Registration] = new(first, end),
            [CalendarEventType.LateRegistration] = new(lateStart, lateEnd),
            [CalendarEventType.LastRegistrationDay] = new(last, last)
        };
    }

    /// <summary>
    /// Q-35: an examination on a make-up day that becomes a holiday moves to the next working day, so the make-up days keep
    /// their number. Their end moves, also back when the holiday is called off; their start moves only when it becomes a holiday.
    /// </summary>
    /// <param name="before">The working days before the change of a holiday.</param>
    /// <param name="after">The working days after it.</param>
    public static DayRange KeepMakeUpDays(DayRange makeUp, WorkingDays before, WorkingDays after)
    {
        var count = before.Count(makeUp);
        if (after.Count(makeUp) == count || after.Find(makeUp.Start, count) is not { } end)
            return makeUp;
        var isHolidayNow = before.IsWorkingDay(makeUp.Start) && !after.IsWorkingDay(makeUp.Start);
        return new DayRange(isHolidayNow ? after.Find(makeUp.Start, 1)!.Value : makeUp.Start, end);
    }

    /// <summary>
    /// Everything that is missing or out of order. The registration dates are not named as missing, because they follow from
    /// the start of teaching. A calendar is published, and stays published, only without problems.
    /// </summary>
    public static IReadOnlyList<string> FindProblems(
        DayRange semester, IReadOnlyDictionary<CalendarEventType, DayRange> dates, WorkingDays days, CalendarParameters values)
    {
        var problems = new List<string>();
        var missing = SetByRegistrar.Where(type => !dates.ContainsKey(type)).Select(Name).ToList();
        if (missing.Count > 0)
            problems.Add($"Not set yet: {string.Join(", ", missing)}. Enter these dates.");

        foreach (var (type, range) in dates.OrderBy(d => d.Value.Start))
            if (range.Start < semester.Start || (range.End > semester.End && type != CalendarEventType.ResultDue && !Optional.Contains(type)))
                problems.Add($"{Capital(Name(type))} must lie in the semester, {Show(semester.Start)} to {Show(semester.End)}. Change the date.");

        MustFollow(CalendarEventType.Teaching, CalendarEventType.PreparatoryLeave);
        MustFollow(CalendarEventType.PreparatoryLeave, CalendarEventType.ExaminationPeriod);
        MustFollow(CalendarEventType.Teaching, CalendarEventType.ExaminationPeriod);
        MustFollow(CalendarEventType.ExamEntryForm, CalendarEventType.LateExamEntryForm);
        MustFollow(CalendarEventType.ExamEntryForm, CalendarEventType.ExaminationPeriod);
        MustFollow(CalendarEventType.LateExamEntryForm, CalendarEventType.ExaminationPeriod);
        MustFollow(CalendarEventType.AttendanceLock, CalendarEventType.ExaminationPeriod);
        MustFollow(CalendarEventType.ExaminationPeriod, CalendarEventType.MakeUpDays);
        MustFollow(CalendarEventType.MakeUpDays, CalendarEventType.ResultDue);
        MustFollow(CalendarEventType.MakeUpDays, CalendarEventType.SpecialExamEntryForm);
        MustFollow(CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination);
        if (Optional.Count(dates.ContainsKey) == 1)
            problems.Add("A special examination needs both the entry form window and the days of the examination. Enter the other date too.");

        if (Find(CalendarEventType.Teaching) is { } teaching)
        {
            if (Find(CalendarEventType.AttendanceLock) is { } attendance && attendance.Start < teaching.End)
                problems.Add($"The attendance lock must not come before teaching ends on {Show(teaching.End)}, because classes are still held until then. Choose that day or a later one.");
            if (Find(CalendarEventType.LastRegistrationDay) is { } lastDay && lastDay.Start > teaching.End)
                problems.Add($"Teaching must not end before the last registration day, {Show(lastDay.Start)}. Choose a later end.");
        }
        if (Find(CalendarEventType.ExaminationFeeDue) is { } feeDue && Find(CalendarEventType.ExamEntryForm) is { } form && feeDue.Start < form.Start)
            problems.Add($"The examination fee cannot be due before the exam entry form opens on {Show(form.Start)}, because the form charges it. Choose a later due date.");
        if (Find(CalendarEventType.SemesterFeeDue) is { } semesterFee && Find(CalendarEventType.Registration) is { } registration
            && semesterFee.Start < registration.Start)
            problems.Add($"The semester fee cannot be due before the registration opens on {Show(registration.Start)}, because the registration charges it. Choose a later due date.");
        if (Find(CalendarEventType.MakeUpDays) is { } makeUp)
        {
            var count = days.Count(makeUp);
            if (count < values.MakeUpDaysMin || count > values.MakeUpDaysMax)
                problems.Add($"The make-up days hold {count} working days, but BR-34 asks for {values.MakeUpDaysMin} to {values.MakeUpDaysMax}. Change their start or end.");
            var latest = makeUp.End.AddDays(values.ResultDays);
            if (Find(CalendarEventType.ResultDue) is { } result && result.Start > latest)
                problems.Add($"The results are due within {values.ResultDays} days of the last examination, so by {Show(latest)} (BR-32). Choose an earlier due date.");
        }
        return problems;

        DayRange? Find(CalendarEventType type) => dates.GetValueOrDefault(type);

        void MustFollow(CalendarEventType earlier, CalendarEventType later)
        {
            if (Find(earlier) is { } first && Find(later) is { } second && second.Start <= first.End)
                problems.Add($"{Capital(Name(later))} must start after {Name(earlier)} ends on {Show(first.End)}. Change one of the two.");
        }
    }

    /// <summary>
    /// The dates of a published calendar can be changed until they have passed, and never to a day that has passed (ACA1).
    /// Returns the reason to refuse, or null.
    /// </summary>
    public static string? FindPastProblem(CalendarEventType type, DayRange old, DayRange changed, DateOnly today)
    {
        if (IsRewritten(old.Start, changed.Start))
            return Problem(IsSingleDay(type) ? "" : "The start of ", old.Start);
        return IsRewritten(old.End, changed.End) ? Problem("The end of ", old.End) : null;

        bool IsRewritten(DateOnly before, DateOnly after) => before != after && (before < today || after < today);

        string Problem(string which, DateOnly before)
        {
            var subject = Capital(which + Name(type));
            return before < today
                ? $"{subject}, {Show(before)}, has passed and can no longer be changed. Leave it as it is."
                : $"{subject} cannot move to a day that has passed. Choose today or a later day.";
        }
    }

    /// <summary>The same for the holidays of a published calendar. Returns the reason to refuse, or null.</summary>
    public static string? FindPastHolidayProblem(DateOnly start, DateOnly today) =>
        start < today
            ? $"{Show(start)} has passed, and the published calendar of a past day does not change. Only a holiday that starts today or later can be added or called off; one that has started can still end earlier or later."
            : null;

    /// <summary>The name of a date in a sentence, for example "the examination period".</summary>
    public static string Name(CalendarEventType type) => type switch
    {
        CalendarEventType.Teaching => "teaching",
        CalendarEventType.Registration => "registration",
        CalendarEventType.LateRegistration => "late registration",
        CalendarEventType.LastRegistrationDay => "the last registration day",
        CalendarEventType.AttendanceLock => "the attendance lock",
        CalendarEventType.ExamEntryForm => "the exam entry form window",
        CalendarEventType.LateExamEntryForm => "the late exam entry form window",
        CalendarEventType.PreparatoryLeave => "the preparatory leave",
        CalendarEventType.ExaminationPeriod => "the examination period",
        CalendarEventType.MakeUpDays => "the make-up days",
        CalendarEventType.ResultDue => "the result due date",
        CalendarEventType.SemesterFeeDue => "the semester fee due date",
        CalendarEventType.ExaminationFeeDue => "the examination fee due date",
        CalendarEventType.SpecialExamEntryForm => "the entry form window of the special examination",
        CalendarEventType.SpecialExamination => "the special examination",
        _ => "the holiday"
    };

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static string Show(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
