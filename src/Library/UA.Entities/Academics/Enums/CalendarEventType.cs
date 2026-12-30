namespace UA.Entities.Academics.Enums;

/// <summary>The dates of the academic calendar (FR-ACA-05, SR-05).</summary>
public enum CalendarEventType
{
    Teaching,
    Registration,
    LateRegistration,
    LastRegistrationDay,
    AttendanceLock,
    ExamEntryForm,
    LateExamEntryForm,
    PreparatoryLeave,
    ExaminationPeriod,
    MakeUpDays,
    ResultDue,
    SemesterFeeDue,
    ExaminationFeeDue,
    Holiday,

    /// <summary>EXM1: the entry forms of a special examination (BR-21).</summary>
    SpecialExamEntryForm,

    /// <summary>EXM1: the days of a special examination (BR-21).</summary>
    SpecialExamination
}
